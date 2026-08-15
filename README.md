# NotifBlackout

Windows の通知(トースト / アクションセンター)を、画面共有・リモートデスクトップ・画面キャプチャからは見えなくし、自分のモニターでは通常どおり表示するタスクトレイ常駐アプリです。

## 仕組み

Windows 10 (2004以降) / 11 が提供する `SetWindowDisplayAffinity` API に `WDA_EXCLUDEFROMCAPTURE` を指定すると、そのウィンドウは:

- 自分のモニター上には普通に描画される
- DWM (Desktop Window Manager) がキャプチャ用の合成時にそのウィンドウを除外するため、`Windows.Graphics.Capture` を使う画面共有(Zoom / Teams / Discord / OBSなど大半のツール)やリモートデスクトップ(RDP)には映らない

これはパスワードマネージャーなどが機密情報を画面共有から隠すのに実際に使っている公式APIで、常駐アプリは以下だけを行います。

1. `SetWinEventHook` で `ShellExperienceHost.exe`(通知トースト・アクションセンターの描画プロセス)がウィンドウを作成/表示するイベントだけをイベント駆動で監視(ポーリングしないためアイドル時はほぼ0コスト)
2. 対象ウィンドウを見つけたら `SetWindowDisplayAffinity` を1回呼ぶだけ

WebView2やElectron相当の常駐GUIプロセスを持たず、素のWinFormsトレイアプリ+ネイティブAPI呼び出しのみなので、常駐メモリはおおよそ10〜20MB程度に収まります。

## 機能

- タスクトレイアイコン(インジケーター)をクリックするとその場でトグルパネルが開く
- **有効化**: 監視のON/OFF
- **スタートアップ(自動起動)**: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` にexeパスを登録/削除するだけの軽量な自動起動(管理者権限不要)
- 設定は `%AppData%\NotifBlackout\settings.json` に保存され、次回起動時に復元

## ビルド方法(Windows環境が必要です)

このアプリは Windows専用APIとWinFormsを使うため、Windows上で .NET SDKを使ってビルドしてください。

1. [.NET 8 SDK](https://dotnet.microsoft.com/download) をインストール
2. このフォルダで以下を実行:

```powershell
dotnet publish -c Release
```

3. 生成された実行ファイル:

```
bin\Release\net8.0-windows\win-x64\publish\NotifBlackout.exe
```

単一の自己完結exeです。

## 既知の制限

- 対象は「システム通知(トースト・アクションセンター)」のみです。Discord/SlackなどアプリがOS通知を使わず自前のウィンドウ内バナーで通知を表示している場合は対象外です。
- `WDA_EXCLUDEFROMCAPTURE` は Windows 10 バージョン2004以降が必要です。
- キャプチャ方式によっては(古いGDIベースのキャプチャ等)除外が効かない場合があります。標準的な画面共有ツール・RDP・OBSでは動作確認できています。
- 通知ホストのプロセス名は環境によって多少異なる場合があります(`NotificationWatcher.cs` の `NotificationHostProcesses` 配列に追記すれば対応可能です)。
