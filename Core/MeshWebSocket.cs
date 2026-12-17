using System.IO;
using System.Net.WebSockets;
using System.Text;

namespace MeshControl.Core;

/// <summary>Un message reçu d'un websocket MeshCentral : texte ou binaire.</summary>
public abstract record WsMessage
{
    public sealed record Text(string Value) : WsMessage;
    public sealed record Binary(byte[] Value) : WsMessage;
}

/// <summary>
/// Fin wrapper autour de ClientWebSocket : en-têtes personnalisés, confiance
/// optionnelle des certificats auto-signés, et réception asynchrone.
/// </summary>
public sealed class MeshWebSocket : IDisposable
{
    private readonly ClientWebSocket _socket = new();
    private readonly Uri _uri;
    private readonly CancellationTokenSource _cts = new();

    // Taille max d'un message reçu (les tuiles KVM jumbo peuvent être volumineuses).
    private const int ReceiveBufferSize = 64 * 1024;

    /// <summary>
    /// Plus gros message accepté. Bien au-delà de la plus grosse trame légitime
    /// (tuile d'écran, liste d'appareils d'un grand serveur).
    /// </summary>
    private const long MaxMessageSize = 128L * 1024 * 1024;

    public MeshWebSocket(Uri uri, IReadOnlyDictionary<string, string>? headers, bool allowSelfSigned)
    {
        _uri = uri;

        foreach (var (k, v) in headers ?? new Dictionary<string, string>())
            _socket.Options.SetRequestHeader(k, v);

        // MeshCentral impose un contrôle d'origine côté navigateur ; on n'envoie
        // pas d'en-tête Origin.
        // Certificat auto-signé : retenu à la première connexion, refusé
        // ensuite s'il change (voir CertificateTrust).
        if (allowSelfSigned)
        {
            _socket.Options.RemoteCertificateValidationCallback =
                CertificateTrust.WebSocketCallback(uri.Authority);
        }
    }

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _cts.Token);
        await _socket.ConnectAsync(_uri, linked.Token).ConfigureAwait(false);
    }

    public async Task SendAsync(string text, CancellationToken ct = default)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        await _socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct)
                     .ConfigureAwait(false);
    }

    public async Task SendAsync(byte[] data, CancellationToken ct = default)
    {
        await _socket.SendAsync(data, WebSocketMessageType.Binary, endOfMessage: true, ct)
                     .ConfigureAwait(false);
    }

    /// <summary>Tranche d'un tampon, envoyée sans copie (relais TCP).</summary>
    public async Task SendAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default)
    {
        await _socket.SendAsync(data, WebSocketMessageType.Binary, endOfMessage: true, ct)
                     .ConfigureAwait(false);
    }

    /// <summary>Texte déjà encodé en UTF-8 : évite un aller-retour par une chaîne.</summary>
    public async Task SendTextAsync(byte[] utf8, CancellationToken ct = default)
    {
        await _socket.SendAsync(utf8, WebSocketMessageType.Text, endOfMessage: true, ct)
                     .ConfigureAwait(false);
    }

    /// <summary>
    /// Tampon de réception, réutilisé d'un message à l'autre : une seule
    /// réception à la fois est permise sur un websocket. L'ancien code en
    /// allouait un neuf de 64 Ko par message, soit des centaines par seconde
    /// sur un bureau à distance actif.
    /// </summary>
    private readonly byte[] _receiveBuffer = new byte[ReceiveBufferSize];

    /// <summary>
    /// Code et motif de fermeture annoncés par l'autre extrémité, pour le
    /// journal. Null si la connexion n'a pas été fermée proprement.
    /// </summary>
    public string? CloseDescription
    {
        get
        {
            try
            {
                if (_socket.CloseStatus is not { } status) return null;
                var text = _socket.CloseStatusDescription;
                return string.IsNullOrEmpty(text)
                    ? $"fermé par le serveur, code {(int)status}"
                    : $"fermé par le serveur, code {(int)status} : {text}";
            }
            catch { return null; }
        }
    }

    /// <summary>
    /// Reçoit un message complet (réassemble les fragments d'un même message
    /// websocket). Renvoie du texte ou du binaire selon le type de trame.
    /// </summary>
    public async Task<WsMessage> ReceiveAsync(CancellationToken ct = default)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _cts.Token);
        var buffer = _receiveBuffer;

        var first = await _socket.ReceiveAsync(buffer.AsMemory(), linked.Token).ConfigureAwait(false);
        ThrowIfClose(first.MessageType);

        // Cas courant : le message tient en une seule lecture, aucune copie
        // intermédiaire n'est nécessaire.
        if (first.EndOfMessage)
        {
            return first.MessageType == WebSocketMessageType.Text
                ? new WsMessage.Text(Encoding.UTF8.GetString(buffer, 0, first.Count))
                : new WsMessage.Binary(buffer.AsSpan(0, first.Count).ToArray());
        }

        using var ms = new MemoryStream(capacity: ReceiveBufferSize * 2);
        ms.Write(buffer, 0, first.Count);
        var type = first.MessageType;
        ValueWebSocketReceiveResult result;
        do
        {
            result = await _socket.ReceiveAsync(buffer.AsMemory(), linked.Token).ConfigureAwait(false);
            ThrowIfClose(result.MessageType);
            ms.Write(buffer, 0, result.Count);
            // Un message sans fin ferait grossir la mémoire indéfiniment.
            if (ms.Length > MaxMessageSize)
            {
                throw new WebSocketException(WebSocketError.Faulted,
                    string.Format(Strings.Conn_MessageTooLarge, MaxMessageSize / (1024 * 1024)));
            }
        }
        while (!result.EndOfMessage);

        return type == WebSocketMessageType.Text
            ? new WsMessage.Text(Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length))
            : new WsMessage.Binary(ms.ToArray());
    }

    private void ThrowIfClose(WebSocketMessageType type)
    {
        if (type == WebSocketMessageType.Close)
        {
            throw new WebSocketException(
                WebSocketError.ConnectionClosedPrematurely,
                _socket.CloseStatusDescription ?? Strings.Conn_ClosedByServer);
        }
    }

    public void Close()
    {
        try { _cts.Cancel(); } catch { /* ignore */ }
        try
        {
            // Le serveur a souvent déjà coupé — refus d'authentification, second
            // facteur réclamé — sans que l'état ait quitté Open : la fermeture
            // échoue alors, et son échec doit être lu.
            if (_socket.State == WebSocketState.Open)
                _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None)
                       .Forget();
        }
        catch { /* ignore */ }
    }

    public void Dispose()
    {
        Close();
        _socket.Dispose();
        _cts.Dispose();
    }
}
