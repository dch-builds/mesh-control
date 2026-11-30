using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace MeshControl.DemoServer;

/// <summary>Options de lancement du serveur de démonstration.</summary>
public sealed class DemoOptions
{
    /// <summary>Port HTTPS d'écoute (443 par défaut).</summary>
    public int Port { get; set; } = 443;

    /// <summary>Exiger un code à deux facteurs à la connexion par mot de passe.</summary>
    public bool RequireTwoFactor { get; set; }

    /// <summary>Présenter le compte comme administrateur complet du serveur (siteadmin = 0xFFFFFFFF).</summary>
    public bool FullSiteAdmin { get; set; }

    /// <summary>Accepter les connexions venant d'autres machines (sinon : boucle locale seulement).</summary>
    public bool ListenOnNetwork { get; set; }

    /// <summary>Langue des données inventées (--lang fr|en, français par défaut).</summary>
    public DemoLanguage Language { get; set; } = DemoLanguage.French;
}

/// <summary>Un partage de machine créé pendant la démonstration.</summary>
public sealed record DemoShare(string PublicId, string NodeId, string GuestName, int Protocols,
                               long StartSeconds, long ExpireSeconds, bool ViewOnly, string Url);

/// <summary>
/// État partagé du serveur : groupes, machines, sessions de contrôle
/// connectées, cookies et jetons émis. Tout est en mémoire et repart à zéro à
/// chaque lancement.
/// </summary>
public sealed class DemoState(DemoOptions options)
{
    public DemoOptions Options { get; } = options;

    /// <summary>Jeu de données de la langue choisie au lancement.</summary>
    public DemoData Data { get; } = DemoData.For(options.Language);

    public List<DemoMesh> Meshes { get; } = DemoData.For(options.Language).BuildMeshes();
    public List<DemoNode> Nodes { get; } = DemoData.For(options.Language).BuildNodes();

    private readonly ConcurrentDictionary<ControlChannel, byte> _controls = new();

    /// <summary>Cookies relais émis par « authcookie », avec leur utilisateur.</summary>
    public ConcurrentDictionary<string, DemoUser> RelayCookies { get; } = new();

    /// <summary>Cookies « appareil de confiance » émis.</summary>
    public ConcurrentDictionary<string, DemoUser> TrustedDeviceCookies { get; } = new();

    /// <summary>Jetons de connexion : identifiant « ~t:… » → (mot de passe, nom, utilisateur).</summary>
    public ConcurrentDictionary<string, (string Pass, string Name, long Created, DemoUser User)> LoginTokens { get; } = new();

    public ConcurrentDictionary<string, DemoShare> Shares { get; } = new();

    private readonly ConcurrentDictionary<string, List<DemoProcess>> _processes = new();
    private readonly ConcurrentDictionary<string, FakeFileSystem> _fileSystems = new();

    public DemoMesh MeshOf(DemoNode node) => Meshes.First(m => m.Key == node.MeshKey);

    public DemoNode? FindNode(string? idOrName)
        => idOrName is null
            ? null
            : Nodes.FirstOrDefault(n => n.Id == idOrName
                                        || string.Equals(n.Name, idOrName, StringComparison.OrdinalIgnoreCase));

    public List<DemoProcess> ProcessesOf(DemoNode node)
        => _processes.GetOrAdd(node.Id, _ => DemoProcesses.For(node, Data));

    public FakeFileSystem FileSystemOf(DemoNode node)
        => _fileSystems.GetOrAdd(node.Id, _ => FakeFileSystem.For(node, Data));

    private readonly ConcurrentDictionary<string, string> _clipboards = new();

    /// <summary>
    /// Presse-papiers d'une machine : texte inventé au départ, puis ce que
    /// Mesh Control y écrit (setclip) ou ce que le bureau simulé y copie (Ctrl+C).
    /// </summary>
    public string ClipboardOf(DemoNode node) => _clipboards.GetValueOrDefault(node.Id, Data.Clipboard);

    public void SetClipboard(DemoNode node, string text) => _clipboards[node.Id] = text;

    public static string RandomToken(int bytes = 24)
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes)).Replace('+', '@').Replace('/', '$');

    // MARK: - Sessions de contrôle et diffusion

    public void Register(ControlChannel channel) => _controls[channel] = 0;
    public void Unregister(ControlChannel channel) => _controls.TryRemove(channel, out _);

    /// <summary>Envoie un événement à toutes les sessions de contrôle ouvertes.</summary>
    public void BroadcastEvent(object ev)
    {
        foreach (var channel in _controls.Keys)
            _ = channel.SendAsync(new { action = "event", @event = ev });
    }

    // MARK: - Changements d'état, diffusés comme le ferait MeshCentral

    public void SetOnline(DemoNode node, bool online)
    {
        node.Online = online;
        if (online) node.LastConnect = DateTimeOffset.UtcNow;
        BroadcastEvent(new { action = "nodeconnect", nodeid = node.Id, conn = online ? 1 : 0, pwr = online ? 1 : 0 });
    }

    public void SessionsChanged(DemoNode node)
        => BroadcastEvent(new { action = "devicesessions", nodeid = node.Id, sessions = node.SessionsSnapshot() });

    public void Renamed(DemoNode node)
        => BroadcastEvent(new { action = "changenode", nodeid = node.Id, node = new { _id = node.Id, name = node.Name } });

    /// <summary>Fiche d'une machine telle que l'envoie l'action « nodes ».</summary>
    public static object NodeJson(DemoNode node) => new Dictionary<string, object?>
    {
        ["_id"] = node.Id,
        ["name"] = node.Name,
        ["rname"] = node.Name,
        ["host"] = node.Name.ToLowerInvariant(),
        ["icon"] = node.Icon,
        ["conn"] = node.Online ? 1 : 0,
        ["pwr"] = node.Online ? 1 : 0,
        ["osdesc"] = node.OsDesc,
        ["ip"] = node.Ip,
        ["mtype"] = 2,
        ["agent"] = new { id = node.IsWindows ? 4 : node.Os == OsKind.MacOS ? 16 : 6, ver = 0, caps = 15 },
        ["desc"] = node.Desc,
        ["sshport"] = node.SshPort,
        ["sessions"] = node.SessionsSnapshot(),
    };
}
