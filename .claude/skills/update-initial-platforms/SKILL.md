---
name: update-initial-platforms
description: dev-container-feature-development の初期値（init-repository が新しい Features リポジトリに書く test-feature.yaml の baseImage と RUNNERS）と、プラグイン内の例のイメージ名を、上流の最新に合わせて更新する。Ubuntu や Debian の新しいリリース、devcontainers/base の新しいイメージやメジャー バージョン、GitHub ホステッド ランナーの新しい Ubuntu 版や、新しいアーキテクチャのホステッド Linux ランナーが出たとき、またはユーザーが初期値の確認や更新を求めたときに使う。既存の Features リポジトリの一覧は変えない。
---

# 初期値の更新

dev-container-feature-development の初期値を上流の最新に合わせる。初期値は、ワークフロー雛形 `plugins/dev-container-feature-development/skills/init-repository/assets/workflows/test-feature.yaml` の `baseImage` と `RUNNERS` だけに書いてある。選び方は `plugins/dev-container-feature-development/skills/feature-authoring/references/supported-platforms.md` の「Initial values」節に従う。ランナーのラベルは Ubuntu LTS の版で固定しているので、このスキルで更新する。対象アーキテクチャ（`RUNNERS` のキー）は、GitHub がホステッド ランナーを提供するアーキテクチャから選んでいるので、このスキルで差を調べて報告する。足すか外すかはユーザーが決め、決まるまでは書き換えない。アーキテクチャを変えると、`architectures.json` の例や本文の列挙（「amd64 と arm64」など）も直すことになるためである。ユーザーが変えると決めたら、7 節の手順で直す。

対象のディストリビューションは、各 Features リポジトリが自分のテスト ワークフローで決める。初期値を変えても既存のリポジトリには届かない。`init-repository` を再実行したときに、初期値との差が計画に情報として出るだけである。

このスキルは作業ツリーの変更と検証までを行う。コミット、プッシュ、プル リクエストの作成は、ユーザーの指示を待つ。各手順で想定外の結果になった場合や、判断に迷う置き換えがある場合は、先へ進まずに報告する。

## 1. 上流の最新を調べる

取得や解析の失敗を「新しい版がない」と取り違えないよう、コマンドはパイプでつながず 1 つずつ実行し、`curl` や `jq` が失敗したら中断して報告する。取得したファイルは `Temp/` に置く（`mkdir -p Temp`）。

1. **Ubuntu LTS**

   ```bash
   curl -fsS --retry 3 -o Temp/meta-release-lts https://changelogs.ubuntu.com/meta-release-lts
   awk '/^Dist:/ { dist = $2 } /^Version:/ && /LTS/ { split($2, p, "."); print p[1] "." p[2], dist }' Temp/meta-release-lts
   ```

   最後の 2 行が最新と 1 つ前の LTS（版とコードネーム）。出力が 2 行未満なら、ファイルの形式が変わったものとして中断して報告する（`awk` は一致しなくても成功で終わる）。`Supported:` フィールドはアップグレードの提供可否であり、リリース済みかどうかではないので判断に使わない。

2. **Debian stable と oldstable**（`<suite>` を `stable`、`oldstable` にしてそれぞれ実行）

   ```bash
   curl -fsS --retry 3 -o Temp/debian-<suite>-Release https://deb.debian.org/debian/dists/<suite>/Release
   grep -E '^(Version|Codename):' Temp/debian-<suite>-Release
   ```

   `Version` のメジャー番号（`13.1` なら `13`）とコードネームを使う。`Version` と `Codename` の 2 行がそろわなければ、中断して報告する。

3. **devcontainers/base のタグ**

   ```bash
   curl -fsS --retry 3 -o Temp/mcr-base-tags.json https://mcr.microsoft.com/v2/devcontainers/base/tags/list
   jq -r '.tags[]' Temp/mcr-base-tags.json > Temp/mcr-base-tags.txt
   grep -E '^[0-9]+-ubuntu[0-9]+\.[0-9]+$' Temp/mcr-base-tags.txt
   ```

   手順 1.1 の Ubuntu 版それぞれについて、`<major>-ubuntu<version>` があるもののうち `<major>` が最大のタグを選ぶ。Ubuntu 版と Debian 版はバージョン番号が別々なので、Debian の variant のタグにない `<major>` があっても、提供が打ち切られたわけではない。該当するタグがない Ubuntu 版（リリース直後で未公開）は含めず、その旨を最後に報告する。選んだタグが 1 つも無ければ、`devcontainers/base` のイメージを 1 つ以上含めるという原則を満たせないので、中断して報告する。

4. **GitHub ホステッド ランナー**

   [GitHub-hosted runners のリファレンス](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)の、標準ランナーの表（パブリック リポジトリ用とプライベート リポジトリ用）を読む。雛形の `RUNNERS` の全アーキテクチャについて、両方の表にラベルがそろう Ubuntu LTS 版のうち最新のものを 1 つ選び、全キーをその版のラベルにする（例: `ubuntu-24.04` と `ubuntu-24.04-arm`）。あるアーキテクチャにだけ新しい版のラベルがあっても、そのキーだけを新しい版にしない。プレビューやベータと書かれたラベルは数えない。

   雛形の `RUNNERS` のどれかのキーについてラベルを選べなければ（GitHub がそのアーキテクチャの標準ランナーを外した、表の形式が変わって読めない、など）、中断して報告する。そのキーを外すかはユーザーが決め、外すと決めたら 7 節に進む。

   両方の表に Linux の標準ランナーがあるアーキテクチャを拾い、雛形の `RUNNERS` のキーと比べる。差があれば最後に報告する（書き換えない）。片方の表にしか無いアーキテクチャも、別に報告する。

5. 結果を雛形の `baseImage` と `RUNNERS` と比べる。どちらも一致していれば、更新は不要と報告する。手順 1.3 で含められなかった Ubuntu 版と、手順 1.4 のアーキテクチャの差も、このとき報告する。確認した日付を残すかをユーザーに尋ね、残すなら、2 節のブランチを作って `supported-platforms.md` の日付だけを更新し、5 節の手順 5.1 だけを行って 6 節へ進む。残さないなら、ここで終わる。

## 2. ブランチを作る

- `git status --porcelain` が空であること。空でなければ中断して報告する。
- `git fetch origin` の後、`origin/main` から `chore/update-initial-platforms-<YYYYMMDD>` を作る。

## 3. 雛形を書き換える

- `baseImage` を、手順 1.1〜1.3 で調べた Debian、Ubuntu、devcontainers/base のタグを合わせた一覧にする。並びは `debian`、`ubuntu`、`mcr.microsoft.com/devcontainers/base` の順で、それぞれバージョンの昇順。イメージ名は `debian:<major>`、`ubuntu:<version>`、`mcr.microsoft.com/devcontainers/base:<major>-ubuntu<version>` とする。
- `RUNNERS` の各ランナーを、手順 1.4 で選んだラベルにする。キーとその並びは変えない。
- `plugins/dev-container-feature-development/skills/feature-authoring/references/supported-platforms.md` の「Last checked against upstream release information」の日付を今日にする。

## 4. 原則を確かめ、他の箇所を合わせる

1. 書き換えた雛形が、`plugins/dev-container-feature-development/skills/feature-authoring/references/supported-platforms.md` の「Principles」を満たすことを確かめる。`baseImage` のどのイメージもリリースのタグを持つ（`latest` やタグなしではない）こと、`mcr.microsoft.com/devcontainers/base` のイメージが 1 つ以上あること、`RUNNERS` のどのランナーも Ubuntu の版を名指しし（`ubuntu-latest` ではない）、異なるキーが同じランナーを指していないことである。あわせて、`RUNNERS` が JSON として読めることを確かめる。actionlint は `env` の文字列の中身を見ないので、壊れていても CI は通り、雛形から作った全リポジトリの `targets` ジョブが落ちる。

   ```bash
   awk 'section && NF && match($0, /^ */) && RLENGTH <= indent { exit } section { print; next } /^ *RUNNERS: \|$/ { section = 1; match($0, /^ */); indent = RLENGTH }' plugins/dev-container-feature-development/skills/init-repository/assets/workflows/test-feature.yaml > Temp/runners.json
   jq -e 'type == "object" and length > 0 and all(.[]; type == "string") and ([.[]] | length == (unique | length))' Temp/runners.json
   ```

   `jq` が `true` を出さなければ、中断して報告する。
2. プラグインと rules に書かれたイメージ名、リリース番号、ランナー名を洗い出す。

   ```bash
   git grep -n -E -e '\b(ubuntu:[0-9]{2}\.[0-9]{2}|debian:[0-9]+)\b' -e 'mcr\.microsoft\.com/devcontainers/base:[A-Za-z0-9._-]+' -e '\b(Ubuntu [0-9]{2}\.[0-9]{2}|Debian [0-9]{1,2})\b' -e '\bubuntu-[0-9]{2}\.[0-9]{2}' -- plugins/dev-container-feature-development .claude/rules
   ```

   雛形 `test-feature.yaml` の `baseImage` と `RUNNERS` の行を除き（同じファイルのコメントの例は対象にする）、雛形の `baseImage` に無いイメージ、そこに無いリリース、`RUNNERS` 以外に書かれたランナー名を、次の規則で直す。

   | 箇所 | 置き換え方 |
   |---|---|
   | サンプルや説明の中で、外れたリリースを 1 つ使っている箇所 | 同じディストリビューションの、雛形に残っているうち最も古いリリースに置き換える（例: `debian:12` → `debian:13`）。説明の内容がそのリリース固有の事情に依存していれば、置き換えずに報告する |
   | 外れた devcontainers/base のイメージ（雛形の `devcontainer.json` を含む） | 雛形に残っている devcontainers/base のイメージのうち、最も新しいものに置き換える |
   | リリースを列挙した文 | 雛形のとおりに列挙し直す |
   | `RUNNERS` 以外に書かれたランナー名 | 消す。ランナー名は `RUNNERS` にだけ書く |

   直した後にもう一度実行し、残りが無いことを確かめる。

3. 手順 4.2 は書かれた名前しか見ず、列挙の漏れは見つけない。`plugins/dev-container-feature-development/skills/feature-authoring/examples/NOTES.md` の Limitations 節は雛形と突き合わせ、追加された版が漏れていれば直す。
4. 手順 4.2 はコードネームも見ない。外れたリリースのコードネーム（例: `Bookworm`）で `plugins/dev-container-feature-development` と `.claude/rules` を検索し、見つかれば直す。
5. `architectures.json` の例（`feature-testing` の「Architectures and CI」節、`test-feature.yaml` 雛形のエラー メッセージ、`init-repository` の本文）は、アーキテクチャを変えないときは直す必要がない。変えるときは 7 節で直す。

## 5. 検証とバージョン

1. `claude plugin validate --strict plugins/dev-container-feature-development` を実行する。変更したシェル スクリプトがあれば `shellcheck` も実行する。
2. `plugins/dev-container-feature-development/.claude-plugin/plugin.json` の `version` のマイナー バージョンを上げる（パッチは 0 に戻す）。ただし、このブランチで既に `origin/main` より上がっていれば、そのままにする。日付だけを変えたときは上げない。プラグイン利用者に届けたい変更ではないためである。

## 6. 報告

次を報告する。

- 追加・削除したイメージと、変更したランナー
- 4 節で行った置き換えのうち、機械的でないもの
- まだ devcontainers/base に variant がなく、含められなかった Ubuntu 版（公開後にこのスキルを再実行すれば追加される）
- 手順 1.4 で見つけた、GitHub の Linux 標準ランナーのアーキテクチャと雛形の `RUNNERS` のキーとの差、および片方の表にしか無いアーキテクチャ（足すかどうかはユーザーが決め、決めたら 7 節で直す）
- 次に行うこと: コミットとプル リクエストの作成（指示があれば行う）。既存の Features リポジトリの一覧は変わらない。各リポジトリで一覧を変えるかどうかはそのリポジトリが決める。`/dev-container-feature-development:init-repository` を再実行すれば、初期値との差が計画に出る。

## 7. 対象アーキテクチャを変えると決めたとき

手順 1.4 や 6 節の報告を受けて、ユーザーが雛形の対象アーキテクチャを足すか外すと決めたときに行う。2 節のブランチ（まだ無ければ作る）で、次をまとめて直す。

1. 雛形 `test-feature.yaml` の `RUNNERS` のキー。ランナーは、変えた後の全キーについて、手順 1.4 の基準でラベルを選び直す。足すアーキテクチャのラベルが古い Ubuntu 版にしか無ければ、既存のキーのラベルもその版に揃う。
2. `supported-platforms.md` の「Initial values」の Runners の行のうち、特定のアーキテクチャに触れている文（「Arm64 runners have no `latest` label」など）と、「Architecture names」の表。表には足すアーキテクチャの行を足すだけで、外すアーキテクチャの行は消さない。以前の初期値からそのアーキテクチャを取り込んだリポジトリが、表に頼っているためである。足すアーキテクチャの `uname -m` の値は、そのアーキテクチャの Linux カーネルが報告する値を一次資料で確かめる。確かめられなければ、中断して報告する。
3. `architectures.json` の例（`feature-testing` の「Architectures and CI」節、`test-feature.yaml` 雛形のエラー メッセージ、`init-repository` の本文）。
4. 本文や例の、アーキテクチャの列挙。次で洗い出し、雛形のキーに合わせる。`install.sh` の例の `uname -m` の分岐も対象にする。「Architecture names」の表の行は、2 のとおり消さない。

   ```bash
   git grep -n -i -E '\b(amd64|arm64|x86_64|aarch64)\b' -- plugins/dev-container-feature-development .claude/rules
   ```

その後、3 節、4 節、5 節を行い、6 節で報告する。2 節のブランチは作り直さない。3 節の「キーとその並びは変えない」は 7.1 で変えた後のキーについて読み、ランナーは 7.1 で選んだラベルにする。手順 1.4 で中断してここへ来たときも、手順 1.1〜1.3 の結果は 3 節で反映する。
