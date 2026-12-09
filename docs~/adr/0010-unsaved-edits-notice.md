# 0010 Unity の未保存の変更は、編集のイベントで覚えたアセットだけを調べて知らせる

## 状況

Ctrl+S（File > Save）のあとも、マテリアルやアニメーターの編集がメモリにだけ残り、Shiori の一覧に出ないことがある。
Shiori の操作は先に書き出す（`UnitySaver`）ので記録は漏れないが、ユーザーには記録されないように見える。

## 選択

- 画面の上（ロックの帯の下）にお知らせを 1 行出す。かんたんモードと詳細モードで文言を分ける。
- 対象は、パスのある変更済みシーンと、`ObjectChangeEvents` の ChangeAssetObjectProperties / CreateAssetObject で
  覚えたアセット（GUID）のうち、どれかのオブジェクトが dirty なもの。覚えた GUID は `SessionState` に置き、
  ドメインリロードをまたぐ。書き出されたものと消えたものは調べたときに忘れる。

## 理由

- dirty なアセットを一度に得る API がなく、読み込み済みのオブジェクトを全部調べるのはアバターのプロジェクトでは重い。

## 捨てた案

- Ctrl+S でアセットも書き出す: Shiori を使わない場面でも Unity の標準の操作が変わり、頼まれていないファイルを書く。
- 読み込み済みオブジェクトを全部調べる（`Resources.FindObjectsOfTypeAll` と `EditorUtility.IsDirty`）: 重い。
