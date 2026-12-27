using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// Adds the strings of diagnostics and suppressions to one .resx file. The entries are kept in the order of the IDs,
/// diagnostics before suppressions, and within one ID as Title, Message, Description. An entry that is already there
/// is left alone, and so is everything in the file that does not belong to an ID.
/// </summary>
internal static class AddResxEntriesCommand
{
    private const string EntriesHint = "See examples/resx-entries.json. No file was changed.";

    private static readonly string[] Suffixes = ["Title", "Message", "Description", "Justification"];

    /// <summary>
    /// What the file is written back as, whatever it was read as. <see cref="XmlWriter"/> restates the declaration
    /// from this, so the bytes and what the file says about them cannot disagree. A byte order mark the file had is
    /// dropped: it is optional in XML.
    /// </summary>
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static Command Create()
    {
        var resx = new Option<string>("--resx")
        {
            Description = "Absolute path to a .resx file. Each culture has its own text, so each file gets its own call.",
            Required = true,
        };
        var entries = new Option<string>("--entries")
        {
            Description = "Absolute path to a UTF-8 JSON file with an array of { name, value, comment? } objects.",
            Required = true,
        };

        var command = new Command("add-resx-entries", "Adds the strings of a diagnostic or suppression to a .resx file, in ID order.");
        command.Options.Add(resx);
        command.Options.Add(entries);
        command.SetAction(parse => Run(parse.GetValue(resx)!, parse.GetValue(entries)!));
        return command;
    }

    private static int Run(string resxPath, string entriesPath)
    {
        foreach (var path in new[] { resxPath, entriesPath })
        {
            if (!File.Exists(path))
            {
                return Json.Fail($"File not found: {path}", "Pass an absolute path; the working directory is not the repository.");
            }
        }

        var resx = Path.GetFullPath(resxPath);
        var root = Repo.GetRoot(Path.GetDirectoryName(resx)!);
        if (root.Path is not { } rootPath)
        {
            return Json.Fail($"{resx} is not in a repository: {root.Error}", "Pass the absolute path of a file in the repository.");
        }

        var files = new DefinitionFiles(new RepoScan(rootPath));
        if (files.Problems.Count > 0)
        {
            return Json.Fail(string.Join(" ", files.Problems), DefinitionFiles.ProblemsHint);
        }

        var keys = new Dictionary<string, SortKey>(StringComparer.Ordinal);
        foreach (var (ids, isSuppression) in new[] { (files.Diagnostics, false), (files.Suppressions, true) })
        {
            foreach (var id in ids)
            {
                foreach (var suffix in Suffixes.Where(s => s == "Justification" == isSuppression))
                {
                    keys[id.Name + suffix] = new SortKey(isSuppression, id.Number, Array.IndexOf(Suffixes, suffix));
                }
            }
        }

        if (ReadEntries(entriesPath, out var entries) is { } entriesError)
        {
            return Json.Fail(entriesError, EntriesHint);
        }

        if (entries.FirstOrDefault(e => !keys.ContainsKey(e.Name)) is { } unknown)
        {
            return Json.Fail(
                $"'{unknown.Name}' is not a string of any ID: expected the name of a diagnostic followed by Title, Message or Description, or the name of a suppression followed by Justification.",
                "Add the ID constant first, and name the entry after it. No file was changed.");
        }

        // The parser takes the encoding from the byte order mark and the declaration, and bytes that are not text in
        // that encoding are a fatal error to it, so they never come back as replacement characters.
        var document = new XmlDocument { PreserveWhitespace = true };
        try
        {
            document.Load(resx);
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            return Json.Fail($"Could not read {resx}: {ex.Message}", "Report this to the user. No file was changed.");
        }

        if (FindProblem(document) is { } problem)
        {
            return Json.Fail($"{resx}: {problem}", "Report this to the user, who has to correct the file. No file was changed.");
        }

        var rootElement = document.DocumentElement!;
        var newLine = HasCarriageReturnLineFeed(document) ? "\r\n" : "\n";
        var added = new List<string>();
        var skipped = new List<string>();
        foreach (var entry in entries.OrderBy(e => keys[e.Name]))
        {
            if (DataElements(rootElement).Any(d => d.GetAttribute("name") == entry.Name))
            {
                skipped.Add(entry.Name);
                continue;
            }

            Insert(rootElement, entry, keys, newLine);
            added.Add(entry.Name);
        }

        if (added.Count > 0)
        {
            // Serialized in full before the file is opened, since opening it for writing empties it.
            using var buffer = new MemoryStream();
            var settings = new XmlWriterSettings
            {
                Encoding = Utf8WithoutBom,
                NewLineHandling = NewLineHandling.None,
                OmitXmlDeclaration = document.FirstChild is not XmlDeclaration,
            };
            using (var writer = XmlWriter.Create(buffer, settings))
            {
                document.Save(writer);
            }

            try
            {
                File.WriteAllBytes(resx, buffer.ToArray());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Json.Fail($"Could not write {resx}: {ex.Message}", "Check the file before going on, and report this to the user.");
            }
        }

        Json.Print(new JsonObject { ["file"] = resx, ["added"] = Json.Array(added), ["skipped"] = Json.Array(skipped) });
        return 0;
    }

    /// <summary>What is wrong with the JSON file, null when nothing is.</summary>
    private static string? ReadEntries(string path, out List<Entry> entries)
    {
        entries = [];
        string json;
        try
        {
            // File.ReadAllText would turn bytes that are not UTF-8 into replacement characters, and they would end up in
            // the resx file.
            json = Utf8WithoutBom.GetString(File.ReadAllBytes(path)).TrimStart('\uFEFF');
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return $"Could not read --entries as UTF-8: {ex.Message}";
        }

        try
        {
            if (JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }) is not JsonArray array)
            {
                return "--entries is not a JSON array.";
            }

            foreach (var node in array)
            {
                if (node is not JsonObject item || item["name"]?.ToString() is not { Length: > 0 } name || item["value"]?.ToString() is not { } value)
                {
                    return $"Entry {entries.Count + 1} is not an object with 'name' and 'value'.";
                }

                if (item.Any(p => p.Value is not null && p.Value.GetValueKind() != JsonValueKind.String))
                {
                    return $"Entry {entries.Count + 1} has a value that is not a string.";
                }

                // JSON can escape characters that XML has no way to hold.
                var comment = item["comment"]?.ToString();
                XmlConvert.VerifyXmlChars(value);
                XmlConvert.VerifyXmlChars(comment ?? "");
                entries.Add(new Entry(name, value, comment));
            }
        }
        catch (JsonException ex)
        {
            return $"--entries is not valid JSON: {ex.Message}";
        }
        catch (Exception ex) when (ex is XmlException or InvalidOperationException)
        {
            // Half a surrogate pair is an InvalidOperationException, from reading the string.
            return $"Entry {entries.Count + 1} has a character that XML cannot hold: {ex.Message}";
        }

        return entries.GroupBy(e => e.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } same
            ? $"--entries has '{same.Key}' more than once."
            : null;
    }

    private static string? FindProblem(XmlDocument document)
    {
        if (document.DocumentElement is not { Name: "root" } root)
        {
            return $"the root element is '{document.DocumentElement?.Name}', so this is not a resx file.";
        }

        var names = DataElements(root).GroupBy(d => d.GetAttribute("name"), StringComparer.Ordinal);
        return names.FirstOrDefault(g => g.Count() > 1) is { } same ? $"'{same.Key}' is in the file more than once." : null;
    }

    private static void Insert(XmlElement root, Entry entry, Dictionary<string, SortKey> keys, string newLine)
    {
        var data = DataElements(root);
        var key = keys[entry.Name];

        // After the last entry that sorts before it, else before the first that sorts after it. Entries that belong
        // to no ID say nothing about the position; when there is nothing else, the new one goes to the end.
        var previous = data.LastOrDefault(d => KeyOf(d) is { } k && k.CompareTo(key) < 0);
        var next = previous is null ? data.FirstOrDefault(d => KeyOf(d) is not null) : null;
        previous ??= next is null ? root.ChildNodes.OfType<XmlElement>().LastOrDefault() : null;

        var neighbor = previous ?? next;
        var indent = neighbor?.PreviousSibling is XmlWhitespace { Value: { } space } ? space[(space.LastIndexOf('\n') + 1)..] : "  ";
        var element = CreateData(root.OwnerDocument, entry, newLine + indent);
        var lead = root.OwnerDocument.CreateWhitespace(newLine + indent);
        if (next is not null)
        {
            root.InsertBefore(element, next);
            root.InsertAfter(lead, element);
        }
        else if (previous is not null)
        {
            root.InsertAfter(lead, previous);
            root.InsertAfter(element, lead);
        }
        else
        {
            root.PrependChild(element);
            root.PrependChild(lead);
        }

        SortKey? KeyOf(XmlElement d)
        {
            return keys.GetValueOrDefault(d.GetAttribute("name"));
        }
    }

    private static XmlElement CreateData(XmlDocument document, Entry entry, string outer)
    {
        var inner = outer + (outer.EndsWith('\t') ? "\t" : "  ");
        var data = document.CreateElement("data");
        data.SetAttribute("name", entry.Name);
        data.SetAttribute("xml:space", "preserve");
        Append("value", entry.Value);
        if (!string.IsNullOrEmpty(entry.Comment))
        {
            Append("comment", entry.Comment);
        }

        data.AppendChild(document.CreateWhitespace(outer));
        return data;

        void Append(string name, string text)
        {
            var child = document.CreateElement(name);
            child.InnerText = text;
            data.AppendChild(document.CreateWhitespace(inner));
            data.AppendChild(child);
        }
    }

    /// <summary>
    /// Whether the file has CRLF line breaks, which a new entry has to match. <see cref="XmlDocument"/> does not
    /// normalize them, so they are still in the tree.
    /// </summary>
    private static bool HasCarriageReturnLineFeed(XmlNode node)
    {
        return node.ChildNodes.Cast<XmlNode>()
            .Any(c => c.Value?.Contains("\r\n", StringComparison.Ordinal) == true || HasCarriageReturnLineFeed(c));
    }

    private static List<XmlElement> DataElements(XmlElement root)
    {
        return root.ChildNodes.OfType<XmlElement>().Where(e => e.Name == "data").ToList();
    }

    private sealed record Entry(string Name, string Value, string? Comment);

    private sealed record SortKey(bool IsSuppression, int Number, int Suffix) : IComparable<SortKey>
    {
        public int CompareTo(SortKey? other)
        {
            return other is null
                ? 1
                : (this.IsSuppression, this.Number, this.Suffix).CompareTo((other.IsSuppression, other.Number, other.Suffix));
        }
    }
}
