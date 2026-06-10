# VRChatHeartRateOSC

Bluetooth 心拍計の BPM を表示し、VRChat OSC に送信する Windows WPF アプリです。

実測心拍の送信に加えて、心拍計がない状態でもテストできるマニュアル送信モードを備えています。

## 主な機能

- Bluetooth Heart Rate Service 対応デバイスへの接続
- BPM、バッテリー、最終更新時刻の表示
- VRChat 起動状態の表示
- OSC 送信 ON/OFF
- 実測心拍 / マニュアル送信の送信元表示
- マニュアル送信モード
  - 最小心拍
  - 最大心拍
  - 1回あたりの変化量の最大
  - 更新間隔 ms
- マニュアル送信プリセットの JSON 保存
- .NET ランタイム込みの単体 exe publish

## VRChat OSC パラメータ

Beko.BluetoothHeartRateOSC 互換のパラメータを送信します。

| OSC Address | VRChat Parameter | Type | Value |
| --- | --- | --- | --- |
| `/avatar/parameters/HR` | `HR` | Int | BPM |
| `/avatar/parameters/HRPercent` | `HRPercent` | Float | 80-160 BPM を 0.0-1.0 に正規化 |

送信先は `127.0.0.1:9000` です。

VRChat 側では OSC を有効にし、アバター側に `HR` と `HRPercent` のパラメータを用意してください。

## 使い方

1. VRChat を起動し、OSC を有効にします。
2. `VRChatHeartRateOSC.exe` を起動します。
3. `CONNECT HEART RATE DEVICE` で Bluetooth 心拍計に接続します。
4. `OSC SEND` を ON にします。
5. 心拍が更新されると、`HR` と `HRPercent` が VRChat に送信されます。

心拍計なしで確認する場合は、`MANUAL SEND` を ON にしてください。右側のマニュアル設定パネルが開き、設定値に従って疑似心拍を送信します。

## マニュアル送信プリセット

プリセットは exe と同じフォルダに JSON として保存されます。

```text
manual-heart-rate-templates.json
```

保存が実行されるタイミングは `SAVE` または `DELETE` を押したときだけです。

入力中の一時的な不整合ではエラーを出さず、`SAVE` 押下時に検証します。マニュアル送信中に設定を変更した場合、送信に反映されるのは保存後です。

## ビルド

Debug ビルド:

```powershell
dotnet build .\VRChatHeartRateOSC.csproj
```

出力先:

```text
bin\Debug\net8.0-windows10.0.19041.0\win-x64\VRChatHeartRateOSC.exe
```

## 単体 exe の作成

プロジェクトには self-contained / single-file の publish 設定が入っています。

```powershell
dotnet publish .\VRChatHeartRateOSC.csproj -c Release
```

出力先:

```text
bin\Release\net8.0-windows10.0.19041.0\win-x64\publish\VRChatHeartRateOSC.exe
```

`VRChatHeartRateOSC.pdb` はデバッグ情報です。配布や通常実行には exe だけで構いません。

## 開発環境

- Windows
- .NET 8
- WPF
- Target: `net8.0-windows10.0.19041.0`
- Runtime: `win-x64`

## フォルダ構成

```text
src/
  Manual/      マニュアル送信プリセットのモデルとJSON保存
  Osc/         VRChat OSC向けのUDP送信とOSCパケット生成
  Properties/  AssemblyInfo
  UI/          WPF画面のコードビハインドとUIイベント処理
  VRChat/      VRChatプロセス検出
```

## 注意

- VRChat が起動していなくても UDP 送信自体は失敗しない場合があります。その場合、受け取る相手がいないだけです。
- Windows の Bluetooth 権限やペアリング状態によって、心拍計が検出されないことがあります。
- exe と同じフォルダに JSON を保存するため、書き込み権限のない場所に exe を置くとプリセット保存に失敗する可能性があります。
