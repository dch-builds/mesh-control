using System.Text.Json;

namespace MeshControl.DemoServer;

public sealed record DemoProcess(int Pid, string Cmd, string User);

/// <summary>
/// Listes de processus inventées, selon le système de la machine. Les comptes
/// Windows (autorité NT, domaine) et le logiciel de factures viennent de la
/// langue des données.
/// </summary>
public static class DemoProcesses
{
    public static List<DemoProcess> For(DemoNode node, DemoData data)
    {
        var system = data.SystemAccount;
        var user = data.LocalUser(node);
        var pid = 100 + (DemoData.StableHash(node.Name) % 50) * 4;
        int Next() => pid += 4 + pid % 11 * 4;

        var list = new List<DemoProcess>();
        void Add(string cmd, string who) => list.Add(new DemoProcess(Next(), cmd, who));

        switch (node.Os)
        {
            case OsKind.Windows:
            case OsKind.WindowsServer:
                list.Add(new DemoProcess(4, "System", system));
                Add("Registry", system);
                Add("smss.exe", system);
                Add("csrss.exe", system);
                Add("wininit.exe", system);
                Add("services.exe", system);
                Add("lsass.exe", system);
                for (var i = 0; i < 6; i++)
                    Add("svchost.exe", i % 3 == 0 ? system : i % 3 == 1 ? data.LocalServiceAccount : data.NetworkServiceAccount);
                Add("spoolsv.exe", system);
                Add("MeshAgent.exe", system);
                Add("dwm.exe", "Window Manager\\DWM-1");
                var who = $"{data.Domain}\\{user}";
                if (node.Os == OsKind.WindowsServer)
                {
                    Add("dns.exe", system);
                    Add("ntfrs.exe", system);
                    Add("LsaIso.exe", system);
                    Add("ServerManager.exe", who);
                    Add("powershell.exe", who);
                }
                else
                {
                    Add("explorer.exe", who);
                    Add("SearchHost.exe", who);
                    Add("msedge.exe", who);
                    Add("msedge.exe", who);
                    Add("msedge.exe", who);
                    Add(data.Files.InvoiceExe, who);
                    Add("OUTLOOK.EXE", who);
                    Add("notepad.exe", who);
                    Add("SecurityHealthSystray.exe", who);
                }
                break;

            case OsKind.MacOS:
                list.Add(new DemoProcess(1, "launchd", "root"));
                Add("kernel_task", "root");
                Add("WindowServer", "_windowserver");
                Add("loginwindow", user);
                Add("meshagent", "root");
                Add("Finder", user);
                Add("Dock", user);
                Add("Safari", user);
                Add("Mail", user);
                Add(data.Files.InvoiceApp, user);
                break;

            default:
                list.Add(new DemoProcess(1, "systemd", "root"));
                Add("systemd-journald", "root");
                Add("systemd-udevd", "root");
                Add("cron", "root");
                Add("rsyslogd", "syslog");
                Add("sshd", "root");
                Add("meshagent", "root");
                if (node.Name.Contains("WEB"))
                {
                    Add("nginx: master process", "root");
                    Add("nginx: worker process", "www-data");
                    Add("nginx: worker process", "www-data");
                    Add("php-fpm8.3", "www-data");
                }
                else if (node.Name.Contains("BACKUP"))
                {
                    Add("rsync", "root");
                    Add("borg", "root");
                }
                Add("bash", "admin");
                break;
        }
        return list;
    }

    /// <summary>Valeur « ps » d'un agent : un objet JSON { pid: {...} } transmis sous forme de chaîne.</summary>
    public static string ToAgentJson(List<DemoProcess> processes)
        => JsonSerializer.Serialize(
            processes.ToDictionary(p => p.Pid.ToString(), p => new { pid = p.Pid, cmd = p.Cmd, user = p.User }),
            WsPeer.Json);
}

/// <summary>
/// Réponse inventée à la commande console « sysinfo ». Le nom du système, les
/// tailles en clair, les fabricants et les modèles viennent de la langue des données.
/// </summary>
public static class DemoSysInfo
{
    private const long Go = 1024L * 1024 * 1024;

    public static string Text(DemoNode node, DemoData data)
    {
        var seed = DemoData.StableHash(node.Name);
        var serial = $"DEMO{seed % 1_000_000:000000}";

        object hardware = node.Os switch
        {
            OsKind.Windows or OsKind.WindowsServer => new
            {
                windows = new
                {
                    osinfo = new
                    {
                        // « Microsoft Windows 11 Professionnel - 24H2/26100 » → « Microsoft Windows 11 Professionnel »
                        Caption = node.OsDesc.Split(" - ")[0],
                        Version = node.Os == OsKind.WindowsServer ? "10.0.20348" : node.OsDesc.Contains("Windows 10") ? "10.0.19045" : "10.0.26100",
                        BuildNumber = node.Os == OsKind.WindowsServer ? "20348" : node.OsDesc.Contains("Windows 10") ? "19045" : "26100",
                        OSArchitecture = data.OsArchitecture64,
                        InstallDate = "20250314093012.000000+060",
                        LastBootUpTime = DateTime.Now.AddHours(-(3 + seed % 40)).ToString("yyyyMMddHHmmss") + ".500000+060",
                    },
                    cpu = new[]
                    {
                        node.Os == OsKind.WindowsServer
                            ? new { Name = "Intel(R) Xeon(R) Silver 4310 CPU @ 2.10GHz", NumberOfCores = 12 }
                            : new { Name = "Intel(R) Core(TM) i5-12500 CPU @ 3.00GHz", NumberOfCores = 6 },
                    },
                    memory = node.Os == OsKind.WindowsServer
                        ? new[] { Bank(32), Bank(32) }
                        : new[] { Bank(8), Bank(8) },
                    partitions = node.Os == OsKind.WindowsServer
                        ? new[] { Part("C:", 128, 61), Part("D:", 2048, 1210) }
                        : new[] { Part("C:", 512, 287) },
                },
                identifiers = Identifiers(node, serial, data),
            },
            OsKind.MacOS => new
            {
                darwin = new
                {
                    os = new { Name = "macOS", Version = "15.1", BuildNumber = "24B83", Arch = "arm64" },
                    cpu = new { model = "Apple M3", cores = 8 },
                    memory = new { total = data.Gigabytes(16), free = data.Gigabytes(6.8) },
                    drives = new[] { new { mount = "/", size = 494L * Go, free = 212L * Go } },
                },
                identifiers = Identifiers(node, serial, data),
            },
            _ => new
            {
                linux = new
                {
                    os = new
                    {
                        Distribution = node.OsDesc,
                        Version = node.OsDesc.Contains("Debian") ? "12" : node.OsDesc.Contains("24.04") ? "24.04" : "22.04",
                        Arch = "x86_64",
                    },
                    cpu = new { model = "Intel(R) Xeon(R) Silver 4310 CPU @ 2.10GHz", cores = 4 },
                    memory = new { total = data.Gigabytes(16), free = data.Gigabytes(9.2) },
                    drives = node.Name.Contains("BACKUP")
                        ? new[] { new { mount = "/", size = 98L * Go, free = 61L * Go }, new { mount = "/var/backups", size = 3726L * Go, free = 1488L * Go } }
                        : new[] { new { mount = "/", size = 98L * Go, free = 57L * Go } },
                },
                identifiers = Identifiers(node, serial, data),
            },
        };

        return JsonSerializer.Serialize(new { hardware }, WsPeer.Json);

        static object Bank(int gigabytes) => new { Capacity = (gigabytes * Go).ToString(), Speed = 3200 };
        static object Part(string name, long sizeGo, long freeGo) => new { Caption = name, Size = sizeGo * Go, FreeSpace = freeGo * Go };
    }

    private static object Identifiers(DemoNode node, string serial, DemoData data) => node.Os switch
    {
        OsKind.WindowsServer or OsKind.Linux => new
        {
            system_manufacturer = data.ServerManufacturer,
            system_product_name = data.ServerModel,
            system_serial_number = serial,
            bios_vendor = data.FirmwareVendor,
            bios_version = "2.14.1",
            bios_date = "04/03/2025",
        },
        OsKind.MacOS => new
        {
            system_manufacturer = "Apple Inc.",
            system_product_name = "MacBook Air (M3, 2024)",
            system_serial_number = serial,
            bios_vendor = "Apple Inc.",
            bios_version = "11881.41.5",
            bios_date = data.MacFirmwareDate,
        },
        _ => new
        {
            system_manufacturer = data.PcManufacturer,
            system_product_name = node.Icon == 2 ? data.LaptopModel : data.DesktopModel,
            system_serial_number = serial,
            bios_vendor = data.FirmwareVendor,
            bios_version = "1.22.0",
            bios_date = "12/06/2025",
        },
    };
}
