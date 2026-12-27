using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>
/// The rules of references/layout.md: a solution that follows them is reported, and one that departs from them is
/// refused with what does not fit.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class InspectTests(TestContext testContext) : IDisposable
{
    private const string Roslyn = "Microsoft.CodeAnalysis.CSharp";

    private readonly Solution _solution = new(testContext);

    public void Dispose()
    {
        this._solution.Dispose();
    }

    private JsonObject Inspect(int exitCode = 0)
    {
        return Tool.Json(exitCode, "add-diagnostic", "inspect", "--path", this._solution.Root);
    }

    private void AssertRefused(params string[] mentions)
    {
        var error = this.Inspect(1)["error"]!.ToString();
        foreach (var mention in mentions)
        {
            Assert.Contains(mention, error);
        }
    }

    [TestMethod]
    public void 診断がまだ無いプロジェクトだけのとき_inspectを実行すると_定義ファイルの無い候補として報告する()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);

        var report = this.Inspect();

        Assert.IsNull(report["prefix"]);
        Assert.IsNull(report["definitionDirectory"]);
        Assert.IsNull(report["diagnosticIds"]);
        var project = report["projects"]!.AsArray().Single()!;
        Assert.AreEqual("Contoso.Analyzers", project["name"]!.ToString());
        Assert.IsNull(project["resx"]);
        Assert.IsEmpty(project["problems"]!.AsArray());
    }

    [TestMethod]
    public void 定義ファイルがそろっているとき_inspectを実行すると_それぞれの定数を報告する()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");
        this._solution.WriteSuppressionIds("public const string B = \"ABCS0001\";");
        this._solution.WriteClass($"{Solution.Directory}/DiagnosticCategories.cs", "public const string Design = \"Design\";");
        this._solution.WriteClass($"{Solution.Directory}/DiagnosticCustomTags.cs", "public const string Slow = \"Slow\";");

        var report = this.Inspect();

        Assert.AreEqual("ABC", report["prefix"]!.ToString());
        Assert.AreEqual(Solution.Directory, report["definitionDirectory"]!.ToString());
        Assert.AreEqual("ABC1001", report["diagnosticIds"]!["ids"]!["RuleABC1001"]!.ToString());
        Assert.AreEqual("ABCS0001", report["suppressionIds"]!["ids"]!["B"]!.ToString());
        Assert.AreEqual("Design", report["categories"]!["values"]!["Design"]!.ToString());
        Assert.AreEqual("Slow", report["customTags"]!["values"]!["Slow"]!.ToString());
    }

    [TestMethod]
    [DataRow("DiagnosticIds.cs")]
    [DataRow("SuppressionIds.cs")]
    [DataRow("DiagnosticCategories.cs")]
    [DataRow("DiagnosticCustomTags.cs")]
    public void 同じ種類の定義ファイルが2つあるとき_inspectを実行すると_両方のパスを示して失敗を報告する(string name)
    {
        this._solution.WriteClass($"src/One/{name}");
        this._solution.WriteClass($"src/Two/{name}");

        this.AssertRefused($"src/One/{name}", $"src/Two/{name}");
    }

    [TestMethod]
    public void 定義ファイルが別々のディレクトリにあるとき_inspectを実行すると_失敗を報告する()
    {
        this._solution.WriteClass("src/One/DiagnosticIds.cs");
        this._solution.WriteClass("src/Two/DiagnosticCategories.cs");

        this.AssertRefused("src/One", "src/Two");
    }

    [TestMethod]
    [DataRow("\"hello\"")]
    [DataRow("\"ABC1000\"")]
    [DataRow("\"ABC0001\"")]
    [DataRow("\"ABC1００1\"")]
    [DataRow("\"ABC1001\\n\"")]
    [DataRow("Prefix + \"1002\"")]
    public void 診断のIDでない定数があるとき_inspectを実行すると_その行を示して失敗を報告する(string value)
    {
        this._solution.WriteDiagnosticIds($"public const string A = {value};");

        this.AssertRefused("DiagnosticIds.cs(3): A is not a diagnostic ID");
    }

    /// <summary>The parser skips one side of a conflict, which would leave its IDs free to be given out again.</summary>
    [TestMethod]
    public void マージの競合が残っているとき_inspectを実行すると_構文エラーとして報告する()
    {
        this._solution.WriteDiagnosticIds(
            "public const string A = \"ABC1001\";\n<<<<<<< HEAD",
            "public const string B = \"ABC1002\";\n=======",
            "public const string C = \"ABC1003\";\n>>>>>>> other");

        this.AssertRefused("DiagnosticIds.cs(4)", "syntax error");
    }

    [TestMethod]
    public void 同じIDの定数が2つあるとき_inspectを実行すると_両方の名前を示して失敗を報告する()
    {
        this._solution.WriteDiagnosticIds("public const string A = \"ABC1001\";", "public const string B = \"ABC1001\";");

        this.AssertRefused("ABC1001", "A and B");
    }

    [TestMethod]
    [DataRow("ABC1002", "Usage", "category number 1")]
    [DataRow("ABC2001", "Design", "category Design")]
    public void プロジェクトの間でカテゴリと番号の対応が違うとき_inspectを実行すると_両方のIDを示して失敗を報告する(string id, string category, string mention)
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");
        this._solution.WriteNewRules("src/Contoso.Generators/AnalyzerReleases.Unshipped.md", (id, category));

        this.AssertRefused(mention, "ABC1001 (Design)", $"{id} ({category})");
    }

    [TestMethod]
    public void リリース追跡のファイルに行の無いIDがあるとき_inspectを実行すると_その行を示して失敗を報告する()
    {
        this._solution.WriteDiagnosticIds("public const string A = \"ABC1001\";");

        this.AssertRefused("DiagnosticIds.cs(3): ABC1001");
    }

    [TestMethod]
    public void 接頭辞が2種類あるとき_inspectを実行すると_両方を示して失敗を報告する()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");
        this._solution.WriteSuppressionIds("public const string B = \"XYZS0001\";");

        this.AssertRefused("ABC", "XYZ");
    }

    [TestMethod]
    public void 抑制のIDのファイルに診断のIDがあるとき_inspectを実行すると_その行を示して失敗を報告する()
    {
        this._solution.WriteSuppressionIds("public const string A = \"ABC1001\";");

        this.AssertRefused("SuppressionIds.cs(3)");
    }

    /// <summary>Only a project that reports diagnostics, or could start to, can be the target.</summary>
    [TestMethod]
    public void アナライザーでないプロジェクトもあるとき_inspectを実行すると_そのプロジェクトを含めない()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.Write($"{Solution.Directory}/A.cs", "class A : DiagnosticAnalyzer { }");
        this._solution.WriteProject("Contoso.App");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.AreEqual("Contoso.Analyzers", project["name"]!.ToString());
        Assert.AreEqual("analyzer", project["classes"]![0]!["kind"]!.ToString());
    }

    /// <summary>The tests of an analyzer reference Roslyn just as the analyzer does.</summary>
    [TestMethod]
    [DataRow("IsTestProject")]
    [DataRow("UsingMSTestSdk")]
    public void Roslynを参照するテストプロジェクトがあるとき_inspectを実行すると_そのプロジェクトを含めない(string property)
    {
        this._solution.Write(
            "src/Contoso.Analyzers.Tests/Contoso.Analyzers.Tests.csproj",
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <{property}>true</{property}>
              </PropertyGroup>
              <ItemGroup><PackageReference Include="{Roslyn}" Version="1.0.0" /></ItemGroup>
            </Project>
            """);

        Assert.IsEmpty(this.Inspect()["projects"]!.AsArray());
    }

    [TestMethod]
    public void MSBuildが評価できないプロジェクトがあるとき_inspectを実行すると_問題を付けてそのプロジェクトを含める()
    {
        this._solution.Write("src/Contoso.Broken/Contoso.Broken.csproj", "<Project>");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.AreEqual("Contoso.Broken", project["name"]!.ToString());
        Assert.Contains("MSBuild could not evaluate the project", project["problems"]!.AsArray().Single()!.ToString());
    }

    [TestMethod]
    [DataRow("DiagnosticAnalyzer", "analyzer")]
    [DataRow("IIncrementalGenerator", "generator")]
    [DataRow("ISourceGenerator", "generator")]
    [DataRow("DiagnosticSuppressor", "suppressor")]
    public void 診断を報告するクラスがあるとき_inspectを実行すると_基底型に応じた種類を報告する(string baseType, string kind)
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.Write($"{Solution.Directory}/A.cs", $"class A : {baseType} {{ }}");

        var reporter = this.Inspect()["projects"]!.AsArray().Single()!["classes"]!.AsArray().Single()!;

        Assert.AreEqual("A", reporter["name"]!.ToString());
        Assert.AreEqual(kind, reporter["kind"]!.ToString());
        Assert.AreEqual($"{Solution.Directory}/A.cs", reporter["file"]!.ToString());
    }

    [TestMethod]
    public void 記述子とリリース追跡のファイルがあるとき_inspectを実行すると_それぞれのパスを報告する()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.WriteClass($"{Solution.Directory}/DiagnosticDescriptors.cs");
        this._solution.Write($"{Solution.Directory}/AnalyzerReleases.Shipped.md", "");
        this._solution.Write($"{Solution.Directory}/AnalyzerReleases.Unshipped.md", "");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.AreEqual($"{Solution.Directory}/DiagnosticDescriptors.cs", project["descriptorsFile"]!.ToString());
        Assert.AreEqual($"{Solution.Directory}/AnalyzerReleases.Shipped.md", project["analyzerReleases"]!["shipped"]!.ToString());
        Assert.AreEqual($"{Solution.Directory}/AnalyzerReleases.Unshipped.md", project["analyzerReleases"]!["unshipped"]!.ToString());
    }

    [TestMethod]
    public void プラグインのディレクトリがあるとき_inspectを実行すると_中の定義ファイルを使わずに除外したことを報告する()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");
        this._solution.Write("tools/plugin/.claude-plugin/plugin.json", "{}");
        this._solution.WriteClass("tools/plugin/examples/DiagnosticIds.cs", "public const string B = \"XYZ1001\";");

        var report = this.Inspect();

        Assert.AreEqual("ABC", report["prefix"]!.ToString());
        Assert.AreEqual("tools/plugin", report["excludedPluginDirectories"]!.AsArray().Single()!.ToString());
    }

    [TestMethod]
    public void 各カルチャのresxがあるとき_inspectを実行すると_ニュートラルとカルチャ別のパスを報告する()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.WriteResx();
        this._solution.WriteResx($"{Solution.Directory}/Resources.ja.resx");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.IsEmpty(project["problems"]!.AsArray());
        Assert.AreEqual($"{Solution.Directory}/Resources.resx", project["resx"]!["neutral"]!.ToString());
        Assert.AreEqual($"{Solution.Directory}/Resources.ja.resx", project["resx"]!["cultures"]!["ja"]!.ToString());
    }

    /// <summary>A problem of one project is no reason to refuse another as the target, so it is reported with the project.</summary>
    [TestMethod]
    [DataRow("Messages.resx")]
    [DataRow("Messages.ja.resx")]
    [DataRow("Properties/Resources.resx")]
    public void 決まった名前でないresxがあるとき_inspectを実行すると_プロジェクトの問題として報告する(string name)
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.WriteResx();
        this._solution.WriteResx($"{Solution.Directory}/{name}");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.Contains($"{Solution.Directory}/{name}", project["problems"]!.AsArray().Single()!.ToString());
    }

    [TestMethod]
    [DataRow("<NeutralLanguage>ja</NeutralLanguage>", "ja")]
    [DataRow("<NeutralLanguage>en-GB</NeutralLanguage>", "en-GB")]
    [DataRow("", "not set")]
    public void ニュートラル言語がアメリカ英語でないとき_inspectを実行すると_プロジェクトの問題として報告する(string property, string mention)
    {
        this._solution.Write(
            $"{Solution.Directory}/Contoso.Analyzers.csproj",
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>netstandard2.0</TargetFramework>
                {property}
              </PropertyGroup>
              <ItemGroup><PackageReference Include="{Roslyn}" Version="1.0.0" /></ItemGroup>
            </Project>
            """);

        var problem = this.Inspect()["projects"]!.AsArray().Single()!["problems"]!.AsArray().Single()!.ToString();

        Assert.Contains("NeutralLanguage", problem);
        Assert.Contains(mention, problem);
    }

    [TestMethod]
    public void ニュートラルのresxが無いとき_inspectを実行すると_プロジェクトの問題として報告する()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.WriteResx($"{Solution.Directory}/Resources.ja.resx");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.Contains($"{Solution.Directory}/Resources.resx", project["problems"]!.AsArray().Single()!.ToString());
    }

    [TestMethod]
    public void Gitのリポジトリでないディレクトリに_inspectを実行すると_失敗を報告する()
    {
        Directory.Delete(Path.Combine(this._solution.Root, ".git"));

        this.AssertRefused(this._solution.Root);
    }
}
