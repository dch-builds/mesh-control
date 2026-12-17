using System.Windows;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Ouvre un tunnel vers une machine : service (RDP, page web, SSH…),
/// destination (la machine ou un appareil de son réseau) et ports. Le tunnel
/// ouvert apparaît sous la pastille de l'en-tête de la fenêtre principale.
/// </summary>
public partial class TunnelWindow : ChromeWindow
{
    private readonly MeshServerConnection _connection;
    private readonly MeshNode _node;
    private readonly bool _isWindows;

    /// <summary>Tunnel ouvert, ou null si la boîte a été annulée.</summary>
    public PortTunnel? Result { get; private set; }

    /// <summary>Le programme associé doit être lancé (case cochée).</summary>
    public bool LaunchRequested { get; private set; }

    public TunnelWindow(MeshServerConnection connection, MeshNode node)
    {
        _connection = connection;
        _node = node;
        _isWindows = node.OsFamily == OSFamily.Windows;

        InitializeComponent();
        HeaderText.Text = string.Format(Strings.Tunnel_Header, node.Name);

        KindCombo.ItemsSource = TunnelPreset.All;
        // RDP d'abord pour Windows, SSH pour les autres systèmes.
        KindCombo.SelectedItem = TunnelPreset.For(_isWindows ? TunnelKind.Rdp : TunnelKind.Ssh);

        Loaded += (_, _) => RemotePortBox.Focus();
    }

    private TunnelPreset Preset => KindCombo.SelectedItem as TunnelPreset ?? TunnelPreset.All[0];
    private bool TargetsNetwork => TargetCombo.SelectedIndex == 1;

    private void Kind_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var preset = Preset;
        RemotePortBox.Text = preset.Kind switch
        {
            TunnelKind.Custom => "",
            TunnelKind.Rdp => (_node.RdpPort ?? preset.DefaultPort).ToString(),
            TunnelKind.Ssh => (_node.SshPort ?? preset.DefaultPort).ToString(),
            _ => preset.DefaultPort.ToString(),
        };
        SshPanel.Visibility = preset.Kind == TunnelKind.Ssh ? Visibility.Visible : Visibility.Collapsed;
        LaunchCheck.Visibility = TunnelLauncher.CanLaunch(preset.Kind) ? Visibility.Visible : Visibility.Collapsed;
        UpdateRdpPanel();
        HideError();
    }

    private void Target_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        // Les gestionnaires du XAML se déclenchent pendant InitializeComponent.
        if (AddressPanel is null) return;
        AddressPanel.Visibility = TargetsNetwork ? Visibility.Visible : Visibility.Collapsed;
        if (TargetsNetwork) AddressBox.Focus();
        UpdateRdpPanel();
        HideError();
    }

    /// <summary>
    /// L'avertissement RDP vaut pour la machine Windows elle-même : un autre
    /// appareil de son réseau ne rend pas sa session à notre demande.
    /// </summary>
    private void UpdateRdpPanel()
    {
        if (RdpPanel is null || TargetCombo is null) return;
        RdpPanel.Visibility = Preset.Kind == TunnelKind.Rdp && _isWindows && !TargetsNetwork
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        HideError();

        if (!TryReadPort(RemotePortBox.Text, out var remotePort))
        {
            ShowError(Strings.Tunnel_InvalidPort);
            RemotePortBox.Focus();
            return;
        }

        int? localPort = null;
        if (!string.IsNullOrWhiteSpace(LocalPortBox.Text))
        {
            if (!TryReadPort(LocalPortBox.Text, out var port))
            {
                ShowError(Strings.Tunnel_InvalidPort);
                LocalPortBox.Focus();
                return;
            }
            localPort = port;
        }

        string? address = null;
        if (TargetsNetwork)
        {
            address = AddressBox.Text.Trim();
            if (address.Length == 0)
            {
                ShowError(Strings.Tunnel_AddressRequired);
                AddressBox.Focus();
                return;
            }
            if (Uri.CheckHostName(address) == UriHostNameType.Unknown)
            {
                ShowError(Strings.Tunnel_AddressInvalid);
                AddressBox.Focus();
                return;
            }
        }

        var kind = Preset.Kind;
        var sshUser = SshUserBox.Text.Trim();
        if (kind == TunnelKind.Ssh && !TunnelLauncher.IsValidSshUser(sshUser))
        {
            ShowError(Strings.Tunnel_SshUserInvalid);
            SshUserBox.Focus();
            return;
        }

        PortTunnel tunnel;
        try
        {
            tunnel = TunnelManager.Shared.Open(_connection, _node, kind, address, remotePort, localPort,
                restoreConsole: RdpPanel.Visibility == Visibility.Visible && RestoreConsoleCheck.IsChecked == true,
                sshUser: kind == TunnelKind.Ssh ? sshUser : null);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
            return;
        }

        if (RememberCheck.IsChecked == true) SavedTunnelStore.Remember(tunnel);
        Result = tunnel;
        LaunchRequested = LaunchCheck.Visibility == Visibility.Visible && LaunchCheck.IsChecked == true;
        Close();
    }

    internal static bool TryReadPort(string text, out int port)
        => int.TryParse(text.Trim(), out port) && port is >= 1 and <= 65535;

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void HideError()
    {
        if (ErrorText is not null) ErrorText.Visibility = Visibility.Collapsed;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
