# Screenshot Sorter

FFXIV標準のスクリーンショットを撮影時の状態で振り分けるDalamudプラグインです。

| 撮影時の状態 | 保存先 |
| --- | --- |
| グループポーズ中 | ゲームの元の保存先 |
| UI非表示中 | ゲームの元の保存先 |
| どちらでもない | 指定した別フォルダー |

## 使い方

1. `/screenshotsorter` またはプラグイン設定を開きます。
2. 通常UIで撮影したスクリーンショットの移動先を、ローカルの絶対パスで入力します。
3. 「自動振り分けを有効にする」をオンにします。
4. FFXIV標準の撮影機能で撮影します。保存が完了すると、条件に応じてそのファイルを移動します。

初期状態では自動振り分けは無効です。存在しない移動先フォルダーは最初の移動時に作成します。同名のファイルは上書きせず、別名にして保存します。移動先に元の保存先と同じフォルダー、ネットワークパス、リンクされたフォルダーは指定できません。過去のスクリーンショットは変更しません。

撮影時の状態で判断するため、撮影直後にUIを戻しても振り分け条件は変わりません。連続撮影で保存結果と撮影時の状態を対応付けられない場合は、対象の画像を元の場所に残します。移動失敗時は元ファイルを残して停止します。設定画面で再開すると、次の撮影から処理します。コピー完了後に元ファイルを削除できなかった場合は、両方を残して表示します。

画像に映った文字・ログ・ツールは解析しません。グループポーズ中にログが映っている場合や、UIを非表示にしてもツールの表示が残る場合、そのスクリーンショットは元の場所に残ります。ReShade、Steam、Windows等の別の撮影機能は対象外です。

「設定」の右にある「コマンド」タブで `/screenshotsorter` の説明を確認できます。右端のアイコンを押すとコマンドをコピーできます。

## 言語

設定画面の「言語設定」で日本語・English・Deutsch・Français・한국어・简体中文・繁體中文を選べます。初回のみゲーム言語、Dalamud言語、Englishの順で決定します。手動選択は次回起動後も保持します。本プラグインはゲームデータの独自翻訳を行いません。

## English

Screenshot Sorter moves newly captured FFXIV screenshots to a chosen folder when **neither Group Pose nor hidden game UI** is active. It keeps screenshots from Group Pose or hidden UI in the game's original folder. Open `/screenshotsorter`, enter a local absolute destination, and enable sorting. When overlapping captures make it unclear which screenshot belongs to a UI state, the files stay in their original folder. Existing files are never sorted and name collisions never overwrite files. Screenshot Sorter does not inspect the image for overlays or logs.

The Commands tab next to Settings shows `/screenshotsorter`. Click the copy icon to copy the command without running it.

## License and support

Copyright © 2026 Roxyz0501. MIT License. Optional support: [Ko-fi](https://ko-fi.com/roxyz0501).
