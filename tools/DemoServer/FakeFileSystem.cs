namespace MeshControl.DemoServer;

/// <summary>Fichier ou dossier du système de fichiers fictif.</summary>
public sealed class FsEntry(string name, bool isDirectory, long size, DateTimeOffset modified)
{
    public string Name { get; set; } = name;
    public bool IsDirectory { get; } = isDirectory;
    public long Size { get; set; } = size;
    public DateTimeOffset Modified { get; set; } = modified;
    public List<FsEntry> Children { get; } = new();

    /// <summary>Lecteur Windows : type (FIXED, REMOVABLE…) et espace libre.</summary>
    public string? DriveType { get; init; }
    public long FreeBytes { get; init; }

    public FsEntry? Child(string name)
        => Children.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    public FsEntry Dir(string name, double daysAgo = 30, Action<FsEntry>? fill = null)
    {
        var dir = Child(name) ?? Add(new FsEntry(name, true, 0, Ago(daysAgo)));
        fill?.Invoke(dir);
        return dir;
    }

    public FsEntry File(string name, long size, double daysAgo = 10)
        => Add(new FsEntry(name, false, size, Ago(daysAgo)));

    private FsEntry Add(FsEntry entry)
    {
        Children.Add(entry);
        return entry;
    }

    public static DateTimeOffset Ago(double days)
        => DateTimeOffset.Now.AddDays(-days).AddMinutes(-(Math.Abs(days * 7919) % 600));
}

/// <summary>
/// Arborescence inventée d'une machine. Sous Windows, la racine contient les
/// lecteurs ; ailleurs, c'est « / ».
/// </summary>
public sealed class FakeFileSystem
{
    private const long Ko = 1024, Mo = 1024 * Ko, Go = 1024 * Mo;

    public bool IsWindows { get; }
    public FsEntry Root { get; } = new("", true, 0, DateTimeOffset.Now);

    private FakeFileSystem(bool windows) => IsWindows = windows;

    /// <summary>Composants d'un chemin envoyé par le client, quels que soient les séparateurs.</summary>
    public static List<string> Split(string? path)
        // Tableau de séparateurs explicite : Split('/', '\\', options) prendrait
        // l'antislash pour un nombre maximal de morceaux, et un chemin Windows
        // (C:\Users\Public) ne serait jamais découpé.
        => (path ?? "").Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    public FsEntry? Resolve(string? path)
    {
        var node = Root;
        foreach (var part in Split(path))
        {
            node = node.Child(part.TrimEnd(':') + (IsWindows && node == Root ? ":" : ""));
            if (node is null || !node.IsDirectory) return null;
        }
        return node;
    }

    /// <summary>
    /// Dossier parent et nom final d'un chemin qui peut contenir « .. », comme
    /// le résout le système : null si le parent n'existe pas.
    /// </summary>
    public (FsEntry Parent, string Name)? ResolveParent(string? path)
    {
        var parts = new List<string>();
        foreach (var part in Split(path))
        {
            if (part == ".") continue;
            if (part == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); continue; }
            parts.Add(part);
        }
        // Sous Windows, il faut au moins un lecteur et un nom.
        if (parts.Count < (IsWindows ? 2 : 1)) return null;

        var parent = Resolve(string.Join("/", parts.Take(parts.Count - 1)));
        return parent is null ? null : (parent, parts[^1]);
    }

    /// <summary>Crée les dossiers manquants d'un chemin complet (mkdir).</summary>
    public void MakeDirectories(string? path)
    {
        var parts = Split(path);
        var node = Root;
        for (var i = 0; i < parts.Count; i++)
        {
            var name = IsWindows && i == 0 ? parts[i].TrimEnd(':') + ":" : parts[i];
            var next = node.Child(name);
            if (next is null)
            {
                if (node == Root && IsWindows) return;   // pas de nouveau lecteur
                next = new FsEntry(name, true, 0, DateTimeOffset.Now);
                node.Children.Add(next);
            }
            if (!next.IsDirectory) return;
            node = next;
        }
    }

    // MARK: - Jeux de fichiers

    /// <summary>
    /// Arborescence d'une machine. La structure, les tailles et les dates sont
    /// communes ; les noms des fichiers inventés viennent de la langue des
    /// données (<see cref="DemoFileNames"/>).
    /// </summary>
    public static FakeFileSystem For(DemoNode node, DemoData data) => node.Os switch
    {
        OsKind.Windows => Workstation(node, data),
        OsKind.WindowsServer => WindowsServer(data),
        OsKind.MacOS => MacOS(node, data),
        _ => Linux(node, data.Files),
    };

    private static FakeFileSystem Workstation(DemoNode node, DemoData data)
    {
        var fs = new FakeFileSystem(true);
        var user = data.LocalUser(node);
        var names = data.Files;
        var c = new FsEntry("C:", true, 512 * Go, DateTimeOffset.Now) { DriveType = "FIXED", FreeBytes = 287 * Go };
        fs.Root.Children.Add(c);

        c.Dir("Program Files", 40, d =>
        {
            d.Dir("Common Files", 200);
            d.Dir(names.InvoiceApp, 60, a => { a.File(names.InvoiceExe, 18 * Mo, 60); a.File(names.License, 3 * Ko, 60); });
            d.Dir("Mesh Agent", 90, a => { a.File("MeshAgent.exe", 3 * Mo + 412 * Ko, 12); a.File("MeshAgent.msh", 1 * Ko, 90); });
        });
        c.Dir("Program Files (x86)", 120);
        c.Dir("ProgramData", 15);
        c.Dir("Users", 200, users =>
        {
            users.Dir("Public", 300, p => p.Dir("Documents", 300));
            users.Dir(user, 5, home =>
            {
                home.Dir("Desktop", 1, d =>
                {
                    d.File(names.BackupProcedure, 412 * Ko, 34);
                    d.File(names.SupplierList, 58 * Ko, 3);
                });
                home.Dir("Documents", 0.2, d =>
                {
                    d.Dir(names.InvoicesFolder, 1, f =>
                    {
                        for (var i = 412; i <= 423; i++)
                            f.File($"{names.Invoice(i)}.pdf", (96 + i % 7 * 13) * Ko, 26 - (i - 412) * 2);
                    });
                    d.Dir(names.Templates, 90, m => { m.File(names.LetterTemplate, 34 * Ko, 90); m.File(names.QuoteTemplate, 41 * Ko, 90); });
                    d.File(names.Budget, 76 * Ko, 0.2);
                    d.File(names.MeetingMinutes, 29 * Ko, 14);
                    d.File("Notes.txt", 2 * Ko, 2);
                });
                home.Dir("Downloads", 2, d =>
                {
                    d.File(names.PrinterDriver, 84 * Mo, 9);
                    d.File(names.BankStatement, 220 * Ko, 27);
                });
                home.Dir("Pictures", 60);
            });
        });
        c.Dir("Windows", 7, w =>
        {
            w.Dir("System32", 7, s => { s.Dir("drivers", 7); s.File("notepad.exe", 352 * Ko, 40); });
            w.Dir("Temp", 0.1);
        });
        return fs;
    }

    private static FakeFileSystem WindowsServer(DemoData data)
    {
        var fs = new FakeFileSystem(true);
        var names = data.Files;
        var c = new FsEntry("C:", true, 128 * Go, DateTimeOffset.Now) { DriveType = "FIXED", FreeBytes = 61 * Go };
        var d = new FsEntry("D:", true, 2048 * Go, DateTimeOffset.Now) { DriveType = "FIXED", FreeBytes = 1210 * Go };
        fs.Root.Children.Add(c);
        fs.Root.Children.Add(d);

        c.Dir("Program Files", 50, p => p.Dir("Mesh Agent", 90, a => a.File("MeshAgent.exe", 3 * Mo + 412 * Ko, 12)));
        c.Dir("Users", 300, u => u.Dir(data.Administrator, 3, h =>
        {
            h.Dir("Desktop", 3);
            h.Dir("Documents", 20, doc => doc.File(names.WorkstationInventory, 14 * Ko, 20));
        }));
        c.Dir("Windows", 10, w => w.Dir("System32", 10));
        c.Dir("Scripts", 18, s =>
        {
            s.File(names.NightlyBackupScript, 6 * Ko, 18);
            s.File(names.ProfileCleanupScript, 4 * Ko, 45);
        });

        d.Dir(names.Shares, 1, p =>
        {
            p.Dir(names.CommonShare, 0.5, x => { x.File(names.LeaveSchedule, 88 * Ko, 0.5); x.File(names.StaffDirectory, 310 * Ko, 40); });
            p.Dir(names.AccountingShare, 1, x => x.Dir(names.YearEndClose, 1));
            p.Dir(names.ManagementShare, 3);
            p.Dir(names.WorkshopShare, 6, x => x.Dir(names.Drawings, 6));
        });
        d.Dir("Archives", 120, a => { a.Dir("2024", 400); a.Dir("2025", 120); });
        return fs;
    }

    private static FakeFileSystem Linux(DemoNode node, DemoFileNames names)
    {
        var fs = new FakeFileSystem(false);
        var r = fs.Root;
        var host = node.Name.ToLowerInvariant();
        r.Dir("bin", 200);
        r.Dir("boot", 30);
        r.Dir("etc", 2, e =>
        {
            e.File("hostname", host.Length + 1, 200);
            e.File("hosts", 412, 200);
            e.File("fstab", 1 * Ko, 200);
            e.Dir("nginx", 20, n =>
            {
                n.File("nginx.conf", 2 * Ko + 400, 120);
                n.Dir("sites-available", 20, s => s.File("intranet", 1 * Ko + 210, 20));
                n.Dir("sites-enabled", 20);
            });
            e.Dir("ssh", 90, s => s.File("sshd_config", 3 * Ko + 300, 90));
        });
        r.Dir("home", 100, h => h.Dir("admin", 1, a =>
        {
            a.File(names.BackupScript, 2 * Ko + 100, 18);
            a.File("notes.txt", 900, 6);
            a.Dir("scripts", 30, s => { s.File(names.LogRotationScript, 1 * Ko, 30); s.File(names.DiskCheckScript, 1 * Ko + 500, 30); });
        }));
        r.Dir("opt", 60, o => o.Dir("meshagent", 12, m => m.File("meshagent", 4 * Mo + 120 * Ko, 12)));
        r.Dir("root", 10);
        r.Dir("srv", 200);
        r.Dir("tmp", 0.05);
        r.Dir("usr", 30);
        r.Dir("var", 0.05, v =>
        {
            v.Dir("backups", 0.4, b =>
            {
                for (var i = 1; i <= 7; i++) b.File($"{names.BackupArchivePrefix}2026-11-{28 - i:00}.tar.gz", (2310 + i * 37) * Mo, i);
            });
            v.Dir("log", 0.01, l =>
            {
                l.File("syslog", 3 * Mo + 210 * Ko, 0.01);
                l.File("auth.log", 410 * Ko, 0.02);
                l.Dir("nginx", 0.01, n => { n.File("access.log", 12 * Mo, 0.01); n.File("error.log", 38 * Ko, 0.3); });
            });
            v.Dir("www", 20, w => w.Dir("intranet", 4, i =>
            {
                i.File("index.html", 6 * Ko, 4);
                i.File("style.css", 11 * Ko, 4);
                i.Dir("images", 40);
            }));
        });
        return fs;
    }

    private static FakeFileSystem MacOS(DemoNode node, DemoData data)
    {
        var fs = new FakeFileSystem(false);
        var r = fs.Root;
        var user = data.LocalUser(node);
        var names = data.Files;
        r.Dir("Applications", 20, a => { a.Dir($"{names.InvoiceApp}.app", 60); a.Dir("Mesh Agent.app", 12); });
        r.Dir("Library", 30);
        r.Dir("System", 40);
        r.Dir("Users", 200, u =>
        {
            u.Dir("Shared", 300);
            u.Dir(user, 1, h =>
            {
                h.Dir("Desktop", 1, d => d.File(names.CustomerPresentation, 24 * Mo, 3));
                h.Dir("Documents", 0.5, d =>
                {
                    d.File(names.ContractTemplate, 410 * Ko, 25);
                    d.File(names.PriceList, 380 * Ko, 0.5);
                });
                h.Dir("Downloads", 4, d => d.File(names.Catalog, 7 * Mo, 4));
            });
        });
        r.Dir("private", 100);
        r.Dir("usr", 100);
        return fs;
    }
}
