using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MeshControl.Core;

namespace MeshControl.Mac;

/// <summary>
/// Tunnels de ports dans la fenêtre principale : ouverture depuis une machine,
/// pastille de l'en-tête, entrée de la barre des menus, fermeture avec la
/// liaison (portage des parties « Tunnels » de UI/MainWindow).
/// </summary>
public partial class MainWindow
{
    private NativeMenuItem? _trayTunnelsItem;

    private void SetupTunnels()
    {
        if (_tray?.Menu is { } menu)
        {
            _trayTunnelsItem = new NativeMenuItem { IsVisible = false };
            _trayTunnelsItem.Click += (_, _) =>
            {
                RestoreMainWindow();
                TunnelsWindow.ShowShared(this);
            };
            // Juste avant le séparateur qui précède « Quitter ».
            var separator = menu.Items.OfType<NativeMenuItemSeparator>().LastOrDefault();
            var index = separator is null ? menu.Items.Count : menu.Items.IndexOf(separator);
            menu.Items.Insert(index, _trayTunnelsItem);
        }

        TunnelManager.Shared.Changed += () => Dispatcher.UIThread.Post(UpdateTunnelsIndicators);
        UpdateTunnelsIndicators();
    }

    /// <summary>La pastille et l'entrée de la barre des menus suivent le nombre de tunnels.</summary>
    private void UpdateTunnelsIndicators()
    {
        var count = TunnelManager.Shared.Count;
        TunnelsPillButton.IsVisible = count > 0;
        TunnelsPillText.Text = string.Format(count == 1 ? Strings.Tunnel_Pill_One : Strings.Tunnel_Pill_Other, count);
        if (_trayTunnelsItem is not null)
        {
            _trayTunnelsItem.Header = string.Format(Strings.Tray_Tunnels, count);
            _trayTunnelsItem.IsVisible = count > 0;
        }
    }

    private void TunnelsPill_Click(object? sender, RoutedEventArgs e) => TunnelsWindow.ShowShared(this);

    /// <summary>Boîte « Ouvrir un tunnel », puis la liste des tunnels.</summary>
    private async Task OpenTunnelDialogAsync(MeshNode node)
    {
        if (_connection is not { } connection) return;
        var dialog = new TunnelWindow(connection, node);
        await dialog.ShowDialog(this);
        if (dialog.Result is { } result) TunnelsWindow.ShowShared(this, result.Notice);
    }

    /// <summary>Ferme tous les tunnels, en laissant partir les retours de session RDP.</summary>
    private static void CloseTunnels()
    {
        if (TunnelManager.Shared.Count == 0) return;
        try { Task.Run(TunnelManager.Shared.CloseAllAsync).Wait(TimeSpan.FromSeconds(12)); }
        catch (Exception ex) { Log.Warning($"Fermeture des tunnels : {ex.Message}"); }
    }
}
