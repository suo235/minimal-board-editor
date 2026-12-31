---
name: coding-conventions
description: Minimal Board Editor の C# コーディング規約（書式、命名、コメント、XML ドキュメントコメント、ファイル構成）。C# コードの追加・修正・レビュー時に使う。
---

# Minimal Board Editor のコーディング規約

## ファイル

- `.cs` ファイルは BOM 付き UTF-8 で保存する。
- 名前空間は `mbe` とする。`using` は名前空間宣言の前に置く。
- フォームのクラス名は `Form` で終える（例: `SetArcForm`）。レイアウトとイベント接続はデザイナー生成の `*.Designer.cs` に、処理はフォーム本体の `*.cs` に書く。
- 1つのクラスを `partial` で複数ファイルに分ける場合、ファイル名は `クラス名.役割.cs` とする（例: `MbeView.Draw.cs`、`MbeView.Prop.cs`）。
- ファイル先頭の著作権ヘッダーは削除しない。

## 書式

- インデントはタブを使う。
- 名前空間、型、メソッド、プロパティの開始波括弧は次の行に置く。
- `if`、`for`、`foreach`、`while`、`switch`、`else`、`try` の開始波括弧は同じ行に置く。`else` は閉じ波括弧と同じ行に置く（`} else {`）。`catch` は閉じ波括弧の次の行に置く。

```csharp
if (n >= MIN_VALUE) {
	value = n;
} else {
	err = true;
}

try {
	d = Convert.ToDouble(str);
}
catch {
	return errorValue;
}
```

- `if` 文の本体は波括弧で囲む。ただし、本体が `return`、`continue`、`break`、`throw` のいずれか1文だけで、条件と同じ行に書く場合は、波括弧を省略してよい（`if (IsPositionLocked(obj)) continue;`）。
- 制御文のキーワードと `(` の間には空白を1つ置く（`if (`、`for (`）。
- メソッドの宣言と呼び出しでは、引数を区切るコンマの後に空白を1つ置く。コンマの前には空白を置かない（`obj.Rotate90(selectedOnly, ptCenter);`、`protected ReadCE3.RdStatus RdMb3Member(string str1, string str2, ReadCE3 readCE3)`）。
- 処理が `return` 1文だけの `get` アクセサーは1行で書く（`get { return lineWidth; }`）。
- 書式付き文字列は `String.Format` で作る。文字列補間（`$"..."`）は使わない。
- ローカル変数は型を明示して宣言する。`var` は使わない。

## 命名

- 型、メソッド、プロパティ、enum の型名は `PascalCase`。
- フィールド、引数、ローカル変数は `camelCase`。フィールドに `m_` や `_` などの接頭辞は付けない。
- フィールドにはアクセス修飾子を明示する。
- 定数は `UPPER_SNAKE_CASE`（例: `DEFAULT_LINE_WIDTH`）。
- イベントハンドラーは `On` + 対象・イベント名とする（例: `OnOK`、`OnTextWidthChanged`）。デザイナーが既定で生成する `buttonAdd_Click` 形式の名前は使わない。

## コメント

- コメントは日本語で書く。自明な処理にはコメントを書かない。
- 行コメントは `//` の直後に空白を入れずに書く（`//MyStandard値のロード`）。

## XML ドキュメントコメント

- メソッド（コンストラクタを含む）を追加または変更したときは、XML ドキュメントコメントがなければ付ける。Visual Studio が自動生成する `*.Designer.cs` のメソッドは対象外とする。
- `<summary>` の開始タグと終了タグはそれぞれ独立した行に置き、本文は `/// ` に続けて1行で書く。本文の末尾に句点（`。`）は付けない。
- `<summary>` の本文は対象の種類に応じて次の形にする。

| 対象 | 形 | 例 |
| --- | --- | --- |
| コンストラクタ | `コンストラクタ`（コピーコンストラクタは `コピーコンストラクタ`） | `コンストラクタ` |
| 読み書きできるプロパティ | `〜の設定と取得` | `ライン幅の設定と取得` |
| 読み取り専用プロパティ | `〜の取得` | `グリッド間隔の取得` |
| 値を返すメソッド | `〜を返す` | `コピーできるかどうかを返す` |
| その他のメソッド | `〜する` または体言止め | `インデックスの初期化` |

- `<param>` と `<returns>` は、`///` の入力で生成される引数ごとのタグを残す。内容を書く場合、`<param>` は名詞句で書く。`<returns>` は `〜を返す` で結び、`bool` の場合は `true` を返す条件を書く（例: `選択されているときtrueを返す`）。
- 補足説明は `<remarks>` に書き、開始タグと終了タグはそれぞれ独立した行に置く。

```csharp
/// <summary>
/// カーソル位置のスナップ
/// </summary>
/// <param name="pt">探索する位置</param>
/// <returns>スナップ処理後の座標を返す</returns>
/// <remarks>
/// 範囲外のときは、valueを上限または下限に設定する
/// </remarks>
```
