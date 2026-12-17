using System.ComponentModel;

namespace MeshControl.Core;

/// <summary>
/// Ligne de la liste des tunnels, commune aux deux interfaces. Les compteurs
/// du tunnel changent à chaque paquet : la fenêtre appelle
/// <see cref="Refresh"/> au rythme de son minuteur plutôt que d'être
/// prévenue à chaque fois.
/// </summary>
public sealed class TunnelRow : INotifyPropertyChanged
{
    public TunnelRow(PortTunnel tunnel)
    {
        Tunnel = tunnel;
        Refresh();
    }

    public PortTunnel Tunnel { get; }

    public string Title => $"{Tunnel.KindLabel} · {Tunnel.NodeName}";

    /// <summary>« 127.0.0.1:41234 → 192.168.1.20:80 ».</summary>
    public string Route => $"{Tunnel.LocalAddress} → {Tunnel.TargetLabel}";

    public bool CanLaunch => TunnelLauncher.CanLaunch(Tunnel.Kind);
    public bool CanRestoreConsole => Tunnel.RestoreConsole;

    public string Status { get; private set; } = "";
    public string Traffic { get; private set; } = "";
    public string? Error { get; private set; }
    public bool HasError => Error is not null;

    /// <summary>Tunnel mémorisé pour sa machine (étoile du panneau).</summary>
    public bool IsSaved { get; private set; }
    public string SaveGlyph => IsSaved ? "★" : "☆";
    public string SaveTip => IsSaved ? Strings.Tunnel_ForgetTip : Strings.Tunnel_RememberTip;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Relit les compteurs du tunnel. À appeler sur le thread de l'interface.</summary>
    public void Refresh()
    {
        var active = Tunnel.ActiveConnections;
        var status = active == 0
            ? Strings.Tunnel_StatusWaiting
            : string.Format(active == 1 ? Strings.Tunnel_StatusConnections_One : Strings.Tunnel_StatusConnections_Other,
                            active);
        var traffic = Tunnel.TotalConnections == 0
            ? ""
            : string.Format(Strings.Tunnel_Traffic, FormatBytes(Tunnel.BytesSent), FormatBytes(Tunnel.BytesReceived));
        var error = Tunnel.LastError;

        var saved = SavedTunnelStore.IsSaved(Tunnel);
        if (saved != IsSaved)
        {
            IsSaved = saved;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSaved)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SaveGlyph)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SaveTip)));
        }

        Set(ref _status, status, nameof(Status), v => Status = v);
        Set(ref _traffic, traffic, nameof(Traffic), v => Traffic = v);
        if (error != Error)
        {
            Error = error;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasError)));
        }
    }

    private string _status = "";
    private string _traffic = "";

    private void Set(ref string field, string value, string name, Action<string> assign)
    {
        if (field == value) return;
        field = value;
        assign(value);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>Taille lisible, comme dans la fenêtre des fichiers.</summary>
    public static string FormatBytes(long bytes)
    {
        if (bytes < 0) return "";
        string[] units = [Strings.Files_UnitBytes, Strings.Files_UnitKilobytes, Strings.Files_UnitMegabytes,
                          Strings.Files_UnitGigabytes, Strings.Files_UnitTerabytes];
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return unit == 0
            ? $"{bytes} {units[0]}"
            : $"{value.ToString(value < 10 ? "0.0" : "0")} {units[unit]}";
    }
}
