using System.Text.Json.Serialization;

namespace MeshControl.Core;

/// <summary>
/// Tunnel mémorisé pour une machine : il se rouvre d'un clic (menu de la
/// machine, palette, bouton RDP de la ligne), sans repasser par la boîte de
/// réglages. Rangé avec les réglages du serveur, comme les favoris.
/// </summary>
public sealed class SavedTunnel
{
    public string NodeId { get; set; } = "";
    public TunnelKind Kind { get; set; }

    /// <summary>Adresse visée depuis la machine ; null pour la machine elle-même.</summary>
    public string? TargetAddress { get; set; }
    public int RemotePort { get; set; }

    /// <summary>Port local imposé ; null pour le port proposé, stable pour cette cible.</summary>
    public int? LocalPort { get; set; }

    public bool RestoreConsole { get; set; }
    public string? SshUser { get; set; }

    /// <summary>RDP vers la machine elle-même : celui du bouton de la ligne.</summary>
    [JsonIgnore]
    public bool IsRdpToMachine => Kind == TunnelKind.Rdp && string.IsNullOrWhiteSpace(TargetAddress);

    /// <summary>« Bureau à distance Windows (RDP) », « Page web (HTTP) · 192.168.1.20:80 »…</summary>
    [JsonIgnore]
    public string Label
    {
        get
        {
            var preset = TunnelPreset.For(Kind);
            var kind = Kind == TunnelKind.Custom ? string.Format(Strings.Tunnel_PortLabel, RemotePort) : preset.Label;
            if (!string.IsNullOrWhiteSpace(TargetAddress)) return $"{kind} · {TargetAddress}:{RemotePort}";
            return Kind != TunnelKind.Custom && RemotePort != preset.DefaultPort ? $"{kind} · {RemotePort}" : kind;
        }
    }

    /// <summary>Même cible : même machine, même adresse visée, même port distant.</summary>
    public bool Matches(string nodeId, string? targetAddress, int remotePort)
        => NodeId == nodeId && RemotePort == remotePort
           && string.Equals(Normalize(TargetAddress), Normalize(targetAddress), StringComparison.OrdinalIgnoreCase);

    public static SavedTunnel From(PortTunnel tunnel) => new()
    {
        NodeId = tunnel.NodeId,
        Kind = tunnel.Kind,
        TargetAddress = tunnel.TargetAddress,
        RemotePort = tunnel.RemotePort,
        LocalPort = tunnel.RequestedLocalPort,
        RestoreConsole = tunnel.RestoreConsole,
        SshUser = tunnel.SshUser,
    };

    private static string Normalize(string? address) => string.IsNullOrWhiteSpace(address) ? "" : address.Trim();
}

/// <summary>
/// Tunnels mémorisés du serveur actif, communs aux deux interfaces. Chaque
/// interface y branche sa liste de réglages (qui change de serveur en serveur)
/// et son enregistrement. À n'utiliser que sur le thread de l'interface.
/// </summary>
public static class SavedTunnelStore
{
    private static Func<List<SavedTunnel>>? _list;
    private static Action? _save;

    /// <summary>La liste a changé : lignes, menus et panneau se mettent à jour.</summary>
    public static event Action? Changed;

    public static void Attach(Func<List<SavedTunnel>> list, Action save)
    {
        _list = list;
        _save = save;
        Changed?.Invoke();
    }

    private static List<SavedTunnel> List => _list?.Invoke() ?? [];

    public static IReadOnlyList<SavedTunnel> For(string nodeId)
        => List.Where(s => s.NodeId == nodeId).ToList();

    public static SavedTunnel? Find(PortTunnel tunnel)
        => List.FirstOrDefault(s => s.Matches(tunnel.NodeId, tunnel.TargetAddress, tunnel.RemotePort));

    public static bool IsSaved(PortTunnel tunnel) => Find(tunnel) is not null;

    /// <summary>RDP mémorisé vers la machine elle-même, s'il y en a un.</summary>
    public static SavedTunnel? RdpFor(string nodeId)
        => List.FirstOrDefault(s => s.NodeId == nodeId && s.IsRdpToMachine);

    /// <summary>Mémorise le tunnel, en remplaçant un réglage de la même cible.</summary>
    public static void Remember(PortTunnel tunnel)
    {
        var list = List;
        list.RemoveAll(s => s.Matches(tunnel.NodeId, tunnel.TargetAddress, tunnel.RemotePort));
        list.Add(SavedTunnel.From(tunnel));
        Commit($"Tunnel mémorisé : {tunnel.TargetLabel} sur {tunnel.NodeName}");
    }

    public static void Forget(PortTunnel tunnel)
    {
        if (List.RemoveAll(s => s.Matches(tunnel.NodeId, tunnel.TargetAddress, tunnel.RemotePort)) > 0)
            Commit($"Tunnel oublié : {tunnel.TargetLabel} sur {tunnel.NodeName}");
    }

    /// <summary>Oublie un tunnel mémorisé, ouvert ou non (menu de la machine).</summary>
    public static void Forget(SavedTunnel saved)
    {
        if (List.Remove(saved)) Commit($"Tunnel oublié : {saved.Label} ({saved.NodeId})");
    }

    /// <summary>Mémorise ou oublie ; renvoie le nouvel état.</summary>
    public static bool Toggle(PortTunnel tunnel)
    {
        if (IsSaved(tunnel))
        {
            Forget(tunnel);
            return false;
        }
        Remember(tunnel);
        return true;
    }

    private static void Commit(string log)
    {
        Log.Info(log);
        _save?.Invoke();
        Changed?.Invoke();
    }
}
