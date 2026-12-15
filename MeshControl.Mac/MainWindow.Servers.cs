using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MeshControl.Core;

namespace MeshControl.Mac;

/// <summary>
/// Serveurs enregistrés — portage de UI/MainWindow.Servers.cs (version
/// Windows) : choix au premier lancement, ajout, bascule d'un serveur à
/// l'autre, retrait. Un seul serveur est connecté à la fois ; chacun garde son
/// compte, ses favoris et ses secrets (au Trousseau, sous « compte@serveur »).
/// </summary>
public partial class MainWindow
{
    /// <summary>Nom du serveur actif : celui que l'utilisateur lui a donné, ou son adresse.</summary>
    private string ActiveServerLabel => ServerCatalog.Active(Settings)?.Label ?? Settings.Host;

    // MARK: - Menu des serveurs

    private void ServerSwitch_Click(object? sender, RoutedEventArgs e) => OpenServerMenu((Control)sender!);

    /// <summary>« Changer », sur l'écran de connexion : même menu que l'en-tête.</summary>
    private void ChangeServer_Click(object? sender, RoutedEventArgs e) => OpenServerMenu((Control)sender!);

    private void OpenServerMenu(Control anchor)
    {
        var menu = new ContextMenu { Placement = PlacementMode.BottomEdgeAlignedLeft };
        var servers = ServerCatalog.Ordered(Settings);

        foreach (var server in servers)
        {
            var id = server.Id;
            var item = ServerMenuItem(server);
            item.ToggleType = MenuItemToggleType.CheckBox;
            item.IsChecked = id == Settings.ActiveServerId;
            item.Click += async (_, _) => await SwitchServerAsync(id);
            menu.Items.Add(item);
        }

        if (servers.Count > 0) menu.Items.Add(new Separator());

        var add = new MenuItem { Header = Strings.Servers_Add };
        add.Click += (_, _) => ShowServerSetup();
        menu.Items.Add(add);

        if (servers.Count > 0)
        {
            var remove = new MenuItem { Header = Strings.Servers_Remove };
            foreach (var server in servers)
            {
                var id = server.Id;
                var item = ServerMenuItem(server);
                item.Click += async (_, _) => await RemoveServerAsync(id);
                remove.Items.Add(item);
            }
            menu.Items.Add(remove);
        }

        menu.Open(anchor);
    }

    /// <summary>
    /// Libellé de menu pris tel quel : en chaîne, un « _ » du nom serait lu
    /// comme une touche d'accès et disparaîtrait.
    /// </summary>
    private static TextBlock MenuText(string text) => new() { Text = text };

    /// <summary>Entrée de menu pour un serveur, nommée pour les lecteurs d'écran.</summary>
    private static MenuItem ServerMenuItem(SavedServer server)
    {
        var item = new MenuItem { Header = MenuText(server.Label) };
        ToolTip.SetTip(item, ServerTooltip(server));
        Avalonia.Automation.AutomationProperties.SetName(item, server.Label);
        return item;
    }

    /// <summary>Compte et adresse, pour distinguer deux serveurs au nom proche.</summary>
    private static string ServerTooltip(SavedServer server)
        => string.IsNullOrEmpty(server.Username) ? server.Host : $"{server.Username} @ {server.Host}";

    // MARK: - Barre des menus

    private NativeMenuItem? _trayServersItem;

    /// <summary>
    /// Sous-menu « Serveurs » de l'icône de la barre des menus : les serveurs
    /// (l'actif coché), puis l'ajout et le retrait. Reconstruit à chaque
    /// changement de la liste ou du serveur actif.
    /// </summary>
    private void RefreshTrayServers()
    {
        if (_trayServersItem?.Menu is not { } submenu) return;
        submenu.Items.Clear();

        var servers = ServerCatalog.Ordered(Settings);
        foreach (var server in servers)
        {
            var id = server.Id;
            var item = new NativeMenuItem(server.Label)
            {
                ToggleType = MenuItemToggleType.CheckBox,
                IsChecked = id == Settings.ActiveServerId,
            };
            item.Click += async (_, _) =>
            {
                RestoreMainWindow();
                await SwitchServerAsync(id);
            };
            submenu.Items.Add(item);
        }

        if (servers.Count > 0) submenu.Items.Add(new NativeMenuItemSeparator());

        var add = new NativeMenuItem(Strings.Servers_Add);
        add.Click += (_, _) =>
        {
            RestoreMainWindow();
            ShowServerSetup();
        };
        submenu.Items.Add(add);

        if (servers.Count > 0)
        {
            var removeMenu = new NativeMenu();
            foreach (var server in servers)
            {
                var id = server.Id;
                var item = new NativeMenuItem(server.Label);
                item.Click += async (_, _) =>
                {
                    RestoreMainWindow();
                    await RemoveServerAsync(id);
                };
                removeMenu.Items.Add(item);
            }
            submenu.Items.Add(new NativeMenuItem(Strings.Servers_Remove) { Menu = removeMenu });
        }

        _trayServersItem.IsVisible = servers.Count > 0;
    }

    // MARK: - Choix et ajout d'un serveur

    /// <summary>
    /// Saisie d'une adresse de serveur : au premier lancement, ou pour en
    /// ajouter un.
    /// </summary>
    private void ShowServerSetup()
    {
        if (SettingsPanel.IsVisible) CloseSettings();

        // Premier lancement : rien vers quoi revenir, donc pas d'« Annuler ».
        bool firstRun = Settings.Servers.Count == 0;
        ServerTitle.Text = firstRun ? Strings.Login_Welcome : Strings.Servers_AddTitle;
        ServerCancelButton.IsVisible = !firstRun;
        ServerHostBox.Text = "";
        ServerSelfSignedCheck.IsChecked = false;
        ServerStatusText.Text = "";
        ServerContinueButton.IsEnabled = true;
        ShowOnly(ServerPanel);
        if (firstRun) SetHeader(null, null, HeaderStatus.Idle);
        ServerHostBox.Focus();
    }

    /// <summary>Renonce à l'ajout : retour à la liste, au chargement ou à la connexion.</summary>
    private void ServerCancel_Click(object? sender, RoutedEventArgs e) => ReturnFromServerSetup();

    private void ReturnFromServerSetup()
    {
        if (Settings.Servers.Count == 0) return;   // premier lancement : rien derrière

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

    private void ServerHostBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            ServerContinue_Click(sender, e);
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            ReturnFromServerSetup();
        }
    }

    /// <summary>
    /// Vérifie que le serveur répond, l'enregistre et bascule dessus. Un
    /// serveur déjà enregistré n'est pas dupliqué : on bascule sur sa fiche.
    /// </summary>
    private async void ServerContinue_Click(object? sender, RoutedEventArgs e)
    {
        if (!ServerContinueButton.IsEnabled) return;

        var profile = new ServerProfile
        {
            Host = (ServerHostBox.Text ?? "").Trim(),
            AllowSelfSigned = ServerSelfSignedCheck.IsChecked == true,
        };
        if (profile.BaseUri is not { } uri)
        {
            ServerStatusText.Text = string.IsNullOrEmpty(profile.Host)
                ? Strings.App_ServerAddressMissing
                : Strings.App_ServerAddressInvalid;
            ServerHostBox.Focus();
            return;
        }

        // Retenue sous sa forme canonique, nom[:port].
        profile.Host = uri.Authority;

        ServerContinueButton.IsEnabled = false;
        ServerStatusText.Text = string.Format(Strings.App_ServerChecking, profile.Host);
        var error = await MeshServerConnection.ProbeAsync(profile);
        ServerContinueButton.IsEnabled = true;
        if (error is not null)
        {
            ServerStatusText.Text = error;
            ServerHostBox.Focus();
            return;
        }

        var existing = ServerCatalog.FindByHost(Settings, profile.Host);
        if (existing is not null && existing.Id == Settings.ActiveServerId)
        {
            // C'est le serveur en cours : rien à changer, sauf l'option du
            // certificat qu'on vient peut-être de cocher.
            Settings.AllowSelfSigned = profile.AllowSelfSigned;
            Settings.Save();
            ReturnFromServerSetup();
            return;
        }

        // Confirmer avant d'enregistrer : un refus ne doit rien laisser derrière.
        if (!await ConfirmCloseSessionsAsync(existing?.Label ?? profile.Host)) return;

        var server = ServerCatalog.Add(Settings, profile.Host, profile.AllowSelfSigned);
        Log.Info($"Serveur choisi : {server.Host}", "Réglages");
        await SwitchServerAsync(server.Id, confirmed: true);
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
        var target = ServerCatalog.Find(Settings, id);
        if (target is null) return;

        if (id == Settings.ActiveServerId)
        {
            // Déjà le serveur actif : seulement revenir de l'écran d'ajout.
            if (ServerPanel.IsVisible) ReturnFromServerSetup();
            return;
        }

        if (!confirmed && !await ConfirmCloseSessionsAsync(target.Label)) return;

        Log.Info($"Bascule vers le serveur {target.Host}", "Serveur");
        if (SettingsPanel.IsVisible) CloseSettings();
        _password = null;
        DisposeConnection();

        ServerCatalog.SwitchTo(Settings, id);
        Settings.Save();

        ResetServerView();
        ConnectOrShowLogin();
    }

    /// <summary>
    /// Demande confirmation quand des sessions sont ouvertes : elles reposent
    /// sur la liaison au serveur et seront fermées.
    /// </summary>
    private async Task<bool> ConfirmCloseSessionsAsync(string targetLabel)
    {
        var sessions = OpenSessionCount;
        if (sessions == 0) return true;

        var message = sessions == 1
            ? string.Format(Strings.Servers_SwitchConfirm_One, targetLabel)
            : string.Format(Strings.Servers_SwitchConfirm_Other, targetLabel, sessions);
        return await Dialogs.ConfirmAsync(this, Strings.Servers_SwitchConfirmTitle, message, danger: false);
    }

    /// <summary>
    /// Remet la fenêtre dans l'état du serveur actif : formulaire de connexion,
    /// en-tête, dossiers repliés, filtres. Appelé après une bascule ou un retrait.
    /// </summary>
    private void ResetServerView()
    {
        // État d'affichage propre au serveur quitté.
        _collapsedGroups.Clear();
        _selectedFolderKey = null;
        _folderRows = new();
        FolderFilterBox.Text = "";
        SearchBox.Text = "";

        if (_quickSearch is not null)
        {
            try { _quickSearch.Close(); } catch { /* déjà en fermeture */ }
            _quickSearch = null;
        }

        // Formulaire de connexion repris de zéro pour ce serveur.
        PassBox.Text = "";
        TokenBox.Text = "";
        TwoFactorPanel.IsVisible = false;
        StatusText.Text = "";

        SetHeader(Settings.Host, null, HeaderStatus.Idle);
        UpdateTrayTooltip();
        RefreshTrayServers();
    }

    /// <summary>
    /// Ouvre la session du serveur actif si ses identifiants sont mémorisés —
    /// un jeton de connexion suffit, même sans mot de passe enregistré —,
    /// sinon affiche l'écran de connexion (ou le choix du serveur, s'il n'y en
    /// a aucun).
    /// </summary>
    private void ConnectOrShowLogin()
    {
        if (string.IsNullOrWhiteSpace(Settings.Host))
        {
            ShowServerSetup();
            return;
        }

        var saved = Settings.RememberPassword && !string.IsNullOrEmpty(Settings.Username)
            ? Keychain.Read(PasswordAccount(Settings.Host, Settings.Username))
            : null;
        var hasToken = !string.IsNullOrEmpty(Settings.Username)
                       && StoredLoginToken(Settings.Host, Settings.Username) is not null;
        if ((!string.IsNullOrEmpty(saved) || hasToken) && !string.IsNullOrEmpty(Settings.Username))
            _ = ConnectAsync(Settings.Username, saved ?? "", token: null, automatic: true);
        else
            ShowLogin();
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
        var server = ServerCatalog.Find(Settings, id);
        if (server is null) return;

        bool isActive = id == Settings.ActiveServerId;
        // La fiche du serveur actif peut être en retard sur ses champs à plat.
        var user = isActive ? Settings.Username : server.Username;
        var token = string.IsNullOrEmpty(user) ? null : StoredLoginToken(server.Host, user);
        bool canRevoke = isActive && _connection is { State: ConnectionState.Connected };

        var message = string.Format(Strings.Servers_RemoveConfirm, server.Label);
        if (isActive && OpenSessionCount > 0)
            message += "\n\n" + Strings.Servers_RemoveSessionsNote;
        if (token is not null && !canRevoke)
            message += "\n\n" + Strings.Servers_RemoveTokenNote;

        if (!await Dialogs.ConfirmAsync(this, Strings.Servers_RemoveConfirmTitle, message))
            return;

        if (isActive)
        {
            // Révoquer tant que la liaison est ouverte : après, plus rien ne
            // permet de joindre le serveur.
            if (token is { } stored && canRevoke)
            {
                try { await _connection!.RevokeLoginTokenAsync(stored.User); }
                catch (Exception ex) { Log.Warning($"Révocation du jeton impossible : {ex.Message}", "Serveur"); }
            }

            if (SettingsPanel.IsVisible) CloseSettings();
            _password = null;
            DisposeConnection();
        }

        // Secrets du Trousseau et certificat retenu : plus rien ne doit rester
        // de ce serveur.
        if (!string.IsNullOrEmpty(user))
        {
            Keychain.Delete(PasswordAccount(server.Host, user));
            Keychain.Delete(CookieAccount(server.Host, user));
            Keychain.Delete(TokenUserAccount(server.Host, user));
            Keychain.Delete(TokenPassAccount(server.Host, user));
        }
        CertificateTrust.Forget(server.Host);

        ServerCatalog.Remove(Settings, id);
        Settings.Save();
        ShowToast(string.Format(Strings.Servers_Removed, server.Label));

        if (isActive)
        {
            ResetServerView();
            ConnectOrShowLogin();
        }
        else
        {
            SetHeader(Settings.Host, _connection?.UserInfo?.Name);
            RefreshTrayServers();
        }
    }
}
