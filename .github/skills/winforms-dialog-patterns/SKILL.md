---
name: winforms-dialog-patterns
description: Minimal Board Editor の Windows Forms ダイアログの実装パターン（OK/Cancel、入力値の検証とエラー表示、値の受け渡し、ユーザー設定、MyStandard リスト、メッセージボックス）。設定ダイアログやプロパティ編集ダイアログの追加・修正・レビュー時に使う。
---

# Minimal Board Editor のダイアログ実装パターン

## OK と Cancel

- OK ボタンは `IDOK`、Cancel ボタンは `IDCANCEL` という名前にする。フォームの `AcceptButton` に `IDOK` を、`CancelButton` に `IDCANCEL` を設定する。
- `IDCANCEL` の `DialogResult` プロパティに `DialogResult.Cancel` を設定し、Cancel 用のイベントハンドラーは書かない。
- `IDOK` の `DialogResult` プロパティは設定しない。`IDOK` のクリックイベントで入力値を検証し、検証に成功したときだけ `DialogResult = DialogResult.OK` を設定してダイアログを閉じる。
- リストのダブルクリックなど、OK と同じ動作を複数のイベントから行う場合は、OK 処理を `DoOnOK()` にまとめて各イベントから呼び出す。

## 入力値の検証とエラー表示

- 入力値の検証は、`bool` を返す `CheckInputValue()` にまとめる。すべての入力欄を検証し、最初のエラーで処理を打ち切らない。
- 不正な値が入力された欄は、`BackColor` を `MbeColors.ColorInputErr` にして示す。エラーメッセージのダイアログは表示しない。
- 入力欄の元の背景色は `FormLoad` で `colorTextBack` フィールドに保存し、入力欄の `TextChanged` イベントで `BackColor` を `colorTextBack` に戻す。
- 入力値の範囲は、ラベルに `String.Format("({0:##0.0###} - {1:##0.0###}mm)", min, max)` の形式で表示する。
- 現在の値をコントロールに表示する処理は `SetValueToCtrl()` にまとめる。

## 値の受け渡し

- ダイアログの入力値と出力値は、ダイアログのプロパティで受け渡す。コントロールのアクセス修飾子は `private` のままにする。
- ダイアログのプロパティの setter で値を範囲内に収める。検証では、入力値をプロパティに設定し、設定後の値が入力値と異なればエラーにする。
- 呼び出し側は、`ShowDialog()` の前に現在の値をダイアログのプロパティに設定し、戻り値が `DialogResult.OK` のときだけプロパティから値を読み戻す。
- プロパティ編集ダイアログを表示するメソッドは `bool` を返し、値を変更した場合に `true` を返す。呼び出し側は `true` のときだけ変更を確定し、再描画する。

## ユーザー設定と MyStandard リスト

- ユーザー設定は `Properties.Settings.Default` で読み書きする。ダイアログの `FormLoad` では、設定を読む前に `Properties.Settings.Default.Reload()` を呼ぶ。この呼び出しは `#if !MONO` で囲む。
- 設定の保存（`Properties.Settings.Default.Save()`）は、OK 処理の中で検証に成功した後に行う。Cancel 時は保存しない。
- よく使う値の一覧（MyStandard リスト）は、`MbeMyStd` の派生クラス（`ArcInfo`、`GridInfo` など）を `listBoxMyStandard` に入れて管理する。設定への保存には `MbeMyStd.SaveMyStdInfoArray` を、読み込みには `MbeMyStd.LoadMyStdInfoArray` を使う。
- MyStandard リストに値を追加する場合は、入力値を検証し、`Equals` で同じ値がリストにないことを確かめてから追加する。

## メッセージボックス

- メッセージボックスは `MessageBox.Show` で表示する。タイトルは、エクスポートや DRC など特定の機能に関するものはその機能名（例: `"Export Gerber"`、`"DRC"`）、それ以外は `"MBE"` にする。
