using System.Text;
using System.Text.Json;

namespace MeshControl.DemoServer;

/// <summary>
/// Canal de contrôle (control.ashx) : authentification par l'en-tête
/// x-meshauth, inventaire, événements, alimentation, presse-papiers,
/// processus, informations système, partages et jetons de connexion.
/// </summary>
public sealed class ControlChannel
{
    private readonly WsPeer _peer;
    private readonly DemoState _state;
    private readonly DemoUser _user;
    private readonly bool _usedLoginToken;

    private ControlChannel(WsPeer peer, DemoState state, DemoUser user, bool usedLoginToken)
    {
        _peer = peer;
        _state = state;
        _user = user;
        _usedLoginToken = usedLoginToken;
    }

    public Task SendAsync(object value) => _peer.SendJsonAsync(value);

    // MARK: - Connexion

    public static async Task HandleAsync(HttpContext context, DemoState state)
    {
        var auth = ParseAuthHeader(context.Request.Headers["x-meshauth"].ToString());
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var peer = new WsPeer(socket);

        var (user, usedToken, refusal) = Authenticate(auth, state);
        if (refusal is not null)
        {
            Console.WriteLine($"[control] connexion refusée : {refusal.GetValueOrDefault("msg")}");
            await peer.SendJsonAsync(refusal);
            await peer.CloseAsync();
            return;
        }

        var channel = new ControlChannel(peer, state, user!, usedToken);
        Console.WriteLine($"[control] {user!.Name} connecté{(usedToken ? " (jeton de connexion)" : "")}");
        state.Register(channel);
        try
        {
            await channel.SendLoginInfoAsync();
            await channel.RunAsync(context.RequestAborted);
        }
        finally
        {
            state.Unregister(channel);
            Console.WriteLine($"[control] {user.Name} déconnecté");
        }
    }

    private static (string User, string Pass, string? Token) ParseAuthHeader(string header)
    {
        var parts = header.Split(',');
        string Decode(int i) => i < parts.Length
            ? Encoding.UTF8.GetString(Convert.FromBase64String(parts[i]))
            : "";
        try
        {
            return (Decode(0), Decode(1), parts.Length > 2 ? Decode(2) : null);
        }
        catch (FormatException)
        {
            return ("", "", null);
        }
    }

    private static (DemoUser? User, bool UsedToken, Dictionary<string, object>? Refusal) Authenticate(
        (string User, string Pass, string? Token) auth, DemoState state)
    {
        static Dictionary<string, object> Close(string msg) => new()
        {
            ["action"] = "close", ["cause"] = "noauth", ["msg"] = msg,
        };

        // Jeton de connexion : dispensé de second facteur.
        if (auth.User.StartsWith("~t:", StringComparison.Ordinal))
        {
            return state.LoginTokens.TryGetValue(auth.User, out var token) && token.Pass == auth.Pass
                ? (token.User, true, null)
                : (null, false, Close("noauth-2"));
        }

        var me = state.Data.Me;
        if (!string.Equals(auth.User, me.Name, StringComparison.OrdinalIgnoreCase)
            || auth.Pass != DemoData.Password)
            return (null, false, Close("noauth-2"));

        if (!state.Options.RequireTwoFactor) return (me, false, null);

        var code = auth.Token;
        if (code is not null && code.StartsWith("cookie=", StringComparison.Ordinal)
            && state.TrustedDeviceCookies.ContainsKey(code["cookie=".Length..]))
            return (me, false, null);
        if (code == DemoData.TwoFactorCode) return (me, false, null);

        var required = Close("tokenrequired");
        required["email2fa"] = true;
        required["sms2fa"] = false;
        required["msg2fa"] = false;
        required["twoFactorCookieDays"] = 30;
        if (code == "**email**") required["email2fasent"] = true;
        return (null, false, required);
    }

    private async Task SendLoginInfoAsync()
    {
        await SendAsync(new
        {
            action = "serverinfo",
            serverinfo = new
            {
                domain = "",
                name = DemoData.ServerName,
                port = 443,
                serverTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                features = 0,
                features2 = _usedLoginToken ? 0x100 : 0,
            },
        });
        await SendAsync(new
        {
            action = "userinfo",
            userinfo = new
            {
                _id = _user.Id,
                name = _user.Name,
                realname = _user.RealName,
                email = _user.Email,
                // Un administrateur complet a tous les droits : 0xFFFFFFFF, comme MeshCentral.
                siteadmin = _state.Options.FullSiteAdmin ? 0xFFFFFFFFu : 0u,
            },
        });
    }

    // MARK: - Boucle

    private async Task RunAsync(CancellationToken ct)
    {
        while (await _peer.ReceiveAsync(ct) is { } message)
        {
            if (message is not WsIn.Text(var text)) continue;
            JsonElement json;
            try { json = JsonDocument.Parse(text).RootElement.Clone(); }
            catch (JsonException) { continue; }

            try
            {
                await HandleAsync(json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[control] erreur sur {Str(json, "action")} : {ex.Message}");
            }
        }
    }

    private async Task HandleAsync(JsonElement json)
    {
        var action = Str(json, "action");
        switch (action)
        {
            case "ping":
                await SendAsync(new { action = "pong" });
                break;

            case "meshes":
                await SendAsync(new
                {
                    action = "meshes",
                    meshes = _state.Meshes.Select(m => new
                    {
                        _id = m.Id,
                        name = m.Name,
                        desc = m.Desc,
                        mtype = 2,
                        links = new Dictionary<string, object> { [_user.Id] = new { rights = 0xFFFFFFFFu } },
                    }),
                });
                break;

            case "nodes":
                await SendAsync(new
                {
                    action = "nodes",
                    nodes = _state.Meshes.ToDictionary(
                        m => m.Id,
                        m => _state.Nodes.Where(n => n.MeshKey == m.Key).Select(DemoState.NodeJson).ToList()),
                });
                break;

            case "lastconnects":
                await SendAsync(new
                {
                    action = "lastconnects",
                    lastconnects = _state.Nodes.ToDictionary(n => n.Id, n => n.LastConnect.ToUnixTimeMilliseconds()),
                });
                break;

            case "authcookie":
            {
                var cookie = DemoState.RandomToken();
                _state.RelayCookies[cookie] = _user;
                await SendAsync(new { action = "authcookie", cookie, rcookie = DemoState.RandomToken() });
                break;
            }

            case "twoFactorCookie":
            {
                // Refus silencieux pour une session ouverte par jeton, comme MeshCentral.
                if (_usedLoginToken) break;
                var cookie = DemoState.RandomToken(32);
                _state.TrustedDeviceCookies[cookie] = _user;
                await SendAsync(new { action = "twoFactorCookie", cookie });
                break;
            }

            case "createLoginToken":
                await CreateLoginTokenAsync(json);
                break;

            case "loginTokens":
                if (json.TryGetProperty("remove", out var remove) && remove.ValueKind == JsonValueKind.Array)
                    foreach (var item in remove.EnumerateArray())
                        if (item.GetString() is { } id) _state.LoginTokens.TryRemove(id, out _);
                await SendAsync(new
                {
                    action = "loginTokens",
                    loginTokens = _state.LoginTokens
                        .Where(t => t.Value.User == _user)
                        .Select(t => new { tokenUser = t.Key, name = t.Value.Name, created = t.Value.Created, expire = 0 }),
                });
                break;

            case "wakedevices":
                foreach (var node in NodesOf(json, "nodeids").Where(n => !n.Online))
                    Later(TimeSpan.FromSeconds(4), () => _state.SetOnline(node, true));
                break;

            case "poweraction":
                PowerAction(json);
                break;

            case "changedevice":
            {
                var node = _state.FindNode(Str(json, "nodeid"));
                var name = Str(json, "name");
                if (node is not null && !string.IsNullOrWhiteSpace(name))
                {
                    node.Name = name.Trim();
                    _state.Renamed(node);
                }
                await SendAsync(new { action = "changedevice", responseid = Str(json, "responseid"), result = "ok" });
                break;
            }

            case "msg":
                await HandleDeviceMessageAsync(json);
                break;

            case "runcommands":
                // Scripts de la machine (retour de session RDP…) : seulement signalés.
                foreach (var node in NodesOf(json, "nodeids"))
                    Console.WriteLine($"[commandes] {node.Name} : script de {(Str(json, "cmds") ?? "").Length} caractères (type {(json.TryGetProperty("type", out var scriptType) ? scriptType.ToString() : "?")})");
                // Arrêt forcé d'un processus (taskkill /F /PID n, kill -9 n).
                if (Str(json, "cmds") is { } cmds && int.TryParse(cmds.Split(' ')[^1], out var forcedPid))
                    foreach (var node in NodesOf(json, "nodeids"))
                        _state.ProcessesOf(node).RemoveAll(p => p.Pid == forcedPid);
                // Sortie demandée (retour de session RDP) : réponse d'agent, la
                // session 1 revenant à l'écran.
                if (json.TryGetProperty("reply", out var reply) && reply.ValueKind == JsonValueKind.True
                    && Str(json, "responseid") is { } runResponseId)
                {
                    var enable = Str(json, "cmds")?.Contains("-RDPON:", StringComparison.Ordinal) == true;
                    await SendAsync(new { action = "msg", type = "runcommands", result = enable ? "MC-RDPON:OK:3389\r\n" : "MC-RDP:OK:1\r\n", responseid = runResponseId });
                }
                break;

            case "createDeviceShareLink":
                await CreateShareAsync(json);
                break;

            case "deviceShares":
                await SendAsync(new
                {
                    action = "deviceShares",
                    responseid = Str(json, "responseid"),
                    nodeid = Str(json, "nodeid"),
                    deviceShares = SharesOf(Str(json, "nodeid")),
                });
                break;

            case "removeDeviceShare":
                if (Str(json, "publicid") is { } publicId) _state.Shares.TryRemove(publicId, out _);
                break;

            default:
                Console.WriteLine($"[control] action non simulée : {action}");
                break;
        }
    }

    // MARK: - Messages vers les agents

    private async Task HandleDeviceMessageAsync(JsonElement json)
    {
        var node = _state.FindNode(Str(json, "nodeid"));
        if (node is null || !node.Online) return;

        switch (Str(json, "type"))
        {
            case "tunnel":
                // Rien à faire : le relais simule l'agent dès que le client s'y connecte.
                break;

            case "getclip":
                await SendAsync(new { action = "msg", type = "getclip", sessionid = "demo", tag = 3, data = _state.ClipboardOf(node) });
                break;

            case "setclip":
                _state.SetClipboard(node, Str(json, "data") ?? "");
                break;

            case "ps":
                await SendAsync(new
                {
                    action = "msg",
                    type = "ps",
                    nodeid = node.Id,
                    value = DemoProcesses.ToAgentJson(_state.ProcessesOf(node)),
                });
                break;

            case "pskill":
                if (json.TryGetProperty("value", out var pidEl) && pidEl.TryGetInt32(out var pid))
                    _state.ProcessesOf(node).RemoveAll(p => p.Pid == pid);
                break;

            case "console":
            {
                var command = (Str(json, "value") ?? "").Trim();
                if (command.Equals("sysinfo", StringComparison.OrdinalIgnoreCase))
                    await SendAsync(new
                    {
                        action = "msg",
                        type = "console",
                        nodeid = node.Id,
                        value = DemoSysInfo.Text(node, _state.Data),
                    });
                break;
            }
        }
    }

    // MARK: - Alimentation

    private void PowerAction(JsonElement json)
    {
        var type = json.TryGetProperty("actiontype", out var t) && t.TryGetInt32(out var v) ? v : 0;
        foreach (var node in NodesOf(json, "nodeids").Where(n => n.Online))
        {
            _state.SetOnline(node, false);
            // Redémarrage : la machine revient quelques secondes plus tard.
            if (type == 3) Later(TimeSpan.FromSeconds(8), () => _state.SetOnline(node, true));
        }
    }

    // MARK: - Jetons de connexion

    private async Task CreateLoginTokenAsync(JsonElement json)
    {
        var responseId = Str(json, "responseid");
        if (_usedLoginToken)
        {
            await SendAsync(new { action = "createLoginToken", responseid = responseId, result = "Access denied" });
            return;
        }

        var tokenUser = "~t:" + DemoState.RandomToken(12);
        var tokenPass = DemoState.RandomToken(18);
        var name = Str(json, "name") ?? "Mesh Control";
        var created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _state.LoginTokens[tokenUser] = (tokenPass, name, created, _user);
        await SendAsync(new
        {
            action = "createLoginToken",
            name,
            tokenUser,
            tokenPass,
            created,
            expire = 0,
        });
    }

    // MARK: - Partages

    private async Task CreateShareAsync(JsonElement json)
    {
        var node = _state.FindNode(Str(json, "nodeid"));
        var responseId = Str(json, "responseid");
        if (node is null)
        {
            await SendAsync(new { action = "createDeviceShareLink", responseid = responseId, result = "Invalid node id" });
            return;
        }

        long Long(string key) => json.TryGetProperty(key, out var e) && e.TryGetInt64(out var l) ? l : 0;
        var start = Long("start");
        if (start == 0) start = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var expire = start + Math.Max(1, Long("expire")) * 60;

        var publicId = DemoState.RandomToken(12);
        var share = new DemoShare(
            publicId, node.Id, Str(json, "guestname") ?? _state.Data.DefaultGuestName,
            (int)Long("p"), start, expire,
            json.TryGetProperty("viewOnly", out var vo) && vo.ValueKind == JsonValueKind.True,
            $"https://{DemoData.ServerName}/sharing?c={DemoState.RandomToken(36)}");
        _state.Shares[publicId] = share;

        await SendAsync(new
        {
            action = "createDeviceShareLink",
            responseid = responseId,
            nodeid = node.Id,
            publicid = publicId,
            url = share.Url,
            expire = share.ExpireSeconds,
        });
    }

    private IEnumerable<object> SharesOf(string? nodeId)
        => _state.Shares.Values
            .Where(s => s.NodeId == nodeId)
            .OrderBy(s => s.StartSeconds)
            .Select(s => new
            {
                publicid = s.PublicId,
                url = s.Url,
                guestName = s.GuestName,
                p = s.Protocols,
                startTime = s.StartSeconds,
                expireTime = s.ExpireSeconds,
                viewOnly = s.ViewOnly,
            });

    // MARK: - Utilitaires

    private IEnumerable<DemoNode> NodesOf(JsonElement json, string key)
    {
        if (!json.TryGetProperty(key, out var ids) || ids.ValueKind != JsonValueKind.Array) yield break;
        foreach (var id in ids.EnumerateArray())
            if (_state.FindNode(id.GetString()) is { } node) yield return node;
    }

    private static void Later(TimeSpan delay, Action action)
        => _ = Task.Delay(delay).ContinueWith(_ => action(), TaskScheduler.Default);

    private static string? Str(JsonElement o, string key)
        => o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
