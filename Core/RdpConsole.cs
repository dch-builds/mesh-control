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
/// </summary>
public static class RdpConsole
{
    /// <summary>Type de script « PowerShell » de l'action runcommands.</summary>
    private const int PowerShellScript = 2;

    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(45);

    /// <summary>Rend la session à l'écran de la machine et dit ce qu'il en est.</summary>
    public static async Task<RdpRestoreResult> RestoreAsync(MeshServerConnection connection, string nodeId)
    {
        Log.Info($"RDP : retour de la session à l'écran de {nodeId}");
        var output = await connection.RunCommandsWithReplyAsync(nodeId, PowerShellScript, RestoreScript, ReplyTimeout)
                                     .ConfigureAwait(false);
        var result = Parse(output);
        Log.Info($"RDP : retour de session sur {nodeId} → {result.Outcome}"
                 + (output is null ? "" : $" ({Excerpt(output)})"));
        return result;
    }

    internal static RdpRestoreResult Parse(string? output)
    {
        if (output is null) return new(RdpRestoreOutcome.NoReply);
        var match = Regex.Match(output, @"MC-RDP:(\w+)(?::(\d+))?(?::(-?\d+))?");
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

    private static string Excerpt(string output)
    {
        var line = string.Join(" ", output.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                                          .Where(l => !l.StartsWith("PS ", StringComparison.Ordinal)));
        return line.Length > 300 ? line[..300] + "…" : line;
    }

    /// <summary>
    /// Script sur une seule ligne : l'agent le passe à « powershell -command - »
    /// par l'entrée standard, où un bloc sur plusieurs lignes ne s'exécute pas
    /// d'un seul tenant. Il écrit une ligne « MC-RDP:… » lue par <see cref="Parse"/> ;
    /// le repère est assemblé par morceaux pour ne jamais figurer dans le texte du
    /// script, au cas où l'agent le renverrait avec la sortie.
    /// </summary>
    internal const string RestoreScript =
        "$ErrorActionPreference='SilentlyContinue'; $m='MC'+'-RDP:'; "
        + "$console=-1; try { Add-Type -Namespace MeshControl -Name Wts -MemberDefinition '[DllImport(\"kernel32.dll\")] public static extern uint WTSGetActiveConsoleSessionId();'; $console=[long][MeshControl.Wts]::WTSGetActiveConsoleSessionId() } catch {}; "
        + "$ids=@(Get-Process -Name explorer,sihost | ForEach-Object { $_.SessionId } | Sort-Object -Unique | Where-Object { $_ -ne 0 -and $_ -ne $console }); "
        + "if ($ids.Count -eq 0) { $m+'NONE' } elseif ($ids.Count -gt 1) { $m+'MANY:' + ($ids -join ',') } "
        + "else { $tscon=Join-Path $env:SystemRoot 'Sysnative\\tscon.exe'; if (-not (Test-Path $tscon)) { $tscon=Join-Path $env:SystemRoot 'System32\\tscon.exe' }; "
        + "$out = & $tscon $ids[0] /dest:console 2>&1; if ($LASTEXITCODE -eq 0) { $m+'OK:' + $ids[0] } else { $m+'FAIL:' + $ids[0] + ':' + $LASTEXITCODE; $out } }";
}
