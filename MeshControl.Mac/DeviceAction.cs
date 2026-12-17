namespace MeshControl.Mac;

// Portage de UI/DeviceAction.cs (version Windows), à l'identique.

/// <summary>
/// Les actions applicables à une machine. Partagées entre le menu contextuel de
/// la liste et la palette de recherche rapide, pour que les deux proposent
/// exactement les mêmes possibilités.
/// </summary>
public enum DeviceAction
{
    Desktop,
    Terminal,
    Files,
    SendFiles,
    Ssh,
    Wake,
    Reboot,
    Sleep,
    PowerOff,
    Processes,
    OpenUrl,
    Tunnel,
    Rdp,
    ToggleFavorite,
    Share,
    Rename,
    CopyName,
    SystemInfo,
    WebPage,
}

/// <summary>
/// Description d'une action pour l'affichage : libellé, symbole et conditions de
/// disponibilité. Une seule table décrit le menu et la palette.
/// </summary>
public sealed record DeviceActionInfo(
    DeviceAction Action,
    string Glyph,
    string Label,
    string Detail)
{
    /// <summary>
    /// Ordre d'apparition dans la palette. Le bureau à distance d'abord : c'est
    /// l'action attendue dans la grande majorité des cas.
    /// </summary>
    public static readonly IReadOnlyList<DeviceActionInfo> All = new[]
    {
        new DeviceActionInfo(DeviceAction.Desktop, "🖥", Strings.Common_RemoteDesktop,
            Strings.Device_ActionDesktopDetail),
        new DeviceActionInfo(DeviceAction.Terminal, "▶", Strings.Common_Terminal,
            Strings.Main_MenuTerminalTooltip),
        new DeviceActionInfo(DeviceAction.Files, "📁", Strings.Common_Files,
            Strings.Main_MenuFilesTooltip),
        new DeviceActionInfo(DeviceAction.SendFiles, "📤", Strings.Main_SendFiles,
            Strings.Main_MenuSendFilesTooltip),
        new DeviceActionInfo(DeviceAction.Ssh, "▶", Strings.Ssh_Terminal,
            Strings.Device_ActionSshDetail),
        new DeviceActionInfo(DeviceAction.WebPage, "🌐", Strings.Device_ActionWebPage,
            Strings.Device_ActionWebPageDetail),
        new DeviceActionInfo(DeviceAction.SystemInfo, "ℹ", Strings.Common_SystemInfo,
            Strings.Main_MenuInfoTooltip),
        new DeviceActionInfo(DeviceAction.Processes, "⚙", Strings.Common_Processes,
            Strings.Device_ActionProcessesDetail),
        new DeviceActionInfo(DeviceAction.OpenUrl, "🔗", Strings.Device_ActionOpenUrl,
            Strings.Device_ActionOpenUrlDetail),
        new DeviceActionInfo(DeviceAction.Tunnel, "⇄", Strings.Device_ActionTunnel,
            Strings.Device_ActionTunnelDetail),
        new DeviceActionInfo(DeviceAction.Rdp, "🖥", Strings.Tunnel_KindRdp,
            Strings.Device_ActionRdpDetail),
        new DeviceActionInfo(DeviceAction.Wake, "⏻", Strings.Common_WakeUp,
            Strings.Device_ActionWakeDetail),
        new DeviceActionInfo(DeviceAction.Reboot, "↻", Strings.Common_Restart,
            Strings.Device_ActionRestartDetail),
        new DeviceActionInfo(DeviceAction.Sleep, "☾", Strings.Common_Sleep,
            Strings.Device_ActionSleepDetail),
        new DeviceActionInfo(DeviceAction.PowerOff, "⏼", Strings.Common_ShutDown,
            Strings.Device_ActionShutDownDetail),
        new DeviceActionInfo(DeviceAction.ToggleFavorite, "★", Strings.List_Favorites,
            Strings.Device_ActionFavoritesDetail),
        new DeviceActionInfo(DeviceAction.Share, "🔑", Strings.Device_ActionShare,
            Strings.Device_ActionShareDetail),
        new DeviceActionInfo(DeviceAction.Rename, "✏", Strings.Common_Rename,
            Strings.Main_MenuRenameTooltip),
        new DeviceActionInfo(DeviceAction.CopyName, "📋", Strings.Main_CopyName,
            Strings.Device_ActionCopyNameDetail),
    };

    /// <summary>
    /// Action possible sur plusieurs machines à la fois : ouverture groupée
    /// de sessions et actions de la barre de sélection. Sert à la recherche
    /// rapide quand plusieurs machines y sont cochées.
    /// </summary>
    public bool AppliesToMany => Action is DeviceAction.Desktop or DeviceAction.Terminal
        or DeviceAction.Files or DeviceAction.SendFiles or DeviceAction.Wake
        or DeviceAction.Reboot or DeviceAction.Sleep or DeviceAction.PowerOff
        or DeviceAction.ToggleFavorite or DeviceAction.CopyName;

    /// <summary>
    /// Mots-clés supplémentaires pour la recherche : on veut retrouver « Bureau
    /// à distance » en tapant « rdp » ou « écran ». Ils suivent la langue de
    /// l'interface, comme les libellés qu'ils complètent.
    /// </summary>
    public string Keywords => Action switch
    {
        DeviceAction.Desktop => Strings.Device_Keywords_Desktop,
        DeviceAction.Terminal => Strings.Device_Keywords_Terminal,
        DeviceAction.Files => Strings.Device_Keywords_Files,
        DeviceAction.SendFiles => Strings.Device_Keywords_SendFiles,
        DeviceAction.Ssh => "ssh terminal secure shell",
        DeviceAction.WebPage => Strings.Device_Keywords_WebPage,
        DeviceAction.SystemInfo => Strings.Device_Keywords_SystemInfo,
        DeviceAction.Processes => Strings.Device_Keywords_Processes,
        DeviceAction.OpenUrl => Strings.Device_Keywords_OpenUrl,
        DeviceAction.Tunnel => Strings.Device_Keywords_Tunnel,
        DeviceAction.Rdp => Strings.Device_Keywords_Rdp,
        DeviceAction.Wake => Strings.Device_Keywords_Wake,
        DeviceAction.Reboot => Strings.Device_Keywords_Restart,
        DeviceAction.Sleep => Strings.Device_Keywords_Sleep,
        DeviceAction.PowerOff => Strings.Device_Keywords_ShutDown,
        DeviceAction.ToggleFavorite => Strings.Device_Keywords_Favorites,
        DeviceAction.Share => Strings.Device_Keywords_Share,
        DeviceAction.Rename => Strings.Device_Keywords_Rename,
        DeviceAction.CopyName => Strings.Device_Keywords_CopyName,
        _ => "",
    };
}
