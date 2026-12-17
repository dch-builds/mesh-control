using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Serveurs enregistrés : choix au premier lancement, ajout, bascule d'un
/// serveur à l'autre, retrait. Un seul serveur est connecté à la fois ; chacun
/// garde son compte, ses secrets et ses favoris (voir Core/SavedServer.cs).
/// </summary>
public partial class MainWindow
{
    /// <summary>Nom du serveur actif : celui que l'utilisateur lui a donné, ou son adresse.</summary>
    private string ActiveServerLabel => ServerCatalog.Active(_settings)?.Label ?? _settings.Host;

    // MARK: - Menu des serveurs

    private void ServerSwitch_Click(object sender, RoutedEventArgs e) => OpenServerMenu((FrameworkElement)sender);

    /// <summary>« Changer », sur l'écran de connexion : même menu que l'en-tête.</summary>
    private void ChangeServer_Click(object sender, RoutedEventArgs e) => OpenServerMenu((FrameworkElement)sender);

    private void OpenServerMenu(FrameworkElement anchor)
    {
        var menu = new ContextMenu
        {
            PlacementTarget = anchor,
            Placement = PlacementMode.Bottom,
        };
        foreach (var item in BuildServerMenuItems(fromTray: false)) menu.Items.Add(item);
        menu.IsOpen = true;
    }

    /// <summary>
    /// Entrées du menu des serveurs, communes à l'en-tête et à la zone de
    /// notification : les serveurs (l'actif coché), puis l'ajout et le retrait.
    /// </summary>
    /// <param name="fromTray">
    /// Vrai depuis la zone de notification : la fenêtre est d'abord ramenée,
    /// pour que la connexion ou la confirmation qui suit soit visible.
    /// </param>
    private List<object> BuildServerMenuItems(bool fromTray)
    {
        var items = new List<object>();
        var servers = ServerCatalog.Ordered(_settings);

        foreach (var server in servers)
        {
            var id = server.Id;
            var item = ServerMenuItem(server);
            item.IsChecked = id == _settings.ActiveServerId;
            item.Click += async (_, _) =>
            {
                if (fromTray) RestoreMainWindow();
                await SwitchServerAsync(id);
            };
            items.Add(item);
        }

        if (servers.Count > 0) items.Add(new Separator());

        var add = new MenuItem { Header = Strings.Servers_Add };
        add.Click += (_, _) =>
        {
            if (fromTray) RestoreMainWindow();
            ShowServerSetup();
        };
        items.Add(add);

        if (servers.Count > 0)
        {
            var remove = new MenuItem { Header = Strings.Servers_Remove };
            foreach (var server in servers)
            {
                var id = server.Id;
                var item = ServerMenuItem(server);
                item.Click += async (_, _) =>
                {
                    if (fromTray) RestoreMainWindow();
                    await RemoveServerAsync(id);
                };
                remove.Items.Add(item);
            }
            items.Add(remove);
        }

        return items;
    }

    /// <summary>
    /// Libellé de menu pris tel quel : en chaîne, un « _ » du nom serait lu
    /// comme une touche d'accès et disparaîtrait.
    /// </summary>
    private static TextBlock MenuText(string text) => new() { Text = text };

    /// <summary>Entrée de menu pour un serveur, nommée pour les lecteurs d'écran.</summary>
    private static MenuItem ServerMenuItem(SavedServer server)
    {
        var item = new MenuItem { Header = MenuText(server.Label), ToolTip = ServerTooltip(server) };
        System.Windows.Automation.AutomationProperties.SetName(item, server.Label);
        return item;
    }

    /// <summary>Compte et adresse, pour distinguer deux serveurs au nom proche.</summary>
    private static string ServerTooltip(SavedServer server)
        => string.IsNullOrEmpty(server.Username) ? server.Host : $"{server.Username} @ {server.Host}";

    // MARK: - Choix et ajout d'un serveur

    /// <summary>
    /// Saisie d'une adresse de serveur : au premier lancement, ou pour en
    /// ajouter un. Plus direct que les réglages, où l'adresse se perd parmi
    /// une vingtaine d'options qu'un nouvel utilisateur n'a pas à voir.
    /// </summary>
    private void ShowServerSetup()
    {
        if (IsSettingsOpen) CloseSettings();

        // Premier lancement : rien vers quoi revenir, donc pas d'« Annuler ».
        bool firstRun = _settings.Servers.Count == 0;
        ServerTitle.Text = firstRun ? Strings.Login_Welcome : Strings.Servers_AddTitle;
        ServerCancelButton.Visibility = firstRun ? Visibility.Collapsed : Visibility.Visible;
        ServerHostBox.Text = "";
        ServerSelfSignedCheck.IsChecked = false;
        ServerStatusText.Text = "";
        ServerContinueButton.IsEnabled = true;

        ServerPanel.Visibility = Visibility.Visible;
        LoginPanel.Visibility = Visibility.Collapsed;
        DevicesPanel.Visibility = Visibility.Collapsed;
        LoadingPanel.Visibility = Visibility.Collapsed;
        RefreshButton.Visibility = Visibility.Collapsed;

        ServerHostBox.Focus();
    }

    /// <summary>Renonce à l'ajout : retour à la liste, au chargement ou à la connexion.</summary>
    private void ServerCancel_Click(object sender, RoutedEventArgs e) => ReturnFromServerSetup();

    private void ReturnFromServerSetup()
    {
        if (_settings.Servers.Count == 0) return;   // premier lancement : rien derrière

        switch (_connection?.State)
        {
            case ConnectionState.Connected:
            case ConnectionState.Reconnecting:
                ShowDevices();
                break;
            case ConnectionState.Connecting:
                ShowLoading(ActiveServerLabel);
                break;
            default:
                ShowLogin();
                break;
        }
    }

    private void ServerHostBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) ServerContinue_Click(sender, e);
        else if (e.Key == Key.Escape)
        {
            ReturnFromServerSetup();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Vérifie que le serveur répond, l'enregistre et bascule dessus. Un
    /// serveur déjà enregistré n'est pas dupliqué : on bascule sur sa fiche.
    /// </summary>
    private async void ServerContinue_Click(object sender, RoutedEventArgs e)
    {
        if (!ServerContinueButton.IsEnabled) return;

        var profile = new ServerProfile
        {
            Host = ServerHostBox.Text.Trim(),
            AllowSelfSigned = ServerSelfSignedCheck.IsChecked == true,
        };
        if (profile.BaseUri is not { } uri)
        {
            SetServerStatus(string.IsNullOrEmpty(profile.Host)
                ? Strings.Settings_EnterServerAddress
                : Strings.App_ServerAddressInvalid, isError: true);
            ServerHostBox.Focus();
            return;
        }

        // Retenue sous sa forme canonique, nom[:port] : le schéma et la barre
        // finale qu'on colle souvent depuis le navigateur n'ont rien à y faire.
        profile.Host = uri.Authority;

        ServerContinueButton.IsEnabled = false;
        SetServerStatus(string.Format(Strings.App_ServerChecking, profile.Host));
        var error = await MeshServerConnection.ProbeAsync(profile);
        ServerContinueButton.IsEnabled = true;
        if (error is not null)
        {
            SetServerStatus(error, isError: true);
            ServerHostBox.Focus();
            return;
        }

        var existing = ServerCatalog.FindByHost(_settings, profile.Host);
        if (existing is not null && existing.Id == _settings.ActiveServerId)
        {
            // C'est le serveur en cours : rien à changer, sauf l'option du
            // certificat qu'on vient peut-être de cocher.
            _settings.AllowSelfSigned = profile.AllowSelfSigned;
            _settings.SaveNow();
            ReturnFromServerSetup();
            return;
        }

        // Confirmer avant d'enregistrer : un refus ne doit rien laisser derrière.
        var label = existing?.Label ?? profile.Host;
        if (!ConfirmCloseSessions(label)) return;

        var server = ServerCatalog.Add(_settings, profile.Host, profile.AllowSelfSigned);
        Log.Info($"Serveur choisi : {server.Host}", "Réglages");
        await SwitchServerAsync(server.Id, confirmed: true);
    }

    private void SetServerStatus(string text, bool isError = false)
    {
        ServerStatusText.Text = text;
        ServerStatusText.Foreground = isError
            ? (System.Windows.Media.Brush)FindResource("DangerBrush")
            : (System.Windows.Media.Brush)FindResource("TextSecondaryBrush");
    }

    // MARK: - Bascule

    /// <summary>
    /// Passe à un autre serveur enregistré : les sessions en cours sont fermées
    /// (après confirmation), la liaison coupée, puis la connexion au nouveau
    /// serveur s'ouvre d'elle-même si ses identifiants sont mémorisés. Rien
    /// n'est effacé : revenir au serveur quitté ne redemande ni mot de passe
    /// ni code.
    /// </summary>
    /// <param name="confirmed">Vrai si l'appelant a déjà demandé confirmation.</param>
    private async Task SwitchServerAsync(Guid id, bool confirmed = false)
    {
        var target = ServerCatalog.Find(_settings, id);
        if (target is null) return;

        if (id == _settings.ActiveServerId)
        {
            // Déjà le serveur actif : seulement revenir de l'écran d'ajout.
            if (ServerPanel.Visibility == Visibility.Visible) ReturnFromServerSetup();
            return;
        }

        if (!confirmed && !ConfirmCloseSessions(target.Label)) return;

        Log.Info($"Bascule vers le serveur {target.Host}", "Serveur");
        if (IsSettingsOpen) CloseSettings();
        CloseConnection();
        ClearDeviceInventory();

        ServerCatalog.SwitchTo(_settings, id);
        _settings.SaveNow();

        ResetServerView();
        await ConnectOrShowLoginAsync();
    }

    /// <summary>
    /// Demande confirmation quand des sessions sont ouvertes : elles reposent
    /// sur la liaison au serveur et seront fermées.
    /// </summary>
    private bool ConfirmCloseSessions(string targetLabel)
    {
        var sessions = OpenSessionCount();
        if (sessions == 0) return true;

        var message = sessions == 1
            ? string.Format(Strings.Servers_SwitchConfirm_One, targetLabel)
            : string.Format(Strings.Servers_SwitchConfirm_Other, targetLabel, sessions);
        return MessageBox.Show(this, message, Strings.Servers_SwitchConfirmTitle,
                   MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;
    }

    /// <summary>
    /// Remet la fenêtre dans l'état du serveur actif : formulaire de connexion,
    /// en-tête, dossiers repliés, filtres. Appelé après une bascule ou un retrait.
    /// </summary>
    private void ResetServerView()
    {
        // État d'affichage propre au serveur quitté.
        _collapsedGroups = new HashSet<string>(_settings.CollapsedGroups, StringComparer.OrdinalIgnoreCase);
        _pinnedSet = null;
        _hiddenSet = null;
        _recentSet = null;
        _selectedFolderKey = null;
        _folderRows = new();
        FolderList.ItemsSource = null;
        FolderFilterBox.Text = "";
        SearchBox.Text = "";

        if (_quickSearch is not null)
        {
            try { _quickSearch.Close(); } catch { /* déjà en fermeture */ }
            _quickSearch = null;
        }

        // Formulaire de connexion repris de zéro pour ce serveur.
        PassBox.Clear();
        TokenBox.Clear();
        SetStatus("");

        ApplySettingsToUi();
        SetHeader(_settings.Host, null, HeaderStatus.Idle);
        UpdateTrayTooltip();
    }

    /// <summary>
    /// Ouvre la session du serveur actif si ses identifiants sont mémorisés —
    /// un jeton de connexion suffit, même sans mot de passe enregistré —,
    /// sinon affiche l'écran de connexion (ou le choix du serveur, s'il n'y en
    /// a aucun).
    /// </summary>
    private async Task ConnectOrShowLoginAsync()
    {
        if (!string.IsNullOrWhiteSpace(_settings.Host)
            && _settings.RememberCredentials
            && !string.IsNullOrEmpty(_settings.Username)
            && (!string.IsNullOrEmpty(_settings.Password) || _settings.HasLoginToken))
        {
            await ConnectAsync(_settings.Username, _settings.Password, token: null, remember: true);
        }
        else
        {
            ShowLogin();
        }
    }

    // MARK: - Retrait

    /// <summary>
    /// Retire un serveur de la liste, avec son mot de passe, l'autorisation de
    /// ce poste et ses favoris. Le jeton de connexion est révoqué quand la
    /// liaison le permet (serveur actif et connecté) ; sinon l'utilisateur est
    /// prévenu qu'il reste à révoquer sur le serveur.
    /// </summary>
    private async Task RemoveServerAsync(Guid id)
    {
        var server = ServerCatalog.Find(_settings, id);
        if (server is null) return;

        bool isActive = id == _settings.ActiveServerId;
        bool hasToken = isActive ? _settings.HasLoginToken
                                 : !string.IsNullOrEmpty(server.ProtectedLoginTokenUser);
        bool canRevoke = isActive && _connection is { State: ConnectionState.Connected };

        var message = string.Format(Strings.Servers_RemoveConfirm, server.Label);
        if (isActive && OpenSessionCount() > 0)
            message += "\n\n" + Strings.Servers_RemoveSessionsNote;
        if (hasToken && !canRevoke)
            message += "\n\n" + Strings.Servers_RemoveTokenNote;

        if (MessageBox.Show(this, message, Strings.Servers_RemoveConfirmTitle,
                MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK)
            return;

        if (isActive)
        {
            // Révoquer tant que la liaison est ouverte : après, plus rien ne
            // permet de joindre le serveur.
            var tokenUser = _settings.LoginTokenUser;
            if (hasToken && canRevoke && !string.IsNullOrEmpty(tokenUser))
            {
                try { await _connection!.RevokeLoginTokenAsync(tokenUser); }
                catch (Exception ex) { Log.Warning($"Révocation du jeton impossible : {ex.Message}", "Serveur"); }
            }

            if (IsSettingsOpen) CloseSettings();
            CloseConnection();
            ClearDeviceInventory();
        }

        // Un certificat retenu pour ce serveur n'a plus de raison d'être.
        CertificateTrust.Forget(new ServerProfile { Host = server.Host }.BaseUri?.Authority);

        ServerCatalog.Remove(_settings, id);
        _settings.SaveNow();   // les secrets du serveur retiré quittent le disque
        ShowToast(string.Format(Strings.Servers_Removed, server.Label));

        if (isActive)
        {
            ResetServerView();
            await ConnectOrShowLoginAsync();
        }
        else
        {
            // Seul le bouton de l'en-tête peut changer (plus aucun serveur à choisir).
            SetHeader(_settings.Host, ConnectedAccountName);
        }
    }

    // MARK: - Liaison

    /// <summary>Sessions ouvertes, pour prévenir avant de les fermer.</summary>
    /// <summary>Sessions ouvertes, tunnels compris : tous reposent sur la liaison au serveur.</summary>
    private static int OpenSessionCount()
        => Application.Current.Windows.OfType<Window>().Count(IsSessionWindow) + TunnelManager.Shared.Count;

    private static bool IsSessionWindow(Window w)
        => w is Desktop.DesktopWindow or Ssh.TerminalWindow or Ssh.SshWindow or Files.FilesWindow;

    /// <summary>
    /// Ferme tout ce qui repose sur la liaison au serveur — fenêtres de session
    /// et outils d'une machine —, interrompt la reconnexion automatique et
    /// coupe la liaison. Sans connexion, ces fenêtres ne pourraient plus rien
    /// faire et afficheraient des erreurs.
    /// </summary>
    /// <summary>Ferme tous les tunnels, en laissant partir les retours de session RDP.</summary>
    private static void CloseTunnels()
    {
        if (TunnelManager.Shared.Count == 0) return;
        try { Task.Run(TunnelManager.Shared.CloseAllAsync).Wait(TimeSpan.FromSeconds(12)); }
        catch (Exception ex) { Log.Warning($"Fermeture des tunnels : {ex.Message}"); }
    }

    private void CloseConnection()
    {
        foreach (var window in Application.Current.Windows.OfType<Window>()
                     .Where(w => IsSessionWindow(w)
                                 || w is ProcessWindow or ShareWindow or SystemInfoWindow
                                      or Files.SendFilesWindow)
                     .ToList())
        {
            try { window.Close(); } catch { /* déjà en cours de fermeture */ }
        }

        // Sans cela, la boucle de reconnexion rétablirait la session que l'on
        // vient de fermer.
        StopReconnecting();

        // Avant de couper la liaison : un tunnel RDP en cours doit pouvoir
        // encore demander le retour de la session à l'écran de la machine.
        CloseTunnels();

        if (_connection is not null)
        {
            _connection.StateChanged -= OnStateChanged;
            _connection.DevicesChanged -= OnDevicesChanged;
            _connection.Disconnect();
            _connection.Dispose();
            _connection = null;
        }
    }
}
