using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MeshControl.Core;

namespace MeshControl.Mac;

/// <summary>
/// Tunnels de ports dans la fenêtre principale : ouverture depuis une machine,
/// pastille de l'en-tête et panneau déroulé dessous (pas de fenêtre à part),
/// entrée de la barre des menus, fermeture avec la liaison (portage de
/// UI/MainWindow.Tunnels.cs).
/// </summary>
public partial class MainWindow
{
    private NativeMenuItem? _trayTunnelsItem;
    private readonly ObservableCollection<TunnelRow> _tunnelRows = [];

    /// <summary>Compteurs des tunnels, relus chaque seconde tant que le panneau est ouvert.</summary>
    private readonly DispatcherTimer _tunnelsTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    private void SetupTunnels()
    {
        TunnelList.ItemsSource = _tunnelRows;
        _tunnelsTimer.Tick += (_, _) => { foreach (var row in _tunnelRows) row.Refresh(); };

        if (_tray?.Menu is { } menu)
        {
            _trayTunnelsItem = new NativeMenuItem { IsVisible = false };
            _trayTunnelsItem.Click += (_, _) => ShowTunnelsPanel();
            // Juste avant le séparateur qui précède « Quitter ».
            var separator = menu.Items.OfType<NativeMenuItemSeparator>().LastOrDefault();
            var index = separator is null ? menu.Items.Count : menu.Items.IndexOf(separator);
            menu.Items.Insert(index, _trayTunnelsItem);
        }

        TunnelManager.Shared.Changed += () => Dispatcher.UIThread.Post(OnTunnelsChanged);
        TunnelManager.Shared.ConsoleRestored += (_, message, failed) => Dispatcher.UIThread.Post(() =>
        {
            // Un retour réussi ne vaut un message que si la fenêtre est là pour
            // le montrer ; un échec se signale même fenêtre masquée.
            if (failed || IsVisible) ShowToast(message);
        });
        TunnelManager.Shared.Unanswered += tunnel => Dispatcher.UIThread.Post(() => OnTunnelUnanswered(tunnel));

        SavedTunnelStore.Attach(() => Settings.SavedTunnels, Settings.Save);
        SavedTunnelStore.Changed += OnSavedTunnelsChanged;
        OnTunnelsChanged();
    }

    /// <summary>Étoiles du panneau et boutons RDP des lignes suivent les tunnels mémorisés.</summary>
    private void OnSavedTunnelsChanged()
    {
        foreach (var row in _tunnelRows) row.Refresh();
        // Lignes affichées, copies de la section Favoris comprises.
        if (DeviceList.ItemsSource is System.Collections.IEnumerable items)
            foreach (var row in items.OfType<DeviceRow>()) row.RefreshSavedRdp();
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
            item.Click += async (_, e) =>
            {
                e.Handled = true;
                await UseSavedTunnelAsync(node, tunnel);
            };
            MenuTunnel.Items.Add(item);
        }
        MenuTunnel.Items.Add(new Separator());
        var add = new MenuItem { Header = Strings.Main_NewTunnelEllipsis, IsEnabled = reachable };
        add.Click += async (_, e) =>
        {
            e.Handled = true;
            await OpenTunnelDialogAsync(node);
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
    private async Task UseSavedTunnelAsync(MeshNode node, SavedTunnel saved)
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
        Settings.RememberRecent(node.Id);
        Settings.Save();

        var failure = TunnelLauncher.CanLaunch(tunnel.Kind) ? await LaunchTunnelAsync(tunnel, this) : null;
        ShowToast(failure ?? string.Format(Strings.Tunnel_Opened, tunnel.NodeName, tunnel.LocalAddress));
    }

    private void TunnelSave_Click(object? sender, RoutedEventArgs e)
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

        RestoreMainWindow();
        if (!await Dialogs.ConfirmAsync(this, string.Format(Strings.Rdp_EnableConfirmTitle, tunnel.NodeName),
                                        string.Format(Strings.Rdp_EnableConfirmDetail, tunnel.NodeName),
                                        danger: false)) return;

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
            && await LaunchTunnelAsync(tunnel, this) is { } failure)
            ShowToast(failure);
    }

    /// <summary>La pastille, le panneau et la barre des menus suivent les tunnels.</summary>
    private void OnTunnelsChanged()
    {
        var count = TunnelManager.Shared.Count;
        TunnelsPillButton.IsVisible = count > 0;
        TunnelsPillText.Text = string.Format(count == 1 ? Strings.Tunnel_Pill_One : Strings.Tunnel_Pill_Other, count);
        if (_trayTunnelsItem is not null)
        {
            _trayTunnelsItem.Header = string.Format(Strings.Tray_Tunnels, count);
            _trayTunnelsItem.IsVisible = count > 0;
        }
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
        TunnelsEmptyText.IsVisible = _tunnelRows.Count == 0;
        TunnelsCloseAllButton.IsEnabled = _tunnelRows.Count > 0;
    }

    private void TunnelsPill_Click(object? sender, RoutedEventArgs e) => TunnelsPopup.IsOpen = !TunnelsPopup.IsOpen;

    /// <summary>Montre le panneau des tunnels (barre des menus).</summary>
    private void ShowTunnelsPanel()
    {
        RestoreMainWindow();
        if (TunnelManager.Shared.Count > 0) TunnelsPopup.IsOpen = true;
    }

    private void TunnelsPopup_Opened(object? sender, EventArgs e)
    {
        RebuildTunnelRows();
        _tunnelsTimer.Start();
    }

    private void TunnelsPopup_Closed(object? sender, EventArgs e) => _tunnelsTimer.Stop();

    /// <summary>Boîte « Ouvrir un tunnel », puis un simple message : la pastille montre le reste.</summary>
    private async Task OpenTunnelDialogAsync(MeshNode node)
    {
        if (_connection is not { } connection) return;
        var dialog = new TunnelWindow(connection, node);
        await dialog.ShowDialog(this);
        if (dialog.Result is not { } tunnel) return;

        var failure = dialog.LaunchRequested ? await LaunchTunnelAsync(tunnel, this) : null;
        ShowToast(failure ?? string.Format(Strings.Tunnel_Opened, tunnel.NodeName, tunnel.LocalAddress));
    }

    /// <summary>
    /// Lance le programme du tunnel. Si aucun programme ne convient, l'adresse
    /// est copiée et le message à afficher est renvoyé.
    /// </summary>
    internal static async Task<string?> LaunchTunnelAsync(PortTunnel tunnel, TopLevel? clipboardOwner)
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
            await TryCopyTextAsync(clipboardOwner, tunnel.LocalAddress);
            var reason = ex is MeshException ? ex.Message : Strings.Tunnel_NoProgram;
            return string.Format(Strings.Tunnel_LaunchFailedCopied, reason, tunnel.LocalAddress);
        }
    }

    private static TunnelRow? TunnelRowOf(object? sender) => (sender as Control)?.DataContext as TunnelRow;

    private async void TunnelLaunch_Click(object? sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is not { } row) return;
        TunnelsPopup.IsOpen = false;
        if (await LaunchTunnelAsync(row.Tunnel, this) is { } failure) ShowToast(failure);
    }

    private async void TunnelCopy_Click(object? sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is not { } row) return;
        if (await TryCopyTextAsync(this, row.Tunnel.LocalAddress))
            ShowToast(string.Format(Strings.Tunnel_AddressCopied, row.Tunnel.LocalAddress));
    }

    private async void TunnelRestore_Click(object? sender, RoutedEventArgs e)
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

    private void TunnelClose_Click(object? sender, RoutedEventArgs e)
    {
        if (TunnelRowOf(sender) is { } row) TunnelManager.Shared.Close(row.Tunnel);
    }

    private void TunnelsCloseAll_Click(object? sender, RoutedEventArgs e)
    {
        TunnelsPopup.IsOpen = false;
        TunnelManager.Shared.CloseAllAsync().Forget();
    }

    private static async Task<bool> TryCopyTextAsync(TopLevel? owner, string text)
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

    /// <summary>Ferme tous les tunnels, en laissant partir les retours de session RDP.</summary>
    private static void CloseTunnels()
    {
        if (TunnelManager.Shared.Count == 0) return;
        try { Task.Run(TunnelManager.Shared.CloseAllAsync).Wait(TimeSpan.FromSeconds(12)); }
        catch (Exception ex) { Log.Warning($"Fermeture des tunnels : {ex.Message}"); }
    }
}
