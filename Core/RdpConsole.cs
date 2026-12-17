using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MeshControl.Core;

/// <summary>Issue d'un retour de session à l'écran de la machine.</summary>
public enum RdpRestoreOutcome
{
    /// <summary>tscon a rendu la session à l'écran.</summary>
    Restored,
    /// <summary>Aucune session à rendre : elle y est déjà, ou personne n'est connecté.</summary>
    NothingToRestore,
    /// <summary>Plusieurs sessions ouvertes : on ne choisit pas à la place de l'utilisateur.</summary>
    SeveralSessions,
    /// <summary>tscon a échoué.</summary>
    Failed,
    /// <summary>La machine n'a pas répondu à temps (la commande est peut-être passée).</summary>
    NoReply,
}

public sealed record RdpRestoreResult(RdpRestoreOutcome Outcome, int? SessionId = null, int? ExitCode = null)
{
    /// <summary>Message à montrer, pour la machine nommée.</summary>
    public string Message(string nodeName) => Outcome switch
    {
        RdpRestoreOutcome.Restored => string.Format(Strings.Tunnel_RestoreDone, nodeName, SessionId),
        RdpRestoreOutcome.NothingToRestore => string.Format(Strings.Tunnel_RestoreNothing, nodeName),
        RdpRestoreOutcome.SeveralSessions => string.Format(Strings.Tunnel_RestoreSeveral, nodeName),
        RdpRestoreOutcome.Failed => string.Format(Strings.Tunnel_RestoreFailed, nodeName, ExitCode),
        _ => string.Format(Strings.Tunnel_RestoreSent, nodeName),
    };
}

/// <summary>
/// Rend la session Windows à l'écran de la machine quand une connexion RDP
/// passée par un tunnel se termine.
///
/// Sur un Windows de poste de travail, ouvrir une session RDP retire la session
/// à l'écran physique, et en quittant RDP elle reste « déconnectée » : l'écran
/// montre la page de connexion. On fait donc ce que ferait à la main
/// « tscon &lt;session&gt; /dest:console », avec les droits de l'agent (SYSTEM),
/// qui n'a pas besoin du mot de passe. La session revient à l'écran
/// déverrouillée : c'est voulu (écrans d'affichage, postes en libre service).
///
/// La session est celle de l'utilisateur ouvert (explorer ou sihost) qui n'est
/// pas déjà à l'écran. S'il y en a plusieurs, on ne choisit pas.
///
/// Le script passe par un terminal d'administration de l'agent (relais p=1,
/// cmd en SYSTEM), comme le terminal de l'application. La fonction « Exécuter
/// des commandes » du serveur n'est qu'un repli : l'agent n'y exécute qu'une
/// commande à la fois, sans délai d'expiration, si bien qu'une commande
/// bloquée (la nôtre d'une version précédente, ou celle d'un autre) la rend
/// muette jusqu'au redémarrage de l'agent. Le script libère au passage l'agent
/// de ces commandes bloquées depuis plus de 10 minutes.
/// </summary>
public static class RdpConsole
{
    /// <summary>Type de script « PowerShell » de l'action runcommands.</summary>
    internal const int PowerShellScript = 2;

    private static readonly TimeSpan ShellTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(45);

    /// <summary>Rend la session à l'écran de la machine et dit ce qu'il en est.</summary>
    public static async Task<RdpRestoreResult> RestoreAsync(MeshServerConnection connection, string nodeId)
    {
        Log.Info($"RDP : retour de la session à l'écran de {nodeId}");

        string? output = null;
        try
        {
            output = await RunInAgentShellAsync(connection, nodeId, RestoreScript, HasResult, ShellTimeout).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Warning($"RDP : terminal de l'agent indisponible ({ex.Message}), repli sur l'exécution de commandes");
        }

        var result = Parse(output);
        if (result.Outcome == RdpRestoreOutcome.NoReply)
        {
            if (output is not null) Log.Info($"RDP : pas de résultat par le terminal ({Excerpt(output)})");
            output = await connection.RunCommandsWithReplyAsync(nodeId, PowerShellScript, RestoreScript, ReplyTimeout)
                                     .ConfigureAwait(false);
            result = Parse(output);
        }

        if (output is not null && Regex.Match(output, @"MC-RDP:FREED:(\d+)") is { Success: true } freed)
            Log.Info($"RDP : {freed.Groups[1].Value} commande(s) bloquée(s) arrêtée(s) sur {nodeId}");
        Log.Info($"RDP : retour de session sur {nodeId} → {result.Outcome}"
                 + (output is null ? "" : $" ({Excerpt(output)})"));
        return result;
    }

    /// <summary>
    /// Exécute le script dans un terminal d'administration de l'agent et renvoie
    /// la sortie dès qu'un résultat y figure (ou à la fermeture du terminal).
    /// Null si rien n'est arrivé à temps. Sert aussi à <see cref="RdpSetup"/>.
    /// </summary>
    internal static async Task<string?> RunInAgentShellAsync(MeshServerConnection connection, string nodeId,
                                                            string script, Func<string, bool> hasResult,
                                                            TimeSpan timeout)
    {
        using var expiry = new CancellationTokenSource(timeout);
        using var socket = await connection.OpenTunnelAsync(nodeId, RelayProtocol.Terminal).ConfigureAwait(false);
        var sendGate = new SemaphoreSlim(1, 1);
        async Task SendAsync(Func<Task> send)
        {
            await sendGate.WaitAsync(expiry.Token).ConfigureAwait(false);
            try { await send().ConfigureAwait(false); }
            finally { sendGate.Release(); }
        }

        // Terminal large : la sortie ne se replie pas au milieu d'une ligne.
        var size = JsonSerializer.Serialize(new { ctrlChannel = "102938", type = "termsize", cols = 250, rows = 50 });
        await SendAsync(() => socket.SendAsync(size, expiry.Token)).ConfigureAwait(false);

        var output = new StringBuilder();
        var decoder = Encoding.UTF8.GetDecoder();
        var firstOutput = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var receiving = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    var message = await socket.ReceiveAsync(expiry.Token).ConfigureAwait(false);
                    string text = message switch
                    {
                        WsMessage.Text(var t) => t,
                        WsMessage.Binary(var b) => Decode(decoder, b),
                        _ => "",
                    };
                    if (text.Length == 0) continue;
                    if (text[0] == '{' && text.Contains("ctrlChannel"))
                    {
                        if (text.Contains("\"ping\""))
                        {
                            var pong = JsonSerializer.Serialize(new { ctrlChannel = "102938", type = "pong" });
                            await SendAsync(() => socket.SendAsync(pong, expiry.Token)).ConfigureAwait(false);
                        }
                        else if (text.Contains("\"console\""))
                        {
                            // Accord demandé à l'utilisateur de la machine, refus… : noté.
                            Log.Info($"RDP : message du terminal de l'agent {text}");
                        }
                        continue;
                    }
                    lock (output) output.Append(text);
                    firstOutput.TrySetResult();
                    if (hasResult(CleanOutput(Snapshot(output)))) return;
                }
            }
            catch
            {
                // Terminal fermé (exit) ou délai dépassé : la sortie reçue fait foi.
            }
        });

        // L'invite de commandes s'affiche d'abord ; on n'attend pas plus de 3 s.
        await Task.WhenAny(firstOutput.Task, Task.Delay(TimeSpan.FromSeconds(3), expiry.Token)).ConfigureAwait(false);

        // Script encodé : ni guillemets à protéger pour cmd, ni repère « MC-RDP »
        // lisible dans l'écho de la ligne tapée.
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        var line = $"powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}\r\nexit\r\n";
        await SendAsync(() => socket.SendAsync(Encoding.UTF8.GetBytes(line), expiry.Token)).ConfigureAwait(false);

        await receiving.ConfigureAwait(false);
        socket.Close();
        var cleaned = CleanOutput(Snapshot(output));
        return hasResult(cleaned) ? cleaned : (cleaned.Length > 0 ? cleaned : null);
    }

    private static string Snapshot(StringBuilder output)
    {
        lock (output) return output.ToString();
    }

    private static string Decode(Decoder decoder, byte[] bytes)
    {
        var chars = new char[decoder.GetCharCount(bytes, 0, bytes.Length, flush: false)];
        var count = decoder.GetChars(bytes, 0, bytes.Length, chars, 0, flush: false);
        return new string(chars, 0, count);
    }

    /// <summary>Sortie de terminal sans séquences d'échappement (couleurs, curseur).</summary>
    internal static string CleanOutput(string text)
        => Regex.Replace(text, @"\x1B\[[0-?]*[ -/]*[@-~]|\x1B\][^\x07\x1B]*(?:\x07|\x1B\\)|\x1B[@-Z\\-_]", "");

    private const string ResultPattern = @"MC-RDP:(OK|NONE|MANY|FAIL)(?::(\d+))?(?::(-?\d+))?";

    private static bool HasResult(string text) => Regex.IsMatch(text, ResultPattern);

    internal static RdpRestoreResult Parse(string? output)
    {
        if (output is null) return new(RdpRestoreOutcome.NoReply);
        var match = Regex.Match(CleanOutput(output), ResultPattern);
        if (!match.Success) return new(RdpRestoreOutcome.NoReply);
        int? Number(int group) => match.Groups[group].Success ? int.Parse(match.Groups[group].Value) : null;
        return match.Groups[1].Value switch
        {
            "OK" => new(RdpRestoreOutcome.Restored, Number(2)),
            "NONE" => new(RdpRestoreOutcome.NothingToRestore),
            "MANY" => new(RdpRestoreOutcome.SeveralSessions),
            "FAIL" => new(RdpRestoreOutcome.Failed, Number(2), Number(3)),
            _ => new(RdpRestoreOutcome.NoReply),
        };
    }

    internal static string Excerpt(string output)
    {
        var line = string.Join(" ", output.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                                          .Where(l => !l.StartsWith("PS ", StringComparison.Ordinal)
                                                      && !l.Contains("-EncodedCommand", StringComparison.Ordinal)));
        return line.Length > 300 ? line[..300] + "…" : line;
    }

    /// <summary>
    /// Script sur une seule ligne : la fonction « Exécuter des commandes » le
    /// passe à « powershell -command - » par l'entrée standard, où un bloc sur
    /// plusieurs lignes ne s'exécute pas d'un seul tenant. Il écrit une ligne
    /// « MC-RDP:… » lue par <see cref="Parse"/> ; le repère est assemblé par
    /// morceaux pour ne jamais figurer dans le texte du script.
    ///
    /// Il arrête d'abord les commandes de l'agent restées bloquées plus de
    /// 10 minutes : des PowerShell lancés par l'agent lui-même avec
    /// « -command - » (lecture sur l'entrée standard). Ceux de ce terminal ont
    /// cmd pour parent et ne sont pas concernés.
    /// </summary>
    internal const string RestoreScript =
        "$ErrorActionPreference='SilentlyContinue'; $ProgressPreference='SilentlyContinue'; $m='MC'+'-RDP:'; "
        + "$me=Get-CimInstance Win32_Process -Filter \"ProcessId=$PID\"; $parent=Get-CimInstance Win32_Process -Filter \"ProcessId=$($me.ParentProcessId)\"; "
        + "$freed=0; foreach ($agentPid in @($me.ParentProcessId, $parent.ParentProcessId)) { if ($agentPid) { "
        + "Get-CimInstance Win32_Process -Filter \"Name='powershell.exe' AND ParentProcessId=$agentPid\" | Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -match '-command\\s+-\\s*$' -and $_.CreationDate -lt (Get-Date).AddMinutes(-10) } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force; $freed++ } } }; "
        + "if ($freed) { $m+'FREED:' + $freed }; "
        + "$console=-1; try { Add-Type -Namespace MeshControl -Name Wts -MemberDefinition '[DllImport(\"kernel32.dll\")] public static extern uint WTSGetActiveConsoleSessionId();'; $console=[long][MeshControl.Wts]::WTSGetActiveConsoleSessionId() } catch {}; "
        + "$ids=@(Get-Process -Name explorer,sihost | ForEach-Object { $_.SessionId } | Sort-Object -Unique | Where-Object { $_ -ne 0 -and $_ -ne $console }); "
        + "if ($ids.Count -eq 0) { $m+'NONE' } elseif ($ids.Count -gt 1) { $m+'MANY:' + ($ids -join ',') } "
        + "else { $tscon=Join-Path $env:SystemRoot 'Sysnative\\tscon.exe'; if (-not (Test-Path $tscon)) { $tscon=Join-Path $env:SystemRoot 'System32\\tscon.exe' }; "
        + "$out = & $tscon $ids[0] /dest:console 2>&1; if ($LASTEXITCODE -eq 0) { $m+'OK:' + $ids[0] } else { $m+'FAIL:' + $ids[0] + ':' + $LASTEXITCODE; $out } }";
}
