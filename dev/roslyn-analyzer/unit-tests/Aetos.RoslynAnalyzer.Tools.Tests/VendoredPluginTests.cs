using System;
using System.IO;
using System.Linq;

using Aetos.RoslynAnalyzer.Tools.Internal;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

[TestClass]
public sealed class VendoredPluginTests(TestContext testContext) : IDisposable
{
    private readonly TempRepository _repo = new(testContext);

    public void Dispose()
    {
        this._repo.Dispose();
    }

    [TestMethod]
    public void 走査するリポジトリ自体がプラグインのとき_走査すると_ルートを除外しない()
    {
        this._repo.Write(".claude-plugin/plugin.json", "{}");
        this._repo.Write("skills/add-diagnostic/SKILL.md", "# skill");

        var scan = new RepoScan(this._repo.Root);

        Assert.DoesNotContain(this._repo.Root, scan.VendoredPlugins.ToArray());
        Assert.IsFalse(scan.IsExcluded(Path.Combine(this._repo.Root, "src", "Analyzers", "A.cs")));
    }

    /// <summary>The samples of a plugin, such as its DiagnosticIds.cs, are not the conventions of the repository.</summary>
    [TestMethod]
    public void リポジトリの中にプラグインがあるとき_走査すると_一番外側のディレクトリだけを除外先として報告する()
    {
        var plugin = Path.Combine(this._repo.Root, "vendor", "roslyn-analyzer");
        this._repo.Write("vendor/roslyn-analyzer/.claude-plugin/plugin.json", "{}");
        this._repo.Write("vendor/roslyn-analyzer/skills/add-diagnostic/SKILL.md", "# skill");
        this._repo.Write("vendor/roslyn-analyzer/skills/add-diagnostic/examples/DiagnosticIds.cs", "// sample");

        var scan = new RepoScan(this._repo.Root);

        Assert.AreSequenceEqual([plugin], scan.VendoredPlugins.ToArray());
        Assert.IsTrue(scan.IsExcluded(Path.Combine(plugin, "skills", "add-diagnostic", "examples", "DiagnosticIds.cs")));
    }

    [TestMethod]
    public void マニフェストの無いスキルがあるとき_走査すると_そのディレクトリを除外する()
    {
        var skill = Path.Combine(this._repo.Root, "tools", "my-skill");
        this._repo.Write("tools/my-skill/SKILL.md", "# skill");

        Assert.AreSequenceEqual([skill], new RepoScan(this._repo.Root).VendoredPlugins.ToArray());
    }

    [TestMethod]
    public void インストール済みプラグインのディレクトリがあるとき_走査すると_そのディレクトリを除外する()
    {
        var plugins = Path.Combine(this._repo.Root, ".claude", "plugins");
        this._repo.Write(".claude/plugins/roslyn-analyzer/skills/add-diagnostic/examples/DiagnosticIds.cs", "// sample");

        Assert.Contains(plugins, new RepoScan(this._repo.Root).VendoredPlugins.ToArray());
    }

    [TestMethod]
    public void プラグインが無いとき_走査すると_何も除外しない()
    {
        this._repo.Write("src/Analyzers/A.cs", "// source");

        Assert.IsEmpty(new RepoScan(this._repo.Root).VendoredPlugins);
    }

    [TestMethod]
    public void プラグインのあるリポジトリを走査した後で_別のディレクトリを走査すると_前の除外先が残らない()
    {
        this._repo.Write("vendor/plugin/SKILL.md", "# skill");
        var withPlugin = new RepoScan(this._repo.Root);
        Assert.IsNotEmpty(withPlugin.VendoredPlugins);

        var other = Directory.CreateDirectory(Path.Combine(this._repo.Root, "elsewhere"));
        var withoutPlugin = new RepoScan(other.FullName);

        Assert.IsEmpty(withoutPlugin.VendoredPlugins);
        Assert.IsFalse(withoutPlugin.IsExcluded(Path.Combine(this._repo.Root, "vendor", "plugin", "sample.cs")));
        Assert.IsTrue(withPlugin.IsExcluded(Path.Combine(this._repo.Root, "vendor", "plugin", "sample.cs")));
    }

    [TestMethod]
    public void プラグインとビルド出力があるとき_ファイルを列挙すると_どちらのファイルも含めない()
    {
        this._repo.Write("src/Analyzers/A.cs", "// source");
        this._repo.Write("src/Analyzers/obj/Generated.cs", "// generated");
        this._repo.Write("vendor/plugin/SKILL.md", "# skill");
        this._repo.Write("vendor/plugin/examples/DiagnosticIds.cs", "// sample");

        var scan = new RepoScan(this._repo.Root);
        var files = scan.Files(scan.Root, "*.cs").Select(scan.Rel).ToList();

        Assert.AreSequenceEqual(["src/Analyzers/A.cs"], files);
    }
}
