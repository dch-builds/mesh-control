using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Fenêtre unique regroupant les sessions en onglets.
///
/// Principe : chaque session reste une fenêtre à part entière (avec toute sa
/// logique), mais son contenu visuel est détaché et placé dans un onglet. La
/// fenêtre d'origine n'est jamais affichée ; elle sert de porteuse pour la
/// session et ses gestionnaires d'événements. Cela évite de dupliquer le code
/// des bureaux, terminaux et navigateurs de fichiers.
/// </summary>
public partial class SessionsWindow : ChromeWindow
{
    /// <summary>Instance unique : toutes les sessions se regroupent ici.</summary>
    private static SessionsWindow? _instance;

    /// <summary>Fenêtre porteuse associée à chaque onglet, pour la fermer proprement.</summary>
    private readonly Dictionary<TabItem, Window> _hosts = new();

    private SessionsWindow()
    {
        InitializeComponent();

        // Navigation entre sessions : voir SessionsWindow_PreviewKeyDown.
        PreviewKeyDown += SessionsWindow_PreviewKeyDown;
        // Sur la fenêtre et non sur Tabs : avec plusieurs sessions, le bandeau
        // d'onglets vit dans la barre de titre, hors du TabControl.
        PreviewMouseDown += Tabs_PreviewMouseDown;

        Closed += (_, _) =>
        {
            // Fermer les sessions sous-jacentes, sinon elles resteraient actives
            // sans interface pour les piloter.
            foreach (var host in _hosts.Values.ToList())
            {
                try { host.Close(); } catch { /* déjà fermée */ }
            }
            _hosts.Clear();
            _instance = null;
        };
    }

    /// <summary>
    /// Ajoute une session dans un onglet. La fenêtre passée n'est jamais
    /// affichée : seul son contenu est repris.
    /// </summary>
    /// <param name="select">
    /// Faux pour l'ouvrir en arrière-plan, sans quitter la session affichée :
    /// c'est le cas des sessions ouvertes en série depuis une sélection, dont
    /// seule la première vient au premier plan.
    /// </param>
    public static void AddSession(Window sessionWindow, string title, string glyph, bool select = true)
    {
        _instance ??= new SessionsWindow();
        var sessions = _instance;

        // Détacher le contenu visuel de sa fenêtre d'origine : un élément WPF ne
        // peut avoir qu'un seul parent.
        var content = sessionWindow.Content as UIElement;
        sessionWindow.Content = null;

        var tab = new TabItem
        {
            Header = title,
            Content = content,
            Tag = glyph,     // affiché devant le titre par le modèle d'onglet
            ContextMenu = new ContextMenu(),
        };
        SetTabTip(tab, string.Format(Strings.Sessions_TabTip, title));
        tab.ContextMenuOpening += sessions.Tab_ContextMenuOpening;

        sessions._hosts[tab] = sessionWindow;
        sessions._gridChanging = true;
        try { sessions.Tabs.Items.Add(tab); }
        finally { sessions._gridChanging = false; }

        if (sessions._gridMode && sessionWindow is Desktop.DesktopWindow desktop)
        {
            // Vue grille affichée : un nouveau bureau y prend sa place.
            sessions.AddTile(tab, desktop);
            sessions.KeepGridSelection();
            sessions.UpdateMosaicLayout();
        }
        else if (select || sessions.Tabs.SelectedItem is null && !sessions._gridMode)
        {
            if (sessions._gridMode) sessions.ExitGrid(tab);
            else sessions.Tabs.SelectedItem = tab;
        }

        // Quand la session se termine d'elle-même (connexion perdue, fermeture
        // demandée par le code), l'onglet doit disparaître aussi.
        sessionWindow.Closed += (_, _) => _instance?.RemoveTab(tab);

        sessions.Show();
        if (select)
        {
            sessions.Activate();
            // Rendre le focus au contenu : sans cela, les frappes clavier de la
            // session n'arriveraient pas.
            if (!sessions._gridMode) sessions.FocusCurrentContent();
        }
        sessions.UpdateTitle();

        // La fenêtre porteuse n'étant jamais affichée, son événement Loaded ne
        // se déclenche pas : c'est à nous de lancer la session.
        if (sessionWindow is ISessionWindow session)
        {
            _ = sessions.Dispatcher.BeginInvoke(async () =>
            {
                try { await session.StartSessionAsync(); }
                catch (Exception ex)
                {
                    Log.Error($"Démarrage de la session « {title} » impossible", ex, "Sessions");
                }
            });
        }
    }

    /// <summary>
    /// Ramène au premier plan une session déjà ouverte dans un onglet. Faux si
    /// elle n'est pas logée ici (fenêtre autonome, ou déjà fermée).
    /// </summary>
    public static bool Activate(Window sessionWindow)
    {
        if (_instance is not { } sessions) return false;
        var tab = sessions._hosts.FirstOrDefault(pair => ReferenceEquals(pair.Value, sessionWindow)).Key;
        if (tab is null) return false;

        if (sessions.WindowState == WindowState.Minimized) sessions.WindowState = WindowState.Normal;
        // Bureau visible dans la grille : il est déjà sous les yeux.
        if (!(sessions._gridMode && sessions._tiles.Any(t => t.Tab == tab)))
        {
            if (sessions._gridMode) sessions.ExitGrid(tab);
            else sessions.Tabs.SelectedItem = tab;
        }
        sessions.Activate();
        return true;
    }

    // MARK: - Navigation entre onglets

    /// <summary>
    /// Raccourcis de la fenêtre à onglets : Ctrl+Tab et Ctrl+Maj+Tab pour passer
    /// d'une session à l'autre, Ctrl+1 à Ctrl+9 pour aller directement à l'une
    /// d'elles, Ctrl+F4 pour fermer la session affichée.
    ///
    /// Traités ici plutôt que dans les sessions : les événements « Preview »
    /// descendent de la fenêtre vers son contenu, ce qui nous laisse la priorité
    /// sur le bureau à distance. Sans cela, Ctrl+Tab partirait vers la machine
    /// distante au lieu de changer d'onglet.
    ///
    /// Rien n'est capté tant qu'une seule session est ouverte : la frappe garde
    /// alors tout son sens côté distant (Ctrl+Tab dans un navigateur, Ctrl+F4
    /// pour fermer un document), et il n'y a de toute façon aucun voisin où aller.
    /// </summary>
    private void SessionsWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Tabs.Items.Count < 2) return;
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;

        switch (e.Key)
        {
            case Key.Tab:
                MoveSelection(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : +1);
                break;

            case Key.F4:
                if (Tabs.SelectedItem is TabItem current)
                {
                    ReleaseRemoteKeyboard();
                    CloseTabOrSelection(current);
                }
                break;

            case >= Key.D1 and <= Key.D9:
                SelectByPosition(e.Key - Key.D1);
                break;

            case Key.G when Keyboard.Modifiers.HasFlag(ModifierKeys.Shift):
                if (!CanShowGrid && !_gridMode) return;   // pas de grille : la frappe va au bureau
                ToggleGrid();
                break;

            default:
                return;   // touche qui ne nous concerne pas : elle suit son chemin
        }

        e.Handled = true;
    }

    /// <summary>
    /// Va à l'onglet suivant ou précédent, en bouclant : la navigation ne doit
    /// pas buter sur le bout de la rangée.
    /// </summary>
    private void MoveSelection(int delta)
    {
        var count = Tabs.Items.Count;
        if (count == 0) return;

        var index = Tabs.SelectedIndex + delta;
        SelectTab((index % count + count) % count);
    }

    /// <summary>
    /// Sélectionne l'onglet à cette position. Ctrl+9 va au dernier, comme dans
    /// les navigateurs, plutôt que de ne rien faire tant qu'il y a moins de neuf
    /// sessions ouvertes.
    /// </summary>
    private void SelectByPosition(int index)
    {
        var target = index >= 8 ? Tabs.Items.Count - 1 : index;
        if (target < 0 || target >= Tabs.Items.Count) return;
        SelectTab(target);
    }

    private void SelectTab(int index)
    {
        // La session que l'on quitte a reçu « Ctrl enfoncé » avant que l'on
        // intercepte la frappe : sans ce nettoyage, son clavier distant resterait
        // bloqué en Ctrl jusqu'au prochain retour sur l'onglet.
        ReleaseRemoteKeyboard();
        Tabs.SelectedIndex = index;   // le changement redonne le focus au contenu
    }

    /// <summary>Relâche les touches maintenues sur la machine de la session affichée.</summary>
    private void ReleaseRemoteKeyboard()
    {
        foreach (var tile in _tiles.Where(t => t.HasControl)) tile.Desktop.ReleaseKeyboard();
        if (Tabs.SelectedItem is TabItem tab
            && _hosts.TryGetValue(tab, out var host)
            && host is ISessionWindow session)
        {
            session.ReleaseKeyboard();
        }
    }

    /// <summary>
    /// Clic du milieu sur un onglet : il se ferme, comme dans un navigateur. Un
    /// clic du milieu dans le contenu d'une session n'est pas concerné — celui-ci
    /// n'appartient pas à un onglet, et la frappe continue vers la machine.
    /// </summary>
    private void Tabs_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        if (FindParent<TabItem>(source) is not { } tab) return;

        switch (e.ChangedButton)
        {
            case MouseButton.Middle:
                e.Handled = true;
                CloseTabOrSelection(tab);
                break;

            case MouseButton.Left:
                // Le bouton de fermeture garde son propre rôle, touches enfoncées ou non.
                if (FindParent<Button>(source) is not null) return;
                var modifiers = Keyboard.Modifiers;
                if (modifiers.HasFlag(ModifierKeys.Shift)) MarkRange(tab);
                else if (modifiers.HasFlag(ModifierKeys.Control)) ToggleMark(tab);
                else
                {
                    ClearMarks();   // simple clic : on revient à un seul onglet
                    return;
                }
                e.Handled = true;   // l'onglet affiché ne change pas
                break;
        }
    }

    // MARK: - Sélection de plusieurs onglets

    /// <summary>
    /// Onglet pris dans une sélection multiple. Propriété attachée pour que le
    /// modèle d'onglet puisse le montrer par un simple déclencheur.
    /// </summary>
    public static readonly DependencyProperty IsMarkedProperty = DependencyProperty.RegisterAttached(
        "IsMarked", typeof(bool), typeof(SessionsWindow), new PropertyMetadata(false));

    public static bool GetIsMarked(DependencyObject element) => (bool)element.GetValue(IsMarkedProperty);
    public static void SetIsMarked(DependencyObject element, bool value) => element.SetValue(IsMarkedProperty, value);

    /// <summary>
    /// Info-bulle de l'onglet, montrée par son modèle. Pas TabItem.ToolTip :
    /// le contenu de l'onglet en hérite, et le survol du bureau distant
    /// l'afficherait.
    /// </summary>
    public static readonly DependencyProperty TabTipProperty = DependencyProperty.RegisterAttached(
        "TabTip", typeof(string), typeof(SessionsWindow), new PropertyMetadata(null));

    public static string? GetTabTip(DependencyObject element) => (string?)element.GetValue(TabTipProperty);
    public static void SetTabTip(DependencyObject element, string? value) => element.SetValue(TabTipProperty, value);

    /// <summary>Onglets sélectionnés ensemble, l'onglet affiché compris.</summary>
    private readonly HashSet<TabItem> _marked = new();

    /// <summary>Point de départ d'un Maj+clic : le dernier onglet cliqué avec une touche.</summary>
    private TabItem? _markAnchor;

    /// <summary>Ctrl+clic : ajoute l'onglet à la sélection, ou l'en retire.</summary>
    private void ToggleMark(TabItem tab)
    {
        // Première touche : l'onglet affiché fait partie de la sélection.
        if (_marked.Count == 0 && Tabs.SelectedItem is TabItem current && current != tab)
            Mark(current, true);
        Mark(tab, !_marked.Contains(tab));
        _markAnchor = tab;
    }

    /// <summary>Maj+clic : tous les onglets entre le point de départ et celui-ci.</summary>
    private void MarkRange(TabItem tab)
    {
        var anchor = _markAnchor is { } a && Tabs.Items.Contains(a) ? a : Tabs.SelectedItem as TabItem ?? tab;
        var from = Tabs.Items.IndexOf(anchor);
        var to = Tabs.Items.IndexOf(tab);
        if (from > to) (from, to) = (to, from);

        foreach (var item in _marked.ToList()) Mark(item, false);
        for (var i = from; i <= to; i++)
            if (Tabs.Items[i] is TabItem item) Mark(item, true);
        _markAnchor = anchor;
    }

    private void Mark(TabItem tab, bool marked)
    {
        if (marked) _marked.Add(tab);
        else _marked.Remove(tab);
        SetIsMarked(tab, marked);
    }

    private void ClearMarks()
    {
        foreach (var tab in _marked.ToList()) Mark(tab, false);
        _markAnchor = null;
    }

    /// <summary>
    /// Ferme l'onglet, ou toute la sélection s'il en fait partie : la croix,
    /// le clic du milieu et Ctrl+F4 agissent sur tous les onglets sélectionnés.
    /// </summary>
    private void CloseTabOrSelection(TabItem tab)
    {
        if (_marked.Contains(tab)) CloseTabs(_marked.ToList());
        else CloseTab(tab);
    }

    private void CloseTabs(IReadOnlyCollection<TabItem> tabs)
    {
        if (tabs.Count > 1) Log.Info($"Fermeture de {tabs.Count} onglets à la fois.", "Sessions");
        ClearMarks();
        foreach (var tab in tabs)
            if (Tabs.Items.Contains(tab)) CloseTab(tab);
    }

    /// <summary>
    /// Menu de l'onglet, construit à l'ouverture : il dépend de la sélection.
    /// </summary>
    private void Tab_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not TabItem tab || tab.ContextMenu is not { } menu) return;

        // Le menu d'un TabItem vaut aussi pour son contenu : sans ce filtre, un
        // clic droit dans le bureau distant (qui part vers la machine) ouvrait
        // en plus « Fermer l'onglet » par-dessus. Seul l'en-tête le propose.
        if (!IsInTabHeader(e.OriginalSource as DependencyObject, tab))
        {
            // Mais l'événement remonte du contenu : le marquer traité empêche
            // aussi le contenu d'ouvrir son propre menu (liste de fichiers,
            // terminal…). On ne l'arrête que si rien, sous l'onglet, n'en a un.
            if (!HasOwnContextMenu(e.OriginalSource as DependencyObject)) e.Handled = true;
            return;
        }

        menu.Items.Clear();

        var selection = _marked.Contains(tab) && _marked.Count > 1;
        var close = new MenuItem
        {
            Header = selection ? string.Format(Strings.Sessions_CloseSelectedTabs, _marked.Count) : Strings.Sessions_CloseTab,
            InputGestureText = "Ctrl+F4",
        };
        close.Click += (_, _) => CloseTabOrSelection(tab);
        menu.Items.Add(close);

        var keep = selection ? _marked.ToHashSet() : new HashSet<TabItem> { tab };
        var others = Tabs.Items.OfType<TabItem>().Where(t => !keep.Contains(t)).ToList();
        var closeOthers = new MenuItem { Header = Strings.Sessions_CloseOtherTabs, IsEnabled = others.Count > 0 };
        closeOthers.Click += (_, _) => CloseTabs(others);
        menu.Items.Add(closeOthers);
    }

    /// <summary>
    /// Vrai si l'élément cliqué appartient à l'en-tête de l'onglet. Le contenu
    /// s'affiche dans le cadre du TabControl, hors de l'arbre visuel du
    /// TabItem : on le reconnaît à ce qu'on atteint le TabControl sans passer
    /// par l'onglet.
    /// </summary>
    private bool IsInTabHeader(DependencyObject? source, TabItem tab)
    {
        for (var current = source; current is not null; current = ParentOf(current))
        {
            if (ReferenceEquals(current, tab)) return true;
            if (ReferenceEquals(current, Tabs)) return false;
        }
        return false;
    }

    /// <summary>
    /// Vrai si l'élément cliqué, ou l'un de ses parents dans le contenu de
    /// l'onglet, porte son propre menu contextuel : c'est lui qui doit s'ouvrir.
    /// </summary>
    private bool HasOwnContextMenu(DependencyObject? source)
    {
        for (var current = source; current is not null; current = ParentOf(current))
        {
            if (ReferenceEquals(current, Tabs)) return false;
            var menu = current switch
            {
                FrameworkElement element => element.ContextMenu,
                FrameworkContentElement element => element.ContextMenu,
                _ => null,
            };
            if (menu is not null && ContextMenuService.GetIsEnabled(current)) return true;
        }
        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject current)
        => current is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
            ? System.Windows.Media.VisualTreeHelper.GetParent(current)
            : LogicalTreeHelper.GetParent(current);

    // MARK: - Fermeture d'onglet

    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        // Le bouton vit dans le modèle de l'onglet : on remonte l'arbre visuel
        // pour retrouver le TabItem auquel il appartient.
        if (sender is DependencyObject start && FindParent<TabItem>(start) is { } tab)
            CloseTabOrSelection(tab);
        e.Handled = true;   // ne pas sélectionner l'onglet qu'on ferme
    }

    /// <summary>Infobulle de la croix : elle dit si elle fermera toute la sélection.</summary>
    private void CloseTab_ToolTipOpening(object sender, ToolTipEventArgs e)
    {
        if (sender is not FrameworkElement button || FindParent<TabItem>(button) is not { } tab) return;
        button.ToolTip = _marked.Contains(tab) && _marked.Count > 1
            ? string.Format(Strings.Sessions_CloseSelectedTabs, _marked.Count)
            : Strings.Sessions_CloseTabTip;
    }

    private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
    {
        var current = System.Windows.Media.VisualTreeHelper.GetParent(child);
        while (current is not null and not T)
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        return current as T;
    }

    private void CloseTab(TabItem tab)
    {
        RemoveTile(tab, restore: false);
        if (_hosts.TryGetValue(tab, out var host))
        {
            _hosts.Remove(tab);
            // Fermer la fenêtre porteuse arrête la session (son handler Closed
            // libère le tunnel).
            try { host.Close(); } catch { }
        }
        RemoveTabItem(tab);
    }

    /// <summary>
    /// Retire l'onglet du bandeau. En vue grille, la sélection reste vide et
    /// la grille se referme s'il n'y a plus assez de bureaux à montrer.
    /// </summary>
    private void RemoveTabItem(TabItem tab)
    {
        Mark(tab, false);
        if (_markAnchor == tab) _markAnchor = null;
        _gridChanging = true;
        try { Tabs.Items.Remove(tab); }
        finally { _gridChanging = false; }

        if (_gridMode)
        {
            if (!CanShowGrid) ExitGrid(null);
            else
            {
                KeepGridSelection();
                UpdateMosaicLayout();
            }
        }
        UpdateTitle();

        // Plus aucune session : la fenêtre n'a plus de raison d'être.
        if (Tabs.Items.Count == 0) Close();
    }

    /// <summary>Retire un onglet dont la session s'est terminée d'elle-même.</summary>
    private void RemoveTab(TabItem tab)
    {
        if (!_hosts.ContainsKey(tab)) return;   // déjà retiré par CloseTab
        _hosts.Remove(tab);
        Dispatcher.BeginInvoke(() =>
        {
            RemoveTile(tab, restore: false);
            RemoveTabItem(tab);
        });
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, Tabs)) return;
        // Clic sur un onglet depuis la grille : on va à cette session.
        if (_gridMode && !_gridChanging && Tabs.SelectedItem is TabItem chosen)
        {
            ExitGrid(chosen);
            return;
        }
        UpdateTitle();
        FocusCurrentContent();
        ScrollSelectedTabIntoView();
    }

    // MARK: - Défilement du bandeau d'onglets

    /// <summary>Pas de défilement d'un clic sur une flèche, en pixels.</summary>
    private const double TabScrollStep = 180;

    /// <summary>Zone défilante du bandeau, une fois le gabarit appliqué.</summary>
    private ScrollViewer? _tabScroller;

    /// <summary>
    /// Branche le défilement du bandeau : molette sur les onglets, flèches
    /// affichées seulement quand ils débordent.
    /// </summary>
    private void HookTabScroller()
    {
        if (_tabScroller is not null) return;
        if (Tabs.Template?.FindName("TabScroller", Tabs) is not ScrollViewer scroller) return;

        _tabScroller = scroller;
        scroller.ScrollChanged += (_, _) => UpdateTabScrollButtons();
        // La molette fait défiler la rangée horizontalement : sans cela, elle
        // ne ferait rien, le défilement vertical étant désactivé.
        scroller.PreviewMouseWheel += (_, e) =>
        {
            if (scroller.ScrollableWidth <= 0) return;
            scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset - e.Delta);
            e.Handled = true;
        };
        UpdateTabScrollButtons();
    }

    private void UpdateTabScrollButtons()
    {
        if (_tabScroller is not { } scroller) return;
        if (Tabs.Template?.FindName("ScrollTabsLeft", Tabs) is not UIElement left) return;
        if (Tabs.Template?.FindName("ScrollTabsRight", Tabs) is not UIElement right) return;

        var overflow = scroller.ScrollableWidth > 0.5;
        left.Visibility = right.Visibility = overflow ? Visibility.Visible : Visibility.Collapsed;
        left.IsEnabled = scroller.HorizontalOffset > 0.5;
        right.IsEnabled = scroller.HorizontalOffset < scroller.ScrollableWidth - 0.5;
    }

    private void ScrollTabsLeft_Click(object sender, RoutedEventArgs e) =>
        _tabScroller?.ScrollToHorizontalOffset(_tabScroller.HorizontalOffset - TabScrollStep);

    private void ScrollTabsRight_Click(object sender, RoutedEventArgs e) =>
        _tabScroller?.ScrollToHorizontalOffset(_tabScroller.HorizontalOffset + TabScrollStep);

    /// <summary>
    /// Amène l'onglet actif dans la partie visible du bandeau : Ctrl+Tab ou
    /// l'ouverture d'une session ne doivent pas sélectionner un onglet caché.
    /// Différé : l'onglet tout juste ajouté n'est pas encore mesuré.
    /// </summary>
    private void ScrollSelectedTabIntoView() =>
        Dispatcher.BeginInvoke(new Action(() =>
        {
            HookTabScroller();
            (Tabs.SelectedItem as TabItem)?.BringIntoView();
        }), System.Windows.Threading.DispatcherPriority.Loaded);

    /// <summary>
    /// Donne le focus clavier au contenu de l'onglet actif. Sans cela, les
    /// frappes n'atteindraient pas la session : ce sont les panneaux racines qui
    /// portent les gestionnaires, pas la fenêtre.
    /// </summary>
    private void FocusCurrentContent()
    {
        // Différé : au moment du changement d'onglet, WPF n'a pas encore
        // rattaché le contenu à l'arbre visuel, et Focus() échouerait.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (Tabs.SelectedContent is not UIElement content) return;
            content.Focus();
            Keyboard.Focus(content);
        }), System.Windows.Threading.DispatcherPriority.Input);
    }

    private void UpdateTitle()
    {
        var current = _gridMode
            ? string.Format(Strings.Sessions_GridTitle, _tiles.Count)
            : (Tabs.SelectedItem as TabItem)?.Header as string;
        Title = string.IsNullOrEmpty(current)
            ? "Sessions — Mesh Control"
            : $"{current} — Mesh Control";

        UpdateTabStripVisibility();
    }

    /// <summary>Vrai quand une session en plein écran demande de tout masquer.</summary>
    private bool _tabStripHidden;

    /// <summary>
    /// Masque ou rétablit le bandeau d'onglets. Utilisé par le plein écran d'une
    /// session : sans cela, le bandeau resterait posé en haut de l'image.
    /// </summary>
    public void SetTabStripVisible(bool visible)
    {
        _tabStripHidden = !visible;
        UpdateTabStripVisibility();
    }

    /// <summary>
    /// Masque le bandeau d'onglets quand une seule session est ouverte : un
    /// onglet unique n'apporte rien et grignoterait de la hauteur utile.
    /// </summary>
    private void UpdateTabStripVisibility()
    {
        // Le bandeau vit dans le modèle du TabControl : il faut attendre que
        // celui-ci soit appliqué pour le retrouver.
        if (Tabs.Template?.FindName("TabStrip", Tabs) is not UIElement strip)
        {
            // Modèle pas encore appliqué : réessayer après la passe de rendu.
            Dispatcher.BeginInvoke(new Action(UpdateTabStripVisibility),
                System.Windows.Threading.DispatcherPriority.Loaded);
            return;
        }

        strip.Visibility = !_tabStripHidden && Tabs.Items.Count > 1
            ? Visibility.Visible
            : Visibility.Collapsed;

        HookTabScroller();
        UpdateGridToggle();

        if (strip is Border border) UpdateTitleBar(border);
    }

    /// <summary>Session dont la barre d'outils occupe la barre de titre.</summary>
    private ISessionWindow? _mergedSession;

    /// <summary>Panneau du gabarit d'où vient le bandeau d'onglets, pour l'y remettre.</summary>
    private Panel? _tabStripHome;

    /// <summary>
    /// Choisit ce qu'occupe la barre de titre :
    /// - plusieurs sessions : le bandeau d'onglets, comme un navigateur — une
    ///   bande de moins, la barre d'outils de chaque session restant dessous ;
    /// - une seule : la barre d'outils de la session, comme en fenêtre
    ///   autonome. Elle regagne sa session dès qu'un second onglet s'ouvre,
    ///   sinon on verrait celle d'une session en en regardant une autre.
    /// </summary>
    private void UpdateTitleBar(Border strip)
    {
        var multiple = Tabs.Items.Count > 1;

        ISessionWindow? session = null;
        if (Tabs.Items.Count == 1
            && Tabs.Items[0] is TabItem only
            && _hosts.TryGetValue(only, out var host))
        {
            session = host as ISessionWindow;
        }

        var current = GetTitleBarContent(this);
        var upToDate = multiple
            ? ReferenceEquals(current, strip)
            : session is not null && ReferenceEquals(session, _mergedSession);
        if (upToDate) return;

        // Libérer la barre de titre avant d'y loger autre chose : chaque élément
        // doit retrouver sa place d'origine.
        SetTitleBarContent(this, null);
        if (_mergedSession is not null)
        {
            _mergedSession.RestoreToolbar();
            _mergedSession = null;
        }
        if (ReferenceEquals(current, strip)) RestoreTabStrip(strip);

        if (multiple)
        {
            if (DetachTabStrip(strip)) SetTitleBarContent(this, strip);
        }
        else if (session?.DetachToolbar() is { } toolbar)
        {
            SetTitleBarContent(this, toolbar);
            _mergedSession = session;
        }
    }

    /// <summary>
    /// Sort le bandeau d'onglets du gabarit du TabControl. Le TabPanel reste
    /// relié à ses onglets : ce lien passe par le parent de gabarit, que le
    /// déplacement ne change pas.
    /// </summary>
    private bool DetachTabStrip(Border strip)
    {
        if (System.Windows.Media.VisualTreeHelper.GetParent(strip) is not Panel home)
            return false;

        _tabStripHome = home;
        home.Children.Remove(strip);
        // Fond de la barre de titre ; les onglets, en pastilles, centrés.
        strip.Background = System.Windows.Media.Brushes.Transparent;
        strip.VerticalAlignment = VerticalAlignment.Center;
        return true;
    }

    private void RestoreTabStrip(Border strip)
    {
        if (_tabStripHome is not { } home) return;

        // La barre de titre ne lâche l'élément qu'à la passe de mise en page
        // suivante : WPF refuserait un élément qui a encore un parent.
        if (System.Windows.Media.VisualTreeHelper.GetParent(strip) is not null) UpdateLayout();
        if (System.Windows.Media.VisualTreeHelper.GetParent(strip) is not null) return;

        strip.ClearValue(Border.BackgroundProperty);
        strip.ClearValue(VerticalAlignmentProperty);
        // En tête : le DockPanel du gabarit range ses enfants dans l'ordre.
        home.Children.Insert(0, strip);
        _tabStripHome = null;
    }

    // MARK: - Vue grille

    /// <summary>Vrai tant que les bureaux sont affichés en grille.</summary>
    private bool _gridMode;

    /// <summary>Tuiles de la grille, dans l'ordre des onglets.</summary>
    private readonly List<SessionTile> _tiles = new();

    /// <summary>Onglet affiché avant la grille, retrouvé à sa sortie.</summary>
    private TabItem? _tabBeforeGrid;

    /// <summary>
    /// Vrai pendant que la grille modifie elle-même les onglets : un
    /// changement de sélection ne doit pas alors la refermer.
    /// </summary>
    private bool _gridChanging;

    /// <summary>Nombre de bureaux à distance ouverts en onglet.</summary>
    private int DesktopTabCount => _hosts.Values.Count(h => h is Desktop.DesktopWindow);

    /// <summary>
    /// La grille a un sens à partir de deux bureaux. Pas pendant le plein
    /// écran d'une session, qui masque le bandeau et son bouton.
    /// </summary>
    private bool CanShowGrid => DesktopTabCount >= 2 && !_tabStripHidden;

    /// <summary>Vrai pendant que le bouton est remis à l'état de la grille : pas une demande.</summary>
    private bool _syncingGridToggle;

    /// <summary>
    /// Bouton enfoncé ou relâché, à la souris comme par l'accessibilité
    /// (UI Automation bascule le bouton sans passer par un clic).
    /// </summary>
    private void GridToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncingGridToggle || sender is not System.Windows.Controls.Primitives.ToggleButton toggle) return;
        if ((toggle.IsChecked == true) != _gridMode) ToggleGrid();
        // La grille a pu refuser de s'ouvrir : le bouton suit l'état réel.
        UpdateGridToggle();
    }

    private void ToggleGrid()
    {
        if (_gridMode) ExitGrid(null);
        else EnterGrid();
    }

    private void UpdateGridToggle()
    {
        if (Tabs.Template?.FindName("GridToggle", Tabs) is not System.Windows.Controls.Primitives.ToggleButton toggle)
            return;
        toggle.Visibility = CanShowGrid || _gridMode ? Visibility.Visible : Visibility.Collapsed;
        _syncingGridToggle = true;
        try { toggle.IsChecked = _gridMode; }
        finally { _syncingGridToggle = false; }
        toggle.ToolTip = _gridMode ? Strings.Sessions_TabsTip : Strings.Sessions_GridTip;
    }

    /// <summary>
    /// Affiche tous les bureaux côte à côte. Chacun quitte son onglet pour
    /// une tuile, avec sa connexion : rien n'est rouvert. Les terminaux et
    /// navigateurs de fichiers restent dans leurs onglets.
    /// </summary>
    private void EnterGrid()
    {
        if (_gridMode || !CanShowGrid) return;

        ReleaseRemoteKeyboard();
        _tabBeforeGrid = Tabs.SelectedItem as TabItem;
        _gridMode = true;

        // Plus d'onglet sélectionné : la session affichée quitte la zone de
        // contenu. WPF ne la lâche qu'à la passe de mise en page suivante, et
        // refuserait de la loger dans une tuile tant qu'elle a un parent.
        KeepGridSelection();
        UpdateLayout();

        foreach (var tab in Tabs.Items.OfType<TabItem>().ToList())
        {
            if (_hosts.TryGetValue(tab, out var host) && host is Desktop.DesktopWindow desktop)
                AddTile(tab, desktop);
        }

        MosaicHost.Visibility = Visibility.Visible;
        UpdateMosaicLayout();
        UpdateTitle();

        // Le clavier ne va à aucun bureau tant qu'on n'en a pas pris la main.
        MosaicHost.Focus();
        Keyboard.Focus(MosaicHost);
        Log.Info($"Vue grille : {_tiles.Count} bureaux.", "Sessions");
    }

    /// <summary>
    /// Revient aux onglets. Chaque bureau regagne le sien ; on affiche
    /// <paramref name="select"/>, ou à défaut l'onglet d'avant la grille.
    /// </summary>
    private void ExitGrid(TabItem? select)
    {
        if (!_gridMode) return;

        _gridChanging = true;
        try
        {
            foreach (var tile in _tiles.ToList()) RemoveTile(tile.Tab, restore: true);
            _gridMode = false;
            MosaicHost.Visibility = Visibility.Collapsed;

            var target = select
                ?? (_tabBeforeGrid is not null && Tabs.Items.Contains(_tabBeforeGrid) ? _tabBeforeGrid : null)
                ?? Tabs.Items.OfType<TabItem>().FirstOrDefault();
            Tabs.SelectedItem = target;
        }
        finally { _gridChanging = false; }

        _tabBeforeGrid = null;
        UpdateTitle();
        FocusCurrentContent();
        ScrollSelectedTabIntoView();
    }

    /// <summary>Loge le bureau de cet onglet dans une tuile, à sa place dans l'ordre des onglets.</summary>
    private void AddTile(TabItem tab, Desktop.DesktopWindow desktop)
    {
        if (_tiles.Any(t => t.Tab == tab)) return;

        var content = tab.Content as UIElement;
        tab.Content = null;
        var tile = new SessionTile(tab, desktop, content);
        tile.EnlargeRequested += t => ExitGrid(t.Tab);
        tile.CloseRequested += t => CloseTab(t.Tab);
        tile.ControlRequested += ToggleTileControl;

        var order = Tabs.Items.IndexOf(tab);
        var index = _tiles.Count(t => Tabs.Items.IndexOf(t.Tab) < order);
        _tiles.Insert(index, tile);
        Mosaic.Children.Insert(index, tile);
    }

    /// <summary>
    /// Retire la tuile de cet onglet, s'il en a une. <paramref name="restore"/> :
    /// rendre le contenu à l'onglet (sortie de la grille) plutôt que le jeter
    /// (session fermée).
    /// </summary>
    private void RemoveTile(TabItem tab, bool restore)
    {
        if (_tiles.FirstOrDefault(t => t.Tab == tab) is not { } tile) return;
        var hadControl = tile.HasControl;
        var content = tile.Release();
        Mosaic.Children.Remove(tile);
        _tiles.Remove(tile);
        if (restore) tab.Content = content;
        if (hadControl && _gridMode) MosaicHost.Focus();
    }

    /// <summary>
    /// En grille, aucun onglet n'est sélectionné : ainsi un clic sur
    /// n'importe lequel, même celui affiché avant, ramène à cette session.
    /// </summary>
    private void KeepGridSelection()
    {
        if (!_gridMode || Tabs.SelectedIndex < 0) return;
        _gridChanging = true;
        try { Tabs.SelectedIndex = -1; }
        finally { _gridChanging = false; }
    }

    /// <summary>
    /// Prend la main sur un bureau de la grille, ou la rend. Une seule tuile
    /// à la fois : la frappe ne doit jamais partir vers deux machines.
    /// </summary>
    private void ToggleTileControl(SessionTile tile)
    {
        var take = !tile.HasControl;
        foreach (var other in _tiles.Where(t => t != tile)) other.SetControl(false);
        tile.SetControl(take);
        if (!take)
        {
            MosaicHost.Focus();
            Keyboard.Focus(MosaicHost);
        }
    }

    private void MosaicHost_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateMosaicLayout();

    /// <summary>Colonnes et rangées de la mosaïque, pour des bureaux les plus grands possible.</summary>
    private void UpdateMosaicLayout()
    {
        var count = _tiles.Count;
        if (count == 0) return;
        var margin = Mosaic.Margin;
        var columns = MultiSession.GridColumns(count,
            MosaicHost.ActualWidth - margin.Left - margin.Right,
            MosaicHost.ActualHeight - margin.Top - margin.Bottom,
            gap: 8, headerHeight: SessionTile.HeaderHeight + 4);
        Mosaic.Columns = columns;
        Mosaic.Rows = (count + columns - 1) / columns;
    }
}
