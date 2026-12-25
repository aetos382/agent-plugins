using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>A project that a diagnostic can be added to, checked against references/layout.md.</summary>
internal sealed class ProjectInfo
{
    private const string DescriptorsName = "DiagnosticDescriptors.cs";
    private const string ResxName = "Resources";

    private static readonly HashSet<string> RoslynPackages = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft.CodeAnalysis.CSharp",
        "Microsoft.CodeAnalysis.CSharp.Workspaces",
    };

    // The kinds of class that report a diagnostic, by the type they derive from or implement.
    private static readonly Dictionary<string, string> Reporters = new(StringComparer.Ordinal)
    {
        ["DiagnosticAnalyzer"] = "analyzer",
        ["IIncrementalGenerator"] = "generator",
        ["ISourceGenerator"] = "generator",
        ["DiagnosticSuppressor"] = "suppressor",
    };

    private readonly RepoScan _scan;
    private readonly string _directory;
    private readonly string _path;
    private readonly Evaluation _evaluation;
    private readonly List<string> _packages;
    private readonly List<string> _files;
    private readonly JsonArray _classes = [];
    private readonly List<string> _problems = [];

    /// <param name="projectDirectories">The directories of every project, so that one inside another is left out.</param>
    public ProjectInfo(RepoScan scan, string path, Evaluation evaluation, IReadOnlyCollection<string> projectDirectories)
    {
        this._scan = scan;
        this._path = path;
        this._directory = Path.GetDirectoryName(path)!;
        this._evaluation = evaluation;
        this._packages = evaluation.Items("PackageReference").Select(i => i.Identity).ToList();

        this._files = scan.Directories(this._directory)
            .Where(d => Owner(d) == this._directory)
            .SelectMany(d => scan.FilesIn(d, "*"))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var file in this._files.Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            this.ReadClasses(file);
        }

        string? Owner(string directory)
        {
            for (var d = directory; d is not null; d = Path.GetDirectoryName(d))
            {
                if (projectDirectories.Contains(d))
                {
                    return d;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Whether the project has a reporting class, or could get its first one: it references Roslyn and is not a
    /// test project. One that MSBuild could not evaluate is kept as well, since it may be either.
    /// </summary>
    public bool IsCandidate =>
        this._evaluation.Error is not null
        || (!this._evaluation.IsTrue("IsTestProject")
            && !this._evaluation.IsTrue("UsingMSTestSdk")
            && (this._classes.Count > 0 || this._packages.Any(RoslynPackages.Contains)));

    public JsonObject ToJson()
    {
        if (this._evaluation.Error is { } error)
        {
            this._problems.Add($"MSBuild could not evaluate the project: {error}");
        }

        var descriptors = this._files.FirstOrDefault(f => Path.GetFileName(f) == DescriptorsName);
        return new JsonObject
        {
            ["name"] = Path.GetFileNameWithoutExtension(this._path),
            ["path"] = this._scan.Rel(this._path),
            ["directory"] = this._scan.Rel(this._directory),
            ["rootNamespace"] = this._evaluation.Property("RootNamespace"),
            ["neutralLanguage"] = this._evaluation.Property("NeutralLanguage"),
            ["classes"] = this._classes,
            ["descriptorsFile"] = descriptors is null ? null : this._scan.Rel(descriptors),
            ["resx"] = this.Resx(),
            ["analyzerReleases"] = new JsonObject
            {
                ["shipped"] = this.Existing(DefinitionFiles.ShippedReleasesName),
                ["unshipped"] = this.Existing("AnalyzerReleases.Unshipped.md"),
            },
            // Last, since the members above add to it. A project with an entry cannot be the target.
            ["problems"] = Json.Array(this._problems),
        };
    }

    private void ReadClasses(string file)
    {
        string text;
        try
        {
            text = File.ReadAllText(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            this._problems.Add($"Could not read {this._scan.Rel(file)}: {ex.Message}");
            return;
        }

        foreach (var (name, baseTypes) in CSharpSource.Parse(text).ClassesWithBaseTypes())
        {
            if (baseTypes.Select(b => Reporters.GetValueOrDefault(b)).FirstOrDefault(k => k is not null) is { } kind)
            {
                this._classes.Add(new JsonObject { ["name"] = name, ["kind"] = kind, ["file"] = this._scan.Rel(file) });
            }
        }
    }

    private JsonObject? Resx()
    {
        var neutral = Path.Combine(this._directory, ResxName + ".resx");
        var cultures = new JsonObject();
        foreach (var file in this._files.Where(f => f.EndsWith(".resx", StringComparison.OrdinalIgnoreCase) && f != neutral))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (Path.GetDirectoryName(file) == this._directory && name.StartsWith(ResxName + ".", StringComparison.Ordinal))
            {
                cultures[name[(ResxName.Length + 1)..]] = this._scan.Rel(file);
            }
            else
            {
                this._problems.Add($"{this._scan.Rel(file)} is neither {this._scan.Rel(neutral)} nor a culture file of it.");
            }
        }

        if (File.Exists(neutral))
        {
            return new JsonObject { ["neutral"] = this._scan.Rel(neutral), ["cultures"] = cultures };
        }

        if (cultures.Count > 0)
        {
            this._problems.Add($"The project has culture files without {this._scan.Rel(neutral)}.");
        }

        return null;
    }

    private string? Existing(string name)
    {
        var path = Path.Combine(this._directory, name);
        return File.Exists(path) ? this._scan.Rel(path) : null;
    }
}
