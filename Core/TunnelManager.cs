namespace MeshControl.Core;

/// <summary>
/// Tunnels ouverts dans l'application, toutes fenêtres confondues. Ils
/// survivent à la fermeture de la fenêtre qui les a ouverts et aux coupures
/// réseau ; ils se ferment au changement de serveur, à la déconnexion et en
/// quittant l'application.
///
/// Gère aussi, pour les tunnels RDP qui le demandent, le retour de la session
/// à l'écran de la machine (voir <see cref="RdpConsole"/>).
/// </summary>
public sealed class TunnelManager
{
    public static TunnelManager Shared { get; } = new();

    /// <summary>
    /// Délai sans connexion après lequel on considère que le client RDP a
    /// quitté : il se reconnecte seul en quelques secondes après une coupure
    /// réseau, et certains clients ouvrent une seconde connexion juste après
    /// la première.
    /// </summary>
    private static readonly TimeSpan RdpQuitDelay = TimeSpan.FromSeconds(8);

    private readonly object _gate = new();
    private readonly List<PortTunnel> _tunnels = [];

    /// <summary>
    /// Tunnels RDP dont la session a été relevée et pas encore rendue, avec le
    /// retour programmé après la dernière connexion, s'il y en a un.
    /// </summary>
    private readonly Dictionary<Guid, CancellationTokenSource?> _rdpUses = [];

    public IReadOnlyList<PortTunnel> Tunnels
    {
        get { lock (_gate) return _tunnels.ToList(); }
    }

    public int Count
    {
        get { lock (_gate) return _tunnels.Count; }
    }

    /// <summary>La liste ou l'état d'un tunnel a changé. Levé hors du thread de l'interface.</summary>
    public event Action? Changed;

    /// <summary>
    /// Ouvre un tunnel. Le port local proposé est stable pour une même cible ;
    /// s'il est pris, le système en choisit un autre.
    /// </summary>
    /// <param name="localPort">Port local imposé, ou null pour le choix automatique.</param>
    /// <param name="restoreConsole">
    /// Rendre la session à l'écran de la machine en quittant RDP. Ne vaut que
    /// pour RDP vers une machine Windows elle-même.
    /// </param>
    public PortTunnel Open(MeshServerConnection connection, MeshNode node, TunnelKind kind,
                           string? targetAddress, int remotePort, int? localPort, bool restoreConsole,
                           string? sshUser = null)
    {
        var tunnel = new PortTunnel(connection, node, kind, targetAddress, remotePort)
        {
            SshUser = string.IsNullOrWhiteSpace(sshUser) ? null : sshUser.Trim(),
            RestoreConsole = restoreConsole && kind == TunnelKind.Rdp
                             && node.OsFamily == OSFamily.Windows
                             && string.IsNullOrWhiteSpace(targetAddress),
        };

        // Un port local imposé doit être libre : pas de repli silencieux sur un
        // autre, qui surprendrait celui qui l'a choisi.
        tunnel.Start(localPort ?? PortTunnel.SuggestedLocalPort(node.Id, tunnel.TargetAddress, remotePort));
        if (localPort is { } wanted && tunnel.LocalPort != wanted)
        {
            tunnel.Close();
            throw new MeshException(string.Format(Strings.Tunnel_PortInUse, wanted));
        }

        tunnel.Changed += _ => Changed?.Invoke();
        if (tunnel.RestoreConsole) tunnel.ConnectionChanged += OnRdpConnectionChanged;

        lock (_gate) _tunnels.Add(tunnel);
        Changed?.Invoke();
        return tunnel;
    }

    /// <summary>
    /// Rattache les tunnels à une nouvelle connexion au même serveur, quand la
    /// reconnexion en crée une autre plutôt que de reprendre l'ancienne.
    /// </summary>
    public void Rebind(MeshServerConnection previous, MeshServerConnection current)
    {
        lock (_gate)
        {
            foreach (var tunnel in _tunnels.Where(t => ReferenceEquals(t.Connection, previous)))
                tunnel.Connection = current;
        }
    }

    /// <summary>Ferme un tunnel ; une session RDP en cours retourne à l'écran.</summary>
    public void Close(PortTunnel tunnel)
    {
        tunnel.Close();
        bool restore;
        lock (_gate)
        {
            _tunnels.Remove(tunnel);
            restore = EndRdpUse(tunnel);
        }
        if (restore) SafeRestoreAsync(tunnel).Forget();
        Changed?.Invoke();
    }

    /// <summary>
    /// Ferme tous les tunnels (changement de serveur, déconnexion, sortie de
    /// l'application) et attend un court instant que les retours de session
    /// RDP soient partis.
    /// </summary>
    public async Task CloseAllAsync()
    {
        List<PortTunnel> tunnels;
        List<PortTunnel> restores;
        lock (_gate)
        {
            tunnels = _tunnels.ToList();
            restores = tunnels.Where(EndRdpUse).ToList();
            _tunnels.Clear();
        }
        foreach (var tunnel in tunnels) tunnel.Close();
        if (tunnels.Count > 0) Changed?.Invoke();

        if (restores.Count == 0) return;
        var sends = restores.Select(SafeRestoreAsync);
        await Task.WhenAny(Task.WhenAll(sends), Task.Delay(TimeSpan.FromSeconds(3))).ConfigureAwait(false);
    }

    /// <summary>Rend tout de suite la session à l'écran (bouton de la liste des tunnels).</summary>
    public Task RestoreConsoleNowAsync(PortTunnel tunnel)
    {
        lock (_gate) EndRdpUse(tunnel);
        return RdpConsole.RestoreAsync(tunnel.Connection, tunnel.NodeId);
    }

    /// <summary>
    /// Clôt le suivi RDP d'un tunnel et annule un retour programmé. Vrai si une
    /// session avait été relevée sans être rendue. Appelé sous le verrou.
    /// </summary>
    private bool EndRdpUse(PortTunnel tunnel)
    {
        if (!_rdpUses.Remove(tunnel.Id, out var pending)) return false;
        pending?.Cancel();
        return true;
    }

    private static async Task SafeRestoreAsync(PortTunnel tunnel)
    {
        try { await RdpConsole.RestoreAsync(tunnel.Connection, tunnel.NodeId).ConfigureAwait(false); }
        catch (Exception ex) { Log.Warning($"RDP : retour de session non envoyé ({ex.Message})"); }
    }

    /// <summary>
    /// Suit les connexions d'un tunnel RDP : la première relève la session à
    /// l'écran, la fin de la dernière la rend après un court délai.
    /// </summary>
    private void OnRdpConnectionChanged(PortTunnel tunnel, bool opened)
    {
        lock (_gate)
        {
            if (!_tunnels.Contains(tunnel)) return;

            if (opened)
            {
                if (_rdpUses.TryGetValue(tunnel.Id, out var pending))
                {
                    // Reconnexion du client avant le délai : rien à rendre.
                    pending?.Cancel();
                    _rdpUses[tunnel.Id] = null;
                    return;
                }
                _rdpUses[tunnel.Id] = null;
            }
            else
            {
                if (tunnel.ActiveConnections > 0 || !_rdpUses.TryGetValue(tunnel.Id, out var pending)) return;
                pending?.Cancel();
                var cts = new CancellationTokenSource();
                _rdpUses[tunnel.Id] = cts;
                RestoreAfterDelayAsync(tunnel, cts).Forget();
                return;
            }
        }

        // Première connexion : relever la session avant que RDP ne la prenne.
        SafeSaveAsync(tunnel).Forget();
    }

    private static async Task SafeSaveAsync(PortTunnel tunnel)
    {
        try { await RdpConsole.SaveAsync(tunnel.Connection, tunnel.NodeId).ConfigureAwait(false); }
        catch (Exception ex) { Log.Warning($"RDP : relevé de session non envoyé ({ex.Message})"); }
    }

    private async Task RestoreAfterDelayAsync(PortTunnel tunnel, CancellationTokenSource cts)
    {
        try { await Task.Delay(RdpQuitDelay, cts.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) { return; }

        lock (_gate)
        {
            if (cts.IsCancellationRequested || tunnel.ActiveConnections > 0) return;
            if (!_rdpUses.TryGetValue(tunnel.Id, out var current) || !ReferenceEquals(current, cts)) return;
            _rdpUses.Remove(tunnel.Id);
        }
        await SafeRestoreAsync(tunnel).ConfigureAwait(false);
    }
}
