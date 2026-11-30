using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MeshControl.DemoServer;

/// <summary>Langue des données inventées (option --lang).</summary>
public enum DemoLanguage { French, English }

/// <summary>
/// Jeu de données entièrement inventé : une petite entreprise fictive, ses
/// groupes d'appareils, ses machines, ses techniciens, et tout ce que ses
/// machines affichent (fichiers, processus, sorties du terminal Windows…).
///
/// Il existe en deux langues : <see cref="French"/> (DemoData.French.cs) et
/// <see cref="English"/> (DemoData.English.cs). C'est la même entreprise, avec
/// les mêmes machines dans les mêmes états (en ligne, hors ligne, en session,
/// inactives, deux écrans) ; seuls les textes changent. Tout ce qui dépend de
/// la langue est déclaré ici et rempli dans ces deux fichiers, le code de
/// simulation est commun.
///
/// Règles d'anonymisation, à respecter pour toute donnée ajoutée, dans les
/// deux langues :
/// - domaines en example.com / example.net (réservés par la RFC 2606) ;
/// - adresses IP publiques prises dans les plages de documentation de la
///   RFC 5737 (192.0.2.0/24, 198.51.100.0/24, 203.0.113.0/24) ;
/// - noms de personnes courants et sans lien avec une personne réelle ;
/// - aucun nom de machine, de serveur ou de client réel.
/// </summary>
public abstract class DemoData
{
    public const string ServerName = "mesh.example.com";

    /// <summary>Mot de passe du compte de démonstration (fictif, sans valeur).</summary>
    public const string Password = "demo";

    /// <summary>Code à deux facteurs accepté quand le serveur l'exige (option --2fa).</summary>
    public const string TwoFactorCode = "123456";

    public static DemoData French { get; } = new FrenchDemoData();
    public static DemoData English { get; } = new EnglishDemoData();

    public static DemoData For(DemoLanguage language) => language == DemoLanguage.English ? English : French;

    // MARK: - Langue

    public abstract DemoLanguage Language { get; }

    /// <summary>Culture des dates et des nombres affichés par les machines Windows.</summary>
    public abstract CultureInfo Culture { get; }

    /// <summary>
    /// Suffixe des images de bureau traduites : assets/desktop-windows{suffix}.jpg.
    /// Vide pour le français, qui garde les noms d'origine.
    /// </summary>
    public abstract string ImageSuffix { get; }

    // MARK: - Comptes, groupes et machines

    /// <summary>Compte utilisé pour les captures.</summary>
    public abstract DemoUser Me { get; }

    /// <summary>Collègues que l'on voit en session sur certaines machines.</summary>
    public abstract IReadOnlyList<DemoUser> Colleagues { get; }

    public abstract List<DemoMesh> BuildMeshes();

    public abstract List<DemoNode> BuildNodes();

    /// <summary>Compte local fictif utilisé sur la machine.</summary>
    public abstract string LocalUser(DemoNode node);

    /// <summary>Descriptions de système envoyées par l'agent, comme les rédige Windows dans cette langue.</summary>
    protected abstract string Windows11Desc { get; }
    protected abstract string Windows10Desc { get; }
    private const string WindowsServerDesc = "Microsoft Windows Server 2022 Standard - 21H2/20348";

    // Adresses publiques fictives (RFC 5737).
    protected const string SiegeIp = "198.51.100.17";
    protected const string AtelierIp = "198.51.100.42";

    // MARK: - Domaine et comptes Windows

    /// <summary>Domaine NetBIOS des comptes (« EXEMPLE\compta »).</summary>
    public abstract string Domain { get; }

    /// <summary>Domaine DNS interne (suffixe DNS, systeminfo, /etc/hosts).</summary>
    public abstract string DnsDomain { get; }

    /// <summary>Nom court du contrôleur de domaine (ping, /etc/hosts).</summary>
    public abstract string DomainController { get; }

    /// <summary>Compte administrateur local des serveurs Windows.</summary>
    public abstract string Administrator { get; }

    public abstract string SystemAccount { get; }
    public abstract string LocalServiceAccount { get; }
    public abstract string NetworkServiceAccount { get; }

    /// <summary>Compte de l'autorité NT (système, service local ou réseau) : processus de la session 0.</summary>
    public bool IsServiceAccount(string user)
        => user.StartsWith(SystemAccount[..SystemAccount.IndexOf('\\')], StringComparison.Ordinal);

    // MARK: - Fichiers

    public abstract DemoFileNames Files { get; }

    // MARK: - Informations système

    public abstract string OsArchitecture64 { get; }

    /// <summary>Unité des tailles en clair (« 16 Go »).</summary>
    protected abstract string GigabyteUnit { get; }

    public string Gigabytes(double value) => $"{value.ToString("0.#", Culture)} {GigabyteUnit}";

    /// <summary>Fabricants et modèles inventés.</summary>
    public abstract string ServerManufacturer { get; }
    public abstract string ServerModel { get; }
    public abstract string PcManufacturer { get; }
    public abstract string LaptopModel { get; }
    public abstract string DesktopModel { get; }
    public abstract string FirmwareVendor { get; }

    /// <summary>Date du micrologiciel du Mac, au format de la langue.</summary>
    public abstract string MacFirmwareDate { get; }

    // MARK: - Divers

    /// <summary>Contenu initial du presse-papiers des machines.</summary>
    public abstract string Clipboard { get; }

    /// <summary>
    /// Machine dont le bureau montre une note de passation (assets/desktop-notes*.jpg),
    /// pour la démonstration du presse-papiers partagé.
    /// </summary>
    public abstract string NotesMachine { get; }

    /// <summary>Texte qui, collé dans la note (Ctrl+V), y apparaît (desktop-notes-pasted).</summary>
    public abstract string NotesPaste { get; }

    /// <summary>Mot sélectionné d'un clic dans la note, et copié par Ctrl+C (desktop-notes-selected).</summary>
    public abstract string NotesCopy { get; }

    /// <summary>Nom de l'invité d'un partage quand le client n'en donne pas.</summary>
    public abstract string DefaultGuestName { get; }

    /// <summary>Ligne répétée dans les fichiers téléchargés.</summary>
    public abstract string DownloadedFileLine { get; }

    /// <summary>Contenu de ~/notes.txt sur les serveurs Linux.</summary>
    public abstract string LinuxNotes { get; }

    // MARK: - Terminal Windows (cmd et PowerShell)

    public abstract string CmdBanner { get; }
    public abstract string PowerShellBanner { get; }
    public abstract string VerOutput { get; }

    /// <summary>Réponse de whoami pour le compte système.</summary>
    public abstract string WhoAmISystem { get; }

    public abstract string IpConfig(string ip);
    public abstract string Ping(string target);
    public abstract string GpUpdate { get; }
    public abstract string SystemInfo(string host, string osName, DateTime bootTime);
    public abstract string GetDate(DateTime now);

    public abstract string TaskListHeader { get; }

    /// <summary>Unité de la mémoire dans tasklist (« 12 288 Ko »).</summary>
    public abstract string TaskListMemoryUnit { get; }

    /// <summary>Nom affiché des services Windows, par nom de service.</summary>
    public abstract IReadOnlyDictionary<string, string> ServiceLabels { get; }

    public abstract string RestartServiceWarning(string label);

    public abstract string CmdNotRecognized(string command);
    public abstract string PsNotRecognized(string command);
    public abstract string CmdPathNotFound { get; }
    public abstract string PsPathNotFound(string path);

    /// <summary>dir de cmd : en-tête, date d'une ligne, pied.</summary>
    public abstract string CmdDirHeader(char drive, string directory);
    public abstract string CmdFileNotFound { get; }
    public abstract string CmdDirDate(DateTimeOffset date);
    public abstract string CmdDirFooter(int files, long bytes, int directories);

    /// <summary>Get-ChildItem de PowerShell : en-tête et date d'une ligne.</summary>
    public abstract string PsDirHeader(string directory);
    public abstract string PsDirDate(DateTimeOffset date);

    // MARK: - Fabriques

    protected DemoNode Win11(string mesh, string name, string ip, bool online, bool laptop = false,
                             int seenMinutesAgo = 0, string? desc = null, int displays = 1)
        => new(mesh, name, OsKind.Windows, Windows11Desc, ip, online, laptop ? 2 : 1, seenMinutesAgo, desc, displays);

    protected DemoNode Win10(string mesh, string name, string ip, bool online,
                             int seenMinutesAgo = 0, string? desc = null)
        => new(mesh, name, OsKind.Windows, Windows10Desc, ip, online, 1, seenMinutesAgo, desc, 1);

    protected static DemoNode WinServer(string mesh, string name, string ip, bool online, string? desc = null)
        => new(mesh, name, OsKind.WindowsServer, WindowsServerDesc, ip, online, 4, 0, desc, 1);

    protected static DemoNode Linux(string mesh, string name, string ip, string os, bool online,
                                    int seenMinutesAgo = 0, string? desc = null)
        => new(mesh, name, OsKind.Linux, os, ip, online, 4, seenMinutesAgo, desc, 1) { SshPort = 22 };

    protected static DemoNode Mac(string mesh, string name, string ip, bool online, int seenMinutesAgo = 0)
        => new(mesh, name, OsKind.MacOS, "macOS 15.1 Sequoia", ip, online, 2, seenMinutesAgo, null, 1);

    // MARK: - Utilitaires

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

/// <summary>
/// Noms des fichiers et dossiers inventés des machines (FakeFileSystem). Les
/// dossiers que Windows, Linux et macOS nomment eux-mêmes (Program Files,
/// Desktop, /etc…) ne changent pas d'une langue à l'autre et n'y figurent pas.
/// </summary>
public sealed record DemoFileNames
{
    // Logiciel de factures (dossier, exécutable, licence).
    public required string InvoiceApp { get; init; }
    public required string InvoiceExe { get; init; }
    public required string License { get; init; }

    // Postes de travail Windows.
    public required string BackupProcedure { get; init; }
    public required string SupplierList { get; init; }
    public required string InvoicesFolder { get; init; }

    /// <summary>Début du numéro de facture, suivi de 4 chiffres (« F-2026-0412 »).</summary>
    public required string InvoicePrefix { get; init; }
    public required string Templates { get; init; }
    public required string LetterTemplate { get; init; }
    public required string QuoteTemplate { get; init; }
    public required string Budget { get; init; }
    public required string MeetingMinutes { get; init; }
    public required string PrinterDriver { get; init; }
    public required string BankStatement { get; init; }

    // Serveurs Windows.
    public required string WorkstationInventory { get; init; }
    public required string NightlyBackupScript { get; init; }
    public required string ProfileCleanupScript { get; init; }
    public required string Shares { get; init; }
    public required string CommonShare { get; init; }
    public required string LeaveSchedule { get; init; }
    public required string StaffDirectory { get; init; }
    public required string AccountingShare { get; init; }
    public required string YearEndClose { get; init; }
    public required string ManagementShare { get; init; }
    public required string WorkshopShare { get; init; }
    public required string Drawings { get; init; }

    // Serveurs Linux.
    public required string BackupScript { get; init; }
    public required string LogRotationScript { get; init; }
    public required string DiskCheckScript { get; init; }

    /// <summary>Début du nom des archives de sauvegarde, suivi de la date (« sauvegarde-2026-11-27.tar.gz »).</summary>
    public required string BackupArchivePrefix { get; init; }

    // Mac.
    public required string CustomerPresentation { get; init; }
    public required string ContractTemplate { get; init; }
    public required string PriceList { get; init; }
    public required string Catalog { get; init; }

    public string Invoice(int number) => $"{InvoicePrefix}{number:0000}";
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
