namespace MeshControl.Desktop;

/// <summary>Codes de touches virtuelles Windows utilisés par les raccourcis.</summary>
internal static class Vk
{
    public const byte Backspace = 0x08;
    public const byte Tab = 0x09;
    public const byte Enter = 0x0D;
    public const byte Shift = 0x10;
    public const byte Ctrl = 0x11;
    public const byte Alt = 0x12;
    public const byte Escape = 0x1B;
    public const byte Space = 0x20;
    public const byte End = 0x23;
    public const byte Home = 0x24;
    public const byte Left = 0x25;
    public const byte Up = 0x26;
    public const byte Right = 0x27;
    public const byte Down = 0x28;
    public const byte PrintScreen = 0x2C;
    public const byte Delete = 0x2E;
    public const byte LeftWin = 0x5B;
    // Touches de navigation que Windows produit lui-même pour les deux boutons
    // latéraux de la souris.
    public const byte BrowserBack = 0xA6;
    public const byte BrowserForward = 0xA7;
    public const byte F1 = 0x70;
    public const byte F2 = 0x71;
    public const byte F3 = 0x72;
    public const byte F4 = 0x73;
    public const byte F5 = 0x74;
    public const byte F11 = 0x7A;

    // Lettres et chiffres : le code VK correspond au caractère ASCII majuscule.
    public static byte Letter(char c) => (byte)char.ToUpperInvariant(c);
}

/// <summary>
/// Un raccourci envoyable à la machine distante : des modificateurs maintenus
/// pendant l'appui d'une touche.
/// </summary>
/// <param name="Label">Intitulé affiché dans le menu.</param>
/// <param name="Description">Ce que fait le raccourci sur la machine distante.</param>
/// <param name="Modifiers">Touches maintenues (Ctrl, Alt, Maj, Win).</param>
/// <param name="Key">Touche principale.</param>
/// <param name="Extended">Touche « étendue » (flèches, Suppr, pavé numérique…).</param>
public sealed record RemoteShortcut(
    string Label,
    string Description,
    byte[] Modifiers,
    byte Key,
    bool Extended = false);

/// <summary>
/// Catalogue des raccourcis proposés dans le menu du bureau à distance.
///
/// Note : le protocole KVM transporte des codes VK Windows. L'agent MeshCentral
/// sous Linux les retraduit vers X11/uinput, si bien que les combinaisons
/// courantes fonctionnent des deux côtés — mais la sémantique diffère (la touche
/// Win devient Super, etc.), d'où deux listes distinctes.
/// </summary>
public static class KeyboardShortcuts
{
    /// <summary>Raccourcis pertinents sur une machine Windows.</summary>
    public static readonly RemoteShortcut[] Windows =
    [
        new(Strings.Shortcut_MenuCtrlAltDel, Strings.Shortcut_SecurityScreen,
            [Vk.Ctrl, Vk.Alt], Vk.Delete, Extended: true),
        new("Alt + Tab", Strings.Shortcut_SwitchWindows,
            [Vk.Alt], Vk.Tab),
        new("Win", Strings.Shortcut_StartMenu,
            [], Vk.LeftWin),
        new("Win + D", Strings.Shortcut_ShowDesktop,
            [Vk.LeftWin], Vk.Letter('D')),
        new("Win + E", Strings.Shortcut_FileExplorer,
            [Vk.LeftWin], Vk.Letter('E')),
        new("Win + R", Strings.Shortcut_Run,
            [Vk.LeftWin], Vk.Letter('R')),
        new("Win + L", Strings.Shortcut_LockSession,
            [Vk.LeftWin], Vk.Letter('L')),
        new(Strings.Shortcut_MenuWinShiftS, Strings.Shortcut_SnippingTool,
            [Vk.LeftWin, Vk.Shift], Vk.Letter('S')),
        new("Alt + F4", Strings.Shortcut_CloseWindow,
            [Vk.Alt], Vk.F4),
        new(Strings.Shortcut_MenuCtrlShiftEsc, Strings.Shortcut_TaskManager,
            [Vk.Ctrl, Vk.Shift], Vk.Escape),
        new(Strings.Shortcut_MenuCtrlShiftN, Strings.Shortcut_NewFolder,
            [Vk.Ctrl, Vk.Shift], Vk.Letter('N')),
        new("F5", Strings.Shortcut_Refresh,
            [], Vk.F5),
        new("F11", Strings.Shortcut_FullScreen,
            [], Vk.F11),
    ];

    /// <summary>Raccourcis pertinents sur une machine Linux.</summary>
    public static readonly RemoteShortcut[] Linux =
    [
        new("Ctrl + Alt + T", Strings.Shortcut_OpenTerminal,
            [Vk.Ctrl, Vk.Alt], Vk.Letter('T')),
        new("Ctrl + Alt + F1", string.Format(Strings.Shortcut_SwitchToTty, 1),
            [Vk.Ctrl, Vk.Alt], Vk.F1),
        new("Ctrl + Alt + F2", string.Format(Strings.Shortcut_SwitchToTty, 2),
            [Vk.Ctrl, Vk.Alt], Vk.F2),
        new("Ctrl + Alt + F7", Strings.Shortcut_BackToGraphical,
            [Vk.Ctrl, Vk.Alt], 0x76 /* F7 */),
        new("Alt + Tab", Strings.Shortcut_SwitchWindows,
            [Vk.Alt], Vk.Tab),
        new("Super", Strings.Shortcut_Activities,
            [], Vk.LeftWin),
        new("Ctrl + Alt + L", Strings.Shortcut_LockSession,
            [Vk.Ctrl, Vk.Alt], Vk.Letter('L')),
        new("Alt + F2", Strings.Shortcut_RunCommand,
            [Vk.Alt], Vk.F2),
        new("Alt + F4", Strings.Shortcut_CloseWindow,
            [Vk.Alt], Vk.F4),
        new(Strings.Shortcut_MenuCtrlAltDel, Strings.Shortcut_LogoutDialog,
            [Vk.Ctrl, Vk.Alt], Vk.Delete, Extended: true),
        new("Ctrl + C", Strings.Shortcut_Interrupt,
            [Vk.Ctrl], Vk.Letter('C')),
        new("Ctrl + D", Strings.Shortcut_EndOfInput,
            [Vk.Ctrl], Vk.Letter('D')),
    ];

    /// <summary>Raccourcis d'édition, valables sur les deux systèmes.</summary>
    public static readonly RemoteShortcut[] Editing =
    [
        new("Ctrl + C", Strings.Common_Copy, [Vk.Ctrl], Vk.Letter('C')),
        new("Ctrl + V", Strings.Common_Paste, [Vk.Ctrl], Vk.Letter('V')),
        new("Ctrl + X", Strings.Shortcut_Cut, [Vk.Ctrl], Vk.Letter('X')),
        new("Ctrl + A", Strings.Shortcut_SelectAll, [Vk.Ctrl], Vk.Letter('A')),
        new("Ctrl + Z", Strings.Shortcut_Undo, [Vk.Ctrl], Vk.Letter('Z')),
        new("Ctrl + S", Strings.Common_Save, [Vk.Ctrl], Vk.Letter('S')),
        new(Strings.Shortcut_Esc, Strings.Shortcut_Esc, [], Vk.Escape),
    ];
}
