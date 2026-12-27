using System;
using System.Text.Json.Nodes;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>The form and the order of the IDs, as the "IDs" section of references/layout.md describes them.</summary>
[TestClass]
[DoNotParallelize]
public sealed class NextIdTests(TestContext testContext) : IDisposable
{
    private const string Shipped = $"{Solution.Directory}/AnalyzerReleases.Shipped.md";
    private const string Unshipped = $"{Solution.Directory}/AnalyzerReleases.Unshipped.md";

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
    public void IDがまだ無いとき_カテゴリと接頭辞を指定すると_カテゴリ番号1の最初のIDを返す()
    {
        var next = this.NextId(0, "--category", "Usage", "--prefix", "ABC");

        Assert.AreEqual("ABC1001", Id(next));
        Assert.IsTrue(next["newCategory"]!.GetValue<bool>());
    }

    [TestMethod]
    public void IDがまだ無いとき_接頭辞を指定しないと_失敗を報告する()
    {
        Assert.Contains("prefix", this.NextId(1, "--category", "Usage")["error"]!.ToString());
        Assert.Contains("prefix", this.NextId(1, "--suppression")["error"]!.ToString());
    }

    [TestMethod]
    [DataRow("A")]
    [DataRow("Abc")]
    [DataRow("ABCDEFG")]
    [DataRow("ABC\n")]
    public void 形の違う接頭辞を指定すると_失敗を報告する(string prefix)
    {
        Assert.Contains($"'{prefix}'", this.NextId(1, "--category", "Usage", "--prefix", prefix)["error"]!.ToString());
    }

    [TestMethod]
    [DataRow("AB")]
    [DataRow("ABCDEF")]
    public void 長さが下限か上限の接頭辞を指定すると_その接頭辞のIDを返す(string prefix)
    {
        Assert.AreEqual($"{prefix}1001", Id(this.NextId(0, "--category", "Usage", "--prefix", prefix)));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Thread-Safety")]
    [DataRow("Thread Safety")]
    [DataRow("Thread_Safety")]
    [DataRow("Usage2")]
    public void 英字以外を含むカテゴリ名を指定すると_失敗を報告する(string name)
    {
        Assert.Contains("category name", this.NextId(1, "--category", name, "--prefix", "ABC")["error"]!.ToString());
    }

    [TestMethod]
    public void カテゴリがすでにあるとき_そのカテゴリを指定すると_続きの番号のIDを返す()
    {
        this._solution.WriteDiagnosticIds(
            "public const string A = \"ABC1001\";",
            "public const string B = \"ABC1002\";",
            "public const string C = \"ABC2001\";");
        this._solution.WriteNewRules(Unshipped, ("ABC1001", "Design"), ("ABC1002", "Design"), ("ABC2001", "Usage"));

        var next = this.NextId(0, "--category", "Design");

        Assert.AreEqual("ABC1003", Id(next));
        Assert.IsFalse(next["newCategory"]!.GetValue<bool>());
    }

    /// <summary>The row a rule got when it first shipped is enough, whether or not its removal has shipped too.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("\n## Release 2.0\n\n### Removed Rules\n\nRule ID | Category | Severity | Notes\n--------|----------|----------|------\nABC1002 | Design | Warning | B\n")]
    public void 出荷済みのIDの定数が消されているとき_同じカテゴリを指定すると_そのIDを避けて返す(string laterRelease)
    {
        this._solution.WriteDiagnosticIds("public const string A = \"ABC1001\";");
        this._solution.Write(
            Shipped,
            "## Release 1.0\n\n### New Rules\n\nRule ID | Category | Severity | Notes\n--------|----------|----------|------\n"
            + "ABC1001 | Design | Warning | A\nABC1002 | Design | Warning | B\n" + laterRelease);

        Assert.AreEqual("ABC1003", Id(this.NextId(0, "--category", "Design")));
    }

    [TestMethod]
    public void ほかのカテゴリがあるとき_新しいカテゴリを指定すると_次のカテゴリ番号のIDを返す()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");

        Assert.AreEqual("ABC2001", Id(this.NextId(0, "--category", "Usage")));
    }

    [TestMethod]
    public void 番号が最大のカテゴリの定数がすべて消されているとき_新しいカテゴリを指定すると_その番号を避けて返す()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");
        this._solution.WriteNewRules(Shipped, ("ABC2001", "Usage"));

        Assert.AreEqual("ABC3001", Id(this.NextId(0, "--category", "Naming")));
        Assert.AreEqual("ABC2002", Id(this.NextId(0, "--category", "Usage")));
    }

    [TestMethod]
    public void ほかのプロジェクトにも診断があるとき_IDを求めると_その番号とカテゴリも数える()
    {
        this._solution.WriteDiagnosticIds(
            "public const string A = \"ABC1001\";", "public const string B = \"ABC1002\";", "public const string C = \"ABC2001\";");
        this._solution.WriteNewRules(Unshipped, ("ABC1001", "Design"));
        this._solution.WriteNewRules("src/Contoso.Generators/AnalyzerReleases.Unshipped.md", ("ABC1002", "Design"), ("ABC2001", "Usage"));

        Assert.AreEqual("ABC1003", Id(this.NextId(0, "--category", "Design")));
        Assert.AreEqual("ABC3001", Id(this.NextId(0, "--category", "Naming")));
    }

    [TestMethod]
    public void 診断のカテゴリが後から変わったとき_IDを求めると_番号は最初のカテゴリのものとする()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");
        this._solution.Write(
            Shipped,
            "### Changed Rules\n\nRule ID | New Category | New Severity | Old Category | Old Severity | Notes\n"
            + "--------|--------------|--------------|--------------|--------------|------\n"
            + "ABC1001 | Usage | Warning | Design | Warning | Note\n");

        Assert.AreEqual("ABC1002", Id(this.NextId(0, "--category", "Design")));
        Assert.AreEqual("ABC2001", Id(this.NextId(0, "--category", "Usage")));
    }

    /// <summary>The number has room for 99 categories, so the tenth makes the IDs one digit longer.</summary>
    [TestMethod]
    public void カテゴリ番号が9まであるとき_新しいカテゴリを指定すると_5桁のIDを返す()
    {
        this._solution.WriteDiagnostics("Design", "ABC9001");

        Assert.AreEqual("ABC10001", Id(this.NextId(0, "--category", "Usage")));
    }

    [TestMethod]
    public void カテゴリの番号を使い切ったとき_そのカテゴリを指定すると_失敗を報告する()
    {
        this._solution.WriteDiagnostics("Design", "ABC1999");

        Assert.Contains("Design", this.NextId(1, "--category", "Design")["error"]!.ToString());
    }

    [TestMethod]
    public void カテゴリ番号が99まであるとき_新しいカテゴリを指定すると_失敗を報告する()
    {
        this._solution.WriteDiagnostics("Design", "ABC99001");

        Assert.Contains("category number", this.NextId(1, "--category", "Usage")["error"]!.ToString());
    }

    [TestMethod]
    public void 抑制の番号を使い切ったとき_抑制を指定すると_失敗を報告する()
    {
        this._solution.WriteSuppressionIds("public const string A = \"ABCS9999\";");

        Assert.Contains("suppression ID", this.NextId(1, "--suppression")["error"]!.ToString());
    }

    [TestMethod]
    public void 抑制のIDがまだ無いとき_抑制を指定すると_接頭辞とSと4桁の最初のIDを返す()
    {
        Assert.AreEqual("ABCS0001", Id(this.NextId(0, "--suppression", "--prefix", "ABC")));
    }

    [TestMethod]
    public void 抑制のIDだけがあるとき_診断のIDを求めると_Sを除いた接頭辞を使う()
    {
        this._solution.WriteSuppressionIds("public const string A = \"ABCS0001\";");

        var diagnostic = this.NextId(0, "--category", "Usage");

        Assert.AreEqual("ABC1001", Id(diagnostic));
        Assert.AreEqual("ABC", diagnostic["prefix"]!.ToString());
        Assert.AreEqual("ABCS0002", Id(this.NextId(0, "--suppression")));
    }

    [TestMethod]
    public void 接頭辞がSで終わるとき_抑制を指定すると_Sが2つ続くIDを返す()
    {
        this._solution.WriteDiagnostics("Design", "ABS1001");

        Assert.AreEqual("ABS1002", Id(this.NextId(0, "--category", "Design")));
        Assert.AreEqual("ABSS0001", Id(this.NextId(0, "--suppression")));
    }

    [TestMethod]
    public void IDがすでにあるとき_別の接頭辞を指定すると_失敗を報告する()
    {
        this._solution.WriteDiagnostics("Design", "ABC1001");

        Assert.Contains("ABC", this.NextId(1, "--category", "Design", "--prefix", "XYZ")["error"]!.ToString());
    }

    [TestMethod]
    public void 前提から外れた構成のとき_IDを求めると_IDを返さずに失敗を報告する()
    {
        this._solution.WriteDiagnosticIds("public const string A = \"ABC1001\";");

        Assert.IsNull(this.NextId(1, "--category", "Design")["id"]);
    }
}
