# TODO

メンテナー向けのメモ。
配布物には入らない（プラグイン利用者に届くのは `plugins/roslyn-analyzer/` だけ）。

アナライザーをチェックするアナライザーは、[aetos382/MetaAnalyzers](https://github.com/aetos382/MetaAnalyzers) で作る。
検査の候補は、同リポジトリの `TODO.md` にある。

## evals の採点

MetaAnalyzers ができると、`add-diagnostic` の規約が実行可能な仕様になる。
evals の採点を、正規表現の照合ではなく「MetaAnalyzers が何も報告しない」に置き換えられる。

## doctor スキル

どのアナライザーからも見えないもの向け。

- `helpLinkUri` が指すページが実在するか
- `Microsoft.CodeAnalysis.Analyzers` がそもそも参照されていない。MetaAnalyzers だけでは気づけないので、doctor スキルが必要になる
- ドキュメント ディレクトリの形
- git リモートからドキュメント URL を組み立てられるか

MetaAnalyzers を先に作る。
doctor スキルの範囲は MetaAnalyzers が何を拾うかに依存するが、逆向きの依存は無い。
どちらも `add-diagnostic` の規約が固まってから着手する。その規約が仕様そのものだから。

## resx の保守 — 大半はこのプラグインの仕事ではない

3 つ欲しいものがあり、Roslyn の話なのは 1 つ目だけ。

1. リテラル文字列と resx が混在しているディスクリプタを見つけ、resx に統一する
2. 全ての resx グループについて、全カルチャ ファイルに全 ID が揃っているかを確認し、両方向の欠落を埋める。中立ファイルにあってサテライトに無い ID と、サテライトにしか無い孤児
3. 既存の resx グループに新しい言語を追加する

2 と 3 はローカライズされたリソースを持つあらゆる .NET プロジェクトに当てはまるので、このプラグインには属さない。
1 は分割される。検出は MetaAnalyzers か doctor スキル、変換そのものは 2 と 3 と同じ場所。

2 を作る価値があるのは、コンパイラが何も言わないから。
実測: `Resources.resx`（Alpha, Beta）と `Resources.fr.resx`（Alpha, Gamma）を持つプロジェクトは、`AnalysisLevel=latest-all` と `WarningLevel=9999` の下でも警告ゼロでビルドされる。
欠落したエントリは実行時に中立言語へフォールバックし、孤児は誰も参照できない `fr/*.resources.dll` に入って出荷される。

これらを別プラグインに出す場合、補助ツールから流用できるのは、`AddResxEntriesCommand` の、既存の内容を保ち、インデントを合わせて resx に書き込む部分だけである（足す行の改行は LF）。
受け付ける文字列の名前、並び順、`ProjectInfo` の resx ファイルの検出は、`add-diagnostic` の決まりに合わせてある。
重複させる、共有パッケージに切り出す、1 つのツールを NuGet パッケージにして両プラグインから使う、のいずれか。未決。
