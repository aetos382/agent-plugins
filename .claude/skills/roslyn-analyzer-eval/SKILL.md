---
name: roslyn-analyzer-eval
description: This skill should be used when the user asks to "run a roslyn-analyzer eval", "grade a run", "roslyn-analyzer の eval を回す", "評価を実行", or names an eval id to try. Drives the loop in dev/roslyn-analyzer/evals/README.md — picking an eval, creating its run directory, grading a finished run, and reading the result — so the command line does not have to be remembered.
argument-hint: <eval の id か、採点する実行ディレクトリ。省略すると一覧を出す>
allowed-tools: Read, Glob, Grep, Bash
disable-model-invocation: true
---

# roslyn-analyzer の eval

eval の流れを 1 回分進める。
evals が何で、どう書くかは `dev/roslyn-analyzer/evals/README.md` にある。このスキルは、実際に実行する順に並べた流れそのものである。
コマンドはすべて `dev/roslyn-analyzer/` で実行する。

評価するエージェントは、このスキルでは動かさない。
実行の準備には費用がかからないが、エージェントの実行には費用がかかり、結果も毎回同じにはならない。だから、ユーザーが自分の判断で動かす。

## 1. eval を選ぶ

```bash
dotnet run --project evals -- list
```

`list` は、eval ごとに、スキル、id、その eval が保証することを 1 文で表示する。
ユーザーがスキルを指定したら、`--skill <name>` で絞り込む。

ユーザーが id を指定したら、手順 2 に進む。`new-run` は、知らない id を渡されるとそのスキルのほかの id を挙げるので、打ち間違いはそこで分かる。

## 2. 実行の準備をする

```bash
dotnet run --project evals -- new-run --skill <skill> --id <id>
```

`Temp/evals/<skill>/` の下にディレクトリを作り、フィクスチャを生成し、最初の状態をコミットして、ビルドする。
フィクスチャがビルドできなければ `new-run` は失敗する。最初から壊れているフィクスチャでは、エージェントの編集について何も言えないので、これは意図した動作である。

実行ディレクトリと `prompt.md` のパスを報告し、そこで止まる。
次は、スキルを持ったエージェントに `prompt.md` を渡すことをユーザーに伝える。隣の `prompt-baseline.md` は、比較用の、同じ作業をスキル無しで頼むプロンプトである。

## 3. 終わった実行を採点する

```bash
dotnet run --project evals -- grade <run directory>
```

`grade` はフィクスチャをもう一度スキャンし、そのスキルのアサーションを評価して表示し、`grading.json` を書く。
終了コードが 0 になるのは、すべてのアサーションを満たしたときだけである。

## 4. 結果を読む

次の順に読み、通った数だけでなく、読んで分かったことを報告する。

```bash
git -C <run>/fixture diff        # エージェントの変更だけが出る
```

最初に差分を読む。タイトルがタイトルとして読めるか、メッセージの引数が適切か、訳文が翻訳になっているか（英語をそのまま貼っていないか）といった、アサーションが判定しないことは、差分でしか分からないためである。

次に `outputs/report.md` を読む。これは差分についてのエージェントの言い分なので、差分と照らし合わせて読む。

続けて `outputs/questions.md` と `outputs/feedback.md` を読む。どちらも、すべてのアサーションを満たしたときでも読む価値がある。
`questions.md` には、スキルが実際にどんな質問をしたかが残っている。
`feedback.md` には、スキルに従う中でエージェントがつまずいたことが書かれている。何も無くても必ず書かれるので、「何も無かった」と書いてあればそれが結果であり、ファイルが無ければ、そこまで進まなかったことを意味する。
どちらも 1 回の実行から得た手がかりとして扱う。スキルを直すのは、同じ問題を文書そのもので確かめられたときだけにする。

残りは、おかしな点があるときに読む。`build.log` では、`build` のアサーションが数えた警告が分かる。`json*` のアサーションが失敗した理由は、多くの場合、`scan.json` と `baseline/scan.json` を比べると分かる。`scratch/` が最後まで空なら、エージェントは、スキルが禁じた場所で作業している。

## 5. 実行どうしを比べる

```bash
dotnet run --project evals -- report
```

`Temp/evals/` の下の採点済みの実行をまとめて表示する。
失敗は、数えるのではなく中身を読む。手で実行しているのは、失敗がモデルのその時々の揺れにすぎないことがあるためである。

## evals そのものを確かめる

```bash
dotnet run --project evals -- check
```

すべての `evals.json` の形式が正しく、ハーネスが実行できる内容であることを確かめる。
通常の流れの中ではなく、`evals.json` を編集した後に実行する。
