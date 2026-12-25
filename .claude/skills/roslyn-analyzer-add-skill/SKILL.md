---
name: roslyn-analyzer-add-skill
description: This skill should be used when the user asks to "add a skill to roslyn-analyzer", "create a new roslyn-analyzer skill", "roslyn-analyzer にスキルを追加", "roslyn-analyzer の新しいスキルを作る", or names a capability the roslyn-analyzer plugin should ship as a skill. Creates the skill's directory and its evals directory, then verifies the result. Not for the other plugins of this repository.
argument-hint: <スキルの名前。add-codefix など>
allowed-tools: Read, Write, Edit, Glob, Grep, Bash, AskUserQuestion
---

# roslyn-analyzer へのスキルの追加

`roslyn-analyzer` プラグインにスキルを 1 つ足し、配布と評価に要るものをすべて揃える。
SKILL.md だけのスキルは完成ではない。評価するものが無いためである。

次の 2 つを、同じ名前のディレクトリに作る。

| 作るもの | 場所 | 内容 |
|----------|------|------|
| スキル本体 | `plugins/roslyn-analyzer/skills/<name>/` | SKILL.md と、その隣の `references/`、`examples/` |
| evals | `dev/roslyn-analyzer/evals/<name>/` | ケースごとのディレクトリ |

あわせて、プラグインの `README.md` と `plugin.json` の `version` も更新する。

## 1. 名前を決める

名前は、スラッシュ コマンドと同じく小文字とハイフンで書く（`add-diagnostic`）。

作り始める前に、名前と、スキルがすることと意図してしないことを 1 文にしたものを、ユーザーに確認する。
この 1 文は `description` の最後の節になり、対象外の作業でスキルが呼ばれるのを防ぐ。

## 2. スキルを書く

`plugins/roslyn-analyzer/skills/<name>/SKILL.md` を、`add-diagnostic` の SKILL.md と同じ形の frontmatter で作る。

```yaml
---
name: <name>
description: This skill should be used when the user asks to "…", "…", "…日本語の言い方…", or describes …. <What it does.> Not for <what it leaves alone>.
argument-hint: <what the user types after the command>
allowed-tools: <only the tools the skill actually uses>
---
```

スキルが呼ばれるかどうかは `description` だけで決まる。ユーザーが実際に入力しそうな言い方を英語と日本語の両方で挙げ、最後に、何のためのスキルではないかを書く。

例外的な場合にだけ要ることは `references/` に、エージェントが写したり見本にしたりするものは `examples/` に分ける。
文書が挙げたパスは実在しなければならず、`references/` と `examples/` のファイルはどれも、いずれかの文書から挙げられていなければならない。`add-diagnostic` については、`dev/roslyn-analyzer/unit-tests/Aetos.RoslynAnalyzer.Tools.Tests/SkillDocumentTests.cs` が両方を検査している。

## 3. 補助コマンドを足す

補助コマンドが要るなら、2 つ目のツールは作らず、`plugins/roslyn-analyzer/tools/` のツールに、スキルの名前のコマンド グループとして足す（`tools/<Group>/`）。
足した `.cs` ファイルは `tools/helper.cs` の `#:include` に書き、グループは `tools/Cli.cs` で登録する。

スキルからは、`add-diagnostic` と同じ形で、対象のリポジトリの外の作業用ディレクトリから実行する：`dotnet "${CLAUDE_PLUGIN_ROOT}/tools/helper.cs" -- <name> <subcommand>`

## 4. evals を書く

`dev/roslyn-analyzer/evals/<name>/` に、ケースごとのディレクトリを作る。
書き方は `dev/roslyn-analyzer/evals/README.md` にある。

## 5. README とバージョンを更新する

- `plugins/roslyn-analyzer/README.md` の Skills の表に、スキルの行を足す。前提や必要なものが増えたら、Requirements などの節も直す。
- `plugins/roslyn-analyzer/.claude-plugin/plugin.json` の `version` を上げる。

## 6. 確かめる

```bash
claude plugin validate --strict plugins/roslyn-analyzer
cd dev/roslyn-analyzer
dotnet test
```

## 7. 報告する

`git diff --stat` を示し、ユーザーに残っている作業を伝える。

- evals を少なくとも 1 回実行すること。このスキルを持ったエージェントが正しく作業できるかは、まだ何も示していない。
- コミット。このスキルはコミットしない。
