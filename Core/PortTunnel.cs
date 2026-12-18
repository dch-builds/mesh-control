using System.Net;
using System.Net.Sockets;

namespace MeshControl.Core;

/// <summary>Ce que l'on fait passer dans un tunnel : décide du port proposé et du programme lancé.</summary>
public enum TunnelKind
{
    Rdp,
    Http,
    Https,
    Ssh,
    Vnc,
    Custom,
}

/// <summary>Préréglage d'un tunnel : libellé, port distant habituel.</summary>
public sealed record TunnelPreset(TunnelKind Kind, int DefaultPort, string Label)
{
    public static IReadOnlyList<TunnelPreset> All { get; } =
    [
        new(TunnelKind.Rdp, 3389, Strings.Tunnel_KindRdp),
        new(TunnelKind.Http, 80, Strings.Tunnel_KindHttp),
        new(TunnelKind.Https, 443, Strings.Tunnel_KindHttps),
        new(TunnelKind.Ssh, 22, Strings.Tunnel_KindSsh),
        new(TunnelKind.Vnc, 5900, Strings.Tunnel_KindVnc),
        new(TunnelKind.Custom, 0, Strings.Tunnel_KindCustom),
    ];

    public static TunnelPreset For(TunnelKind kind) => All.First(p => p.Kind == kind);

    public override string ToString() => Label;
}

/// <summary>
/// Redirection d'un port de ce poste vers un port de la machine distante (ou
/// d'un appareil de son réseau), au travers du relais MeshCentral.
///
/// Le tunnel écoute sur une adresse de bouclage seulement (127.0.0.1, ou une
/// adresse 127.x propre à la machine pour RDP sous Windows) : un autre poste
/// du réseau local ne doit pas pouvoir s'en servir pour atteindre le réseau
/// d'un client.
/// Chaque connexion TCP reçue ouvre son propre relais websocket : c'est ainsi
/// que fonctionne le relais de MeshCentral (une paire de sockets par tunnel).
/// </summary>
public sealed class PortTunnel : IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private TcpListener? _listener;
    private int _activeConnections;
    private long _bytesSent;
    private long _bytesReceived;
    private int _totalConnections;

    public PortTunnel(MeshServerConnection connection, MeshNode node, TunnelKind kind,
                      string? targetAddress, int remotePort)
    {
        _connection = connection;
        NodeId = node.Id;
        NodeName = node.Name;
        NodeIsWindows = node.OsFamily == OSFamily.Windows;
        Kind = kind;
        TargetAddress = string.IsNullOrWhiteSpace(targetAddress) ? null : targetAddress.Trim();
        RemotePort = remotePort;
        LocalHost = kind == TunnelKind.Rdp && OperatingSystem.IsWindows()
            ? LoopbackFor(node.Id, TargetAddress)
            : "127.0.0.1";
    }

    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Liaison au serveur ; remplacée si une reconnexion en crée une nouvelle.</summary>
    public MeshServerConnection Connection
    {
        get => Volatile.Read(ref _connection);
        internal set => Volatile.Write(ref _connection, value);
    }
    private MeshServerConnection _connection;
    public string NodeId { get; }
    public string NodeName { get; }
    public bool NodeIsWindows { get; }
    public TunnelKind Kind { get; }

    /// <summary>Adresse visée depuis la machine ; null pour la machine elle-même.</summary>
    public string? TargetAddress { get; }
    public int RemotePort { get; }
    public int LocalPort { get; private set; }
    public DateTime OpenedAt { get; } = DateTime.Now;

    /// <summary>Identifiant SSH sur la machine distante, repris à chaque lancement du client.</summary>
    public string? SshUser { get; init; }

    /// <summary>Rendre la session à l'écran de la machine quand RDP se termine.</summary>
    public bool RestoreConsole { get; init; }

    /// <summary>Port local imposé à l'ouverture ; null pour le port proposé.</summary>
    public int? RequestedLocalPort { get; init; }

    /// <summary>
    /// Délai de réponse au-delà duquel un serveur RDP est tenu pour absent : il
    /// répond d'ordinaire à la demande de connexion en moins d'une seconde.
    /// </summary>
    private static readonly TimeSpan RdpAnswerDelay = TimeSpan.FromSeconds(8);

    public bool IsClosed => _cts.IsCancellationRequested;
    public int ActiveConnections => Volatile.Read(ref _activeConnections);
    public int TotalConnections => Volatile.Read(ref _totalConnections);
    public long BytesSent => Interlocked.Read(ref _bytesSent);
    public long BytesReceived => Interlocked.Read(ref _bytesReceived);

    /// <summary>Dernière erreur d'ouverture du relais (droits, machine injoignable…).</summary>
    public string? LastError { get; private set; }

    /// <summary>
    /// Adresse d'écoute sur ce poste. Pour RDP sous Windows, une adresse 127.x
    /// propre à la cible : le client RDP range les identifiants mémorisés sous
    /// « TERMSRV/<adresse> », et chaque machine garde ainsi les siens.
    /// </summary>
    public string LocalHost { get; private set; }

    /// <summary>Adresse à donner au programme local.</summary>
    public string LocalAddress => $"{LocalHost}:{LocalPort}";

    /// <summary>Cible telle qu'on la montre : « machine:3389 » ou « 192.168.1.20:80 ».</summary>
    public string TargetLabel => TargetAddress is { } address
        ? $"{address}:{RemotePort}"
        : $"{NodeName}:{RemotePort}";

    public string KindLabel => TunnelPreset.For(Kind).Label;

    /// <summary>Nombre de connexions ou erreur changés. Levé hors du thread de l'interface.</summary>
    public event Action<PortTunnel>? Changed;

    /// <summary>Une connexion s'ouvre (true) ou se ferme (false). Hors du thread de l'interface.</summary>
    public event Action<PortTunnel, bool>? ConnectionChanged;

    /// <summary>
    /// RDP seulement : le client a parlé, la machine n'a rien répondu (port
    /// fermé, bureau à distance désactivé). Levé avant la fin de la connexion,
    /// hors du thread de l'interface.
    /// </summary>
    public event Action<PortTunnel>? Unanswered;

    /// <summary>La dernière connexion terminée l'a été faute de réponse (voir <see cref="Unanswered"/>).</summary>
    public bool LastConnectionUnanswered { get; private set; }

    /// <summary>
    /// Ouvre l'écoute locale. Le port souhaité est pris s'il est libre, sinon
    /// le système en choisit un.
    /// </summary>
    public void Start(int preferredLocalPort)
    {
        _listener = TryListen(LocalHost, preferredLocalPort) ?? TryListen(LocalHost, 0);
        if (_listener is null && LocalHost != "127.0.0.1")
        {
            // Adresse 127.x refusée par le système : repli sur l'adresse habituelle.
            Log.Warning($"Tunnel : écoute impossible sur {LocalHost}, repli sur 127.0.0.1");
            LocalHost = "127.0.0.1";
            _listener = TryListen(LocalHost, preferredLocalPort) ?? TryListen(LocalHost, 0);
        }
        if (_listener is null) throw new MeshException(Strings.Tunnel_ListenFailed);
        LocalPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
        Log.Info($"Tunnel ouvert : {LocalAddress} → {TargetAddress ?? "127.0.0.1"}:{RemotePort} sur {NodeName}");
        AcceptLoopAsync(_listener, _cts.Token).Forget();
    }

    private static TcpListener? TryListen(string host, int port)
    {
        if (port is < 0 or > 65535) return null;
        var listener = new TcpListener(IPAddress.Parse(host), port);
        // Sous Windows, ExclusiveAddressUse empêche un autre programme de se
        // greffer sur le même port.
        listener.ExclusiveAddressUse = OperatingSystem.IsWindows();
        try
        {
            listener.Start();
            return listener;
        }
        catch (SocketException)
        {
            return null;
        }
    }

    /// <summary>
    /// Port local proposé : stable pour une même cible, pour qu'un favori du
    /// navigateur ou des identifiants enregistrés par le client RDP restent
    /// valables d'une fois sur l'autre.
    /// </summary>
    public static int SuggestedLocalPort(string nodeId, string? targetAddress, int remotePort)
    {
        // Hachage FNV-1a : string.GetHashCode change à chaque lancement.
        uint hash = 2166136261;
        foreach (var c in $"{nodeId}|{targetAddress}|{remotePort}")
        {
            hash ^= c;
            hash *= 16777619;
        }
        return 40000 + (int)(hash % 10000);
    }

    /// <summary>
    /// Adresse de bouclage stable pour une cible : 127.a.b.c, tirée du même
    /// hachage que le port proposé. Toute adresse 127.x mène à ce poste sous
    /// Windows, sans réglage (macOS n'a que 127.0.0.1).
    /// </summary>
    public static string LoopbackFor(string nodeId, string? targetAddress)
    {
        uint hash = 2166136261;
        foreach (var c in $"{nodeId}|{targetAddress}")
        {
            hash ^= c;
            hash *= 16777619;
        }
        // Ni .0 ni .255, ni 127.0.0.x : rien qui ressemble à l'adresse habituelle.
        var a = 1 + (int)(hash % 254);
        var b = (int)(hash / 254 % 256);
        var c2 = 1 + (int)(hash / 254 / 256 % 254);
        return $"127.{a}.{b}.{c2}";
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            }
            catch (Exception) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Log.Warning($"Tunnel {LocalAddress} : écoute interrompue ({ex.Message})");
                return;
            }
            HandleClientAsync(client, ct).Forget();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        Interlocked.Increment(ref _activeConnections);
        Interlocked.Increment(ref _totalConnections);
        ConnectionChanged?.Invoke(this, true);
        Changed?.Invoke(this);

        MeshWebSocket? relay = null;
        bool unanswered = false;
        try
        {
            client.NoDelay = true;
            relay = await Connection.OpenTcpRelayAsync(NodeId, RemotePort, TargetAddress, ct)
                                     .ConfigureAwait(false);
            if (LastError is not null)
            {
                LastError = null;
                Changed?.Invoke(this);
            }

            using var pumps = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var stream = client.GetStream();
            var traffic = new ConnectionTraffic();
            var up = PumpToRelayAsync(stream, relay, traffic, pumps.Token);
            var down = PumpFromRelayAsync(relay, stream, traffic, pumps.Token);
            var watch = Kind == TunnelKind.Rdp ? WatchAnswerAsync(traffic, pumps.Token) : Task.Delay(Timeout.Infinite, pumps.Token);
            await Task.WhenAny(up, down, watch).ConfigureAwait(false);
            pumps.Cancel();

            // Le relais de MeshCentral s'établit avant que l'agent tente le port :
            // un port fermé donne un relais muet, ou refermé sans un octet.
            unanswered = Kind == TunnelKind.Rdp && !ct.IsCancellationRequested
                         && Interlocked.Read(ref traffic.Up) > 0 && Interlocked.Read(ref traffic.Down) == 0;
            if (unanswered)
            {
                Log.Warning($"Tunnel {LocalAddress} : pas de réponse de {TargetAddress ?? "127.0.0.1"}:{RemotePort} sur {NodeName}");
                Unanswered?.Invoke(this);
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LastError = ex is MeshException ? ex.Message : string.Format(Strings.Tunnel_RelayFailed, ex.Message);
            Log.Warning($"Tunnel {LocalAddress} : {ex.Message}");
        }
        catch
        {
            // Tunnel fermé pendant l'ouverture.
        }
        finally
        {
            relay?.Dispose();
            try { client.Dispose(); } catch { }
            LastConnectionUnanswered = unanswered;
            Interlocked.Decrement(ref _activeConnections);
            ConnectionChanged?.Invoke(this, false);
            Changed?.Invoke(this);
        }
    }

    /// <summary>Octets d'une seule connexion, pour savoir si la machine a répondu.</summary>
    private sealed class ConnectionTraffic
    {
        public long Up;
        public long Down;
        public long FirstUpTicks;
    }

    /// <summary>
    /// Se termine si la machine ne répond pas dans le délai au premier envoi du
    /// client ; sinon attend la fin de la connexion.
    /// </summary>
    private static async Task WatchAnswerAsync(ConnectionTraffic traffic, CancellationToken ct)
    {
        try
        {
            while (true)
            {
                await Task.Delay(250, ct).ConfigureAwait(false);
                if (Interlocked.Read(ref traffic.Down) > 0)
                {
                    await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
                    return;
                }
                var first = Interlocked.Read(ref traffic.FirstUpTicks);
                if (first != 0 && Environment.TickCount64 - first > RdpAnswerDelay.TotalMilliseconds) return;
            }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Ce poste → machine : octets lus sur la socket locale.</summary>
    private async Task PumpToRelayAsync(NetworkStream stream, MeshWebSocket relay, ConnectionTraffic traffic,
                                        CancellationToken ct)
    {
        var buffer = new byte[64 * 1024];
        try
        {
            while (true)
            {
                int read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
                if (read == 0) return;     // le programme local a fermé
                await relay.SendAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                Interlocked.Add(ref _bytesSent, read);
                Interlocked.CompareExchange(ref traffic.FirstUpTicks, Environment.TickCount64, 0);
                Interlocked.Add(ref traffic.Up, read);
            }
        }
        catch { /* fermeture d'un côté ou de l'autre */ }
    }

    /// <summary>Machine → ce poste : trames binaires du relais, recopiées telles quelles.</summary>
    private async Task PumpFromRelayAsync(MeshWebSocket relay, NetworkStream stream, ConnectionTraffic traffic,
                                          CancellationToken ct)
    {
        try
        {
            while (true)
            {
                var message = await relay.ReceiveAsync(ct).ConfigureAwait(false);
                // Les trames texte sont des messages de contrôle du serveur
                // (ping de maintien) : elles ne font pas partie du flux TCP.
                if (message is not WsMessage.Binary(var data) || data.Length == 0) continue;
                await stream.WriteAsync(data, ct).ConfigureAwait(false);
                Interlocked.Add(ref _bytesReceived, data.Length);
                Interlocked.Add(ref traffic.Down, data.Length);
            }
        }
        catch { /* relais fermé : l'agent a perdu la cible, ou la session est finie */ }
    }

    /// <summary>Ferme l'écoute et toutes les connexions en cours.</summary>
    public void Close()
    {
        if (_cts.IsCancellationRequested) return;
        try { _cts.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }
        Log.Info($"Tunnel fermé : {LocalAddress} → {TargetAddress ?? "127.0.0.1"}:{RemotePort} sur {NodeName}");
        Changed?.Invoke(this);
    }

    // La source d'annulation n'est pas libérée : des connexions en cours de
    // fermeture la consultent encore, et elle ne tient aucune ressource native.
    public void Dispose() => Close();
}
