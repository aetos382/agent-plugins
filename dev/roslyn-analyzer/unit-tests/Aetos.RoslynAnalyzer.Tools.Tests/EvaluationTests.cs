using System.Linq;
using System.Text.Json;

using Aetos.RoslynAnalyzer.Tools.Internal;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>
/// Reading the JSON `dotnet msbuild -getProperty -getItem` prints. Every project's data arrives this way, so a
/// misread field turns into a convention the repository does not have.
/// </summary>
[TestClass]
public sealed class EvaluationTests
{
    private const string Output =
        /*lang=json,strict*/
        """
        {
          "Properties": {
            "NeutralLanguage": "  ja  ",
            "LangVersion": "",
            "TargetFrameworks": "netstandard2.0;net10.0",
            "IsTestProject": "True"
          },
          "Items": {
            "PackageReference": [
              { "Identity": "Microsoft.CodeAnalysis.CSharp", "Version": "5.9.0" },
              { "Identity": "MSTest", "Version": "4.0.0" }
            ]
          }
        }
        """;

    [TestMethod]
    public void 前後に空白のあるプロパティを_大文字と小文字を変えた名前で読むと_空白を除いた値を返す()
    {
        var evaluation = Evaluation.Parse(Output);

        Assert.AreEqual("ja", evaluation.Property("neutrallanguage"));
        Assert.AreEqual("netstandard2.0;net10.0", evaluation.Property("TargetFrameworks"));
    }

    /// <summary>MSBuild reports an unset property as "" rather than leaving it out.</summary>
    [TestMethod]
    public void 値が空のプロパティを読むと_プロパティが無いときと同じくnullを返す()
    {
        var evaluation = Evaluation.Parse(Output);

        Assert.IsNull(evaluation.Property("LangVersion"));
        Assert.IsNull(evaluation.Property("RootNamespace"));
    }

    [TestMethod]
    public void 値がTrueのプロパティを真偽値として読むと_大文字と小文字によらず真になる()
    {
        var evaluation = Evaluation.Parse(Output);

        Assert.IsTrue(evaluation.IsTrue("IsTestProject"));
        Assert.IsFalse(evaluation.IsTrue("UsingMSTestSdk"), "an absent property is not true");
    }

    [TestMethod]
    public void 項目を読むと_名前の一覧を返す()
    {
        Assert.AreSequenceEqual(
            ["Microsoft.CodeAnalysis.CSharp", "MSTest"], Evaluation.Parse(Output).Items("PackageReference").ToArray());
    }

    [TestMethod]
    public void 無い種類の項目を読むと_空を返す()
    {
        Assert.IsEmpty(Evaluation.Parse(Output).Items("EmbeddedResource"));
    }

    /// <summary>MSBuild prints a bare value when only one property is requested.</summary>
    [TestMethod]
    public void 出力がオブジェクトでないJSONのとき_解析すると_エラーを返す()
    {
        var evaluation = Evaluation.Parse("\"netstandard2.0\"");

        Assert.IsNotNull(evaluation.Error);
        Assert.IsNull(evaluation.Property("TargetFramework"));
    }

    [TestMethod]
    public void 出力がJSONでないとき_解析すると_JsonExceptionが発生する()
    {
        Assert.Throws<JsonException>(() => Evaluation.Parse("MSB1009: Project file does not exist."));
    }
}
