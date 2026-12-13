using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MeshControl.Core;
using MeshControl.Desktop;

namespace MeshControl.UI;

/// <summary>
/// Un bureau à distance dans la vue grille de la fenêtre des sessions.
///
/// Le bureau reste une DesktopWindow à part entière, jamais affichée, logée
/// dans l'onglet qui la porte. La tuile lui emprunte son contenu le temps de
/// la grille, en mode vignette (sans barre d'outils ni barre d'état), et le
/// lui rend à la sortie : la connexion n'est jamais rouverte.
///
/// Par défaut la tuile ne fait que montrer : un écran transparent arrête la
/// souris et le bureau n'a pas le clavier. « Prendre la main » lève cet écran
/// et donne le clavier au bureau, cadre en couleur d'accent.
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

    private readonly UIElement? _content;
    private readonly DispatcherTimer _sizeTimer;
    private bool _released;

    /// <summary>Onglet qui porte ce bureau.</summary>
    public TabItem Tab { get; }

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

    public SessionTile(TabItem tab, DesktopWindow desktop, UIElement? content)
    {
        InitializeComponent();
        Tab = tab;
        Desktop = desktop;
        _content = content;

        // Avant de loger le contenu : en vignette, le premier affichage
        // n'agrandit ni ne met en plein écran la fenêtre hôte.
        desktop.SetDocked(true);
        ContentHost.Child = content;
        TitleText.Text = desktop.DeviceName;
        TitleText.ToolTip = desktop.DeviceName;

        desktop.SessionStateChanged += UpdateState;
        desktop.UndockRequested += Desktop_UndockRequested;

        _sizeTimer = new DispatcherTimer { Interval = SizeSettleDelay };
        _sizeTimer.Tick += (_, _) =>
        {
            _sizeTimer.Stop();
            ApplyTileSize();
        };
        ContentHost.SizeChanged += (_, _) =>
        {
            _sizeTimer.Stop();
            _sizeTimer.Start();
        };

        UpdateState();
    }

    /// <summary>
    /// Rend son contenu au bureau et le remet en état d'être affiché dans son
    /// onglet : réglages d'image habituels, barre d'outils. Renvoie le contenu.
    /// </summary>
    public UIElement? Release()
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
            Desktop.SetDocked(false);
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

        Shield.Visibility = control ? Visibility.Collapsed : Visibility.Visible;
        Frame.BorderBrush = (Brush)FindResource(control ? "AccentBrush" : "SeparatorBrush");
        ControlButton.Background = control
            ? (Brush)FindResource("AccentSoftBrush")
            : Brushes.Transparent;
        ControlButton.Foreground = (Brush)FindResource(control ? "TextPrimaryBrush" : "TextSecondaryBrush");
        ControlButton.ToolTip = control ? Strings.Sessions_TileReleaseTip : Strings.Sessions_TileControlTip;

        if (control) Desktop.FocusRemote();
        else Desktop.ReleaseKeyboard();
    }

    /// <summary>Annonce à l'agent la place réellement disponible, en pixels d'écran.</summary>
    private void ApplyTileSize()
    {
        if (_released || ContentHost.ActualWidth <= 0 || ContentHost.ActualHeight <= 0) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        Desktop.SetTileSize(ContentHost.ActualWidth * dpi.DpiScaleX,
                            ContentHost.ActualHeight * dpi.DpiScaleY);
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
        StateText.ToolTip = string.IsNullOrEmpty(text) ? null : text;
        StatusDot.Fill = (Brush)FindResource(online ? "OnlineBrush" : "OfflineBrush");
        ReconnectButton.Visibility = Desktop.SessionState == DesktopSessionState.Closed
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Connexion établie : l'agent vient d'annoncer la taille de l'écran,
        // l'échelle de la tuile peut tenir compte de ses vraies proportions.
        if (online) ApplyTileSize();
    }

    /// <summary>
    /// Ctrl+Maj+F dans un bureau dont on a la main. Différé : la demande
    /// arrive au milieu du traitement d'une frappe du bureau.
    /// </summary>
    private void Desktop_UndockRequested() =>
        Dispatcher.BeginInvoke(new Action(() => EnlargeRequested?.Invoke(this)));

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) EnlargeRequested?.Invoke(this);
        e.Handled = true;
    }

    private void Shield_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) EnlargeRequested?.Invoke(this);
        e.Handled = true;
    }

    private void Reconnect_Click(object sender, RoutedEventArgs e) => Desktop.Reconnect();

    private void Control_Click(object sender, RoutedEventArgs e) => ControlRequested?.Invoke(this);

    private void Enlarge_Click(object sender, RoutedEventArgs e) => EnlargeRequested?.Invoke(this);

    private void Close_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this);
}
