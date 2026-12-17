using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Tunnels de ports dans la fenêtre principale : pastille de l'en-tête et
/// panneau déroulé dessous (pas de fenêtre à part), messages dans le bandeau
/// habituel.
/// </summary>
public partial class MainWindow
{
    private readonly ObservableCollection<TunnelRow> _tunnelRows = [];

    /// <summary>Compteurs des tunnels, relus chaque seconde tant que le panneau est ouvert.</summary>
    private readonly DispatcherTimer _tunnelsTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    private void SetupTunnels()
    {
        TunnelList.ItemsSource = _tunnelRows;
        _tunnelsTimer.Tick += (_, _) => { foreach (var row in _tunnelRows) row.Refresh(); };

        TunnelManager.Shared.Changed += () => Dispatcher.BeginInvoke(OnTunnelsChanged);
        TunnelManager.Shared.ConsoleRestored += (_, message, failed) => Dispatcher.BeginInvoke(() =>
        {
            // Un retour réussi ne vaut un message que si la fenêtre est là pour
            // le montrer ; un échec se signale même depuis la zone de notification.
            if (failed || IsVisible) ShowToast(message);
        });
        OnTunnelsChanged();
    }

    /// <summary>La pastille, le panneau et la zone de notification suivent les tunnels.</summary>
    private void OnTunnelsChanged()
    {
        var count = TunnelManager.Shared.Count;
        TunnelsPillButton.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
        TunnelsPillText.Text = string.Format(count == 1 ? Strings.Tunnel_Pill_One : Strings.Tunnel_Pill_Other, count);
        if (count == 0) TunnelsPopup.IsOpen = false;
        RebuildTunnelRows();
    }

    /// <summary>Aligne les lignes sur la liste des tunnels, sans recréer celles qui restent.</summary>
    private void RebuildTunnelRows()
    {
        var tunnels = TunnelManager.Shared.Tunnels;
        for (int i = _tunnelRows.Count - 1; i >= 0; i--)
        {
            if (!tunnels.Contains(_tunnelRows[i].Tunnel)) _tunnelRows.RemoveAt(i);
        }
        foreach (var tunnel in tunnels)
        {
            if (_tunnelRows.All(r => r.Tunnel != tunnel)) _tunnelRows.Add(new TunnelRow(tunnel));
        }
        foreach (var row in _tunnelRows) row.Refresh();
        TunnelsEmptyText.Visibility = _tunnelRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TunnelsCloseAllButton.IsEnabled = _tunnelRows.Count > 0;
    }

    private void TunnelsPill_Click(object sender, RoutedEventArgs e)
    {
        if (TunnelsPopup.IsOpen) TunnelsPopup.IsOpen = false;
        else OpenTunnelsPopup();
    }

    /// <summary>Montre le panneau des tunnels (zone de notification).</summary>
    private void ShowTunnelsPanel()
    {
        RestoreMainWindow();
        if (TunnelManager.Shared.Count > 0) OpenTunnelsPopup();
    }

    /// <summary>
    /// Panneau aligné sur le bord droit de la pastille, juste dessous. La
    /// marge de 12 autour du cadre laisse place à l'ombre.
    /// </summary>
    private void OpenTunnelsPopup()
    {
        var frame = (FrameworkElement)TunnelsPopup.Child;
        TunnelsPopup.HorizontalOffset = TunnelsPillButton.ActualWidth - frame.Width - frame.Margin.Left;
        TunnelsPopup.IsOpen = true;
    }

    private void TunnelsPopup_Opened(object? sender, EventArgs e)
    {
        RebuildTunnelRows();
        _tunnelsTimer.Start();
    }

    private void TunnelsPopup_Closed(object? sender, EventArgs e) => _tunnelsTimer.Stop();

    /// <summary>Boîte « Ouvrir un tunnel », puis un simple message : la pastille montre le reste.</summary>
    private void OpenTunnelDialog(MeshNode node)
    {
        if (_connection is null) return;
        var dialog = new TunnelWindow(_connection, node) { Owner = ActionOwner };
        dialog.ShowDialog();
        if (dialog.Result is not { } tunnel) return;

        string? failure = dialog.LaunchRequested ? LaunchTunnel(tunnel) : null;
        ShowToast(failure ?? string.Format(Strings.Tunnel_Opened, tunnel.NodeName, tunnel.LocalAddress));
    }

    /// <summary>
    /// Lance le programme du tunnel. Si aucun programme ne convient, l'adresse
    /// est copiée et le message à afficher est renvoyé.
    /// </summary>
    private static string? LaunchTunnel(PortTunnel tunnel)
    {
        try
        {
            TunnelLauncher.Launch(tunnel);
            return null;
        }
        catch (Exception ex)
        {
            Log.Warning($"Tunnel {tunnel.LocalAddress} : lancement impossible ({ex.Message})");
            TryCopyText(tunnel.LocalAddress);
            var reason = ex is MeshException ? ex.Message : Strings.Tunnel_NoProgram;
            return string.Format(Strings.Tunnel_LaunchFailedCopied, reason, tunnel.LocalAddress);
        }
    }

    private static TunnelRow? TunnelRowOf(object sender) => (sender as FrameworkElement)?.Tag as TunnelRow;

    private void TunnelLaunch_Click(object sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is not { } row) return;
        TunnelsPopup.IsOpen = false;
        if (LaunchTunnel(row.Tunnel) is { } failure) ShowToast(failure);
    }

    private void TunnelCopy_Click(object sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is not { } row) return;
        if (TryCopyText(row.Tunnel.LocalAddress))
            ShowToast(string.Format(Strings.Tunnel_AddressCopied, row.Tunnel.LocalAddress));
    }

    private async void TunnelRestore_Click(object sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is not { } row) return;
        ShowToast(string.Format(Strings.Tunnel_RestoreSending, row.Tunnel.NodeName));
        try
        {
            var result = await TunnelManager.Shared.RestoreConsoleNowAsync(row.Tunnel);
            ShowToast(result.Message(row.Tunnel.NodeName));
        }
        catch (Exception ex)
        {
            ShowToast(ex.Message);
        }
    }

    private void TunnelClose_Click(object sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is { } row) TunnelManager.Shared.Close(row.Tunnel);
    }

    private void TunnelsCloseAll_Click(object sender, RoutedEventArgs e)
    {
        TunnelsPopup.IsOpen = false;
        TunnelManager.Shared.CloseAllAsync().Forget();
    }

    private static bool TryCopyText(string text)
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
