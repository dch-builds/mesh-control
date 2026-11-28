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
            .FirstOrDefault(w => title(w.Current.Name));

    public AutomationElement MainWindow => WaitFor(() => FindWindow(t => t == MainTitle), "fenêtre principale");

    /// <summary>Fenêtre des sessions (bureau, terminal, fichiers) : titre « … — Mesh Control ».</summary>
    public AutomationElement SessionWindow(string titleContains)
        => WaitFor(() => FindWindow(t => t != MainTitle && t.Contains(titleContains, StringComparison.OrdinalIgnoreCase)),
                   $"fenêtre « {titleContains} »");

    public static IntPtr Handle(AutomationElement window) => new(window.Current.NativeWindowHandle);

    /// <summary>Fenêtres titrées du processus, par handle (pour repérer celle qui va s'ouvrir).</summary>
    public HashSet<int> WindowHandles()
        => AutomationElement.RootElement
            .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
            .Cast<AutomationElement>()
            .Select(w => w.Current.NativeWindowHandle)
            .ToHashSet();

    /// <summary>
    /// Fenêtre apparue depuis <paramref name="before"/>, quel que soit son titre :
    /// une session dans sa propre fenêtre ne porte pas toujours le nom de la machine.
    /// </summary>
    public AutomationElement NewWindow(HashSet<int> before, string what)
        => WaitFor(() => AutomationElement.RootElement
            .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
            .Cast<AutomationElement>()
            .FirstOrDefault(w => !before.Contains(w.Current.NativeWindowHandle) && w.Current.Name.Length > 0), what);

    public void Front(AutomationElement window)
    {
        Native.BringToFront(Handle(window));
        Thread.Sleep(250);
    }

    /// <summary>Ferme toutes les fenêtres sauf la principale (sessions, outils).</summary>
    public void CloseOtherWindows()
    {
        foreach (var w in AutomationElement.RootElement
                     .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, ProcessId))
                     .Cast<AutomationElement>()
                     .Where(w => w.Current.Name != MainTitle))
        {
            try { ((WindowPattern)w.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch { }
        }
        // Attendre la fermeture effective : une session ouverte pendant ce
        // temps rejoindrait la fenêtre d'onglets qui disparaît.
        WaitUntil(() => Native.VisibleWindowsOf(ProcessId).All(h => Native.TitleOf(h) is "" or MainTitle),
                  "fermeture des fenêtres", 8000);
        Thread.Sleep(400);
    }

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

    /// <summary>Survole un élément (états de survol) ou éloigne la souris de la fenêtre.</summary>
    public static void Hover(AutomationElement e)
    {
        var r = e.Current.BoundingRectangle;
        Native.SetCursorPos((int)(r.Left + r.Width / 2), (int)(r.Top + r.Height / 2));
        Thread.Sleep(400);
    }

    public static void MouseAway()
    {
        Native.SetCursorPos(2, 2);
        Thread.Sleep(250);
    }

    public static void RightClick(AutomationElement e)
    {
        var r = e.Current.BoundingRectangle;
        Native.Click((int)(r.Left + Math.Min(60, r.Width / 2)), (int)(r.Top + r.Height / 2), right: true);
        Thread.Sleep(500);
    }

    public static void DoubleClick(AutomationElement e)
    {
        var r = e.Current.BoundingRectangle;
        var (x, y) = ((int)(r.Left + Math.Min(60, r.Width / 2)), (int)(r.Top + r.Height / 2));
        Native.Click(x, y);
        Thread.Sleep(60);
        Native.Click(x, y);
        Thread.Sleep(600);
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
