using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using Point = System.Drawing.Point;
using Rectangle = System.Drawing.Rectangle;
using Font = System.Drawing.Font;
using FontStyle = System.Drawing.FontStyle;

namespace MeshControl.DocShots;

/// <summary>
/// Une zone à mettre en évidence sur une capture, avec son numéro éventuel.
/// Zone en coordonnées d'écran : celle d'un élément, ou une zone calculée
/// (<see cref="Ui.Union"/>) quand le conteneur n'est pas exposé à UI Automation.
/// </summary>
internal sealed record Highlight(Rect Bounds, int? Number = null, int Padding = 4,
                                 BadgeAt Badge = BadgeAt.TopLeft, bool Frame = true)
{
    public Highlight(AutomationElement Element, int? Number = null, int Padding = 4,
                     BadgeAt Badge = BadgeAt.TopLeft, bool Frame = true)
        : this(Element.Current.BoundingRectangle, Number, Padding, Badge, Frame) { }
}

/// <summary>
/// Place de la pastille numérotée : sur le coin haut gauche du cadre, ou
/// centrée dessous ou dessus, quand des éléments serrés (barre d'outils) se
/// recouvriraient sinon.
/// </summary>
internal enum BadgeAt { TopLeft, Below, Above }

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
        // Second contrôle, point par point : une fenêtre hors de l'ordre
        // ordinaire (écran de verrouillage, calque toujours au premier plan)
        // échappe au parcours ci-dessus, pas à WindowFromPoint.
        if (Native.ForegroundProcessId() != processId)
            throw new InvalidOperationException("capture d'écran refusée : Mesh Control n'est pas au premier plan (session verrouillée ?)");
        for (var i = 0; i < 7; i++)
            for (var j = 0; j < 7; j++)
            {
                var x = area.Left + 4 + (area.Width - 8) * i / 6;
                var y = area.Top + 4 + (area.Height - 8) * j / 6;
                if (Native.ProcessAt(x, y) != processId)
                    throw new InvalidOperationException(
                        $"capture d'écran refusée : le point ({x}, {y}) appartient à une autre application");
            }
        // La fenêtre elle-même par PrintWindow : bords et coins arrondis nets,
        // sans le liseré du cadre que Windows mêle à ce qui se trouve derrière.
        // Seules les zones des menus et listes ouvertes (fenêtres sans titre
        // du même processus) sont reprises de l'écran, dans le cadre.
        var (bmp, origin) = Window(hwnd);
        using (var g = Graphics.FromImage(bmp))
        {
            foreach (var popup in Native.VisibleWindowsOf(processId))
            {
                if (popup == hwnd || Native.TitleOf(popup).Length > 0) continue;
                Native.GetWindowRect(popup, out var p);
                var zone = Rectangle.Intersect(Rectangle.FromLTRB(p.Left, p.Top, p.Right, p.Bottom),
                                               Rectangle.Inflate(area, -1, -1));
                if (zone.Width <= 0 || zone.Height <= 0) continue;
                g.CopyFromScreen(zone.Location, new Point(zone.X - origin.X, zone.Y - origin.Y), zone.Size);
            }
        }
        return (bmp, origin);
    }

    /// <summary>Recadre une capture sur une zone de l'écran (avec une marge).</summary>
    public static Bitmap CropTo(Bitmap image, Point origin, Rect r, int margin = 12)
    {
        var crop = Rectangle.Intersect(
            new Rectangle((int)r.Left - origin.X - margin, (int)r.Top - origin.Y - margin,
                          (int)r.Width + 2 * margin, (int)r.Height + 2 * margin),
            new Rectangle(Point.Empty, image.Size));
        return image.Clone(crop, PixelFormat.Format32bppArgb);
    }

    /// <summary>
    /// Cadres arrondis et pastilles numérotées sur les éléments indiqués. Les
    /// cadres d'abord, les pastilles ensuite : un cadre voisin ne recouvre
    /// jamais un numéro.
    /// </summary>
    public static void Annotate(Bitmap image, Point origin, IEnumerable<Highlight> highlights)
    {
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var pen = new Pen(Accent, 3f);
        using var fill = new SolidBrush(Accent);
        using var outline = new Pen(Color.White, 1.5f);
        using var font = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);

        var list = highlights.ToList();
        RectangleF Area(Highlight h)
        {
            var b = h.Bounds;
            return new RectangleF((float)b.Left - origin.X - h.Padding, (float)b.Top - origin.Y - h.Padding,
                                  (float)b.Width + 2 * h.Padding, (float)b.Height + 2 * h.Padding);
        }

        foreach (var h in list.Where(h => h.Frame))
            using (var path = Rounded(Area(h), 6)) g.DrawPath(pen, path);

        foreach (var h in list)
        {
            if (h.Number is not { } n) continue;
            var r = Area(h);
            const float size = 22;
            var badge = h.Badge switch
            {
                BadgeAt.Below => new RectangleF(r.Left + r.Width / 2 - size / 2, r.Bottom + 4, size, size),
                BadgeAt.Above => new RectangleF(r.Left + r.Width / 2 - size / 2, r.Top - size - 4, size, size),
                _ => new RectangleF(r.Left - size / 2, r.Top - size / 2, size, size),
            };
            badge.X = Math.Clamp(badge.X, 1, image.Width - size - 1);
            badge.Y = Math.Clamp(badge.Y, 1, image.Height - size - 1);
            g.FillEllipse(fill, badge);
            g.DrawEllipse(outline, badge);
            var text = n.ToString();
            var measure = g.MeasureString(text, font);
            g.DrawString(text, font, Brushes.White,
                         badge.X + (size - measure.Width) / 2 + 0.5f, badge.Y + (size - measure.Height) / 2 + 0.5f);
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
