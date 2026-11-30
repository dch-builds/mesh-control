using System.Globalization;

namespace MeshControl.DemoServer;

/// <summary>
/// Jeu de données anglais (option --lang en), pour les captures de la version
/// anglaise. Même entreprise, mêmes machines et mêmes états que le jeu
/// français (DemoData.French.cs), dans le même ordre ; les sorties Windows
/// sont celles d'un Windows anglais (en-US).
/// </summary>
internal sealed class EnglishDemoData : DemoData
{
    public override DemoLanguage Language => DemoLanguage.English;
    public override CultureInfo Culture { get; } = new("en-US");
    public override string ImageSuffix => "-en";

    // MARK: - Comptes, groupes et machines

    public override DemoUser Me { get; } = new("alex.morgan", "Alex Morgan", "alex.morgan@example.com");

    private static readonly DemoUser Jordan = new("jordan.lee", "Jordan Lee", "jordan.lee@example.com");
    private static readonly DemoUser Sam = new("sam.taylor", "Sam Taylor", "sam.taylor@example.com");

    public override IReadOnlyList<DemoUser> Colleagues { get; } = [Jordan, Sam];

    public override List<DemoMesh> BuildMeshes() =>
    [
        new("frontdesk", "Front desk", "Front desk and meeting room PCs"),
        new("accounting", "Accounting", "Accounting department — 2nd floor"),
        new("management", "Management", "Management workstations"),
        new("workshop", "Workshop", "Production PCs and scanning station"),
        new("servers", "Servers", "Server room and virtual machines"),
        new("remote", "Remote workers", "Laptops for mobile staff"),
    ];

    public override List<DemoNode> BuildNodes() =>
    [
        // Front desk
        Win11("frontdesk", "FRONTDESK-01", SiegeIp, online: true, desc: "Front desk PC"),
        Win11("frontdesk", "MEETING-ROOM", SiegeIp, online: false, seenMinutesAgo: 130, desc: "Meeting room PC"),

        // Accounting
        Win11("accounting", "ACCT-01", SiegeIp, online: true, displays: 2)
            .WithSession("kvm", Jordan),
        Win11("accounting", "ACCT-02", SiegeIp, online: true),
        Win11("accounting", "ACCT-03", SiegeIp, online: true),
        Win11("accounting", "ACCT-04", SiegeIp, online: false, seenMinutesAgo: 3 * 24 * 60 + 40),
        Win11("accounting", "ACCT-05", SiegeIp, online: true),

        // Management
        Win11("management", "MGMT-LAPTOP", SiegeIp, online: true, laptop: true),
        Mac("management", "MGMT-MACBOOK", SiegeIp, online: true),
        Win11("management", "MGMT-ASSISTANT", SiegeIp, online: false, seenMinutesAgo: 14 * 60),

        // Workshop
        Win10("workshop", "WORKSHOP-PC01", AtelierIp, online: true),
        Win10("workshop", "WORKSHOP-PC02", AtelierIp, online: true),
        Win10("workshop", "WORKSHOP-PC03", AtelierIp, online: false, seenMinutesAgo: 45 * 24 * 60,
              desc: "Replaced, to be retired"),
        Win10("workshop", "WORKSHOP-SCAN", AtelierIp, online: true, desc: "Scanning station"),

        // Servers
        WinServer("servers", "SRV-DC01", "192.0.2.10", online: true, desc: "Domain controller"),
        WinServer("servers", "SRV-FILES", "192.0.2.11", online: true, desc: "File shares")
            .WithSession("terminal", Sam),
        Linux("servers", "SRV-WEB01", "192.0.2.20", "Ubuntu 24.04.1 LTS", online: true, desc: "Intranet"),
        Linux("servers", "SRV-BACKUP", "192.0.2.21", "Debian GNU/Linux 12 (bookworm)", online: true,
              desc: "Nightly backups"),
        Linux("servers", "SRV-MONITORING", "192.0.2.22", "Ubuntu 22.04.5 LTS", online: false,
              seenMinutesAgo: 22, desc: "Network monitoring"),

        // Remote workers
        Win11("remote", "LAPTOP-01", "203.0.113.54", online: true, laptop: true),
        Win11("remote", "LAPTOP-02", "203.0.113.87", online: false, laptop: true, seenMinutesAgo: 26 * 60),
        Win11("remote", "LAPTOP-03", "203.0.113.120", online: false, laptop: true, seenMinutesAgo: 5 * 24 * 60),
        Win11("remote", "LAPTOP-04", "203.0.113.203", online: false, laptop: true,
              seenMinutesAgo: 62 * 24 * 60),
        Mac("remote", "MACBOOK-SALES", "203.0.113.31", online: true),
    ];

    public override string LocalUser(DemoNode node) => node.MeshKey switch
    {
        "frontdesk" => "frontdesk",
        "accounting" => "accounting",
        "management" => "management",
        "workshop" => "workshop",
        "remote" => "remote",
        _ when node.Os is OsKind.Linux => "admin",
        _ => Administrator,
    };

    protected override string Windows11Desc => "Microsoft Windows 11 Pro - 24H2/26100";
    protected override string Windows10Desc => "Microsoft Windows 10 Pro - 22H2/19045";

    // MARK: - Domaine et comptes Windows

    public override string Domain => "EXAMPLE";
    public override string DnsDomain => "corp.example.com";
    public override string DomainController => "srv-dc01";
    public override string Administrator => "Administrator";
    public override string SystemAccount => "NT AUTHORITY\\SYSTEM";
    public override string LocalServiceAccount => "NT AUTHORITY\\LOCAL SERVICE";
    public override string NetworkServiceAccount => "NT AUTHORITY\\NETWORK SERVICE";

    // MARK: - Fichiers

    public override DemoFileNames Files { get; } = new()
    {
        InvoiceApp = "Invoice Pro",
        InvoiceExe = "InvoicePro.exe",
        License = "license.txt",

        BackupProcedure = "Backup procedure.pdf",
        SupplierList = "Supplier list.xlsx",
        InvoicesFolder = "Invoices 2026",
        InvoicePrefix = "INV-2026-",
        Templates = "Templates",
        LetterTemplate = "Letter template.docx",
        QuoteTemplate = "Quote template.xlsx",
        Budget = "Budget 2027 — forecast.xlsx",
        MeetingMinutes = "Meeting minutes 11-14.docx",
        PrinterDriver = "printer-driver-v5.2.zip",
        BankStatement = "bank-statement-october.pdf",

        WorkstationInventory = "workstation-inventory.csv",
        NightlyBackupScript = "nightly-backup.ps1",
        ProfileCleanupScript = "profile-cleanup.ps1",
        Shares = "Shares",
        CommonShare = "Common",
        LeaveSchedule = "Leave schedule 2027.xlsx",
        StaffDirectory = "Staff directory.pdf",
        AccountingShare = "Accounting",
        YearEndClose = "Year-end close 2026",
        ManagementShare = "Management",
        WorkshopShare = "Workshop",
        Drawings = "Drawings",

        BackupScript = "backup.sh",
        LogRotationScript = "rotate-logs.sh",
        DiskCheckScript = "check-disks.sh",
        BackupArchivePrefix = "backup-",

        CustomerPresentation = "Customer presentation.key",
        ContractTemplate = "Contract template.pages",
        PriceList = "Rates 2027.numbers",
        Catalog = "catalog-2027.pdf",
    };

    // MARK: - Informations système

    public override string OsArchitecture64 => "64-bit";
    protected override string GigabyteUnit => "GB";
    public override string ServerManufacturer => "Example Systems";
    public override string ServerModel => "XR-200 rack server (virtual machine)";
    public override string PcManufacturer => "Example Computers";
    public override string LaptopModel => "Pro 14 G5 Laptop";
    public override string DesktopModel => "M70 Desktop";
    public override string FirmwareVendor => "Example Firmware";
    public override string MacFirmwareDate => "10/15/2024";

    // MARK: - Divers

    public override string Clipboard => "Invoice INV-2026-0412 — $1,240.00";
    public override string NotesMachine => "FRONTDESK-01";
    public override string NotesPaste => @"\\SRV-FILES\Common\printer-driver-v5.2.zip";
    public override string NotesCopy => "ACCT-03";
    public override string DefaultGuestName => "Guest";
    public override string DownloadedFileLine => "Mesh Control demo file — placeholder content.\n";

    public override string LinuxNotes =>
        "- Check nginx log rotation\r\n- Renew the intranet certificate in January\r\n"
        + "- Plan the upgrade to the next release\r\n";

    // MARK: - Terminal Windows

    public override string CmdBanner =>
        "Microsoft Windows [Version 10.0.26100.2314]\r\n(c) Microsoft Corporation. All rights reserved.\r\n\r\n";

    public override string PowerShellBanner =>
        "Windows PowerShell\r\nCopyright (C) Microsoft Corporation. All rights reserved.\r\n\r\n";

    public override string VerOutput => "\r\nMicrosoft Windows [Version 10.0.26100.2314]\r\n\r\n";

    public override string WhoAmISystem => "nt authority\\system";

    public override string IpConfig(string ip) =>
        "\r\nWindows IP Configuration\r\n\r\n\r\nEthernet adapter Ethernet:\r\n\r\n"
        + $"   Connection-specific DNS Suffix  . : {DnsDomain}\r\n"
        + $"   IPv4 Address. . . . . . . . . . . : {ip}\r\n"
        + "   Subnet Mask . . . . . . . . . . . : 255.255.255.0\r\n"
        + "   Default Gateway . . . . . . . . . : 192.168.10.1\r\n\r\n";

    public override string Ping(string target) =>
        $"\r\nPinging {target} [192.168.10.10] with 32 bytes of data:\r\n"
        + string.Concat(Enumerable.Repeat("Reply from 192.168.10.10: bytes=32 time<1ms TTL=128\r\n", 4))
        + "\r\nPing statistics for 192.168.10.10:\r\n"
        + "    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\r\n\r\n";

    public override string GpUpdate =>
        "Updating policy...\r\n\r\n"
        + "Computer Policy update has completed successfully.\r\n"
        + "User Policy update has completed successfully.\r\n\r\n";

    public override string SystemInfo(string host, string osName, DateTime bootTime) =>
        $"\r\nHost Name:                 {host}\r\n"
        + $"OS Name:                   {osName}\r\n"
        + "OS Manufacturer:           Microsoft Corporation\r\n"
        + "OS Configuration:          Member Workstation\r\n"
        + "Registered Owner:          IT department\r\n"
        + "Registered Organization:   Example\r\n"
        + $"System Boot Time:          {bootTime.ToString("M/d/yyyy, h:mm:ss tt", Culture)}\r\n"
        + $"Domain:                    {DnsDomain}\r\n\r\n";

    public override string GetDate(DateTime now) => $"\r\n{now.ToString("dddd, MMMM d, yyyy h:mm:ss tt", Culture)}\r\n\r\n\r\n";

    public override string TaskListHeader =>
        "\r\nImage Name                     PID Session Name        Session#    Mem Usage\r\n"
        + "========================= ======== ================ =========== ============\r\n";

    public override string TaskListMemoryUnit => "K";

    public override IReadOnlyDictionary<string, string> ServiceLabels { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BITS"] = "Background Intelligent Transfer Service",
            ["Dhcp"] = "DHCP Client",
            ["Dnscache"] = "DNS Client",
            ["EventLog"] = "Windows Event Log",
            ["Mesh Agent"] = "Mesh Agent",
            ["Spooler"] = "Print Spooler",
            ["W32Time"] = "Windows Time",
            ["WinRM"] = "Windows Remote Management (WS-Management)",
            ["wuauserv"] = "Windows Update",
        };

    public override string RestartServiceWarning(string label) =>
        $"\x1b[33mWARNING: Waiting for service '{label}' to start...\x1b[0m\r\n";

    public override string CmdNotRecognized(string command) =>
        $"'{command}' is not recognized as an internal or external command,\r\n"
        + "operable program or batch file.\r\n\r\n";

    public override string PsNotRecognized(string command) =>
        $"\x1b[91m{command} : The term '{command}' is not recognized as the name of a cmdlet, function, "
        + "script file, or operable program. Check the spelling of the name, or if a path was included, "
        + "verify that the path is correct and try again.\x1b[0m\r\n";

    public override string CmdPathNotFound => "The system cannot find the path specified.\r\n\r\n";

    public override string PsPathNotFound(string path) =>
        $"\x1b[91mSet-Location : Cannot find path '{path}' because it does not exist.\x1b[0m\r\n";

    public override string CmdDirHeader(char drive, string directory) =>
        $" Volume in drive {drive} is System\r\n Volume Serial Number is 4E2A-91C7\r\n\r\n"
        + $" Directory of {directory}\r\n\r\n";

    public override string CmdFileNotFound => "File Not Found\r\n\r\n";

    public override string CmdDirDate(DateTimeOffset date) => date.ToString("MM/dd/yyyy  hh:mm tt", Culture);

    public override string CmdDirFooter(int files, long bytes, int directories) =>
        string.Create(Culture, $"{files,16} File(s) {bytes,14:N0} bytes\r\n")
        + $"{directories,16} Dir(s)  287,034,912,768 bytes free\r\n\r\n";

    public override string PsDirHeader(string directory) =>
        $"\r\n\r\n    Directory: {directory}\r\n\r\n\r\n"
        + "Mode                 LastWriteTime         Length Name\r\n"
        + "----                 -------------         ------ ----\r\n";

    // PowerShell 5.1 : date courte sur 10 colonnes, heure courte sur 8. Formats
    // explicites : ceux de la culture peuvent contenir une espace fine insécable.
    public override string PsDirDate(DateTimeOffset date)
        => $"{date.ToString("M/d/yyyy", Culture),10} {date.ToString("h:mm tt", Culture),8}";
}
