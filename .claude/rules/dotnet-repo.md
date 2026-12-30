---
paths:
  - 'plugins/dotnet-repo/**'
---
# dotnet-repo

.NET のリポジトリの設定ファイルと CI ワークフローを配るエージェント プラグイン。

## 利用の前提

- 当面は自分専用とする。ほかの人が使うのは構わないが、リクエストには応えず、互換性にも配慮しない。自分の規約（`Aetos.Build.Sdk`、`aetos382/renovate-presets` など）を前提にしてよく、ほかの選択肢と、その分岐は設けない。

## 配るもの

- 配るのは、パッケージで配れず、リポジトリにファイルとして要るものだけである。ビルドの設定とアナライザーの規則は aetos382/msbuild-sdks の SDK で配るので、雛形に入れない。
- 初回の展開も、その後の追従も、`setup` スキル 1 つで行う。`dotnet new` のテンプレートは使わない。
- CI ワークフローは、aetos382/actions の composite action（`dotnet-test`）を呼ぶだけの短いものを配る。ビルドとテストの手順は composite action に置き、雛形に書かない。
- リポジトリ独自の行は残す。

## SDK との関係

- SDK とは別々にバージョンを付ける。前提にする SDK のバージョンの範囲は、`SKILL.md` の「Survey」と `README.md` の「Requirements」に書く。変えるときは両方を直す。

## 雛形のファイル名

- `editorconfig`、`gitattributes`、`gitignore` は、先頭のドットを付けない。付けると、このリポジトリの `assets/` の下で効いてしまうためである。
- `global.json` は `global.template.json` にする。`global.json` のままだと、このリポジトリの Renovate が更新の対象にするためである。
