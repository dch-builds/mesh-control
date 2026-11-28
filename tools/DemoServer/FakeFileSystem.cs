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
        => (path ?? "").Split('/', '\\', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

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

    public static FakeFileSystem For(DemoNode node) => node.Os switch
    {
        OsKind.Windows => Workstation(node),
        OsKind.WindowsServer => WindowsServer(node),
        OsKind.MacOS => MacOS(node),
        _ => Linux(node),
    };

    /// <summary>Compte local fictif utilisé sur la machine.</summary>
    public static string LocalUser(DemoNode node) => node.Name switch
    {
        var n when n.StartsWith("COMPTA") => "compta",
        var n when n.StartsWith("ACCUEIL") || n.StartsWith("SALLE") => "accueil",
        var n when n.StartsWith("DIR") => "direction",
        var n when n.StartsWith("ATELIER") => "atelier",
        var n when n.StartsWith("PORTABLE") || n.StartsWith("MACBOOK") => "nomade",
        _ when node.Os is OsKind.Linux => "admin",
        _ => "Administrateur",
    };

    private static FakeFileSystem Workstation(DemoNode node)
    {
        var fs = new FakeFileSystem(true);
        var user = LocalUser(node);
        var c = new FsEntry("C:", true, 512 * Go, DateTimeOffset.Now) { DriveType = "FIXED", FreeBytes = 287 * Go };
        fs.Root.Children.Add(c);

        c.Dir("Program Files", 40, d =>
        {
            d.Dir("Common Files", 200);
            d.Dir("Factures Pro", 60, a => { a.File("FacturesPro.exe", 18 * Mo, 60); a.File("licence.txt", 3 * Ko, 60); });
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
                    d.File("Procédure de sauvegarde.pdf", 412 * Ko, 34);
                    d.File("Liste des fournisseurs.xlsx", 58 * Ko, 3);
                });
                home.Dir("Documents", 0.2, d =>
                {
                    d.Dir("Factures 2026", 1, f =>
                    {
                        for (var i = 412; i <= 423; i++)
                            f.File($"F-2026-0{i}.pdf", (96 + i % 7 * 13) * Ko, 26 - (i - 412) * 2);
                    });
                    d.Dir("Modèles", 90, m => { m.File("Courrier type.docx", 34 * Ko, 90); m.File("Devis type.xlsx", 41 * Ko, 90); });
                    d.File("Budget 2027 — prévisionnel.xlsx", 76 * Ko, 0.2);
                    d.File("Compte rendu réunion 14-11.docx", 29 * Ko, 14);
                    d.File("Notes.txt", 2 * Ko, 2);
                });
                home.Dir("Downloads", 2, d =>
                {
                    d.File("pilote-imprimante-v5.2.zip", 84 * Mo, 9);
                    d.File("releve-bancaire-octobre.pdf", 220 * Ko, 27);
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

    private static FakeFileSystem WindowsServer(DemoNode node)
    {
        var fs = new FakeFileSystem(true);
        var c = new FsEntry("C:", true, 128 * Go, DateTimeOffset.Now) { DriveType = "FIXED", FreeBytes = 61 * Go };
        var d = new FsEntry("D:", true, 2048 * Go, DateTimeOffset.Now) { DriveType = "FIXED", FreeBytes = 1210 * Go };
        fs.Root.Children.Add(c);
        fs.Root.Children.Add(d);

        c.Dir("Program Files", 50, p => p.Dir("Mesh Agent", 90, a => a.File("MeshAgent.exe", 3 * Mo + 412 * Ko, 12)));
        c.Dir("Users", 300, u => u.Dir("Administrateur", 3, h =>
        {
            h.Dir("Desktop", 3);
            h.Dir("Documents", 20, doc => doc.File("inventaire-postes.csv", 14 * Ko, 20));
        }));
        c.Dir("Windows", 10, w => w.Dir("System32", 10));
        c.Dir("Scripts", 18, s =>
        {
            s.File("sauvegarde-nocturne.ps1", 6 * Ko, 18);
            s.File("nettoyage-profils.ps1", 4 * Ko, 45);
        });

        d.Dir("Partages", 1, p =>
        {
            p.Dir("Commun", 0.5, x => { x.File("Planning des congés 2027.xlsx", 88 * Ko, 0.5); x.File("Annuaire interne.pdf", 310 * Ko, 40); });
            p.Dir("Comptabilité", 1, x => x.Dir("Clôture 2026", 1));
            p.Dir("Direction", 3);
            p.Dir("Atelier", 6, x => x.Dir("Plans", 6));
        });
        d.Dir("Archives", 120, a => { a.Dir("2024", 400); a.Dir("2025", 120); });
        return fs;
    }

    private static FakeFileSystem Linux(DemoNode node)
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
            a.File("sauvegarde.sh", 2 * Ko + 100, 18);
            a.File("notes.txt", 900, 6);
            a.Dir("scripts", 30, s => { s.File("rotation-logs.sh", 1 * Ko, 30); s.File("verif-disques.sh", 1 * Ko + 500, 30); });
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
                for (var i = 1; i <= 7; i++) b.File($"sauvegarde-2026-11-{28 - i:00}.tar.gz", (2310 + i * 37) * Mo, i);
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

    private static FakeFileSystem MacOS(DemoNode node)
    {
        var fs = new FakeFileSystem(false);
        var r = fs.Root;
        var user = LocalUser(node);
        r.Dir("Applications", 20, a => { a.Dir("Factures Pro.app", 60); a.Dir("Mesh Agent.app", 12); });
        r.Dir("Library", 30);
        r.Dir("System", 40);
        r.Dir("Users", 200, u =>
        {
            u.Dir("Shared", 300);
            u.Dir(user, 1, h =>
            {
                h.Dir("Desktop", 1, d => d.File("Présentation clients.key", 24 * Mo, 3));
                h.Dir("Documents", 0.5, d =>
                {
                    d.File("Contrat type.pages", 410 * Ko, 25);
                    d.File("Tarifs 2027.numbers", 380 * Ko, 0.5);
                });
                h.Dir("Downloads", 4, d => d.File("catalogue-2027.pdf", 7 * Mo, 4));
            });
        });
        r.Dir("private", 100);
        r.Dir("usr", 100);
        return fs;
    }
}
