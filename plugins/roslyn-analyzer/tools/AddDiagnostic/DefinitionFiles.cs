using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// The files that define the IDs, categories and custom tags of a solution, read and checked against
/// references/layout.md. Nothing in here is usable while <see cref="Problems"/> has an entry.
/// </summary>
internal sealed class DefinitionFiles
{
    public const string DiagnosticIdsName = "DiagnosticIds.cs";
    public const string SuppressionIdsName = "SuppressionIds.cs";
    public const string CategoriesName = "DiagnosticCategories.cs";
    public const string CustomTagsName = "DiagnosticCustomTags.cs";

    /// <summary>What to do about <see cref="Problems"/>.</summary>
    public const string ProblemsHint =
        "Stop and report this to the user, who has to correct it; references/layout.md describes the layout. No file was changed.";

    private readonly List<string> _problems = [];

    public DefinitionFiles(RepoScan scan)
    {
        var sources = scan.Files(scan.Root, "*.cs").ToLookup(f => Path.GetFileName(f), StringComparer.Ordinal);
        this.DiagnosticIds = this.Single(scan, sources, DiagnosticIdsName);
        this.SuppressionIds = this.Single(scan, sources, SuppressionIdsName);
        this.Categories = this.Single(scan, sources, CategoriesName);
        this.CustomTags = this.Single(scan, sources, CustomTagsName);

        var directories = new[] { this.DiagnosticIds, this.SuppressionIds, this.Categories, this.CustomTags }
            .OfType<DefinitionFile>()
            .Select(f => Path.GetDirectoryName(f.FullPath)!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        this.Directory = directories.FirstOrDefault();
        if (directories.Count > 1)
        {
            this._problems.Add($"The definition files are in different directories: {string.Join(", ", directories.Select(scan.Rel))}.");
        }

        this.Diagnostics = this.ReadIds(this.DiagnosticIds, suppression: false);
        this.Suppressions = this.ReadIds(this.SuppressionIds, suppression: true);
        this.CategoryHeaders = this.DiagnosticIds is null ? [] : Category.ReadHeaders(this.DiagnosticIds.Source);
        this.CheckCategories();

        var prefixes = this.CategoryHeaders.Select(c => c.Prefix)
            .Concat(this.Diagnostics.Select(i => i.Prefix))
            .Concat(this.Suppressions.Select(i => i.Prefix))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        this.Prefix = prefixes.FirstOrDefault();
        if (prefixes.Count > 1)
        {
            this._problems.Add($"The IDs have more than one prefix: {string.Join(", ", prefixes)}.");
        }

        // A directory that was not read could hold a second file of any kind.
        this._problems.AddRange(scan.Errors.Select(e => $"Could not read {e}"));
    }

    public DefinitionFile? DiagnosticIds { get; }

    public DefinitionFile? SuppressionIds { get; }

    public DefinitionFile? Categories { get; }

    public DefinitionFile? CustomTags { get; }

    /// <summary>The absolute directory the files are in, null when there is none yet.</summary>
    public string? Directory { get; }

    /// <summary>Null when the solution has no ID yet.</summary>
    public string? Prefix { get; }

    public IReadOnlyList<Category> CategoryHeaders { get; }

    public IReadOnlyList<IdConst> Diagnostics { get; }

    public IReadOnlyList<IdConst> Suppressions { get; }

    /// <summary>Where the solution departs from the layout, empty when it does not.</summary>
    public IReadOnlyList<string> Problems => this._problems;

    private DefinitionFile? Single(RepoScan scan, ILookup<string, string> sources, string name)
    {
        var files = sources[name].Order(StringComparer.Ordinal).ToList();
        if (files.Count > 1)
        {
            this._problems.Add($"There is more than one {name}: {string.Join(", ", files.Select(scan.Rel))}.");
        }

        if (files.Count == 0)
        {
            return null;
        }

        try
        {
            return new DefinitionFile(files[0], scan.Rel(files[0]), CSharpSource.Parse(File.ReadAllText(files[0])));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            this._problems.Add($"Could not read {scan.Rel(files[0])}: {ex.Message}");
            return null;
        }
    }

    private List<IdConst> ReadIds(DefinitionFile? file, bool suppression)
    {
        var ids = new List<IdConst>();
        foreach (var constant in file?.Source.ConstStrings() ?? [])
        {
            if (IdConst.Parse(constant, suppression) is { } id)
            {
                ids.Add(id);
            }
            else
            {
                this._problems.Add($"{file!.Path}({constant.Line}): {constant.Name} is not a {(suppression ? "suppression" : "diagnostic")} ID.");
            }
        }

        foreach (var same in ids.GroupBy(i => i.Value, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            this._problems.Add($"{file!.Path}: {same.Key} is the value of {string.Join(" and ", same.Select(i => i.Name))}.");
        }

        return ids;
    }

    private void CheckCategories()
    {
        var path = this.DiagnosticIds?.Path;
        foreach (var same in this.CategoryHeaders.GroupBy(c => c.Number).Where(g => g.Count() > 1))
        {
            this._problems.Add($"{path}: more than one header has the category number {same.Key}.");
        }

        foreach (var same in this.CategoryHeaders.GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            this._problems.Add($"{path}: more than one header is for the category {same.Key}.");
        }

        foreach (var id in this.Diagnostics.Where(i => !this.CategoryHeaders.Any(c => c.Owns(i.Number))))
        {
            this._problems.Add($"{path}({id.Line}): {id.Value} has no category header with its number.");
        }
    }
}

/// <param name="Path">Relative to the repository root, with forward slashes.</param>
internal sealed record DefinitionFile(string FullPath, string Path, CSharpSource Source);
