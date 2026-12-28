using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// The rules in the release tracking files of every project, which tell what category a number belongs to. The
/// projects of a solution share one numbering, so the files are read together. Nothing in here is usable while
/// <see cref="Problems"/> has an entry.
/// </summary>
internal sealed partial class ReleaseFiles
{
    public const string ShippedName = "AnalyzerReleases.Shipped.md";
    public const string UnshippedName = "AnalyzerReleases.Unshipped.md";

    private readonly List<string> _problems = [];

    [GeneratedRegex(@"^\s*\|?\s*(?<id>\w+)\s*\|\s*(?<category>[^|]+?)\s*\|")]
    private static partial Regex Row { get; }

    public ReleaseFiles(RepoScan scan, DefinitionFiles definitions, string prefix)
    {
        var rules = new[] { ShippedName, UnshippedName }
            .SelectMany(name => scan.Files(scan.Root, name))
            .SelectMany(ReadNewRules)
            .Select(r => (r.Id, r.Category, Number: IdConst.DiagnosticNumber(r.Id, prefix)))
            .Where(r => r.Number is not null)
            .Select(r => (r.Id, Number: r.Number!.Value, Category: new Category(r.Category, Category.NumberOf(r.Number.Value))))
            .ToList();
        this.Numbers = rules.Select(r => r.Number).ToHashSet();

        foreach (var id in definitions.Diagnostics.Where(i => !this.Numbers.Contains(i.Number)))
        {
            this._problems.Add($"{definitions.DiagnosticIds!.Path}({id.Line}): {id.Value} is under New Rules in no {ShippedName} or {UnshippedName}.");
        }

        // One rule stands for each pair of a category and its number.
        var pairs = rules.DistinctBy(r => (r.Category.Number, r.Category.Name.ToUpperInvariant())).ToList();
        this.Categories = pairs.Select(r => r.Category).ToList();

        foreach (var same in pairs.GroupBy(r => r.Category.Number).Where(g => g.Count() > 1))
        {
            this._problems.Add($"The category number {same.Key} is that of more than one category: {Describe(same)}.");
        }

        foreach (var same in pairs.GroupBy(r => r.Category.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            this._problems.Add($"The category {same.Key} has more than one number: {Describe(same)}.");
        }

        static string Describe(IEnumerable<(string Id, int Number, Category Category)> rules)
        {
            return string.Join(", ", rules.Select(r => $"{r.Id} ({r.Category.Name})"));
        }
    }

    /// <summary>The number of every diagnostic that shipped or is about to, whether or not it still has a constant.</summary>
    public IReadOnlySet<int> Numbers { get; }

    public IReadOnlyList<Category> Categories { get; }

    /// <summary>Where the solution departs from the layout, empty when it does not.</summary>
    public IReadOnlyList<string> Problems => this._problems;

    /// <summary>
    /// The rows under New Rules. A shipped rule keeps its row there after it is removed. The case of the heading does
    /// not matter, as it does not to the release tracking analyzer.
    /// </summary>
    private static IEnumerable<(string Id, string Category)> ReadNewRules(string file)
    {
        var inNewRules = false;
        foreach (var line in File.ReadLines(file))
        {
            if (line is ['#', ..])
            {
                inNewRules = line.TrimEnd().Equals("### New Rules", StringComparison.OrdinalIgnoreCase);
            }
            else if (inNewRules && Row.Match(line) is { Success: true } row)
            {
                yield return (row.Groups["id"].Value, row.Groups["category"].Value);
            }
        }
    }
}
