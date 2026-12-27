using System;
using System.Linq;

using Aetos.RoslynAnalyzer.Tools.Internal;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

[TestClass]
public sealed class CSharpSourceTests
{
    [TestMethod]
    public void 文字列リテラルの中に宣言があるとき_定数を読むと_その宣言を含めない()
    {
        var source = CSharpSource.Parse(
            """"
            internal static class Template
            {
                public const string Snippet =
                    """
                    internal static class Fake
                    {
                        public const string Id = "CTS9001";
                    }
                    """;
            }
            """");

        Assert.AreEqual("Snippet", source.ConstStrings().Single().Name);
    }

    [TestMethod]
    public void 無効なプリプロセッサの領域に宣言があるとき_定数を読むと_その宣言を含めない()
    {
        var source = CSharpSource.Parse(
            """
            internal static class DiagnosticIds
            {
                public const string Released = "CTS1001";
            #if DEBUG
                public const string Experimental = "CTS9001";
            #endif
            }
            """);

        Assert.AreEqual("Released", source.ConstStrings().Single().Name);
    }

    [TestMethod]
    public void コメントや型引数で型に触れているだけのとき_クラスを読むと_派生クラスとして数えない()
    {
        var classes = CSharpSource.Parse(
            """
            // A DiagnosticAnalyzer lives here.
            internal sealed class Analyzer : DiagnosticAnalyzer
            {
            }

            internal sealed class Holder
            {
                private List<DiagnosticAnalyzer> analyzers = new();
            }
            """).ClassesWithBaseTypes().ToList();

        var (name, baseTypes) = classes.Single();
        Assert.AreEqual("Analyzer", name);
        Assert.AreSequenceEqual(["DiagnosticAnalyzer"], baseTypes);
    }
}
