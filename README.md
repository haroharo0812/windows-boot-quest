# ブートクエスト Windows 編 ～電源ボタンからアプリまで～

**PC が物理的に起動して Windows が制御を握るまで**、そして **物理デバイスと OS の関係**、さらに **ミドルウェア (SQL Server) とアプリの動き** までを、低解像度 (384×216) のドット絵アニメーションで解説するゲーム風アプリケーションです。
[ビルドクエスト](../expense-build-quest)・[リナックスクエスト](../linux-kernel-quest) と同じ作りです。こちらには **この PC のファームウェア・デバイスツリー・起動記録・サービス・SQL Server を読むだけで調べる「実機ラボ」** があります。
Linux の場合は別アプリ [ブートクエスト Linux 編](../linux-boot-quest) です。
作る前に集めた情報と出典は [docs/調査メモ.md](docs/調査メモ.md) にまとめています。

![タイトル](docs/screenshots/00_title.png)

## できること

| 画面 | 内容 |
| --- | --- |
| ぼうけん (10 ステージ・57 場面) | 電源ボタン → UEFI → 鍵と信頼 (Secure Boot・TPM) → ブートマネージャーとローダー → カーネルとデバイスの木 → ドライバーと I/O → セッションの誕生 → サービス → SQL Server → アプリ。各ステージの最後にクイズ 3 問、用語ずかん 45 語 |
| 実機ラボ (この PC) | 概要・ファーム・起動・デバイスの木・ドライバー・サービス・SQL・アプリ・実験の 9 タブ。Enter でこの PC を調べ直し、「実験」タブの 1〜5 で実験を実行 |

ステージの台詞と絵には実機ラボの値がそのまま入ります (例: 「この PC では 7,675 ミリ秒の時点で ExitBootServices」「SQL Server は起動から 3 分 4 秒後に目を覚ました」)。
初回は作者の PC (Intel N95 / Windows 11 26H2) で取った控えを表示し、ラボで調べた時点でこの PC の値に切り替わります。

### ステージ

| # | ステージ | 主な中身 | この PC の実測 |
| --- | --- | --- | --- |
| 1 | 電源ボタン | ATX の PS_ON#・PWR_OK (T3 = 100〜250 ms)・リセットベクタ 0xFFFFFFF0 | CPU・メモリ (SMBIOS) |
| 2 | UEFI ファームウェア | SEC/PEI/DXE/BDS/TSL/RT・Cache as RAM・SMBIOS・ACPI 表 | SMBIOS の構造 118 個・ACPI 表 28 個・FPDT の時刻 |
| 3 | 鍵と信頼 | PK/KEK/db/dbx・署名の連鎖・2011 年証明書の期限 (2026-06〜10)・TPM の PCR | Secure Boot (レジストリ)・VBS・TPM2 表 |
| 4 | ブートマネージャーとローダー | ESP/MSR・bootmgfw.efi・BCD・winload.efi・ExitBootServices・高速スタートアップ | パーティション・起動オプション・BootType |
| 5 | カーネルとデバイスの木 | ELAM・PnP の列挙・PCI の VEN/DEV・デバイススタック (PDO/FDO/フィルター)・開始の種類 0〜4 | デバイス 127 個・深さ 8・ディスクから根までの道 |
| 6 | ドライバーと I/O の旅 | ReadFile → syscall → IRP → フィルターマネージャー → NTFS → disk → storahci・割り込み (MSI/ISR/DPC)・DMA と IOMMU | ディスクのドライバーの道・DMAR 表 |
| 7 | セッションの誕生 | smss → セッション 0/1 → csrss・wininit・winlogon → services・lsass・LsaIso → explorer | 各プロセスが起動から何秒で生まれたか |
| 8 | サービスの国 | SCM・依存関係・svchost の分割 (3.5GB 超)・ポート | 自動 89・遅延 23・svchost 79・ポートの持ち主 |
| 9 | ミドルウェア SQL Server | 遅延開始・services.exe の子・tempdb の作り直し・動的ポートと SQL Browser・共有メモリと TCP・TDS | 起動 3 分 4 秒後・TCP 60388・UDP 1434・NTLM |
| 10 | アプリの一生 | CreateProcess・DLL の読み込み順・apphost → hostfxr → hostpolicy → coreclr・アプリ → SQL → ディスク・wslrelay | このゲーム自身の DLL の順番・子プロセス |

### 実機ラボの調べ方

- **Windows の API を直接**: `GetFirmwareType` (UEFI か)、`EnumSystemFirmwareTables` / `GetSystemFirmwareTable` (ACPI 表の一覧と SMBIOS の生データ)、cfgmgr32 の `CM_Locate_DevNode` / `CM_Get_Child` / `CM_Get_Sibling` (デバイスツリー全体を数ミリ秒で)。
- **PowerShell 5.1 の読むだけのスクリプト** (`-EncodedCommand`): CIM (Win32_*)、Kernel-Boot のイベント (30 = ファームウェアの計測、27 = 起動オプション)、サービス・ドライバー、待ち受けポート、`sqlcmd` で SQL Server の起動時刻・tempdb の作成時刻・接続経路。約 15 秒。
- **管理者権限は不要** です。そのため Secure Boot はレジストリの値だけを見ています (`Confirm-SecureBootUEFI` は管理者が必要)。Diagnostics-Performance の起動時間イベントも管理者が必要なので使っていません。
- 結果は `%APPDATA%\WinBootQuest\machine.json` に残ります。

| 実験 | 確かめること | 作者の PC での結果 |
| --- | --- | --- |
| 1 プロセスの親子 | cmd を起動して ping を走らせ、PID と親 PID | PowerShell → cmd.exe → conhost.exe・PING.EXE |
| 2 SQL Server への接続 | 共有メモリと `tcp:127.0.0.1,ポート` でつなぎ、`sys.dm_exec_connections` を見る | Shared memory/NTLM 112 ms・TCP/NTLM 119 ms |
| 3 サービスの依存関係 | MSSQL$SQLEXPRESS・Winmgmt・Dnscache・LanmanServer の依存先 | SQL Server → KEYISO、WMI → RPCSS |
| 4 ポートの持ち主 | 待ち受け TCP ポート → プロセス → サービス | 80/3000/5432/5433/8080/10050/10051 は wslrelay |
| 5 ドライバーの実体 | ディスク・ネット・画面のドライバーの版・提供元・INF | storahci・rt640x64 など |

実験 1 は cmd と ping を一時的に起動します。それ以外はすべて読むだけです。

### この PC で分かったこと (作者の PC)

- FPDT の記録では、リセット後 40 ms でリセット処理が終わり、6.3 秒でローダーの読み込み、7.675 秒で ExitBootServices。
- ディスクは NVMe ではなく SATA (storahci)。KOWIN の SSD → 標準 SATA AHCI コントローラー → PCI Express ルート コンプレックス → ACPI → ルート の順につながっていた。
- csrss.exe の親 PID (736) のプロセスはもう存在しない (smss の分身はセッションを作ると終わる、とされる)。
- SQL Server 2022 Express は「自動 (遅延開始)」なので、起動から約 3 分後に起動し、その 1.9 秒後に tempdb を作り直していた。名前付きインスタンスなので TCP は動的ポート。
- localhost の 5432 などは wslrelay.exe が待ち受け、WSL の中の PostgreSQL などへ中継していた。

## 操作

| キー | 内容 |
| --- | --- |
| Enter / Space / クリック | すすむ・決定 (ラボではこの PC を調べる) |
| ← / Backspace / 右クリック | 1 コマもどる (ラボではタブ切替) |
| ↑ ↓ / PgUp PgDn | 選ぶ・スクロール |
| 1〜5 | ラボの「実験」タブで実験を実行 |
| A | 自動再生 |
| L | 実機ラボ (タイトルで) |
| M / + - / F11 / F12 / F1 | 音 / 文字の速さ / 全画面 / 画面を保存 / 操作説明 |
| Esc | もどる |

起動はデスクトップの「ブートクエスト Windows 編」、または `起動.cmd`。

## 構成

```
windows-boot-quest
├ src
│ ├ WinBootQuest.Core   UI に依存しない部分
│ │ ├ Lab               NativeProbe (ファームウェア表・SMBIOS・cfgmgr32)・PowerShell の診断スクリプトと実験・結果の読み取り
│ │ ├ Knowledge         ATX のタイミング・UEFI の段階・Secure Boot 証明書・PCR・開始の種類・ACPI 表 (出典つき)
│ │ ├ Content           10 ステージの台本と、台詞に実測値を差し込む MachineFacts
│ │ └ Data              作者の PC で取った控え (machine-snapshot.json。機器のシリアルらしき部分は伏せてある)
│ └ WinBootQuest.App    WinForms。384×216 のキャンバスを整数倍に拡大
├ tests/WinBootQuest.Tests  外部パッケージなしのテストランナー (47 件)
├ docs                      調査メモ・全 72 画面のスクリーンショット
└ 起動.cmd
```

- .NET 10 (net10.0-windows)、外部 NuGet パッケージなし。
- 控えの作り直し: `dotnet run --project tests\WinBootQuest.Tests -- --capture .` (この PC を調べ、実験も全部流し、デバイス ID の末尾と SMBIOS のシリアル欄を伏せて保存)
- 全画面の書き出し: `dist\WinBootQuest.exe --shots <フォルダ>`

## テスト

```
dotnet run --project tests\WinBootQuest.Tests
```

47 件。台本 (全台詞が会話窓 3 行に収まる・差し込みが必ず解決される。控えでも空のデータでも)、診断結果の読み取り (FPDT・起動オプション・プロセス・パーティション・SQL・PCI)、SMBIOS の生データの分解 (合成したバイト列で)、伏せ字、全 57 場面を 6 つの時刻で描いて会話窓にはみ出さないこと、画面遷移、自動撮影の枚数、そして **この PC で Windows の API と診断スクリプトと実験を本当に流す結合テスト** です。

## スクリーンショット

| | |
| --- | --- |
| ![PWR_OK](docs/screenshots/w01_03_w1_pwrok.png) | ![UEFI の時間](docs/screenshots/w02_06_w2_time.png) |
| ![署名の連鎖](docs/screenshots/w03_02_w3_chain.png) | ![パーティション](docs/screenshots/w04_01_w4_esp.png) |
| ![デバイスの木](docs/screenshots/w05_03_w5_tree.png) | ![ディスクの道](docs/screenshots/w06_03_w6_disk.png) |
| ![起動の時刻](docs/screenshots/w07_06_w7_timeline.png) | ![ポート](docs/screenshots/w08_04_w8_ports.png) |
| ![SQL Server の起動](docs/screenshots/w09_01_w9_delayed.png) | ![DLL の順番](docs/screenshots/w10_02_w10_modules.png) |
| ![ラボ 起動](docs/screenshots/95_lab_2_起動.png) | ![ラボ デバイスの木](docs/screenshots/95_lab_3_デバイスの木.png) |
