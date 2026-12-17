using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MeshControl.Core;

namespace MeshControl.Mac;

/// <summary>
/// Liste des tunnels ouverts, toutes machines confondues (portage de
/// UI/TunnelsWindow.xaml.cs). Une seule fenêtre à la fois : elle s'ouvre après
/// chaque nouveau tunnel, depuis la pastille de l'en-tête et depuis la barre
/// des menus.
/// </summary>
public partial class TunnelsWindow : ChromeWindow
{
    private static TunnelsWindow? _shared;

    private readonly ObservableCollection<TunnelRow> _rows = [];
    private readonly DispatcherTimer _timer;

    public TunnelsWindow()
    {
        InitializeComponent();
        TunnelList.ItemsSource = _rows;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => { foreach (var row in _rows) row.Refresh(); };

        TunnelManager.Shared.Changed += OnTunnelsChanged;
        TunnelManager.Shared.ConsoleRestored += OnConsoleRestored;
        Opened += (_, _) => { Rebuild(); _timer.Start(); };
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
            if (owner is { IsVisible: true }) _shared.Show(owner);
            else
            {
                _shared.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                _shared.Show();
            }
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
    public static async Task<string?> LaunchAsync(PortTunnel tunnel, TopLevel? clipboardOwner)
    {
        try
        {
            // « open » attend la réponse du système : hors du thread de l'interface.
            await Task.Run(() => TunnelLauncher.Launch(tunnel));
            return null;
        }
        catch (Exception ex)
        {
            Log.Warning($"Tunnel {tunnel.LocalAddress} : lancement impossible ({ex.Message})");
            await TryCopyAsync(clipboardOwner, tunnel.LocalAddress);
            var reason = ex is MeshException ? ex.Message : Strings.Tunnel_NoProgram;
            return string.Format(Strings.Tunnel_LaunchFailedCopied, reason, tunnel.LocalAddress);
        }
    }

    private void OnTunnelsChanged() => Dispatcher.UIThread.Post(Rebuild);

    /// <summary>Résultat du retour de session à l'écran après RDP.</summary>
    private void OnConsoleRestored(PortTunnel tunnel, string message) => Dispatcher.UIThread.Post(() => ShowNotice(message));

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

        EmptyText.IsVisible = _rows.Count == 0;
        CloseAllButton.IsEnabled = _rows.Count > 0;
    }

    private void ShowNotice(string? notice)
    {
        NoticeText.Text = notice ?? "";
        NoticeBorder.IsVisible = !string.IsNullOrEmpty(notice);
    }

    private static TunnelRow? RowOf(object? sender) => (sender as Control)?.DataContext as TunnelRow;

    private async void Launch_Click(object? sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) ShowNotice(await LaunchAsync(row.Tunnel, this));
    }

    private async void Copy_Click(object? sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        if (await TryCopyAsync(this, row.Tunnel.LocalAddress))
            ShowNotice(string.Format(Strings.Tunnel_AddressCopied, row.Tunnel.LocalAddress));
    }

    private async void Restore_Click(object? sender, RoutedEventArgs e)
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

    private void CloseTunnel_Click(object? sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) TunnelManager.Shared.Close(row.Tunnel);
    }

    private void CloseAll_Click(object? sender, RoutedEventArgs e)
        => TunnelManager.Shared.CloseAllAsync().Forget();

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private static async Task<bool> TryCopyAsync(TopLevel? owner, string text)
    {
        if (owner?.Clipboard is not { } clipboard) return false;
        try
        {
            await clipboard.SetTextAsync(text);
            return true;
        }
        catch
        {
            return false;   // presse-papiers occupé par une autre application
        }
    }
}
