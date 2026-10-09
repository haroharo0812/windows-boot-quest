namespace WinBootQuest.Core.Content;

/// <summary>
/// 全 10 ステージの台本 (Windows 編)。Scene はアニメーションの種類 (App 側の StageArt が描く)。
/// 台詞は 1 コマ 3 行 (全角 29 文字 × 3 行) に収まる長さ。
/// 事実は 2026-10-10 に調べた一次情報 (Intel・TianoCore・Microsoft Learn など) と、
/// この PC で実際に読んだ値 ({key}) にもとづく。確かめきれなかったことは「とされる」と書く。
/// </summary>
public static class StageCatalog
{
    public const string Pico = "ピコ";

    public static IReadOnlyList<Stage> All { get; } = Build();

    public static Stage Get(int no) => All.First(s => s.No == no);

    private static List<Stage> Build() =>
    [
        new Stage
        {
            No = 1, Title = "電源ボタン", MapName = "電気の泉", Phase = Phase.Hardware,
            Goal = "ボタンを押してから CPU が最初の命令を読むまでを知る",
            Beats =
            [
                new("w1_standby", Pico, "ようこそ。電源ボタンから Windows のアプリが動くまで、この PC の中を旅するよ。コンセントがつながっている間、電源は +5VSB という待機用の電気だけを流している。"),
                new("w1_pson", Pico, "ボタンが押されると、マザーボードが PS_ON# という信号を Low にする。電源ユニットが +12V・+5V・+3.3V を立ち上げる。"),
                new("w1_pwrok", Pico, "電圧がそろうと、電源は PWR_OK を High にして『準備よし』と知らせる。ATX 3 の設計ガイドでは、この遅れは 100〜250 ミリ秒が必須の範囲だ。"),
                new("w1_reset", "CPU", "リセットが解けた私が最初に読む命令は、物理アドレス 0xFFFFFFF0。4GB の真下に映された、フラッシュ ROM のファームウェアだ。"),
                new("w1_security", Pico, "実は x86 より先に動く者もいるとされる。Intel では Boot Guard の検証、AMD では PSP という別のプロセッサーが先に起きるのだそうだ。"),
                new("w1_thispc", Pico, "この PC の CPU は {cpu} ({cores} コア)、メモリは {mem}。ファームウェアの記録では、リセット終了は {fw.reset} ミリ秒の時点だった。"),
            ],
            Quiz =
            [
                new("電源が『準備よし』を知らせる信号は？", ["PWR_OK", "PS_ON#", "+5VSB"], 0,
                    "PS_ON# は『つけて』の合図、+5VSB は待機用の電気。そろったら PWR_OK を High にする。"),
                new("x86 の CPU がリセット後に最初に読む番地は？", ["0xFFFFFFF0", "0x00000000", "0x7C00"], 0,
                    "4GB の真下。0x7C00 は昔の BIOS が起動セクターを置いた番地。"),
                new("ATX 3 の設計ガイドで必須とされる PWR_OK の遅れは？", ["100〜250 ミリ秒", "1〜2 秒", "1 マイクロ秒"], 0,
                    "Intel の ATX 3 電源設計ガイドの表に T3 として載っている。"),
            ],
            Terms =
            [
                new("+5VSB", "電源が切れている間も流れ続ける待機用の 5V。電源ボタンの見張りに使う。", 1),
                new("PS_ON# / PWR_OK", "電源を入れる合図と、電圧がそろった合図。", 1),
                new("リセットベクター", "CPU がリセット直後に最初の命令を読む番地。x86 は 0xFFFFFFF0。", 1),
                new("Boot Guard / PSP", "x86 より先に動いてファームウェアを確かめる仕組み (Intel / AMD)。", 1),
            ],
        },
        new Stage
        {
            No = 2, Title = "UEFI ファームウェア", MapName = "ファームの森", Phase = Phase.Firmware,
            Goal = "ファームウェアが機械を整えて OS の入口を探すまでを知る",
            Beats =
            [
                new("w2_phases", "UEFI", "私 UEFI は段階を踏んで起きる。SEC で足場を作り、PEI でメモリを使えるようにし、DXE でドライバーを読み、BDS で起動先を選ぶ。"),
                new("w2_car", "UEFI", "PEI の時点では、まだメモリ (DRAM) が使えない。だから CPU のキャッシュをメモリ代わりにする。DRAM の初期化が済んで、ようやく本物のメモリだ。"),
                new("w2_smbios", Pico, "ファームウェアは機械の名簿 SMBIOS を残す。この PC には {smbios.count} 個の構造があり、BIOS は {bios}、SMBIOS は {smbios} 版だった。"),
                new("w2_acpi", Pico, "OS には ACPI の表も渡す。この PC には {acpi.count} 枚。割り込みの APIC、PCIe の MCFG、IOMMU の DMAR、TPM2 などがある。"),
                new("w2_bds", "UEFI", "BDS は BootOrder 変数の順に Boot#### を試す。ESP (FAT32) の \\EFI\\Microsoft\\Boot\\bootmgfw.efi が Windows の入口だ。"),
                new("w2_time", Pico, "この PC では、ファームウェアが OS の読み込みを始めるまで {fw.load} ミリ秒かかっていた。最初の 6 秒ほどはファームウェアの仕事なのだ。"),
            ],
            Quiz =
            [
                new("PEI でメモリの代わりに使うものは？", ["CPU のキャッシュ", "ディスク", "GPU のメモリ"], 0,
                    "DRAM を初期化する前なので、キャッシュをメモリ代わりにする (cache-as-RAM)。"),
                new("起動先を選ぶ UEFI の段階は？", ["BDS", "SEC", "DXE"], 0,
                    "SEC → PEI → DXE → BDS。BDS が BootOrder を見て起動先を決める。"),
                new("ESP (EFI システムパーティション) の形式は？", ["FAT32", "NTFS", "ext4"], 0,
                    "Microsoft Learn: ESP は FAT32 でなければならない。"),
            ],
            Terms =
            [
                new("UEFI", "BIOS の後継のファームウェア。SEC・PEI・DXE・BDS の段階で機械を整える。", 2),
                new("SMBIOS", "機械の部品の名簿。Win32_BIOS などはここを読む。", 2),
                new("ACPI", "OS に渡す機器と電源の表。数えられないバスの機器もここで教える。", 2),
                new("ESP", "EFI システムパーティション。FAT32 で、ブートマネージャーが置かれる。", 2),
            ],
        },
        new Stage
        {
            No = 3, Title = "鍵と信頼", MapName = "鍵の砦", Phase = Phase.Firmware,
            Goal = "起動の途中で偽物を見破る仕組みを知る",
            Beats =
            [
                new("w3_keys", Pico, "Secure Boot は 4 つの鍵の倉庫で守る。PK (持ち主)、KEK (更新の許可)、db (許可リスト)、dbx (禁止リスト)。dbx が先に調べられる。"),
                new("w3_chain", Pico, "ファームウェアがブートマネージャーの署名を、ブートマネージャーがカーネルを、カーネルがドライバーを確かめる。これが信頼の鎖だ。"),
                new("w3_certs", Pico, "2011 年に作られた Microsoft の証明書が 2026 年に期限を迎える。KEK は 6/24、UEFI CA は 6/27、Windows の PCA は 10/19。後継は 2023 年版だ。"),
                new("w3_tpm", Pico, "TPM は、起動した物のハッシュを PCR に積み重ねて記録する (Measured Boot)。PCR0 はファームウェア、PCR4 はローダー、PCR7 は Secure Boot の状態。"),
                new("w3_thispc", Pico, "この PC の TPM は {tpm}。Secure Boot はレジストリでは {secureboot}、仮想化ベースのセキュリティ (VBS) は {vbs}。"),
            ],
            Quiz =
            [
                new("Secure Boot で『禁止リスト』の鍵の倉庫は？", ["dbx", "db", "PK"], 0,
                    "dbx が先に調べられ、載っていれば起動させない。"),
                new("Measured Boot でハッシュを積み重ねる場所は？", ["TPM の PCR", "BIOS の設定画面", "ESP"], 0,
                    "PCR は上書きできず、積み重ねる (extend) ことしかできない。"),
                new("Windows のブートマネージャーを署名した 2011 年の証明書の期限は？", ["2026-10-19", "2030-01-01", "期限はない"], 0,
                    "Microsoft KB5062710。後継は Windows UEFI CA 2023。"),
            ],
            Terms =
            [
                new("Secure Boot", "署名を確かめて、信頼できるローダーだけを起動するファームウェアの機能。", 3),
                new("PK・KEK・db・dbx", "Secure Boot の 4 つの鍵の倉庫。持ち主・更新許可・許可・禁止。", 3),
                new("TPM / PCR", "起動の記録を改ざんできない形で残すチップと、その記録欄。", 3),
                new("VBS", "ハイパーバイザーで隔離した領域に、大事な処理を閉じ込める仕組み。", 3),
            ],
        },
        new Stage
        {
            No = 4, Title = "ブートマネージャーとローダー", MapName = "ローダーの橋", Phase = Phase.Loader,
            Goal = "ファームウェアから Windows カーネルへ受け渡すまでを知る",
            Beats =
            [
                new("w4_esp", Pico, "この PC のディスクは {style}。EFI システムパーティション {esp} MB、予約 (MSR) {msr} MB、Windows、回復パーティションが並んでいた。"),
                new("w4_bootmgr", "ブートマネージャー", "私は bootmgfw.efi。BCD という設定を読み、どの Windows を起動するか決める。この PC の選択肢は {boot.entries} 個だった。"),
                new("w4_winload", "ブートマネージャー", "次に winload.efi を動かす。winload は ntoskrnl.exe と、開始の種類が 0 (BOOT_START) のドライバーをメモリに読み込む。"),
                new("w4_options", Pico, "この PC の起動オプションは {loadopts}。HYPERVISORLAUNCHTYPE=AUTO なので、VBS のためにハイパーバイザーも起動される。"),
                new("w4_ebs", Pico, "準備ができたらローダーは ExitBootServices を呼ぶ。UEFI の起動サービスは消え、機械は OS のものになる。この PC では {fw.ebs} ミリ秒の時点だった。"),
                new("w4_fast", Pico, "高速スタートアップは {faststartup}。有効だと『シャットダウン』でカーネルを休止して保存する。今回の起動の種類は {boottype}。再起動は必ずフルブートだ。"),
            ],
            Quiz =
            [
                new("Windows のブートマネージャーのファイルは？", ["bootmgfw.efi", "ntoskrnl.exe", "explorer.exe"], 0,
                    @"\EFI\Microsoft\Boot\bootmgfw.efi。次に winload.efi、そして ntoskrnl.exe。"),
                new("ファームウェアから OS に機械を引き渡す呼び出しは？", ["ExitBootServices", "CreateProcess", "ReadFile"], 0,
                    "これ以降、UEFI のランタイムサービスだけが残る。"),
                new("高速スタートアップが効かないのは？", ["再起動", "シャットダウン", "どちらでも効く"], 0,
                    "Microsoft Learn: 高速スタートアップは再起動には適用されない。"),
            ],
            Terms =
            [
                new("Windows Boot Manager", "bootmgfw.efi。BCD を読み、起動する Windows を選ぶ。", 4),
                new("BCD", "起動構成データ。どの OS をどう起動するかの設定。", 4),
                new("winload.efi", "カーネルと起動用ドライバーを読み込む OS ローダー。", 4),
                new("ExitBootServices", "UEFI の起動サービスを終わらせ、OS に機械を渡す呼び出し。", 4),
                new("高速スタートアップ", "シャットダウン時にカーネルを休止保存し、次の起動を速くする機能。", 4),
            ],
        },
        new Stage
        {
            No = 5, Title = "カーネルとデバイスの木", MapName = "デバイスの大樹", Phase = Phase.Kernel,
            Goal = "Windows が機器を見つけてドライバーを付けるしくみを知る",
            Beats =
            [
                new("w5_kernel", "カーネル", "目を覚ました私 ntoskrnl は、早い段階で ELAM のマルウェア対策ドライバーを読み込み、ほかの起動ドライバーを確かめさせる。"),
                new("w5_pnp", "PnP マネージャー", "私 PnP マネージャーは、バスのドライバーに『子どもはいるか』と尋ねて回る。ROOT → ACPI → PCI → USB…と、デバイスの木を組み立てる。"),
                new("w5_tree", Pico, "この PC の木は {pnp.total} 個のデバイスで、深さは {tree.depth} 段。ディスクは {disk.chain} の先にあった。"),
                new("w5_pci", Pico, "PCI の機器は VEN と DEV の番号で名乗る。VEN_8086 は Intel、VEN_10EC は Realtek。この PC の PCI デバイスは {pci.count} 個。"),
                new("w5_stack", "カーネル", "1 つの機器には、PDO (バスドライバー)・FDO (機能ドライバー)・フィルターが積み重なる。この積み重ねがデバイススタックだ。"),
                new("w5_start", Pico, "開始の種類は 0 BOOT・1 SYSTEM・2 AUTO・3 DEMAND・4 DISABLED。この PC は BOOT が {drv.boot} 個、SYSTEM が {drv.system} 個、動作中は {drv.running} 個。"),
            ],
            Quiz =
            [
                new("デバイスの木を組み立てる Windows の部品は？", ["PnP マネージャー", "SCM", "Explorer"], 0,
                    "PnP マネージャーがバスドライバーに子を列挙させ、デバイスノードを作る。"),
                new("デバイススタックで一番下にいるのは？", ["PDO (バスドライバーが作る)", "FDO", "フィルター"], 0,
                    "Microsoft Learn: PDO は常にスタックの一番下。"),
                new("OS ローダーが読み込むドライバーの開始の種類は？", ["0 (BOOT_START)", "2 (AUTO_START)", "3 (DEMAND_START)"], 0,
                    "BOOT_START はカーネルより先にローダーが読み込む。"),
            ],
            Terms =
            [
                new("PnP マネージャー", "機器を見つけ、デバイスノードを作り、ドライバーを付けるカーネルの部品。", 5),
                new("デバイスツリー", "ROOT から ACPI・PCI・USB と枝分かれする、機器の親子関係。", 5),
                new("デバイススタック", "1 つの機器に積み重なる PDO・FDO・フィルター。", 5),
                new("VEN / DEV", "PCI 機器のメーカー番号と製品番号。例: VEN_8086 は Intel。", 5),
                new("ELAM", "起動の早い段階で読み込まれ、ほかのドライバーを確かめるマルウェア対策ドライバー。", 5),
            ],
        },
        new Stage
        {
            No = 6, Title = "ドライバーと I/O の旅", MapName = "I/O の谷", Phase = Phase.Kernel,
            Goal = "アプリの読み込みが機器に届いて返ってくるまでを知る",
            Beats =
            [
                new("w6_read", Pico, "アプリが ReadFile を呼ぶと、KernelBase → ntdll の NtReadFile → syscall でカーネルへ入る。I/O マネージャーが IRP という依頼票を作る。"),
                new("w6_filter", "カーネル", "IRP はフィルターマネージャー (Defender の WdFilter など) を通り NTFS へ。ボリューム、パーティション、ディスクと下りていく。"),
                new("w6_disk", Pico, "この PC のディスクは {disk.model}。その下のドライバーは {disk.driver} だった。決めつけず、実物の木を見て確かめるのが大事だ。"),
                new("w6_irq", "カーネル", "機器が読み終えると割り込みで知らせる。ISR が DPC を予約し、IoCompleteRequest で IRP は上へ戻り、アプリに結果が返る。"),
                new("w6_dma", Pico, "データは CPU を通さず DMA でメモリへ直接運ばれる。この PC の ACPI には IOMMU の DMAR 表があり、機器の書き込み先を見張っている。"),
            ],
            Quiz =
            [
                new("I/O マネージャーが作る依頼票は？", ["IRP", "TDS", "BCD"], 0,
                    "IRP は各層を IoCallDriver で下り、完了したら IoCompleteRequest で戻る。"),
                new("Defender の WdFilter のようなものは？", ["ファイルシステムのミニフィルター", "ブートローダー", "サービス"], 0,
                    "フィルターマネージャーの上で、高度 (altitude) の順に並ぶ。"),
                new("機器がメモリへ直接データを書く仕組みは？", ["DMA", "BDS", "SCM"], 0,
                    "DMA。IOMMU が書き込み先を制限する。"),
            ],
            Terms =
            [
                new("IRP", "I/O 要求パケット。I/O マネージャーが作り、ドライバーの層を渡っていく。", 6),
                new("ミニフィルター", "ファイルの読み書きを途中で見る・止めるドライバー。ウイルス対策など。", 6),
                new("割り込み・ISR・DPC", "機器からの知らせと、それを受ける短い処理、後回しの処理。", 6),
                new("DMA / IOMMU", "機器がメモリに直接書く仕組みと、その書き先を見張る装置。", 6),
            ],
        },
        new Stage
        {
            No = 7, Title = "セッションの誕生", MapName = "ログオンの村", Phase = Phase.UserMode,
            Goal = "ユーザーモードの最初のプロセスからデスクトップまでを知る",
            Beats =
            [
                new("w7_smss", Pico, "カーネルが最初に起こすユーザーモードのプロセスは smss.exe (セッションマネージャー)。この PC では起動から {t.smss} 秒で生まれた。"),
                new("w7_sessions", Pico, "smss はセッションごとに分身を作り、分身が csrss と wininit (セッション 0)、csrss と winlogon (セッション 1) を起こして消えるとされる。"),
                new("w7_orphan", Pico, "だから csrss の親 PID ({csrss.ppid}) は、もう存在しない。Microsoft の資料にも、親 PID のプロセスが動いているとは限らないとある。"),
                new("w7_wininit", Pico, "wininit は services.exe (サービス管理) と lsass.exe (認証) を起こす。この PC には LsaIso.exe もいた。資格情報を VBS で隔離している証拠だ。"),
                new("w7_logon", Pico, "winlogon がサインインを受け付け、userinit が explorer.exe を起こす。この PC で explorer が生まれたのは、起動から {t.explorer} 秒後。"),
                new("w7_timeline", Pico, "まとめると System {t.system} 秒 → smss {t.smss} 秒 → wininit {t.wininit} 秒 → services {t.services} 秒 → explorer {t.explorer} 秒 (起動時刻からの差)。"),
            ],
            Quiz =
            [
                new("カーネルが最初に起こすユーザーモードのプロセスは？", ["smss.exe", "explorer.exe", "sqlservr.exe"], 0,
                    "Microsoft Learn: カーネルは制御を Smss.exe に渡す。"),
                new("サービスを管理する services.exe を起こすのは？", ["wininit.exe", "winlogon.exe", "explorer.exe"], 0,
                    "wininit (セッション 0) が services.exe と lsass.exe を起こす。"),
                new("LsaIso.exe がいるのは何が動いているから？", ["Credential Guard (VBS)", "SQL Server", "高速スタートアップ"], 0,
                    "資格情報を VBS で隔離した LSAIso に預け、lsass は RPC で頼む。"),
            ],
            Terms =
            [
                new("smss.exe", "セッションマネージャー。最初のユーザーモードのプロセス。", 7),
                new("セッション 0 / 1", "0 はサービス用、1 以降はサインインした人の画面用。", 7),
                new("wininit / winlogon", "セッション 0 の初期化役と、サインインの管理役。", 7),
                new("lsass / LsaIso", "認証の担当と、その秘密を VBS で隔離して持つ相棒。", 7),
            ],
        },
        new Stage
        {
            No = 8, Title = "サービスの国", MapName = "サービスの国", Phase = Phase.UserMode,
            Goal = "画面の裏で動くサービスたちの起き方を知る",
            Beats =
            [
                new("w8_scm", "SCM", "私 SCM (services.exe) はサービスの名簿を持ち、自動開始のものを起こす。この PC は自動 {svc.auto} 個 (うち遅延開始 {svc.delayed} 個)、手動 {svc.manual} 個。"),
                new("w8_deps", "SCM", "サービスには頼る相手がいる。この PC の SQL Server は {dep.sql} に、WMI は {dep.wmi} に頼っていた。頼られる側が先に起きる。"),
                new("w8_svchost", Pico, "Windows のサービスの多くは svchost.exe の中で動く。メモリが 3.5GB を超える PC では、1 つずつ別の svchost に分かれる。この PC の svchost は {svchost} 個。"),
                new("w8_ports", Pico, "サービスは窓口 (ポート) を開いて待つ。135 は RPC、445 はファイル共有。そして {wsl.ports} は wslrelay、WSL の中のサービスの窓口だった。"),
                new("w8_running", Pico, "動いているサービスは {svc.running} 個、ドライバーは {drv.running} 個。電源ボタンひとつから、これだけの仕事が立ち上がったのだ。"),
            ],
            Quiz =
            [
                new("サービスを起動・停止する Windows の部品は？", ["SCM (services.exe)", "PnP マネージャー", "bootmgfw.efi"], 0,
                    "SCM はサービスの名簿を持ち、起動時や必要なときにサービスを開始する。"),
                new("サービスが別々の svchost に分かれるのは？", ["メモリが 3.5GB を超える PC", "CPU が 8 コア以上", "いつも 1 つにまとまる"], 0,
                    "Windows 10 1703 からの仕組み。"),
                new("SQL Server が KeyIso に頼っているとき、先に起きるのは？", ["KeyIso", "SQL Server", "同時"], 0,
                    "依存される側が先に起動する。"),
            ],
            Terms =
            [
                new("サービス", "画面を持たず、裏で動き続けるプログラム。SCM が管理する。", 8),
                new("SCM", "サービス制御マネージャー (services.exe)。", 8),
                new("svchost.exe", "サービスの DLL を動かす共通の入れ物。", 8),
                new("遅延開始", "ほかの自動開始が落ち着いてから、少し遅れて起動する設定。", 8),
                new("ポート", "サービスが接続を待つ窓口の番号。", 8),
            ],
        },
        new Stage
        {
            No = 9, Title = "ミドルウェア SQL Server", MapName = "データの城", Phase = Phase.Middleware,
            Goal = "データベースが目を覚まして接続を受けるまでを知る",
            Beats =
            [
                new("w9_delayed", "SQL Server", "私 SQL Server ({sql.ver}) のサービスは {sql.mode}。だからこの PC では起動から {sql.after} 後に目を覚ました。"),
                new("w9_process", "SQL Server", "私のプロセス sqlservr.exe は {sql.ppid}。サービスとして SCM から起こされたのだ。"),
                new("w9_tempdb", "SQL Server", "起きるたびに tempdb を作り直す。この PC の tempdb は {tempdb.after} に作られた。ほかのデータベースは作り直さない。"),
                new("w9_port", "SQL Server", "名前付きインスタンスは決まった番号でなく動的ポートで待つ。この PC では TCP {sql.port}。SQL Browser が UDP 1434 で番号を教える。"),
                new("w9_conn", Pico, "実験: 同じ PC から共有メモリと TCP の 2 通りでつないでみた。共有メモリは {sql.shm}、TCP は {sql.tcp}。どちらも認証は NTLM だった。"),
                new("w9_tds", Pico, "アプリと SQL Server は TDS という手順で話す。ログイン、SQL の送受信、トランザクション…最新の仕様は 42.0 版 (2026-06-17) だ。"),
            ],
            Quiz =
            [
                new("SQL Server が起動のたびに作り直すデータベースは？", ["tempdb", "master", "msdb"], 0,
                    "Microsoft Learn: tempdb はデータベースエンジンが起動するたびに作り直される。"),
                new("名前付きインスタンスのポート番号を教えるのは？", ["SQL Browser (UDP 1434)", "DNS", "SCM"], 0,
                    "名前付きインスタンスは動的ポート。SQL Browser が番号を知らせる。"),
                new("アプリと SQL Server の会話の手順は？", ["TDS", "HTTP", "SMB"], 0,
                    "Tabular Data Stream。ログインから SQL の送受信までを定める。"),
            ],
            Terms =
            [
                new("ミドルウェア", "OS とアプリの間で、データベースなど共通の仕事を受け持つソフト。", 9),
                new("tempdb", "SQL Server が一時的に使うデータベース。起動のたびに作り直す。", 9),
                new("名前付きインスタンス", "1 台に複数の SQL Server を入れるための名前。ポートは動的。", 9),
                new("SQL Browser", "UDP 1434 で、インスタンスのポート番号を教えるサービス。", 9),
                new("TDS", "SQL Server とアプリが話す手順 (プロトコル)。", 9),
            ],
        },
        new Stage
        {
            No = 10, Title = "アプリの一生", MapName = "アプリの港", Phase = Phase.Middleware,
            Goal = "アプリが起動して、ここまでの全部を使って動くことを知る",
            Beats =
            [
                new("w10_launch", Pico, "アイコンをダブルクリックすると、explorer が CreateProcess で新しいプロセスを作る。実験では cmd の下に {child.names} が子として生まれた。"),
                new("w10_modules", Pico, "このゲーム自身が読み込んだ DLL は {mods.count} 個。最初は ntdll.dll、次に KERNEL32・KERNELBASE。すべてのプロセスの土台だ。"),
                new("w10_dotnet", Pico, ".NET のアプリは apphost → hostfxr → hostpolicy → coreclr の順に起きる。このゲームでも hostfxr ({mods.hostfxr} 番目)、coreclr ({mods.coreclr} 番目) と並んでいた。"),
                new("w10_sql", Pico, "アプリが SQL Server に問い合わせると、TDS → sqlservr → NTFS → {disk.driver} → ディスク。ここまで学んだ道を全部通る。"),
                new("w10_wsl", Pico, "この PC では、localhost の 5432 番につなぐと wslrelay が WSL の中の PostgreSQL へ運ぶ。その先は Linux 編で見よう。"),
                new("w10_end", Pico, "電源 → UEFI → ブートマネージャー → カーネル → デバイス → セッション → サービス → ミドルウェア → アプリ。全行程クリアだ！"),
            ],
            Quiz =
            [
                new("すべての Windows のプロセスに最初に読み込まれる DLL は？", ["ntdll.dll", "coreclr.dll", "explorer.exe"], 0,
                    "ntdll はシステムコールの入口を持つ、ユーザーモードの最下層。"),
                new(".NET アプリで coreclr を読み込むのは？", ["hostpolicy", "ntoskrnl", "SCM"], 0,
                    "apphost → hostfxr → hostpolicy → coreclr の順。"),
                new("WSL の中のサービスに Windows の localhost でつながるのは？", ["wslrelay が運ぶから", "同じプロセスだから", "つながらない"], 0,
                    "この PC でも wslrelay が 5432 などのポートを開いていた。"),
            ],
            Terms =
            [
                new("プロセス", "動いているプログラム 1 つ分。CreateProcess で作られる。", 10),
                new("DLL", "あとから読み込まれる部品のプログラム。ntdll・kernel32 など。", 10),
                new("ntdll.dll", "ユーザーモードの最下層。システムコールの入口。", 10),
                new("apphost / hostfxr / coreclr", ".NET アプリを起こす実行ファイルと、ランタイムを探す部品と、実行エンジン。", 10),
                new("wslrelay", "WSL の中のポートを Windows の localhost に中継するプロセス。", 10),
            ],
        },
    ];
}
