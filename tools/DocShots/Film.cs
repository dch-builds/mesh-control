using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Font = System.Drawing.Font;
using FontStyle = System.Drawing.FontStyle;
using Point = System.Drawing.Point;
using Rectangle = System.Drawing.Rectangle;

namespace MeshControl.DocShots;

/// <summary>
/// Enregistrement d'une animation : la zone d'une fenêtre de Mesh Control,
/// capturée une quinzaine de fois par seconde.
///
/// Chaque image est composée à partir des seules fenêtres visibles du
/// processus de Mesh Control — la fenêtre enregistrée, puis, dans l'ordre de
/// superposition, ce qui s'ouvre par-dessus (menus, palette, info-bulles,
/// fenêtres de session) — chacune capturée par PrintWindow et placée à sa
/// position. Rien d'une autre application ne peut donc y figurer. La copie
/// d'écran ne sert qu'en dernier recours, pour une fenêtre que PrintWindow
/// rendrait vide, et avec les protections des captures fixes (Mesh Control
/// au premier plan, aucune autre fenêtre par-dessus, contrôle point par point).
///
/// PrintWindow ne montre pas le curseur : un curseur flèche est dessiné à la
/// position réelle de la souris, avec un bref anneau à chaque clic, et une
/// pastille rappelle les raccourcis clavier.
/// </summary>
internal sealed class Film : IDisposable
{
    /// <summary>Film en cours de tournage : les gestes y signalent leurs clics et raccourcis.</summary>
    public static Film? Current { get; private set; }

    /// <summary>Cadence de capture, un peu au-dessus de celle du GIF (12 i/s) : le rééchantillonnage reste régulier.</summary>
    private const int CaptureFps = 15;

    private static readonly Color Backdrop = Color.FromArgb(243, 243, 243);

    /// <summary>DOCSHOTS_TRACE=1 : décrit chaque fenêtre composée (style, transparence relevée), une fois.</summary>
    private static readonly bool Trace = Environment.GetEnvironmentVariable("DOCSHOTS_TRACE") == "1";
    private static readonly HashSet<IntPtr> Traced = new();
    private static readonly Color Accent = Color.FromArgb(229, 72, 77);

    private readonly int _processId;
    private readonly string _dir;
    private readonly Stopwatch _clock = new();
    private readonly List<Frame> _frames = new();
    private readonly List<(Point At, long Ms)> _clicks = new();
    private readonly object _overlayLock = new();
    private string? _caption;
    private long _captionUntil;

    private IntPtr _target;
    private Rectangle _area;
    private Thread? _capture;
    private Thread? _writer;
    private BlockingCollection<(Bitmap Image, string Path)>? _queue;
    private volatile bool _stop;
    private byte[]? _previous;
    private long _endMs;

    public sealed record Frame(string Path, long StartMs);

    public Film(int processId, string framesDir)
    {
        _processId = processId;
        _dir = framesDir;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
        Directory.CreateDirectory(_dir);
    }

    public bool Rolling => _capture is not null && !_stop;
    public bool Rolled => _capture is not null;
    public bool Locked { get; private set; }
    public Exception? Failure { get; private set; }
    public Size FrameSize => _area.Size;
    public double DurationSeconds => _endMs / 1000.0;
    public IReadOnlyList<Frame> Frames => _frames;

    /// <summary>Images issues d'une copie d'écran (dernier recours), pour le rapport.</summary>
    public int ScreenFallbacks { get; private set; }

    // MARK: - Tournage

    /// <summary>
    /// Démarre l'enregistrement de cette fenêtre. Sa taille ne doit plus
    /// changer : la zone enregistrée est fixée ici.
    /// </summary>
    public void Roll(IntPtr window)
    {
        if (_capture is not null) throw new InvalidOperationException("enregistrement déjà commencé");
        var f = Native.FrameOf(window);
        _target = window;
        _area = Rectangle.FromLTRB(f.Left, f.Top, f.Right, f.Bottom);
        if (_area.Width < 200 || _area.Height < 150)
            throw new InvalidOperationException($"fenêtre trop petite pour être filmée ({_area.Width}×{_area.Height})");

        _queue = new BlockingCollection<(Bitmap, string)>(boundedCapacity: 40);
        _writer = new Thread(WriteFrames) { IsBackground = true, Name = "film-writer" };
        _writer.Start();
        _capture = new Thread(CaptureLoop) { IsBackground = true, Name = "film-capture" };
        Current = this;
        _clock.Start();
        _capture.Start();
    }

    public void Roll(System.Windows.Automation.AutomationElement window) => Roll(Ui.Handle(window));

    /// <summary>Arrête l'enregistrement. Signale une session verrouillée ou une capture refusée.</summary>
    public void Cut()
    {
        if (_capture is null) throw new InvalidOperationException("enregistrement jamais commencé");
        Resume();
        if (!_stop)
        {
            _stop = true;
            _capture.Join();
            _queue!.CompleteAdding();
            _writer!.Join();
            if (Current == this) Current = null;
        }
        if (Locked) throw new SessionLockedException();
        if (Failure is not null) throw new InvalidOperationException($"enregistrement interrompu : {Failure.Message}", Failure);
        if (_frames.Count == 0) throw new InvalidOperationException("aucune image enregistrée");
    }

    /// <summary>Clic à cette position de l'écran : un anneau s'y dessine brièvement.</summary>
    public void Click(int x, int y)
    {
        lock (_overlayLock) _clicks.Add((new Point(x, y), Now));
    }

    /// <summary>Raccourci clavier rappelé en bas de l'image (« Ctrl + Maj + K »).</summary>
    public void Caption(string text, int ms = 1400)
    {
        lock (_overlayLock)
        {
            _caption = text;
            _captionUntil = Now + ms;
        }
    }

    // Temps du film : les pauses n'y comptent pas.
    private long _pausedTotal;
    private long _pauseStart;
    private volatile bool _paused;
    private volatile bool _grabbing;

    private long Now => _clock.ElapsedMilliseconds - _pausedTotal;

    /// <summary>
    /// Coupe franche : plus aucune image n'est prise jusqu'à <see cref="Resume"/>,
    /// et le temps passé ne compte pas. Sert à ranger les fenêtres hors champ
    /// entre deux plans. Rend la main une fois l'image en cours terminée.
    /// </summary>
    public void Pause()
    {
        if (!Rolling || _paused) return;
        _pauseStart = _clock.ElapsedMilliseconds;
        _paused = true;
        while (_grabbing) Thread.Sleep(5);
    }

    public void Resume()
    {
        if (!_paused) return;
        _pausedTotal += _clock.ElapsedMilliseconds - _pauseStart;
        _paused = false;
    }

    public void Dispose()
    {
        if (_capture is not null && !_stop)
        {
            _stop = true;
            try { _capture.Join(); } catch { }
            try { _queue?.CompleteAdding(); _writer?.Join(); } catch { }
        }
        if (Current == this) Current = null;
    }

    private void CaptureLoop()
    {
        var interval = 1000 / CaptureFps;
        long next = 0;
        while (!_stop)
        {
            var now = _clock.ElapsedMilliseconds;
            if (now < next || _paused)
            {
                Thread.Sleep((int)Math.Clamp(next - now, 1, 20));
                continue;
            }
            next = now + interval;
            if (Native.SessionLocked())
            {
                Locked = true;
                break;
            }
            _grabbing = true;
            try
            {
                if (!_paused) Grab(Now);
            }
            catch (Exception ex)
            {
                Failure = ex;
                break;
            }
            finally
            {
                _grabbing = false;
            }
        }
        _endMs = Now;
        _stop = true;
    }

    private void WriteFrames()
    {
        foreach (var (image, path) in _queue!.GetConsumingEnumerable())
        {
            using (image) image.Save(path, ImageFormat.Png);
        }
    }

    /// <summary>Une image : composition, surcouches, puis écriture si elle diffère de la précédente.</summary>
    private void Grab(long now)
    {
        var frame = Compose();
        DrawOverlays(frame, now);

        var bytes = BytesOf(frame);
        if (_previous is not null && bytes.AsSpan().SequenceEqual(_previous))
        {
            frame.Dispose();   // image inchangée : la précédente dure plus longtemps
            return;
        }
        _previous = bytes;
        var path = Path.Combine(_dir, $"f{_frames.Count:00000}.png");
        _frames.Add(new Frame(path, now));
        _queue!.Add((frame, path));
    }

    // MARK: - Composition

    /// <summary>
    /// Fenêtres de Mesh Control à dessiner, de bas en haut : la fenêtre
    /// enregistrée, puis celles qui sont au-dessus d'elle et touchent la zone.
    /// </summary>
    private List<IntPtr> Stack()
    {
        var windows = Native.VisibleWindowsOf(_processId).Where(h => !Native.IsCloaked(h)).ToList();   // du haut vers le bas
        var index = windows.IndexOf(_target);
        if (index < 0) throw new InvalidOperationException("la fenêtre filmée a disparu");
        var stack = windows.Take(index + 1).ToList();
        stack.Reverse();
        return stack;
    }

    private Bitmap Compose()
    {
        var frame = new Bitmap(_area.Width, _area.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(frame);
        g.Clear(Backdrop);
        g.CompositingMode = CompositingMode.SourceOver;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;

        foreach (var hwnd in Stack())
        {
            var f = Native.FrameOf(hwnd);
            Native.GetWindowRect(hwnd, out var wr);
            var frameRect = Rectangle.FromLTRB(f.Left, f.Top, f.Right, f.Bottom);
            // Fenêtre à transparence (menu et son ombre) : toute sa surface compte.
            var layered = Native.IsLayered(hwnd);
            var drawn = layered ? Rectangle.FromLTRB(wr.Left, wr.Top, wr.Right, wr.Bottom) : frameRect;
            var visible = Rectangle.Intersect(drawn, _area);
            if (visible.Width <= 0 || visible.Height <= 0) continue;

            var image = Snap(hwnd, wr, layered, out var content);
            var origin = new Point(wr.Left, wr.Top);
            if (image is null)
            {
                image = ScreenCopy(hwnd, visible);
                origin = visible.Location;
                ScreenFallbacks++;
            }
            using (image)
            {
                if (!content.IsEmpty)
                    DrawShadow(g, new RectangleF(wr.Left + content.X - _area.X, wr.Top + content.Y - _area.Y,
                                                 content.Width, content.Height));
                g.DrawImage(image,
                            new Rectangle(visible.X - _area.X, visible.Y - _area.Y, visible.Width, visible.Height),
                            visible.X - origin.X, visible.Y - origin.Y, visible.Width, visible.Height,
                            GraphicsUnit.Pixel);
            }
        }
        return frame;
    }

    /// <summary>
    /// La fenêtre par PrintWindow (PW_RENDERFULLCONTENT), dans une image 32 bits
    /// qui garde la transparence des menus. Null si la capture est vide.
    /// </summary>
    /// <param name="content">
    /// Fenêtre détourée (voir <see cref="Matte"/>) : la zone de son contenu
    /// dans l'image, pour lui redessiner une ombre ; vide sinon.
    /// </param>
    private static Bitmap? Snap(IntPtr hwnd, Native.RECT wr, bool layered, out Rectangle content)
    {
        content = Rectangle.Empty;
        int w = wr.Right - wr.Left, h = wr.Bottom - wr.Top;
        if (w <= 0 || h <= 0) return null;

        var screen = Native.GetDC(IntPtr.Zero);
        var dc = Native.CreateCompatibleDC(screen);
        var header = new Native.BITMAPINFOHEADER
        {
            biSize = Marshal.SizeOf<Native.BITMAPINFOHEADER>(),
            biWidth = w,
            biHeight = -h,          // de haut en bas
            biPlanes = 1,
            biBitCount = 32,
        };
        var dib = Native.CreateDIBSection(dc, ref header, 0, out var bits, IntPtr.Zero, 0);
        var old = Native.SelectObject(dc, dib);
        byte[] pixels;
        bool ok;
        try
        {
            ok = Native.PrintWindow(hwnd, dc, 2 /* PW_RENDERFULLCONTENT */);
            pixels = new byte[w * h * 4];
            Marshal.Copy(bits, pixels, 0, pixels.Length);
        }
        finally
        {
            Native.SelectObject(dc, old);
            Native.DeleteObject(dib);
            Native.DeleteDC(dc);
            Native.ReleaseDC(IntPtr.Zero, screen);
        }
        if (!ok) return null;

        if (Trace && Traced.Add(hwnd))
        {
            byte min = 255, max = 0;
            for (var i = 3; i < pixels.Length; i += 4) { min = Math.Min(min, pixels[i]); max = Math.Max(max, pixels[i]); }
            var style = (long)Native.GetWindowLongPtr(hwnd, -20);
            Console.WriteLine($"    [trace] fenêtre {hwnd:X} « {Native.TitleOf(hwnd)} » {w}×{h} exstyle=0x{style:X} "
                              + $"layered={layered} alpha {min}..{max} coin=({pixels[0]},{pixels[1]},{pixels[2]},{pixels[3]})");
        }

        byte minAlpha = 255, maxAlpha = 0;
        var anyColor = false;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            minAlpha = Math.Min(minAlpha, pixels[i + 3]);
            maxAlpha = Math.Max(maxAlpha, pixels[i + 3]);
            if (pixels[i] != 0 || pixels[i + 1] != 0 || pixels[i + 2] != 0) anyColor = true;
        }
        if (!anyColor && maxAlpha == 0) return null;   // rien rendu

        PixelFormat format;
        if (layered && minAlpha < 255 && maxAlpha > 0)
        {
            format = PixelFormat.Format32bppPArgb;    // vraie transparence, alpha prémultiplié
        }
        else
        {
            // Fenêtre opaque, ou fenêtre à transparence que PrintWindow rend
            // opaque sur fond noir (menus, info-bulles, palette) : l'alpha
            // rendu n'a pas de sens.
            for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
            if (layered) content = Matte(pixels, w, h);
            format = PixelFormat.Format32bppArgb;
        }

        var bmp = new Bitmap(w, h, format);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, format);
        try
        {
            for (var y = 0; y < h; y++)
                Marshal.Copy(pixels, y * w * 4, data.Scan0 + y * data.Stride, w * 4);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    /// <summary>
    /// Détourage d'une fenêtre à transparence rendue sur fond noir : le noir
    /// relié au bord de l'image (marge d'ombre, coins arrondis) devient
    /// transparent, le noir du contenu reste. Rend la zone du contenu.
    /// </summary>
    private static Rectangle Matte(byte[] px, int w, int h)
    {
        var clear = new bool[w * h];
        var queue = new Queue<int>();
        bool Dark(int i) => px[i * 4] <= 10 && px[i * 4 + 1] <= 10 && px[i * 4 + 2] <= 10;
        void Seed(int i)
        {
            if (clear[i] || !Dark(i)) return;
            clear[i] = true;
            queue.Enqueue(i);
        }
        for (var x = 0; x < w; x++) { Seed(x); Seed((h - 1) * w + x); }
        for (var y = 0; y < h; y++) { Seed(y * w); Seed(y * w + w - 1); }
        while (queue.Count > 0)
        {
            var i = queue.Dequeue();
            int x = i % w, y = i / w;
            if (x > 0) Seed(i - 1);
            if (x < w - 1) Seed(i + 1);
            if (y > 0) Seed(i - w);
            if (y < h - 1) Seed(i + w);
        }

        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (var i = 0; i < clear.Length; i++)
        {
            if (clear[i])
            {
                px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = px[i * 4 + 3] = 0;
                continue;
            }
            int x = i % w, y = i / w;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        return maxX < 0 ? Rectangle.Empty : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    /// <summary>
    /// Ombre douce sous une fenêtre détourée : PrintWindow perd celle que
    /// dessine l'application, et un menu blanc se confondrait avec le fond.
    /// </summary>
    private static void DrawShadow(Graphics g, RectangleF r)
    {
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (var k = 7; k >= 1; k--)
        {
            var layer = new RectangleF(r.X - k, r.Y - k + 3, r.Width + 2 * k, r.Height + 2 * k);
            using var path = RoundedPath(layer, 8 + k);
            using var brush = new SolidBrush(Color.FromArgb(7, 0, 0, 0));
            g.FillPath(brush, path);
        }
        g.SmoothingMode = smoothing;
    }

    private static GraphicsPath RoundedPath(RectangleF r, float radius)
    {
        var d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Dernier recours : la zone de la fenêtre copiée depuis l'écran, avec les
    /// garde-fous des captures fixes. Refus, et fin de l'enregistrement, si
    /// une autre application pourrait apparaître.
    /// </summary>
    private Bitmap ScreenCopy(IntPtr hwnd, Rectangle zone)
    {
        if (Native.ForegroundProcessId() != _processId)
            throw new InvalidOperationException("copie d'écran refusée : Mesh Control n'est pas au premier plan");
        var foreign = Native.ForeignWindowsAbove(hwnd, zone, _processId);
        if (foreign.Count > 0)
            throw new InvalidOperationException($"copie d'écran refusée : {foreign.Count} fenêtre(s) d'une autre application par-dessus");
        for (var i = 0; i < 5; i++)
            for (var j = 0; j < 5; j++)
            {
                var x = zone.Left + 2 + (zone.Width - 4) * i / 4;
                var y = zone.Top + 2 + (zone.Height - 4) * j / 4;
                if (Native.ProcessAt(x, y) != _processId)
                    throw new InvalidOperationException($"copie d'écran refusée : le point ({x}, {y}) appartient à une autre application");
            }
        var bmp = new Bitmap(zone.Width, zone.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(zone.Location, Point.Empty, zone.Size);
        return bmp;
    }

    private static byte[] BytesOf(Bitmap bmp)
    {
        var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[data.Stride * data.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            return bytes;
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    // MARK: - Curseur, clics, raccourcis

    private void DrawOverlays(Bitmap frame, long now)
    {
        using var g = Graphics.FromImage(frame);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        List<(Point At, long Ms)> clicks;
        string? caption;
        lock (_overlayLock)
        {
            _clicks.RemoveAll(c => now - c.Ms > RingMs);
            clicks = _clicks.ToList();
            caption = now < _captionUntil ? _caption : null;
        }

        foreach (var (at, ms) in clicks)
        {
            if (ms > now) continue;
            var t = (now - ms) / (double)RingMs;
            var radius = (float)(7 + 17 * t);
            var alpha = (int)(230 * (1 - t));
            using var pen = new Pen(Color.FromArgb(alpha, Accent), 3f);
            float cx = at.X - _area.X, cy = at.Y - _area.Y;
            g.DrawEllipse(pen, cx - radius, cy - radius, 2 * radius, 2 * radius);
        }

        Native.GetCursorPos(out var p);
        if (p.X >= _area.Left - 4 && p.X < _area.Right && p.Y >= _area.Top - 4 && p.Y < _area.Bottom)
            DrawArrow(g, p.X - _area.X, p.Y - _area.Y);

        if (caption is not null) DrawCaption(g, frame.Size, caption);
    }

    private const int RingMs = 450;

    /// <summary>Curseur flèche de Windows, un peu agrandi pour rester lisible une fois l'image réduite.</summary>
    private static void DrawArrow(Graphics g, float x, float y)
    {
        const float s = 1.3f;
        PointF[] shape =
        [
            new(0, 0), new(0, 17), new(4.2f, 13), new(7.2f, 19.6f), new(9.6f, 18.6f),
            new(6.7f, 12.1f), new(12.2f, 12.1f),
        ];
        var points = shape.Select(q => new PointF(x + q.X * s, y + q.Y * s)).ToArray();
        using var path = new GraphicsPath();
        path.AddPolygon(points);
        using (var shadow = new GraphicsPath())
        {
            shadow.AddPolygon(points.Select(q => new PointF(q.X + 1.5f, q.Y + 1.5f)).ToArray());
            using var shade = new SolidBrush(Color.FromArgb(60, 0, 0, 0));
            g.FillPath(shade, shadow);
        }
        g.FillPath(Brushes.White, path);
        using var pen = new Pen(Color.Black, 1.4f) { LineJoin = LineJoin.Round };
        g.DrawPath(pen, path);
    }

    /// <summary>Pastille sombre centrée en bas : le raccourci qui vient d'être tapé.</summary>
    private static void DrawCaption(Graphics g, Size size, string text)
    {
        using var font = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
        var measure = g.MeasureString(text, font);
        var w = measure.Width + 28;
        var h = measure.Height + 12;
        var r = new RectangleF((size.Width - w) / 2, size.Height - h - 22, w, h);
        using var path = new GraphicsPath();
        var d = h;   // bords tout ronds
        path.AddArc(r.Left, r.Top, d, d, 90, 180);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 180);
        path.CloseFigure();
        using var fill = new SolidBrush(Color.FromArgb(215, 32, 33, 38));
        g.FillPath(fill, path);
        g.DrawString(text, font, Brushes.White, r.Left + 14, r.Top + 6);
    }

    // MARK: - GIF, contrôle, planche contact

    public sealed record Output(string Gif, string Sheet, double Seconds, int Width, int Height, long Bytes);

    /// <summary>Taille maximale d'un GIF publié.</summary>
    public const long MaxBytes = 3L * 1024 * 1024;

    /// <summary>
    /// Assemble le GIF (palette en deux passes, boucle infinie), en réduisant
    /// la largeur ou la cadence si le fichier dépasse 3 Mo, puis produit sa
    /// planche contact.
    /// </summary>
    public Output Encode(string gifPath, string sheetPath, int width = 980)
    {
        if (_frames.Count == 0) throw new InvalidOperationException("aucune image à assembler");
        var list = Path.Combine(_dir, "frames.ffconcat");
        var sb = new StringBuilder("ffconcat version 1.0\n");
        for (var i = 0; i < _frames.Count; i++)
        {
            var end = i + 1 < _frames.Count ? _frames[i + 1].StartMs : Math.Max(_endMs, _frames[i].StartMs + 100);
            var seconds = Math.Max(0.02, (end - _frames[i].StartMs) / 1000.0);
            sb.Append($"file '{Path.GetFileName(_frames[i].Path)}'\n");
            sb.Append(string.Create(CultureInfo.InvariantCulture, $"duration {seconds:0.000}\n"));
        }
        // Le démultiplexeur ne tient compte de la durée de la dernière image que si elle est répétée.
        sb.Append($"file '{Path.GetFileName(_frames[^1].Path)}'\n");
        File.WriteAllText(list, sb.ToString());

        Directory.CreateDirectory(Path.GetDirectoryName(gifPath)!);
        var palette = Path.Combine(_dir, "palette.png");
        var startWidth = Math.Min(width, _area.Width);
        (int Width, int Fps)[] attempts =
        [
            (startWidth, 12), (Math.Min(startWidth, 900), 12), (Math.Min(startWidth, 900), 10), (Math.Min(startWidth, 820), 10),
        ];
        foreach (var (w, fps) in attempts)
        {
            var scale = $"fps={fps},scale={w}:-1:flags=lanczos";
            Ffmpeg("-f", "concat", "-safe", "0", "-i", list,
                   "-vf", $"{scale},palettegen=max_colors=256:stats_mode=full", palette);
            Ffmpeg("-f", "concat", "-safe", "0", "-i", list, "-i", palette,
                   "-lavfi", $"{scale}[x];[x][1:v]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle",
                   "-loop", "0", gifPath);
            var bytes = new FileInfo(gifPath).Length;
            if (bytes <= MaxBytes)
            {
                var height = (int)Math.Round(_area.Height * (double)w / _area.Width);
                Sheet(gifPath, sheetPath, fps);
                return new Output(gifPath, sheetPath, DurationSeconds, w, height, bytes);
            }
            Console.WriteLine($"    ({Path.GetFileName(gifPath)} : {bytes / 1048576.0:0.0} Mo à {w} px et {fps} i/s, nouvel essai plus léger)");
        }
        throw new InvalidOperationException($"{Path.GetFileName(gifPath)} dépasse 3 Mo même réduit");
    }

    /// <summary>Planche contact : douze images réparties sur toute la durée.</summary>
    private void Sheet(string gifPath, string sheetPath, int fps)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(sheetPath)!);
        // Douze rangs répartis de la première à la dernière image (un peu en
        // deçà de la fin calculée : le GIF peut compter une image de moins).
        var last = Math.Max(11, (int)Math.Floor(DurationSeconds * fps) - 2);
        var picks = Enumerable.Range(0, 12).Select(k => (int)Math.Round(k * last / 11.0)).Distinct();
        var select = string.Join("+", picks.Select(n => $"eq(n,{n})"));
        Ffmpeg("-i", gifPath, "-vf", $"select='{select}',scale=480:-1:flags=lanczos,tile=4x3:padding=6:margin=6:color=0x808080",
               "-frames:v", "1", "-fps_mode", "passthrough", sheetPath);
    }

    /// <summary>
    /// Contrôle d'anonymisation : une image sur cinq et la dernière. Rend les
    /// images refusées (texte interdit trouvé).
    /// </summary>
    public List<string> Check(OcrGuard guard)
    {
        var refused = new List<string>();
        for (var i = 0; i < _frames.Count; i++)
        {
            if (i % 5 != 0 && i != _frames.Count - 1) continue;
            if (guard.CheckAsync(_frames[i].Path).GetAwaiter().GetResult() > 0) refused.Add(_frames[i].Path);
        }
        return refused;
    }

    private static string? _ffmpeg;

    private static string FfmpegPath()
    {
        if (_ffmpeg is not null) return _ffmpeg;
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                if (File.Exists(candidate)) return _ffmpeg = candidate;
            }
            catch (ArgumentException) { }
        }
        var winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                  "Microsoft", "WinGet", "Links", "ffmpeg.exe");
        if (File.Exists(winget)) return _ffmpeg = winget;
        throw new InvalidOperationException("ffmpeg introuvable (PATH ou WinGet)");
    }

    private void Ffmpeg(params string[] args)
    {
        var start = new ProcessStartInfo(FfmpegPath())
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = _dir,
        };
        foreach (var a in new[] { "-hide_banner", "-v", "error", "-y" }.Concat(args)) start.ArgumentList.Add(a);
        using var p = Process.Start(start)!;
        var stderr = p.StandardError.ReadToEndAsync();
        p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
            throw new InvalidOperationException($"ffmpeg a échoué ({p.ExitCode}) : {stderr.Result.Trim()}");
    }
}

/// <summary>Session Windows verrouillée : le tournage s'arrête là.</summary>
internal sealed class SessionLockedException() : Exception("la session Windows est verrouillée");
