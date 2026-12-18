using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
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
        TunnelManager.Shared.Unanswered += tunnel => Dispatcher.BeginInvoke(() => OnTunnelUnanswered(tunnel));

        SavedTunnelStore.Attach(() => _settings.SavedTunnels, _settings.Save);
        SavedTunnelStore.Changed += OnSavedTunnelsChanged;
        OnTunnelsChanged();
    }

    /// <summary>Étoiles du panneau et boutons RDP des lignes suivent les tunnels mémorisés.</summary>
    private void OnSavedTunnelsChanged()
    {
        foreach (var row in _tunnelRows) row.Refresh();
        // Lignes affichées, copies de la section Favoris comprises.
        foreach (var row in DeviceList.Items.OfType<DeviceRow>()) row.RefreshSavedRdp();
    }

    // MARK: - Tunnels mémorisés

    /// <summary>
    /// Entrée « Ouvrir un tunnel… » du menu de la machine. Avec des tunnels
    /// mémorisés, elle devient le sous-menu « Tunnels » : chacun d'eux, puis
    /// « Nouveau tunnel… ».
    /// </summary>
    private void UpdateTunnelMenu(MeshNode? node, bool reachable)
    {
        MenuTunnel.Items.Clear();
        var saved = node is null ? [] : SavedTunnelStore.For(node.Id);
        if (node is null || saved.Count == 0)
        {
            MenuTunnel.Header = Strings.Main_TunnelEllipsis;
            return;
        }

        MenuTunnel.Header = Strings.Main_TunnelsMenu;
        foreach (var tunnel in saved)
        {
            var item = new MenuItem { Header = tunnel.Label, IsEnabled = reachable };
            item.Click += (_, e) =>
            {
                e.Handled = true;      // pas de « Ouvrir un tunnel… » par remontée
                UseSavedTunnel(node, tunnel);
            };
            MenuTunnel.Items.Add(item);
        }
        MenuTunnel.Items.Add(new Separator());
        var add = new MenuItem { Header = Strings.Main_NewTunnelEllipsis, IsEnabled = reachable };
        add.Click += (_, e) =>
        {
            e.Handled = true;
            OpenTunnelDialog(node);
        };
        MenuTunnel.Items.Add(add);

        // « Oublier » : retire un tunnel mémorisé sans l'ouvrir, même hors ligne.
        var forget = new MenuItem { Header = Strings.Main_ForgetTunnelMenu };
        foreach (var tunnel in saved)
        {
            var item = new MenuItem { Header = tunnel.Label };
            item.Click += (_, e) =>
            {
                e.Handled = true;
                SavedTunnelStore.Forget(tunnel);
                ShowToast(string.Format(Strings.Tunnel_Forgotten, tunnel.Label, node.Name));
            };
            forget.Items.Add(item);
        }
        MenuTunnel.Items.Add(forget);
        MenuTunnel.IsEnabled = true;
    }

    /// <summary>
    /// Ouvre un tunnel mémorisé (ou reprend celui déjà ouvert) et lance son
    /// programme : un clic suffit, sans boîte de réglages.
    /// </summary>
    private void UseSavedTunnel(MeshNode node, SavedTunnel saved)
    {
        if (_connection is not { } connection) return;
        PortTunnel tunnel;
        try
        {
            (tunnel, _) = TunnelManager.Shared.Use(connection, node, saved);
        }
        catch (Exception ex)
        {
            ShowToast(ex.Message);
            return;
        }
        RememberRecent(node);

        string? failure = TunnelLauncher.CanLaunch(tunnel.Kind) ? LaunchTunnel(tunnel) : null;
        ShowToast(failure ?? string.Format(Strings.Tunnel_Opened, tunnel.NodeName, tunnel.LocalAddress));
    }

    private void TunnelSave_Click(object sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is { } row) SavedTunnelStore.Toggle(row.Tunnel);
    }

    // MARK: - RDP sans réponse

    /// <summary>
    /// La machine n'a pas répondu au client RDP. Vers la machine elle-même, le
    /// bureau à distance y est sans doute désactivé : on propose de l'activer,
    /// puis on relance la connexion. Vers un appareil de son réseau, on le dit.
    /// </summary>
    private async void OnTunnelUnanswered(PortTunnel tunnel)
    {
        if (tunnel.IsClosed) return;
        if (tunnel.TargetAddress is not null || !tunnel.NodeIsWindows)
        {
            ShowToast(string.Format(Strings.Tunnel_Unanswered, tunnel.TargetLabel, tunnel.NodeName));
            return;
        }

        if (!IsVisible) RestoreMainWindow();
        if (!Confirm(string.Format(Strings.Rdp_EnableConfirmTitle, tunnel.NodeName),
                     string.Format(Strings.Rdp_EnableConfirmDetail, tunnel.NodeName))) return;

        ShowToast(string.Format(Strings.Rdp_Enabling, tunnel.NodeName));
        RdpEnableResult result;
        try
        {
            result = await RdpSetup.EnableAsync(tunnel.Connection, tunnel.NodeId);
        }
        catch (Exception ex)
        {
            ShowToast(ex.Message);
            return;
        }
        ShowToast(result.Message(tunnel.NodeName));

        // Activé sur le port habituel : la connexion repart d'elle-même.
        if (result is { Outcome: RdpEnableOutcome.Enabled, Port: 3389 } && !tunnel.IsClosed
            && LaunchTunnel(tunnel) is { } failure)
            ShowToast(failure);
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
