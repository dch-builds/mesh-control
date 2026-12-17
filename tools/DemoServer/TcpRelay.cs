using System.Net.Sockets;

namespace MeshControl.DemoServer;

/// <summary>
/// Redirection de port (meshrelay.ashx?nodeid=…&amp;tcpport=…). Un vrai
/// serveur demande à l'agent de la machine de se raccorder au port ; ici, le
/// serveur de démonstration s'y raccorde lui-même, sur ce poste (ou sur
/// tcpaddr), pour qu'un tunnel puisse s'essayer de bout en bout : pointer par
/// exemple le tunnel sur le port du serveur de démonstration lui-même.
/// </summary>
public static class TcpRelay
{
    public static async Task RunAsync(WsPeer peer, DemoNode node, DemoUser user, DemoState state,
                                      string tcpAddress, int tcpPort, CancellationToken ct)
    {
        var host = string.IsNullOrWhiteSpace(tcpAddress) ? "127.0.0.1" : tcpAddress;
        using var client = new TcpClient();
        try
        {
            await client.ConnectAsync(host, tcpPort, ct);
        }
        catch (Exception ex)
        {
            // Comme MeshCentral : le relais est déjà annoncé (« c ») quand l'agent
            // tente le port ; sur un refus, il reste ouvert et muet.
            Console.WriteLine($"[tunnel] {node.Name} → {host}:{tcpPort} injoignable ({ex.Message}), relais muet");
            await peer.SendTextAsync("c", ct);
            try { while (await peer.ReceiveAsync(ct) is not null) { } }
            catch { /* fermé par le client */ }
            await peer.CloseAsync();
            return;
        }

        Console.WriteLine($"[tunnel] {user.Name} → {node.Name} → {host}:{tcpPort}");
        await peer.SendTextAsync("c", ct);

        var stream = client.GetStream();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);

        var up = Task.Run(async () =>
        {
            while (await peer.ReceiveAsync(stop.Token) is { } message)
            {
                if (message is WsIn.Binary(var data)) await stream.WriteAsync(data, stop.Token);
            }
        }, stop.Token);

        var down = Task.Run(async () =>
        {
            var buffer = new byte[64 * 1024];
            int read;
            while ((read = await stream.ReadAsync(buffer, stop.Token)) > 0)
                await peer.SendBinaryAsync(buffer[..read], stop.Token);
        }, stop.Token);

        try { await Task.WhenAny(up, down); }
        catch { /* fermeture d'un côté ou de l'autre */ }
        stop.Cancel();
        await peer.CloseAsync();
        Console.WriteLine($"[tunnel] {node.Name} → {host}:{tcpPort} fermé");
    }
}
