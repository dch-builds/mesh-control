using System.Text.RegularExpressions;

namespace MeshControl.Core;

public enum RdpEnableOutcome
{
    /// <summary>Bureau à distance autorisé et service à l'écoute.</summary>
    Enabled,

    /// <summary>Il l'était déjà : la machine n'a pas répondu pour une autre raison.</summary>
    AlreadyEnabled,

    /// <summary>Windows Famille : pas de serveur Bureau à distance.</summary>
    HomeEdition,

    Failed,
    NoReply,
}

public sealed record RdpEnableResult(RdpEnableOutcome Outcome, int Port = 3389)
{
    /// <summary>Message à montrer, pour la machine nommée.</summary>
    public string Message(string nodeName) => Outcome switch
    {
        RdpEnableOutcome.Enabled when Port != 3389 => string.Format(Strings.Rdp_EnabledOtherPort, nodeName, Port),
        RdpEnableOutcome.Enabled => string.Format(Strings.Rdp_Enabled, nodeName),
        RdpEnableOutcome.AlreadyEnabled => string.Format(Strings.Rdp_AlreadyEnabled, nodeName, Port),
        RdpEnableOutcome.HomeEdition => string.Format(Strings.Rdp_HomeEdition, nodeName),
        RdpEnableOutcome.Failed => string.Format(Strings.Rdp_EnableFailed, nodeName),
        _ => string.Format(Strings.Rdp_EnableNoReply, nodeName),
    };
}

/// <summary>
/// Active le bureau à distance sur une machine Windows : connexions
/// autorisées, service démarré. Le pare-feu n'est pas touché : l'agent se
/// raccorde au port depuis la machine elle-même, la machine n'a pas à
/// s'ouvrir à son réseau. Même chemin que <see cref="RdpConsole"/> : terminal
/// d'administration de l'agent, « Exécuter des commandes » en repli.
/// </summary>
public static class RdpSetup
{
    private static readonly TimeSpan ShellTimeout = TimeSpan.FromSeconds(40);
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(50);

    private const string ResultPattern = @"MC-RDPON:(OK|ALREADY|HOME|FAIL)(?::(\d+))?";

    private static bool HasResult(string text) => Regex.IsMatch(text, ResultPattern);

    public static async Task<RdpEnableResult> EnableAsync(MeshServerConnection connection, string nodeId)
    {
        Log.Info($"RDP : activation du bureau à distance sur {nodeId}");

        string? output = null;
        try
        {
            output = await RdpConsole.RunInAgentShellAsync(connection, nodeId, EnableScript, HasResult, ShellTimeout)
                                     .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Warning($"RDP : terminal de l'agent indisponible ({ex.Message}), repli sur l'exécution de commandes");
        }

        var result = Parse(output);
        if (result.Outcome == RdpEnableOutcome.NoReply)
        {
            output = await connection.RunCommandsWithReplyAsync(nodeId, RdpConsole.PowerShellScript, EnableScript, ReplyTimeout)
                                     .ConfigureAwait(false);
            result = Parse(output);
        }

        Log.Info($"RDP : activation sur {nodeId} → {result.Outcome}"
                 + (output is null ? "" : $" ({RdpConsole.Excerpt(output)})"));
        return result;
    }

    internal static RdpEnableResult Parse(string? output)
    {
        if (output is null) return new(RdpEnableOutcome.NoReply);
        var match = Regex.Match(RdpConsole.CleanOutput(output), ResultPattern);
        if (!match.Success) return new(RdpEnableOutcome.NoReply);
        var port = match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : 3389;
        return match.Groups[1].Value switch
        {
            "OK" => new(RdpEnableOutcome.Enabled, port),
            "ALREADY" => new(RdpEnableOutcome.AlreadyEnabled, port),
            "HOME" => new(RdpEnableOutcome.HomeEdition),
            _ => new(RdpEnableOutcome.Failed),
        };
    }

    /// <summary>
    /// Script sur une seule ligne, comme celui de <see cref="RdpConsole"/>, et
    /// sans guillemet double. Écrit « MC-RDPON:… » (repère assemblé par
    /// morceaux) : OK ou ALREADY suivis du port d'écoute, HOME pour Windows
    /// Famille (références 98 à 101), FAIL si le service n'écoute toujours pas
    /// après 15 s.
    /// </summary>
    internal const string EnableScript =
        "$ErrorActionPreference='SilentlyContinue'; $ProgressPreference='SilentlyContinue'; $m='MC'+'-RDPON:'; "
        + "$ts='HKLM:\\System\\CurrentControlSet\\Control\\Terminal Server'; "
        + "$port=[int](Get-ItemProperty ($ts+'\\WinStations\\RDP-Tcp')).PortNumber; if (-not $port) { $port=3389 }; "
        + "$sku=[int](Get-CimInstance Win32_OperatingSystem).OperatingSystemSKU; "
        + "if (@(98,99,100,101) -contains $sku) { $m+'HOME' } "
        + "elseif (((Get-ItemProperty $ts).fDenyTSConnections -eq 0) -and (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue)) { $m+'ALREADY:'+$port } "
        + "else { Set-ItemProperty -Path $ts -Name fDenyTSConnections -Value 0 -Type DWord; "
        + "if ((Get-Service TermService).StartType -eq 'Disabled') { Set-Service TermService -StartupType Manual }; Start-Service TermService; "
        + "$ok=$false; for ($i=0; $i -lt 30 -and -not $ok; $i++) { if (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) { $ok=$true } else { Start-Sleep -Milliseconds 500 } }; "
        + "if ($ok) { $m+'OK:'+$port } else { $m+'FAIL' } }";
}
