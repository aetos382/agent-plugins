---
paths:
  - 'plugins/dotnet-repo/**'
---
# dotnet-repo

.NET のリポジトリの設定ファイル、CI ワークフロー、dev container の定義を配り、プロジェクトを雛形から作るエージェント プラグイン。

## 利用の前提

- 当面は自分専用とする。ほかの人が使うのは構わないが、リクエストには応えず、互換性にも配慮しない。自分の規約（`Aetos.Build.Sdk`、`aetos382/renovate-presets` など）を前提にしてよく、ほかの選択肢と、その分岐は設けない。

## 配るもの

- 配るのは、パッケージで配れず、リポジトリにファイルとして要るものだけである。ビルドの設定とアナライザーの規則は aetos382/msbuild-sdks の SDK で配るので、雛形に入れない。
- 設定ファイルの初回の展開も、その後の追従も、`setup` スキル 1 つで行う。`dotnet new` のテンプレートは使わない。
- CI ワークフローは、aetos382/actions の composite action（`dotnet-test`）を呼ぶだけの短いものを配る。ビルドとテストの手順は composite action に置き、雛形に書かない。
- リポジトリを 1 つだけ開いて作業できるようにする。そのために、dev container、Claude Code の設定、Git フックの登録も配る。
- dev container は、無いリポジトリに作るだけにし、既存のものには追従させない。バージョンは Renovate と Dependabot が更新し、それ以外はリポジトリごとに違うためである。
- リポジトリ独自の行は残す。

## プロジェクトの雛形

- プロジェクトは、`add-project` スキルが、同梱の雛形をコピーして作る。`dotnet new` の標準のひな形は、`Aetos.Build.Sdk` に合わせるためにほぼすべて書き直すことになるので使わない。
- 作るだけにし、既存のプロジェクトには追従させない。
- 雛形の csproj には、パッケージのバージョンを書かない。スキルが実行時に調べ、`Directory.Packages.props` に書く。

## SDK との関係

- SDK とは別々にバージョンを付ける。前提にする SDK のバージョンの範囲は、各スキルの `SKILL.md` の「Survey」と `README.md` の「Requirements」に書く。変えるときはすべて直す。

## 雛形のファイル名

- `editorconfig`、`gitattributes`、`gitconfig`、`gitignore` と、ディレクトリの `claude`、`devcontainer`、`githooks` は、先頭のドットを付けない。付けると、このリポジトリの `assets/` の下で効いてしまうためである。
- `global.json` は `global.template.json` にする。`global.json` のままだと、このリポジトリの Renovate が更新の対象にするためである。
- プロジェクトの雛形は `*.csproj.txt` にする。`*.csproj` のままだと、VS Code の C# の拡張機能が本物のプロジェクトとして開き、`assets/` の下に `obj/` を作るためである。
