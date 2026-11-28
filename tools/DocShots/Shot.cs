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
                     IEnumerable<Highlight>? marks = null, AutomationElement? cropTo = null, int cropMargin = 12)
    {
        var hwnd = Ui.Handle(window);
        var (image, origin) = popups ? Capture.WindowWithPopups(hwnd, Ui.ProcessId) : Capture.Window(hwnd);
        using (image)
        {
            if (marks is not null) Capture.Annotate(image, origin, marks);
            var final = cropTo is null ? image : Capture.CropTo(image, origin, cropTo, cropMargin);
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

    /// <summary>Retour à l'état neutre entre deux scénarios.</summary>
    public void Reset()
    {
        Ui.Keys("{ESC}", 150);
        Ui.CloseOtherWindows();
        ClearSearch();
        Ui.MouseAway();
    }
}

internal sealed record Scenario(string Name, string Description, Action<Shot> Run);
