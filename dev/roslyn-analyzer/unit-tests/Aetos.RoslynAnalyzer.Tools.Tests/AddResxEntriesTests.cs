using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>What references/resources.md, "Adding entries", says about add-resx-entries.</summary>
[TestClass]
[DoNotParallelize]
public sealed class AddResxEntriesTests(TestContext testContext) : IDisposable
{
    private readonly Solution _solution = new(testContext);

    public void Dispose()
    {
        this._solution.Dispose();
    }

    private void WriteIds()
    {
        this._solution.WriteDiagnosticIds(
            "// Design (ABC2xxx)",
            "public const string Zzz = \"ABC2001\";",
            "public const string Aaa = \"ABC2002\";",
            "// Usage (ABC10xxx)",
            "public const string Mmm = \"ABC10001\";");
        this._solution.WriteSuppressionIds("public const string Bbb = \"ABCS0001\";");
    }

    private JsonObject Add(int exitCode, string resx, params string[] names)
    {
        var entries = new JsonArray([.. names.Select(n => (JsonNode)new JsonObject { ["name"] = n, ["value"] = n + " text" })]);
        return this.AddJson(exitCode, resx, entries.ToJsonString());
    }

    private JsonObject AddJson(int exitCode, string resx, string entries)
    {
        return Tool.Json(
            exitCode, "add-diagnostic", "add-resx-entries", "--resx", resx, "--entries", this._solution.Write("entries.json", entries));
    }

    private static string[] Names(string resx)
    {
        return XDocument.Load(resx).Root!.Elements("data").Select(d => d.Attribute("name")!.Value).ToArray();
    }

    /// <summary>The order does not depend on the order the entries were added in, nor on how their names sort.</summary>
    [TestMethod]
    public void エントリを別々に追加したとき_IDの順に並ぶ()
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();

        this.Add(0, resx, "BbbJustification");
        this.Add(0, resx, "MmmTitle");
        this.Add(0, resx, "AaaDescription", "AaaMessage", "AaaTitle");
        this.Add(0, resx, "ZzzTitle");

        Assert.AreSequenceEqual(
            ["ZzzTitle", "AaaTitle", "AaaMessage", "AaaDescription", "MmmTitle", "BbbJustification"], Names(resx));
    }

    [TestMethod]
    public void 同じ名前のエントリがあるとき_追加すると_既存の値を残してskippedに報告する()
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        this.Add(0, resx, "AaaTitle");

        var report = this.AddJson(0, resx, """[{ "name": "AaaTitle", "value": "other" }, { "name": "AaaMessage", "value": "m" }]""");

        Assert.AreEqual("AaaTitle", report["skipped"]!.AsArray().Single()!.ToString());
        Assert.AreEqual("AaaMessage", report["added"]!.AsArray().Single()!.ToString());
        Assert.Contains("AaaTitle text", File.ReadAllText(resx));
    }

    /// <summary>A string whose name does not come from an ID would be one that no descriptor refers to.</summary>
    [TestMethod]
    [DataRow("OtherTitle")]
    [DataRow("Aaa")]
    [DataRow("AaaJustification")]
    [DataRow("BbbTitle")]
    public void 名前に対応するIDが無いとき_追加すると_失敗を報告してresxを変えない(string name)
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        var before = File.ReadAllText(resx);

        Assert.Contains(name, this.Add(1, resx, name)["error"]!.ToString());
        Assert.AreEqual(before, File.ReadAllText(resx));
    }

    [TestMethod]
    public void 前提から外れた構成のとき_追加すると_失敗を報告してresxを変えない()
    {
        this._solution.WriteDiagnosticIds("public const string Aaa = \"ABC1001\";");
        var resx = this._solution.WriteResx();
        var before = File.ReadAllText(resx);

        Assert.Contains("DiagnosticIds.cs(3)", this.Add(1, resx, "AaaTitle")["error"]!.ToString());
        Assert.AreEqual(before, File.ReadAllText(resx));
    }

    [TestMethod]
    [DataRow("\n", "    ")]
    [DataRow("\r\n", "\t")]
    public void 改行とインデントが決まったresxに_追加すると_新しいエントリも同じ改行とインデントになる(string newLine, string indent)
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        File.WriteAllText(resx, $"<root>{newLine}{indent}<data name=\"ZzzTitle\"><value>z</value></data>{newLine}</root>");

        this.Add(0, resx, "AaaTitle");

        Assert.Contains($"{newLine}{indent}<data name=\"AaaTitle\"", File.ReadAllText(resx));
        Assert.AreEqual(newLine == "\r\n", !File.ReadAllText(resx).Replace("\r\n", "").Contains('\n'));
    }

    [TestMethod]
    public void エントリにコメントがあるとき_追加すると_値と一緒にコメントも書く()
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();

        this.AddJson(0, resx, """[{ "name": "AaaMessage", "value": "<{0}>", "comment": "{0} is the field name." }]""");

        var data = XDocument.Load(resx).Root!.Element("data")!;
        Assert.AreEqual("<{0}>", data.Element("value")!.Value);
        Assert.AreEqual("{0} is the field name.", data.Element("comment")!.Value);
    }

    [TestMethod]
    public void UTF8でないresxに_追加すると_UTF8で書き戻す()
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        File.WriteAllText(
            resx, "<?xml version=\"1.0\" encoding=\"utf-16\"?><root><data name=\"ZzzTitle\"><value>日本語</value></data></root>", Encoding.Unicode);

        this.Add(0, resx, "AaaTitle");

        var text = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(resx));
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", text);
        Assert.Contains("日本語", text);
    }

    /// <summary>Replacing such bytes would lose somebody's translation.</summary>
    [TestMethod]
    public void 文字として読めないバイトを含むresxに_追加すると_失敗を報告してresxを変えない()
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        byte[] bytes = [.. "<?xml version=\"1.0\" encoding=\"utf-8\"?><root><data name=\"ZzzTitle\"><value>"u8, 0x93, 0xFA, .. "</value></data></root>"u8];
        File.WriteAllBytes(resx, bytes);

        this.Add(1, resx, "AaaTitle");

        Assert.AreSequenceEqual(bytes, File.ReadAllBytes(resx));
    }

    [TestMethod]
    [DataRow("<other />")]
    [DataRow("<root><data name=\"A\" /><data name=\"A\" /></root>")]
    [DataRow("<root>")]
    public void 壊れたresxに_追加すると_失敗を報告してresxを変えない(string content)
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        File.WriteAllText(resx, content);

        this.Add(1, resx, "AaaTitle");

        Assert.AreEqual(content, File.ReadAllText(resx));
    }

    [TestMethod]
    [DataRow("""{ "name": "AaaTitle", "value": "v" }""")]
    [DataRow("""[{ "name": "AaaTitle" }]""")]
    [DataRow("""[{ "name": "AaaTitle", "value": ["v", "w"] }]""")]
    [DataRow("""[{ "name": "AaaTitle", "value": "v", "comment": { "0": "c" } }]""")]
    [DataRow("""[{ "name": "AaaTitle", "value": "\u0001" }]""")]
    [DataRow("""[{ "name": "AaaTitle", "value": "\ud800" }]""")]
    [DataRow("""[{ "name": "AaaTitle", "value": "1" }, { "name": "AaaTitle", "value": "2" }]""")]
    [DataRow("""[{ "name": "AaaTitle", "name": "AaaMessage", "value": "v" }]""")]
    [DataRow("[{ name: ")]
    public void 追加するentriesの内容が不正なとき_追加すると_失敗を報告してresxを変えない(string entries)
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        var before = File.ReadAllText(resx);

        Assert.IsNull(this.AddJson(1, resx, entries)["unexpected"]);
        Assert.AreEqual(before, File.ReadAllText(resx));
    }

    /// <summary>The bytes are Shift_JIS, which would be written to the file as replacement characters.</summary>
    [TestMethod]
    public void 追加するentriesがUTF8でないとき_追加すると_失敗を報告してresxを変えない()
    {
        this.WriteIds();
        var resx = this._solution.WriteResx();
        var before = File.ReadAllText(resx);
        var entries = this._solution.Write("entries.json", "");
        byte[] bytes = [.. "[{ \"name\": \"AaaTitle\", \"value\": \""u8, 0x93, 0xFA, .. "\" }]"u8];
        File.WriteAllBytes(entries, bytes);

        Tool.Json(1, "add-diagnostic", "add-resx-entries", "--resx", resx, "--entries", entries);

        Assert.AreEqual(before, File.ReadAllText(resx));
    }
}
