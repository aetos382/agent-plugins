using System;
using System.Linq;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

[TestClass]
public sealed class CSharpSourceTests
{
    /// <summary>
    /// Guarantees a declaration quoted inside a string literal is not read as a declaration, so a file that
    /// carries a code template is not mined for the IDs and classes the template merely illustrates.
    /// </summary>
    [TestMethod]
    public void ADeclarationInsideAStringLiteralIsNotADeclaration()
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

    /// <summary>
    /// Guarantees a declaration inside a region no ordinary build compiles is not reported, so a debug-only
    /// ID cannot be taken for a released one when the next ID is computed.
    /// </summary>
    [TestMethod]
    public void ADeclarationInADisabledRegionIsNotReported()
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

    /// <summary>
    /// Guarantees a class is reported as playing a role only when it really derives from the role's base type,
    /// so a file that just mentions the type in a comment or a type argument is not mistaken for one.
    /// </summary>
    [TestMethod]
    public void OnlyARealBaseListCountsAsDerivingFromAType()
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
