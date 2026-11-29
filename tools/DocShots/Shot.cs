using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Automation;

namespace MeshControl.DocShots;

/// <summary>Les personnages et machines fictifs, dans chaque langue du serveur de démonstration.</summary>
internal sealed class Cast(string lang)
{
    public string User => lang == "en" ? "alex.morgan" : "camille.martin";
    public string Password => "demo";

    /// <summary>Nom d'une machine dans la langue de la capture, à partir de son nom français.</summary>
    public string Machine(string french) => lang == "fr" ? french : EnglishNames.GetValueOrDefault(french, french);

    /// <summary>Nom d'un dossier ou fichier fictif dans la langue de la capture.</summary>
    public string Path(string french, string english) => lang == "fr" ? french : english;

    private static readonly Dictionary<string, string> EnglishNames = new()
    {
        ["ACCUEIL-01"] = "FRONTDESK-01", ["SALLE-REUNION"] = "MEETING-ROOM",
        ["COMPTA-01"] = "ACCT-01", ["COMPTA-02"] = "ACCT-02", ["COMPTA-03"] = "ACCT-03",
        ["COMPTA-04"] = "ACCT-04", ["COMPTA-05"] = "ACCT-05",
        ["DIR-PORTABLE"] = "MGMT-LAPTOP", ["DIR-MACBOOK"] = "MGMT-MACBOOK", ["DIR-ASSISTANTE"] = "MGMT-ASSISTANT",
        ["ATELIER-PC01"] = "WORKSHOP-PC01", ["ATELIER-PC02"] = "WORKSHOP-PC02", ["ATELIER-PC03"] = "WORKSHOP-PC03",
        ["ATELIER-SCAN"] = "WORKSHOP-SCAN",
        ["SRV-AD01"] = "SRV-DC01", ["SRV-FICHIERS"] = "SRV-FILES", ["SRV-SUPERVISION"] = "SRV-MONITORING",
        ["PORTABLE-01"] = "LAPTOP-01", ["PORTABLE-02"] = "LAPTOP-02", ["PORTABLE-03"] = "LAPTOP-03",
        ["PORTABLE-04"] = "LAPTOP-04", ["MACBOOK-COMMERCIAL"] = "MACBOOK-SALES",
    };
}

/// <summary>Tout ce dont un scénario a besoin : l'application, le serveur, les textes, l'enregistrement.</summary>
internal sealed class Shot
{
    public required string Lang { get; init; }
    public required string OutDir { get; init; }
    public required string RejectDir { get; init; }
    public required OcrGuard Guard { get; init; }
    public required DemoServer Server { get; init; }
    public required AppInstance App { get; init; }
    public required Texts T { get; init; }
    public required Cast Cast { get; init; }

    public Ui Ui => App.Ui;
    public AutomationElement Main => Ui.MainWindow;

    public List<string> Saved { get; } = new();
    public List<string> Rejected { get; } = new();

    /// <summary>
    /// Enregistre une capture de la fenêtre. Avec <paramref name="popups"/>,
    /// la zone de l'écran est capturée, menus ouverts compris (fenêtre au
    /// premier plan). L'image passe ensuite le contrôle d'anonymisation.
    /// </summary>
    public void Save(string name, AutomationElement window, bool popups = false,
                     IEnumerable<Highlight>? marks = null, AutomationElement? cropTo = null, int cropMargin = 12,
                     System.Windows.Rect? crop = null)
    {
        var hwnd = Ui.Handle(window);
        var (image, origin) = popups ? Capture.WindowWithPopups(hwnd, Ui.ProcessId) : Capture.Window(hwnd);
        using (image)
        {
            if (marks is not null) Capture.Annotate(image, origin, marks);
            var area = crop ?? cropTo?.Current.BoundingRectangle;
            var final = area is not { } a ? image : Capture.CropTo(image, origin, a, cropMargin);
            var path = System.IO.Path.Combine(OutDir, Lang, name + ".png");
            Capture.Save(final, path);
            if (!ReferenceEquals(final, image)) final.Dispose();

            var hits = Guard.CheckAsync(path).GetAwaiter().GetResult();
            if (hits == 0)
            {
                Saved.Add(path);
                Console.WriteLine($"  ✓ {Lang}/{name}.png");
                return;
            }

            // Image refusée : elle sort du dossier de la documentation.
            var rejected = System.IO.Path.Combine(RejectDir, $"{Lang}-{name}.png");
            Directory.CreateDirectory(RejectDir);
            File.Move(path, rejected, overwrite: true);
            Rejected.Add(rejected);
            Console.WriteLine($"  ✗ {Lang}/{name}.png REFUSÉE : {hits} texte(s) interdit(s) — image mise à l'écart");
        }
    }

    // MARK: - Raccourcis communs aux scénarios

    /// <summary>Ligne de la liste des machines, retrouvée au besoin par la recherche.</summary>
    public AutomationElement DeviceRow(string frenchMachine)
    {
        var name = Cast.Machine(frenchMachine);
        var list = Ui.Get(Main, "DeviceList");
        var text = Ui.ByName(list, name);
        if (text is null)
        {
            Ui.SetText(Ui.Get(Main, "SearchBox"), name);
            text = Ui.GetByName(list, name);
        }
        return Ui.WaitFor(() => TreeWalker.ControlViewWalker.GetParent(text), $"ligne {name}");
    }

    /// <summary>
    /// Ouvre une session par le menu contextuel de la machine (MenuDesktop,
    /// MenuTerminal, MenuFiles…) : plus sûr qu'un raccourci clavier, qui peut
    /// arriver pendant qu'une fenêtre se ferme encore.
    /// </summary>
    public AutomationElement OpenFromList(string frenchMachine, string menuItem)
    {
        Ui.CloseMessageBoxes();
        Ui.Front(Main);
        var row = DeviceRow(frenchMachine);
        Ui.Select(row);
        var before = Ui.WindowHandles();
        Ui.RightClick(row);
        Ui.Invoke(Ui.InPopups(menuItem));
        var window = Ui.NewWindow(before, $"session {Cast.Machine(frenchMachine)}");
        System.Threading.Thread.Sleep(800);
        return window;
    }

    public void ClearSearch()
    {
        if (Ui.ById(Main, "SearchBox") is { } box) Ui.SetText(box, "");
    }

    /// <summary>Lignes de la liste qui portent ce nom de machine (une machine favorite ou récente y figure deux fois).</summary>
    public List<AutomationElement> DeviceRows(string frenchMachine)
    {
        var name = Cast.Machine(frenchMachine);
        var list = Ui.Get(Main, "DeviceList");
        return Ui.WaitFor(() =>
        {
            var rows = list.FindAll(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "NameText"),
                    new PropertyCondition(AutomationElement.NameProperty, name)))
                .Cast<AutomationElement>()
                .Select(t => TreeWalker.ControlViewWalker.GetParent(t))
                .Where(r => r is not null)
                .OrderBy(r => r.Current.BoundingRectangle.Top)
                .ToList();
            return rows.Count > 0 ? rows : null;
        }, $"ligne {name}");
    }

    /// <summary>
    /// Sélectionne ces machines dans la liste (sélection multiple). La liste se
    /// recompose à chaque événement du serveur (session ouverte, machine qui
    /// change d'état), ce qui peut défaire une sélection en cours : on la
    /// vérifie, et on la refait au besoin.
    /// </summary>
    /// <param name="groupRow">La ligne du dossier (dernière) plutôt que la copie des favoris ou récents (première).</param>
    public void SelectMachines(bool groupRow, params string[] frenchMachines)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var rows = frenchMachines.Select(m => DeviceRows(m) is var r && groupRow ? r[^1] : r[0]).ToList();
            // Premier élément par un vrai clic : après un clic droit (menu
            // contextuel), la liste ne garde plus une sélection ajoutée par UI
            // Automation tant qu'elle n'a pas reçu de clic gauche.
            Ui.Front(Main);
            Ui.Click(rows[0], leftPart: true);
            Ui.MouseAway();
            foreach (var row in rows.Skip(1)) Ui.AddToSelection(row);
            System.Threading.Thread.Sleep(500);
            var selected = frenchMachines.Count(m => DeviceRows(m).Any(r =>
                r.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var p) && ((SelectionItemPattern)p).Current.IsSelected));
            if (selected == frenchMachines.Length) return;
            System.Threading.Thread.Sleep(800);
        }
        throw new InvalidOperationException($"sélection de {string.Join(", ", frenchMachines)} impossible");
    }

    /// <summary>
    /// Pastille de filtre de la fenêtre principale (« Tous », « Hors ligne »,
    /// « Linux »…), au-dessus de la liste : un bouton dont le premier texte est le libellé.
    /// </summary>
    public AutomationElement Chip(string label)
        => Ui.WaitFor(() => Main.FindAll(TreeScope.Children, new PropertyCondition(
                    AutomationElement.ControlTypeProperty, ControlType.Button))
                .Cast<AutomationElement>()
                .FirstOrDefault(b => TreeWalker.ControlViewWalker.GetFirstChild(b) is { } t
                                     && t.Current.Name == label), $"pastille « {label} »");

    public bool ChipActive(AutomationElement chip) => Ui.IsOn(chip);

    /// <summary>Dossier de la barre latérale (« Télétravail », « Toutes les machines »…).</summary>
    public AutomationElement FolderItem(string name)
    {
        var list = Ui.Get(Main, "FolderList");
        var text = Ui.WaitFor(() => list.FindAll(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "FolderName"),
                    new PropertyCondition(AutomationElement.NameProperty, name)))
                .Cast<AutomationElement>().FirstOrDefault(), $"dossier « {name} »");
        return Ui.WaitFor(() => TreeWalker.ControlViewWalker.GetParent(text), $"dossier « {name} »");
    }

    /// <summary>Affiche ou masque la barre latérale des dossiers.</summary>
    public void ShowFolderPane(bool show)
    {
        var shown = Ui.ById(Main, "FolderFilterBox") is { } box && !box.Current.IsOffscreen
                    && box.Current.BoundingRectangle.Width > 0;
        if (shown == show) return;
        // Vrai clic : un Invoke laisse au bouton un cadre de focus pointillé, visible sur la capture.
        Ui.Front(Main);
        Ui.Click(Ui.Get(Main, "ToggleViewButton"));
        Ui.MouseAway();
        System.Threading.Thread.Sleep(700);
    }

    /// <summary>Barre de sélection multiple affichée (deux machines ou plus).</summary>
    public bool SelectionBarShown
        => Ui.ById(Main, "SelectionText") is { } t && !t.Current.IsOffscreen && t.Current.Name.Length > 0
           && t.Current.BoundingRectangle.Width > 0;

    /// <summary>Bouton qui ferme la barre de sélection (croix à droite, sans nom).</summary>
    public AutomationElement DeselectButton()
    {
        var send = Ui.Get(Main, "BulkSendFilesButton").Current.BoundingRectangle;
        return Ui.WaitFor(() => Main.FindAll(TreeScope.Descendants, new PropertyCondition(
                    AutomationElement.ControlTypeProperty, ControlType.Button))
                .Cast<AutomationElement>()
                .Where(b => b.Current.BoundingRectangle is var r && r.Left >= send.Right
                            && Math.Abs((r.Top + r.Bottom) / 2 - (send.Top + send.Bottom) / 2) < 8)
                .OrderBy(b => b.Current.BoundingRectangle.Left)
                .FirstOrDefault(), "bouton de désélection");
    }

    public void ClearSelection()
    {
        if (SelectionBarShown) Ui.Invoke(DeselectButton());
        // Ligne seule restée sélectionnée (session ouverte depuis la liste) :
        // elle resterait surlignée sur les captures suivantes.
        if (Ui.ById(Main, "DeviceList") is { } list
            && list.TryGetCurrentPattern(SelectionPattern.Pattern, out var p))
        {
            foreach (var item in ((SelectionPattern)p).Current.GetSelection())
            {
                try { ((SelectionItemPattern)item.GetCurrentPattern(SelectionItemPattern.Pattern)).RemoveFromSelection(); }
                catch { }
            }
        }
    }

    /// <summary>Zone de la barre de sélection (un Border, absent d'UI Automation) : son contenu et ses marges.</summary>
    public System.Windows.Rect SelectionBarArea()
        => Ui.Grow(Ui.Union(Ui.Get(Main, "SelectionText"), Ui.Get(Main, "BulkWakeButton"), DeselectButton()),
                   12, 6, 6, 6);

    /// <summary>Ouvre le volet des réglages et rend sa zone défilante.</summary>
    public AutomationElement OpenSettings()
    {
        Ui.Front(Main);
        // Volet replié : il est absent d'UI Automation, son en-tête compris.
        if (Ui.ById(Main, "SettingsSubtitle") is not { } title || title.Current.IsOffscreen
            || title.Current.BoundingRectangle.Width <= 0
            || title.Current.BoundingRectangle.Left > Main.Current.BoundingRectangle.Right - 20)
        {
            // Vrai clic : ouvert par Invoke, le volet garderait un cadre de focus pointillé.
            Ui.Click(Ui.Get(Main, "SettingsButton"));
            Ui.MouseAway();
            System.Threading.Thread.Sleep(900);
        }
        return Ui.ScrollParent(Ui.Get(Main, "VersionText"));
    }

    /// <summary>Le raccourci global appartient-il bien à l'instance du robot ? Sinon, scénario sauté.</summary>
    public void RequireOwnHotkey()
    {
        if (ForeignInstance is { } other)
            throw new ScenarioSkipped($"une autre instance de Mesh Control tourne ({other}) : elle pourrait recevoir le raccourci");
        if (!HotkeyRegistered)
            throw new ScenarioSkipped("le raccourci de recherche rapide est signalé indisponible dans l'en-tête");
    }

    /// <summary>Autre instance de Mesh Control sur ce poste (hors du dépôt), s'il y en a une.</summary>
    public string? ForeignInstance { get; init; }

    /// <summary>L'en-tête n'a pas signalé de conflit de raccourci au démarrage.</summary>
    public bool HotkeyRegistered { get; set; } = true;

    /// <summary>Volet des réglages ouvert : il se referme par Annuler, sans rien enregistrer.</summary>
    public void CloseSettings()
    {
        if (Ui.ById(Main, "SettingsSubtitle") is { } title && !title.Current.IsOffscreen
            && title.Current.BoundingRectangle.Width > 0
            && Ui.ByName(Main, T.Key("Common_Cancel")) is { } cancel)
        {
            Ui.Invoke(cancel);
            System.Threading.Thread.Sleep(500);
        }
    }

    /// <summary>Retour à l'état neutre entre deux scénarios.</summary>
    public void Reset()
    {
        // Menus ouverts : Échap, seulement s'il y en a un et que Mesh Control a
        // le clavier. Une frappe inutile ferait afficher à WPF des cadres de
        // focus pointillés sur les captures suivantes.
        if (Native.ForegroundProcessId() == Ui.ProcessId && Ui.HasOpenPopup()) Ui.Keys("{ESC}", 150);
        Ui.CloseOtherWindows();
        foreach (var step in new Action[] { CloseSettings, ClearSelection, ClearSearch })
        {
            try { step(); } catch { }
        }
        NeutralMouse();
    }

    /// <summary>
    /// Vrai déplacement de souris sur une zone vide de l'en-tête : la souris
    /// redevient pour WPF le dernier périphérique utilisé, et un focus posé
    /// ensuite par UI Automation ne dessine pas de cadre pointillé.
    /// </summary>
    public void NeutralMouse()
    {
        try
        {
            var r = Main.Current.BoundingRectangle;
            Ui.HoverAt((int)(r.Left + r.Width * 0.6), (int)(r.Top + 75), 150);
        }
        catch { }
        Ui.MouseAway();
    }
}

/// <summary>Scénario volontairement sauté (condition de sécurité non remplie), sans être un échec.</summary>
internal sealed class ScenarioSkipped(string reason) : Exception(reason);

/// <summary>
/// Passe où joue un scénario : la principale (premier lancement, liste des
/// machines), ou celle de la connexion à deux facteurs, sur une nouvelle
/// instance et un serveur qui exige un code.
/// </summary>
internal enum Pass { Main, TwoFactor }

internal sealed record Scenario(string Name, string Description, Action<Shot> Run, Pass Pass = Pass.Main);
