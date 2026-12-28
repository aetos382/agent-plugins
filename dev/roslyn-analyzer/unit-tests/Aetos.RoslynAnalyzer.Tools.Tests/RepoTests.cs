using System;
using System.IO;
using System.Linq;

using Aetos.RoslynAnalyzer.Tools.Internal;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

[TestClass]
public sealed class RepoTests(TestContext testContext) : IDisposable
{
    private readonly TempRepository _repo = new(testContext);

    public void Dispose()
    {
        this._repo.Dispose();
    }

    /// <summary>The match is on whole segments, so a directory whose name merely begins with one of them does not count.</summary>
    [TestMethod]
    [DataRow(@"src\Analyzers\bin\Debug\A.cs", true)]
    [DataRow("src/bin/A.cs", true)]
    [DataRow("src/obj/A.cs", true)]
    [DataRow("artifacts/A.cs", true)]
    [DataRow("src/TestResults/A.cs", true)]
    [DataRow("node_modules/a/A.cs", true)]
    [DataRow(".git/config", true)]
    [DataRow(".vs/A.cs", true)]
    [DataRow("src/binaries/A.cs", false)]
    [DataRow("src/Objects/A.cs", false)]
    public void パスにビルド出力のディレクトリがあるときだけ_ビルド出力と判定する(string path, bool expected)
    {
        Assert.AreEqual(expected, Repo.IsBuildOutput(path));
    }

    [TestMethod]
    public void ルートより上にartifactsがあるとき_走査すると_リポジトリのファイルを除外しない()
    {
        var source = this._repo.Write("artifacts/repo/src/A.cs", "");
        this._repo.Write("artifacts/repo/artifacts/B.cs", "");
        var root = Path.Combine(this._repo.Root, "artifacts", "repo");

        var scan = new RepoScan(root);

        Assert.AreSequenceEqual([source], scan.Files(root, "*.cs").ToArray());
    }

    /// <summary>
    /// Covers both forms of a .git entry: the file of a worktree or submodule, and the directory of a submodule
    /// that keeps its own.
    /// </summary>
    [TestMethod]
    [DataRow(".git")]
    [DataRow(".git/HEAD")]
    public void リポジトリの中に別の作業ツリーがあるとき_走査すると_そのファイルを含めない(string gitEntry)
    {
        this._repo.Write(".git/HEAD", "");
        var source = this._repo.Write("src/A.cs", "");
        this._repo.Write($".claude/worktrees/t/{gitEntry}", "");
        this._repo.Write(".claude/worktrees/t/src/A.cs", "");

        Assert.AreSequenceEqual([source], new RepoScan(this._repo.Root).Files(this._repo.Root, "*.cs").ToArray());
    }

    [TestMethod]
    public void ルートの下のファイルのパスを求めると_ルートからの相対パスを返す()
    {
        var root = Path.Combine(Path.GetTempPath(), "repo");
        var file = Path.Combine(root, "src", "Analyzers", "A.cs");

        Assert.AreEqual("src/Analyzers/A.cs", Repo.Rel(root, file));
    }

    /// <summary>Everywhere else the separator already is '/', so the test would prove nothing there.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Windowsでパスを求めると_スラッシュ区切りで返す()
    {
        Assert.AreEqual("src/Analyzers/A.cs", Repo.Rel(@"C:\repo", @"C:\repo\src\Analyzers\A.cs"));
    }

    /// <summary>git itself cannot answer here, because the .git directory is empty.</summary>
    [TestMethod]
    public void 親のディレクトリがGitのリポジトリのとき_ルートを求めると_そのディレクトリを返す()
    {
        Directory.CreateDirectory(Path.Combine(this._repo.Root, ".git"));
        var start = Directory.CreateDirectory(Path.Combine(this._repo.Root, "src", "Analyzers"));

        var root = Repo.GetRoot(start.FullName);

        Assert.AreEqual(this._repo.Root, root.Path);
        Assert.IsNull(root.Error);
    }

    /// <summary>A worktree and a submodule carry a .git file rather than a directory.</summary>
    [TestMethod]
    public void Gitのディレクトリの代わりにファイルがあるとき_ルートを求めると_そのディレクトリを返す()
    {
        this._repo.Write(".git", "gitdir: /nonexistent/worktrees/wt");
        var start = Directory.CreateDirectory(Path.Combine(this._repo.Root, "src"));

        var root = Repo.GetRoot(start.FullName);

        Assert.AreEqual(this._repo.Root, root.Path);
    }

    /// <summary>A mistyped path below a repository would otherwise be answered for that repository.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("typo")]
    public void 存在しないパスから_ルートを求めると_見つからないことを報告する(string directory)
    {
        this._repo.Write(".git/HEAD", "");

        var root = Repo.GetRoot(directory is "" ? "" : Path.Combine(this._repo.Root, directory));

        Assert.IsNull(root.Path);
        Assert.Contains("does not exist", root.Error!);
    }
}
