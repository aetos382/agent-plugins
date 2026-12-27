using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>
/// The command line the skill types. Every case goes through Cli.Run with Console.Out redirected, so
/// these run one at a time.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class CommandLineTests(TestContext testContext) : IDisposable
{
    private readonly TempRepository _repo = new(testContext);

    public void Dispose()
    {
        this._repo.Dispose();
    }

    private static (int ExitCode, string Output) Run(params string[] args)
    {
        return Tool.Run(args);
    }

    [TestMethod]
    public void スキルの文書に書かれたコマンドラインは_すべてツールが受け付ける()
    {
        var group = Cli.CreateRootCommand().Subcommands.Single(c => c.Name == "add-diagnostic");
        var invocations = PluginSkill.Invocations().ToList();

        Assert.IsNotEmpty(invocations, "no command lines were found in the skill's documents");
        foreach (var (name, options, file) in invocations)
        {
            var command = group.Subcommands.SingleOrDefault(c => c.Name == name);
            Assert.IsNotNull(command, $"{file} runs 'add-diagnostic {name}', which the tool does not have");

            var known = command.Options.SelectMany(o => o.Aliases.Append(o.Name)).ToHashSet(StringComparer.Ordinal);
            foreach (var option in options)
            {
                Assert.Contains(option, known, $"{file} passes {option} to '{name}', which does not take it");
            }
        }
    }

    [TestMethod]
    public void ツールのサブコマンドは_すべてスキルの文書に書かれている()
    {
        var group = Cli.CreateRootCommand().Subcommands.Single(c => c.Name == "add-diagnostic");
        var documented = PluginSkill.Invocations().Select(i => i.Command).ToHashSet(StringComparer.Ordinal);

        Assert.AreSequenceEqual(
            group.Subcommands.Select(c => c.Name).ToArray(),
            documented.ToArray(),
            SequenceOrder.InAnyOrder);
    }

    /// <summary>Left alone, System.CommandLine writes a message of its own to stderr.</summary>
    [TestMethod]
    public void 必須のオプションを省いて実行すると_失敗をJSONで報告する()
    {
        var (exitCode, output) = Run("add-diagnostic", "next-id");

        Assert.AreEqual(1, exitCode);
        var json = JsonNode.Parse(output)!.AsObject();
        Assert.Contains("--path", json["error"]!.ToString());
        Assert.IsNotNull(json["hint"]);
    }

    [TestMethod]
    public void 知らないオプションを付けて実行すると_失敗をJSONで報告する()
    {
        var (exitCode, output) = Run("add-diagnostic", "doc-url", "--path", this._repo.Root, "--id", "ABC1001", "--bogus");

        Assert.AreEqual(1, exitCode);
        Assert.Contains("--bogus", JsonNode.Parse(output)!["error"]!.ToString());
    }

    /// <summary>
    /// Left alone, System.CommandLine catches the exception first, prints the trace to stderr and returns 1, which reads as a
    /// rejected request.
    /// </summary>
    [TestMethod]
    public void ツールにバグがあるとき_実行すると_終了コード2とunexpectedのJSONを返す()
    {
        var broken = new Command("broken");
        broken.SetAction(int (_) => throw new InvalidOperationException("a bug"));

        var (exitCode, output) = Tool.Run(new RootCommand { broken }, ["broken"]);

        Assert.AreEqual(2, exitCode, output);
        var json = JsonNode.Parse(output)!.AsObject();
        Assert.IsTrue(json["unexpected"]!.GetValue<bool>());
        Assert.IsNotNull(json["error"]);
        Assert.IsNotNull(json["hint"]);
        Assert.IsNotNull(json["exception"]);
        Assert.IsNotNull(json["stackTrace"]);
    }

    [TestMethod]
    public void 存在しないファイルを渡して実行すると_そのパスを含む失敗をJSONで報告する()
    {
        var missing = Path.Combine(this._repo.Root, "Nowhere.resx");

        var (exitCode, output) = Run("add-diagnostic", "add-resx-entries", "--resx", missing, "--entries", missing);

        Assert.AreEqual(1, exitCode);
        Assert.Contains(missing, JsonNode.Parse(output)!["error"]!.ToString());
    }
}
