using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace MeshControl.DemoServer;

/// <summary>Message reçu d'un websocket : texte ou binaire.</summary>
public abstract record WsIn
{
    public sealed record Text(string Value) : WsIn;
    public sealed record Binary(byte[] Value) : WsIn;
}

/// <summary>
/// Websocket côté serveur : envois sérialisés (un WebSocket n'accepte pas deux
/// SendAsync simultanés) et réception de messages complets.
/// </summary>
public sealed class WsPeer(WebSocket socket)
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public static readonly JsonSerializerOptions Json = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public bool IsOpen => socket.State == WebSocketState.Open;

    public Task SendJsonAsync(object value, CancellationToken ct = default)
        => SendTextAsync(JsonSerializer.Serialize(value, Json), ct);

    public Task SendTextAsync(string text, CancellationToken ct = default)
        => SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, ct);

    public Task SendBinaryAsync(byte[] data, CancellationToken ct = default)
        => SendAsync(data, WebSocketMessageType.Binary, ct);

    private async Task SendAsync(byte[] data, WebSocketMessageType type, CancellationToken ct)
    {
        await _sendLock.WaitAsync(ct);
        try
        {
            if (socket.State != WebSocketState.Open) return;
            await socket.SendAsync(data, type, endOfMessage: true, ct);
        }
        catch (WebSocketException) { }
        catch (OperationCanceledException) { }
        finally
        {
            _sendLock.Release();
        }
    }

    /// <summary>Message complet suivant, ou null quand la connexion se ferme.</summary>
    public async Task<WsIn?> ReceiveAsync(CancellationToken ct = default)
    {
        var buffer = new byte[64 * 1024];
        using var ms = new MemoryStream();
        try
        {
            while (true)
            {
                var result = await socket.ReceiveAsync(buffer, ct);
                if (result.MessageType == WebSocketMessageType.Close) return null;
                ms.Write(buffer, 0, result.Count);
                if (!result.EndOfMessage) continue;

                var bytes = ms.ToArray();
                return result.MessageType == WebSocketMessageType.Text
                    ? new WsIn.Text(Encoding.UTF8.GetString(bytes))
                    : new WsIn.Binary(bytes);
            }
        }
        catch (WebSocketException) { return null; }
        catch (OperationCanceledException) { return null; }
    }

    public async Task CloseAsync()
    {
        try
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
        }
        catch { }
    }
}
