using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using MeshControl.Core;

namespace MeshControl.UI;

/// <summary>
/// Ligne d'appareil affichée dans la liste.
///
/// Implémente INotifyPropertyChanged : la liste étant mise à jour en place
/// (et non reconstruite) à chaque événement serveur, seules les valeurs
/// réellement modifiées sont redessinées. Sans cela, la position de défilement
/// et l'état des dossiers seraient perdus en continu.
/// </summary>
public sealed class DeviceRow : INotifyPropertyChanged
{
    public DeviceRow(MeshNode node, string groupName, bool isFavorite = false)
    {
        Node = node;
        RealGroupName = groupName;
        _groupName = groupName;
        _isFavorite = isFavorite;
        CaptureState();
    }

    public MeshNode Node { get; }

    /// <summary>Dossier réel de la machine (conservé même en section virtuelle).</summary>
    public string RealGroupName { get; }

    private string _groupName;
    /// <summary>
    /// Nom du groupe affiché. Les favoris et les machines récentes sont placés
    /// dans des sections virtuelles, en tête de liste.
    /// </summary>
    public string GroupName
    {
        get => _groupName;
        set => Set(ref _groupName, value);
    }

    private bool _isFavorite;
    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (Set(ref _isFavorite, value))
            {
                Notify(nameof(FavoriteGlyph));
                Notify(nameof(FavoriteColor));
            }
        }
    }

    public string Name => Node.Name;
    public bool IsOnline => Node.IsOnline;

    /// <summary>Une machine, pas un en-tête de dossier (voir GroupHeaderRow).</summary>
    public bool IsHeader => false;

    // État affiché lors du dernier rafraîchissement. Indispensable : Node est
    // modifié en place par la connexion, donc comparer Node à lui-même ne
    // révélerait jamais de changement.
    private bool _shownOnline;
    private string _shownName = "";
    private string? _shownOsDescription;
    private DateTime? _shownLastConnect;
    private string? _shownIp;
    private string _shownSessions = "";

    /// <summary>Mémorise l'état courant comme étant celui affiché.</summary>
    public void CaptureState()
    {
        _shownOnline = Node.IsOnline;
        _shownName = Node.Name;
        _shownOsDescription = Node.OsDescription;
        _shownLastConnect = Node.LastConnect;
        _shownIp = Node.Ip;
        _shownSessions = SessionsSignature();
    }

    private string SessionsSignature() => string.Join("|", Node.Sessions.Select(s => $"{s.User}:{s.Kind}"));

    /// <summary>Vrai si l'état en ligne a changé depuis le dernier affichage.</summary>
    public bool OnlineStateChanged => _shownOnline != Node.IsOnline;

    /// <summary>Vrai si les sessions MeshCentral ont changé (filtre « En session »).</summary>
    public bool SessionsChanged => _shownSessions != SessionsSignature();

    /// <summary>Vrai si le nom a changé (le tri en dépend).</summary>
    public bool NameChanged => !string.Equals(_shownName, Node.Name, StringComparison.Ordinal);

    /// <summary>
    /// Rafraîchit les propriétés dérivées de l'état du nœud, si elles ont
    /// réellement changé. Notifier inutilement ferait travailler WPF pour rien
    /// à chaque événement serveur.
    /// </summary>
    public void RefreshFromNode()
    {
        if (OnlineStateChanged)
        {
            Notify(nameof(IsOnline));
            Notify(nameof(StatusBrush));
            Notify(nameof(StatusLabel));
            Notify(nameof(BadgeBackground));
            Notify(nameof(BadgeForeground));
            // Le libellé dépend aussi de l'état : « Connecté » quand en ligne.
            Notify(nameof(LastSeenLabel));
            // Les actions proposées au survol aussi : se connecter ou réveiller.
            Notify(nameof(RemoteActionsVisibility));
            Notify(nameof(RdpActionVisibility));
            Notify(nameof(WakeActionVisibility));
            Notify(nameof(WatchIndicatorVisibility));
            Notify(nameof(StatusDotVisibility));
        }
        if (OnlineStateChanged || _shownLastConnect != Node.LastConnect || SessionsChanged)
        {
            Notify(nameof(StatusKind));
            Notify(nameof(StatusTooltip));
            Notify(nameof(PresenceText));
            Notify(nameof(PresenceShort));
            Notify(nameof(PresenceColor));
        }
        if (_shownLastConnect != Node.LastConnect) Notify(nameof(LastSeenLabel));
        if (NameChanged) Notify(nameof(Name));
        if (!string.Equals(_shownOsDescription, Node.OsDescription, StringComparison.Ordinal))
        {
            Notify(nameof(Subtitle));
            Notify(nameof(OsDisplay));
            Notify(nameof(OsGlyph));
            Notify(nameof(OsGlyphColor));
            Notify(nameof(OsGlyphBackground));
        }
        if (!string.Equals(_shownIp, Node.Ip, StringComparison.Ordinal))
        {
            Notify(nameof(Subtitle));
            Notify(nameof(IpText));
        }
        if (OnlineStateChanged || _shownSessions != SessionsSignature())
        {
            Notify(nameof(SessionLabel));
            Notify(nameof(SessionTooltip));
            Notify(nameof(SessionVisibility));
            Notify(nameof(SessionInitials));
            Notify(nameof(SessionAvatarBackground));
            Notify(nameof(SessionAvatarForeground));
        }

        CaptureState();
    }

    /// <summary>Étoile affichée à droite : pleine si favori, creuse sinon.</summary>
    public string FavoriteGlyph => IsFavorite ? "★" : "☆";
    public string FavoriteColor => Palette.Adapt(IsFavorite ? "#FFB300" : "#C7C7CC");

    /// <summary>Nom du dossier préfixé de son pictogramme, pour l'affichage.</summary>
    public string GroupLabel => $"📁 {RealGroupName}";

    /// <summary>
    /// Vrai pour une copie affichée parmi les dernières connexions de la
    /// recherche rapide.
    /// </summary>
    public bool IsRecent { get; init; }

    private bool _isPicked;
    /// <summary>
    /// Cochée dans la recherche rapide, pour une action sur plusieurs machines.
    /// Propre à la palette ouverte : remis à faux à sa fermeture.
    /// </summary>
    public bool IsPicked { get => _isPicked; set => Set(ref _isPicked, value); }

    /// <summary>Légende de la recherche rapide : dossier, précédé de « Récente ».</summary>
    public string PaletteCaption => IsRecent ? string.Format(Strings.Device_RecentCaption, GroupLabel) : GroupLabel;

    /// <summary>
    /// Pictogramme selon la famille d'OS. On utilise des symboles Unicode
    /// géométriques (et non des emoji récents comme 🪟, mal rendus par les polices
    /// WPF par défaut) : ils s'affichent correctement partout et évitent
    /// d'embarquer des logos sous licence.
    /// </summary>
    public string OsGlyph => Node.OsFamily switch
    {
        OSFamily.Windows => "▤",
        OSFamily.Linux => "◈",
        OSFamily.MacOS => "◉",
        OSFamily.Mobile => "▯",
        _ => "▣",
    };

    /// <summary>Teinte de la pastille d'icône, pour distinguer les OS d'un coup d'œil.</summary>
    public string OsGlyphColor => Palette.Adapt(Node.OsFamily switch
    {
        OSFamily.Windows => "#0A84FF",
        OSFamily.Linux => "#F0883E",
        OSFamily.MacOS => "#8E8E93",
        OSFamily.Mobile => "#30B0C7",
        _ => "#8A8A8E",
    });

    /// <summary>
    /// Fond de la pastille, dans la même teinte que le pictogramme mais très
    /// délavée. Un gris identique pour tous obligeait à lire le pictogramme pour
    /// distinguer les familles ; la couleur du fond, elle, se saisit sans
    /// lecture, et reste assez pâle pour ne pas disputer l'attention au nom de
    /// la machine.
    /// </summary>
    public string OsGlyphBackground => Palette.Adapt(Node.OsFamily switch
    {
        OSFamily.Windows => "#E8F2FE",
        OSFamily.Linux => "#FDF0E6",
        OSFamily.MacOS => "#F0F0F2",
        OSFamily.Mobile => "#E3F5F8",
        _ => "#F0F0F2",
    });

    public string StatusBrush => Palette.Adapt(IsOnline ? "#34C759" : "#C7C7CC");
    public string StatusLabel => IsOnline ? Strings.SysInfo_Online : Strings.SysInfo_Offline;

    /// <summary>
    /// Dernière présence, en durée relative. Vide pour une machine en ligne :
    /// le badge « En ligne » le dit déjà, et le répéter alourdirait la ligne.
    /// </summary>
    public string LastSeenLabel => IsOnline ? "" : Node.LastSeenLabel;
    public string BadgeBackground => Palette.Adapt(IsOnline ? "#E4F8E8" : "#EFEFF4");
    public string BadgeForeground => Palette.Adapt(IsOnline ? "#248A3D" : "#8A8A8E");

    /// <summary>
    /// Système, puis adresse IP : celle-ci sert à reconnaître un poste d'un
    /// coup d'œil, ou à le joindre par d'autres moyens.
    /// </summary>
    public string Subtitle
    {
        get
        {
            var system = string.IsNullOrEmpty(Node.OsDescription) ? Strings.SysInfo_NoOs : Node.OsDescription!;
            return string.IsNullOrEmpty(Node.Ip) ? system : $"{system} · {Node.Ip}";
        }
    }

    // MARK: - Utilisateurs MeshCentral connectés

    /// <summary>
    /// Nom de l'utilisateur connecté à MeshCentral avec cette application.
    /// Ses propres sessions s'affichent « vous » : on reconnaît d'un coup d'œil
    /// une machine déjà ouverte, et on distingue celles où un collègue travaille.
    /// </summary>
    public static string? CurrentUserName { get; set; }

    /// <summary>
    /// Utilisateurs ayant une session ouverte, chacun avec ses types de session.
    /// IsMe repère le compte de cette application : c'est lui, et non le texte
    /// affiché (« vous », « you »), qui décide de l'ordre et des couleurs.
    /// </summary>
    private List<(string User, bool IsMe, string Name, List<string> Kinds)> SessionUsers()
        => Node.Sessions
            .GroupBy(s => s.UserName, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var isMe = IsCurrentUser(g.Key);
                return (User: g.Key, IsMe: isMe, Name: isMe ? Strings.Device_You : g.Key,
                        Kinds: g.Select(s => s.KindLabel).Distinct().ToList());
            })
            // Les collègues avant soi : c'est leur présence qu'il importe de voir.
            .OrderBy(u => u.IsMe)
            .ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static bool IsCurrentUser(string user)
        => CurrentUserName is { } me && string.Equals(user, me, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Premier utilisateur MeshCentral connecté, suivi du nombre des autres.
    /// On le regarde avant de prendre la main : un collègue est-il déjà dessus ?
    /// </summary>
    public string SessionLabel
    {
        get
        {
            var users = SessionUsers();
            if (users.Count == 0) return "";
            return users.Count > 1 ? $"{users[0].Name} +{users.Count - 1}" : users[0].Name;
        }
    }

    /// <summary>
    /// Initiales du premier utilisateur connecté, pour la pastille ronde :
    /// « david.chiesa » ou « dchiesa » donnent « DC ». Suivies de « +N » quand
    /// plusieurs utilisateurs sont dessus.
    /// </summary>
    public string SessionInitials
    {
        get
        {
            var users = SessionUsers();
            if (users.Count == 0) return "";
            var initials = InitialsOf(users[0].IsMe ? CurrentUserName ?? users[0].User : users[0].User);
            return users.Count > 1 ? $"{initials}+{users.Count - 1}" : initials;
        }
    }

    private static string InitialsOf(string name)
    {
        var parts = name.Split(['.', '_', '-', ' ', '@'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2) return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        var single = parts.Length == 1 ? parts[0] : name;
        return single.Length >= 2 ? single[..2].ToUpperInvariant() : single.ToUpperInvariant();
    }

    /// <summary>Vous : bleu ; un collègue : orange, pour qu'on le remarque avant de prendre la main.</summary>
    private bool SessionIsMine => SessionUsers() is { Count: > 0 } users && users[0].IsMe && users.Count == 1;

    public string SessionAvatarBackground => Palette.Adapt(SessionIsMine ? "#E8F2FE" : "#FFF4E5");
    public string SessionAvatarForeground => Palette.Adapt(SessionIsMine ? "#0A84FF" : "#B25E09");

    public string SessionTooltip
    {
        get
        {
            var users = SessionUsers();
            return users.Count == 0
                ? ""
                : Strings.Device_SessionsTooltip + "\n"
                  + string.Join("\n", users.Select(u => $"{u.Name} — {string.Join(", ", u.Kinds)}"));
        }
    }

    /// <summary>
    /// Seulement en ligne : les sessions d'une machine éteinte sont forcément
    /// refermées, même si le serveur n'en a pas encore reçu la fin.
    /// </summary>
    public Visibility SessionVisibility =>
        IsOnline && Node.Sessions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    // MARK: - Actions au survol

    /// <summary>Bureau, terminal et fichiers passent par l'agent : machine joignable requise.</summary>
    public Visibility RemoteActionsVisibility =>
        Node is { IsOnline: true, HasAgent: true } ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Un tunnel RDP vers la machine est mémorisé : bouton RDP au survol.</summary>
    public Visibility RdpActionVisibility =>
        Node is { IsOnline: true, HasAgent: true } && SavedTunnelStore.RdpFor(Node.Id) is not null
            ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>La liste des tunnels mémorisés a changé.</summary>
    public void RefreshSavedRdp() => Notify(nameof(RdpActionVisibility));

    /// <summary>Une machine éteinte n'a qu'une action utile : la réveiller.</summary>
    public Visibility WakeActionVisibility =>
        IsOnline ? Visibility.Collapsed : Visibility.Visible;

    // MARK: - Alerte de retour en ligne

    private bool _isWatched;
    /// <summary>Une notification est attendue au retour en ligne de la machine.</summary>
    public bool IsWatched
    {
        get => _isWatched;
        set
        {
            if (Set(ref _isWatched, value))
            {
                Notify(nameof(WatchGlyph));
                Notify(nameof(WatchTooltip));
                Notify(nameof(WatchIndicatorVisibility));
                Notify(nameof(StatusDotVisibility));
            }
        }
    }

    /// <summary>Cloche pour poser l'alerte, cloche barrée pour la retirer.</summary>
    public string WatchGlyph => IsWatched ? "" : "";

    public string WatchTooltip => IsWatched
        ? Strings.Device_UnwatchOne
        : Strings.Device_WatchOneTooltip;

    public Visibility WatchIndicatorVisibility =>
        IsWatched && !IsOnline ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Le point d'état cède la place à la cloche quand une alerte est posée.</summary>
    public Visibility StatusDotVisibility =>
        IsWatched && !IsOnline ? Visibility.Collapsed : Visibility.Visible;

    // MARK: - État et présence

    /// <summary>Au-delà, une machine hors ligne est dite inactive.</summary>
    private static readonly TimeSpan InactiveAfter = TimeSpan.FromDays(30);

    /// <summary>
    /// État résumé en un seul point (voir le style StatusDot) : en ligne, en
    /// session (un utilisateur MeshCentral est dessus), hors ligne, ou inactive
    /// (hors ligne depuis plus de 30 jours).
    /// </summary>
    public string StatusKind => IsOnline
        ? (Node.Sessions.Count > 0 ? "Session" : "Online")
        : Node.LastConnect is { } seen && DateTime.Now - seen > InactiveAfter ? "Inactive" : "Offline";

    public string StatusTooltip => StatusKind switch
    {
        "Session" => Strings.Device_StatusSession,
        "Online" => Strings.SysInfo_Online,
        "Inactive" => string.Format(Strings.Device_StatusInactive, Node.LastSeenLabel),
        _ => string.Format(Strings.Device_StatusOffline, Node.LastSeenLabel),
    };

    /// <summary>Dernière présence, en clair (« il y a 3 j »), ou « en ligne ».</summary>
    public string PresenceText => IsOnline ? Strings.Device_PresenceOnline : Node.LastSeenLabel;

    /// <summary>Dernière présence en abrégé, pour la colonne « Vu ».</summary>
    public string PresenceShort
    {
        get
        {
            if (IsOnline) return Strings.Device_PresenceOnline;
            if (Node.LastConnect is not { } seen) return "—";
            var span = DateTime.Now - seen;
            if (span.TotalHours < 1) return string.Format(Strings.Device_PresenceMinutes, Math.Max(1, (int)span.TotalMinutes));
            if (span.TotalDays < 1) return string.Format(Strings.Device_PresenceHours, (int)span.TotalHours);
            if (span.TotalDays < 31) return string.Format(Strings.Device_PresenceDays, (int)span.TotalDays);
            if (span.TotalDays < 365) return string.Format(Strings.Device_PresenceMonths, (int)(span.TotalDays / 30));
            var years = (int)(span.TotalDays / 365);
            return string.Format(years > 1 ? Strings.Device_PresenceYears_Other : Strings.Device_PresenceYears_One, years);
        }
    }

    /// <summary>
    /// La présence vieillit en couleur : vert en ligne, gris récent, orange
    /// au-delà de 30 jours, pâle au-delà de 6 mois. Les postes oubliés
    /// ressortent sans qu'on lise les dates.
    /// </summary>
    public string PresenceColor
    {
        get
        {
            if (IsOnline) return Palette.Adapt("#248A3D");
            if (Node.LastConnect is not { } seen) return Palette.Adapt("#8A8A8E");
            var days = (DateTime.Now - seen).TotalDays;
            return Palette.Adapt(days > 180 ? "#C7C7CC" : days > InactiveAfter.TotalDays ? "#B25E09" : "#8A8A8E");
        }
    }

    /// <summary>Système sans le préfixe « Microsoft », pour la colonne Système.</summary>
    public string OsDisplay
    {
        get
        {
            var os = Node.OsDescription;
            if (string.IsNullOrEmpty(os)) return "—";
            return os.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase) ? os[10..] : os;
        }
    }

    public string IpText => Node.Ip ?? "";

    // MARK: - Notification de changement

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Notify(name);
        return true;
    }
}
