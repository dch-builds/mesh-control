using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace MeshControl.DemoServer;

/// <summary>
/// Relais meshrelay.ashx. Un vrai serveur relie le client à l'agent de la
/// machine ; ici, le serveur joue directement le rôle de l'agent : bureau à
/// distance (p=2), fichiers (p=5) et terminaux (p=1, 6, 8, 9, 100).
/// </summary>
public static class Relay
{
    public static async Task HandleAsync(HttpContext context, DemoState state)
    {
        var query = context.Request.Query;
        var node = state.FindNode(query["nodeid"]);
        var authorized = state.RelayCookies.TryGetValue(query["auth"].ToString(), out var user);

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var peer = new WsPeer(socket);

        // Machine hors ligne ou cookie inconnu : l'agent ne se connecte jamais.
        if (node is null || !node.Online || !authorized)
        {
            await peer.CloseAsync();
            return;
        }

        await peer.SendTextAsync("c");

        // Le client répond par le numéro de protocole, en texte.
        int protocol;
        while (true)
        {
            var first = await peer.ReceiveAsync(context.RequestAborted);
            if (first is null) return;
            if (first is WsIn.Text(var t) && int.TryParse(t, out protocol)) break;
        }

        var kind = protocol switch { 2 => "kvm", 5 => "files", _ => "terminal" };
        Console.WriteLine($"[relais] {user!.Name} → {node.Name} ({kind}, p={protocol})");
        node.AddSession(kind, user.Id);
        state.SessionsChanged(node);
        try
        {
            switch (protocol)
            {
                case 2:
                    await new DesktopSimulation(peer, node, state.Data).RunAsync(context.RequestAborted);
                    break;
                case 5:
                    await new FilesSimulation(peer, state.FileSystemOf(node)).RunAsync(context.RequestAborted);
                    break;
                default:
                    await RunTerminalAsync(peer, node, state, protocol, context.RequestAborted);
                    break;
            }
        }
        finally
        {
            node.RemoveSession(kind, user.Id);
            state.SessionsChanged(node);
            await peer.CloseAsync();
        }
    }

    // MARK: - Terminal de l'agent

    private static async Task RunTerminalAsync(WsPeer peer, DemoNode node, DemoState state, int protocol,
                                               CancellationToken ct)
    {
        var (kind, admin) = (node.Os, protocol) switch
        {
            (OsKind.Windows or OsKind.WindowsServer, 6) => (ShellKind.PowerShell, true),
            (OsKind.Windows or OsKind.WindowsServer, 9) => (ShellKind.PowerShell, false),
            (OsKind.Windows or OsKind.WindowsServer, 8) => (ShellKind.Cmd, false),
            (OsKind.Windows or OsKind.WindowsServer, _) => (ShellKind.Cmd, true),
            (OsKind.MacOS, 8) => (ShellKind.Zsh, false),
            (OsKind.MacOS, _) => (ShellKind.Zsh, true),
            (_, 8) => (ShellKind.Bash, false),
            _ => (ShellKind.Bash, true),
        };
        var user = admin
            ? node.IsWindows ? "SYSTEM" : "root"
            : state.Data.LocalUser(node);

        var shell = new FakeShell(node, state, kind, user, admin, text => peer.SendTextAsync(text),
                                  loginPrompt: protocol == 100);
        await shell.StartAsync();

        var decoder = Encoding.UTF8.GetDecoder();
        while (await peer.ReceiveAsync(ct) is { } message)
        {
            string text;
            if (message is WsIn.Text(var t))
            {
                // Messages de contrôle : taille du terminal, ping.
                if (t.StartsWith('{') && t.Contains("ctrlChannel"))
                {
                    if (t.Contains("\"ping\"")) await peer.SendTextAsync("{\"ctrlChannel\":\"102938\",\"type\":\"pong\"}");
                    continue;
                }
                text = t;
            }
            else
            {
                var bytes = ((WsIn.Binary)message).Value;
                var chars = new char[decoder.GetCharCount(bytes, 0, bytes.Length)];
                decoder.GetChars(bytes, 0, bytes.Length, chars, 0);
                text = new string(chars);
            }

            await shell.InputAsync(text);
            if (shell.Exited) return;
        }
    }
}

/// <summary>
/// Bureau à distance : envoie la taille d'écran puis l'image du bureau fictif
/// en une seule tuile JPEG (encapsulée en trame « jumbo » au-delà de 64 Ko).
/// L'image est celle de la langue des données (assets/desktop-windows-en.jpg…),
/// sauf la console Linux, sans texte à traduire.
/// </summary>
public sealed class DesktopSimulation(WsPeer peer, DemoNode node, DemoData data)
{
    private const ushort AllDisplays = 0xFFFF;

    private ushort _display = 1;
    private bool _paused;

    private static readonly Dictionary<string, byte[]> Images = new();

    private static byte[] Image(string name)
    {
        lock (Images)
        {
            if (!Images.TryGetValue(name, out var bytes))
                Images[name] = bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name + ".jpg"));
            return bytes;
        }
    }

    private bool MultiDisplay => node.Displays > 1;

    private (int W, int H, string Image) Screen => (node.Os, _display) switch
    {
        (OsKind.WindowsServer, _) => (1920, 1080, "desktop-server-locked" + data.ImageSuffix),
        (OsKind.Linux, _) => (1280, 800, "desktop-linux-console"),
        (OsKind.MacOS, _) => (1920, 1080, "desktop-macos" + data.ImageSuffix),
        (_, AllDisplays) when MultiDisplay => (3840, 1080, "desktop-windows-all" + data.ImageSuffix),
        (_, 2) when MultiDisplay => (1920, 1080, "desktop-windows-2" + data.ImageSuffix),
        _ => (1920, 1080, "desktop-windows" + data.ImageSuffix),
    };

    public async Task RunAsync(CancellationToken ct)
    {
        await SendScreenSizeAsync();
        await SendDisplaysAsync();
        await SendFrameAsync();

        // Rafraîchissement périodique, comme un écran qui vit : le client
        // affiche alors un débit réaliste.
        using var refreshCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _ = Task.Run(async () =>
        {
            while (!refreshCts.IsCancellationRequested)
            {
                try { await Task.Delay(TimeSpan.FromMilliseconds(900), refreshCts.Token); } catch { return; }
                if (!_paused) await SendFrameAsync();
            }
        }, refreshCts.Token);

        var buffer = new List<byte>();
        while (await peer.ReceiveAsync(ct) is { } message)
        {
            if (message is WsIn.Text(var text))
            {
                await HandleControlAsync(text);
                continue;
            }

            buffer.AddRange(((WsIn.Binary)message).Value);
            while (buffer.Count >= 4)
            {
                var cmd = (buffer[0] << 8) | buffer[1];
                var size = (buffer[2] << 8) | buffer[3];
                if (size < 4) { buffer.Clear(); break; }
                if (buffer.Count < size) break;
                var payload = buffer.GetRange(4, size - 4).ToArray();
                buffer.RemoveRange(0, size);
                await HandleCommandAsync(cmd, payload);
            }
        }
        refreshCts.Cancel();
    }

    private async Task HandleControlAsync(string text)
    {
        if (!text.StartsWith('{')) return;
        try
        {
            using var doc = JsonDocument.Parse(text);
            var type = doc.RootElement.TryGetProperty("type", out var t) ? t.GetString() : null;
            switch (type)
            {
                case "rtt":
                    // Écho différé : le client en déduit une latence plausible.
                    await Task.Delay(18);
                    await peer.SendTextAsync(text);
                    break;
                case "ping":
                    await peer.SendTextAsync("{\"ctrlChannel\":\"102938\",\"type\":\"pong\"}");
                    break;
            }
        }
        catch (JsonException) { }
    }

    private async Task HandleCommandAsync(int cmd, byte[] payload)
    {
        switch (cmd)
        {
            case 6:     // Rafraîchir
                await SendFrameAsync();
                break;
            case 8:     // Pause
                _paused = payload.Length > 0 && payload[0] == 1;
                if (!_paused) await SendFrameAsync();
                break;
            case 11:    // Liste des écrans
                await SendDisplaysAsync();
                break;
            case 12:    // Choix de l'écran
                if (payload.Length >= 2 && MultiDisplay)
                {
                    _display = BinaryPrimitives.ReadUInt16BigEndian(payload);
                    await SendScreenSizeAsync();
                    await SendFrameAsync();
                }
                break;
        }
    }

    private Task SendScreenSizeAsync()
    {
        var (w, h, _) = Screen;
        var frame = new byte[8];
        Header(frame, 7, 8);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(4), (ushort)w);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(6), (ushort)h);
        return peer.SendBinaryAsync(frame);
    }

    private async Task SendDisplaysAsync()
    {
        if (!MultiDisplay) return;

        // cmd 11 : nombre, identifiants, écran choisi.
        var list = new byte[4 + 2 + 2 * node.Displays + 2];
        Header(list, 11, list.Length);
        BinaryPrimitives.WriteUInt16BigEndian(list.AsSpan(4), (ushort)node.Displays);
        for (var i = 0; i < node.Displays; i++)
            BinaryPrimitives.WriteUInt16BigEndian(list.AsSpan(6 + 2 * i), (ushort)(i + 1));
        BinaryPrimitives.WriteUInt16BigEndian(list.AsSpan(6 + 2 * node.Displays), _display);
        await peer.SendBinaryAsync(list);

        // cmd 82 : géométrie de chaque écran (id, x, y, largeur, hauteur).
        var geometry = new byte[4 + 10 * node.Displays];
        Header(geometry, 82, geometry.Length);
        for (var i = 0; i < node.Displays; i++)
        {
            var span = geometry.AsSpan(4 + 10 * i);
            BinaryPrimitives.WriteUInt16BigEndian(span, (ushort)(i + 1));
            BinaryPrimitives.WriteUInt16BigEndian(span[2..], (ushort)(1920 * i));
            BinaryPrimitives.WriteUInt16BigEndian(span[4..], 0);
            BinaryPrimitives.WriteUInt16BigEndian(span[6..], 1920);
            BinaryPrimitives.WriteUInt16BigEndian(span[8..], 1080);
        }
        await peer.SendBinaryAsync(geometry);
    }

    /// <summary>Tuile plein écran (cmd 3), en trame jumbo (cmd 27) si elle dépasse 64 Ko.</summary>
    private Task SendFrameAsync()
    {
        var jpeg = Image(Screen.Image);
        var tileLength = 8 + jpeg.Length;

        if (tileLength <= ushort.MaxValue)
        {
            var tile = new byte[tileLength];
            Header(tile, 3, tileLength);
            jpeg.CopyTo(tile, 8);
            return peer.SendBinaryAsync(tile);
        }

        var jumbo = new byte[8 + tileLength];
        Header(jumbo, 27, 8);
        BinaryPrimitives.WriteUInt32BigEndian(jumbo.AsSpan(4), (uint)tileLength);
        Header(jumbo.AsSpan(8), 3, 0);
        jpeg.CopyTo(jumbo, 16);
        return peer.SendBinaryAsync(jumbo);
    }

    private static void Header(Span<byte> frame, int cmd, int size)
    {
        BinaryPrimitives.WriteUInt16BigEndian(frame, (ushort)cmd);
        BinaryPrimitives.WriteUInt16BigEndian(frame[2..], (ushort)Math.Min(size, ushort.MaxValue));
    }
}

/// <summary>Transfert de fichiers : liste, création, suppression, renommage, envoi.</summary>
public sealed class FilesSimulation(WsPeer peer, FakeFileSystem fs)
{
    private sealed class Upload
    {
        public required int ReqId { get; init; }
        public required string Dir { get; init; }
        public required string Name { get; init; }
        public long Received { get; set; }
    }

    private Upload? _upload;

    public async Task RunAsync(CancellationToken ct)
    {
        while (await peer.ReceiveAsync(ct) is { } message)
        {
            switch (message)
            {
                case WsIn.Text(var text):
                    await HandleJsonAsync(text);
                    break;
                case WsIn.Binary(var bytes) when bytes.Length > 0 && bytes[0] == (byte)'{':
                    await HandleJsonAsync(Encoding.UTF8.GetString(bytes));
                    break;
                case WsIn.Binary(var bytes) when _upload is { } upload:
                    // Un bloc commençant par « { » ou par 0 est précédé d'un 0 d'échappement.
                    upload.Received += bytes.Length > 0 && bytes[0] == 0 ? bytes.Length - 1 : bytes.Length;
                    await peer.SendJsonAsync(new { action = "uploadack", reqid = upload.ReqId });
                    break;
            }
        }
    }

    private async Task HandleJsonAsync(string text)
    {
        JsonElement json;
        try { json = JsonDocument.Parse(text).RootElement.Clone(); }
        catch (JsonException) { return; }

        var action = Str(json, "action");
        var reqId = json.TryGetProperty("reqid", out var r) && r.TryGetInt32(out var id) ? id : 0;
        var path = Str(json, "path");

        switch (action)
        {
            case "ls":
            {
                var dir = fs.Resolve(path);
                await peer.SendJsonAsync(new
                {
                    path = path ?? "",
                    reqid = reqId,
                    dir = dir is null ? null : dir.Children.Select(EntryJson).ToList(),
                });
                break;
            }

            case "mkdir":
                fs.MakeDirectories(path);
                break;

            case "rm":
                if (fs.Resolve(path) is { } parent && json.TryGetProperty("delfiles", out var del))
                    foreach (var name in del.EnumerateArray().Select(e => e.GetString()))
                        parent.Children.RemoveAll(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
                break;

            case "rename":
                if (fs.Resolve(path)?.Child(Str(json, "oldname") ?? "") is { } entry
                    && Str(json, "newname") is { Length: > 0 } newName)
                    entry.Name = newName;
                break;

            case "upload":
                if (fs.Resolve(path) is null)
                {
                    await peer.SendJsonAsync(new { action = "uploaderror", reqid = reqId });
                    break;
                }
                _upload = new Upload { ReqId = reqId, Dir = path ?? "", Name = Str(json, "name") ?? "fichier" };
                await peer.SendJsonAsync(new { action = "uploadstart", reqid = reqId });
                break;

            case "uploaddone":
                if (_upload is { } done && fs.Resolve(done.Dir) is { } target)
                {
                    target.Children.RemoveAll(c => string.Equals(c.Name, done.Name, StringComparison.OrdinalIgnoreCase));
                    target.Children.Add(new FsEntry(done.Name, false, done.Received, DateTimeOffset.Now));
                }
                _upload = null;
                await peer.SendJsonAsync(new { action = "uploaddone", reqid = reqId });
                break;

            case "uploadcancel":
                _upload = null;
                break;
        }
    }

    private object EntryJson(FsEntry e)
    {
        if (e.DriveType is not null)
            return new { n = e.Name, t = 1, s = e.Size, f = e.FreeBytes, dt = e.DriveType };
        return new { n = e.Name, t = e.IsDirectory ? 2 : 3, s = e.Size, d = e.Modified.ToUnixTimeSeconds() };
    }

    private static string? Str(JsonElement o, string key)
        => o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
