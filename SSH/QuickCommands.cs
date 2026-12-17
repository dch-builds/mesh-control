using MeshControl.Core;

namespace MeshControl.Ssh;

/// <summary>
/// Commande proposée par le menu « Commandes » du terminal.
/// </summary>
/// <param name="Label">Libellé du menu.</param>
/// <param name="Command">Texte envoyé au shell.</param>
/// <param name="Run">
/// Vrai : la commande part avec Entrée (lecture, navigation). Faux : elle est
/// seulement tapée, à vérifier puis valider — tout ce qui modifie la machine.
/// </param>
/// <param name="Note">Précision affichée dans l'info-bulle.</param>
internal sealed record QuickCommand(string Label, string Command, bool Run = true, string? Note = null);

/// <summary>Sous-menu du menu « Commandes ». Un élément null est un séparateur.</summary>
internal sealed record QuickCommandGroup(string Title, IReadOnlyList<QuickCommand?> Items);

/// <summary>
/// Commandes courantes de maintenance et de dépannage, écrites pour le shell
/// effectivement ouvert : cmd et PowerShell ne parlent pas la même langue, et
/// un shell administrateur tourne sous SYSTEM, dont le profil n'est pas celui
/// de l'utilisateur qu'on dépanne.
///
/// Seuls les libellés et les notes viennent de la table de traduction : le
/// texte des commandes, envoyé tel quel à la machine, ne se traduit jamais
/// (y compris le message de « shutdown » et les « serveur », « nom-du-service »
/// à remplacer, que les notes citent).
/// </summary>
internal static class QuickCommands
{
    public static IReadOnlyList<QuickCommandGroup> For(OSFamily os, ShellKind shell) =>
        os == OSFamily.Windows ? Windows(shell) : Unix();

    // MARK: - Windows

    private static IReadOnlyList<QuickCommandGroup> Windows(ShellKind shell)
    {
        var ps = shell is ShellKind.PowerShell or ShellKind.UserPowerShell;
        var asSystem = shell is ShellKind.Default or ShellKind.PowerShell;

        // Variante cmd ou PowerShell de la même action.
        string W(string cmd, string powershell) => ps ? powershell : cmd;

        // Script PowerShell, lancé tel quel ou depuis cmd. Il ne doit contenir
        // aucun guillemet double, qui fermerait l'argument côté cmd.
        string P(string script) => ps ? script : $"powershell -NoProfile -Command \"{script}\"";

        string Cd(string path) => ps ? $"cd '{path}'" : $"cd /d \"{path}\"";

        // Dossier calculé sur la machine par une expression PowerShell. Depuis
        // cmd, son résultat est récupéré par for /f (usebackq : l'expression
        // peut alors contenir des apostrophes).
        string CdTo(string expression) => ps
            ? $"Set-Location $({expression})"
            : $"for /f \"usebackq delims=\" %p in (`powershell -NoProfile -Command \"{expression}\"`) do @cd /d \"%p\"";

        // Dossiers de l'utilisateur, lus dans « Shell Folders » : les chemins y
        // sont absolus et suivent les redirections (OneDrive, partages). Sous
        // SYSTEM, c'est la ruche de l'utilisateur connecté à la console qu'on
        // consulte, retrouvée par son SID.
        var shellFolders = asSystem
            ? "$k='Registry::HKEY_USERS\\'+([Security.Principal.NTAccount](Get-CimInstance Win32_ComputerSystem).UserName).Translate([Security.Principal.SecurityIdentifier]).Value+'\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Shell Folders'"
            : "$k='HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Shell Folders'";
        string UserFolder(string value) => CdTo($"{shellFolders}; {value}");
        string Folder(string name) => $"(Get-ItemProperty $k).'{name}'";

        var userNote = asSystem ? Strings.QuickCmd_UserFolderNote : null;

        var folders = new QuickCommandGroup(Strings.QuickCmd_Folders,
        [
            new(Strings.QuickCmd_UserFolder,
                UserFolder($"Split-Path (Split-Path {Folder("Local AppData")})"), Note: userNote),
            new(Strings.Common_Desktop, UserFolder(Folder("Desktop")), Note: userNote),
            new(Strings.QuickCmd_Downloads, UserFolder(Folder("{374DE290-123F-4565-9164-39C4925E467B}")), Note: userNote),
            new("Documents", UserFolder(Folder("Personal")), Note: userNote),
            new("AppData (Roaming)", UserFolder(Folder("AppData")), Note: userNote),
            new("AppData (Local)", UserFolder(Folder("Local AppData")), Note: userNote),
            new(Strings.QuickCmd_UserTemp, UserFolder($"Join-Path {Folder("Local AppData")} 'Temp'"), Note: userNote),
            null,
            new(Strings.QuickCmd_UsersFolder, Cd("C:\\Users")),
            new("Program Files", Cd("C:\\Program Files")),
            new("Program Files (x86)", Cd("C:\\Program Files (x86)")),
            new("ProgramData", Cd("C:\\ProgramData")),
            new(Strings.QuickCmd_WindowsTemp, Cd("C:\\Windows\\Temp")),
            new(Strings.QuickCmd_HostsFolder, Cd("C:\\Windows\\System32\\drivers\\etc")),
            new(Strings.QuickCmd_DriveRoot, Cd("C:\\")),
        ]);

        var info = new QuickCommandGroup(Strings.QuickCmd_Info,
        [
            new(Strings.QuickCmd_LoggedInUsers, "query user"),
            new(Strings.Common_SystemInfo, "systeminfo"),
            new(Strings.QuickCmd_LastBoot, P("(Get-CimInstance Win32_OperatingSystem).LastBootUpTime")),
            new(Strings.QuickCmd_DiskSpace, P("Get-PSDrive -PSProvider FileSystem")),
            null,
            new(Strings.QuickCmd_TopMemoryProcesses,
                P("Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 15 Name,Id,@{n='Mo';e={[int]($_.WorkingSet64/1MB)}},CPU | Format-Table -AutoSize")),
            new(Strings.QuickCmd_StoppedAutoServices,
                P("Get-Service | Where-Object {$_.StartType -eq 'Automatic' -and $_.Status -ne 'Running'} | Format-Table -AutoSize Name,DisplayName,Status")),
            new(Strings.QuickCmd_InstalledSoftware,
                P("Get-ItemProperty HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*,HKLM:\\Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\* | Where-Object DisplayName | Sort-Object DisplayName | Format-Table -AutoSize DisplayName,DisplayVersion,Publisher")),
            new(Strings.QuickCmd_RecentUpdates,
                P("Get-HotFix | Sort-Object InstalledOn -Descending | Select-Object -First 10 | Format-Table -AutoSize HotFixID,Description,InstalledOn")),
            new(Strings.QuickCmd_RecentSystemErrors,
                P("Get-WinEvent -FilterHashtable @{LogName='System';Level=1,2} -MaxEvents 20 | Format-Table -AutoSize -Wrap TimeCreated,Id,ProviderName,Message")),
            new(Strings.QuickCmd_Printers,
                P("Get-Printer | Format-Table -AutoSize Name,DriverName,PortName,PrinterStatus")),
        ]);

        var network = new QuickCommandGroup(Strings.QuickCmd_Network,
        [
            new(Strings.QuickCmd_NetworkConfig, "ipconfig /all"),
            new(Strings.QuickCmd_PingInternet, "ping -n 4 8.8.8.8"),
            new(Strings.QuickCmd_TestDns, "nslookup www.google.com"),
            new(Strings.QuickCmd_TestPort, P("Test-NetConnection serveur -Port 443"), Run: false,
                Note: Strings.QuickCmd_TestPortNote),
            null,
            new(Strings.QuickCmd_ListeningPorts, "netstat -ano | findstr LISTENING"),
            new(Strings.QuickCmd_RoutingTable, "route print"),
            new(Strings.QuickCmd_NetworkDrives, "net use"),
            new(Strings.QuickCmd_FlushDns, "ipconfig /flushdns"),
        ]);

        var maintenance = new QuickCommandGroup("Maintenance",
        [
            new(Strings.QuickCmd_Sfc, "sfc /scannow", Run: false,
                Note: Strings.QuickCmd_SfcNote),
            new(Strings.QuickCmd_Dism, "DISM /Online /Cleanup-Image /RestoreHealth", Run: false,
                Note: Strings.QuickCmd_DismNote),
            new(Strings.QuickCmd_GpUpdate, "gpupdate /force", Run: false),
            // Connexions autorisées et service démarré ; pas de règle de pare-feu :
            // un tunnel de Mesh Control arrive par l'agent, sur la machine même.
            new(Strings.QuickCmd_EnableRdp,
                P("Set-ItemProperty -Path 'HKLM:\\System\\CurrentControlSet\\Control\\Terminal Server' -Name fDenyTSConnections -Value 0; Start-Service TermService"),
                Run: false, Note: Strings.QuickCmd_EnableRdpNote),
            null,
            new(Strings.QuickCmd_RestartSpooler,
                W("net stop spooler && net start spooler", "Restart-Service Spooler -Force"), Run: false),
            new(Strings.QuickCmd_ClearPrintQueue,
                W("net stop spooler && del /q /f \"%windir%\\System32\\spool\\PRINTERS\\*\" && net start spooler",
                  "Stop-Service Spooler -Force; Remove-Item \"$env:windir\\System32\\spool\\PRINTERS\\*\" -Force; Start-Service Spooler"),
                Run: false, Note: Strings.QuickCmd_ClearPrintQueueNote),
            new(Strings.QuickCmd_CleanWindowsTemp,
                W("del /q /f /s \"%windir%\\Temp\\*\"",
                  "Remove-Item \"$env:windir\\Temp\\*\" -Recurse -Force -ErrorAction SilentlyContinue"),
                Run: false, Note: Strings.QuickCmd_CleanWindowsTempNote),
            new(Strings.QuickCmd_RestartExplorer, "taskkill /f /im explorer.exe", Run: false,
                Note: Strings.QuickCmd_RestartExplorerNote),
            null,
            new(Strings.QuickCmd_RestartIn5Min,
                "shutdown /r /t 300 /c \"Maintenance : la machine redemarre dans 5 minutes.\"", Run: false,
                Note: Strings.QuickCmd_RestartIn5MinNoteWindows),
            new(Strings.QuickCmd_CancelShutdown, "shutdown /a"),
        ]);

        return [folders, info, network, maintenance];
    }

    // MARK: - Linux et macOS

    private static IReadOnlyList<QuickCommandGroup> Unix() =>
    [
        new(Strings.QuickCmd_Folders,
        [
            new(Strings.QuickCmd_HomeFolder, "cd ~"),
            new(Strings.QuickCmd_UsersHome, "cd /home"),
            new(Strings.QuickCmd_Logs, "cd /var/log"),
            new("Configuration (/etc)", "cd /etc"),
            new(Strings.QuickCmd_Temp, "cd /tmp"),
            new("Applications (/opt)", "cd /opt"),
        ]),
        new(Strings.QuickCmd_Info,
        [
            new(Strings.QuickCmd_LoggedInUsers, "who"),
            new(Strings.QuickCmd_System, "uname -a; cat /etc/os-release 2>/dev/null"),
            new(Strings.QuickCmd_Uptime, "uptime"),
            new(Strings.QuickCmd_DiskSpace, "df -h"),
            new(Strings.QuickCmd_Memory, "free -h"),
            null,
            new(Strings.QuickCmd_TopMemoryProcesses, "ps aux --sort=-%mem | head -n 15"),
            new(Strings.QuickCmd_FailedServices, "systemctl --failed"),
            new(Strings.QuickCmd_ErrorsSinceBoot, "journalctl -p err -b --no-pager | tail -n 40"),
        ]),
        new(Strings.QuickCmd_Network,
        [
            new(Strings.QuickCmd_NetworkAddresses, "ip -br address"),
            new(Strings.QuickCmd_PingInternet, "ping -c 4 8.8.8.8"),
            new(Strings.QuickCmd_TestDns, "getent hosts www.google.com"),
            new(Strings.QuickCmd_ListeningPorts, "ss -tulpn"),
            new(Strings.QuickCmd_RoutingTable, "ip route"),
        ]),
        new("Maintenance",
        [
            new(Strings.QuickCmd_AptUpdates, "apt update && apt list --upgradable", Run: false),
            new(Strings.QuickCmd_RestartService, "systemctl restart nom-du-service", Run: false,
                Note: Strings.QuickCmd_RestartServiceNote),
            new(Strings.QuickCmd_VacuumJournal, "journalctl --vacuum-time=7d", Run: false),
            null,
            new(Strings.QuickCmd_RestartIn5Min,
                "shutdown -r +5 \"Maintenance : la machine redemarre dans 5 minutes.\"", Run: false,
                Note: Strings.QuickCmd_RestartIn5MinNoteUnix),
            new(Strings.QuickCmd_CancelShutdown, "shutdown -c"),
        ]),
    ];
}
