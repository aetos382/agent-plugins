using System;
using System.IO;
using System.Linq;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

[TestClass]
public sealed class RepoTests(TestContext testContext) : IDisposable
{
    private readonly TempRepository _repo = new(testContext);

    public void Dispose()
    {
        this._repo.Dispose();
    }

    /// <summary>
    /// Guarantees generated and tooling directories are skipped, and that the match is on whole segments so
    /// a directory whose name merely begins with one of them keeps its sources in the scan.
    /// </summary>
    [TestMethod]
    public void GeneratedDirectoriesAreSkippedButSimilarNamesAreNot()
    {
        Assert.IsTrue(Repo.IsBuildOutput(@"src\Analyzers\bin\Debug\A.cs"));
        Assert.IsTrue(Repo.IsBuildOutput("src/obj/A.cs"));
        Assert.IsTrue(Repo.IsBuildOutput(".git/config"));
        Assert.IsFalse(Repo.IsBuildOutput("src/binaries/A.cs"));
        Assert.IsFalse(Repo.IsBuildOutput("src/Objects/A.cs"));
    }

    /// <summary>
    /// Guarantees only the names below the repository root count, for the walk and for a file linked from outside
    /// the root alike: a repository checked out under a directory called artifacts would otherwise be reported as
    /// an empty one, with nothing in the report to say so.
    /// </summary>
    [TestMethod]
    public void ADirectoryAboveTheRootDoesNotHideTheRepository()
    {
        var source = this._repo.Write("artifacts/repo/src/A.cs", "");
        this._repo.Write("artifacts/repo/artifacts/B.cs", "");
        var root = Path.Combine(this._repo.Root, "artifacts", "repo");

        var scan = new RepoScan(root);

        Assert.AreSequenceEqual([source], scan.Files(root, "*.cs").ToArray());
        Assert.IsFalse(scan.IsExcluded(Path.Combine(this._repo.Root, "artifacts", "shared", "A.cs")));
        Assert.IsTrue(scan.IsExcluded(Path.Combine(this._repo.Root, "artifacts", "shared", "obj", "A.cs")));
    }

    /// <summary>
    /// Covers both forms of a .git entry: the file of a worktree or submodule, and the directory of a submodule
    /// that keeps its own.
    /// </summary>
    [TestMethod]
    [DataRow(".git")]
    [DataRow(".git/HEAD")]
    public void AWorkingTreeInsideTheRepositoryIsNotScanned(string gitEntry)
    {
        this._repo.Write(".git/HEAD", "");
        var source = this._repo.Write("src/A.cs", "");
        this._repo.Write($".claude/worktrees/t/{gitEntry}", "");
        this._repo.Write(".claude/worktrees/t/src/A.cs", "");

        Assert.AreSequenceEqual([source], new RepoScan(this._repo.Root).Files(this._repo.Root, "*.cs").ToArray());
    }

    /// <summary>
    /// Guarantees a reported path is relative to the repository root, since every path in the JSON is read as
    /// repository-relative.
    /// </summary>
    [TestMethod]
    public void ReportedPathsAreRelativeToTheRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "repo");
        var file = Path.Combine(root, "src", "Analyzers", "A.cs");

        Assert.AreEqual("src/Analyzers/A.cs", Repo.Rel(root, file));
    }

    /// <summary>
    /// Guarantees the separator is converted to '/' on Windows, because the paths go into JSON the skill pastes
    /// into Markdown and URLs. Asserted on Windows only: everywhere else the separator already is '/', so the
    /// conversion is a no-op the test could not catch being dropped.
    /// </summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReportedPathsUseForwardSlashesOnWindows()
    {
        Assert.AreEqual("src/Analyzers/A.cs", Repo.Rel(@"C:\repo", @"C:\repo\src\Analyzers\A.cs"));
    }

    /// <summary>
    /// Guarantees the root is found by walking up to the .git directory when git itself cannot answer, and that
    /// it is reported as found: every path in a report is relative to the root, so a subdirectory standing in for
    /// it would look like a repository with almost nothing in it.
    /// </summary>
    [TestMethod]
    public void TheRootIsFoundByWalkingUpToTheGitDirectory()
    {
        Directory.CreateDirectory(Path.Combine(this._repo.Root, ".git"));
        var start = Directory.CreateDirectory(Path.Combine(this._repo.Root, "src", "Analyzers"));

        var root = Repo.GetRoot(start.FullName);

        Assert.AreEqual(this._repo.Root, root.Path);
        Assert.IsTrue(root.Detected);
        Assert.IsNull(root.Error);
    }

    /// <summary>
    /// Guarantees a worktree or submodule is recognised too: those carry a .git file rather than a directory,
    /// and requiring a directory would report their subdirectory as the root.
    /// </summary>
    [TestMethod]
    public void AWorktreeIsRecognisedByItsGitFile()
    {
        this._repo.Write(".git", "gitdir: /nonexistent/worktrees/wt");
        var start = Directory.CreateDirectory(Path.Combine(this._repo.Root, "src"));

        var root = Repo.GetRoot(start.FullName);

        Assert.AreEqual(this._repo.Root, root.Path);
        Assert.IsTrue(root.Detected);
    }

    /// <summary>A mistyped path below a repository would otherwise be answered for that repository.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("typo")]
    public void APathThatDoesNotExistIsInNoRepository(string directory)
    {
        this._repo.Write(".git/HEAD", "");

        var root = Repo.GetRoot(directory is "" ? "" : Path.Combine(this._repo.Root, directory));

        Assert.IsFalse(root.Detected);
        Assert.Contains("does not exist", root.Error!);
    }
}
