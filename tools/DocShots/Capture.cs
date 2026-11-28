using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Automation;

namespace MeshControl.DocShots;

/// <summary>Une zone à mettre en évidence sur une capture, avec son numéro éventuel.</summary>
internal sealed record Highlight(AutomationElement Element, int? Number = null, int Padding = 4);

/// <summary>
/// Captures d'écran : une fenêtre seule (PrintWindow, indépendant de ce qui
/// la recouvre), ou la zone de l'écran qu'occupe la fenêtre avec ses menus
/// ouverts (les menus et listes déroulantes sont des fenêtres à part).
/// </summary>
internal static class Capture
{
    private static readonly Color Accent = Color.FromArgb(229, 72, 77);

    /// <summary>Fenêtre seule, cadre visible uniquement.</summary>
    public static (Bitmap Image, Point Origin) Window(IntPtr hwnd)
    {
        Native.GetWindowRect(hwnd, out var rect);
        using var full = new Bitmap(rect.Right - rect.Left, rect.Bottom - rect.Top, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(full))
        {
            var hdc = g.GetHdc();
            Native.PrintWindow(hwnd, hdc, 2);   // PW_RENDERFULLCONTENT
            g.ReleaseHdc(hdc);
        }
        var frame = Native.FrameOf(hwnd);
        var crop = new Rectangle(frame.Left - rect.Left, frame.Top - rect.Top, frame.Right - frame.Left, frame.Bottom - frame.Top);
        return (full.Clone(crop, PixelFormat.Format32bppArgb), new Point(frame.Left, frame.Top));
    }

    /// <summary>
    /// Zone de l'écran occupée par la fenêtre, avec ce qui s'ouvre par-dessus
    /// (menus, listes déroulantes, survol). Jamais au-delà du cadre de la
    /// fenêtre : rien d'autre de l'écran ne doit apparaître. Refuse la capture
    /// si la fenêtre d'une autre application recouvre la zone.
    /// </summary>
    public static (Bitmap Image, Point Origin) WindowWithPopups(IntPtr hwnd, int processId)
    {
        var frame = Native.FrameOf(hwnd);
        var area = Rectangle.FromLTRB(frame.Left, frame.Top, frame.Right, frame.Bottom);
        var foreign = Native.ForeignWindowsAbove(hwnd, area, processId);
        if (foreign.Count > 0)
            throw new InvalidOperationException(
                $"capture d'écran refusée : {foreign.Count} fenêtre(s) d'une autre application recouvre(nt) la zone");
        var bmp = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
        return (bmp, area.Location);
    }

    /// <summary>Recadre une capture sur la zone d'un élément (avec une marge).</summary>
    public static Bitmap CropTo(Bitmap image, Point origin, AutomationElement element, int margin = 12)
    {
        var r = element.Current.BoundingRectangle;
        var crop = Rectangle.Intersect(
            new Rectangle((int)r.Left - origin.X - margin, (int)r.Top - origin.Y - margin,
                          (int)r.Width + 2 * margin, (int)r.Height + 2 * margin),
            new Rectangle(Point.Empty, image.Size));
        return image.Clone(crop, PixelFormat.Format32bppArgb);
    }

    /// <summary>Cadres arrondis et pastilles numérotées sur les éléments indiqués.</summary>
    public static void Annotate(Bitmap image, Point origin, IEnumerable<Highlight> highlights)
    {
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var pen = new Pen(Accent, 3f);
        using var fill = new SolidBrush(Accent);
        using var font = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);

        foreach (var h in highlights)
        {
            var b = h.Element.Current.BoundingRectangle;
            var r = new RectangleF((float)b.Left - origin.X - h.Padding, (float)b.Top - origin.Y - h.Padding,
                                   (float)b.Width + 2 * h.Padding, (float)b.Height + 2 * h.Padding);
            using (var path = Rounded(r, 6)) g.DrawPath(pen, path);

            if (h.Number is { } n)
            {
                const float size = 22;
                var badge = new RectangleF(r.Left - size / 2, r.Top - size / 2, size, size);
                badge.X = Math.Max(1, badge.X);
                badge.Y = Math.Max(1, badge.Y);
                g.FillEllipse(fill, badge);
                var text = n.ToString();
                var measure = g.MeasureString(text, font);
                g.DrawString(text, font, Brushes.White,
                             badge.X + (size - measure.Width) / 2 + 0.5f, badge.Y + (size - measure.Height) / 2 + 0.5f);
            }
        }
    }

    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>PNG sans métadonnées : System.Drawing n'écrit ni EXIF ni chemin d'origine.</summary>
    public static void Save(Bitmap image, string path)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        image.Save(path, ImageFormat.Png);
    }
}
