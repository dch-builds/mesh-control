using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Palette de recherche rapide, ouverte par le raccourci global. On tape un nom
/// de machine, Entrée ouvre le bureau à distance — sans quitter l'application en
/// cours d'utilisation.
///
/// Deux étapes : choix de la machine, puis choix de l'action (les mêmes que le
/// clic droit dans la liste principale). Entrée sur une machine ouvre
/// directement le bureau à distance, le cas courant ; Tab ou → déroule les
/// autres actions.
///
/// Plusieurs machines peuvent être cochées (Maj+↑↓, Ctrl+clic, Maj+clic,
/// Ctrl+Espace), y compris d'une recherche à l'autre : Entrée ouvre alors un
/// bureau par machine, Tab propose les actions groupées, comme la barre de
/// sélection de la fenêtre principale.
/// </summary>
public partial class QuickSearchWindow : Window
{
    private readonly List<DeviceRow> _rows;

    /// <summary>Dernières machines utilisées, la plus récente d'abord.</summary>
    private readonly List<DeviceRow> _recent;
    private readonly Action<MeshNode, DeviceAction> _onAction;
    private readonly Action<IReadOnlyList<MeshNode>, DeviceAction> _onManyAction;
    private readonly Func<MeshNode, DeviceAction, bool> _isAvailable;
    private readonly Func<MeshNode, bool> _isFavorite;

    /// <summary>Machine choisie ; non nul quand la palette affiche ses actions.</summary>
    private MeshNode? _target;

    /// <summary>Machines cochées, dans l'ordre où elles l'ont été.</summary>
    private readonly List<MeshNode> _picked = new();

    /// <summary>Vrai quand la palette affiche les actions des machines cochées.</summary>
    private bool _targetsPicked;

    private bool InActionStep => _target is not null || _targetsPicked;

    /// <summary>
    /// Empêche une double fermeture : Close() retire le focus, ce qui relance
    /// Deactivated → Close() sur une fenêtre déjà en cours de fermeture (ce que
    /// WPF rejette par une InvalidOperationException).
    /// </summary>
    private bool _closing;

    public QuickSearchWindow(IEnumerable<DeviceRow> rows,
                             Action<MeshNode, DeviceAction> onAction,
                             Action<IReadOnlyList<MeshNode>, DeviceAction> onManyAction,
                             Func<MeshNode, DeviceAction, bool> isAvailable,
                             Func<MeshNode, bool> isFavorite,
                             IEnumerable<string>? recentNodeIds = null)
    {
        InitializeComponent();
        _rows = rows.ToList();

        // Copies marquées « Récente » : la ligne d'origine reste telle quelle
        // dans le reste de la liste et dans la fenêtre principale.
        var byId = _rows.GroupBy(r => r.Node.Id).ToDictionary(g => g.Key, g => g.First());
        _recent = (recentNodeIds ?? [])
            .Distinct()
            .Select(id => byId.GetValueOrDefault(id))
            .OfType<DeviceRow>()
            .Select(r => new DeviceRow(r.Node, r.RealGroupName, r.IsFavorite) { IsRecent = true })
            .ToList();
        _onAction = onAction;
        _onManyAction = onManyAction;
        _isAvailable = isAvailable;
        _isFavorite = isFavorite;

        // Les dernières connexions d'abord, puis les machines joignables : ce
        // sont celles auxquelles on veut se connecter dans l'immédiat.
        UpdateResults("");

        // La palette est ouverte alors qu'une AUTRE application a le focus :
        // Windows bride l'activation dans ce cas, il faut donc forcer la mise au
        // premier plan puis donner explicitement le focus au champ de saisie.
        Loaded += (_, _) =>
        {
            Activate();
            Focus();
            QueryBox.Focus();
            Keyboard.Focus(QueryBox);
        };

        // Se referme dès qu'on clique ailleurs : comportement attendu d'une palette.
        Deactivated += (_, _) => DismissSafely();

        // Les lignes sont celles de la fenêtre principale : on n'y laisse pas
        // de coche une fois la palette fermée.
        Closed += (_, _) =>
        {
            foreach (var row in _rows.Concat(_recent)) row.IsPicked = false;
        };
    }

    /// <summary>
    /// Toute fermeture marque la palette, d'où qu'elle vienne : raccourci
    /// pressé une seconde fois (la fenêtre principale appelle Close), Alt+F4,
    /// fin de session Windows. Sans cela, la perte de focus qui accompagne la
    /// fermeture rappelait Close() en pleine fermeture, et WPF levait une
    /// InvalidOperationException — l'erreur la plus fréquente du journal.
    /// </summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        _closing = true;
        base.OnClosing(e);
    }

    /// <summary>Ferme la palette une seule fois, sans risque de réentrance.</summary>
    private void DismissSafely()
    {
        if (_closing) return;
        _closing = true;
        Close();
    }

    private void QueryBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        Placeholder.Visibility = string.IsNullOrEmpty(QueryBox.Text)
            ? Visibility.Visible : Visibility.Collapsed;

        if (!InActionStep) UpdateResults(QueryBox.Text);
        else UpdateActions(QueryBox.Text);
    }

    // MARK: - Étape 1 : choix de la machine

    private void UpdateResults(string query)
    {
        query = query.Trim();

        IEnumerable<DeviceRow> matches;
        if (!string.IsNullOrEmpty(query))
        {
            matches = _rows
                .Where(r => TextMatch.Contains(r.Name, query)
                            || TextMatch.Contains(r.GroupName, query))
                // Les correspondances en début de nom passent devant.
                .OrderByDescending(r => r.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(r => r.IsOnline)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase);
        }
        else
        {
            // Sans saisie : les dernières connexions en tête, dans l'ordre
            // d'utilisation, puis les autres machines sans doublon.
            var recentIds = _recent.Select(r => r.Node.Id).ToHashSet();
            matches = _recent.Concat(
                _rows.Where(r => !recentIds.Contains(r.Node.Id))
                     .OrderByDescending(r => r.IsOnline)
                     .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase));
        }

        var list = matches.Take(50).ToList();   // au-delà, affiner la recherche est plus rapide
        ResultList.ItemsSource = list;
        if (list.Count > 0) ResultList.SelectedIndex = 0;
        UpdateDeviceHint();
    }

    /// <summary>Aide en pied à l'étape des machines : nombre de résultats ou machines cochées.</summary>
    private void UpdateDeviceHint()
    {
        if (InActionStep) return;
        var count = ResultList.Items.Count;
        var query = QueryBox.Text.Trim();
        HintText.Text = count switch
        {
            _ when _picked.Count > 0 => string.Format(Strings.QuickSearch_HintPicked, PickedLabel),
            0 => Strings.QuickSearch_NoDevice,
            1 => string.Format(Strings.QuickSearch_HintOne, Strings.QuickSearch_WebShortcut),
            _ when string.IsNullOrEmpty(query) && _recent.Count > 0
                => string.Format(Strings.QuickSearch_HintRecent, Strings.QuickSearch_MultiShortcut),
            _ => string.Format(Strings.QuickSearch_HintMany, count, Strings.QuickSearch_WebShortcut,
                               Strings.QuickSearch_MultiShortcut),
        };
    }

    // MARK: - Sélection multiple

    private string PickedLabel => _picked.Count == 1
        ? Strings.QuickSearch_Picked_One
        : string.Format(Strings.QuickSearch_Picked_Other, _picked.Count);

    private bool IsPicked(MeshNode node) => _picked.Any(n => n.Id == node.Id);

    /// <summary>
    /// Coche ou décoche une machine. Une machine peut figurer deux fois dans la
    /// liste (parmi les récentes et à sa place) : les deux lignes suivent.
    /// </summary>
    private void SetPicked(MeshNode node, bool picked)
    {
        var index = _picked.FindIndex(n => n.Id == node.Id);
        if (picked && index < 0) _picked.Add(node);
        else if (!picked && index >= 0) _picked.RemoveAt(index);
        else return;

        foreach (var row in _rows.Concat(_recent).Where(r => r.Node.Id == node.Id))
            row.IsPicked = picked;
        UpdateDeviceHint();
    }

    private void TogglePicked(MeshNode node) => SetPicked(node, !IsPicked(node));

    private void ClearPicked()
    {
        foreach (var node in _picked.ToList()) SetPicked(node, false);
    }

    /// <summary>
    /// Maj+↑↓ : coche la ligne en surbrillance et la suivante, comme on étend
    /// une sélection dans une liste.
    /// </summary>
    private void ExtendPicked(int delta)
    {
        if (ResultList.SelectedItem is not DeviceRow current) return;
        SetPicked(current.Node, true);
        MoveSelection(delta);
        if (ResultList.SelectedItem is DeviceRow next) SetPicked(next.Node, true);
    }

    /// <summary>
    /// Ctrl+clic coche ou décoche la ligne, Maj+clic coche toutes les lignes
    /// depuis celle en surbrillance. Le clic est consommé : le champ de saisie
    /// garde le focus, et la frappe continue.
    /// </summary>
    private void ResultList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (InActionStep) return;
        var modifiers = Keyboard.Modifiers;
        bool toggle = modifiers.HasFlag(ModifierKeys.Control);
        bool range = modifiers.HasFlag(ModifierKeys.Shift);
        if (!toggle && !range) return;

        if (ItemsControl.ContainerFromElement(ResultList, (DependencyObject)e.OriginalSource) is not ListBoxItem item
            || item.DataContext is not DeviceRow clicked)
            return;

        if (range && ResultList.SelectedIndex >= 0)
        {
            var from = ResultList.SelectedIndex;
            var to = ResultList.Items.IndexOf(clicked);
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
                if (ResultList.Items[i] is DeviceRow row) SetPicked(row.Node, true);
        }
        else TogglePicked(clicked.Node);

        ResultList.SelectedItem = clicked;
        e.Handled = true;
    }

    // MARK: - Étape 2 : choix de l'action

    /// <summary>
    /// Bascule vers la liste des actions applicables à la machine sélectionnée.
    /// </summary>
    private void ShowActionsFor(MeshNode node)
    {
        _target = node;
        _targetsPicked = false;
        EnterActionStep(node.Name);
    }

    /// <summary>Bascule vers les actions groupées des machines cochées.</summary>
    private void ShowActionsForPicked()
    {
        _target = null;
        _targetsPicked = true;
        EnterActionStep(PickedLabel);
    }

    private void EnterActionStep(string label)
    {
        ContextLabel.Text = label;
        ContextPanel.Visibility = Visibility.Visible;
        Placeholder.Text = Strings.QuickSearch_ActionPlaceholder;

        QueryBox.Clear();               // déclenche UpdateActions("") via TextChanged
        Placeholder.Visibility = Visibility.Visible;
        UpdateActions("");
    }

    /// <summary>Revient à la liste des machines (les coches restent).</summary>
    private void BackToDevices()
    {
        _target = null;
        _targetsPicked = false;
        ContextPanel.Visibility = Visibility.Collapsed;
        Placeholder.Text = Strings.QuickSearch_DevicePlaceholder;

        QueryBox.Clear();
        Placeholder.Visibility = Visibility.Visible;
        UpdateResults("");
    }

    private void UpdateActions(string query)
    {
        query = query.Trim();

        IEnumerable<ActionRow> items;
        string subject;
        if (_targetsPicked)
        {
            // Seules les actions qui ont un sens sur plusieurs machines, comme
            // dans la barre de sélection de la fenêtre principale.
            var nodes = _picked.ToList();
            items = DeviceActionInfo.All
                .Where(info => info.AppliesToMany)
                .Select(info => ActionRow.ForMany(info, EligibleCount(nodes, info.Action),
                                                   nodes.Any(n => !_isFavorite(n))));
            subject = PickedLabel;
        }
        else if (_target is { } node)
        {
            items = DeviceActionInfo.All
                .Select(info => new ActionRow(info, node, _isAvailable(node, info.Action), _isFavorite(node)));
            subject = node.Name;
        }
        else return;

        if (!string.IsNullOrEmpty(query))
        {
            items = items
                .Where(a => TextMatch.Contains(a.Label, query)
                            || Normalize(a.Info.Keywords).Contains(Normalize(query)))
                .OrderByDescending(a => a.Label.StartsWith(query, StringComparison.OrdinalIgnoreCase));
        }

        // Les actions indisponibles restent visibles, en grisé : mieux vaut voir
        // pourquoi une action manque que de la chercher dans une liste tronquée.
        var list = items.ToList();
        ResultList.ItemsSource = list;

        var first = list.FindIndex(a => a.IsAvailable);
        ResultList.SelectedIndex = first >= 0 ? first : (list.Count > 0 ? 0 : -1);

        HintText.Text = list.Count == 0
            ? Strings.QuickSearch_NoAction
            : string.Format(Strings.QuickSearch_ActionHint, subject);
    }

    /// <summary>
    /// Machines cochées sur lesquelles l'action portera : le réveil vise les
    /// machines hors ligne, les autres actions celles qui peuvent la recevoir.
    /// </summary>
    private int EligibleCount(IReadOnlyList<MeshNode> nodes, DeviceAction action)
        => action == DeviceAction.Wake
            ? nodes.Count(n => !n.IsOnline)
            : nodes.Count(n => _isAvailable(n, action));

    /// <summary>
    /// Comparaison insensible aux accents : « systeme » doit trouver « système ».
    /// </summary>
    private static string Normalize(string text)
    {
        var decomposed = text.Normalize(System.Text.NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
                builder.Append(char.ToLowerInvariant(c));
        }
        return builder.ToString();
    }

    // MARK: - Clavier

    /// <summary>
    /// Machine visée par les raccourcis directs : celle en surbrillance tant
    /// qu'on choisit la machine, celle dont on parcourt les actions ensuite.
    /// </summary>
    private MeshNode? HighlightedNode
        => _target ?? (ResultList.SelectedItem as DeviceRow)?.Node;

    private void QueryBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var modifiers = Keyboard.Modifiers;

        // Ctrl+Maj+W ouvre la page web MeshCentral de la machine en surbrillance
        // sans passer par la liste des actions : ce détour était ce qui coûtait
        // le plus de frappes. Même combinaison que dans le bureau à distance,
        // pour n'avoir qu'un seul geste à retenir dans toute l'application.
        if (e.Key == Key.W
            && modifiers.HasFlag(ModifierKeys.Control)
            && modifiers.HasFlag(ModifierKeys.Shift))
        {
            if (HighlightedNode is { } node) Run(node, DeviceAction.WebPage);
            e.Handled = true;
            return;
        }

        // Ctrl+Espace coche ou décoche la machine en surbrillance.
        if (e.Key == Key.Space && modifiers == ModifierKeys.Control)
        {
            if (!InActionStep && ResultList.SelectedItem is DeviceRow row) TogglePicked(row.Node);
            e.Handled = true;
            return;
        }

        bool extend = modifiers == ModifierKeys.Shift && !InActionStep;

        switch (e.Key)
        {
            case Key.Escape:
                // Dans les actions, Échap revient d'abord aux machines ; parmi
                // les machines, il vide d'abord la sélection.
                if (InActionStep) BackToDevices();
                else if (_picked.Count > 0) ClearPicked();
                else DismissSafely();
                e.Handled = true;
                break;

            case Key.Down:
                if (extend) ExtendPicked(+1);
                else MoveSelection(+1);
                e.Handled = true;
                break;

            case Key.Up:
                if (extend) ExtendPicked(-1);
                else MoveSelection(-1);
                e.Handled = true;
                break;

            case Key.Tab:
            case Key.Right:
                // → ne bascule que depuis la fin du texte, pour ne pas gêner le
                // déplacement normal du curseur dans la saisie.
                if (!InActionStep
                    && (e.Key == Key.Tab || QueryBox.CaretIndex == QueryBox.Text.Length))
                {
                    // Une seule machine cochée : toutes ses actions, comme sans coche.
                    if (_picked.Count == 1) ShowActionsFor(_picked[0]);
                    else if (_picked.Count > 1) ShowActionsForPicked();
                    else if (ResultList.SelectedItem is DeviceRow row) ShowActionsFor(row.Node);
                    e.Handled = true;
                }
                break;

            case Key.Left:
                if (InActionStep && QueryBox.CaretIndex == 0)
                {
                    BackToDevices();
                    e.Handled = true;
                }
                break;

            case Key.Enter:
                Activate(ResultList.SelectedItem);
                e.Handled = true;
                break;
        }
    }

    private void MoveSelection(int delta)
    {
        if (ResultList.Items.Count == 0) return;
        int index = ResultList.SelectedIndex + delta;
        index = Math.Clamp(index, 0, ResultList.Items.Count - 1);
        ResultList.SelectedIndex = index;
        ResultList.ScrollIntoView(ResultList.SelectedItem);
    }

    private void ResultList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        => Activate(ResultList.SelectedItem);

    /// <summary>
    /// Valide l'élément sélectionné : une machine ouvre son bureau à distance
    /// (celui de chaque machine cochée, s'il y en a), une action l'exécute sur
    /// la machine choisie ou sur les machines cochées.
    /// </summary>
    private void Activate(object? selection)
    {
        switch (selection)
        {
            case DeviceRow when _picked.Count > 0:
                RunMany(DeviceAction.Desktop);
                break;

            case DeviceRow row:
                Run(row.Node, DeviceAction.Desktop);
                break;

            case ActionRow action when _targetsPicked:
                if (!action.IsAvailable) return;
                RunMany(action.Info.Action);
                break;

            case ActionRow action when _target is { } node:
                if (!action.IsAvailable) return;    // entrée grisée : sans effet
                Run(node, action.Info.Action);
                break;
        }
    }

    private void Run(MeshNode node, DeviceAction action)
    {
        // On ferme d'abord : la fenêtre de session prend le relais et reçoit le
        // focus proprement.
        DismissSafely();
        _onAction(node, action);
    }

    /// <summary>Exécute l'action sur les machines cochées.</summary>
    private void RunMany(DeviceAction action)
    {
        var nodes = _picked.ToList();
        if (nodes.Count == 1)
        {
            Run(nodes[0], action);
            return;
        }
        DismissSafely();
        _onManyAction(nodes, action);
    }
}

/// <summary>Une action telle qu'affichée dans la palette.</summary>
public sealed class ActionRow
{
    public DeviceActionInfo Info { get; }
    public bool IsAvailable { get; }

    public ActionRow(DeviceActionInfo info, MeshNode node, bool available, bool isFavorite)
        : this(info,
               info.Action == DeviceAction.ToggleFavorite
                   ? (isFavorite ? Strings.QuickSearch_RemoveFavorite : Strings.QuickSearch_AddFavorite)
                   : info.Label,
               available,
               available ? info.Detail : UnavailableReason(node))
    {
    }

    private ActionRow(DeviceActionInfo info, string label, bool available, string detail)
    {
        Info = info;
        IsAvailable = available;
        Label = label;
        Detail = detail;
    }

    /// <summary>
    /// Action sur plusieurs machines : la légende dit sur combien elle portera.
    /// Les favoris s'ajoutent si l'une d'elles n'en est pas, comme dans la
    /// fenêtre principale.
    /// </summary>
    public static ActionRow ForMany(DeviceActionInfo info, int eligible, bool anyNotFavorite)
    {
        var label = info.Action == DeviceAction.ToggleFavorite
            ? (anyNotFavorite ? Strings.QuickSearch_AddFavorite : Strings.QuickSearch_RemoveFavorite)
            : info.Label;
        var machines = eligible == 1
            ? Strings.Device_Machines_One
            : string.Format(Strings.Device_Machines_Other, eligible);
        return new ActionRow(info, label, eligible > 0,
            eligible > 0 ? string.Format(Strings.QuickSearch_ManyDetail, machines) : Strings.QuickSearch_NoneEligible);
    }

    public string Label { get; }
    public string Detail { get; }
    public string Glyph => Info.Glyph;

    /// <summary>Opacité de la ligne : les actions impossibles sont estompées.</summary>
    public double RowOpacity => IsAvailable ? 1.0 : 0.4;

    private static string UnavailableReason(MeshNode node)
    {
        if (!node.IsOnline) return Strings.QuickSearch_MachineOffline;
        if (!node.HasAgent) return Strings.QuickSearch_NoAgent;
        return Strings.QuickSearch_Unavailable;
    }
}
