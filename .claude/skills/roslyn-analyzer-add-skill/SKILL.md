---
name: roslyn-analyzer-add-skill
description: This skill should be used when the user asks to "add a skill to roslyn-analyzer", "create a new roslyn-analyzer skill", "roslyn-analyzer にスキルを追加", "roslyn-analyzer の新しいスキルを作る", or names a capability the roslyn-analyzer plugin should ship as a skill. Creates the skill's directory, its evals directory, and the row in Skills.cs that joins the two, then verifies the result. Not for the other plugins of this repository.
argument-hint: <スキルの名前。add-codefix など>
allowed-tools: Read, Write, Edit, Glob, Grep, Bash, AskUserQuestion
---

# roslyn-analyzer へのスキルの追加

`roslyn-analyzer` プラグインにスキルを 1 つ足し、配布と評価に要るものをすべて揃える。
SKILL.md だけのスキルは完成ではない。評価するものが無く、evals のハーネスからも見えないためである。

次の 3 つを、互いの名前が食い違わないように作る。

| 作るもの | 場所 | 内容 |
|----------|------|------|
| スキル本体 | `plugins/roslyn-analyzer/skills/<name>/` | SKILL.md と、その隣の `references/`、`examples/` |
| evals | `dev/roslyn-analyzer/evals/<Directory>/` | `README.md`、`evals.json`、`Fixture*.cs` |
| 登録の行 | `dev/roslyn-analyzer/evals/Skills.cs` | 上の 2 つを結び付け、スキャンのコマンドを指定する |

## 1. 2 つの名前を決める

スキルには名前が 2 つあり、決まりが異なる。

- **スキルの名前**は `plugins/roslyn-analyzer/skills/` の下のディレクトリの名前で、スラッシュ コマンドと同じく小文字とハイフンで書く（`add-diagnostic`）。evals のプロンプトは、エージェントにこの場所を示す。
- **evals のディレクトリの名前**はプロジェクトの中の C# のフォルダーなので、C# のフォルダーと同じ書き方にする（`AddDiagnostic`）。

作り始める前に、両方の名前と、スキルがすることと意図してしないことを 1 文にしたものを、ユーザーに確認する。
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

`dev/roslyn-analyzer/evals/<Directory>/` に次のものを作る。

- `README.md`: この evals が確かめることと、意図して人の判断に残すこと。
- `evals.json`: プロンプトとアサーション。形式とアサーションの種類は `dev/roslyn-analyzer/evals/README.md` にある。
- `Fixture*.cs`: 評価に使うリポジトリ。MSBuild が親の設定まで遡らないように、それぞれに `Directory.Build.props`、`Directory.Build.targets`、`Directory.Packages.props`、`global.json` を持たせる。

続けて、`dev/roslyn-analyzer/evals/Skills.cs` に行を足す。

```csharp
["<name>"] = new(
    "<name>",
    "<Directory>",
    <Directory>Fixtures.All,
    ["<name>", "<scan subcommand>", "--path", "{repo}", "--summary"]),
```

最後の引数は、リポジトリの状態を構造化して読み取るツールのコマンドで、`json*` と `noLeftovers` のアサーションがその結果を読む。
そうしたコマンドが無いスキルでは `null` を渡す。その場合、evals はファイルだけを見て判定する。

## 5. 確かめる

```bash
claude plugin validate --strict plugins/roslyn-analyzer
cd dev/roslyn-analyzer
dotnet run --project evals -- check
dotnet run --project evals -- list --skill <name>
dotnet test
```

`check` は、ハーネスが実行できない `evals.json` を見つける。スキャンのコマンドを宣言していないスキルで `json*` のアサーションを使った場合も含む。
`list` に新しい evals が出れば、登録の行とディレクトリが結び付いている。

## 6. 報告する

`git diff --stat` を示し、ユーザーに残っている作業を伝える。

- evals を少なくとも 1 回実行すること。このスキルを持ったエージェントが正しく作業できるかは、まだ何も示していない。
- コミット。このスキルはコミットしない。
