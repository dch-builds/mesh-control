using System.Text.Json;

namespace MeshControl.DemoServer;

/// <summary>
/// Relais SSH (sshterminalrelay.ashx) : demande d'identifiants, puis terminal
/// simulé. Les données du terminal circulent en texte préfixé par « ~ ».
/// </summary>
public static class SshRelay
{
    public static async Task HandleAsync(HttpContext context, DemoState state)
    {
        var query = context.Request.Query;
        var node = state.FindNode(query["nodeid"]);
        var authorized = state.RelayCookies.TryGetValue(query["auth"].ToString(), out var user);

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var peer = new WsPeer(socket);
        if (node is null || !node.Online || !authorized)
        {
            await peer.SendJsonAsync(new { action = "connectionerror" });
            await peer.CloseAsync();
            return;
        }

        await peer.SendJsonAsync(new { action = "sshauth" });

        FakeShell? shell = null;
        var ct = context.RequestAborted;
        try
        {
            while (await peer.ReceiveAsync(ct) is { } message)
            {
                if (message is not WsIn.Text(var text) || text.Length == 0) continue;

                if (text[0] == '~')
                {
                    if (shell is null) continue;
                    await shell.InputAsync(text[1..]);
                    if (shell.Exited) return;
                    continue;
                }

                if (!text.StartsWith('{')) continue;
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;
                if (root.TryGetProperty("ctrlChannel", out _))
                {
                    if (text.Contains("\"ping\"")) await peer.SendTextAsync("{\"ctrlChannel\":\"102938\",\"type\":\"pong\"}");
                    continue;
                }

                var action = root.TryGetProperty("action", out var a) ? a.GetString() : null;
                if (action != "sshauth" || shell is not null) continue;

                var login = root.TryGetProperty("username", out var u) ? u.GetString() : null;
                var password = root.TryGetProperty("password", out var p) ? p.GetString() : null;
                if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
                {
                    await peer.SendJsonAsync(new { action = "autherror" });
                    continue;
                }

                Console.WriteLine($"[ssh] {user!.Name} → {login}@{node.Name}");
                node.AddSession("terminal", user.Id);
                state.SessionsChanged(node);

                await peer.SendTextAsync("c");
                shell = new FakeShell(node, state, ShellKind.Bash, login.Trim(), login.Trim() == "root",
                                      data => peer.SendTextAsync("~" + data));
                await shell.StartAsync();
            }
        }
        finally
        {
            if (shell is not null)
            {
                node.RemoveSession("terminal", user!.Id);
                state.SessionsChanged(node);
            }
            await peer.CloseAsync();
        }
    }
}
