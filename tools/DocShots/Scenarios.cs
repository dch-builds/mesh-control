using System.Collections.Generic;
using System.Threading;

namespace MeshControl.DocShots;

/// <summary>
/// Scénarios de capture, joués dans l'ordre pour chaque langue. Chacun part
/// de la fenêtre principale connectée, et y revient (Reset) en fin de course.
/// Le nom d'un scénario est celui de l'image produite.
///
/// Les textes se citent en français (s.T["…"]) et sont traduits par la table
/// de l'application ; les machines aussi (s.Cast.Machine("COMPTA-01")).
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
            Ui.Hover(row);
            s.Save("device-list-hover", s.Main, popups: true, marks: [new Highlight(row, Padding: 2)]);
        }),

        new("device-list-filter", "Filtre par système (puce Linux) et compteurs", s =>
        {
            s.Ui.Front(s.Main);
            var linux = s.Ui.ButtonWithText(s.Main, "Linux");
            Ui.Invoke(linux);
            Ui.MouseAway();
            s.Save("device-list-filter", s.Main, marks: [new Highlight(linux, 1)]);
            Ui.Invoke(linux);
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
            var toggle = s.Ui.Get(s.Main, "ToggleViewButton");
            Ui.Invoke(toggle);
            Thread.Sleep(600);
            Ui.MouseAway();
            s.Save("device-list-folders", s.Main);
            Ui.Invoke(toggle);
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

        // MARK: - Terminal et fichiers

        new("terminal", "Terminal sur un serveur Linux", s =>
        {
            var w = s.OpenFromList("SRV-WEB01", "MenuTerminal");
            Thread.Sleep(2500);
            s.Ui.Front(w);
            Ui.Type("systemctl status nginx");
            Ui.Keys("{ENTER}", 600);
            Ui.Type("df -h");
            Ui.Keys("{ENTER}", 800);
            Ui.MouseAway();
            s.Save("terminal", w);
        }),

        new("files", "Fichiers d'un serveur Windows", s =>
        {
            var w = s.OpenFromList("SRV-FICHIERS", "MenuFiles");
            var list = s.Ui.Get(w, "FileList");
            s.Ui.Front(w);
            Ui.DoubleClick(s.Ui.GetByName(list, "D:"));
            Ui.DoubleClick(s.Ui.GetByName(list, s.Cast.Path("Partages", "Shares")));
            Ui.DoubleClick(s.Ui.GetByName(list, s.Cast.Path("Commun", "Common")));
            Ui.MouseAway();
            s.Save("files", w);
        }),

        // MARK: - Réglages

        new("settings", "Volet des réglages", s =>
        {
            s.Ui.Front(s.Main);
            Ui.Invoke(s.Ui.Get(s.Main, "SettingsButton"));
            Thread.Sleep(700);
            Ui.MouseAway();
            s.Save("settings", s.Main);
        }),

        new("settings-appearance", "Réglages : section Apparence (langue, thème, densité)", s =>
        {
            s.Ui.Front(s.Main);
            if (Ui.ById(s.Main, "LanguageCombo") is not { } combo || combo.Current.IsOffscreen)
                Ui.Invoke(s.Ui.Get(s.Main, "SettingsButton"));
            Thread.Sleep(500);
            s.Ui.Get(s.Main, "DensityCombo").SetFocus();
            Thread.Sleep(500);
            Ui.MouseAway();
            s.Save("settings-appearance", s.Main, marks: [new Highlight(s.Ui.Get(s.Main, "LanguageCombo"), 1)]);
            Ui.Keys("{ESC}");
        }),
    ];
}
