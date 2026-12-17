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
    /// Une session a été (ou non) rendue à l'écran après RDP, avec le message à
    /// montrer et s'il s'agit d'un échec à signaler. Levé hors du thread de
    /// l'interface.
    /// </summary>
    public event Action<PortTunnel, string, bool>? ConsoleRestored;

    /// <summary>
    /// Un tunnel RDP n'obtient aucune réponse de la machine (bureau à distance
    /// désactivé, port fermé). Une fois par minute au plus pour un même tunnel :
    /// le client RDP réessaie de lui-même. Levé hors du thread de l'interface.
    /// </summary>
    public event Action<PortTunnel>? Unanswered;

    private readonly Dictionary<Guid, DateTime> _lastUnanswered = [];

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
            RequestedLocalPort = localPort,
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
        tunnel.Unanswered += OnUnanswered;
        if (tunnel.RestoreConsole) tunnel.ConnectionChanged += OnRdpConnectionChanged;

        lock (_gate) _tunnels.Add(tunnel);
        Changed?.Invoke();
        return tunnel;
    }

    /// <summary>
    /// Ouvre un tunnel mémorisé, ou reprend celui de la même cible s'il est déjà
    /// ouvert : un second clic relance seulement le programme.
    /// </summary>
    public (PortTunnel Tunnel, bool Reused) Use(MeshServerConnection connection, MeshNode node, SavedTunnel saved)
    {
        lock (_gate)
        {
            var open = _tunnels.FirstOrDefault(t => !t.IsClosed && saved.Matches(t.NodeId, t.TargetAddress, t.RemotePort));
            if (open is not null) return (open, true);
        }
        return (Open(connection, node, saved.Kind, saved.TargetAddress, saved.RemotePort, saved.LocalPort,
                     saved.RestoreConsole, saved.SshUser), false);
    }

    private void OnUnanswered(PortTunnel tunnel)
    {
        lock (_gate)
        {
            if (!_tunnels.Contains(tunnel)) return;
            if (_lastUnanswered.TryGetValue(tunnel.Id, out var last) && DateTime.UtcNow - last < TimeSpan.FromMinutes(1)) return;
            _lastUnanswered[tunnel.Id] = DateTime.UtcNow;
        }
        Unanswered?.Invoke(tunnel);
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
            _lastUnanswered.Remove(tunnel.Id);
            restore = EndRdpUse(tunnel);
        }
        if (restore) SafeRestoreAsync(tunnel).Forget();
        Changed?.Invoke();
    }

    /// <summary>
    /// Ferme tous les tunnels (changement de serveur, déconnexion, sortie de
    /// l'application) et attend au plus 10 s que les retours de session RDP
    /// aboutissent.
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
            _lastUnanswered.Clear();
        }
        foreach (var tunnel in tunnels) tunnel.Close();
        if (tunnels.Count > 0) Changed?.Invoke();

        if (restores.Count == 0) return;
        var sends = restores.Select(SafeRestoreAsync);
        await Task.WhenAny(Task.WhenAll(sends), Task.Delay(TimeSpan.FromSeconds(10))).ConfigureAwait(false);
    }

    /// <summary>Rend tout de suite la session à l'écran (bouton de la liste des tunnels).</summary>
    public Task<RdpRestoreResult> RestoreConsoleNowAsync(PortTunnel tunnel)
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

    private async Task SafeRestoreAsync(PortTunnel tunnel)
    {
        try
        {
            var result = await RdpConsole.RestoreAsync(tunnel.Connection, tunnel.NodeId).ConfigureAwait(false);
            var failed = result.Outcome is not (RdpRestoreOutcome.Restored or RdpRestoreOutcome.NothingToRestore);
            ConsoleRestored?.Invoke(tunnel, result.Message(tunnel.NodeName), failed);
        }
        catch (Exception ex)
        {
            Log.Warning($"RDP : retour de session non envoyé ({ex.Message})");
            ConsoleRestored?.Invoke(tunnel, ex.Message, true);
        }
    }

    /// <summary>
    /// Suit les connexions d'un tunnel RDP : la fin de la dernière rend la
    /// session à l'écran après un court délai.
    /// </summary>
    private void OnRdpConnectionChanged(PortTunnel tunnel, bool opened)
    {
        lock (_gate)
        {
            if (!_tunnels.Contains(tunnel)) return;

            if (opened)
            {
                // Une reconnexion du client avant le délai annule le retour prévu.
                if (_rdpUses.TryGetValue(tunnel.Id, out var pending)) pending?.Cancel();
                _rdpUses[tunnel.Id] = null;
                return;
            }

            if (tunnel.ActiveConnections > 0 || !_rdpUses.TryGetValue(tunnel.Id, out var previous)) return;

            // Connexion restée sans réponse : aucune session n'a été ouverte, rien
            // à rendre (et pas de message « aucune session » pour rien).
            if (tunnel.LastConnectionUnanswered)
            {
                _rdpUses.Remove(tunnel.Id);
                return;
            }
            previous?.Cancel();
            var cts = new CancellationTokenSource();
            _rdpUses[tunnel.Id] = cts;
            RestoreAfterDelayAsync(tunnel, cts).Forget();
        }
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
