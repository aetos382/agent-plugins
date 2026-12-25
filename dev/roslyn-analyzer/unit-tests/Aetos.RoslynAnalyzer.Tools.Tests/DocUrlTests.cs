using System;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>The help link that references/documentation.md describes.</summary>
[TestClass]
[DoNotParallelize]
public sealed class DocUrlTests : IDisposable
{
    private readonly TempRepository _repo;

    public DocUrlTests(TestContext testContext)
    {
        this._repo = new TempRepository(testContext);
        this.Git("init", "-b", "topic");
    }

    public void Dispose()
    {
        this._repo.Dispose();
    }

    private void Git(params string[] arguments)
    {
        var result = Shell.Exec("git", arguments, this._repo.Root);
        Assert.AreEqual(0, result.ExitCode, result.StdErr);
    }

    [TestMethod]
    public void TheUrlIsOnMainWhateverIsCheckedOut()
    {
        this.Git("remote", "add", "origin", "https://github.com/contoso/analyzers.git");

        var report = Tool.Json(0, "add-diagnostic", "doc-url", "--path", this._repo.Root, "--id", "ABC1001");

        Assert.AreEqual("docs/rules/ABC1001.md", report["page"]!.ToString());
        Assert.AreEqual("https://github.com/contoso/analyzers/blob/main/docs/rules/ABC1001.md", report["url"]!.ToString());
    }

    [TestMethod]
    public void AnOriginThatIsNotOnGitHubIsRefused()
    {
        this.Git("remote", "add", "origin", "https://user:secret@gitlab.com/contoso/analyzers.git");

        var report = Tool.Json(1, "add-diagnostic", "doc-url", "--path", this._repo.Root, "--id", "ABC1001");

        var error = report["error"]!.ToString();
        Assert.Contains("not a repository on github.com: https://gitlab.com/contoso/analyzers.git", error);
    }

    [TestMethod]
    public void AnOriginThatCannotBeReadIsReportedAsSuch()
    {
        var report = Tool.Json(1, "add-diagnostic", "doc-url", "--path", this._repo.Root, "--id", "ABC1001");

        Assert.Contains("could not be read", report["error"]!.ToString());
    }
}
