namespace WinBootQuest.Core.Knowledge;

/// <summary>出典付きの事実。Verified=false は一次情報で確かめきれなかったもの (画面では「とされる」と書く)。</summary>
public sealed record Fact(string Topic, string Text, string Source, bool Verified = true);

/// <summary>
/// 2026-10-10 に調べた事実。出典はそれぞれの URL。docs/調査メモ.md にも同じ内容をまとめている。
/// </summary>
public static class BootFacts
{
    /// <summary>ATX 電源の信号とタイミング (Intel ATX3 電源設計ガイド 336521 Rev 2.1a)。</summary>
    public static readonly IReadOnlyList<(string Name, string Value)> AtxTiming =
    [
        ("T1 電源投入時間", "200 ミリ秒未満"),
        ("T2 立ち上がり", "0.2〜20 ミリ秒"),
        ("T3 PWR_OK の遅れ", "100〜250 ミリ秒"),
        ("T4 PWR_OK の立ち上がり", "10 ミリ秒未満"),
        ("T5 停電から PWR_OK 低下まで", "11 ミリ秒超"),
    ];

    public const string AtxSource = "https://cdrdv2-public.intel.com/336521/336521_Rev2p1a.pdf";

    /// <summary>UEFI PI の段階 (TianoCore EDK II)。</summary>
    public static readonly IReadOnlyList<(string Name, string Role)> UefiPhases =
    [
        ("SEC", "リセット直後の土台。一時的な記憶域を作る"),
        ("PEI", "キャッシュをメモリ代わりに DRAM を初期化"),
        ("DXE", "ドライバーを読み込み、機器を使えるように"),
        ("BDS", "起動先を選ぶ (BootOrder)"),
        ("TSL", "OS のローダーが動く"),
        ("RT", "OS 動作中 (ランタイムサービスだけ残る)"),
    ];

    public const string UefiSource = "https://tianocore-docs.github.io/edk2-BuildSpecification/release-1.28/2_design_discussion/23_boot_sequence.html";

    /// <summary>Secure Boot の 2011 年証明書の期限 (Microsoft KB5062710)。</summary>
    public static readonly IReadOnlyList<(string Cert, string Store, DateOnly Expires, string Replacement)> SecureBootCerts =
    [
        ("Microsoft Corporation KEK CA 2011", "KEK", new DateOnly(2026, 6, 24), "Microsoft Corporation KEK 2K CA 2023"),
        ("Microsoft UEFI CA 2011", "db", new DateOnly(2026, 6, 27), "Microsoft UEFI CA 2023"),
        ("Microsoft Windows Production PCA 2011", "db", new DateOnly(2026, 10, 19), "Windows UEFI CA 2023"),
    ];

    public const string CertSource = "https://support.microsoft.com/en-us/topic/windows-secure-boot-certificate-expiration-and-ca-updates-7ff40d33-95dc-4c3c-8725-a9b95457578e";

    /// <summary>TPM の PCR (UAPI Linux TPM PCR Registry。TCG の原典は今回読めなかった)。</summary>
    public static readonly IReadOnlyList<(int Pcr, string What)> Pcrs =
    [
        (0, "ファームウェアのコード"),
        (1, "プラットフォームの設定"),
        (2, "オプション ROM"),
        (4, "ブートローダー"),
        (5, "パーティション表"),
        (7, "Secure Boot の状態と証明書"),
    ];

    public const string PcrSource = "https://uapi-group.org/specifications/specs/linux_tpm_pcr_registry/";

    /// <summary>ドライバー・サービスの開始の種類 (Microsoft Learn)。</summary>
    public static readonly IReadOnlyList<(int Value, string Name, string Who)> StartTypes =
    [
        (0, "BOOT_START", "OS ローダーがカーネルより先に読み込む"),
        (1, "SYSTEM_START", "カーネルの初期化中に読み込む"),
        (2, "AUTO_START", "SCM が起動時に開始する"),
        (3, "DEMAND_START", "必要になったら (PnP が見つけたら)"),
        (4, "DISABLED", "読み込まない"),
    ];

    public const string StartTypeSource = "https://learn.microsoft.com/en-us/windows-hardware/drivers/install/specifying-driver-load-order";

    /// <summary>Windows の起動の段階 (Microsoft Learn)。</summary>
    public static readonly IReadOnlyList<(string Phase, string File)> WindowsPhases =
    [
        ("PreBoot", "UEFI ファームウェア"),
        ("Windows Boot Manager", @"\EFI\Microsoft\Boot\bootmgfw.efi"),
        ("Windows OS Loader", @"%SystemRoot%\system32\winload.efi"),
        ("Windows NT OS Kernel", @"%SystemRoot%\system32\ntoskrnl.exe"),
    ];

    public const string WindowsPhaseSource = "https://learn.microsoft.com/en-us/troubleshoot/windows-client/performance/windows-boot-issues-troubleshooting";

    /// <summary>起動のころのプロセスの役割。</summary>
    public static readonly IReadOnlyDictionary<string, string> ProcessRoles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["System"] = "カーネルそのもの (PID 4)",
        ["Registry"] = "レジストリのデータを持つ",
        ["smss.exe"] = "セッションマネージャー",
        ["csrss.exe"] = "Win32 の下支え",
        ["wininit.exe"] = "セッション 0 の初期化",
        ["services.exe"] = "サービス管理 (SCM)",
        ["lsass.exe"] = "認証",
        ["LsaIso.exe"] = "資格情報の隔離 (VBS)",
        ["winlogon.exe"] = "サインインの管理",
        ["fontdrvhost.exe"] = "フォント処理",
        ["dwm.exe"] = "画面の合成",
        ["explorer.exe"] = "デスクトップとエクスプローラー",
        ["sqlservr.exe"] = "SQL Server",
        ["sqlbrowser.exe"] = "SQL Browser",
    };

    /// <summary>ベンダー ID (PCI)。</summary>
    public static readonly IReadOnlyDictionary<string, string> PciVendors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["8086"] = "Intel",
        ["10EC"] = "Realtek",
        ["1022"] = "AMD",
        ["10DE"] = "NVIDIA",
        ["144D"] = "Samsung",
        ["1414"] = "Microsoft",
        ["15B7"] = "SanDisk / WD",
        ["1AF4"] = "Red Hat (virtio)",
    };

    /// <summary>ACPI 表の意味。</summary>
    public static readonly IReadOnlyDictionary<string, string> AcpiTables = new Dictionary<string, string>
    {
        ["FACP"] = "固定ハード情報 (FADT)。DSDT を指す",
        ["APIC"] = "割り込みコントローラー (MADT)",
        ["MCFG"] = "PCIe の設定空間 (ECAM)",
        ["DMAR"] = "Intel の IOMMU",
        ["IVRS"] = "AMD の IOMMU",
        ["HPET"] = "高精度タイマー",
        ["SSDT"] = "追加の機器定義 (AML)",
        ["DSDT"] = "機器定義の本体 (AML)",
        ["FPDT"] = "ファームウェアの起動計測",
        ["TPM2"] = "TPM 2.0",
        ["BGRT"] = "起動ロゴの画像",
        ["MSDM"] = "Windows のライセンス情報",
        ["WSMT"] = "Windows SMM 保護の宣言",
        ["UEFI"] = "UEFI のデータ",
        ["DBG2"] = "デバッグポート",
        ["DBGP"] = "デバッグポート (旧)",
        ["LPIT"] = "低電力状態",
        ["NHLT"] = "オーディオ (マイク) の構成",
        ["PHAT"] = "プラットフォームの健全性",
        ["FIDT"] = "ファームウェアの識別",
    };

    /// <summary>Windows 11 の版 (Microsoft Learn release information, 2026-09-30 更新)。</summary>
    public static readonly IReadOnlyList<(string Version, string Released, string Build)> Windows11 =
    [
        ("26H2", "2026-09-29", "26300"),
        ("26H1", "2026-02-10", "28000 (新しい機器向け)"),
        ("25H2", "2025-09-30", "26200"),
        ("24H2", "2024-10-01", "26100"),
    ];

    public const string Windows11Source = "https://learn.microsoft.com/en-us/windows/release-health/windows11-release-information";

    public static string VendorOf(string ven) => PciVendors.TryGetValue(ven, out var n) ? n : "?";
}
