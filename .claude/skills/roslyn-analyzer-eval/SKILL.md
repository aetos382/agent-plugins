---
name: roslyn-analyzer-eval
description: This skill should be used when the user asks to "run a roslyn-analyzer eval", "roslyn-analyzer の eval を回す", "評価を実行", or names an eval case to try. Runs the cases under dev/roslyn-analyzer/evals with `claude plugin eval` and reads the result.
argument-hint: <ケースの名前。省略すると一覧を出す>
allowed-tools: Read, Glob, Grep, Bash
disable-model-invocation: true
---

# roslyn-analyzer の eval

evals が何で、どう書くかは `dev/roslyn-analyzer/evals/README.md` にある。先に読む。

## 1. ケースを選ぶ

ユーザーがケースを指定していなければ、`dev/roslyn-analyzer/evals/*/*/case.yaml` の `name` と `description` を一覧にして示し、どれを実行するかを尋ねる。

## 2. 実行する

README の「実行」にあるコマンドを、`--case` にケースの名前を付けて、バックグラウンドで実行する。

## 3. 結果を読む

README の「結果を読む」の順に読み、通った数だけでなく、読んで分かったことを報告する。
1 回の実行から得たことは手がかりとして扱う。スキルを直すのは、同じ問題を文書そのもので確かめられたときだけにする。
