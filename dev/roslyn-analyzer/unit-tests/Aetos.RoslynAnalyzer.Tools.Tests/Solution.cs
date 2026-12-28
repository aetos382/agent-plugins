using System;
using System.IO;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>A repository with the layout references/layout.md describes, for a test to depart from.</summary>
internal sealed class Solution : IDisposable
{
    public const string Directory = "src/Contoso.Analyzers";

    private const string EmptyResx =
        """
        <?xml version="1.0" encoding="utf-8"?>
        <root>
          <resheader name="version">
            <value>2.0</value>
          </resheader>
        </root>
        """;

    private readonly TempRepository _repo;

    public Solution(TestContext context)
    {
        this._repo = new TempRepository(context);
        System.IO.Directory.CreateDirectory(Path.Combine(this.Root, ".git"));
    }

    public string Root => this._repo.Root;

    public void Dispose()
    {
        this._repo.Dispose();
    }

    public string Write(string path, string content)
    {
        return this._repo.Write(path, content);
    }

    /// <summary>Writes a static class with the given lines as its body.</summary>
    public string WriteClass(string path, params string[] lines)
    {
        var body = string.Join("\n", lines.Select(l => "    " + l));
        return this.Write(path, $"public static class {Path.GetFileNameWithoutExtension(path)}\n{{\n{body}\n}}\n");
    }

    public string WriteDiagnosticIds(params string[] lines)
    {
        return this.WriteClass($"{Directory}/DiagnosticIds.cs", lines);
    }

    /// <summary>Writes the diagnostic IDs with their rows in the release tracking file, all in one category.</summary>
    public void WriteDiagnostics(string category, params string[] ids)
    {
        this.WriteDiagnosticIds([.. ids.Select(id => $"public const string Rule{id} = \"{id}\";")]);
        this.WriteNewRules($"{Directory}/AnalyzerReleases.Unshipped.md", [.. ids.Select(id => (id, category))]);
    }

    public string WriteNewRules(string path, params (string Id, string Category)[] rules)
    {
        return this.Write(
            path,
            "### New Rules\n\nRule ID | Category | Severity | Notes\n--------|----------|----------|------\n"
            + string.Concat(rules.Select(r => $"{r.Id} | {r.Category} | Warning | Note\n")));
    }

    public string WriteSuppressionIds(params string[] lines)
    {
        return this.WriteClass($"{Directory}/SuppressionIds.cs", lines);
    }

    public string WriteResx(string path = $"{Directory}/Resources.resx")
    {
        return this.Write(path, EmptyResx);
    }

    public string WriteProject(string name, params string[] packages)
    {
        var references = string.Concat(packages.Select(p => $"<PackageReference Include=\"{p}\" Version=\"1.0.0\" />"));
        return this.Write($"src/{name}/{name}.csproj",
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>netstandard2.0</TargetFramework>
                <NeutralLanguage>en-US</NeutralLanguage>
              </PropertyGroup>
              <ItemGroup>{references}</ItemGroup>
            </Project>
            """);
    }
}
