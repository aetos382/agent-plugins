# TODO

メンテナー向けのメモ。
配布物には入らない（プラグイン利用者に届くのは `plugins/roslyn-analyzer/` だけ）。

## 層 2 — アナライザーをチェックするアナライザー

`Microsoft.CodeAnalysis.Analyzers` を補完する NuGet パッケージ。
あちらが既に報告するものは決して重複して見ない。
範囲は「1 つのコンパイルから見えるもの」。

- 1 つのプロジェクトのディスクリプタでリテラル文字列と resx が混在している
- `category` 引数と、ID の番号が表すカテゴリの不一致。番号とカテゴリの対応は、AnalyzerReleases の `### New Rules` の行から読める
- 出荷した診断のカテゴリの変更。`### Changed Rules` の行で、新しいカテゴリと古いカテゴリが違うものを報告する。カテゴリを変えたいときは、診断を削除して、新しい ID で足し直す
- 英字だけでないカテゴリ名。`DiagnosticCategories.cs` の定数の値と、AnalyzerReleases の行を見る（補助ツールは、`next-id` に渡された名前しか見ない）
- 接頭辞の不揃い。ID の定数と、AnalyzerReleases の行を見る（補助ツールは、定数どうししか比べず、接頭辞の違う行は無視する）
- ディスクリプタのフィールド名と ID 定数名の不一致
- ID の重複。RS1019 と重なりそうなので、試して、重なっていれば外す
- `DiagnosticIds.cs` か `SuppressionIds.cs` に、`const string` でないフィールドがある（補助ツールは見ない）
- 抑制の ID の形と番号。連番は 0001 からなので `ABCS0000` は誤り（補助ツールは見ない）
- report しているのに `SupportedDiagnostics` に載っていないディスクリプタ。RS1005 と重なりそうなので、試して、重なっていれば外す
- プロジェクトの他のディスクリプタと形の違う `helpLinkUri`
- 日本語のリソースの句読点。詳細は下の「日本語のリソースの句読点」にある

### 日本語のリソースの句読点

RS1031、RS1032、RS1033 の句読点の検査に当たるものを、日本語の文字列に対して行う。
「.」の代わりに「。」を判定する。

| 文字列 | 決まり | 元の規則 |
| --- | --- | --- |
| タイトル | 1 つの文だけで、「。」で終わらない | RS1031 |
| メッセージ | 1 つの文なら「。」で終わらず、複数の文なら「。」で終わる | RS1032 |
| 説明 | 「。」などの句読点で終わる | RS1033 |

対象は、カルチャが `ja` か `ja-JP` の resx すべて。

- サテライト: `Resources.ja.resx` と `Resources.ja-JP.resx`
- ニュートラル: `NeutralLanguage` が `ja` か `ja-JP` のプロジェクトの `Resources.resx`

元の規則では足りないことを、5.9.0 のビルドで確かめた。

- RS1032 と RS1033 は、`Resources.ja.resx` に規則に反する文字列があっても何も報告しない。
- ニュートラルの `Resources.resx` が日本語のとき、RS1032 は「。」を文の区切りとも末尾の句読点とも見なさない。RS1033 は、「。」で終わる説明に警告を出す。

`Microsoft.CodeAnalysis.ResxSourceGenerator` は、既定でサテライトも含むすべての resx を `AdditionalFiles` に入れるので、アナライザーから読める。
サテライトかどうかは、メタデータの `WithCulture` で分かる。

未決:

- 説明の末尾に、「。」のほかに何を認めるか（「！」「？」など）。
- 「」や（）の中の「。」を、文の区切りと見なすか。

### 追加の候補

`Microsoft.CodeAnalysis.Analyzers` の規則と、aetos382 のアナライザーやソース ジェネレーターのコードを見比べて挙げた。
作る前に、`Microsoft.CodeAnalysis.Analyzers` が報告しないことを試して確かめる。

| 候補 | 実例 |
| --- | --- |
| A. インクリメンタル ジェネレーターの途中の値に、中身で比較できない型（`HashSet<T>`、`IReadOnlyList<T>` など）が入っている。キャッシュが効かなくなる | BlueBlaze の `CommandSourceGenerator` と `ParseResult` |
| B. `CompilationProvider` をそのまま出力につないでいる。編集のたびに出力を作り直す | BlueBlaze の `CommandSourceGenerator` |
| C. ノードやシンボルごとの処理の中で、型の検索を毎回やり直している。`RegisterCompilationStartAction` で 1 回にできる | EventSourceToolkit の `EventSourceClassSignatureAnalyzer` と `EventSourceMethodSignatureAnalyzer` |
| D. `CodeFixProvider` に `[ExportCodeFixProvider]` が無い | EventSourceToolkit の `EventListenerCodeFixProvider`（作りかけ） |
| E. `FixableDiagnosticIds` などで、初期化していない `ImmutableArray<T>` を返している | 同上 |
| F. `Diagnostic.Create` に渡す引数の数と、メッセージの `{0}` の数が合わない | なし |
| G. ニュートラルとサテライトの resx で、プレースホルダーや文字列の有無が違う | なし |

最初に作るなら F と G、練習には D と E が向く。A は、比較できる型かどうかの判定が難しいので後にする。

### 分類と確認

一般的な真実と、このプラグインの流儀を分けること。
混在と `SupportedDiagnostics` 未登録はどこでも欠陥だが、カテゴリごとに番号を分けるのはこちらの意見なので `.editorconfig` の analyzer option でオプトインにする。

副次的な効果として、規約が実行可能な仕様になる。
evals の採点を、正規表現の照合ではなく「このアナライザーが何も報告しない」に置き換えられる。

RS1007 は、文字列を直接書いたディスクリプタを報告するが、既定で無効である（5.9.0 の同梱文書で確認）。
既定の設定では混在を報告しないので、混在の検査は冗長ではない。

## 層 3 — doctor スキル

どのアナライザーからも見えないもの向け。

- `helpLinkUri` が指すページが実在するか
- `Microsoft.CodeAnalysis.Analyzers` がそもそも参照されていない。層 2 自身の盲点であり、層 3 が必要な理由
- ドキュメント ディレクトリの形
- git リモートからドキュメント URL を組み立てられるか

層 2 を先に作る。
層 3 の範囲は層 2 が何を拾うかに依存するが、逆向きの依存は無い。
どちらも `add-diagnostic` の規約が固まってから着手する。その規約が仕様そのものだから。

## resx の保守 — 大半はこのプラグインの仕事ではない

3 つ欲しいものがあり、Roslyn の話なのは 1 つ目だけ。

1. リテラル文字列と resx が混在しているディスクリプタを見つけ、resx に統一する
2. 全ての resx グループについて、全カルチャ ファイルに全 ID が揃っているかを確認し、両方向の欠落を埋める。中立ファイルにあってサテライトに無い ID と、サテライトにしか無い孤児
3. 既存の resx グループに新しい言語を追加する

2 と 3 はローカライズされたリソースを持つあらゆる .NET プロジェクトに当てはまるので、このプラグインには属さない。
1 は分割される。検出は層 2 か層 3、変換そのものは 2 と 3 と同じ場所。

2 を作る価値があるのは、コンパイラが何も言わないから。
実測: `Resources.resx`（Alpha, Beta）と `Resources.fr.resx`（Alpha, Gamma）を持つプロジェクトは、`AnalysisLevel=latest-all` と `WarningLevel=9999` の下でも警告ゼロでビルドされる。
欠落したエントリは実行時に中立言語へフォールバックし、孤児は誰も参照できない `fr/*.resources.dll` に入って出荷される。

これらを別プラグインに出す場合、補助ツールから流用できるのは、`AddResxEntriesCommand` の、既存の内容を保ち、インデントを合わせて resx に書き込む部分だけである（足す行の改行は LF）。
受け付ける文字列の名前、並び順、`ProjectInfo` の resx ファイルの検出は、`add-diagnostic` の決まりに合わせてある。
重複させる、共有パッケージに切り出す、1 つのツールを NuGet パッケージにして両プラグインから使う、のいずれか。未決。
