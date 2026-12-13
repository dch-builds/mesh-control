using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using Forms = System.Windows.Forms;

namespace MeshControl.DocShots;

/// <summary>
/// Pilotage de Mesh Control par UI Automation : recherche d'éléments par
/// AutomationId (x:Name) ou par libellé, actions, attentes. Les libellés se
/// prennent dans la table de l'application (Strings), dans la langue de la
/// capture : aucun texte n'est écrit en dur dans les scénarios.
/// </summary>
internal sealed class Ui(int processId)
{
    public const string MainTitle = "Mesh Control";

    public int ProcessId { get; } = processId;

    // MARK: - Fenêtres

    public AutomationElement? FindWindow(Func<string, bool> title)
        => AutomationElement.RootElement
            .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
            .Cast<AutomationElement>()
            .FirstOrDefault(w => w.Current.ClassName != DialogClass && title(w.Current.Name));

    /// <summary>Classe des boîtes de message Windows (MessageBox) : elles aussi s'intitulent « Mesh Control ».</summary>
    private const string DialogClass = "#32770";

    public AutomationElement MainWindow => WaitFor(() => FindWindow(t => t == MainTitle), "fenêtre principale");

    /// <summary>Fenêtre des sessions (bureau, terminal, fichiers) : titre « … — Mesh Control ».</summary>
    public AutomationElement SessionWindow(string titleContains)
        => WaitFor(() => FindWindow(t => t != MainTitle && t.Contains(titleContains, StringComparison.OrdinalIgnoreCase)),
                   $"fenêtre « {titleContains} »");

    public static IntPtr Handle(AutomationElement window) => new(window.Current.NativeWindowHandle);

    /// <summary>
    /// Fenêtres titrées et visibles du processus, par handle (pour repérer
    /// celle qui va s'ouvrir). EnumWindows plutôt qu'UI Automation : une
    /// fenêtre possédée (Envoyer des fichiers, Partager…) n'apparaît dans
    /// l'arbre UIA que sous sa propriétaire.
    /// </summary>
    public HashSet<int> WindowHandles()
        => Native.VisibleWindowsOf(ProcessId).Select(h => (int)h).ToHashSet();

    /// <summary>
    /// Fenêtre apparue depuis <paramref name="before"/>, quel que soit son titre :
    /// une session dans sa propre fenêtre ne porte pas toujours le nom de la machine.
    /// </summary>
    public AutomationElement NewWindow(HashSet<int> before, string what)
        => WaitFor(() => Native.VisibleWindowsOf(ProcessId)
            .Where(h => !before.Contains((int)h) && Native.TitleOf(h).Length > 0)
            .Select(AutomationElement.FromHandle)
            .FirstOrDefault(), what);

    public void Front(AutomationElement window)
    {
        Native.BringToFront(Handle(window));
        Thread.Sleep(250);
    }

    /// <summary>Ferme toutes les fenêtres sauf la principale (sessions, outils, fenêtres possédées).</summary>
    public void CloseOtherWindows()
    {
        foreach (var h in Native.VisibleWindowsOf(ProcessId).Where(h => Native.TitleOf(h) is not ("" or MainTitle)))
        {
            try
            {
                var w = AutomationElement.FromHandle(h);
                ((WindowPattern)w.GetCurrentPattern(WindowPattern.Pattern)).Close();
            }
            catch { }
        }
        // Attendre la fermeture effective : une session ouverte pendant ce
        // temps rejoindrait la fenêtre d'onglets qui disparaît.
        WaitUntil(() => Native.VisibleWindowsOf(ProcessId).All(h => Native.TitleOf(h) is "" or MainTitle),
                  "fermeture des fenêtres", 8000);
        // La boîte « session terminée » d'une fenêtre Fichiers arrive un peu après.
        var until = Environment.TickCount64 + 1500;
        while (Environment.TickCount64 < until)
        {
            CloseMessageBoxes();
            Thread.Sleep(150);
        }
    }

    /// <summary>Menu, liste déroulante ou info-bulle ouverts : fenêtre visible et sans titre du processus.</summary>
    public bool HasOpenPopup()
        => Native.VisibleWindowsOf(ProcessId).Any(h =>
        {
            if (Native.TitleOf(h).Length > 0) return false;
            Native.GetWindowRect(h, out var r);
            return r.Right - r.Left > 20 && r.Bottom - r.Top > 20;
        });

    /// <summary>
    /// Ferme les boîtes de message restées ouvertes. Fermer une fenêtre
    /// Fichiers affiche « La session de fichiers s'est terminée. » : la boîte,
    /// intitulée « Mesh Control », passerait sinon pour la fenêtre principale.
    /// </summary>
    public void CloseMessageBoxes()
    {
        foreach (var w in AutomationElement.RootElement
                     .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
                     .Cast<AutomationElement>()
                     .Where(w => w.Current.ClassName == DialogClass))
        {
            Console.WriteLine($"    (boîte de message fermée : « {MessageOf(w)} »)");
            try { ((WindowPattern)w.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch { }
        }
    }

    private static string MessageOf(AutomationElement dialog)
        => dialog.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
                 .Cast<AutomationElement>().Select(t => t.Current.Name).FirstOrDefault(n => n.Length > 0) ?? "";

    // MARK: - Éléments

    public static AutomationElement? ById(AutomationElement root, string automationId)
        => root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, automationId));

    public static AutomationElement? ByName(AutomationElement root, string name)
        => root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name));

    /// <summary>
    /// Élément d'un menu ou d'une liste déroulante ouverts : ils vivent dans
    /// des fenêtres à part, cherchées parmi toutes celles du processus.
    /// </summary>
    public AutomationElement InPopups(string automationIdOrName)
        => WaitFor(() => AutomationElement.RootElement
            .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
            .Cast<AutomationElement>()
            .Select(w => ById(w, automationIdOrName) ?? ByName(w, automationIdOrName))
            .FirstOrDefault(e => e is not null), automationIdOrName);

    public AutomationElement Get(AutomationElement root, string automationId)
        => WaitFor(() => ById(root, automationId), automationId);

    public AutomationElement GetByName(AutomationElement root, string name)
        => WaitFor(() => ByName(root, name), $"« {name} »");

    /// <summary>
    /// Bouton dont le libellé est porté par un enfant (puces de filtre, boutons
    /// à icône et texte) : le texte trouvé, on remonte au bouton.
    /// </summary>
    public AutomationElement ButtonWithText(AutomationElement root, string text)
    {
        var label = GetByName(root, text);
        var walker = TreeWalker.ControlViewWalker;
        for (var e = label; e is not null; e = walker.GetParent(e))
            if (e.Current.ControlType == ControlType.Button || e.Current.ControlType == ControlType.MenuItem) return e;
        return label;
    }

    // MARK: - Actions

    public static void Invoke(AutomationElement e)
    {
        if (e.TryGetCurrentPattern(InvokePattern.Pattern, out var p)) ((InvokePattern)p).Invoke();
        else if (e.TryGetCurrentPattern(TogglePattern.Pattern, out var t)) ((TogglePattern)t).Toggle();
        else if (e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var s)) ((SelectionItemPattern)s).Select();
        else throw new InvalidOperationException($"« {e.Current.Name} » ne se déclenche pas.");
        Thread.Sleep(300);
    }

    public static void Select(AutomationElement e)
    {
        ((SelectionItemPattern)e.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Thread.Sleep(150);
    }

    /// <summary>Ajoute un élément à la sélection d'une liste à sélection multiple.</summary>
    public static void AddToSelection(AutomationElement e)
    {
        ((SelectionItemPattern)e.GetCurrentPattern(SelectionItemPattern.Pattern)).AddToSelection();
        Thread.Sleep(150);
    }

    /// <summary>Choisit une entrée d'une liste déroulante par son libellé, liste refermée ensuite.</summary>
    public void ChooseInCombo(AutomationElement combo, string label)
    {
        Expand(combo);
        var item = WaitFor(() => combo.FindFirst(TreeScope.Descendants, ListItemNamed(label)), $"« {label} » dans la liste");
        Select(item);
        Collapse(combo);
        Thread.Sleep(300);
    }

    private static Condition ListItemNamed(string name) => new AndCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
        new PropertyCondition(AutomationElement.NameProperty, name));

    /// <summary>Entrée de menu ouverte (menu contextuel, sous-menu), par son libellé.</summary>
    public AutomationElement MenuItem(string name)
        => WaitFor(() => AutomationElement.RootElement
            .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
            .Cast<AutomationElement>()
            .Select(w => w.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem),
                new PropertyCondition(AutomationElement.NameProperty, name))))
            .FirstOrDefault(e => e is not null), $"menu « {name} »");

    /// <summary>Bouton dont l'info-bulle (HelpText) est ce texte : boutons à icône seule.</summary>
    public static AutomationElement? ButtonWithTip(AutomationElement root, string tip)
        => root.FindAll(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.HelpTextProperty, tip)))
            .Cast<AutomationElement>()
            .FirstOrDefault(b => !b.Current.IsOffscreen && b.Current.BoundingRectangle.Width > 0);

    public static void SetText(AutomationElement e, string text)
    {
        ((ValuePattern)e.GetCurrentPattern(ValuePattern.Pattern)).SetValue(text);
        Thread.Sleep(300);
    }

    public static void Expand(AutomationElement e)
    {
        ((ExpandCollapsePattern)e.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
        Thread.Sleep(400);
    }

    public static void Collapse(AutomationElement e)
    {
        if (e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var p)) ((ExpandCollapsePattern)p).Collapse();
        Thread.Sleep(200);
    }

    /// <summary>Processus de Mesh Control : seul destinataire autorisé des frappes clavier.</summary>
    public static int KeyboardTarget { get; set; }

    /// <summary>
    /// Saisie clavier réelle. Refusée si la fenêtre au premier plan n'est pas
    /// celle de Mesh Control : les frappes iraient dans une autre application
    /// (si quelqu'un a cliqué ailleurs entre-temps, par exemple).
    /// </summary>
    public static void Keys(string sendKeys, int pauseMs = 250)
    {
        if (KeyboardTarget != 0 && Native.ForegroundProcessId() != KeyboardTarget)
            throw new InvalidOperationException("frappe clavier annulée : Mesh Control n'est plus au premier plan");
        Forms.SendKeys.SendWait(sendKeys);
        Thread.Sleep(pauseMs);
    }

    /// <summary>Tape un texte caractère par caractère (accolades et signes spéciaux protégés).</summary>
    public static void Type(string text, int pauseMs = 250)
    {
        var escaped = string.Concat(text.Select(c => "+^%~(){}[]".Contains(c) ? "{" + c + "}" : c.ToString()));
        Keys(escaped, pauseMs);
    }

    /// <summary>
    /// Survole un élément par un vrai déplacement de souris : WPF n'allume ses
    /// états de survol (actions rapides, sous-menus) qu'à réception de
    /// WM_MOUSEMOVE, ce que SetCursorPos seul ne garantit pas.
    /// </summary>
    public static void Hover(AutomationElement e, int pauseMs = 500)
    {
        var r = e.Current.BoundingRectangle;
        HoverAt((int)(r.Left + r.Width / 2), (int)(r.Top + r.Height / 2), pauseMs);
    }

    public static void HoverAt(int x, int y, int pauseMs = 500)
    {
        Native.MoveMouse(x, y);
        Thread.Sleep(pauseMs);
    }

    public static void MouseAway()
    {
        Native.SetCursorPos(2, 2);
        Thread.Sleep(250);
    }

    /// <summary>
    /// Un clic n'est envoyé que s'il tombe sur une fenêtre de Mesh Control :
    /// jamais sur une autre application, ni sur le bureau.
    /// </summary>
    internal static void EnsureOwnWindowAt(int x, int y)
    {
        if (KeyboardTarget != 0 && Native.ProcessAt(x, y) != KeyboardTarget)
            throw new InvalidOperationException($"clic annulé : le point ({x}, {y}) n'appartient pas à Mesh Control");
    }

    /// <summary>
    /// Vrai clic gauche au centre de l'élément (pastilles, boutons à bascule),
    /// ou près de son bord gauche (<paramref name="leftPart"/> : une ligne de liste, sur son nom).
    /// </summary>
    public static void Click(AutomationElement e, int pauseMs = 400, bool leftPart = false)
    {
        var r = e.Current.BoundingRectangle;
        var (x, y) = ((int)(r.Left + (leftPart ? Math.Min(60, r.Width / 2) : r.Width / 2)), (int)(r.Top + r.Height / 2));
        EnsureOwnWindowAt(x, y);
        Native.Click(x, y);
        Thread.Sleep(pauseMs);
    }

    /// <summary>Vrai clic gauche, touche Maj maintenue (sélection d'une plage).</summary>
    public static void ShiftClick(AutomationElement e, int pauseMs = 400)
    {
        var r = e.Current.BoundingRectangle;
        var (x, y) = ((int)(r.Left + Math.Min(60, r.Width / 2)), (int)(r.Top + r.Height / 2));
        EnsureOwnWindowAt(x, y);
        Native.keybd_event(0x10, 0, 0, UIntPtr.Zero);   // VK_SHIFT enfoncée
        try { Native.Click(x, y); }
        finally { Native.keybd_event(0x10, 0, 2, UIntPtr.Zero); }
        Thread.Sleep(pauseMs);
    }

    /// <param name="atBottom">
    /// Clic au bas de l'élément : un menu qui s'ouvre sous la souris laisse alors
    /// l'élément visible (dossiers de la barre latérale).
    /// </param>
    public static void RightClick(AutomationElement e, bool atBottom = false)
    {
        var r = e.Current.BoundingRectangle;
        var (x, y) = ((int)(r.Left + Math.Min(60, r.Width / 2)), (int)(atBottom ? r.Bottom - 3 : r.Top + r.Height / 2));
        EnsureOwnWindowAt(x, y);
        Native.Click(x, y, right: true);
        Thread.Sleep(500);
    }

    public static void DoubleClick(AutomationElement e)
    {
        var r = e.Current.BoundingRectangle;
        var (x, y) = ((int)(r.Left + Math.Min(60, r.Width / 2)), (int)(r.Top + r.Height / 2));
        EnsureOwnWindowAt(x, y);
        Native.Click(x, y);
        Thread.Sleep(60);
        Native.Click(x, y);
        Thread.Sleep(600);
    }

    /// <summary>
    /// Glisser-déposer à la souris entre deux éléments de Mesh Control. Le
    /// bouton n'est relâché que si le point d'arrivée appartient à Mesh
    /// Control ; sinon le glisser est annulé (Échap) : rien ne peut être
    /// déposé dans une autre application.
    /// </summary>
    public static void DragTo(AutomationElement from, AutomationElement to)
    {
        var a = from.Current.BoundingRectangle;
        var b = to.Current.BoundingRectangle;
        var (x0, y0) = ((int)(a.Left + Math.Min(60, a.Width / 2)), (int)(a.Top + a.Height / 2));
        var (x1, y1) = ((int)(b.Left + b.Width / 2), (int)(b.Top + b.Height / 2));
        EnsureOwnWindowAt(x0, y0);
        EnsureOwnWindowAt(x1, y1);
        Native.MoveMouse(x0, y0);
        Thread.Sleep(150);
        Native.LeftDown();
        Thread.Sleep(150);
        try
        {
            const int steps = 24;
            for (var i = 1; i <= steps; i++)
            {
                Native.MoveMouse(x0 + (x1 - x0) * i / steps, y0 + (y1 - y0) * i / steps, 1);
                Thread.Sleep(40);
            }
            Thread.Sleep(400);
        }
        finally
        {
            if (Native.ProcessAt(x1, y1) != KeyboardTarget || Native.ForegroundProcessId() != KeyboardTarget)
            {
                Native.keybd_event(0x1B, 0, 0, UIntPtr.Zero);   // Échap : annule le glisser
                Native.keybd_event(0x1B, 0, 2, UIntPtr.Zero);
                Thread.Sleep(200);
                Native.LeftUp();
                throw new InvalidOperationException("glisser annulé : le point d'arrivée n'appartient pas à Mesh Control");
            }
            Native.LeftUp();
        }
        Thread.Sleep(600);
    }

    /// <summary>Place et dimensionne une fenêtre de Mesh Control (TransformPattern).</summary>
    public static void Place(AutomationElement window, double x, double y, double? width = null, double? height = null)
    {
        var t = (TransformPattern)window.GetCurrentPattern(TransformPattern.Pattern);
        if (width is { } w && height is { } h && t.Current.CanResize) t.Resize(w, h);
        if (t.Current.CanMove) t.Move(x, y);
        Thread.Sleep(400);
    }

    // MARK: - Zones

    /// <summary>
    /// Zone qui englobe ces éléments. Sert à encadrer un conteneur (Border,
    /// StackPanel) que WPF n'expose pas à UI Automation, à partir de son contenu.
    /// </summary>
    public static System.Windows.Rect Union(params AutomationElement[] elements)
    {
        var r = System.Windows.Rect.Empty;
        foreach (var e in elements)
        {
            var b = e.Current.BoundingRectangle;
            if (!b.IsEmpty && b.Width > 0) r.Union(b);
        }
        return r;
    }

    /// <summary>Agrandit une zone de marges différentes de chaque côté.</summary>
    public static System.Windows.Rect Grow(System.Windows.Rect r, double left, double top, double right, double bottom)
        => new(r.Left - left, r.Top - top, r.Width + left + right, r.Height + top + bottom);

    // MARK: - Défilement

    /// <summary>
    /// Fait défiler un ScrollViewer (ScrollPattern) pour amener un élément en
    /// haut de la zone visible, à <paramref name="topMargin"/> pixels du bord.
    /// Sans SetFocus : le focus laisserait un cadre pointillé sur la capture.
    /// </summary>
    public static void ScrollToTop(AutomationElement viewer, AutomationElement target, double topMargin = 12)
    {
        var scroll = (ScrollPattern)viewer.GetCurrentPattern(ScrollPattern.Pattern);
        if (!scroll.Current.VerticallyScrollable) return;
        // Quelques passes : la position se calcule d'après la taille visible,
        // qu'on ne connaît qu'à peu près (marges intérieures du ScrollViewer).
        for (var pass = 0; pass < 4; pass++)
        {
            var view = viewer.Current.BoundingRectangle;
            var viewSize = scroll.Current.VerticalViewSize;          // % du contenu visible
            var extent = view.Height * 100 / viewSize;
            var scrollable = extent - view.Height;
            var delta = target.Current.BoundingRectangle.Top - view.Top - topMargin;
            if (Math.Abs(delta) < 3) break;
            var current = scroll.Current.VerticalScrollPercent;
            var percent = Math.Clamp(current + delta / scrollable * 100, 0, 100);
            if (Math.Abs(percent - current) < 0.01) break;
            scroll.SetScrollPercent(ScrollPattern.NoScroll, percent);
            Thread.Sleep(350);
        }
        Thread.Sleep(150);
    }

    public static void ScrollToEnd(AutomationElement viewer)
    {
        var scroll = (ScrollPattern)viewer.GetCurrentPattern(ScrollPattern.Pattern);
        if (scroll.Current.VerticallyScrollable) scroll.SetScrollPercent(ScrollPattern.NoScroll, 100);
        Thread.Sleep(400);
    }

    /// <summary>Premier ancêtre de l'élément qui sait défiler verticalement.</summary>
    public static AutomationElement ScrollParent(AutomationElement e)
    {
        for (var p = TreeWalker.ControlViewWalker.GetParent(e); p is not null; p = TreeWalker.ControlViewWalker.GetParent(p))
            if (p.TryGetCurrentPattern(ScrollPattern.Pattern, out var s) && ((ScrollPattern)s).Current.VerticallyScrollable)
                return p;
        throw new InvalidOperationException($"Pas de zone défilante autour de « {e.Current.AutomationId} ».");
    }

    public static bool IsOn(AutomationElement e)
        => e.TryGetCurrentPattern(TogglePattern.Pattern, out var p) && ((TogglePattern)p).Current.ToggleState == ToggleState.On;

    /// <summary>Coche ou décoche une case (TogglePattern), sans clic ni clavier.</summary>
    public static void SetToggle(AutomationElement e, bool on)
    {
        if (IsOn(e) != on) ((TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
        Thread.Sleep(200);
    }

    // MARK: - Attentes

    public static T WaitFor<T>(Func<T?> probe, string what, int timeoutMs = 15000) where T : class
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (true)
        {
            try
            {
                if (probe() is { } found) return found;
            }
            catch (ElementNotAvailableException) { }
            if (Environment.TickCount64 > deadline) throw new TimeoutException($"Introuvable : {what}.");
            Thread.Sleep(200);
        }
    }

    public static void WaitUntil(Func<bool> condition, string what, int timeoutMs = 15000)
        => WaitFor(() => condition() ? "" : null, what, timeoutMs);
}
