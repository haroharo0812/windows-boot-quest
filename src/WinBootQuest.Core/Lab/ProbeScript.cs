namespace WinBootQuest.Core.Lab;

/// <summary>
/// この PC を調べる PowerShell スクリプト (Windows PowerShell 5.1 でも動く書き方)。
/// どれも「読むだけ」で、設定やファイルを書き換えない。管理者権限が要る項目は取れなければ空になる。
/// 出力は 1 行 1 項目の key=value (UTF-8)。
/// </summary>
public static class ProbeScript
{
    /// <summary>共通の前置き (出力を UTF-8 にし、key=value を書く関数 P を用意する)。</summary>
    public const string Prelude = """
        $ErrorActionPreference = 'SilentlyContinue'
        $ProgressPreference = 'SilentlyContinue'
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        function P($k, $v) { $s = (@($v) -join ' ') -replace "`r?`n", ' | '; [Console]::Out.WriteLine("$k=$s") }
        function D($d) { if ($d) { $d.ToString('yyyy-MM-dd HH:mm:ss.fff') } }
        function EvData($e) { $x = [xml]$e.ToXml(); (@($x.Event.EventData.Data) | ForEach-Object { "$($_.Name)=$($_.'#text')" }) -join ';' }

        """;

    /// <summary>全体を一度に調べる診断スクリプト。</summary>
    public const string Probe = Prelude + """
        P fw.type $env:firmware_type
        $b = Get-CimInstance Win32_BIOS
        P bios.vendor $b.Manufacturer; P bios.version $b.SMBIOSBIOSVersion; P bios.date (D $b.ReleaseDate)
        P smbios "$($b.SMBIOSMajorVersion).$($b.SMBIOSMinorVersion)"
        $bb = Get-CimInstance Win32_BaseBoard; P board "$($bb.Manufacturer) $($bb.Product)"
        $cs = Get-CimInstance Win32_ComputerSystem; P hypervisor $cs.HypervisorPresent
        $c = Get-CimInstance Win32_Processor | Select-Object -First 1
        P cpu.name $c.Name.Trim(); P cpu.cores $c.NumberOfCores; P cpu.threads $c.NumberOfLogicalProcessors
        P cpu.mhz $c.MaxClockSpeed; P cpu.l2 $c.L2CacheSize; P cpu.l3 $c.L3CacheSize
        P mem.modules ((Get-CimInstance Win32_PhysicalMemory | ForEach-Object { "$([math]::Round($_.Capacity/1GB))GB@$($_.Speed)MT/s:$($_.DeviceLocator)" }) -join ';')
        P mem.total ([math]::Round($cs.TotalPhysicalMemory/1MB))
        P disks ((Get-CimInstance Win32_DiskDrive | ForEach-Object { "$($_.Model)|$($_.InterfaceType)|$([math]::Round($_.Size/1GB))" }) -join ';')
        P disk.style ((Get-Disk | ForEach-Object { "$($_.Number):$($_.PartitionStyle):$($_.BusType)" }) -join ';')
        P partitions ((Get-Partition | ForEach-Object { "$($_.DiskNumber)-$($_.PartitionNumber):$($_.Type):$([math]::Round($_.Size/1MB))MB:$($_.DriveLetter)" }) -join ';')
        P volumes ((Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3' | ForEach-Object { "$($_.DeviceID)$($_.FileSystem):$([math]::Round($_.Size/1GB))GB:$([math]::Round($_.FreeSpace/1GB))GB" }) -join ';')

        $os = Get-CimInstance Win32_OperatingSystem
        $cv = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
        P os.caption $os.Caption; P os.build "$($os.BuildNumber).$($cv.UBR)"; P os.display $cv.DisplayVersion
        P os.boot (D $os.LastBootUpTime)
        P os.procs (Get-Process).Count
        P hiberboot (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power').HiberbootEnabled
        P secureboot (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\SecureBoot\State').UEFISecureBootEnabled
        $dg = Get-CimInstance -Namespace root\Microsoft\Windows\DeviceGuard Win32_DeviceGuard
        P vbs.status $dg.VirtualizationBasedSecurityStatus; P vbs.running ($dg.SecurityServicesRunning -join ',')

        foreach ($id in 30, 27, 32, 18, 20, 153) {
          $e = Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Boot'; Id = $id } -MaxEvents 1
          if ($e) { P "kb.$id" (EvData $e); P "kb.$id.time" (D $e.TimeCreated) }
        }
        $e = Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-General'; Id = 12 } -MaxEvents 1
        if ($e) { P kg.12 (EvData $e); P kg.12.time (D $e.TimeCreated) }
        $e = Get-WinEvent -FilterHashtable @{ LogName = 'System'; Id = 6005 } -MaxEvents 1
        if ($e) { P ev.6005 (D $e.TimeCreated) }

        $names = 'System','Registry','smss.exe','csrss.exe','wininit.exe','services.exe','lsass.exe','LsaIso.exe','winlogon.exe','fontdrvhost.exe','dwm.exe','userinit.exe','explorer.exe','MemCompression','sqlservr.exe','sqlbrowser.exe'
        P procs ((Get-CimInstance Win32_Process | Where-Object { $names -contains $_.Name } | Sort-Object CreationDate | ForEach-Object { "$($_.ProcessId),$($_.ParentProcessId),$($_.Name),$($_.SessionId),$(D $_.CreationDate)" }) -join ';')
        P svchost (Get-Process svchost).Count

        $svc = Get-CimInstance Win32_Service
        P svc.modes (($svc | Group-Object StartMode | ForEach-Object { "$($_.Name):$($_.Count)" }) -join ' ')
        P svc.delayed ($svc | Where-Object { $_.DelayedAutoStart }).Count
        P svc.running ($svc | Where-Object { $_.State -eq 'Running' }).Count
        $drv = Get-CimInstance Win32_SystemDriver
        P drv.modes (($drv | Group-Object StartMode | ForEach-Object { "$($_.Name):$($_.Count)" }) -join ' ')
        P drv.running ($drv | Where-Object { $_.State -eq 'Running' }).Count
        P drv.boot (($drv | Where-Object { $_.StartMode -eq 'Boot' -and $_.State -eq 'Running' } | Select-Object -ExpandProperty Name) -join ' ')

        $pnp = Get-CimInstance Win32_PnPEntity
        P pnp.total $pnp.Count
        P pnp.problem ($pnp | Where-Object { $_.ConfigManagerErrorCode -ne 0 }).Count
        P pnp.classes (($pnp | Group-Object PNPClass | Sort-Object Count -Descending | Select-Object -First 14 | ForEach-Object { "$($_.Name):$($_.Count)" }) -join ' ')
        P pnp.enums (($pnp | ForEach-Object { $_.PNPDeviceID.Split('\')[0] } | Group-Object | Sort-Object Count -Descending | Select-Object -First 10 | ForEach-Object { "$($_.Name):$($_.Count)" }) -join ' ')
        P pci (($pnp | Where-Object { $_.PNPDeviceID -like 'PCI\*' } | ForEach-Object { "$($_.Name)|$(($_.PNPDeviceID -split '\\')[1])|$($_.Service)" }) -join ';')

        P net ((Get-NetAdapter -Physical | ForEach-Object { "$($_.Name)|$($_.InterfaceDescription)|$($_.LinkSpeed)|$($_.Status)" }) -join ';')
        P listen ((Get-NetTCPConnection -State Listen | Group-Object OwningProcess | ForEach-Object { $pp = Get-Process -Id $_.Name; "$($pp.ProcessName):$((@($_.Group.LocalPort) | Sort-Object -Unique) -join '/')" } | Sort-Object) -join ';')

        P sql.services ((Get-CimInstance Win32_Service | Where-Object { $_.Name -like 'MSSQL*' -or $_.Name -like 'SQL*' } | ForEach-Object { "$($_.Name)|$($_.State)|$($_.StartMode)|$($_.DelayedAutoStart)|$($_.ProcessId)" }) -join ';')
        P sql.listen ((Get-NetTCPConnection -State Listen | Where-Object { (Get-Process -Id $_.OwningProcess).ProcessName -eq 'sqlservr' } | ForEach-Object { "$($_.LocalAddress):$($_.LocalPort)" } | Sort-Object -Unique) -join ' ')
        P sql.udp ((Get-NetUDPEndpoint -LocalPort 1434 | ForEach-Object { "$($_.LocalAddress):1434:$((Get-Process -Id $_.OwningProcess).ProcessName)" }) -join ' ')
        $sqlcmd = (Get-Command sqlcmd).Source
        if ($sqlcmd) {
          $q = "SET NOCOUNT ON; SELECT CONVERT(varchar(23),sqlserver_start_time,121) FROM sys.dm_os_sys_info; SELECT SERVERPROPERTY('ProductVersion'); SELECT SERVERPROPERTY('Edition'); SELECT CONVERT(varchar(23),create_date,121) FROM sys.databases WHERE name='tempdb'; SELECT net_transport + '/' + auth_scheme FROM sys.dm_exec_connections WHERE session_id=@@SPID; SELECT COUNT(*) FROM sys.databases;"
          $r = & $sqlcmd -S '.\SQLEXPRESS' -E -C -h -1 -W -l 5 -Q $q 2>$null
          P sql.query (($r | Where-Object { $_ -and $_.Trim() }) -join ';')
        }
        P dotnet ((& dotnet --list-runtimes 2>$null | ForEach-Object { ($_ -split ' \[')[0] }) -join ';')
        P end ok
        """;

    /// <summary>実験 1 つ分 (PowerShell で流す)。</summary>
    public sealed record Experiment(string Id, string Title, string Purpose, string Script, double ExpectedSeconds);

    public static readonly IReadOnlyList<Experiment> Experiments =
    [
        new("child", "プロセスの親子の実験", "cmd を起動して ping を走らせ、親子関係 (PID・親 PID・セッション) を見る",
            Prelude + """
            $cmd = Start-Process cmd.exe -ArgumentList '/c ping -n 4 127.0.0.1 >nul' -WindowStyle Hidden -PassThru
            Start-Sleep -Milliseconds 700
            $me = Get-CimInstance Win32_Process -Filter "ProcessId=$PID"
            P self "$PID,$($me.ParentProcessId),powershell"
            Get-CimInstance Win32_Process -Filter "ParentProcessId=$($cmd.Id) OR ProcessId=$($cmd.Id)" | ForEach-Object { P proc "$($_.ProcessId),$($_.ParentProcessId),$($_.Name),$($_.SessionId)" }
            $cmd.WaitForExit(6000) | Out-Null
            P exited $cmd.HasExited
            """, 4),
        new("sqlconn", "SQL Server への接続の実験", "同じ PC の SQL Server に、共有メモリと TCP の 2 通りでつなぎ、使われた経路を見る",
            Prelude + """
            $sqlcmd = (Get-Command sqlcmd).Source
            if (-not $sqlcmd) { P error 'sqlcmd がありません'; return }
            $port = (Get-NetTCPConnection -State Listen | Where-Object { (Get-Process -Id $_.OwningProcess).ProcessName -eq 'sqlservr' } | Select-Object -First 1).LocalPort
            P port $port
            $q = "SET NOCOUNT ON; SELECT net_transport + '/' + auth_scheme + '/' + CONVERT(varchar(10), session_id) FROM sys.dm_exec_connections WHERE session_id=@@SPID"
            $sw = [Diagnostics.Stopwatch]::StartNew(); $a = & $sqlcmd -S '.\SQLEXPRESS' -E -C -h -1 -W -l 5 -Q $q; P shm "$($a -join ''),$($sw.ElapsedMilliseconds)ms"
            if ($port) { $sw.Restart(); $t = & $sqlcmd -S "tcp:127.0.0.1,$port" -E -C -h -1 -W -l 5 -Q $q; P tcp "$($t -join ''),$($sw.ElapsedMilliseconds)ms" }
            """, 4),
        new("deps", "サービスの依存関係の実験", "SQL Server や WMI などのサービスが、どのサービスに頼って起動するかを見る",
            Prelude + """
            foreach ($n in 'MSSQL$SQLEXPRESS', 'Winmgmt', 'Dnscache', 'LanmanServer') {
              $s = Get-Service -Name $n
              if ($s) { P dep "$n|$($s.Status)|$((@($s.ServicesDependedOn) | ForEach-Object Name) -join ',')|$((@($s.DependentServices) | ForEach-Object Name) -join ',')" }
            }
            """, 2),
        new("ports", "ポートの持ち主の実験", "待ち受けている TCP ポートと、それを開いているプロセス・サービスを対応づける",
            Prelude + """
            Get-NetTCPConnection -State Listen | Sort-Object LocalPort -Unique | Select-Object -First 24 | ForEach-Object {
              $pp = Get-Process -Id $_.OwningProcess
              $svc = (Get-CimInstance Win32_Service -Filter "ProcessId=$($_.OwningProcess)" | Select-Object -First 2 -ExpandProperty Name) -join ','
              P port "$($_.LocalPort)|$($pp.ProcessName)|$($_.OwningProcess)|$svc"
            }
            """, 6),
        new("driver", "ドライバーの実体の実験", "ディスクとネットワークのデバイスに入っているドライバーの版・提供元・INF を見る",
            Prelude + """
            Get-CimInstance Win32_PnPSignedDriver | Where-Object { $_.DeviceClass -in 'DISKDRIVE','HDC','SCSIADAPTER','NET','DISPLAY' -and $_.DeviceName } | Select-Object -First 12 | ForEach-Object {
              P drv "$($_.DeviceClass)|$($_.DeviceName)|$($_.DriverVersion)|$($_.DriverProviderName)|$($_.InfName)|$($_.IsSigned)"
            }
            """, 5),
    ];
}
