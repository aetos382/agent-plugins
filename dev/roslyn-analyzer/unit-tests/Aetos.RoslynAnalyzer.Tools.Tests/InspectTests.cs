using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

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
    public void AnEmptyProjectIsACandidateWithEverythingStillToCreate()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);

        var report = this.Inspect();

        Assert.IsNull(report["prefix"]);
        Assert.IsNull(report["definitionDirectory"]);
        Assert.IsNull(report["diagnosticIds"]);
        var project = report["projects"]!.AsArray().Single()!;
        Assert.AreEqual("Contoso.Analyzers", project["name"]!.ToString());
        Assert.AreEqual("en", project["neutralLanguage"]!.ToString());
        Assert.IsNull(project["resx"]);
        Assert.IsEmpty(project["problems"]!.AsArray());
    }

    [TestMethod]
    public void TheDefinitionFilesAreReportedWithTheirConstants()
    {
        this._solution.WriteDiagnosticIds("// Design (ABC1xxx)", "public const string A = \"ABC1001\";");
        this._solution.WriteSuppressionIds("public const string B = \"ABCS0001\";");
        this._solution.WriteClass($"{Solution.Directory}/DiagnosticCategories.cs", "public const string Design = \"Design\";");
        this._solution.WriteClass($"{Solution.Directory}/DiagnosticCustomTags.cs", "public const string Slow = \"Slow\";");

        var report = this.Inspect();

        Assert.AreEqual("ABC", report["prefix"]!.ToString());
        Assert.AreEqual(Solution.Directory, report["definitionDirectory"]!.ToString());
        Assert.AreEqual("ABC1001", report["diagnosticIds"]!["ids"]!["A"]!.ToString());
        Assert.AreEqual("ABCS0001", report["suppressionIds"]!["ids"]!["B"]!.ToString());
        Assert.AreEqual("Design", report["categories"]!["values"]!["Design"]!.ToString());
        Assert.AreEqual("Slow", report["customTags"]!["values"]!["Slow"]!.ToString());
    }

    [TestMethod]
    [DataRow("DiagnosticIds.cs")]
    [DataRow("SuppressionIds.cs")]
    [DataRow("DiagnosticCategories.cs")]
    [DataRow("DiagnosticCustomTags.cs")]
    public void ASecondDefinitionFileOfAKindIsRefused(string name)
    {
        this._solution.WriteClass($"src/One/{name}");
        this._solution.WriteClass($"src/Two/{name}");

        this.AssertRefused($"src/One/{name}", $"src/Two/{name}");
    }

    [TestMethod]
    public void DefinitionFilesInDifferentDirectoriesAreRefused()
    {
        this._solution.WriteClass("src/One/DiagnosticIds.cs");
        this._solution.WriteClass("src/Two/DiagnosticCategories.cs");

        this.AssertRefused("src/One", "src/Two");
    }

    [TestMethod]
    [DataRow("\"hello\"")]
    [DataRow("\"ABC1000\"")]
    [DataRow("\"ABC0001\"")]
    [DataRow("\"ABC2001\"")]
    [DataRow("Prefix + \"1002\"")]
    public void AConstantThatIsNotAnIdOfACategoryIsRefused(string value)
    {
        this._solution.WriteDiagnosticIds("// Design (ABC1xxx)", $"public const string A = {value};");

        this.AssertRefused("DiagnosticIds.cs(4)");
    }

    /// <summary>The parser skips one side of a conflict, which would leave its IDs free to be given out again.</summary>
    [TestMethod]
    public void AnUnresolvedMergeConflictIsRefused()
    {
        this._solution.WriteDiagnosticIds(
            "// Design (ABC1xxx)",
            "public const string A = \"ABC1001\";\n<<<<<<< HEAD",
            "public const string B = \"ABC1002\";\n=======",
            "public const string C = \"ABC1003\";\n>>>>>>> other");

        this.AssertRefused("DiagnosticIds.cs(5)", "syntax error");
    }

    [TestMethod]
    public void TheSameIdTwiceIsRefused()
    {
        this._solution.WriteDiagnosticIds(
            "// Design (ABC1xxx)", "public const string A = \"ABC1001\";", "public const string B = \"ABC1001\";");

        this.AssertRefused("ABC1001", "A and B");
    }

    [TestMethod]
    [DataRow("// Design (ABC1xxx)", "// Usage (ABC1xxx)")]
    [DataRow("// Design (ABC1xxx)", "// Design (ABC2xxx)")]
    public void HeadersWithTheSameNumberOrNameAreRefused(string first, string second)
    {
        this._solution.WriteDiagnosticIds(first, second);

        this.AssertRefused("more than one header");
    }

    [TestMethod]
    public void ASecondPrefixIsRefused()
    {
        this._solution.WriteDiagnosticIds("// Design (ABC1xxx)", "public const string A = \"ABC1001\";");
        this._solution.WriteSuppressionIds("public const string B = \"XYZS0001\";");

        this.AssertRefused("ABC", "XYZ");
    }

    [TestMethod]
    public void ADiagnosticIdAmongTheSuppressionIdsIsRefused()
    {
        this._solution.WriteSuppressionIds("public const string A = \"ABC1001\";");

        this.AssertRefused("SuppressionIds.cs(3)");
    }

    /// <summary>Only a project that reports diagnostics, or could start to, can be the target.</summary>
    [TestMethod]
    public void OtherProjectsAreLeftOut()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.Write($"{Solution.Directory}/A.cs", "class A : DiagnosticAnalyzer { }");
        this._solution.WriteProject("Contoso.App");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.AreEqual("Contoso.Analyzers", project["name"]!.ToString());
        Assert.AreEqual("analyzer", project["classes"]![0]!["kind"]!.ToString());
    }

    [TestMethod]
    public void TheResxIsReportedWithItsCultures()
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
    public void AProjectWithAnotherResxFileHasAProblem(string name)
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.WriteResx();
        this._solution.WriteResx($"{Solution.Directory}/{name}");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.Contains($"{Solution.Directory}/{name}", project["problems"]!.AsArray().Single()!.ToString());
    }

    [TestMethod]
    public void ACultureFileWithoutTheNeutralFileIsAProblem()
    {
        this._solution.WriteProject("Contoso.Analyzers", Roslyn);
        this._solution.WriteResx($"{Solution.Directory}/Resources.ja.resx");

        var project = this.Inspect()["projects"]!.AsArray().Single()!;

        Assert.Contains($"{Solution.Directory}/Resources.resx", project["problems"]!.AsArray().Single()!.ToString());
    }

    [TestMethod]
    public void ADirectoryThatIsNotInARepositoryIsRefused()
    {
        Directory.Delete(Path.Combine(this._solution.Root, ".git"));

        this.AssertRefused(this._solution.Root);
    }
}
