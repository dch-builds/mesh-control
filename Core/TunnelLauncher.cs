using System.Diagnostics;
using System.IO;
using System.Text;

namespace MeshControl.Core;

/// <summary>
/// Lance sur ce poste le programme qui va avec un tunnel : client RDP,
/// navigateur, client SSH, visualiseur VNC. Même code pour Windows et macOS,
/// seuls les programmes appelés diffèrent :
/// - RDP : un fichier .rdp, ouvert par « Connexion Bureau à distance » sous
///   Windows et par « Windows App » de Microsoft sous macOS ;
/// - SSH : ssh dans une console (Windows) ou dans Terminal (macOS) ;
/// - VNC : une adresse vnc://, que macOS ouvre avec Partage d'écran.
/// </summary>
public static class TunnelLauncher
{
    /// <summary>Le préréglage lance-t-il un programme ?</summary>
    public static bool CanLaunch(TunnelKind kind) => kind != TunnelKind.Custom;

    /// <summary>
    /// Lance le programme. Lève une exception si le système n'en a pas pour ce
    /// type d'adresse (pas de visualiseur VNC sous Windows, par exemple).
    /// </summary>
    public static void Launch(PortTunnel tunnel)
    {
        switch (tunnel.Kind)
        {
            case TunnelKind.Rdp:
                OpenWithSystem(WriteRdpFile(tunnel));
                break;
            case TunnelKind.Http:
                OpenWithSystem($"http://{tunnel.LocalAddress}/");
                break;
            case TunnelKind.Https:
                OpenWithSystem($"https://{tunnel.LocalAddress}/");
                break;
            case TunnelKind.Vnc:
                OpenWithSystem($"vnc://{tunnel.LocalAddress}");
                break;
            case TunnelKind.Ssh:
                LaunchSsh(tunnel, tunnel.SshUser);
                break;
        }
    }

    /// <summary>Identifiant SSH acceptable : rien qui puisse sortir de la ligne de commande.</summary>
    public static bool IsValidSshUser(string? user)
        => string.IsNullOrEmpty(user)
           || user.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-' or '@' or '\\' or '$');

    /// <summary>
    /// Fichier .rdp nommé d'après la machine : le client RDP en reprend le nom
    /// dans son titre, plus parlant que « 127.0.0.1:41234 ».
    /// </summary>
    private static string WriteRdpFile(PortTunnel tunnel)
    {
        var folder = Path.Combine(Path.GetTempPath(), "Mesh Control");
        Directory.CreateDirectory(folder);

        var name = new string(tunnel.NodeName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)
                                              .ToArray()).Trim();
        if (name.Length == 0) name = "RDP";
        var path = Path.Combine(folder, name + ".rdp");

        // Pas de « prompt for credentials » : le client reprend les identifiants
        // mémorisés pour cette adresse, propre à la machine (voir LocalHost).
        var content = new StringBuilder()
            .AppendLine($"full address:s:{tunnel.LocalAddress}")
            .AppendLine("administrative session:i:0");
        // Première connexion à cette adresse : on pré-remplit le dernier compte
        // utilisé pour un tunnel, au lieu d'une demande vide.
        var user = OperatingSystem.IsWindows() ? RdpCredentials.SuggestedUser(tunnel.LocalHost) : null;
        if (user is not null && !user.Any(char.IsControl)) content.AppendLine($"username:s:{user}");
        File.WriteAllText(path, content.ToString(), Encoding.UTF8);
        return path;
    }

    private static void LaunchSsh(PortTunnel tunnel, string? sshUser)
    {
        if (!IsValidSshUser(sshUser)) throw new MeshException(Strings.Tunnel_SshUserInvalid);

        // L'empreinte de la machine est rangée sous un alias propre à la cible :
        // le même port local peut mener à une autre machine plus tard, et ssh
        // crierait alors à l'usurpation.
        var alias = $"meshcontrol-{PortTunnel.SuggestedLocalPort(tunnel.NodeId, tunnel.TargetAddress, tunnel.RemotePort)}";
        var target = string.IsNullOrEmpty(sshUser) ? tunnel.LocalHost : $"{sshUser}@{tunnel.LocalHost}";
        var arguments = $"-p {tunnel.LocalPort} -o HostKeyAlias={alias} {target}";

        if (OperatingSystem.IsMacOS())
        {
            var script = $"tell application \"Terminal\" to do script \"ssh {arguments}\"";
            Process.Start(new ProcessStartInfo("osascript")
            {
                ArgumentList = { "-e", script, "-e", "tell application \"Terminal\" to activate" },
                UseShellExecute = false,
            });
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            // Une console à part, qui reste ouverte si la connexion échoue.
            Process.Start(new ProcessStartInfo("cmd.exe", $"/k ssh {arguments}") { UseShellExecute = true });
            return;
        }

        Process.Start(new ProcessStartInfo("x-terminal-emulator", $"-e ssh {arguments}") { UseShellExecute = false });
    }

    /// <summary>Ouvre une adresse ou un fichier avec le programme associé par le système.</summary>
    private static void OpenWithSystem(string target)
    {
        if (OperatingSystem.IsMacOS())
        {
            using var open = Process.Start(new ProcessStartInfo("open") { ArgumentList = { target } })
                             ?? throw new MeshException(Strings.Tunnel_NoProgram);
            if (open.WaitForExit(5000) && open.ExitCode != 0) throw new MeshException(Strings.Tunnel_NoProgram);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new MeshException(Strings.Tunnel_NoProgram);
        }
    }
}
