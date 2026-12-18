using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using Point = System.Drawing.Point;

namespace MeshControl.DocShots;

/// <summary>Une animation : un nom (celui du GIF), une description et son déroulé.</summary>
internal sealed record Clip(string Name, string Description, Action<Shot, Film> Run);

/// <summary>
/// Animations des README : de courtes séquences (6 à 15 s) qui montrent les
/// grandes fonctions de Mesh Control. Chacune prépare ses fenêtres hors
/// champ, démarre l'enregistrement (film.Roll) sur une fenêtre de taille
/// fixe, joue ses gestes à rythme humain, puis coupe (film.Cut) avant de
/// ranger. La fin revient près du début : le GIF boucle sans à-coup.
///
/// Mêmes règles que les captures fixes : clics, glissers et frappes
/// seulement sur Mesh Control (gardes de Ui), jamais de boîte de dialogue
/// système ni de bouton qui agit sur ce poste.
/// </summary>
internal static class Clips
{
    public static List<Clip> All() =>
    [
        new("device-list", "Liste des machines : recherche, filtre, actions rapides au survol", DeviceList),
        new("sidebar", "Barre latérale : vues, dossiers et compteurs, liste en cartes, menu d'un dossier", Sidebar),
        new("remote-desktop", "Bureau à distance : choix de l'écran, puis loupe", RemoteDesktop),
        new("files", "Fichiers en double volet : deux fichiers glissés vers le serveur", Files),
        new("terminal", "Terminal : menu Commandes (Ctrl+Maj+K) et sa sortie", Terminal),
        new("terminal-desktop", "Terminal : bureau ancré en vignette (Ctrl+Maj+D), clavier partagé, agrandi puis replié", TerminalDesktop),
        new("send-multiple", "Envoi de fichiers à trois machines (dont une Linux), en parallèle", SendMultiple),
        new("multi-sessions", "Bureaux de cinq postes ouverts d'un coup, vue grille, puis onglets fermés ensemble", MultiSessions),
        new("clipboard", "Presse-papiers partagé avec le bureau distant, dans les deux sens", SharedClipboard),
        new("port-tunnels", "Tunnel vers la page web d'une imprimante du réseau de la machine, puis panneau des tunnels", PortTunnels),
        new("saved-tunnels", "Tunnel RDP mémorisé : bouton RDP au survol, sous-menu Tunnels, étoile du panneau", SavedTunnels),
        // En dernier : une autre instance de Mesh Control a pu être quittée entre-temps.
        new("quick-search", "Recherche rapide (Ctrl+Alt+W) : une machine, puis une action", QuickSearch),
    ];

    // Fenêtre principale pendant les animations : une taille qui garde le
    // texte lisible une fois réduite vers 980 px de large.
    private const int MainLeft = 400, MainTop = 170, MainWidth = 1120, MainHeight = 720;
    private const int TunnelTop = 110, TunnelHeight = 860;

    // MARK: - Liste des machines

    private static void DeviceList(Shot s, Film film)
    {
        var main = PrepareMain(s);
        var rest = HeaderRest(main);
        Gesture.Rest(rest);
        var box = s.Ui.Get(main, "SearchBox");
        var offline = s.Chip(s.T.Key("SysInfo_Offline"));
        var all = s.Chip(s.T.Key("Process_ChipAll"));
        Thread.Sleep(500);

        film.Roll(main);
        Gesture.Hold(700);

        // Recherche tapée lettre par lettre : la liste se filtre à chaque frappe.
        Gesture.Click(Gesture.At(box, 0.2, 0.5), glideMs: 600);
        Gesture.Type(s.Cast.Path("compta", "acct"), 150);
        Gesture.Hold(800);

        // Pastille « Hors ligne », puis retour à « Tous ».
        Gesture.Click(offline, glideMs: 550);
        Ui.WaitUntil(() => Ui.IsOn(offline), "filtre Hors ligne actif", 4000);
        Gesture.Hold(1200);
        Gesture.Click(all, glideMs: 400);
        Gesture.Hold(400);

        // Recherche effacée par sa croix : la liste entière revient.
        var clear = s.Ui.Get(main, "ClearSearchButton");
        Gesture.Click(clear, glideMs: 600);
        Ui.WaitUntil(() => ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).Current.Value.Length == 0,
                     "recherche effacée", 4000);
        Gesture.Hold(500);

        // Survol d'une ligne : ses actions rapides apparaissent, avec leur info-bulle.
        var row = s.DeviceRows("COMPTA-01")[0];
        Gesture.Glide(Gesture.At(row, 0.42, 0.5), 650);
        Ui.WaitUntil(() => Scenarios.Buttons(row) > 1, "actions rapides au survol", 4000);
        Gesture.Hold(300);
        var desktop = Ui.WaitFor(() => Ui.ButtonWithTip(row, s.T.Key("Common_RemoteDesktop")), "action rapide Bureau à distance", 4000);
        Gesture.Glide(Gesture.At(desktop), 500);
        Gesture.Hold(1500);

        Gesture.Glide(rest, 700);
        Gesture.Hold(500);
        film.Cut();
    }

    // MARK: - Barre latérale des dossiers

    private static void Sidebar(Shot s, Film film)
    {
        var main = PrepareMain(s);
        // Départ : liste en colonnes, barre latérale masquée.
        s.ShowFolderPane(false);
        var rest = HeaderRest(main);
        Gesture.Rest(rest);
        var toggle = s.Ui.Get(main, "ToggleViewButton");
        Thread.Sleep(400);
        try
        {
            film.Roll(main);
            Gesture.Hold(600);

            // Bouton de vue : la barre latérale s'ouvre, la liste passe en cartes.
            Gesture.Click(toggle, glideMs: 600);
            var folders = s.Ui.Get(main, "FolderList");
            Ui.WaitUntil(() => !folders.Current.IsOffscreen && folders.Current.BoundingRectangle.Width > 0, "barre latérale", 4000);
            Gesture.Hold(700);

            // Les vues et leurs compteurs, survolées une à une.
            var rows = Ui.WaitFor(() =>
            {
                var found = folders.FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.AutomationIdProperty, "FolderName"))
                    .Cast<AutomationElement>()
                    .Select(t => TreeWalker.ControlViewWalker.GetParent(t))
                    .Where(r => r is not null)
                    .OrderBy(r => r.Current.BoundingRectangle.Top)
                    .ToList();
                return found.Count >= 6 ? found : null;
            }, "vues et dossiers");
            for (var k = 1; k < 4; k++)
            {
                Gesture.Glide(Gesture.At(rows[k], 0.3, 0.5), k == 1 ? 550 : 260);
                Gesture.Hold(180);
            }

            // Un dossier : ses machines en cartes, sous le titre de la vue.
            var accounting = s.FolderItem(s.Cast.Path("Comptabilité", "Accounting"));
            Gesture.Click(Gesture.At(accounting, 0.3, 0.5), glideMs: 450);
            Gesture.Hold(1100);

            // Clic droit : les actions sur tout le dossier.
            Gesture.RightClick(Gesture.At(accounting, 0.3, 0.8), glideMs: 250);
            Ui.WaitUntil(s.Ui.HasOpenPopup, "menu du dossier", 4000);
            Gesture.Hold(1500);
            Gesture.Press("{ESC}", Keycap(s, "Esc"), 250);
            Gesture.Hold(200);

            // Retour : toutes les machines, puis barre refermée.
            Gesture.Click(Gesture.At(s.FolderItem(s.T.Key("List_AllMachines")), 0.3, 0.5), glideMs: 550);
            Gesture.Hold(400);
            Gesture.Click(toggle, glideMs: 600);
            Ui.WaitUntil(() => Ui.ById(main, "FolderFilterBox") is not { } box || box.Current.IsOffscreen
                               || box.Current.BoundingRectangle.Width <= 0, "barre latérale refermée", 4000);
            Gesture.Glide(rest, 500);
            Gesture.Hold(500);
            film.Cut();
        }
        finally
        {
            // État de départ, quoi qu'il arrive : la disposition est retenue d'une fois à l'autre.
            try
            {
                if (Native.ForegroundProcessId() == s.Ui.ProcessId && s.Ui.HasOpenPopup()) Ui.Keys("{ESC}", 200);
                if (Ui.ById(main, "FolderList") is { } list && !list.Current.IsOffscreen && list.Current.BoundingRectangle.Width > 0)
                    Ui.Select(s.FolderItem(s.T.Key("List_AllMachines")));
                s.ShowFolderPane(false);
            }
            catch { }
        }
    }

    // MARK: - Recherche rapide

    private static void QuickSearch(Shot s, Film film)
    {
        // Le raccourci global doit appartenir à l'instance du robot : sinon
        // c'est la palette d'une autre instance, avec de vraies données, qui s'ouvrirait.
        // Vérifié aussi à l'instant même : l'état relevé au lancement peut avoir changé.
        if (Program.ForeignInstance(Program.FindRepoRoot()) is { } other)
            throw new ScenarioSkipped($"une autre instance de Mesh Control tourne ({other}) : elle pourrait recevoir le raccourci");
        s.RequireOwnHotkey();
        var main = PrepareMain(s);
        var rest = HeaderRest(main);
        Gesture.Rest(rest);
        Thread.Sleep(400);

        film.Roll(main);
        Gesture.Hold(900);

        var before = s.Ui.WindowHandles();
        Gesture.Press("^%w", Keycap(s, "Ctrl", "Alt", "W"), 300);
        var palette = s.Ui.NewWindow(before, "palette de recherche rapide");
        s.Ui.Get(palette, "QueryBox");
        Gesture.Hold(700);

        // Une machine (« srv-f » : SRV-FICHIERS ou SRV-FILES), puis ses actions par Tab.
        Gesture.Type(s.Cast.Machine("SRV-FICHIERS")[..5].ToLowerInvariant());
        Gesture.Hold(800);
        Gesture.Press("{TAB}", "Tab", 300);
        var label = s.Ui.Get(palette, "ContextLabel");
        Ui.WaitUntil(() => !label.Current.IsOffscreen && label.Current.BoundingRectangle.Width > 0, "actions de la machine", 4000);
        Gesture.Hold(900);

        // Bureau à distance, Terminal, Fichiers : deux crans plus bas, Fichiers.
        Gesture.Press("{DOWN}", "↓", 450);
        Gesture.Press("{DOWN}", "↓", 450);
        Gesture.Hold(400);
        var opened = s.Ui.WindowHandles();
        Gesture.Press("{ENTER}", Keycap(s, "Enter"), 300);
        var files = s.Ui.NewWindow(opened, "fenêtre Fichiers");
        if (!files.Current.Name.Contains(s.T.Key("Common_Files"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"fenêtre inattendue : « {files.Current.Name} »");
        // Le curseur quitte la barre d'outils de la fenêtre ouverte (il y
        // ferait surgir une info-bulle) pour une zone vide de sa liste.
        Gesture.Hold(400);
        Gesture.Glide(Gesture.At(files, 0.62, 0.78), 650);
        Gesture.Hold(2000);
        film.Cut();
    }

    // MARK: - Bureau à distance

    private static void RemoteDesktop(Shot s, Film film)
    {
        s.Ui.CloseMessageBoxes();
        s.Ui.Front(s.Main);
        var row = s.DeviceRow("COMPTA-01");
        Ui.Select(row);
        var before = s.Ui.WindowHandles();
        Ui.RightClick(row);
        var item = s.Ui.InPopups("MenuDesktop");

        // La fenêtre s'ouvre au centre de l'écran, à sa taille par défaut :
        // le curseur l'y attend, sur l'image du bureau distant.
        var work = System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea;
        var rest = new Point(work.Left + work.Width / 2 + 240, work.Top + work.Height / 2 + 140);
        Ui.Invoke(item);
        Gesture.Rest(rest);
        var hwnd = FirstNewWindow(s, before, "fenêtre du bureau à distance");

        // L'ouverture fait partie du film : connexion, puis image du bureau.
        film.Roll(hwnd);
        var w = AutomationElement.FromHandle(hwnd);
        var display = s.Ui.Get(w, "DisplayButton");
        Ui.WaitUntil(() => !display.Current.IsOffscreen && display.Current.BoundingRectangle.Width > 0, "bouton des écrans", 15000);
        Gesture.Hold(700);

        // Choix de l'écran : tous les écrans, puis retour au premier.
        Gesture.Click(display, glideMs: 600);
        var allDisplays = s.Ui.MenuItem(s.T.Key("Desktop_AllDisplays"));
        Gesture.Hold(250);
        Gesture.Click(allDisplays, glideMs: 400);
        Gesture.Hold(1300);
        Gesture.Click(display, glideMs: 450);
        var first = s.Ui.MenuItem(string.Format(s.T.Key("Desktop_DisplayLabelSize"), 1, 1920, 1080));
        Gesture.Hold(200);
        Gesture.Click(first, glideMs: 350);
        Gesture.Hold(500);

        // Loupe par son raccourci (à cette largeur, son bouton passe dans le
        // menu ⋯, qui déborderait de la fenêtre), puis une zone tracée sur l'écran distant.
        Gesture.Press("^+z", Keycap(s, "Ctrl", "Shift", "Z"), 250);
        Gesture.Hold(350);
        var image = ScreenImageArea(w);
        Point Spot(double fx, double fy) => new((int)(image.Left + image.Width * fx), (int)(image.Top + image.Height * fy));
        Gesture.Drag(Spot(0.185, 0.11), Spot(0.58, 0.47), 900);
        var badge = s.Ui.Get(w, "ZoomBadge");
        Ui.WaitUntil(() => !badge.Current.IsOffscreen && badge.Current.BoundingRectangle.Width > 0, "zoom appliqué", 4000);
        Gesture.Hold(1500);

        // Retour à la vue entière par la pastille « Zoom ×… ».
        Gesture.Click(badge, glideMs: 600);
        Gesture.Hold(400);
        Gesture.Glide(rest, 600);
        Gesture.Hold(400);
        film.Cut();
    }

    // MARK: - Fichiers

    private static void Files(Shot s, Film film)
    {
        var w = Scenarios.OpenShares(s);
        var list = s.Ui.Get(w, "FileList");
        Ui.DoubleClick(s.Ui.GetByName(list, s.Cast.Path("Commun", "Common")));
        Thread.Sleep(500);
        try
        {
            var local = Scenarios.SetDualPane(s, w, true)!;
            Ui.Place(w, 360, 170, 1200, 700);
            s.Ui.Front(w);
            Thread.Sleep(900);
            var r = w.Current.BoundingRectangle;
            var rest = new Point((int)(r.Left + r.Width * 0.5), (int)(r.Top + r.Height * 0.82));
            Gesture.Rest(rest);

            // Deux fichiers inventés du dossier de démonstration.
            var demo = DemoLocalFolder.Files(s.Lang);
            AutomationElement Row(string name)
                => Ui.WaitFor(() => Scenarios.Ancestor(s.Ui.GetByName(local, name), ControlType.ListItem, ControlType.DataItem),
                              $"fichier local {name}");
            var a = Row(demo[0].Name);
            var b = Row(demo[1].Name);
            Thread.Sleep(300);

            film.Roll(w);
            Gesture.Hold(800);
            Gesture.Click(Gesture.OnName(a), glideMs: 650);
            Gesture.Hold(300);
            Gesture.CtrlClick(Gesture.OnName(b), Keycap(s, "Ctrl", "click"));
            Gesture.Hold(500);

            // Glissés ensemble vers le dossier de la machine.
            var remote = s.Ui.Get(w, "FileList");
            Gesture.Drag(Gesture.OnName(b), Gesture.At(remote, 0.45, 0.6), 1100);
            var title = s.Ui.Get(w, "TransferTitle");
            Ui.WaitUntil(() => !title.Current.IsOffscreen && title.Current.BoundingRectangle.Width > 0, "panneau des transferts", 8000);
            Gesture.Hold(2600);
            Gesture.Glide(rest, 700);
            Gesture.Hold(500);
            film.Cut();
        }
        finally
        {
            // Le choix du double volet est retenu : on le rend.
            try { Scenarios.SetDualPane(s, w, false); } catch { }
        }
    }

    // MARK: - Terminal

    private static void Terminal(Shot s, Film film)
    {
        var w = s.OpenFromList("SRV-WEB01", "MenuTerminal");
        // Calée sur le bord droit de l'écran : le sous-menu s'ouvre à gauche, dans la fenêtre.
        const int width = 1120, height = 680;
        Ui.Place(w, System.Windows.Forms.Screen.PrimaryScreen!.Bounds.Right - width, 150, width, height);
        // Shell prêt : son compte s'affiche dans la barre (à défaut, une attente fixe).
        try
        {
            Ui.WaitUntil(() => Ui.ById(w, "IdentityText") is { } id && id.Current.Name.Length > 0
                               && id.Current.BoundingRectangle.Width > 0, "compte du shell", 10000);
        }
        catch (TimeoutException) { }
        Thread.Sleep(1500);
        s.Ui.Front(w);

        // Un clic dans le terminal, hors champ : le clavier y va.
        var r = w.Current.BoundingRectangle;
        var rest = new Point((int)(r.Left + r.Width * 0.42), (int)(r.Top + r.Height * 0.84));
        Gesture.Rest(rest);
        Ui.EnsureOwnWindowAt(rest.X, rest.Y);
        Native.Click(rest.X, rest.Y);
        Thread.Sleep(500);

        film.Roll(w);
        Gesture.Hold(1100);
        Gesture.Press("^+k", Keycap(s, "Ctrl", "Shift", "K"), 300);
        var info = s.Ui.MenuItem(s.T.Key("QuickCmd_Info"));
        Gesture.Hold(600);
        var infoAt = Gesture.At(info, 0.35, 0.5);
        Gesture.Glide(infoAt, 700);
        var top = s.Ui.MenuItem(s.T.Key("QuickCmd_TopMemoryProcesses"));
        Gesture.Hold(350);
        // Dans le sous-menu d'abord à la hauteur d'« Informations », puis vers la commande.
        var topAt = Gesture.At(top, 0.3, 0.5);
        Gesture.Glide(new Point(topAt.X, infoAt.Y), 450);
        Gesture.Glide(topAt, 500);
        Gesture.Hold(900);
        Gesture.Click(topAt, glideMs: 100);
        Gesture.Hold(3400);
        film.Cut();
    }

    // MARK: - Bureau ancré dans le terminal

    private static void TerminalDesktop(Shot s, Film film)
    {
        // Une machine Windows avec un bureau (celui des factures).
        var w = s.OpenFromList("COMPTA-01", "MenuTerminal");
        Ui.Place(w, MainLeft, MainTop, MainWidth, 680);
        try
        {
            Ui.WaitUntil(() => Ui.ById(w, "IdentityText") is { } id && id.Current.Name.Length > 0
                               && id.Current.BoundingRectangle.Width > 0, "compte du shell", 10000);
        }
        catch (TimeoutException) { }
        Thread.Sleep(1500);
        s.Ui.Front(w);

        // Un clic dans le terminal, hors champ : le clavier y va.
        var r = w.Current.BoundingRectangle;
        var rest = new Point((int)(r.Left + r.Width * 0.3), (int)(r.Top + r.Height * 0.8));
        Gesture.Rest(rest);
        Ui.EnsureOwnWindowAt(rest.X, rest.Y);
        Native.Click(rest.X, rest.Y);
        Thread.Sleep(500);

        film.Roll(w);
        Gesture.Hold(700);

        // Ctrl+Maj+D : le bureau s'ouvre en vignette, ancrée en bas à droite.
        Gesture.Press("^+d", Keycap(s, "Ctrl", "Shift", "D"), 300);
        var collapse = s.Ui.Get(w, "CollapseButton");
        Ui.WaitUntil(() => !collapse.Current.IsOffscreen && collapse.Current.BoundingRectangle.Width > 0, "vignette du bureau", 8000);
        Gesture.Hold(1100);

        // Le clavier reste au terminal : une commande, pendant que la vignette montre l'écran.
        Gesture.Type("ipconfig", 120);
        Gesture.Press("{ENTER}", null, 300);
        Gesture.Hold(900);

        // Un clic dans la vignette : le clavier va au bureau (cadre bleu).
        var image = ScreenImageArea(w);
        Gesture.Click(new Point((int)(image.Left + image.Width * 0.55), (int)(image.Top + image.Height * 0.55)), glideMs: 600);
        Gesture.Hold(1200);

        // Agrandie par son coin haut gauche.
        var grip = s.Ui.Get(w, "ResizeGrip");
        var from = Gesture.At(grip);
        Gesture.Drag(from, new Point(from.X - 150, from.Y - 90), 800);
        Gesture.Hold(600);

        // Retour au terminal d'un clic : le cadre redevient neutre.
        Gesture.Click(rest, glideMs: 600);
        Gesture.Hold(600);

        // Ctrl+Maj+D encore : la vignette se replie sur son en-tête (flux d'images suspendu).
        Gesture.Press("^+d", Keycap(s, "Ctrl", "Shift", "D"), 300);
        Gesture.Hold(1200);
        film.Cut();
    }

    // MARK: - Envoi à plusieurs machines

    private static void SendMultiple(Shot s, Film film)
    {
        // Hors champ : la fenêtre Fichiers de SRV-FICHIERS, en double volet,
        // rangée derrière la fenêtre principale. Son volet « Ce poste » sert de
        // source au second plan, sans boîte de dialogue système.
        var files = s.OpenFromList("SRV-FICHIERS", "MenuFiles");
        try
        {
            var local = Scenarios.SetDualPane(s, files, true)!;
            var main = PrepareMain(s);
            s.ClearSearch();
            s.ClearSelection();   // la ligne de SRV-FICHIERS, sélectionnée pour ouvrir ses fichiers
            // Un clic dans la recherche, hors champ : la ligne désélectionnée
            // garderait sinon son cadre de focus.
            Gesture.Click(Gesture.At(s.Ui.Get(main, "SearchBox"), 0.5, 0.5), glideMs: 0);
            var rest = HeaderRest(main);
            Gesture.Rest(rest);
            // Deux postes Windows et un serveur Linux : une destination par famille.
            var rows = new[] { "COMPTA-01", "COMPTA-02", "SRV-WEB01" }.Select(m => s.DeviceRows(m)[0]).ToList();
            Thread.Sleep(400);

            film.Roll(main);
            Gesture.Hold(400);

            // Trois machines, la deuxième et la troisième par Ctrl+clic.
            Gesture.Click(Gesture.OnName(rows[0]), glideMs: 600);
            Gesture.Hold(100);
            Gesture.CtrlClick(Gesture.OnName(rows[1]), Keycap(s, "Ctrl", "click"), glideMs: 450);
            Gesture.Hold(100);
            Gesture.CtrlClick(Gesture.OnName(rows[2]), Keycap(s, "Ctrl", "click"), glideMs: 450);
            Ui.WaitUntil(() => s.SelectionBarShown, "barre de sélection", 4000);
            Gesture.Hold(300);

            // « Envoyer des fichiers » de la barre de sélection : les trois sont cochées.
            var before = s.Ui.WindowHandles();
            Gesture.Click(s.Ui.Get(main, "BulkSendFilesButton"), glideMs: 600);
            var send = s.Ui.NewWindow(before, "fenêtre Envoyer des fichiers");
            Gesture.Hold(600);

            // Coupe : la fenêtre Fichiers vient se poser sur la liste des machines
            // de la fenêtre d'envoi, sans couvrir sa zone de dépôt ni son bouton.
            film.Pause();
            var sr = send.Current.BoundingRectangle;
            var mr = main.Current.BoundingRectangle;
            const int filesWidth = 720, filesHeight = 470;
            Ui.Place(files, mr.Right - filesWidth, sr.Top + 96, filesWidth, filesHeight);
            s.Ui.Front(files);
            var demo = DemoLocalFolder.Files(s.Lang);
            AutomationElement Row(string name)
                => Ui.WaitFor(() => Scenarios.Ancestor(s.Ui.GetByName(local, name), ControlType.ListItem, ControlType.DataItem),
                              $"fichier local {name}");
            var driver = Row(demo[2].Name);      // pilote d'imprimante, 1,2 Mo : la progression se voit
            var order = Row(demo[0].Name);       // bon de commande
            Thread.Sleep(700);
            film.Resume();

            Gesture.Hold(250);
            Gesture.Click(Gesture.OnName(driver), glideMs: 600);
            Gesture.Hold(100);
            Gesture.CtrlClick(Gesture.OnName(order), Keycap(s, "Ctrl", "click"), glideMs: 450);
            Gesture.Hold(200);
            var drop = s.Ui.GetByName(send, s.T.Key("Files_DropFilesHere"));
            Gesture.Drag(Gesture.OnName(order), Gesture.At(drop), 700);
            var list = s.Ui.Get(send, "FileListBox");
            Ui.WaitUntil(() => list.FindAll(TreeScope.Descendants, new PropertyCondition(
                                   AutomationElement.ControlTypeProperty, ControlType.ListItem)).Count >= 2,
                         "fichiers ajoutés à l'envoi", 8000);
            Gesture.Hold(300);

            // Envoi : une session par machine, en parallèle, puis le bilan.
            Gesture.Click(s.Ui.Get(send, "SendButton"), glideMs: 600);
            Ui.WaitUntil(() => Ui.ById(send, "CloseButton") is { } close && !close.Current.IsOffscreen
                               && close.Current.BoundingRectangle.Width > 0
                               && Ui.ById(send, "OverallPercent") is { } percent && percent.Current.Name.Contains("100"),
                         "envoi terminé", 15000);
            Gesture.Hold(1100);
            film.Cut();
        }
        finally
        {
            // Le double volet est retenu : on le rend.
            try { Scenarios.SetDualPane(s, files, false); } catch { }
        }
    }

    // MARK: - Plusieurs sessions à la fois

    private static void MultiSessions(Shot s, Film film)
    {
        // Hors champ : sessions regroupées en onglets (le robot les ouvre
        // d'ordinaire chacune dans sa fenêtre) et liste réduite à la Comptabilité.
        Scenarios.SetTabbedSessions(s, true);
        try
        {
            var main = PrepareMain(s);
            s.ClearSelection();
            Ui.SetText(s.Ui.Get(main, "SearchBox"), s.Cast.Path("COMPTA", "ACCT"));
            Thread.Sleep(700);
            Gesture.Click(Gesture.At(s.Ui.Get(main, "SearchBox"), 0.5, 0.5), glideMs: 0);
            var rest = HeaderRest(main);
            Gesture.Rest(rest);
            var first = s.DeviceRows("COMPTA-01")[^1];
            var last = s.DeviceRows("COMPTA-05")[^1];
            Thread.Sleep(400);

            film.Roll(main);
            Gesture.Hold(500);

            // Cinq postes d'un Maj+clic ; COMPTA-04, hors ligne, sera écarté.
            Gesture.Click(Gesture.OnName(first), glideMs: 600);
            Gesture.Hold(150);
            Gesture.ShiftClick(Gesture.OnName(last), Keycap(s, "Shift", "click"), glideMs: 500);
            Ui.WaitUntil(() => s.SelectionBarShown, "barre de sélection", 4000);
            Gesture.Hold(500);

            // « Ouvrir » de la barre de sélection, puis les bureaux à distance.
            Gesture.Click(s.Ui.Get(main, "BulkOpenButton"), glideMs: 650);
            var four = string.Format(s.T.Key("Device_Machines_Other"), 4);
            var item = s.Ui.InPopups(string.Format(s.T.Key("Main_OpenDesktopMany"), four));
            Gesture.Hold(700);
            var before = s.Ui.WindowHandles();
            Gesture.Click(item, glideMs: 500);

            // La fenêtre des sessions se pose exactement sur la fenêtre principale.
            var handle = FirstNewWindow(s, before, "fenêtre des sessions");
            film.Pause();
            var mr = main.Current.BoundingRectangle;
            var w = AutomationElement.FromHandle(handle);
            Ui.Place(w, mr.Left, mr.Top, mr.Width, mr.Height);
            Thread.Sleep(150);
            film.Resume();

            var tabControl = s.Ui.Get(w, "Tabs");
            var stripRest = new Point((int)(mr.Left + mr.Width * 0.72), (int)(mr.Top + 20));
            Gesture.Glide(stripRest, 600);
            Ui.WaitUntil(() => Scenarios.TabItems(tabControl).Count == 4, "quatre onglets", 15000);
            Gesture.Hold(1300);

            // Vue grille : les quatre bureaux à la fois.
            var toggle = s.Ui.Get(w, "GridToggle");
            Gesture.Click(toggle, glideMs: 700);
            Film.Current?.Caption(Keycap(s, "Ctrl", "Shift", "G"), 1300);
            Ui.WaitUntil(() => Ui.IsOn(toggle), "vue grille", 4000);
            // Repos sur la partie libre du bandeau : aucune info-bulle de tuile.
            Gesture.Glide(stripRest, 500);
            Gesture.Hold(3000);

            // Double-clic sur une tuile : son bureau revient en grand, dans son onglet.
            // (La mosaïque n'est pas exposée à UI Automation : la première tuile
            // se situe d'après la fenêtre, sous le bandeau d'onglets.)
            var wr = w.Current.BoundingRectangle;
            var firstTile = new Point((int)(wr.Left + wr.Width * 0.27), (int)(wr.Top + 46 + (wr.Height - 46) * 0.3));
            Gesture.DoubleClick(firstTile, glideMs: 650);
            Ui.WaitUntil(() => !Ui.IsOn(toggle), "retour aux onglets", 4000);
            Gesture.Hold(1300);

            // Maj+clic sur le dernier onglet, puis une seule croix : tout se ferme.
            var tabs = Scenarios.TabItems(tabControl);
            Gesture.ShiftClick(Gesture.At(tabs[^1], 0.35, 0.5), Keycap(s, "Shift", "click"), glideMs: 650);
            Gesture.Hold(700);
            var close = tabs[^1].FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
            Gesture.Click(close, glideMs: 500);
            Ui.WaitUntil(() => !Native.VisibleWindowsOf(s.Ui.ProcessId).Contains(handle), "fenêtre des sessions fermée", 8000);
            Gesture.Hold(400);

            // Retour au départ : sélection levée, le GIF boucle sans à-coup.
            Gesture.Click(s.DeselectButton(), glideMs: 650);
            Ui.WaitUntil(() => !s.SelectionBarShown, "sélection levée", 4000);
            Gesture.Glide(rest, 600);
            Gesture.Hold(700);
            film.Cut();
        }
        finally
        {
            try { s.Reset(); } catch { }
            try { Scenarios.SetTabbedSessions(s, false); } catch { }
        }
    }

    // MARK: - Presse-papiers partagé

    private static void SharedClipboard(Shot s, Film film)
    {
        var main = PrepareMain(s);
        s.ClearSearch();
        // Le presse-papiers de l'utilisateur est mis de côté (texte seulement)
        // et rendu à la fin. Pendant la scène, il ne contient que du texte inventé.
        var saved = LocalClipboard.SaveText();
        AutomationElement? w = null;
        AutomationElement? sync = null;
        try
        {
            // Contenu neutre avant d'activer la synchronisation : elle envoie
            // aussitôt le presse-papiers du poste à la machine.
            LocalClipboard.Set(s.Cast.Path("Passation accueil", "Front desk handover"));

            // Le bureau de la machine d'accueil (une note de passation), sous
            // la recherche de la fenêtre principale, qui reste visible.
            w = s.OpenFromList("ACCUEIL-01", "MenuDesktop");
            // L'ouverture passe par la liste : sa recherche et sa sélection ne doivent pas rester à l'écran.
            s.ClearSearch();
            s.ClearSelection();
            var mr = main.Current.BoundingRectangle;
            const int headerKept = 160;
            Ui.Place(w, mr.Left, mr.Top + headerKept, mr.Width, mr.Height - headerKept);
            var image = s.Ui.Get(w, "ScreenImage");
            Ui.WaitUntil(() => !image.Current.IsOffscreen && image.Current.BoundingRectangle.Width > 100, "image du bureau", 15000);
            Thread.Sleep(1500);
            s.Ui.Front(w);
            sync = s.Ui.Get(w, "ClipboardSyncButton");
            var paste = s.Ui.Get(w, "PasteButton");
            var area = ScreenImageArea(w);
            var rest = new Point((int)(area.Left + area.Width * 0.72), (int)(area.Top + area.Height * 0.62));
            Gesture.Rest(rest);
            Thread.Sleep(400);

            film.Roll(main);
            Gesture.Hold(700);

            // Synchronisation du presse-papiers (⇄).
            Gesture.Click(sync, glideMs: 650);
            Gesture.Hold(700);

            // Poste → machine : un texte copié sur ce poste, puis « Coller ».
            var copied = s.Cast.Path(@"\\SRV-FICHIERS\Commun\pilote-imprimante-v5.2.zip", @"\\SRV-FILES\Common\printer-driver-v5.2.zip");
            film.Caption((s.Lang == "fr" ? "Copié sur ce poste : " : "Copied on this PC: ") + copied, 2300);
            LocalClipboard.Set(copied);
            Gesture.Hold(1300);
            Gesture.Click(paste, glideMs: 650);
            Gesture.Hold(1400);

            // Machine → poste : un nom de machine sélectionné dans la note, Ctrl+C.
            var name = new Point((int)(area.Left + area.Width * 0.19), (int)(area.Top + area.Height * 0.283));
            Gesture.DoubleClick(name, glideMs: 650);
            Gesture.Hold(500);
            Gesture.Press("^c", Keycap(s, "Ctrl", "C"), 200);
            var expected = s.Cast.Machine("COMPTA-03");
            Ui.WaitUntil(() => LocalClipboard.Text() == expected, "presse-papiers ramené de la machine", 8000);
            Gesture.Hold(600);

            // Collé dans Mesh Control : la recherche de la liste des machines.
            Gesture.Click(Gesture.At(s.Ui.Get(main, "SearchBox"), 0.25, 0.5), glideMs: 650);
            Gesture.Press("^v", Keycap(s, "Ctrl", "V"), 300);
            Gesture.Hold(1600);
            film.Cut();
        }
        finally
        {
            // Synchronisation coupée (réglage retenu) et fenêtre fermée avant de
            // rendre le presse-papiers : rien du poste ne part vers la machine.
            try
            {
                if (sync is not null && sync.Current.HelpText == s.T.Key("Desktop_ClipboardSyncOnTip")) Ui.Invoke(sync);
            }
            catch { }
            try { if (w is not null) ((WindowPattern)w.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch { }
            Thread.Sleep(500);
            try { s.ClearSearch(); } catch { }
            LocalClipboard.Restore(saved);
        }
    }

    // MARK: - Outils

    /// <summary>Fenêtre principale au premier plan, à la taille des animations.</summary>
    // MARK: - Tunnels de ports

    private static void PortTunnels(Shot s, Film film)
    {
        // Fenêtre plus haute : le long menu de la machine tient dans le cadre.
        var main = PrepareMain(s, TunnelTop, TunnelHeight);
        Scenarios.CloseTunnels(s);
        s.ClearSearch();
        var rest = HeaderRest(main);
        Gesture.Rest(rest);
        var row = s.DeviceRows("COMPTA-02")[^1];
        Thread.Sleep(400);

        film.Roll(main);
        Gesture.Hold(600);

        // Menu de la machine, « Ouvrir un tunnel… ».
        var w = OpenTunnelDialog(s, row);
        Gesture.Hold(600);

        // Page web, sur un appareil du réseau de la machine : une imprimante.
        Choose(s, s.Ui.Get(w, "KindCombo"), s.T.Key("Tunnel_KindHttp"));
        Choose(s, s.Ui.Get(w, "TargetCombo"), s.T.Key("Tunnel_TargetNetwork"));
        Gesture.Click(s.Ui.Get(w, "TunnelAddress"), glideMs: 500);
        Gesture.Type("192.0.2.40", 130);
        Gesture.Hold(700);
        // Rien ne doit s'ouvrir sur ce poste pendant le tournage : programme non lancé.
        Gesture.Click(s.Ui.Get(w, "LaunchCheck"), glideMs: 500);
        Gesture.Hold(300);
        SubmitTunnel(s, w);

        // Message d'ouverture, pastille de l'en-tête, puis le panneau.
        Gesture.Glide(rest, 600);
        Gesture.Hold(1600);
        var pill = s.Ui.Get(main, "TunnelsPill");
        Gesture.Click(pill, glideMs: 600);
        var closeAll = s.Ui.InPopups("TunnelsCloseAllButton");
        Gesture.Hold(2200);

        // « Tout fermer » : la pastille disparaît, le GIF boucle.
        Gesture.Click(closeAll, glideMs: 600);
        Ui.WaitUntil(() => Ui.ById(main, "TunnelsPill") is not { Current.IsOffscreen: false }, "tunnels fermés", 4000);
        Gesture.Glide(rest, 600);
        Gesture.Hold(700);
        film.Cut();
    }

    private static void SavedTunnels(Shot s, Film film)
    {
        // Fenêtre plus haute : le long menu de la machine tient dans le cadre.
        var main = PrepareMain(s, TunnelTop, TunnelHeight);
        Scenarios.CloseTunnels(s);
        s.ClearSearch();
        var rest = HeaderRest(main);
        Gesture.Rest(rest);
        var row = s.DeviceRows("COMPTA-02")[^1];
        Thread.Sleep(400);

        film.Roll(main);
        Gesture.Hold(600);

        // Bureau à distance (proposé d'office pour un poste Windows), mémorisé.
        var w = OpenTunnelDialog(s, row);
        Gesture.Hold(600);
        Gesture.Click(s.Ui.Get(w, "RememberCheck"), glideMs: 600);
        Gesture.Hold(400);
        Gesture.Click(s.Ui.Get(w, "LaunchCheck"), glideMs: 450);
        Gesture.Hold(300);
        SubmitTunnel(s, w);
        Gesture.Hold(900);

        // Survol de la ligne : le bouton RDP est là.
        // (Le curseur reste sur la ligne : l'info-bulle du bouton sortirait du cadre.)
        var onRow = Gesture.At(row, 0.55, 0.5);
        Gesture.Glide(onRow, 650);
        var tip = s.T.Key("Tunnel_RdpButtonTip");
        Ui.WaitFor(() => main.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, tip))
            .Cast<AutomationElement>()
            .FirstOrDefault(b => !b.Current.IsOffscreen && b.Current.BoundingRectangle.Width > 0), "bouton RDP");
        Gesture.Hold(2000);

        // Menu de la machine : le sous-menu « Tunnels » liste le tunnel mémorisé.
        Gesture.RightClick(Gesture.OnName(row), glideMs: 600);
        var tunnels = s.Ui.InPopups("MenuTunnel");
        Gesture.Hold(400);
        Gesture.Click(tunnels, glideMs: 550);
        var saved = s.Ui.MenuItem(s.T.Key("Tunnel_KindRdp"));
        Gesture.Glide(Gesture.At(saved), 600);
        Gesture.Hold(1800);
        Gesture.Press("{ESC}", null, 250);
        Gesture.Press("{ESC}", null, 300);

        // Panneau : l'étoile pleine oublie le tunnel, puis tout se ferme.
        var pill = s.Ui.Get(main, "TunnelsPill");
        Gesture.Click(pill, glideMs: 650);
        var closeAll = s.Ui.InPopups("TunnelsCloseAllButton");
        var star = s.Ui.InPopups(s.T.Key("Tunnel_ForgetTip"));
        Gesture.Hold(900);
        Gesture.Click(star, glideMs: 600);
        Gesture.Hold(1200);
        Gesture.Click(closeAll, glideMs: 550);
        Ui.WaitUntil(() => Ui.ById(main, "TunnelsPill") is not { Current.IsOffscreen: false }, "tunnels fermés", 4000);
        Gesture.Glide(rest, 600);
        Gesture.Hold(700);
        film.Cut();
    }

    /// <summary>Clic droit sur la ligne, « Ouvrir un tunnel… » : la boîte, filmée dès son ouverture.</summary>
    private static AutomationElement OpenTunnelDialog(Shot s, AutomationElement row)
    {
        Gesture.RightClick(Gesture.OnName(row), glideMs: 650);
        var item = s.Ui.InPopups("MenuTunnel");
        Gesture.Hold(500);
        var before = s.Ui.WindowHandles();
        Gesture.Click(item, glideMs: 500);
        return AutomationElement.FromHandle(FirstNewWindow(s, before, "boîte de tunnel"));
    }

    /// <summary>Choix dans une liste déroulante, à la souris.</summary>
    private static void Choose(Shot s, AutomationElement combo, string label)
    {
        Gesture.Click(combo, glideMs: 550);
        var item = Ui.WaitFor(() => combo.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
            new PropertyCondition(AutomationElement.NameProperty, label))), $"« {label} »");
        Gesture.Hold(500);
        Gesture.Click(item, glideMs: 450);
        Gesture.Hold(500);
    }

    private static void SubmitTunnel(Shot s, AutomationElement w)
    {
        var handle = Ui.Handle(w);
        Gesture.Click(s.Ui.Get(w, "OpenButton"), glideMs: 550);
        Ui.WaitUntil(() => !Native.VisibleWindowsOf(s.Ui.ProcessId).Contains(handle), "boîte de tunnel fermée", 8000);
    }
    private static AutomationElement PrepareMain(Shot s, int top = MainTop, int height = MainHeight)
    {
        var main = s.Main;
        s.Ui.Front(main);
        Ui.Place(main, MainLeft, top, MainWidth, height);
        Thread.Sleep(700);
        return main;
    }

    /// <summary>Repos du curseur : une zone vide de l'en-tête, qui n'allume aucun survol.</summary>
    private static Point HeaderRest(AutomationElement main)
    {
        var r = main.Current.BoundingRectangle;
        return new Point((int)(r.Left + r.Width * 0.6), (int)(r.Top + 80));
    }

    /// <summary>
    /// Zone de l'image du bureau distant. L'élément Image est cherché d'abord ;
    /// à défaut, la zone se déduit de la fenêtre : sous la barre d'outils, au-dessus
    /// de la barre d'état, en 16:9 centré (écran de 1920×1080 ajusté).
    /// </summary>
    private static System.Windows.Rect ScreenImageArea(AutomationElement w)
    {
        if (Ui.ById(w, "ScreenImage") is { } image && image.Current.BoundingRectangle is { Width: > 100 } r) return r;
        var win = w.Current.BoundingRectangle;
        var host = new System.Windows.Rect(win.Left, win.Top + 46, win.Width, win.Height - 46 - 30);
        var scale = Math.Min(host.Width / 1920, host.Height / 1080);
        double iw = 1920 * scale, ih = 1080 * scale;
        return new System.Windows.Rect(host.Left + (host.Width - iw) / 2, host.Top + (host.Height - ih) / 2, iw, ih);
    }

    /// <summary>Touches d'un raccourci, dans la langue du film.</summary>
    private static string Keycap(Shot s, params string[] keys)
        => string.Join(" + ", keys.Select(k => s.Lang != "fr" ? k : k switch
        {
            "Shift" => "Maj",
            "Enter" => "Entrée",
            "Esc" => "Échap",
            "click" => "clic",
            _ => k,
        }));

    /// <summary>
    /// Fenêtre apparue depuis <paramref name="before"/>, guettée de près :
    /// l'enregistrement doit commencer avec elle.
    /// </summary>
    private static IntPtr FirstNewWindow(Shot s, HashSet<int> before, string what)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < 15000)
        {
            var h = Native.VisibleWindowsOf(s.Ui.ProcessId)
                .FirstOrDefault(h => !before.Contains((int)h) && Native.TitleOf(h).Length > 0 && !Native.IsCloaked(h));
            if (h != IntPtr.Zero) return h;
            Thread.Sleep(20);
        }
        throw new TimeoutException($"Introuvable : {what}.");
    }
}

/// <summary>
/// Gestes à rythme humain pour les animations : la vraie souris glisse en
/// douceur jusqu'à sa cible, les clics y laissent un anneau, le texte se tape
/// lettre par lettre. Les gardes du robot s'appliquent : un clic ou un
/// glisser seulement sur une fenêtre de Mesh Control, une frappe seulement si
/// Mesh Control est au premier plan, et tout s'arrête si la session se verrouille.
/// </summary>
internal static class Gesture
{
    private static readonly Random Jitter = new(7);

    public static void Guard()
    {
        if (Native.SessionLocked() || Film.Current?.Locked == true) throw new SessionLockedException();
    }

    private static Point Cursor()
    {
        Native.GetCursorPos(out var p);
        return new Point(p.X, p.Y);
    }

    /// <summary>Point d'un élément, en fraction de sa largeur et de sa hauteur.</summary>
    public static Point At(AutomationElement e, double fx = 0.5, double fy = 0.5)
    {
        var r = e.Current.BoundingRectangle;
        return new Point((int)(r.Left + r.Width * fx), (int)(r.Top + r.Height * fy));
    }

    /// <summary>Ligne d'une liste : sur son nom, près du bord gauche.</summary>
    public static Point OnName(AutomationElement row)
    {
        var r = row.Current.BoundingRectangle;
        return new Point((int)(r.Left + Math.Min(70, r.Width / 2)), (int)(r.Top + r.Height / 2));
    }

    /// <summary>Pose le curseur sans geste visible (avant l'enregistrement).</summary>
    public static void Rest(Point p)
    {
        Native.SetCursorPos(p.X, p.Y);
        Native.MouseTo(p.X, p.Y);
        Thread.Sleep(150);
    }

    /// <summary>Attente pendant l'enregistrement, interrompue si la session se verrouille.</summary>
    public static void Hold(int ms)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < ms)
        {
            Guard();
            Thread.Sleep((int)Math.Min(100, Math.Max(1, ms - watch.ElapsedMilliseconds)));
        }
    }

    /// <summary>Déplacement réel de la souris, accéléré puis freiné (WPF reçoit chaque WM_MOUSEMOVE).</summary>
    public static void Glide(Point to, int ms = 550)
    {
        Guard();
        var from = Cursor();
        if (Math.Abs(to.X - from.X) + Math.Abs(to.Y - from.Y) < 2 || ms <= 0)
        {
            Native.MouseTo(to.X, to.Y);
            return;
        }
        var steps = Math.Max(4, ms / 12);
        var watch = Stopwatch.StartNew();
        for (var i = 1; i <= steps; i++)
        {
            var t = (double)i / steps;
            var e = t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
            Native.MouseTo(from.X + (int)Math.Round((to.X - from.X) * e), from.Y + (int)Math.Round((to.Y - from.Y) * e));
            var wait = (long)(ms * t) - watch.ElapsedMilliseconds;
            if (wait > 0) Thread.Sleep((int)wait);
        }
    }

    public static void Click(AutomationElement e, int glideMs = 550, int pauseMs = 250)
        => Click(At(e), glideMs, pauseMs);

    /// <summary>Vrai clic gauche, après un glisser jusqu'au point, seulement s'il tombe sur Mesh Control.</summary>
    public static void Click(Point p, int glideMs = 550, int pauseMs = 250)
    {
        Glide(p, glideMs);
        Thread.Sleep(90);
        Ui.EnsureOwnWindowAt(p.X, p.Y);
        Native.LeftDown();
        Film.Current?.Click(p.X, p.Y);
        Thread.Sleep(70);
        Native.LeftUp();
        Thread.Sleep(pauseMs);
    }

    /// <summary>Double-clic réel, seulement sur Mesh Control.</summary>
    public static void DoubleClick(Point p, int glideMs = 550, int pauseMs = 250)
    {
        Glide(p, glideMs);
        Thread.Sleep(90);
        Ui.EnsureOwnWindowAt(p.X, p.Y);
        for (var i = 0; i < 2; i++)
        {
            Native.LeftDown();
            if (i == 0) Film.Current?.Click(p.X, p.Y);
            Thread.Sleep(50);
            Native.LeftUp();
            Thread.Sleep(70);
        }
        Thread.Sleep(pauseMs);
    }

    /// <summary>Vrai clic droit (menu contextuel), après un glisser jusqu'au point, seulement sur Mesh Control.</summary>
    public static void RightClick(Point p, int glideMs = 550, int pauseMs = 300)
    {
        Glide(p, glideMs);
        Thread.Sleep(90);
        Ui.EnsureOwnWindowAt(p.X, p.Y);
        Native.mouse_event(Native.MouseRightDown, 0, 0, 0, UIntPtr.Zero);
        Film.Current?.Click(p.X, p.Y);
        Thread.Sleep(70);
        Native.mouse_event(Native.MouseRightUp, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(pauseMs);
    }

    /// <summary>Ctrl+clic (ajout à la sélection), Ctrl relâché quoi qu'il arrive.</summary>
    public static void CtrlClick(Point p, string caption, int glideMs = 550)
        => ModifiedClick(p, caption, 0x11, glideMs);

    /// <summary>Maj+clic (sélection d'une plage), Maj relâchée quoi qu'il arrive.</summary>
    public static void ShiftClick(Point p, string caption, int glideMs = 550)
        => ModifiedClick(p, caption, 0x10, glideMs);

    private static void ModifiedClick(Point p, string caption, byte vk, int glideMs)
    {
        Glide(p, glideMs);
        Thread.Sleep(90);
        Ui.EnsureOwnWindowAt(p.X, p.Y);
        if (Ui.KeyboardTarget != 0 && Native.ForegroundProcessId() != Ui.KeyboardTarget)
            throw new InvalidOperationException("clic avec touche annulé : Mesh Control n'est plus au premier plan");
        Film.Current?.Caption(caption, 1100);
        Native.keybd_event(vk, 0, 0, UIntPtr.Zero);   // Ctrl ou Maj enfoncée
        try
        {
            Thread.Sleep(120);
            Native.LeftDown();
            Film.Current?.Click(p.X, p.Y);
            Thread.Sleep(70);
            Native.LeftUp();
            Thread.Sleep(120);
        }
        finally
        {
            Native.keybd_event(vk, 0, 2, UIntPtr.Zero);
        }
        Thread.Sleep(200);
    }

    /// <summary>
    /// Glisser-déposer lent entre deux points de Mesh Control. Le bouton n'est
    /// relâché que si le point d'arrivée appartient à Mesh Control ; sinon le
    /// glisser est annulé (Échap).
    /// </summary>
    public static void Drag(Point from, Point to, int ms = 1000)
    {
        Glide(from, 600);
        Thread.Sleep(120);
        Ui.EnsureOwnWindowAt(from.X, from.Y);
        Ui.EnsureOwnWindowAt(to.X, to.Y);
        Native.LeftDown();
        Film.Current?.Click(from.X, from.Y);
        Thread.Sleep(180);
        try
        {
            Glide(to, ms);
            Thread.Sleep(350);
        }
        finally
        {
            if (Native.ProcessAt(to.X, to.Y) != Ui.KeyboardTarget || Native.ForegroundProcessId() != Ui.KeyboardTarget)
            {
                Native.keybd_event(0x1B, 0, 0, UIntPtr.Zero);   // Échap : annule le glisser
                Native.keybd_event(0x1B, 0, 2, UIntPtr.Zero);
                Thread.Sleep(200);
                Native.LeftUp();
                throw new InvalidOperationException("glisser annulé : le point d'arrivée n'appartient pas à Mesh Control");
            }
            Native.LeftUp();
        }
        Thread.Sleep(300);
    }

    /// <summary>Texte tapé lettre par lettre, à rythme irrégulier.</summary>
    public static void Type(string text, int msPerChar = 170)
    {
        foreach (var c in text)
        {
            Guard();
            Ui.Type(c.ToString(), 0);
            Thread.Sleep(Math.Max(60, msPerChar + Jitter.Next(-45, 70)));
        }
    }

    /// <summary>Raccourci clavier, rappelé par une pastille en bas de l'image (sauf <paramref name="caption"/> null : Entrée d'une commande).</summary>
    public static void Press(string sendKeys, string? caption, int pauseMs = 400)
    {
        Guard();
        if (caption is not null)
        {
            Film.Current?.Caption(caption);
            Thread.Sleep(120);
        }
        Ui.Keys(sendKeys, pauseMs);
    }
}

/// <summary>
/// Presse-papiers de ce poste, posé par le robot lui-même. Celui de
/// l'utilisateur est mis de côté avant la scène et rendu après (texte
/// seulement) ; il n'est ni affiché ni transmis.
///
/// Tout passe par un fil STA dédié qui traite ses messages : le dernier à
/// écrire devient propriétaire du presse-papiers, et Windows lui écrit quand
/// une autre application le remplace. Le fil principal du robot, occupé à
/// attendre, bloquerait sinon Mesh Control au moment où sa synchronisation
/// recopie le texte de la machine.
/// </summary>
internal static class LocalClipboard
{
    private static readonly Lazy<System.Windows.Threading.Dispatcher> Pump = new(() =>
    {
        System.Windows.Threading.Dispatcher? dispatcher = null;
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            ready.Set();
            System.Windows.Threading.Dispatcher.Run();
        }) { IsBackground = true, Name = "clipboard" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        return dispatcher!;
    });

    private static T On<T>(Func<T> action) => Pump.Value.Invoke(() => Retry(action));

    public static string? SaveText() => On(() => System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : null);

    public static string? Text() => SaveText();

    public static void Set(string text) => On<object?>(() =>
    {
        System.Windows.Clipboard.SetText(text);
        return null;
    });

    /// <summary>Rend le texte mis de côté, ou vide le presse-papiers s'il n'en contenait pas.</summary>
    public static void Restore(string? saved)
    {
        try
        {
            On<object?>(() =>
            {
                if (saved is null) System.Windows.Clipboard.Clear();
                else System.Windows.Clipboard.SetText(saved);
                return null;
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"    (presse-papiers non rendu : {ex.Message})");
        }
    }

    /// <summary>Une autre application peut tenir le presse-papiers un instant : quelques essais.</summary>
    private static T Retry<T>(Func<T> action)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (System.Runtime.InteropServices.COMException) when (attempt < 10)
            {
                Thread.Sleep(60);
            }
        }
    }
}
