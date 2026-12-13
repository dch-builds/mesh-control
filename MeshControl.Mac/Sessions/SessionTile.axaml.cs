using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MeshControl.Core;
using MeshControl.Desktop;

namespace MeshControl.Mac;

/// <summary>
/// Un bureau à distance dans la vue grille de la fenêtre des sessions
/// (portage de UI/SessionTile.xaml.cs, version Windows).
///
/// Le bureau reste une DesktopWindow à part entière, jamais affichée. La tuile
/// lui emprunte son contenu le temps de la grille, en mode vignette (sans barre
/// de titre ni barre d'état), et le lui rend à la sortie : la connexion n'est
/// jamais rouverte. Par défaut la tuile ne fait que montrer ; « prendre la
/// main » lève l'écran qui arrête la souris et donne le clavier au bureau.
/// </summary>
public partial class SessionTile : UserControl
{
    /// <summary>Hauteur de l'en-tête, au-dessus de l'image : sert au calcul de la mosaïque.</summary>
    public const double HeaderHeight = 30;

    /// <summary>
    /// Délai avant d'annoncer une nouvelle taille à l'agent : pendant qu'on
    /// redimensionne la fenêtre, chaque changement d'échelle lui ferait
    /// renvoyer une image complète.
    /// </summary>
    private static readonly TimeSpan SizeSettleDelay = TimeSpan.FromMilliseconds(400);

    private readonly Control? _content;
    private readonly Window _host;
    private readonly DispatcherTimer _sizeTimer;
    private bool _released;

    /// <summary>Bureau affiché.</summary>
    public DesktopWindow Desktop { get; }

    /// <summary>Vrai quand on a la main sur ce bureau depuis la grille.</summary>
    public bool HasControl { get; private set; }

    /// <summary>Agrandir : revenir aux onglets, sur celui de ce bureau.</summary>
    public event Action<SessionTile>? EnlargeRequested;

    /// <summary>Fermer ce bureau et sa connexion.</summary>
    public event Action<SessionTile>? CloseRequested;

    /// <summary>Prendre ou rendre la main sur ce bureau.</summary>
    public event Action<SessionTile>? ControlRequested;

    /// <summary>Constructeur réservé au concepteur XAML.</summary>
    public SessionTile() : this(null!, null, null!) { }

    /// <param name="host">Fenêtre des sessions : propriétaire des boîtes de dialogue du bureau.</param>
    public SessionTile(DesktopWindow desktop, Control? content, Window host)
    {
        InitializeComponent();
        Desktop = desktop;
        _content = content;
        _host = host;

        _sizeTimer = new DispatcherTimer { Interval = SizeSettleDelay };
        _sizeTimer.Tick += (_, _) =>
        {
            _sizeTimer.Stop();
            ApplyTileSize();
        };
        if (desktop is null) return;   // concepteur

        // Avant de loger le contenu : en vignette, ni barre de titre ni plein
        // écran de la fenêtre hôte.
        desktop.SetDocked(true, host);
        ContentHost.Child = content;
        TitleText.Text = desktop.DeviceName;
        ToolTip.SetTip(TitleText, desktop.DeviceName);

        desktop.SessionStateChanged += UpdateState;
        desktop.UndockRequested += Desktop_UndockRequested;

        ContentHost.SizeChanged += (_, _) =>
        {
            _sizeTimer.Stop();
            _sizeTimer.Start();
        };
        Header.PointerPressed += Header_PointerPressed;
        Shield.PointerPressed += Shield_PointerPressed;
        // La molette ne doit pas non plus atteindre la machine.
        Shield.PointerWheelChanged += (_, e) => e.Handled = true;

        UpdateState();
    }

    /// <summary>
    /// Rend son contenu au bureau et le remet en état d'être affiché dans son
    /// onglet : réglages d'image habituels, barre de titre. Renvoie le contenu.
    /// </summary>
    public Control? Release()
    {
        if (_released) return null;
        _released = true;

        _sizeTimer.Stop();
        if (HasControl) Desktop.ReleaseKeyboard();
        HasControl = false;

        Desktop.SessionStateChanged -= UpdateState;
        Desktop.UndockRequested -= Desktop_UndockRequested;

        ContentHost.Child = null;
        try
        {
            Desktop.SetTileSize(0, 0);
            Desktop.SetDocked(false, null);
            // La sortie de vignette détache le bureau de toute fenêtre ; il
            // retourne dans son onglet, logé par la fenêtre des sessions.
            Desktop.SetHost(_host);
        }
        catch (Exception ex)
        {
            // Bureau déjà fermé : il n'y a plus rien à rétablir.
            Log.Debug($"Sortie de la grille de « {Desktop.DeviceName} » : {ex.Message}", "Sessions");
        }
        return _content;
    }

    /// <summary>
    /// Prend ou rend la main. Avec la main, la souris et le clavier partent
    /// vers la machine ; sans, la tuile ne fait que montrer.
    /// </summary>
    public void SetControl(bool control)
    {
        if (control == HasControl) return;
        HasControl = control;

        Shield.IsVisible = !control;
        Frame.Classes.Set("control", control);
        ControlButton.Classes.Set("active", control);
        ToolTip.SetTip(ControlButton, control ? Strings.Sessions_TileReleaseTip : Strings.Sessions_TileControlTip);

        if (control) Desktop.FocusRemote();
        else Desktop.ReleaseKeyboard();
    }

    /// <summary>Annonce à l'agent la place réellement disponible, en pixels d'écran.</summary>
    private void ApplyTileSize()
    {
        var size = ContentHost.Bounds.Size;
        if (_released || size.Width <= 0 || size.Height <= 0) return;
        var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        Desktop.SetTileSize(size.Width * scaling, size.Height * scaling);
    }

    private void UpdateState()
    {
        if (_released) return;
        var (text, online) = Desktop.SessionState switch
        {
            DesktopSessionState.Connected => ("", true),
            DesktopSessionState.Connecting => (Strings.Desktop_Connecting, false),
            DesktopSessionState.Reconnecting => (Strings.Desktop_Reconnecting, false),
            _ => (Desktop.SessionCloseReason ?? Strings.Desktop_SessionClosed, false),
        };

        StateText.Text = text;
        ToolTip.SetTip(StateText, string.IsNullOrEmpty(text) ? null : text);
        StatusDot.Fill = Palette.Resource(online ? "OnlineBrush" : "OfflineBrush");
        ReconnectButton.IsVisible = Desktop.SessionState == DesktopSessionState.Closed;

        // Connexion établie : l'agent vient d'annoncer la taille de l'écran,
        // l'échelle de la tuile peut tenir compte de ses vraies proportions.
        if (online) ApplyTileSize();
    }

    /// <summary>Ctrl+Maj+F dans un bureau dont on a la main. Différé : la demande arrive pendant une frappe.</summary>
    private void Desktop_UndockRequested() => Dispatcher.UIThread.Post(() => EnlargeRequested?.Invoke(this));

    private void Header_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(Header).Properties.IsLeftButtonPressed) return;
        // Clic sur un bouton de l'en-tête : il fait son office.
        for (var element = e.Source as StyledElement; element is not null && element != Header; element = element.Parent)
            if (element is Button) return;
        if (e.ClickCount == 2) EnlargeRequested?.Invoke(this);
        e.Handled = true;
    }

    private void Shield_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 2 && e.GetCurrentPoint(Shield).Properties.IsLeftButtonPressed)
            EnlargeRequested?.Invoke(this);
        e.Handled = true;
    }

    private void Reconnect_Click(object? sender, RoutedEventArgs e) => Desktop.Reconnect();
    private void Control_Click(object? sender, RoutedEventArgs e) => ControlRequested?.Invoke(this);
    private void Enlarge_Click(object? sender, RoutedEventArgs e) => EnlargeRequested?.Invoke(this);
    private void Close_Click(object? sender, RoutedEventArgs e) => CloseRequested?.Invoke(this);
}
