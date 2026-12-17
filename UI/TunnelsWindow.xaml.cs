using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Liste des tunnels ouverts, toutes machines confondues. Une seule fenêtre à
/// la fois : elle s'ouvre après chaque nouveau tunnel, depuis la pastille de
/// l'en-tête et depuis la zone de notification.
/// </summary>
public partial class TunnelsWindow : ChromeWindow
{
    private static TunnelsWindow? _shared;

    private readonly ObservableCollection<TunnelRow> _rows = [];
    private readonly DispatcherTimer _timer;

    private TunnelsWindow()
    {
        InitializeComponent();
        TunnelList.ItemsSource = _rows;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => { foreach (var row in _rows) row.Refresh(); };

        TunnelManager.Shared.Changed += OnTunnelsChanged;
        TunnelManager.Shared.ConsoleRestored += OnConsoleRestored;
        Loaded += (_, _) => { Rebuild(); _timer.Start(); };
        Closed += (_, _) =>
        {
            _timer.Stop();
            TunnelManager.Shared.Changed -= OnTunnelsChanged;
            TunnelManager.Shared.ConsoleRestored -= OnConsoleRestored;
            if (ReferenceEquals(_shared, this)) _shared = null;
        };
    }

    /// <summary>Montre la liste (la crée au besoin), avec un message facultatif.</summary>
    public static void ShowShared(Window? owner, string? notice = null)
    {
        if (_shared is null)
        {
            _shared = new TunnelsWindow();
            if (owner is { IsVisible: true }) _shared.Owner = owner;
            else _shared.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            _shared.Show();
        }
        else
        {
            if (_shared.WindowState == WindowState.Minimized) _shared.WindowState = WindowState.Normal;
            _shared.Activate();
        }
        _shared.ShowNotice(notice);
    }

    /// <summary>
    /// Lance le programme du tunnel. Si aucun programme ne convient, l'adresse
    /// est copiée et le message à afficher est renvoyé.
    /// </summary>
    public static string? Launch(PortTunnel tunnel)
    {
        try
        {
            TunnelLauncher.Launch(tunnel);
            return null;
        }
        catch (Exception ex)
        {
            Log.Warning($"Tunnel {tunnel.LocalAddress} : lancement impossible ({ex.Message})");
            TryCopy(tunnel.LocalAddress);
            var reason = ex is MeshException ? ex.Message : Strings.Tunnel_NoProgram;
            return string.Format(Strings.Tunnel_LaunchFailedCopied, reason, tunnel.LocalAddress);
        }
    }

    private void OnTunnelsChanged() => Dispatcher.BeginInvoke(Rebuild);

    /// <summary>Résultat du retour de session à l'écran après RDP.</summary>
    private void OnConsoleRestored(PortTunnel tunnel, string message) => Dispatcher.BeginInvoke(() => ShowNotice(message));

    /// <summary>Aligne les lignes sur la liste des tunnels, sans recréer celles qui restent.</summary>
    private void Rebuild()
    {
        var tunnels = TunnelManager.Shared.Tunnels;
        for (int i = _rows.Count - 1; i >= 0; i--)
        {
            if (!tunnels.Contains(_rows[i].Tunnel)) _rows.RemoveAt(i);
        }
        foreach (var tunnel in tunnels)
        {
            if (_rows.All(r => r.Tunnel != tunnel)) _rows.Add(new TunnelRow(tunnel));
        }
        foreach (var row in _rows) row.Refresh();

        EmptyText.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        CloseAllButton.IsEnabled = _rows.Count > 0;
    }

    private void ShowNotice(string? notice)
    {
        NoticeText.Text = notice ?? "";
        NoticeBorder.Visibility = string.IsNullOrEmpty(notice) ? Visibility.Collapsed : Visibility.Visible;
    }

    private static TunnelRow? RowOf(object sender) => (sender as FrameworkElement)?.Tag as TunnelRow;

    private void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) ShowNotice(Launch(row.Tunnel));
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        if (TryCopy(row.Tunnel.LocalAddress))
            ShowNotice(string.Format(Strings.Tunnel_AddressCopied, row.Tunnel.LocalAddress));
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        try
        {
            ShowNotice(string.Format(Strings.Tunnel_RestoreSending, row.Tunnel.NodeName));
            var result = await TunnelManager.Shared.RestoreConsoleNowAsync(row.Tunnel);
            ShowNotice(result.Message(row.Tunnel.NodeName));
        }
        catch (Exception ex)
        {
            ShowNotice(ex.Message);
        }
    }

    private void CloseTunnel_Click(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) TunnelManager.Shared.Close(row.Tunnel);
    }

    private void CloseAll_Click(object sender, RoutedEventArgs e)
        => TunnelManager.Shared.CloseAllAsync().Forget();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private static bool TryCopy(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch
        {
            return false;   // presse-papiers occupé par une autre application
        }
    }
}
