---
paths:
  - 'plugins/roslyn-analyzer/**'
  - 'dev/roslyn-analyzer/**'
---
# roslyn-analyzer

Roslyn アナライザー開発用のスキルと、スキルが使う補助ツールのプラグイン。aetos382/roslyn-skills から履歴ごと移した。

## 構成

- `plugins/roslyn-analyzer/`: 配布するもの。
  - `tools/`: スキルが `dotnet` で実行する補助ツール。`helper.cs` を入口にした file-based app。スキルごとにコマンド グループを 1 つ持つ。
- `dev/roslyn-analyzer/`: 開発にだけ使うもの。
  - `unit-tests/`: 補助ツールの単体テスト。`tests/` という名前にしないのは、Renovate の共有 preset が `**/tests/**` を更新の対象から外すためである。
  - `evals/`: スキルを持たせたエージェントの end-to-end 評価。`claude plugin eval` で実行する。詳細は `dev/roslyn-analyzer/evals/README.md` にある。実行は手動で、CI では回さない。
  - `TODO.md`: 今後作るものの検討。

.NET のビルド設定（`Directory.Build.props`、`global.json` など）は `dev/roslyn-analyzer/` に置き、リポジトリの直下には置かない。

## コマンド

`dev/roslyn-analyzer/` で実行する。`dotnet test` は、テスト ランナーの指定をカレント ディレクトリの `global.json` から読むためである。

```bash
dotnet test                        # ソリューション全体（RoslynAnalyzer.slnx）
```

## ビルド設定の前提

- 共通の設定（下の `ImplicitUsings` から `AnalysisLevel` まで、コード スタイル、`RestoreLockedMode` など）は、MSBuild SDK の [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md) が決める。`dev/roslyn-analyzer/Directory.Build.props` で読み込む。
- `ImplicitUsings` は無効。`using` は全て明示する。
- 出力は各プロジェクトの `bin`/`obj` ではなく `artifacts/`（`UseArtifactsOutput`）。
- `AnalysisLevel=latest-all` かつ `WarningLevel=9999`。警告は多いが `TreatWarningsAsErrors` は false。
- パッケージを追加・更新したら、restore 後に `packages.lock.json` を必ずコミットする（CI は `RestoreLockedMode` で復元する）。
- 補助ツールが使うパッケージのバージョンは、`plugins/roslyn-analyzer/tools/Directory.Packages.props` と `dev/roslyn-analyzer/Directory.Packages.props` の両方に書き、同じにする。片方から import しないのは、Renovate が `packages.lock.json` を作り直すのが、更新した `Directory.Packages.props` より下のディレクトリのプロジェクトだけだからである。
- MSTest.Sdk のバージョンはテスト プロジェクトの `Sdk` 属性に、Aetos.Build.Sdk のバージョンは `Directory.Build.props` の `Sdk` 要素に書き、`global.json` には書かない。Renovate は、リポジトリの直下にない `global.json` の更新では `packages.lock.json` を作り直さない。

## 補助ツール

- `.cs` ファイルを足したら、`helper.cs` の `#:include` にも足す。glob で書くと SDK のビルド キャッシュが効かなくなり、呼び出しのたびにビルドが走る。
- `tools/Directory.Build.props` で、ツールのビルドの警告を止めている。警告は標準出力に出て、スキルが読む JSON に混ざるためである。同じソースの警告は、テスト プロジェクトのビルドで確かめる。
