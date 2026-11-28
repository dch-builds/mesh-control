using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MeshControl.DocShots;

/// <summary>Appels Win32 : fenêtres, premier plan, souris, clavier.</summary>
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr param);

    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int max);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int dx, int dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT rect, int size);

    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    public static extern int DwmGetWindowAttributeInt(IntPtr hwnd, int attribute, out int value, int size);

    /// <summary>Processus propriétaire de la fenêtre au premier plan.</summary>
    public static int ForegroundProcessId()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        return (int)pid;
    }

    public const uint MouseLeftDown = 0x02, MouseLeftUp = 0x04, MouseRightDown = 0x08, MouseRightUp = 0x10;

    /// <summary>
    /// Fenêtres d'autres applications visibles au-dessus de la fenêtre donnée
    /// et qui recouvrent la zone : une capture d'écran les montrerait.
    /// </summary>
    public static List<string> ForeignWindowsAbove(IntPtr hwnd, System.Drawing.Rectangle area, int processId)
    {
        var found = new List<string>();
        for (var h = GetWindow(hwnd, 3 /* GW_HWNDPREV */); h != IntPtr.Zero; h = GetWindow(h, 3))
        {
            if (!IsWindowVisible(h)) continue;
            GetWindowThreadProcessId(h, out var pid);
            if (pid == processId) continue;
            if (DwmGetWindowAttributeInt(h, 14 /* DWMWA_CLOAKED */, out var cloaked, sizeof(int)) == 0 && cloaked != 0) continue;
            var r = FrameOf(h);
            var rect = System.Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            if (rect.Width <= 0 || rect.Height <= 0 || !rect.IntersectsWith(area)) continue;
            found.Add(TitleOf(h));
        }
        return found;
    }

    /// <summary>Coordonnées physiques partout : captures, UI Automation et souris concordent.</summary>
    public static void BecomeDpiAware() => SetProcessDpiAwarenessContext(new IntPtr(-4));

    public static List<IntPtr> VisibleWindowsOf(int processId)
    {
        var list = new List<IntPtr>();
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out var pid);
            if (pid == processId && IsWindowVisible(h)) list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static string TitleOf(IntPtr hwnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    /// <summary>Cadre visible de la fenêtre (sans l'ombre invisible de Windows 10/11).</summary>
    public static RECT FrameOf(IntPtr hwnd)
    {
        if (DwmGetWindowAttribute(hwnd, 9, out var frame, Marshal.SizeOf<RECT>()) == 0) return frame;
        GetWindowRect(hwnd, out var rect);
        return rect;
    }

    /// <summary>
    /// Premier plan, malgré le verrou de Windows : un appui sur Alt autorise
    /// le processus à changer la fenêtre active.
    /// </summary>
    public static void BringToFront(IntPtr hwnd)
    {
        ShowWindow(hwnd, 9);   // SW_RESTORE
        keybd_event(0x12, 0, 0, UIntPtr.Zero);
        keybd_event(0x12, 0, 2, UIntPtr.Zero);
        SetForegroundWindow(hwnd);
    }

    public static void Click(int x, int y, bool right = false)
    {
        SetCursorPos(x, y);
        System.Threading.Thread.Sleep(80);
        mouse_event(right ? MouseRightDown : MouseLeftDown, 0, 0, 0, UIntPtr.Zero);
        mouse_event(right ? MouseRightUp : MouseLeftUp, 0, 0, 0, UIntPtr.Zero);
    }
}
