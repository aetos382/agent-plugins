using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Aetos.RoslynAnalyzer.Tools.Internal;

/// <summary>The result of evaluating one project, or the reason evaluation failed.</summary>
internal sealed class Evaluation
{
    private readonly Dictionary<string, string> _properties = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<string>> _items = new(StringComparer.OrdinalIgnoreCase);

    public string? Error { get; private init; }

    public string? Property(string name)
    {
        return this._properties.TryGetValue(name, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
    }

    public bool IsTrue(string name)
    {
        return string.Equals(this.Property(name), "true", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The identities of the items of one type, empty when there are none.</summary>
    public IReadOnlyList<string> Items(string name)
    {
        return this._items.TryGetValue(name, out var list) ? list : [];
    }

    public static Evaluation Failed(string error)
    {
        return new Evaluation { Error = error };
    }

    public static Evaluation Parse(string json)
    {
        var e = new Evaluation();
        if (JsonNode.Parse(json) is not JsonObject o)
        {
            return Failed("MSBuild returned output that is not JSON.");
        }

        if (o["Properties"] is JsonObject props)
        {
            foreach (var (k, v) in props)
            {
                e._properties[k] = v?.ToString() ?? "";
            }
        }

        if (o["Items"] is JsonObject items)
        {
            foreach (var (name, arr) in items)
            {
                e._items[name] = (arr as JsonArray ?? [])
                    .Select(i => (i as JsonObject)?["Identity"]?.ToString()).OfType<string>().ToList();
            }
        }
        return e;
    }
}

internal static class MsBuild
{
    // Properties and items the workflow reads. Requesting at least one item keeps the output JSON, which a
    // single -getProperty would not be.
    private static readonly string[] Properties =
        ["NeutralLanguage", "RootNamespace", "IsTestProject", "UsingMSTestSdk"];
    private static readonly string[] Items =
        ["PackageReference"];

    /// <summary>
    /// Evaluates every project in parallel. The working directory is left alone: it is the caller's
    /// scratchpad, so the SDK comes from there rather than from a global.json inside the repository, which
    /// may pin a version that is not installed.
    /// </summary>
    public static Dictionary<string, Evaluation> EvaluateAll(IReadOnlyList<string> projects)
    {
        var results = new System.Collections.Concurrent.ConcurrentDictionary<string, Evaluation>(StringComparer.OrdinalIgnoreCase);
        Parallel.ForEach(projects, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) },
            p => results[p] = Evaluate(p));
        return projects.ToDictionary(p => p, p => results[p], StringComparer.OrdinalIgnoreCase);
    }

    private static Evaluation Evaluate(string project)
    {
        // -nodeReuse:false so no MSBuild worker process outlives the scan holding file locks.
        var args = new List<string> { "msbuild", project, "-nologo", "-nodeReuse:false" };
        args.AddRange(Properties.Select(p => "-getProperty:" + p));
        args.AddRange(Items.Select(i => "-getItem:" + i));

        var result = Shell.Exec("dotnet", args);
        if (result.Failure is { } failure)
        {
            return Evaluation.Failed(failure);
        }

        if (result.ExitCode != 0)
        {
            var message = string.IsNullOrWhiteSpace(result.StdErr) ? result.StdOut : result.StdErr;
            return Evaluation.Failed(FirstLines(message, 3));
        }

        try
        {
            return Evaluation.Parse(result.StdOut);
        }
        catch (JsonException ex)
        {
            return Evaluation.Failed(ex.Message);
        }
    }

    private static string FirstLines(string text, int count)
    {
        return string.Join(" ",
            text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(count));
    }
}
