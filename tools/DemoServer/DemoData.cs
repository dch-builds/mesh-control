using System.Security.Cryptography;
using System.Text;

namespace MeshControl.DemoServer;

/// <summary>
/// Jeu de données entièrement inventé : une petite entreprise fictive, ses
/// groupes d'appareils, ses machines et ses techniciens.
///
/// Règles d'anonymisation, à respecter pour toute donnée ajoutée ici :
/// - domaines en example.com / example.net (réservés par la RFC 2606) ;
/// - adresses IP prises dans les plages de documentation de la RFC 5737
///   (192.0.2.0/24, 198.51.100.0/24, 203.0.113.0/24) ;
/// - noms de personnes courants et sans lien avec une personne réelle ;
/// - aucun nom de machine, de serveur ou de client réel.
/// </summary>
public static class DemoData
{
    public const string ServerName = "mesh.example.com";

    /// <summary>Compte utilisé pour les captures.</summary>
    public static readonly DemoUser Me = new("camille.martin", "Camille Martin", "camille.martin@example.com");

    /// <summary>Collègues que l'on voit en session sur certaines machines.</summary>
    public static readonly DemoUser Julien = new("julien.bernard", "Julien Bernard", "julien.bernard@example.com");
    public static readonly DemoUser Sophie = new("sophie.laurent", "Sophie Laurent", "sophie.laurent@example.com");

    /// <summary>Mot de passe du compte de démonstration (fictif, sans valeur).</summary>
    public const string Password = "demo";

    /// <summary>Code à deux facteurs accepté quand le serveur l'exige (option --2fa).</summary>
    public const string TwoFactorCode = "123456";

    // Adresses publiques fictives (RFC 5737).
    private const string SiegeIp = "198.51.100.17";
    private const string AtelierIp = "198.51.100.42";

    public static List<DemoMesh> BuildMeshes() =>
    [
        new("accueil", "Accueil", "Postes de l'accueil et de la salle de réunion"),
        new("compta", "Comptabilité", "Service comptable — 2e étage"),
        new("direction", "Direction", "Postes de la direction"),
        new("atelier", "Atelier", "Postes de production et poste de numérisation"),
        new("serveurs", "Serveurs", "Salle serveurs et machines virtuelles"),
        new("teletravail", "Télétravail", "Portables des collaborateurs nomades"),
    ];

    public static List<DemoNode> BuildNodes()
    {
        var list = new List<DemoNode>
        {
            // Accueil
            Win11("accueil", "ACCUEIL-01", SiegeIp, online: true, desc: "Poste d'accueil"),
            Win11("accueil", "SALLE-REUNION", SiegeIp, online: false, seenMinutesAgo: 130, desc: "PC de la salle de réunion"),

            // Comptabilité
            Win11("compta", "COMPTA-01", SiegeIp, online: true, displays: 2)
                .WithSession("kvm", Julien),
            Win11("compta", "COMPTA-02", SiegeIp, online: true),
            Win11("compta", "COMPTA-03", SiegeIp, online: true),
            Win11("compta", "COMPTA-04", SiegeIp, online: false, seenMinutesAgo: 3 * 24 * 60 + 40),
            Win11("compta", "COMPTA-05", SiegeIp, online: true),

            // Direction
            Win11("direction", "DIR-PORTABLE", SiegeIp, online: true, laptop: true),
            Mac("direction", "DIR-MACBOOK", SiegeIp, online: true),
            Win11("direction", "DIR-ASSISTANTE", SiegeIp, online: false, seenMinutesAgo: 14 * 60),

            // Atelier
            Win10("atelier", "ATELIER-PC01", AtelierIp, online: true),
            Win10("atelier", "ATELIER-PC02", AtelierIp, online: true),
            Win10("atelier", "ATELIER-PC03", AtelierIp, online: false, seenMinutesAgo: 45 * 24 * 60,
                  desc: "Remplacé, à retirer du parc"),
            Win10("atelier", "ATELIER-SCAN", AtelierIp, online: true, desc: "Poste de numérisation"),

            // Serveurs
            WinServer("serveurs", "SRV-AD01", "192.0.2.10", online: true, desc: "Contrôleur de domaine"),
            WinServer("serveurs", "SRV-FICHIERS", "192.0.2.11", online: true, desc: "Partages de fichiers")
                .WithSession("terminal", Sophie),
            Linux("serveurs", "SRV-WEB01", "192.0.2.20", "Ubuntu 24.04.1 LTS", online: true, desc: "Intranet"),
            Linux("serveurs", "SRV-BACKUP", "192.0.2.21", "Debian GNU/Linux 12 (bookworm)", online: true,
                  desc: "Sauvegardes nocturnes"),
            Linux("serveurs", "SRV-SUPERVISION", "192.0.2.22", "Ubuntu 22.04.5 LTS", online: false,
                  seenMinutesAgo: 22, desc: "Supervision du réseau"),

            // Télétravail
            Win11("teletravail", "PORTABLE-01", "203.0.113.54", online: true, laptop: true),
            Win11("teletravail", "PORTABLE-02", "203.0.113.87", online: false, laptop: true, seenMinutesAgo: 26 * 60),
            Win11("teletravail", "PORTABLE-03", "203.0.113.120", online: false, laptop: true, seenMinutesAgo: 5 * 24 * 60),
            Win11("teletravail", "PORTABLE-04", "203.0.113.203", online: false, laptop: true,
                  seenMinutesAgo: 62 * 24 * 60),
            Mac("teletravail", "MACBOOK-COMMERCIAL", "203.0.113.31", online: true),
        };
        return list;
    }

    // MARK: - Fabriques

    private static DemoNode Win11(string mesh, string name, string ip, bool online, bool laptop = false,
                                  int seenMinutesAgo = 0, string? desc = null, int displays = 1)
        => new(mesh, name, OsKind.Windows, "Microsoft Windows 11 Professionnel - 24H2/26100", ip, online,
               laptop ? 2 : 1, seenMinutesAgo, desc, displays);

    private static DemoNode Win10(string mesh, string name, string ip, bool online,
                                  int seenMinutesAgo = 0, string? desc = null)
        => new(mesh, name, OsKind.Windows, "Microsoft Windows 10 Professionnel - 22H2/19045", ip, online,
               1, seenMinutesAgo, desc, 1);

    private static DemoNode WinServer(string mesh, string name, string ip, bool online, string? desc = null)
        => new(mesh, name, OsKind.WindowsServer, "Microsoft Windows Server 2022 Standard - 21H2/20348", ip,
               online, 4, 0, desc, 1);

    private static DemoNode Linux(string mesh, string name, string ip, string os, bool online,
                                  int seenMinutesAgo = 0, string? desc = null)
        => new(mesh, name, OsKind.Linux, os, ip, online, 4, seenMinutesAgo, desc, 1) { SshPort = 22 };

    private static DemoNode Mac(string mesh, string name, string ip, bool online, int seenMinutesAgo = 0)
        => new(mesh, name, OsKind.MacOS, "macOS 15.1 Sequoia", ip, online, 2, seenMinutesAgo, null, 1);

    /// <summary>
    /// Hachage stable d'une chaîne (string.GetHashCode change à chaque
    /// lancement) : les valeurs dérivées restent les mêmes d'une capture à l'autre.
    /// </summary>
    public static int StableHash(string s)
    {
        unchecked
        {
            var h = 23;
            foreach (var c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }
    }

    /// <summary>
    /// Identifiant au format MeshCentral : « type//hash », le hash étant du
    /// base64 où « + » et « / » deviennent « @ » et « $ ». Dérivé du nom pour
    /// rester stable d'un lancement à l'autre (favoris, récents).
    /// </summary>
    public static string MakeId(string kind, string seed)
    {
        var hash = SHA384.HashData(Encoding.UTF8.GetBytes($"demo:{kind}:{seed}"));
        var b64 = Convert.ToBase64String(hash).Replace('+', '@').Replace('/', '$');
        return $"{kind}//{b64}";
    }
}

public sealed record DemoUser(string Name, string RealName, string Email)
{
    public string Id => $"user//{Name}";
}

public sealed class DemoMesh(string key, string name, string desc)
{
    public string Key { get; } = key;
    public string Id { get; } = DemoData.MakeId("mesh", key);
    public string Name { get; } = name;
    public string Desc { get; } = desc;
}

public enum OsKind { Windows, WindowsServer, Linux, MacOS }

/// <summary>Une machine fictive et son état, modifiable pendant la démonstration.</summary>
public sealed class DemoNode
{
    public DemoNode(string meshKey, string name, OsKind os, string osDesc, string ip, bool online,
                    int icon, int seenMinutesAgo, string? desc, int displays)
    {
        MeshKey = meshKey;
        Id = DemoData.MakeId("node", name);
        Name = name;
        Os = os;
        OsDesc = osDesc;
        Ip = ip;
        Online = online;
        Icon = icon;
        LastConnect = online ? DateTimeOffset.UtcNow : DateTimeOffset.UtcNow.AddMinutes(-seenMinutesAgo);
        Desc = desc;
        Displays = displays;
    }

    public string MeshKey { get; }
    public string Id { get; }
    public string Name { get; set; }
    public OsKind Os { get; }
    public string OsDesc { get; }
    public string Ip { get; }
    public bool Online { get; set; }
    public int Icon { get; }
    public DateTimeOffset LastConnect { get; set; }
    public string? Desc { get; }
    public int Displays { get; }
    public int? SshPort { get; init; }

    public bool IsWindows => Os is OsKind.Windows or OsKind.WindowsServer;

    /// <summary>Sessions ouvertes : type (kvm, terminal, files) → utilisateur → nombre.</summary>
    public Dictionary<string, Dictionary<string, int>> Sessions { get; } = new();

    public DemoNode WithSession(string kind, DemoUser user)
    {
        AddSession(kind, user.Id);
        return this;
    }

    public void AddSession(string kind, string userId)
    {
        lock (Sessions)
        {
            if (!Sessions.TryGetValue(kind, out var users)) Sessions[kind] = users = new();
            users[userId] = users.GetValueOrDefault(userId) + 1;
        }
    }

    public void RemoveSession(string kind, string userId)
    {
        lock (Sessions)
        {
            if (!Sessions.TryGetValue(kind, out var users) || !users.TryGetValue(userId, out var n)) return;
            if (n <= 1) users.Remove(userId); else users[userId] = n - 1;
            if (users.Count == 0) Sessions.Remove(kind);
        }
    }

    public Dictionary<string, Dictionary<string, int>> SessionsSnapshot()
    {
        lock (Sessions)
            return Sessions.ToDictionary(k => k.Key, k => new Dictionary<string, int>(k.Value));
    }
}
