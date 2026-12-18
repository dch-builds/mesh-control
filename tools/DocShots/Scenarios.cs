using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

namespace MeshControl.DocShots;

/// <summary>
/// Scénarios de capture, joués dans l'ordre pour chaque langue. Chacun part
/// de la fenêtre principale connectée, et y revient (Reset) en fin de course.
/// Le nom d'un scénario est celui de l'image produite.
///
/// Les textes se citent en français (s.T["…"]) ou par leur clé (s.T.Key("…"))
/// et sont traduits par la table de l'application ; les machines aussi
/// (s.Cast.Machine("COMPTA-01")).
///
/// Règles : saisie par UI Automation (valeur, case, sélection) ; souris
/// réelle seulement là où WPF l'exige (survol, pastilles à bascule, clic
/// droit) et toujours sur une fenêtre de Mesh Control ; jamais de boîte de
/// dialogue système, ni de bouton qui agit sur ce poste.
/// </summary>
internal static class Scenarios
{
    public static List<Scenario> All() =>
    [
        // MARK: - Liste des appareils

        new("device-list", "Fenêtre principale : liste groupée, favoris, récents, états", s =>
        {
            s.Ui.Front(s.Main);
            Ui.MouseAway();
            s.Save("device-list", s.Main);
        }),

        new("device-list-hover", "Actions rapides au survol d'une ligne", s =>
        {
            s.Ui.Front(s.Main);
            var row = s.DeviceRow("ACCUEIL-01");
            // Vrai déplacement de souris : les actions rapides n'apparaissent
            // qu'à réception de WM_MOUSEMOVE.
            Ui.Hover(row);
            Ui.WaitUntil(() => Buttons(row) > 1, "actions rapides au survol", 4000);
            Thread.Sleep(300);
            s.Save("device-list-hover", s.Main, marks: [new Highlight(row, Padding: 2)]);
            Ui.MouseAway();
        }),

        new("device-list-filter", "Filtre par système (puce Linux) et compteurs", s =>
        {
            s.Ui.Front(s.Main);
            // Vrai clic : la puce est un bouton à bascule dont seul le clic filtre.
            var linux = s.Chip("Linux");
            Ui.Click(linux);
            Ui.MouseAway();
            Ui.WaitUntil(() => Ui.IsOn(linux) && !Ui.IsOn(s.Chip(s.T.Key("Process_ChipAll"))), "filtre Linux actif", 4000);
            Thread.Sleep(700);
            s.Save("device-list-filter", s.Main, marks: [new Highlight(linux, 1)]);
            Ui.Click(s.Chip(s.T.Key("Process_ChipAll")));
            Ui.MouseAway();
        }),

        new("device-list-search", "Recherche instantanée", s =>
        {
            s.Ui.Front(s.Main);
            var box = s.Ui.Get(s.Main, "SearchBox");
            Ui.SetText(box, "srv");
            Ui.MouseAway();
            s.Save("device-list-search", s.Main, marks: [new Highlight(box, 1)]);
        }),

        new("device-list-folders", "Disposition avec la barre latérale des dossiers", s =>
        {
            s.Ui.Front(s.Main);
            s.ShowFolderPane(true);
            Ui.MouseAway();
            s.Save("device-list-folders", s.Main);
            s.ShowFolderPane(false);
        }),

        new("device-list-selection", "Sélection multiple et barre d'actions groupées", s =>
        {
            s.Ui.Front(s.Main);
            Ui.SetText(s.Ui.Get(s.Main, "SearchBox"), s.Cast.Path("COMPTA", "ACCT"));
            Thread.Sleep(600);
            // La ligne du dossier Comptabilité : la dernière, sous les favoris et récents éventuels.
            s.SelectMachines(groupRow: true, "COMPTA-02", "COMPTA-03", "COMPTA-04");
            var expected = string.Format(s.T.Key("List_SelectionCount"), 3, 2);
            Ui.WaitUntil(() => s.Ui.Get(s.Main, "SelectionText").Current.Name == expected, $"« {expected} »", 4000);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("device-list-selection", s.Main, marks: [new Highlight(s.SelectionBarArea(), 1, Padding: 3)]);
            s.ClearSelection();
        }),

        new("device-list-folder-menu", "Menu d'un dossier de la barre latérale", s =>
        {
            s.Ui.Front(s.Main);
            s.ShowFolderPane(true);
            var folder = s.FolderItem(s.Cast.Path("Télétravail", "Remote workers"));
            Ui.RightClick(folder, atBottom: true);
            s.Ui.MenuItem(s.T.Key("Main_FolderPin"));
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("device-list-folder-menu", s.Main, popups: true, marks: [new Highlight(folder, 1, Padding: 2)]);
            Ui.Keys("{ESC}", 300);
            Ui.Select(s.FolderItem(s.T.Key("List_AllMachines")));
            s.ShowFolderPane(false);
        }),

        new("device-menu", "Menu contextuel d'une machine", s =>
        {
            s.Ui.Front(s.Main);
            // Une ligne haute de la liste : le menu s'ouvre vers le bas, dans la fenêtre.
            var row = s.DeviceRow("COMPTA-01");
            Ui.Select(row);
            Ui.RightClick(row);
            s.Ui.InPopups("MenuDesktop");
            s.Save("device-menu", s.Main, popups: true);
        }),

        new("device-menu-offline", "Menu d'une machine hors ligne : Me prévenir à son retour", s =>
        {
            s.Ui.Front(s.Main);
            var offline = s.Chip(s.T.Key("SysInfo_Offline"));
            Ui.Click(offline);
            Ui.MouseAway();
            Ui.WaitUntil(() => Ui.IsOn(offline), "filtre Hors ligne actif", 4000);
            // La machine en première ligne : son long menu tient alors dans la fenêtre.
            Ui.SetText(s.Ui.Get(s.Main, "SearchBox"), s.Cast.Path("COMPTA", "ACCT"));
            Thread.Sleep(700);
            var row = s.DeviceRows("COMPTA-04")[0];
            Ui.Select(row);
            Ui.RightClick(row);
            var watch = s.Ui.InPopups("MenuWatch");
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("device-menu-offline", s.Main, popups: true, marks: [new Highlight(watch, 1, Padding: 1)]);
            Ui.Keys("{ESC}", 300);
            Ui.Click(s.Chip(s.T.Key("Process_ChipAll")));
            Ui.MouseAway();
        }),

        new("folder-wake-menu", "Cas concret : réveiller les machines hors ligne d'un dossier", s =>
        {
            string[] asleep = ["COMPTA-02", "COMPTA-03"];
            try
            {
                foreach (var m in asleep) s.Server.Post($"/demo/nodes/{s.Cast.Machine(m)}/offline");
                s.Ui.Front(s.Main);
                s.ShowFolderPane(true);
                var toggle = s.Ui.Get(s.Main, "ToggleViewButton");
                var folder = s.FolderItem(s.Cast.Path("Comptabilité", "Accounting"));
                var wakeLabel = string.Format(s.T.Key("Main_FolderWakeOffline"), 3);
                // Le menu se compose à l'ouverture : attendre que les deux
                // machines soient comptées hors ligne avant de l'ouvrir.
                Thread.Sleep(1200);
                Ui.RightClick(folder, atBottom: true);
                var wake = s.Ui.MenuItem(wakeLabel);
                Ui.MouseAway();
                Thread.Sleep(300);
                s.Save("folder-wake-menu", s.Main, popups: true, marks:
                [
                    new Highlight(toggle, 1, Padding: 2),
                    new Highlight(folder, 2, Padding: 2),
                    new Highlight(wake, 3, Padding: 1),
                ]);
                Ui.Keys("{ESC}", 300);
            }
            finally
            {
                foreach (var m in asleep) s.Server.Post($"/demo/nodes/{s.Cast.Machine(m)}/online");
                Thread.Sleep(800);
                if (Ui.ById(s.Main, "FolderList") is { } list && !list.Current.IsOffscreen && list.Current.BoundingRectangle.Width > 0)
                {
                    Ui.Select(s.FolderItem(s.T.Key("List_AllMachines")));
                    s.ShowFolderPane(false);
                }
            }
        }),

        new("notify-when-back", "Cas concret : être prévenu du retour d'un portable", s =>
        {
            s.Ui.Front(s.Main);
            foreach (var m in new[] { "PORTABLE-03", "PORTABLE-02" })
            {
                var row = s.DeviceRow(m);
                Ui.Select(row);
                Ui.RightClick(row);
                Ui.Invoke(s.Ui.InPopups("MenuWatch"));
                Thread.Sleep(400);
            }
            s.ClearSearch();
            Ui.MouseAway();
            ScrollListToGroup(s, s.Cast.Path("Télétravail", "Remote workers"));

            var back = s.Cast.Machine("PORTABLE-02");
            var toast = string.Format(s.T.Key("Device_BackOnlineToast"), back);
            try
            {
                s.Server.Post($"/demo/nodes/{back}/online");
                var text = s.Ui.Get(s.Main, "ToastText");
                Ui.WaitUntil(() => text.Current.Name == toast && text.Current.BoundingRectangle.Width > 0, $"« {toast} »", 5000);
                Thread.Sleep(250);   // fondu d'apparition
                var check = Ui.ByName(s.Main, "✓")!;
                var watched = s.DeviceRows("PORTABLE-03")[^1];
                s.Save("notify-when-back", s.Main, marks:
                [
                    new Highlight(watched, 1, Padding: 1),
                    new Highlight(Ui.Grow(Ui.Union(check, text), 16, 11, 16, 11), 2, Padding: 2),
                ]);
            }
            finally
            {
                // État de départ : PORTABLE-02 hors ligne, plus aucune alerte.
                s.Server.Post($"/demo/nodes/{back}/offline");
                Thread.Sleep(600);
                var row = s.DeviceRow("PORTABLE-03");
                Ui.Select(row);
                Ui.RightClick(row);
                Ui.Invoke(s.Ui.InPopups("MenuWatch"));
                Thread.Sleep(300);
            }
        }),

        // MARK: - Recherche rapide

        new("quick-search", "Palette de recherche rapide (Ctrl+Alt+W)", s =>
        {
            var palette = OpenQuickSearch(s);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("quick-search", palette, popups: true, marks:
            [
                new Highlight(s.Ui.Get(palette, "QueryBox"), 1),
                new Highlight(s.Ui.Get(palette, "ResultList"), 2),
                new Highlight(s.Ui.Get(palette, "HintText"), 3, Padding: 3),
            ]);
            Ui.Keys("{ESC}", 300);
        }),

        new("quick-search-actions", "Recherche rapide : actions d'une machine (Tab)", s =>
        {
            var palette = OpenQuickSearch(s);
            Ui.SetText(s.Ui.Get(palette, "QueryBox"), s.Cast.Machine("COMPTA-04"));
            Thread.Sleep(500);
            Ui.Keys("{TAB}", 500);
            var label = s.Ui.Get(palette, "ContextLabel");
            Ui.WaitUntil(() => !label.Current.IsOffscreen && label.Current.BoundingRectangle.Width > 0, "actions de la machine", 4000);
            Ui.MouseAway();
            s.Save("quick-search-actions", palette, popups: true, marks:
            [
                new Highlight(Ui.Grow(label.Current.BoundingRectangle, 12, 8, 12, 8), 1),
                new Highlight(s.Ui.Get(palette, "ResultList"), 2),
            ]);
            Ui.Keys("{ESC}", 300);
            Ui.Keys("{ESC}", 300);
        }),

        // MARK: - Bureau à distance

        new("remote-desktop", "Session de bureau à distance", s =>
        {
            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(3000);
            Ui.MouseAway();
            s.Save("remote-desktop", w);
        }),

        new("remote-desktop-quality", "Choix de la qualité d'image", s =>
        {
            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(2500);
            s.Ui.Front(w);
            var combo = s.Ui.Get(w, "QualityCombo");
            Ui.Expand(combo);
            s.Save("remote-desktop-quality", w, popups: true);
            Ui.Collapse(combo);
        }),

        new("remote-desktop-shortcuts", "Menu des raccourcis clavier", s =>
        {
            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(2500);
            s.Ui.Front(w);
            Ui.Invoke(s.Ui.Get(w, "ShortcutsButton"));
            Thread.Sleep(500);
            s.Save("remote-desktop-shortcuts", w, popups: true);
        }),

        new("remote-desktop-toolbar", "Barre d'outils du bureau à distance, éléments numérotés", s =>
        {
            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(2000);
            // Fenêtre élargie : toute la barre tient, avec ses libellés et sans
            // menu ⋯ de débordement.
            WidenDesktop(s, w);
            Ui.MouseAway();
            Thread.Sleep(500);
            string[] ids =
            [
                "TitleText", "QualityCombo", "FrameRateCombo", "DisplayButton", "FitCheck", "RefreshButton",
                "ShortcutsButton", "PasteButton", "PasteTypingButton", "ClipboardSyncButton", "CopyFromRemoteButton",
                "ScreenshotButton", "ZoomButton", "ViewOnlyButton", "ReleaseModifiersButton", "FullscreenButton",
                "PowerButton", "MoreButton",
            ];
            var elements = ids.Select(id => s.Ui.Get(w, id)).ToList();
            var marks = elements.Select((e, i) => new Highlight(e, i + 1, Padding: 1, Badge: BadgeAt.Below)).ToList();
            // La barre est un Border, absent d'UI Automation : sa zone va du
            // point d'état (18 px à gauche du titre) au bouton ⋯, et descend
            // assez pour les pastilles posées sous les éléments.
            var all = Ui.Union(elements.ToArray());
            var bar = new System.Windows.Rect(all.Left - 24, all.Top - 8, all.Width + 24 + 10, all.Height + 8 + 36);
            s.Save("remote-desktop-toolbar", w, marks: marks, crop: bar, cropMargin: 0);
        }),

        new("remote-desktop-displays", "Menu des écrans d'une machine à deux écrans", s =>
        {
            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(2500);
            s.Ui.Front(w);
            Ui.Invoke(s.Ui.Get(w, "DisplayButton"));
            s.Ui.MenuItem(s.T.Key("Desktop_AllDisplays"));
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("remote-desktop-displays", w, popups: true);
            Ui.Keys("{ESC}", 300);
        }),

        new("remote-desktop-fullscreen", "Barre flottante du plein écran", s =>
        {
            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(2500);
            s.Ui.Front(w);
            Ui.Invoke(s.Ui.Get(w, "FullscreenButton"));
            Thread.Sleep(1500);
            try
            {
                var screen = w.Current.BoundingRectangle;
                // Souris portée tout en haut de l'écran : la barre descend. On
                // la pose ensuite sur le titre de la barre, sans bouton survolé,
                // pour qu'elle reste affichée. Repliée, la barre est absente
                // d'UI Automation : on la cherche à chaque passage.
                AutomationElement? shown = null;
                Ui.WaitUntil(() =>
                {
                    Ui.HoverAt((int)(screen.Left + screen.Width / 2), (int)screen.Top + 1, 300);
                    shown = Ui.ById(w, "FullscreenBarTitle");
                    return shown is not null && shown.Current.BoundingRectangle.Width > 0 && !shown.Current.IsOffscreen;
                }, "barre du plein écran", 6000);
                var bar = shown!;
                var t = bar.Current.BoundingRectangle;
                Ui.HoverAt((int)(t.Left + t.Width / 2), (int)(t.Top + t.Height / 2), 600);

                var shot = Ui.ButtonWithTip(w, s.T.Key("Desktop_ScreenshotTip"))
                           ?? throw new InvalidOperationException("bouton de capture de la barre introuvable");
                var quit = Ui.ButtonWithTip(w, s.T.Key("Desktop_ExitFullScreenTip"))
                           ?? throw new InvalidOperationException("bouton Quitter de la barre introuvable");
                var items = new[]
                {
                    bar, s.Ui.Get(w, "BarPasteButton"), s.Ui.Get(w, "BarTypingButton"), s.Ui.Get(w, "BarSyncButton"),
                    s.Ui.Get(w, "BarShortcutsButton"), s.Ui.Get(w, "BarCtrlAltDelButton"), s.Ui.Get(w, "BarViewOnlyButton"),
                    shot, quit,
                };
                var marks = items.Select((e, i) => new Highlight(e, i + 1, Padding: 1, Badge: BadgeAt.Below)).ToList();
                // Le Border de la barre : du point d'état au bouton Quitter, avec ses marges.
                var area = Ui.Grow(Ui.Union(items), 22, 5, 9, 6);
                s.Save("remote-desktop-fullscreen", w, marks: marks, crop: Ui.Grow(area, 0, 0, 0, 30), cropMargin: 40);
                Ui.Invoke(quit);
            }
            finally
            {
                Ui.MouseAway();
                Thread.Sleep(800);
                // Toujours ressortir du plein écran, même après un échec (la
                // fenêtre se ferme de toute façon au retour à l'état initial).
                try
                {
                    if (w.Current.BoundingRectangle.Height >= System.Windows.SystemParameters.PrimaryScreenHeight - 1
                        && Ui.ButtonWithTip(w, s.T.Key("Desktop_ExitFullScreenTip")) is { } exit)
                        Ui.Invoke(exit);
                }
                catch { }
            }
        }),

        new("remote-desktop-troubleshoot", "Cas concret : mode Dépannage sur une liaison lente", s =>
        {
            var w = s.OpenFromList("PORTABLE-01", "MenuDesktop");
            Thread.Sleep(2500);
            WidenDesktop(s, w);   // « Image nette » écrit en toutes lettres, pas réduit à son icône
            var combo = s.Ui.Get(w, "QualityCombo");
            s.Ui.ChooseInCombo(combo, s.T.Key("Desktop_QualityTroubleshoot"));
            // Le texte d'état « mode dépannage » allonge la barre : on l'élargit encore au besoin.
            WidenDesktop(s, w);
            var refresh = s.Ui.Get(w, "RefreshButton");
            Ui.WaitUntil(() => refresh.Current.Name == s.T.Key("Desktop_SharpImage"), "bouton Image nette", 4000);
            Ui.MouseAway();
            Thread.Sleep(1500);
            s.Save("remote-desktop-troubleshoot", w, marks:
            [
                new Highlight(combo, 2, Padding: 2),
                new Highlight(refresh, 3, Padding: 2),
            ]);
        }),

        // MARK: - Terminal, SSH et outils

        new("terminal", "Terminal sur un serveur Linux", s =>
        {
            var w = s.OpenFromList("SRV-WEB01", "MenuTerminal");
            // Fenêtre élargie : la barre du terminal tient sans se resserrer.
            Ui.Place(w, 260, 120, 1400, 760);
            Thread.Sleep(2500);
            s.Ui.Front(w);
            Ui.Type("systemctl status nginx");
            Ui.Keys("{ENTER}", 600);
            Ui.Type("df -h");
            Ui.Keys("{ENTER}", 800);
            Ui.MouseAway();
            s.Save("terminal", w);
        }),

        new("terminal-commands", "Terminal Windows : menu Commandes, sous-menu Informations", s =>
        {
            var w = s.OpenFromList("COMPTA-02", "MenuTerminal");
            // Fenêtre élargie : la barre (shell, compte, boutons) tient sans se
            // resserrer. Calée sur le bord droit de l'écran : le sous-menu, faute
            // de place à droite, s'ouvre à gauche, dans la fenêtre.
            Ui.Place(w, 1920 - 1400, 120, 1400, 760);
            var identity = s.Ui.Get(w, "IdentityText");
            Ui.WaitUntil(() => identity.Current.Name.Length > 0 && identity.Current.BoundingRectangle.Width > 0,
                         "compte du shell", 15000);
            Thread.Sleep(800);
            s.Ui.Front(w);
            var commands = s.Ui.Get(w, "CommandsButton");
            Ui.Invoke(commands);
            var info = s.Ui.MenuItem(s.T.Key("QuickCmd_Info"));
            Ui.Hover(info, 900);
            s.Save("terminal-commands", w, popups: true, marks:
            [
                new Highlight(s.Ui.Get(w, "ShellCombo"), 1, Padding: 2),
                new Highlight(Ui.Grow(identity.Current.BoundingRectangle, 7, 3, 7, 3), 2, Padding: 2),
                new Highlight(s.Ui.Get(w, "DesktopButton"), 3, Padding: 2),
                new Highlight(commands, 4, Padding: 2),
                new Highlight(s.Ui.ButtonWithText(w, s.T.Key("Terminal_Search")), 5, Padding: 2),
                new Highlight(s.Ui.Get(w, "ReconnectButton"), 6, Padding: 2),
            ]);
            Ui.MouseAway();
            Ui.Keys("{ESC}", 200);
            Ui.Keys("{ESC}", 200);
        }),

        new("ssh-login", "Terminal SSH : bandeau des identifiants rempli", s =>
        {
            var w = s.OpenFromList("SRV-WEB01", "MenuSsh");
            var user = s.Ui.Get(w, "UserBox");
            Ui.WaitUntil(() => !user.Current.IsOffscreen && user.Current.BoundingRectangle.Width > 0, "bandeau Identifiants SSH", 15000);
            Ui.SetText(user, "admin");
            // Mot de passe posé sans clavier.
            Ui.SetText(s.Ui.Get(w, "PassBox"), "demo-ssh");
            var remember = s.Ui.Get(w, "RememberCheck");
            Ui.SetToggle(remember, false);
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("ssh-login", w, marks:
            [
                new Highlight(user, 1, Padding: 2),
                new Highlight(s.Ui.Get(w, "PassBox"), 2, Padding: 2),
                new Highlight(remember, 3, Padding: 2),
                new Highlight(s.Ui.ButtonWithText(w, s.T.Key("Ssh_SignIn")), 4, Padding: 2),
            ]);
        }),

        new("processes", "Fenêtre Processus : pastille Utilisateurs, notepad.exe sélectionné", s =>
        {
            var w = s.OpenFromList("COMPTA-02", "MenuProcesses");
            var list = s.Ui.Get(w, "ProcessList");
            Ui.WaitUntil(() => list.FindAll(TreeScope.Children, Condition.TrueCondition).Count > 5, "liste des processus", 15000);
            s.Ui.Front(w);
            var chip = s.Ui.Get(w, "ChipUser");
            Ui.Click(chip);
            Ui.WaitUntil(() => Ui.IsOn(chip), "pastille Utilisateurs", 4000);
            Thread.Sleep(500);
            var notepad = s.Ui.GetByName(list, "notepad.exe");
            Ui.Select(Ui.WaitFor(() => Ancestor(notepad, ControlType.ListItem, ControlType.DataItem), "ligne notepad.exe"));
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("processes", w, marks:
            [
                new Highlight(s.Ui.Get(w, "FilterBox"), 1, Padding: 3),
                new Highlight(chip, 2, Padding: 2),
                new Highlight(s.Ui.Get(w, "AutoRefreshToggle"), 3, Padding: 2),
                new Highlight(s.Ui.Get(w, "RefreshButton"), 4, Padding: 2),
                new Highlight(s.Ui.Get(w, "KillButton"), 5, Padding: 2),
            ]);
        }),

        new("share-link", "Partager un lien : formulaire du nouveau partage rempli", s =>
        {
            var w = s.OpenFromList("COMPTA-02", "MenuShare");
            var guest = s.Ui.Get(w, "GuestBox");
            Ui.SetText(guest, s.Cast.Path("Prestataire Factures Pro", "Invoice Pro contractor"));
            Ui.SetToggle(s.Ui.Get(w, "DesktopCheck"), true);
            Ui.SetToggle(s.Ui.Get(w, "TerminalCheck"), false);
            Ui.SetToggle(s.Ui.Get(w, "FilesCheck"), false);
            Ui.SetToggle(s.Ui.Get(w, "ViewOnlyCheck"), false);
            var consent = s.Ui.Get(w, "ConsentCombo");
            s.Ui.ChooseInCombo(consent, s.T.Key("Share_ConsentPrompt"));
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("share-link", w, marks:
            [
                new Highlight(guest, 1, Padding: 2),
                new Highlight(s.Ui.Get(w, "DurationCombo"), 2, Padding: 2),
                new Highlight(s.Ui.Get(w, "DesktopCheck"), 3, Padding: 2),
                new Highlight(consent, 4, Padding: 2),
                new Highlight(s.Ui.Get(w, "ViewOnlyCheck"), 5, Padding: 2),
                new Highlight(s.Ui.Get(w, "CreateButton"), 6, Padding: 2),
            ]);
        }),

        // MARK: - Tunnels de ports

        new("tunnel-dialog", "Ouvrir un tunnel : page web d'une imprimante du réseau de la machine", s =>
        {
            var w = s.OpenFromList("ACCUEIL-01", "MenuTunnel");
            var kind = s.Ui.Get(w, "KindCombo");
            s.Ui.ChooseInCombo(kind, s.T.Key("Tunnel_KindHttp"));
            var target = s.Ui.Get(w, "TargetCombo");
            s.Ui.ChooseInCombo(target, s.T.Key("Tunnel_TargetNetwork"));
            var address = s.Ui.Get(w, "TunnelAddress");
            Ui.SetText(address, "192.0.2.40");
            var launch = s.Ui.Get(w, "LaunchCheck");
            var remember = s.Ui.Get(w, "RememberCheck");
            Ui.SetToggle(launch, true);
            Ui.SetToggle(remember, true);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("tunnel-dialog", w, marks:
            [
                new Highlight(kind, 1, Padding: 2),
                new Highlight(target, 2, Padding: 2),
                new Highlight(address, 3, Padding: 2),
                new Highlight(s.Ui.Get(w, "TunnelLocalPort"), 4, Padding: 2),
                new Highlight(launch, 5, Padding: 2),
                new Highlight(remember, 6, Padding: 2),
            ]);
            Ui.Keys("{ESC}", 400);
        }),

        new("tunnel-panel", "Panneau des tunnels ouverts, sous la pastille de l'en-tête", s =>
        {
            s.Ui.CloseOtherWindows();
            CloseTunnels(s);
            // Page web du serveur de démonstration, jointe par le tunnel : du trafic s'affiche.
            var web = OpenTunnel(s, "ACCUEIL-01", "Tunnel_KindHttps", remember: false);
            OpenTunnel(s, "ACCUEIL-01", "Tunnel_KindRdp", remember: true);
            FetchThrough(web);
            s.Ui.Front(s.Main);
            Ui.Invoke(s.Ui.Get(s.Main, "TunnelsPill"));
            s.Ui.InPopups("TunnelsCloseAllButton");
            Ui.MouseAway();
            Thread.Sleep(1500);
            s.Save("tunnel-panel", s.Main, popups: true);
            // Panneau refermé par sa pastille : sinon il garde la souris.
            Ui.Invoke(s.Ui.Get(s.Main, "TunnelsPill"));
            Thread.Sleep(500);
        }),

        new("tunnel-rdp-button", "Bouton RDP au survol d'une machine dont le tunnel RDP est mémorisé", s =>
        {
            s.Ui.Front(s.Main);
            var row = s.DeviceRows("ACCUEIL-01")[^1];
            var tip = s.T.Key("Tunnel_RdpButtonTip");
            AutomationElement? button = null;
            // Survol refait une fois : un panneau qui se referme peut l'avaler.
            for (var attempt = 0; attempt < 2 && button is null; attempt++)
            {
                Ui.MouseAway();
                Ui.Hover(row, 700);
                try
                {
                    button = Ui.WaitFor(() => s.Main.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, tip))
                        .Cast<AutomationElement>()
                        .FirstOrDefault(b => !b.Current.IsOffscreen && b.Current.BoundingRectangle.Width > 0), "bouton RDP", 4000);
                }
                catch (TimeoutException) when (attempt == 0) { }
            }
            s.Save("tunnel-rdp-button", s.Main, popups: true, marks: [new Highlight(button!, 1, Padding: 2)]);
            Ui.MouseAway();
        }),

        new("tunnel-menu", "Sous-menu Tunnels d'une machine : tunnel mémorisé, Nouveau tunnel, Oublier", s =>
        {
            s.Ui.Front(s.Main);
            // La machine seule dans la liste, en tête : son long menu s'ouvre vers le bas.
            Ui.SetText(s.Ui.Get(s.Main, "SearchBox"), s.Cast.Machine("ACCUEIL-01"));
            Thread.Sleep(700);
            var row = s.DeviceRows("ACCUEIL-01")[0];
            Ui.Select(row);
            Ui.Expand(MenuOf(s, row, "MenuTunnel"));
            s.Ui.MenuItem(s.T.Key("Main_ForgetTunnelMenu"));
            Thread.Sleep(400);
            s.Save("tunnel-menu", s.Main, popups: true);
            Ui.Keys("{ESC}", 300);
            Ui.Keys("{ESC}", 300);
            s.ClearSearch();
            CloseTunnels(s);
        }),
        // MARK: - Fichiers

        new("files", "Fichiers d'un serveur Windows", s =>
        {
            var w = OpenShares(s);
            var list = s.Ui.Get(w, "FileList");
            Ui.DoubleClick(s.Ui.GetByName(list, s.Cast.Path("Commun", "Common")));
            Ui.MouseAway();
            s.Save("files", w);
        }),

        new("files-menu", "Menu contextuel d'un dossier distant", s =>
        {
            var w = OpenShares(s);
            var list = s.Ui.Get(w, "FileList");
            Ui.RightClick(s.Ui.GetByName(list, s.Cast.Path("Comptabilité", "Accounting")), atBottom: true);
            s.Ui.InPopups("MenuRename");
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("files-menu", w, popups: true);
            Ui.Keys("{ESC}", 300);
        }),

        new("files-dual-pane", "Double volet : ce poste et la machine, envoi en cours", s =>
        {
            var w = OpenShares(s);
            var list = s.Ui.Get(w, "FileList");
            Ui.DoubleClick(s.Ui.GetByName(list, s.Cast.Path("Commun", "Common")));
            var dual = s.Ui.Get(w, "DualPaneButton");
            try
            {
                var local = SetDualPane(s, w, true);
                Thread.Sleep(500);
                // Deux fichiers inventés du dossier de démonstration, envoyés vers la machine.
                var first = s.Ui.GetByName(local, DemoLocalFolder.Files(s.Lang)[1].Name);
                var second = s.Ui.GetByName(local, DemoLocalFolder.Files(s.Lang)[3].Name);
                Ui.Select(Ui.WaitFor(() => Ancestor(first, ControlType.ListItem, ControlType.DataItem), "fichier local"));
                Ui.AddToSelection(Ui.WaitFor(() => Ancestor(second, ControlType.ListItem, ControlType.DataItem), "fichier local"));
                var send = s.Ui.Get(w, "SendLocalButton");
                Ui.Invoke(send);
                var title = s.Ui.Get(w, "TransferTitle");
                Ui.WaitUntil(() => !title.Current.IsOffscreen && title.Current.BoundingRectangle.Width > 0, "panneau des transferts", 8000);
                Thread.Sleep(1200);
                Ui.MouseAway();
                // Le panneau des transferts est une carte (Border) : on encadre son contenu visible.
                var parts = new[] { "TransferTitle", "TransferSubtitle", "ClearFinishedButton", "CancelTransferButton",
                                    "ToggleTransfersButton", "TransferList" }
                    .Select(id => Ui.ById(w, id))
                    .Where(e => e is not null && !e.Current.IsOffscreen && e.Current.BoundingRectangle.Width > 0)
                    .ToArray();
                var transfers = Ui.Grow(Ui.Union(parts!), 12, 10, 12, 8);
                var localPane = Ui.Grow(Ui.Union(s.Ui.Get(w, "LocalUpButton"), local), 12, 36, 0, 6);
                s.Save("files-dual-pane", w, marks:
                [
                    new Highlight(dual, 1, Padding: 2),
                    new Highlight(localPane, 2, Padding: 0),
                    new Highlight(send, 3, Padding: 2),
                    new Highlight(s.Ui.Get(w, "DownloadHereButton"), 4, Padding: 2),
                    new Highlight(list, 5, Padding: 2),
                    new Highlight(transfers, 6, Padding: 0),
                ]);
            }
            finally
            {
                // Le choix du double volet est retenu : on le rend.
                SetDualPane(s, w, false);
            }
        }),

        new("send-files", "Fenêtre Envoyer des fichiers : fichiers, appareils cochés, deux destinations", s =>
        {
            var files = OpenLocalPane(s);
            s.Ui.Front(s.Main);
            s.ClearSearch();
            // Machines sélectionnées dans la liste (favoris et récents, en
            // haut) : la fenêtre les coche et les place en tête de sa liste.
            s.SelectMachines(groupRow: false, "COMPTA-01", "COMPTA-02", "SRV-WEB01");
            var before = s.Ui.WindowHandles();
            Ui.Invoke(s.Ui.Get(s.Main, "SendFilesButton"));
            var w = s.Ui.NewWindow(before, "fenêtre Envoyer des fichiers");
            Thread.Sleep(800);
            foreach (var m in new[] { "COMPTA-01", "COMPTA-02", "SRV-WEB01" }) CheckDevice(s, w, m);
            Ui.WaitUntil(() => !s.Ui.Get(w, "UnixPathBox").Current.IsOffscreen, "destination Linux", 4000);
            // Deux fichiers inventés, glissés depuis le volet « Ce poste ».
            DropDemoFiles(s, files, w, 0, 1);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("send-files", w);
            s.Ui.Front(s.Main);
            s.ClearSelection();
        }),

        new("send-files-multiple", "Cas concret : un fichier vers trois postes, depuis la sélection", s =>
        {
            var files = OpenLocalPane(s);
            s.Ui.Front(s.Main);
            Ui.SetText(s.Ui.Get(s.Main, "SearchBox"), s.Cast.Path("COMPTA", "ACCT"));
            Thread.Sleep(600);
            s.SelectMachines(groupRow: true, "COMPTA-01", "COMPTA-02", "COMPTA-03");
            Ui.WaitUntil(() => s.SelectionBarShown, "barre de sélection", 4000);
            var before = s.Ui.WindowHandles();
            Ui.Invoke(s.Ui.Get(s.Main, "BulkSendFilesButton"));
            var w = s.Ui.NewWindow(before, "fenêtre Envoyer des fichiers");
            Thread.Sleep(800);
            // Le pilote d'imprimante du cas concret, glissé depuis le volet « Ce poste ».
            DropDemoFiles(s, files, w, 2);
            var button = s.Ui.Get(w, "SendButton");
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("send-files-multiple", w, marks: [new Highlight(button, Padding: 3)]);
            s.Ui.Front(s.Main);
            s.ClearSelection();
        }),

        // MARK: - Réglages

        new("settings", "Volet des réglages", s =>
        {
            s.OpenSettings();
            Ui.MouseAway();
            s.Save("settings", s.Main);
        }),

        new("settings-appearance", "Réglages : section Apparence (langue, thème, densité)", s =>
        {
            var viewer = s.OpenSettings();
            Ui.ScrollToTop(viewer, s.Ui.GetByName(viewer, s.T.Key("Settings_Appearance")), SettingsTop);
            Ui.MouseAway();
            s.Save("settings-appearance", s.Main, marks: [new Highlight(s.Ui.Get(s.Main, "LanguageCombo"), 1)]);
        }),

        // MARK: - Onglets (en dernier : le robot ouvre sinon chaque session dans sa fenêtre)

        new("sessions-tabs", "Sessions en onglets : bureau, terminal et fichiers", s =>
        {
            var viewer = s.OpenSettings();
            var tabs = s.Ui.Get(s.Main, "TabbedSessionsCheck");
            Ui.ScrollToTop(viewer, tabs, 120);
            Ui.SetToggle(tabs, true);
            Ui.Invoke(s.Ui.ButtonWithText(s.Main, s.T.Key("Common_Save")));
            Thread.Sleep(900);

            var w = s.OpenFromList("COMPTA-01", "MenuDesktop");
            Thread.Sleep(1500);
            AddTab(s, "SRV-WEB01", "MenuTerminal");
            AddTab(s, "SRV-FICHIERS", "MenuFiles");
            var tabControl = s.Ui.Get(w, "Tabs");
            Ui.WaitUntil(() => TabItems(tabControl).Count == 3, "trois onglets", 15000);
            Thread.Sleep(2500);
            s.Ui.Front(w);
            Ui.MouseAway();
            Thread.Sleep(400);

            var items = TabItems(tabControl);
            var marks = new List<Highlight> { new(Ui.Union(items.ToArray()), 1, Padding: 3) };
            var active = items.FirstOrDefault(t => t.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var p)
                                                   && ((SelectionItemPattern)p).Current.IsSelected);
            if (active is not null && Ui.ById(active, "CloseBtn") is { } close && close.Current.BoundingRectangle.Width > 0)
                marks.Add(new Highlight(close, 2, Padding: 2));
            s.Save("sessions-tabs", w, marks: marks);
        }),

        new("sessions-grid", "Bureaux ouverts d'un coup depuis la sélection, puis vue grille", s =>
        {
            SetTabbedSessions(s, true);

            // Cinq postes, dont un hors ligne (COMPTA-04) : quatre bureaux s'ouvrent.
            s.Ui.Front(s.Main);
            Ui.SetText(s.Ui.Get(s.Main, "SearchBox"), s.Cast.Path("COMPTA", "ACCT"));
            Thread.Sleep(600);
            s.SelectMachines(groupRow: true, "COMPTA-01", "COMPTA-02", "COMPTA-03", "COMPTA-04", "COMPTA-05");
            var before = s.Ui.WindowHandles();
            var open = s.Ui.Get(s.Main, "BulkOpenButton");
            Ui.Invoke(open);
            Thread.Sleep(400);
            var four = string.Format(s.T.Key("Device_Machines_Other"), 4);
            var desktops = s.Ui.InPopups(string.Format(s.T.Key("Main_OpenDesktopMany"), four));
            Ui.MouseAway();
            Thread.Sleep(300);
            s.Save("device-list-open-many", s.Main, popups: true,
                   marks: [new Highlight(open, 1, Padding: 2), new Highlight(desktops, 2, Padding: 2)]);
            Ui.Invoke(desktops);

            var w = s.Ui.NewWindow(before, "fenêtre des sessions");
            var tabControl = s.Ui.Get(w, "Tabs");
            Ui.WaitUntil(() => TabItems(tabControl).Count == 4, "quatre onglets", 15000);
            s.ClearSelection();

            var toggle = s.Ui.Get(w, "GridToggle");
            Ui.SetToggle(toggle, true);
            Thread.Sleep(4000);
            s.Ui.Front(w);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("sessions-grid", w, marks: [new Highlight(toggle, 1, Padding: 2)]);

            // Retour aux onglets : chaque bureau a regagné le sien.
            Ui.SetToggle(toggle, false);
            Thread.Sleep(1500);
            Ui.WaitUntil(() => TabItems(tabControl).Count == 4 && !Ui.IsOn(toggle), "retour aux onglets", 4000);

            // Maj+clic sur le troisième onglet : les trois premiers sont
            // sélectionnés ; leur croix les ferme d'un coup.
            s.Ui.Front(w);
            var tabs = TabItems(tabControl);
            Ui.ShiftClick(tabs[2]);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("sessions-tabs-selected", w, marks: [new Highlight(Ui.Union(tabs[0], tabs[1], tabs[2]), 1, Padding: 2)]);

            var close = tabs[1].FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
            Ui.Click(close);
            // Une seule session restante : le bandeau d'onglets se masque, la
            // fenêtre prend le nom de la dernière machine.
            var last = s.Cast.Machine("COMPTA-05");
            Ui.WaitUntil(() => TabItems(tabControl).Count <= 1 && w.Current.Name.StartsWith(last),
                         "fermeture des trois onglets", 6000);
        }),
    ];

    /// <summary>
    /// Passe de connexion à deux facteurs : nouvelle instance, serveur lancé
    /// avec --2fa, réglages préremplis (serveur, compte) sans mot de passe.
    /// </summary>
    public static List<Scenario> TwoFactor() =>
    [
        new("login-error", "Écran de connexion : mot de passe refusé", s =>
        {
            var main = s.Main;
            s.Ui.Front(main);
            var status = s.Ui.Get(main, "StatusText");
            Ui.SetText(s.Ui.Get(main, "PassBox"), "mauvais-mot-de-passe");
            Ui.Invoke(s.Ui.Get(main, "ConnectButton"));
            var expected = s.T.Key("Conn_InvalidCredentials");
            Ui.WaitUntil(() => status.Current.Name.Length > 0, "message d'erreur", 15000);
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("login-error", main, marks: [new Highlight(status, 1, Padding: 4)]);
            if (status.Current.Name != expected)
                throw new InvalidOperationException($"message inattendu : « {status.Current.Name} »");
        }, Pass.TwoFactor),

        new("login-two-factor", "Écran de connexion : code à deux facteurs", s =>
        {
            AskForCode(s);
            var main = s.Main;
            var token = s.Ui.Get(main, "TokenBox");
            Ui.SetText(token, "123456");
            Ui.MouseAway();
            Thread.Sleep(400);
            s.Save("login-two-factor", main, marks:
            [
                new Highlight(token, 1, Padding: 3),
                new Highlight(s.Ui.Get(main, "TrustDeviceCheck"), 2, Padding: 2),
                new Highlight(s.Ui.Get(main, "SendCodeButton"), 3, Padding: 2),
                new Highlight(s.Ui.Get(main, "ConnectButton"), 4, Padding: 3),
            ]);
            FinishTwoFactor(s);
        }, Pass.TwoFactor),

        new("settings-account", "Réglages : sections Serveur et Compte (poste mémorisé)", s =>
        {
            EnsureSignedIn(s);
            var viewer = s.OpenSettings();
            Ui.ScrollToTop(viewer, s.Ui.GetByName(viewer, s.T.Key("Settings_Server")), SettingsTop);
            Ui.MouseAway();
            var m = s.Main;
            s.Save("settings-account", m, marks:
            [
                new Highlight(s.Ui.Get(m, "HostBox"), 1, Padding: 2),
                new Highlight(s.Ui.Get(m, "SelfSignedCheck"), 2, Padding: 2),
                new Highlight(s.Ui.Get(m, "RememberSettingCheck"), 3, Padding: 2),
                new Highlight(s.Ui.Get(m, "TrustStateText"), 4, Padding: 3),
                new Highlight(s.Ui.Get(m, "TrustDeviceButton"), 5, Padding: 2),
                new Highlight(s.Ui.Get(m, "ForgetDeviceButton"), 6, Padding: 2),
                new Highlight(s.Ui.Get(m, "LogoutButton"), 7, Padding: 2),
            ]);
        }, Pass.TwoFactor),

        new("settings-behavior", "Réglages : sections Recherche rapide et Comportement", s =>
        {
            EnsureSignedIn(s);
            var viewer = s.OpenSettings();
            Ui.ScrollToTop(viewer, s.Ui.GetByName(viewer, s.T.Key("Settings_QuickSearch")), SettingsTop);
            Ui.MouseAway();
            var m = s.Main;
            // Aucune case n'est touchée : « Démarrer avec Windows » créerait une
            // vraie tâche planifiée sur ce poste.
            s.Save("settings-behavior", m, marks:
            [
                new Highlight(s.Ui.Get(m, "QuickSearchCheck"), 1, Padding: 2),
                new Highlight(s.Ui.Get(m, "HotkeyBox"), 2, Padding: 2),
                new Highlight(s.Ui.Get(m, "TrayCheck"), 3, Padding: 2),
                new Highlight(s.Ui.Get(m, "AutoStartCheck"), 4, Padding: 2),
                new Highlight(s.Ui.Get(m, "StartMinimizedCheck"), 5, Padding: 2),
            ]);
        }, Pass.TwoFactor),

        new("settings-updates", "Réglages : sections Mises à jour et Diagnostic", s =>
        {
            EnsureSignedIn(s);
            var viewer = s.OpenSettings();
            Ui.ScrollToEnd(viewer);
            Ui.MouseAway();
            var m = s.Main;
            // Repères seulement : aucun de ces boutons n'est cliqué (ils agissent sur ce poste).
            s.Save("settings-updates", m, marks:
            [
                new Highlight(s.Ui.Get(m, "CheckUpdatesCheck"), 1, Padding: 2),
                new Highlight(s.Ui.ButtonWithText(viewer, s.T.Key("Settings_CheckNow")), 2, Padding: 2),
                new Highlight(s.Ui.Get(m, "VerboseLogCheck"), 3, Padding: 2),
                new Highlight(s.Ui.ButtonWithText(viewer, s.T.Key("Settings_OpenLogFolder")), 4, Padding: 2),
                new Highlight(s.Ui.Get(m, "VersionText"), 5, Padding: 3),
            ]);
        }, Pass.TwoFactor),
    ];

    // MARK: - Outils communs

    /// <summary>
    /// Écart entre le haut du volet des réglages et le titre de section amené
    /// en tête : la marge intérieure du ScrollViewer (18 px), qui rogne son
    /// contenu, plus un peu d'air.
    /// </summary>
    private const double SettingsTop = 26;

    internal static int Buttons(AutomationElement row)
        => row.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button))
              .Cast<AutomationElement>()
              .Count(b => !b.Current.IsOffscreen && b.Current.BoundingRectangle.Width > 0);

    internal static AutomationElement? Ancestor(AutomationElement e, params ControlType[] types)
    {
        for (var p = TreeWalker.ControlViewWalker.GetParent(e); p is not null; p = TreeWalker.ControlViewWalker.GetParent(p))
            if (types.Contains(p.Current.ControlType)) return p;
        return null;
    }

    /// <summary>
    /// Fait défiler la liste des machines, depuis le haut, jusqu'à amener
    /// l'en-tête de ce groupe en haut de la liste (ou jusqu'au bout de la
    /// liste, pour le dernier groupe). Le bandeau de confirmation, posé en bas
    /// de la fenêtre, ne recouvre ainsi pas les machines du groupe.
    /// </summary>
    private static void ScrollListToGroup(Shot s, string group)
    {
        var list = s.Ui.Get(s.Main, "DeviceList");
        var scroll = (ScrollPattern)list.GetCurrentPattern(ScrollPattern.Pattern);
        scroll.SetScrollPercent(ScrollPattern.NoScroll, 0);
        Thread.Sleep(300);
        var view = list.Current.BoundingRectangle;
        for (var i = 0; i < 120; i++)
        {
            var header = Ui.ByName(list, group);
            if (header is not null && header.Current.BoundingRectangle is var r && r.Width > 0
                && r.Top >= view.Top && r.Top - view.Top < 40)
                break;
            if (scroll.Current.VerticalScrollPercent >= 99.9) break;
            scroll.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallIncrement);
            Thread.Sleep(60);
        }
        Thread.Sleep(400);
        if (Ui.ByName(list, group) is not { } found || found.Current.BoundingRectangle.Width <= 0)
            throw new InvalidOperationException($"groupe « {group} » introuvable en faisant défiler la liste");
    }

    /// <summary>
    /// Palette de recherche rapide, ouverte par le raccourci global. Seulement
    /// si aucune autre instance de Mesh Control ne peut le recevoir.
    /// </summary>
    private static AutomationElement OpenQuickSearch(Shot s)
    {
        s.RequireOwnHotkey();
        s.Ui.Front(s.Main);
        var before = s.Ui.WindowHandles();
        Ui.Keys("^%w", 800);
        var palette = s.Ui.NewWindow(before, "palette de recherche rapide");
        s.Ui.Get(palette, "QueryBox");
        Thread.Sleep(500);
        return palette;
    }

    /// <summary>
    /// Élargit la fenêtre du bureau à distance jusqu'à ce que sa barre
    /// d'outils s'affiche en entier, libellés compris (« Rafraîchir » écrit et
    /// non réduit à son icône, « Copier depuis » dans la barre). Agrandie en
    /// dernier recours.
    /// </summary>
    private static void WidenDesktop(Shot s, AutomationElement w)
    {
        s.Ui.Front(w);
        var refresh = s.Ui.Get(w, "RefreshButton");
        bool Full() => refresh.Current.Name is var n && (n == s.T.Key("Common_Refresh") || n == s.T.Key("Desktop_SharpImage"))
                       && Ui.ById(w, "CopyFromRemoteButton") is { } copy && !copy.Current.IsOffscreen
                       && copy.Current.BoundingRectangle.Width > 0;
        foreach (var width in new[] { 1440, 1600, 1800 })
        {
            Ui.Place(w, (1920 - width) / 2, 80, width, 860);
            Thread.Sleep(900);
            if (Full()) return;
        }
        ((WindowPattern)w.GetCurrentPattern(WindowPattern.Pattern)).SetWindowVisualState(WindowVisualState.Maximized);
        Ui.WaitUntil(Full, "barre d'outils complète", 4000);
    }

    /// <summary>Dossier D:\Partages de SRV-FICHIERS, dans la fenêtre Fichiers.</summary>
    internal static AutomationElement OpenShares(Shot s)
    {
        var w = s.OpenFromList("SRV-FICHIERS", "MenuFiles");
        var list = s.Ui.Get(w, "FileList");
        s.Ui.Front(w);
        Ui.DoubleClick(s.Ui.GetByName(list, "D:"));
        Ui.DoubleClick(s.Ui.GetByName(list, s.Cast.Path("Partages", "Shares")));
        Thread.Sleep(400);
        return w;
    }

    /// <summary>
    /// Fenêtre Fichiers en double volet : son volet « Ce poste » montre le
    /// dossier de démonstration, d'où l'on glisse des fichiers vers la
    /// fenêtre d'envoi — sans jamais ouvrir la boîte système d'ouverture.
    /// </summary>
    private static AutomationElement OpenLocalPane(Shot s)
    {
        var w = s.OpenFromList("SRV-FICHIERS", "MenuFiles");
        SetDualPane(s, w, true);
        return w;
    }

    /// <summary>
    /// Affiche ou masque le double volet d'une fenêtre Fichiers, selon son état
    /// (le choix est retenu d'une fenêtre à l'autre). Rend la liste « Ce poste ».
    /// </summary>
    internal static AutomationElement? SetDualPane(Shot s, AutomationElement w, bool on)
    {
        bool Shown() => Ui.ById(w, "LocalList") is { } l && !l.Current.IsOffscreen && l.Current.BoundingRectangle.Width > 0;
        if (Shown() != on) Ui.Invoke(s.Ui.Get(w, "DualPaneButton"));
        if (!on)
        {
            Ui.WaitUntil(() => !Shown(), "double volet masqué", 4000);
            return null;
        }
        var local = s.Ui.Get(w, "LocalList");
        Ui.WaitUntil(() => Shown() && local.FindAll(TreeScope.Children, Condition.TrueCondition).Count >= 3,
                     "volet Ce poste", 8000);
        return local;
    }

    /// <summary>
    /// Glisse ces fichiers inventés du volet « Ce poste » dans la fenêtre
    /// d'envoi, puis referme la fenêtre Fichiers (double volet rendu).
    /// </summary>
    private static void DropDemoFiles(Shot s, AutomationElement files, AutomationElement send, params int[] indexes)
    {
        try
        {
            // Côte à côte, sans chevauchement : le point de départ et celui
            // d'arrivée restent visibles quand la fenêtre Fichiers s'active.
            Ui.Place(files, 0, 80, 900, 780);
            Ui.Place(send, 920, 120);
            var filesRight = files.Current.BoundingRectangle.Right;
            if (filesRight > send.Current.BoundingRectangle.Left)
                throw new InvalidOperationException($"fenêtre Fichiers trop large ({filesRight}) : elle recouvrirait la fenêtre d'envoi");
            s.Ui.Front(send);
            var local = s.Ui.Get(files, "LocalList");
            var items = indexes
                .Select(i => s.Ui.GetByName(local, DemoLocalFolder.Files(s.Lang)[i].Name))
                .Select(t => Ui.WaitFor(() => Ancestor(t, ControlType.ListItem, ControlType.DataItem), "fichier local"))
                .ToList();
            // Un fichier par glisser : une sélection posée par UI Automation
            // ne suit pas toujours le glisser, qui n'emporte alors que l'élément saisi.
            for (var k = 0; k < items.Count; k++)
            {
                Ui.Select(items[k]);
                Thread.Sleep(300);
                var target = k == 0 ? s.Ui.GetByName(send, s.T.Key("Files_DropFilesHere")) : s.Ui.Get(send, "FileListBox");
                Ui.DragTo(items[k], target);
                var list = s.Ui.Get(send, "FileListBox");
                var expected = k + 1;
                Ui.WaitUntil(() => list.FindAll(TreeScope.Descendants, new PropertyCondition(
                                       AutomationElement.ControlTypeProperty, ControlType.ListItem)).Count >= expected,
                             "fichiers ajoutés à l'envoi", 8000);
            }
        }
        finally
        {
            try { SetDualPane(s, files, false); } catch { }
            try { ((WindowPattern)files.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch { }
            Thread.Sleep(800);
            s.Ui.CloseMessageBoxes();
            try { Ui.Place(send, 460, 156); } catch { }
            Thread.Sleep(600);
        }
    }

    /// <summary>Coche une machine dans la fenêtre Envoyer des fichiers (case de sa ligne).</summary>
    private static void CheckDevice(Shot s, AutomationElement window, string frenchMachine)
    {
        var list = s.Ui.Get(window, "DeviceListBox");
        var name = s.Cast.Machine(frenchMachine);
        var text = s.Ui.GetByName(list, name);
        var row = Ui.WaitFor(() => Ancestor(text, ControlType.ListItem), $"ligne {name}");
        var box = row.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox));
        if (box is not null) Ui.SetToggle(box, true);
        else if (!((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Current.IsSelected)
            Ui.AddToSelection(row);
    }

    /// <summary>Ouvre une session de plus : elle rejoint la fenêtre d'onglets, sans nouvelle fenêtre.</summary>
    /// <summary>
    /// Réglage « Regrouper les sessions en onglets », posé par la page des
    /// réglages comme le ferait l'utilisateur, puis enregistré.
    /// </summary>
    internal static void SetTabbedSessions(Shot s, bool on)
    {
        var viewer = s.OpenSettings();
        var check = s.Ui.Get(s.Main, "TabbedSessionsCheck");
        Ui.ScrollToTop(viewer, check, 120);
        Ui.SetToggle(check, on);
        Ui.Invoke(s.Ui.ButtonWithText(s.Main, s.T.Key("Common_Save")));
        Thread.Sleep(900);
    }

    private static void AddTab(Shot s, string frenchMachine, string menuItem)
    {
        s.Ui.Front(s.Main);
        var row = s.DeviceRow(frenchMachine);
        Ui.Select(row);
        Ui.RightClick(row);
        Ui.Invoke(s.Ui.InPopups(menuItem));
        Thread.Sleep(1500);
        s.ClearSearch();
    }

    internal static List<AutomationElement> TabItems(AutomationElement tabControl)
        => tabControl.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem))
                     .Cast<AutomationElement>().ToList();

    // MARK: - Connexion à deux facteurs

    private static bool SignedIn(Shot s)
        => Ui.ById(s.Main, "DeviceList") is { } list && !list.Current.IsOffscreen && list.Current.BoundingRectangle.Width > 0;

    /// <summary>Bon mot de passe : le serveur réclame le code, le volet du second facteur s'affiche.</summary>
    private static void AskForCode(Shot s)
    {
        var main = s.Main;
        s.Ui.Front(main);
        // Le volet du code est replié (absent d'UI Automation) tant que le serveur ne l'a pas réclamé.
        if (Ui.ById(main, "TokenBox") is { } shown && !shown.Current.IsOffscreen && shown.Current.BoundingRectangle.Width > 0)
            return;
        Ui.SetText(s.Ui.Get(main, "PassBox"), s.Cast.Password);
        Ui.Invoke(s.Ui.Get(main, "ConnectButton"));
        var token = s.Ui.Get(main, "TokenBox");
        Ui.WaitUntil(() => !token.Current.IsOffscreen && token.Current.BoundingRectangle.Width > 0, "champ du code", 15000);
        Thread.Sleep(500);
    }

    /// <summary>Code saisi, poste mémorisé : connexion, puis attente de la liste.</summary>
    private static void FinishTwoFactor(Shot s)
    {
        var main = s.Main;
        Ui.SetText(s.Ui.Get(main, "TokenBox"), "123456");
        Ui.SetToggle(s.Ui.Get(main, "TrustDeviceCheck"), true);
        Ui.Invoke(s.Ui.Get(main, "ConnectButton"));
        var list = s.Ui.Get(main, "DeviceList");
        Ui.WaitUntil(() => list.FindAll(TreeScope.Children, Condition.TrueCondition).Count > 5, "liste des machines", 30000);
        Thread.Sleep(1500);
    }

    private static void EnsureSignedIn(Shot s)
    {
        if (SignedIn(s)) return;
        AskForCode(s);
        FinishTwoFactor(s);
    }

    // MARK: - Tunnels

    /// <summary>
    /// Ouvre un tunnel par la boîte « Ouvrir un tunnel… », sans lancer de
    /// programme (rien ne doit s'ouvrir sur ce poste).
    /// </summary>
    internal static int OpenTunnel(Shot s, string frenchMachine, string kindKey, bool remember)
    {
        // Clic droit refait une fois s'il se perd (voir MenuOf).
        s.Ui.Front(s.Main);
        var row = s.DeviceRow(frenchMachine);
        Ui.Select(row);
        var before = s.Ui.WindowHandles();
        Ui.Invoke(MenuOf(s, row, "MenuTunnel"));
        var w = s.Ui.NewWindow(before, "boîte de tunnel");
        Thread.Sleep(800);
        s.ClearSearch();
        s.Ui.ChooseInCombo(s.Ui.Get(w, "KindCombo"), s.T.Key(kindKey));
        Ui.SetToggle(s.Ui.Get(w, "LaunchCheck"), false);
        Ui.SetToggle(s.Ui.Get(w, "RememberCheck"), remember);
        // Port local imposé, libre sur ce poste : le robot y fait passer ses requêtes.
        var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        probe.Start();
        var port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        Ui.SetText(s.Ui.Get(w, "TunnelLocalPort"), port.ToString());
        var handle = Ui.Handle(w);
        Ui.Invoke(s.Ui.Get(w, "OpenButton"));
        Ui.WaitUntil(() => !Native.VisibleWindowsOf(s.Ui.ProcessId).Contains(handle), "boîte de tunnel fermée", 8000);
        Thread.Sleep(600);
        return port;
    }

    /// <summary>Deux pages demandées par le tunnel : le panneau affiche le trafic.</summary>
    private static void FetchThrough(int localPort)
    {
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
        }) { Timeout = TimeSpan.FromSeconds(15) };
        for (var i = 0; i < 2; i++)
        {
            try { http.GetStringAsync($"https://127.0.0.1:{localPort}/").GetAwaiter().GetResult(); }
            catch (Exception ex) { Console.WriteLine($"    (page par le tunnel : {ex.Message})"); }
        }
    }

    /// <summary>Tunnels oubliés et fermés : la scène suivante repart de zéro.</summary>
    internal static void CloseTunnels(Shot s)
    {
        s.Ui.Front(s.Main);
        if (Ui.ById(s.Main, "TunnelsPill") is not { } pill || pill.Current.IsOffscreen) return;
        Ui.Invoke(pill);
        var closeAll = s.Ui.InPopups("TunnelsCloseAllButton");
        var forget = s.T.Key("Tunnel_ForgetTip");
        for (var i = 0; i < 6; i++)
        {
            var star = AutomationElement.RootElement
                .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, s.Ui.ProcessId))
                .Cast<AutomationElement>()
                .Select(w => w.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.NameProperty, forget))))
                .FirstOrDefault(e => e is not null);
            if (star is null) break;
            Ui.Invoke(star);
            Thread.Sleep(300);
        }
        Ui.Invoke(closeAll);
        Thread.Sleep(800);
    }
    /// <summary>Entrée du menu contextuel d'une ligne ; un clic droit perdu est refait une fois.</summary>
    internal static AutomationElement MenuOf(Shot s, AutomationElement row, string item)
    {
        for (var attempt = 0; ; attempt++)
        {
            Ui.RightClick(row);
            try { return s.Ui.InPopups(item); }
            catch (TimeoutException) when (attempt == 0) { Ui.Keys("{ESC}", 300); }
        }
    }
}
