using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MeshControl.Core;

namespace MeshControl.Desktop;

/// <summary>
/// Synchronisation automatique du presse-papiers (texte) avec la machine
/// distante, dans les deux sens.
///
/// - Local → distant : Windows signale chaque changement du presse-papiers
///   local (WM_CLIPBOARDUPDATE). Le texte part vers la machine dès que la
///   session est au premier plan ; sinon il attend qu'on y revienne. Copier
///   dans le Bloc-notes puis cliquer dans la session suffit donc pour coller
///   avec un simple Ctrl+V côté distant.
/// - Distant → local : l'agent MeshCentral ne signale pas les changements de
///   son presse-papiers. On le relit quand il a pu changer : juste après un
///   raccourci de copie transmis (Ctrl+C, Ctrl+X…), et quand on quitte la
///   session après y avoir cliqué ou tapé (copie à la souris, pour coller
///   ailleurs).
///
/// Pourquoi pas une relecture périodique : sur un poste Windows, chaque
/// lecture fait lancer par l'agent un processus dans la session de
/// l'utilisateur. Toutes les deux secondes, comme le faisaient les versions
/// précédentes, cela chargeait les postes modestes au point de faire tomber
/// le bureau à distance au bout de quelques minutes — ce que le client web,
/// qui ne lit le presse-papiers qu'à la demande, ne provoque pas.
///
/// Pourquoi seulement au premier plan : la réponse de l'agent ne porte pas
/// l'identifiant de la machine, et la connexion n'attend qu'une réponse à la
/// fois (voir MeshServerConnection). Deux sessions interrogeant en même temps
/// pourraient échanger leurs réponses ; une seule fenêtre est active à la fois.
/// </summary>
public partial class DesktopWindow
{
    /// <summary>Synchronisation active pour cette session.</summary>
    private bool _clipboardSync;

    /// <summary>Fenêtre invisible qui reçoit les avis de changement du presse-papiers local.</summary>
    private HwndSource? _clipboardListener;

    /// <summary>
    /// Ce que l'on croit présent dans le presse-papiers distant : dernier texte
    /// lu ou écrit. Null tant qu'il est inconnu — la première lecture sert alors
    /// de référence et n'est pas recopiée en local, pour ne pas écraser le
    /// presse-papiers du poste à l'ouverture d'une session.
    /// </summary>
    private string? _remoteClipKnown;

    /// <summary>
    /// Vrai juste après une écriture : la lecture suivante vérifie qu'elle a
    /// pris, puis sert de nouvelle référence au lieu d'être recopiée en local.
    /// Sans cela, une écriture refusée par le serveur ramènerait l'ancien
    /// contenu distant dans le presse-papiers local.
    /// </summary>
    private bool _remoteClipRebaseline;

    /// <summary>Le presse-papiers local a changé et n'a pas encore été envoyé.</summary>
    private bool _localPushPending;

    /// <summary>Un échange de synchronisation est en cours.</summary>
    private bool _clipboardSyncBusy;

    /// <summary>
    /// Lecture de référence à faire : à l'activation et après une reprise,
    /// une fois l'envoi du contenu local passé. Faite une seule fois, qu'elle
    /// aboutisse ou non (un presse-papiers distant vide ne répond pas).
    /// </summary>
    private bool _remoteBaselinePending;

    /// <summary>
    /// Valeur de <see cref="DesktopSession.InputCount"/> à la dernière lecture
    /// distante : sans clic ni frappe depuis, rien n'a pu être copié.
    /// </summary>
    private long _inputCountAtRemoteRead;

    /// <summary>Numéro de la dernière copie signalée : une nouvelle copie annule l'attente de la précédente.</summary>
    private int _copyReadGeneration;

    /// <summary>
    /// Reprise des envois en échec (presse-papiers distant occupé, connexion
    /// momentanément indisponible). Ne lit jamais le presse-papiers distant.
    /// </summary>
    private readonly DispatcherTimer _clipboardPollTimer = new()
    {
        Interval = TimeSpan.FromSeconds(5),
    };

    /// <summary>
    /// Regroupe les avis rapprochés : une copie produit souvent plusieurs
    /// formats, donc plusieurs WM_CLIPBOARDUPDATE à la suite.
    /// </summary>
    private readonly DispatcherTimer _localClipboardDebounce = new()
    {
        Interval = TimeSpan.FromMilliseconds(250),
    };

    private void InitializeClipboardSync()
    {
        _clipboardPollTimer.Tick += async (_, _) => await ClipboardSyncTickAsync();
        _session.CopyShortcutSent += OnRemoteCopyShortcut;
        _localClipboardDebounce.Tick += async (_, _) =>
        {
            _localClipboardDebounce.Stop();
            await OnLocalClipboardChangedAsync();
        };

        // Retour dans la session après une copie faite ailleurs : envoyer tout
        // de suite, avant que l'utilisateur ne tape Ctrl+V côté distant.
        RootPanel.IsKeyboardFocusWithinChanged += async (_, e) =>
        {
            if (e.NewValue is true)
            {
                if (_localPushPending) await ClipboardSyncTickAsync();
            }
            else
            {
                // On quitte la session (autre application, autre onglet) :
                // si l'on y a cliqué ou tapé, une copie à la souris a pu
                // remplir le presse-papiers distant, qu'on voudra coller ici.
                await ReadRemoteOnLeaveAsync();
            }
        };

        // Après une reconnexion (redémarrage de la machine notamment), le
        // presse-papiers distant a pu être vidé : on repart d'une référence
        // neuve et on renvoie le contenu local.
        _session.StateChanged += () =>
        {
            if (!_clipboardSync || _session.State != DesktopSessionState.Connected) return;
            _remoteClipKnown = null;
            _remoteClipRebaseline = false;
            _localPushPending = true;
            _remoteBaselinePending = true;
        };

        Closed += (_, _) =>
        {
            _clipboardPollTimer.Stop();
            _localClipboardDebounce.Stop();
            StopClipboardListener();
        };

        if (_settings.DesktopClipboardSync) SetClipboardSync(true, announce: false);
        else UpdateClipboardSyncVisual();
    }

    private void ClipboardSync_Click(object sender, RoutedEventArgs e)
    {
        SetClipboardSync(!_clipboardSync, announce: true);

        // Retenu pour les sessions suivantes : c'est une préférence de travail,
        // pas un réglage propre à une machine.
        _settings.DesktopClipboardSync = _clipboardSync;
        _settings.Save();
        RootPanel.Focus();
    }

    private void SetClipboardSync(bool on, bool announce)
    {
        if (on != _clipboardSync)
        {
            _clipboardSync = on;

            if (on)
            {
                StartClipboardListener();
                _remoteClipKnown = null;
                _remoteClipRebaseline = false;
                // À l'activation, le poste local fait foi : son contenu part
                // vers la machine, c'est ce qu'on s'attend à pouvoir y coller.
                _localPushPending = true;
                _remoteBaselinePending = true;
                _clipboardPollTimer.Start();
            }
            else
            {
                _clipboardPollTimer.Stop();
                _localClipboardDebounce.Stop();
                StopClipboardListener();
                _localPushPending = false;
            }

            Log.Info($"{_node.Name} : synchronisation du presse-papiers "
                   + (on ? "activée" : "désactivée") + ".", "Bureau");
        }

        if (announce)
        {
            StatsText.Text = on
                ? Strings.Desktop_ClipboardSyncOn
                : Strings.Desktop_ClipboardSyncOff;
        }
        UpdateClipboardSyncVisual();
    }

    private void UpdateClipboardSyncVisual()
    {
        SetToggleLook(ClipboardSyncButton, BarSyncButton, _clipboardSync,
                      toolbarOffBackground: Brushes.Transparent);

        var tip = _clipboardSync
            ? Strings.Desktop_ClipboardSyncOnTip
            : Strings.Desktop_ClipboardSyncOffTip;
        ClipboardSyncButton.ToolTip = tip;
        BarSyncButton.ToolTip = tip;
    }

    /// <summary>
    /// La synchronisation peut-elle échanger maintenant ? Session connectée,
    /// affichée et au premier plan — voir la remarque en tête de fichier.
    /// </summary>
    private bool ClipboardSyncCanExchange
    {
        get
        {
            if (!_clipboardSync || _session.State != DesktopSessionState.Connected) return false;
            if (!RootPanel.IsVisible) return false;
            var host = Window.GetWindow(RootPanel);
            return host is { IsActive: true } && host.WindowState != WindowState.Minimized;
        }
    }

    /// <summary>
    /// Un pas de synchronisation : envoi du contenu local s'il a changé, puis,
    /// une seule fois après l'activation, lecture de référence du presse-papiers
    /// distant. Aucune relecture périodique : voir la remarque en tête de fichier.
    /// </summary>
    private async Task ClipboardSyncTickAsync()
    {
        if (_clipboardSyncBusy || !ClipboardSyncCanExchange) return;

        // Collage ou « Copier depuis » en cours : ils utilisent la même attente
        // de réponse côté connexion, il ne faut pas leur couper l'herbe sous le pied.
        if (_pasteBusy || !CopyFromRemoteButton.IsEnabled) return;

        _clipboardSyncBusy = true;
        try
        {
            if (_localPushPending)
            {
                _localPushPending = false;
                await PushLocalClipboardAsync();
            }
            else if (_remoteBaselinePending)
            {
                _remoteBaselinePending = false;
                await PollRemoteClipboardAsync(userCopied: false);
            }
        }
        finally
        {
            _clipboardSyncBusy = false;
        }
    }

    /// <summary>
    /// Un raccourci de copie vient de partir : l'application distante met un
    /// instant à remplir son presse-papiers, d'où une première lecture après
    /// une demi-seconde, et une seconde un peu plus tard si rien n'avait
    /// encore changé (poste lent, gros volume copié).
    /// </summary>
    private async void OnRemoteCopyShortcut()
    {
        if (!_clipboardSync) return;
        var generation = ++_copyReadGeneration;

        foreach (var delayMs in new[] { 500, 1500 })
        {
            await Task.Delay(delayMs);
            if (generation != _copyReadGeneration || !ClipboardSyncCanExchange) return;
            if (await ReadRemoteNowAsync(userCopied: true)) return;
        }
    }

    /// <summary>Relecture au départ de la session, s'il y a eu clic ou frappe depuis la précédente.</summary>
    private async Task ReadRemoteOnLeaveAsync()
    {
        if (!_clipboardSync || _session.State != DesktopSessionState.Connected) return;
        if (_session.InputCount == _inputCountAtRemoteRead) return;
        await ReadRemoteNowAsync(userCopied: false);
    }

    /// <summary>
    /// Une lecture du presse-papiers distant, si aucun autre échange n'est en
    /// cours. Renvoie vrai si un texte nouveau a été recopié en local.
    /// </summary>
    private async Task<bool> ReadRemoteNowAsync(bool userCopied)
    {
        if (_clipboardSyncBusy || _pasteBusy || !CopyFromRemoteButton.IsEnabled) return false;
        if (!_clipboardSync || _session.State != DesktopSessionState.Connected) return false;

        _clipboardSyncBusy = true;
        try
        {
            if (_localPushPending)
            {
                // Le contenu local passe d'abord : la lecture qui suit
                // vérifiera qu'il a pris.
                _localPushPending = false;
                await PushLocalClipboardAsync();
            }
            return await PollRemoteClipboardAsync(userCopied);
        }
        finally
        {
            _clipboardSyncBusy = false;
        }
    }

    private async Task OnLocalClipboardChangedAsync()
    {
        if (!_clipboardSync) return;

        var text = TryReadLocalClipboardText();
        if (string.IsNullOrEmpty(text)) return;

        // Écho de ce que l'on vient soi-même de recevoir de la machine.
        if (_remoteClipKnown is not null && SameClipboardText(text, _remoteClipKnown)) return;

        _localPushPending = true;
        await ClipboardSyncTickAsync();   // sans effet si la session n'est pas au premier plan
    }

    private async Task PushLocalClipboardAsync()
    {
        var text = TryReadLocalClipboardText();
        if (string.IsNullOrEmpty(text)) return;
        if (_remoteClipKnown is not null && SameClipboardText(text, _remoteClipKnown)) return;

        if (text.Length > MaxRemoteClipboardLength)
        {
            StatsText.Text = Strings.Desktop_ClipboardTooLarge;
            return;
        }

        try
        {
            await _connection.SetRemoteClipboardAsync(_node.Id, text);
            _remoteClipKnown = text;
            _remoteClipRebaseline = true;
            StatsText.Text = string.Format(Strings.Desktop_ClipboardToMachine, text.Length);
        }
        catch (Exception ex)
        {
            // Réessayé au pas suivant.
            _localPushPending = true;
            Log.Debug($"Synchronisation : envoi du presse-papiers impossible ({ex.Message})", "Bureau");
        }
    }

    /// <param name="userCopied">
    /// Lecture qui suit une copie de l'utilisateur : même sans référence
    /// connue, le contenu lu est recopié en local — c'est ce qu'il attend.
    /// </param>
    /// <returns>Vrai si un texte nouveau a été recopié en local.</returns>
    private async Task<bool> PollRemoteClipboardAsync(bool userCopied)
    {
        _inputCountAtRemoteRead = _session.InputCount;
        string remote;
        try
        {
            // Délai court : un presse-papiers distant vide (ou contenant une
            // image) ne reçoit aucune réponse de l'agent, ce n'est pas une erreur.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            remote = await _connection.GetRemoteClipboardAsync(_node.Id, timeout.Token);
        }
        catch
        {
            return false;
        }

        if (!_clipboardSync) return false;   // désactivée pendant l'attente

        // Première lecture : simple référence, pour ne pas écraser le
        // presse-papiers local à l'ouverture — sauf si l'utilisateur vient
        // justement de copier.
        if (_remoteClipKnown is null && !userCopied)
        {
            _remoteClipKnown = remote;
            return false;
        }

        // Lecture de contrôle après une écriture.
        if (_remoteClipRebaseline)
        {
            _remoteClipRebaseline = false;
            if (SameClipboardBeginning(remote, _remoteClipKnown!))
            {
                _remoteClipboardWritable = true;
                _remoteClipKnown = remote;
                return false;
            }
            if (!userCopied)
            {
                Log.Info($"{_node.Name} : le presse-papiers distant n'a pas pris le texte "
                       + "synchronisé (clipboardset désactivé sur le serveur ?).", "Bureau");
                _remoteClipKnown = remote;
                return false;
            }
            // Contenu différent juste après une copie de l'utilisateur : c'est
            // sa copie, elle est recopiée en local ci-dessous.
        }

        if (string.IsNullOrEmpty(remote)) return false;
        if (_remoteClipKnown is not null && SameClipboardText(remote, _remoteClipKnown)) return false;

        // Garde-fous, le texte arrivant sans action de l'utilisateur : taille
        // bornée comme dans l'autre sens, et pas de caractères de contrôle —
        // une machine hostile pourrait sinon y glisser des séquences qui, une
        // fois collées dans un terminal, piloteraient le shell d'une autre.
        if (remote.Length > MaxRemoteClipboardLength)
        {
            _remoteClipKnown = remote;
            StatsText.Text = string.Format(Strings.Desktop_RemoteClipboardTooLarge, remote.Length / 1024);
            return false;
        }
        // La référence garde le texte brut, pour que la relecture suivante ne
        // passe pas pour un nouveau changement.
        var local = WithoutControlCharacters(remote);

        // Le presse-papiers distant a changé : on le recopie en local. La
        // référence est mise à jour d'abord, pour que l'avis de changement
        // local qui va suivre soit reconnu comme un écho.
        var previous = _remoteClipKnown;
        _remoteClipKnown = remote;
        try
        {
            Clipboard.SetText(local);
            StatsText.Text = string.Format(Strings.Desktop_ClipboardFromMachine, local.Length);
            return true;
        }
        catch
        {
            // Presse-papiers local occupé par une autre application : la
            // prochaine copie ou le prochain départ de la session retentera.
            _remoteClipKnown = previous;
            _inputCountAtRemoteRead = -1;
            return false;
        }
    }

    /// <summary>Texte du presse-papiers local, sans message d'erreur (usage en tâche de fond).</summary>
    private static string? TryReadLocalClipboardText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Texte sans caractères de contrôle (tabulations et fins de ligne gardées).</summary>
    private static string WithoutControlCharacters(string text)
    {
        static bool Unwanted(char c) =>
            (c < 0x20 && c is not '\t' and not '\r' and not '\n') || (c >= 0x7F && c <= 0x9F);
        return text.Any(Unwanted) ? new string(text.Where(c => !Unwanted(c)).ToArray()) : text;
    }

    /// <summary>Égalité aux fins de ligne près : l'agent les normalise au passage.</summary>
    private static bool SameClipboardText(string a, string b) =>
        string.Equals(a.Replace("\r", ""), b.Replace("\r", ""), StringComparison.Ordinal);

    /// <summary>Comparaison du début seulement : l'agent peut tronquer un texte long.</summary>
    private static bool SameClipboardBeginning(string remote, string sent) =>
        SameBeginning(remote, sent);

    // MARK: - Écoute du presse-papiers local

    private const int WM_CLIPBOARDUPDATE = 0x031D;

    /// <summary>Parent des fenêtres « message seulement » : invisibles, sans barre des tâches.</summary>
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

    /// <summary>
    /// Fenêtre propre plutôt que celle de la session : en mode onglets, la
    /// fenêtre de la session n'est jamais créée, et la fenêtre hôte change au
    /// gré des déplacements d'onglets.
    /// </summary>
    private void StartClipboardListener()
    {
        if (_clipboardListener is not null) return;

        var parameters = new HwndSourceParameters("MeshControlClipboardListener")
        {
            ParentWindow = HWND_MESSAGE,
            WindowStyle = 0,
            Width = 0,
            Height = 0,
        };
        _clipboardListener = new HwndSource(parameters);
        _clipboardListener.AddHook(ClipboardListenerHook);

        if (!AddClipboardFormatListener(_clipboardListener.Handle))
        {
            Log.Warning("Écoute du presse-papiers local impossible "
                      + $"(erreur {Marshal.GetLastWin32Error()}) : seul le sens "
                      + "machine → poste sera synchronisé.", "Bureau");
        }
    }

    private void StopClipboardListener()
    {
        if (_clipboardListener is not { } listener) return;
        _clipboardListener = null;

        RemoveClipboardFormatListener(listener.Handle);
        listener.RemoveHook(ClipboardListenerHook);
        listener.Dispose();
    }

    private IntPtr ClipboardListenerHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam,
                                         ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE)
        {
            _localClipboardDebounce.Stop();
            _localClipboardDebounce.Start();
        }
        return IntPtr.Zero;
    }

    // MARK: - Apparence des interrupteurs

    /// <summary>
    /// Met en évidence un interrupteur actif, dans la barre d'outils et dans
    /// la barre flottante du plein écran.
    /// </summary>
    /// <param name="toolbarOffBackground">
    /// Fond au repos du bouton de barre d'outils, quand il diffère de celui
    /// du style (bouton intégré à un bloc segmenté) ; null pour le style.
    /// </param>
    private void SetToggleLook(Button toolbarButton, Button barButton, bool on,
                               Brush? toolbarOffBackground = null)
    {
        if (on)
        {
            toolbarButton.Background = (Brush)FindResource("AccentSoftBrush");
            toolbarButton.Foreground = (Brush)FindResource("AccentBrush");
            barButton.Background = ActiveOverlayBrush;
        }
        else
        {
            if (toolbarOffBackground is not null) toolbarButton.Background = toolbarOffBackground;
            else toolbarButton.ClearValue(BackgroundProperty);
            toolbarButton.ClearValue(ForegroundProperty);
            barButton.ClearValue(BackgroundProperty);
        }
    }

    /// <summary>Fond d'un interrupteur actif sur la barre sombre du plein écran.</summary>
    private static readonly Brush ActiveOverlayBrush = CreateFrozenBrush(0x59, 0x0A, 0x84, 0xFF);

    private static Brush CreateFrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
