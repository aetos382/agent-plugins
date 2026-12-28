# evals

スキルを持たせたエージェントが、リポジトリを正しく編集できるかを確かめる。
単体テストで分かるのは、補助ツールが正しく動くことと、スキルの文書が挙げるファイルが実在することまでである。

`claude plugin eval` で実行する。ケースの書き方と採点の種類は [Test plugins with evals](https://code.claude.com/docs/en/plugin-evals) にある。

CI では回さず、スキルを変えたときに手で実行する。結果は毎回同じにはならず、スキルを直さなくても失敗することがあるためである。

## 構成

```
evals/
├── scaffold.sh          # 実行のたびに、フィクスチャから作業用のリポジトリを作る
├── record.sh            # 実行の終わりに、リポジトリの状態をファイルに書き出す
├── fixtures/            # 作業用のリポジトリの元になるファイル
├── results/             # 実行の結果。Git の管理外
└── add-diagnostic/      # スキルごとのディレクトリ
    └── <ケース>/
        ├── case.yaml    # 依頼文と採点の条件
        └── scaffold.sh  # 使うフィクスチャを指定して、上の scaffold.sh を呼ぶ
```

`scaffold.sh` は、フィクスチャがエラーも警告も無くビルドできなければ失敗する。実行の後に出た警告を、エージェントが増やしたものだと言い切るためである。

採点の条件ではコマンドを実行できず、リポジトリの状態はファイルの中身でしか調べられないので、`case.yaml` の `append_system_prompt` で、最後に `record.sh` を実行するようエージェントに指示する。
`record.sh` は `.eval/` に次のファイルを書き、条件はそれを正規表現で調べる。エージェントが `record.sh` を実行しなければ、これらのファイルを見る条件は不合格になる。

- `changes.txt`: 最初の状態から変わったファイルの一覧。リポジトリの直下に新しくできた、名前がドットで始まるものは、サンドボックスが置くものと区別できないので含めない
- `sources.txt`: `src/` の下の `.cs` と `.resx` をすべてつなげたもの
- `build.log`: ビルドの出力。エラーも警告も無ければ、最後の行が `clean build` になる

## 実行

リポジトリの直下で実行する。.NET SDK と、Linux では `bubblewrap` と `socat` が要る。

```bash
TMPDIR=$(mktemp -d /workspaces/pe.XXXX) claude plugin eval . \
  --eval-dir dev/roslyn-analyzer/evals \
  --scaffold --trust-plugin --no-publish --keep-temp \
  --allow-tools Bash Write Edit "WebFetch(domain:api.nuget.org)"
```

- `TMPDIR` には、`/tmp` の外の、短いパスのディレクトリを指定する。`/tmp` の下では、サンドボックスがエージェントの書き込みを拒む。パスが長いと、サンドボックスが起動しない。
- 既定では、ケースごとに、スキルありとスキルなしで 3 回ずつ実行する。`--case <ケース>` でケースを絞り、`--runs 1` で回数を減らし、`--ablation none` でスキルなしの実行を省く。
- `-j 2` で、2 つずつ並べて実行する。

## 結果を読む

`results/<日時>/report.html` に、条件ごとの合否と、エージェントの最後の報告がある。

`--keep-temp` を付けると、作業用のリポジトリとエージェントの動きの記録（`out/trace.jsonl`）が `TMPDIR` に残る。作業用のリポジトリは、出力に表示される `chmod` で読めるようにする。読み終えたら `TMPDIR` のディレクトリを消す。

次のことは条件では判定しない。evals を実行した Claude が作業用のリポジトリの差分を読み、結果と一緒に報告する。

- タイトルとメッセージの文が適切か、メッセージの引数が合っているか
- `Resources.resx` の文字列が、アメリカ英語になっているか
- 言語ごとの resx の文字列が、英語の写しではなく、その言語への翻訳になっているか。引用符と句読点の扱いが、スキルの `resources.md` の決まりどおりか

## フィクスチャ

`add-diagnostic` は決まった構成のリポジトリだけを扱うので、その構成のものを 2 つと、外れたものを 1 つ用意する。

| フィクスチャ | 内容 |
| --- | --- |
| `mature` | 診断が 2 つある。resx は英語と日本語、リリース追跡と規則のページもある。 |
| `greenfield` | 何も報告しないアナライザーが 1 つあるだけである。`greenfield-missing-package` は、これから `Microsoft.CodeAnalysis.ResxSourceGenerator` の参照を消して使う。スキルは、編集する前に気づいても、編集した後のビルドで気づいて元に戻してもよく、変更が残っていなければ合格とする。 |
| `literal` | ディスクリプタに文字列をリテラルで渡している。補助ツールはこれを検出しないので、スキルがコードを読んで気づく必要がある。 |

MSBuild が親のディレクトリの設定を読まないように、それぞれに `Directory.Build.props`、`Directory.Build.targets`、`Directory.Packages.props`、`global.json` を置く。
空の `.gitmodules` は、サンドボックスの中でビルドするために要る。無いと、サンドボックスが読めない `.gitmodules` を置き、それを読もうとしたビルドが失敗する。
