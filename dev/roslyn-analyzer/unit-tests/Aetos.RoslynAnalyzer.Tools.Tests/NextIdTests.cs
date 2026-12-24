using System;
using System.Text.Json.Nodes;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>The form and the order of the IDs, as the "IDs" section of references/layout.md describes them.</summary>
[TestClass]
[DoNotParallelize]
public sealed class NextIdTests(TestContext testContext) : IDisposable
{
    private readonly Solution _solution = new(testContext);

    public void Dispose()
    {
        this._solution.Dispose();
    }

    private JsonObject NextId(int exitCode, params string[] options)
    {
        return Tool.Json(exitCode, ["add-diagnostic", "next-id", "--path", this._solution.Root, .. options]);
    }

    private static string Id(JsonObject json)
    {
        return json["id"]!.ToString();
    }

    [TestMethod]
    public void TheFirstDiagnosticGetsCategoryNumber1()
    {
        var next = this.NextId(0, "--category", "Usage", "--prefix", "ABC");

        Assert.AreEqual("ABC1001", Id(next));
        Assert.AreEqual("// Usage (ABC1xxx)", next["categoryHeader"]!.ToString());
        Assert.IsTrue(next["newCategory"]!.GetValue<bool>());
    }

    [TestMethod]
    public void TheFirstIdNeedsAPrefix()
    {
        Assert.Contains("prefix", this.NextId(1, "--category", "Usage")["error"]!.ToString());
        Assert.Contains("prefix", this.NextId(1, "--suppression")["error"]!.ToString());
    }

    [TestMethod]
    [DataRow("A")]
    [DataRow("Abc")]
    [DataRow("ABCDEFG")]
    public void APrefixOfAnotherFormIsRefused(string prefix)
    {
        this.NextId(1, "--category", "Usage", "--prefix", prefix);
    }

    [TestMethod]
    public void AnExistingCategoryContinuesItsNumbers()
    {
        this._solution.WriteDiagnosticIds(
            "// Design (ABC1xxx)",
            "public const string A = \"ABC1001\";",
            "public const string B = \"ABC1002\";",
            "// Usage (ABC2xxx)",
            "public const string C = \"ABC2001\";");

        var next = this.NextId(0, "--category", "Design");

        Assert.AreEqual("ABC1003", Id(next));
        Assert.IsFalse(next["newCategory"]!.GetValue<bool>());
    }

    [TestMethod]
    public void ANewCategoryGetsTheNextNumber()
    {
        this._solution.WriteDiagnosticIds("// Design (ABC1xxx)", "public const string A = \"ABC1001\";");

        Assert.AreEqual("ABC2001", Id(this.NextId(0, "--category", "Usage")));
    }

    /// <summary>The number has room for 99 categories, so the tenth makes the IDs one digit longer.</summary>
    [TestMethod]
    public void TheTenthCategoryHasFiveDigits()
    {
        this._solution.WriteDiagnosticIds("// Design (ABC9xxx)", "public const string A = \"ABC9001\";");

        var next = this.NextId(0, "--category", "Usage");

        Assert.AreEqual("ABC10001", Id(next));
        Assert.AreEqual("// Usage (ABC10xxx)", next["categoryHeader"]!.ToString());
    }

    [TestMethod]
    public void AFullCategoryIsReported()
    {
        this._solution.WriteDiagnosticIds("// Design (ABC1xxx)", "public const string A = \"ABC1999\";");

        Assert.Contains("Design", this.NextId(1, "--category", "Design")["error"]!.ToString());
    }

    [TestMethod]
    public void TheFirstSuppressionIsThePrefixAnSAndFourDigits()
    {
        Assert.AreEqual("ABCS0001", Id(this.NextId(0, "--suppression", "--prefix", "ABC")));
    }

    /// <summary>The S of a suppression ID is not part of the prefix, whichever file tells what the prefix is.</summary>
    [TestMethod]
    public void TheSOfASuppressionIsNotPartOfThePrefix()
    {
        this._solution.WriteSuppressionIds("public const string A = \"ABCS0001\";");

        var diagnostic = this.NextId(0, "--category", "Usage");

        Assert.AreEqual("ABC1001", Id(diagnostic));
        Assert.AreEqual("ABC", diagnostic["prefix"]!.ToString());
        Assert.AreEqual("ABCS0002", Id(this.NextId(0, "--suppression")));
    }

    /// <summary>A prefix may itself end in S; its suppressions then have two.</summary>
    [TestMethod]
    public void APrefixThatEndsInSKeepsIt()
    {
        this._solution.WriteDiagnosticIds("// Design (ABS1xxx)", "public const string A = \"ABS1001\";");

        Assert.AreEqual("ABS1002", Id(this.NextId(0, "--category", "Design")));
        Assert.AreEqual("ABSS0001", Id(this.NextId(0, "--suppression")));
    }

    [TestMethod]
    public void AnotherPrefixThanTheSolutionHasIsRefused()
    {
        this._solution.WriteDiagnosticIds("// Design (ABC1xxx)", "public const string A = \"ABC1001\";");

        Assert.Contains("ABC", this.NextId(1, "--category", "Design", "--prefix", "XYZ")["error"]!.ToString());
    }

    [TestMethod]
    public void NoIdIsDecidedForASolutionWithAnotherLayout()
    {
        this._solution.WriteDiagnosticIds("public const string A = \"ABC1001\";");

        Assert.IsNull(this.NextId(1, "--category", "Design")["id"]);
    }
}
