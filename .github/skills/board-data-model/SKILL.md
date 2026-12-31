---
name: board-data-model
description: Minimal Board Editor の基板データモデル（内部単位、座標系、レイヤー、図面要素、一時リストと Undo/Redo）。図面要素・座標・寸法・レイヤーを扱う機能の実装やレビュー時に使う。
---

# Minimal Board Editor の基板データモデル

## 単位

- 長さ（座標、線幅、半径、穴径など）は `0.0001 mm` 単位の `int` で保持する。`1 mm` は `10000`。
- 角度は `0.1 度` 単位の `int` で保持し、`0` 以上 `3600` 未満に正規化する。
- 単位の変換は、画面表示、入力、ファイル出力との境界でだけ行う。内部の計算は整数単位のまま行う。
- ユーザーが入力した寸法は `LengthString.ToDouble` で mm に換算してから `10000` を掛ける。`LengthString.ToDouble` は `inch`、`mil`、`cm`、`mm` の接尾辞と、`LengthString.Unit` で選ばれた表示単位を解釈する。
- 寸法の上限・下限・既定値には、対象の図面要素クラスの定数（例: `MbeObjLine.MIN_LINE_WIDTH`、`MbeObjLine.MAX_LINE_WIDTH`、`MbeObjLine.DEFAULT_LINE_WIDTH`）を使う。同じ値を別の場所で定義しない。

## 座標系

座標系は次の4つで、`MbeView` の変換メソッドを使って変換する。

| 座標系 | 内容 | 変換 |
| --- | --- | --- |
| クライアント座標 | `MbeView` のクライアント領域のピクセル座標。Y 軸は下向き | `ClientToVw` で仮想ウィンドウ座標へ |
| 仮想ウィンドウ座標 | スクロール位置を加味したピクセル座標。Y 軸は下向き | `VwToReal` / `RealToVw` で実座標と相互変換 |
| 実座標 | 基板上の座標。`0.0001 mm` 単位で、Y 軸は上向き | `RealToDraw` で描画座標へ |
| 描画座標 | `Graphics` に渡す座標。実座標を縮小率で割り、Y の符号を反転したもの | ― |

- 図面要素の位置は実座標で保持する。
- マウス位置から実座標を得る場合は、クライアント座標を `ClientToVw`、`VwToReal` の順に変換する。
- 実座標上の矩形には `Rectangle` ではなく `MbeRect` を使う。`MbeRect` は2点で矩形を表し、`LT` が左上（X が小さく Y が大きい点）、`RB` が右下になるように正規化される。

## レイヤー

- 図面要素のレイヤーは `MbeLayer.LayerValue` で表す。`LayerValue` は `ulong` のビット値で、複数レイヤーの集合（可視レイヤーなど）は `ulong` のビットマスクで表す。
- 配列の添え字と描画順には `MbeLayer.LayerIndex` を使う。`LayerValue` と `LayerIndex` を相互に代入しない。
- レイヤー名と値の変換には `MbeLayer.GetLayerName` と `MbeLayer.GetLayerValue` を使う。
- 部品面か半田面かの判定には `MbeLayer.IsComponentSide` を、面の反転には `MbeLayer.Flip` を使う。ビット値を直接調べて判定しない。
- 複数レイヤーの組み合わせには、`MbeLayer.PatternFilmLayer` のような `MbeLayer` の定義を使う。

## 図面要素

- 図面要素は抽象クラス `MbeObj` の派生クラス（`MbeObjLine`、`MbeObjArc` など）で表す。種類の判定には、型チェックではなく `Id()` が返す `MbeObjID` を使う。
- 図面要素の種類を追加する場合は、`MbeObjID` に値を追加し、`Id()`、`Duplicate()`、`Draw()`、`GenerateCamData()`、`RdMb3()`、`WrMb3()` を実装する。`Duplicate()` はコピーコンストラクタで実装し、コピーコンストラクタでは `base(...)` を呼んで `MbeObj` のメンバーを複製する。
- プロパティの setter では値を範囲内に収める。範囲外の値が設定された場合は上限または下限に置き換え、例外は投げない。

## 図面リストと Undo/Redo

`MbeDoc` は図面要素をメインリスト（`MainList`）と一時リスト（`TempList`）で管理し、操作カウント（`opCount`）で Undo/Redo を実現している。

- 図面要素を選択すると、`Duplicate()` で複製した要素が一時リストに入り、メインリストの元の要素の `DeleteCount` に現在の操作カウントが設定される。選択中の図面要素を編集する場合は一時リストの要素を変更し、メインリストの要素を直接変更しない。
- 一時リストの要素を変更したら、`MbeDoc` 内では `tempModified = true`、`MbeView` からは `Document.TempModified = true` を設定する。設定しないと、変更が確定されずに破棄される。
- 一時リストの変更は `ReleaseTemp()` で確定する。新しい要素をメインリストへ直接追加する場合は `AddToMain()` を使う。
- メインリスト・一時リストへの追加と削除、操作カウントの増減は、`MbeDoc` の既存メソッドを通して行う。図面要素の削除や復元のために、`AddCount` と `DeleteCount` を `MbeDoc` の外から直接変更しない。
- 削除されていない要素かどうかは `DeleteCount < 0` で判定する。`DeleteCount == -1` で判定しない（ネットリスト作成や DRC で、一時的に `-1` 以外の負の値を使うため）。
