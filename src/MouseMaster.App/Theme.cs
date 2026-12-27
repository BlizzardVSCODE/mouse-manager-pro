using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

namespace MouseMaster.App;

/// <summary>Colour set for one theme (Bench identity: warm graphite and paper, one soft copper signal).</summary>
public sealed class Palette
{
    public bool IsDark { get; init; }
    public Color Bg { get; init; }
    public Color Surface { get; init; }
    public Color Surface2 { get; init; }
    public Color Hover { get; init; }
    public Color Text { get; init; }
    public Color Muted { get; init; }
    public Color Border { get; init; }
    public Color Primary { get; init; }
    public Color PrimarySoft { get; init; }
    public Color OnPrimary { get; init; }
    public Color Accent { get; init; }
    public Color AccentSoft { get; init; }
    public Color Danger { get; init; }
    public Color DangerSoft { get; init; }
    public Color Warn { get; init; }
    public Color StrongBorder { get; init; }
}

public static class Theme
{
    public static readonly Palette Dark = new()
    {
        IsDark = true,
        Bg = Color.FromArgb(0x17, 0x16, 0x14),
        Surface = Color.FromArgb(0x1C, 0x1B, 0x19),
        Surface2 = Color.FromArgb(0x22, 0x21, 0x1E),
        Hover = Color.FromArgb(0x28, 0x27, 0x24),
        Text = Color.FromArgb(0xE5, 0xE1, 0xD9),
        Muted = Color.FromArgb(0x9C, 0x97, 0x8E),
        Border = Color.FromArgb(0x2E, 0x2C, 0x28),
        StrongBorder = Color.FromArgb(0x70, 0x6C, 0x64),
        Primary = Color.FromArgb(0xC0, 0x91, 0x5F),
        PrimarySoft = Color.FromArgb(0x2C, 0x22, 0x19),
        OnPrimary = Color.FromArgb(0x1B, 0x14, 0x0D),
        Accent = Color.FromArgb(0x7F, 0xA5, 0x8C),
        AccentSoft = Color.FromArgb(0x1F, 0x2A, 0x24),
        Danger = Color.FromArgb(0xD0, 0x8A, 0x7E),
        DangerSoft = Color.FromArgb(0x2E, 0x22, 0x20),
        Warn = Color.FromArgb(0xBF, 0xA5, 0x7A),
    };

    public static readonly Palette Light = new()
    {
        IsDark = false,
        Bg = Color.FromArgb(0xEF, 0xED, 0xE8),
        Surface = Color.FromArgb(0xF8, 0xF7, 0xF4),
        Surface2 = Color.FromArgb(0xF2, 0xF0, 0xEB),
        Hover = Color.FromArgb(0xE8, 0xE5, 0xDF),
        Text = Color.FromArgb(0x1F, 0x1E, 0x1B),
        Muted = Color.FromArgb(0x5F, 0x5C, 0x56),
        Border = Color.FromArgb(0xD6, 0xD2, 0xCA),
        StrongBorder = Color.FromArgb(0x8D, 0x88, 0x7F),
        Primary = Color.FromArgb(0x90, 0x54, 0x2B),
        PrimarySoft = Color.FromArgb(0xF1, 0xE8, 0xDE),
        OnPrimary = Color.FromArgb(0xFA, 0xF8, 0xF3),
        Accent = Color.FromArgb(0x3F, 0x6E, 0x56),
        AccentSoft = Color.FromArgb(0xE2, 0xEC, 0xE5),
        Danger = Color.FromArgb(0xA8, 0x3A, 0x2C),
        DangerSoft = Color.FromArgb(0xF5, 0xE4, 0xDF),
        Warn = Color.FromArgb(0x7A, 0x60, 0x30),
    };

    public static Palette Current { get; private set; } = Dark;

    public static bool IsDark => Current.IsDark;

    public static event Action? Changed;

    /// <summary>Subscribe to theme changes and get a token that unsubscribes on dispose.</summary>
    public static OwnerToken Subscribe(Action handler)
    {
        Changed += handler;
        return new OwnerToken(handler);
    }

    public sealed class OwnerToken : IDisposable
    {
        private Action? _handler;
        public OwnerToken(Action handler) { _handler = handler; }
        public void Dispose()
        {
            var h = _handler;
            _handler = null;
            if (h != null) Changed -= h;
        }
    }

    public static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch
        {
            return true;
        }
    }

    public static void Apply(string? mode)
    {
        var dark = mode == "dark" || (mode != "light" && IsSystemDark());
        Current = dark ? Dark : Light;
        Changed?.Invoke();
    }

    public static Color Alpha(Color color, int alpha) => Color.FromArgb(Math.Clamp(alpha, 0, 255), color);

    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

/// <summary>Spacing and type scale for the Bench design system. One 8 point grid.</summary>
public static class Space
{
    public const int PageX = 28;
    public const int PageTop = 24;
    public const int Radius = 6;
    public const int RadiusPanel = 8;
    public const int ControlH = 34;
    public const int ControlHSmall = 30;
    public const int RowH = 48;
}

/// <summary>Fonts and drawing helpers. Segoe UI Variable for text, Cascadia Mono for keys and data.</summary>
public static class Ui
{
    public static readonly string UiFamily = Pick("Segoe UI Variable Display", "Segoe UI", "Arial");
    public static readonly string MonoFamily = Pick("Cascadia Mono", "Cascadia Code", "Consolas", "Courier New");

    /// <summary>True while the user moves through controls with the keyboard; shows focus rings.</summary>
    public static bool KeyboardNav;

    private static readonly Dictionary<(string, float, FontStyle), Font> Cache = new();

    private static string Pick(params string[] names)
    {
        try
        {
            var installed = FontFamily.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var n in names) if (installed.Contains(n)) return n;
        }
        catch
        {
            // fall through
        }
        return names[^1];
    }

    public static Font Font(float px, FontStyle style = FontStyle.Regular, bool mono = false)
    {
        var family = mono ? MonoFamily : UiFamily;
        var key = (family, px, style);
        if (Cache.TryGetValue(key, out var f)) return f;
        f = new Font(family, px, style, GraphicsUnit.Pixel);
        Cache[key] = f;
        return f;
    }

    // Type scale: 24 / 18 / 14.5 / 13.5 / 12.5 / 11, plus mono 12 and keycap mono 11.
    public static Font H1 => Font(24, FontStyle.Bold);
    public static Font H2 => Font(18, FontStyle.Bold);
    public static Font H3 => Font(14.5f, FontStyle.Bold);
    public static Font Body => Font(13.5f);
    public static Font BodySemi => Font(13.5f, FontStyle.Bold);
    public static Font Small => Font(12.5f);
    public static Font SmallSemi => Font(12.5f, FontStyle.Bold);
    public static Font Caption => Font(11);
    public static Font CaptionSemi => Font(11, FontStyle.Bold);
    public static Font Mono => Font(12, FontStyle.Regular, mono: true);
    public static Font MonoSemi => Font(12, FontStyle.Bold, mono: true);
    public static Font KeyFont => Font(11, FontStyle.Regular, mono: true);

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        if (r.Width <= 0 || r.Height <= 0)
        {
            path.AddRectangle(new RectangleF(r.X, r.Y, Math.Max(0, r.Width), Math.Max(0, r.Height)));
            return path;
        }
        var rad = Math.Min(radius, Math.Min(r.Width, r.Height) / 2f);
        if (rad <= 0.5f)
        {
            path.AddRectangle(r);
            return path;
        }
        var d = rad * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRound(Graphics g, Color color, RectangleF rect, float radius)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        using var path = Round(rect, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    public static void StrokeRound(Graphics g, Color color, float width, RectangleF rect, float radius)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        using var path = Round(rect, radius);
        using var pen = new Pen(color, width) { Alignment = PenAlignment.Center };
        g.DrawPath(pen, path);
    }

    /// <summary>Kept for compatibility; the Bench identity does not use gradients.</summary>
    public static void FillGradientRound(Graphics g, Color from, Color to, RectangleF rect, float radius, float angle = 135f)
    {
        using var path = Round(rect, radius);
        using var brush = new LinearGradientBrush(new RectangleF(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4), from, to, angle);
        g.FillPath(brush, path);
    }

    /// <summary>Two pixel focus ring just inside the given bounds. Use on every keyboard-focusable control.</summary>
    public static void FocusRing(Graphics g, RectangleF rect, float radius)
    {
        Ui.StrokeRound(g, Theme.Current.Primary, 2f, new RectangleF(rect.X + 1f, rect.Y + 1f, rect.Width - 2f, rect.Height - 2f), radius);
    }

    public static void Text(Graphics g, string text, Font font, Color color, Rectangle rect, TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis)
        => TextRenderer.DrawText(g, text, font, rect, color, flags);

    public static void Text(Graphics g, string text, Font font, Color color, int x, int y, int w, int h, TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis)
        => TextRenderer.DrawText(g, text, font, new Rectangle(x, y, w, h), color, flags);

    public static Size Measure(string text, Font font) => TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);

    public static void Prepare(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }

    /// <summary>Turns a shortcut text like "Ctrl+Shift+T" into key chips.</summary>
    public static string[] SplitKeys(string shortcut)
    {
        if (string.IsNullOrWhiteSpace(shortcut)) return Array.Empty<string>();
        if (shortcut.Contains(" \u2192 ")) return shortcut.Split(new[] { " \u2192 " }, StringSplitOptions.RemoveEmptyEntries);
        if (shortcut.Contains(' ')) return shortcut.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>Width of a keycap chip for the given label text.</summary>
    public static int KeyCapWidth(string label) => Math.Max(22, Measure(label, KeyFont).Width + 12);

    /// <summary>Draws one keycap chip at the given top-left corner. Returns the next x position.</summary>
    public static int KeyCap(Graphics g, string label, int x, int y, Color? textColor = null)
    {
        var pal = Theme.Current;
        var w = KeyCapWidth(label);
        var rect = new RectangleF(x + 0.5f, y + 0.5f, w - 1f, 19f);
        FillRound(g, pal.Surface2, rect, 4);
        StrokeRound(g, pal.StrongBorder, 1f, rect, 4);
        Text(g, label, KeyFont, textColor ?? pal.Muted, new Rectangle(x, y, w, 20), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        return x + w + 4;
    }

    /// <summary>Draws keycap chips for a shortcut ("Ctrl+Alt+M") left to right. Returns the total width.</summary>
    public static int DrawKeyCaps(Graphics g, string shortcut, int x, int y, Color? textColor = null)
    {
        var start = x;
        foreach (var key in SplitKeys(shortcut)) x = KeyCap(g, key, x, y, textColor);
        return x - start;
    }

    /// <summary>Draws keycap chips right aligned so the last chip ends at rightX. Returns the total width.</summary>
    public static int DrawKeyCapsRight(Graphics g, string shortcut, int rightX, int y, Color? textColor = null)
    {
        var keys = SplitKeys(shortcut);
        var total = 0;
        for (var i = 0; i < keys.Length; i++) total += KeyCapWidth(keys[i]) + (i < keys.Length - 1 ? 4 : 0);
        var x = rightX - total;
        foreach (var key in keys) x = KeyCap(g, key, x, y, textColor);
        return total;
    }

    /// <summary>Measures the total width of keycap chips for a shortcut.</summary>
    public static int KeyCapsWidth(string shortcut)
    {
        var keys = SplitKeys(shortcut);
        var total = 0;
        for (var i = 0; i < keys.Length; i++) total += KeyCapWidth(keys[i]) + (i < keys.Length - 1 ? 4 : 0);
        return total;
    }
}

/// <summary>The Mouse Manager Pro brand mark: one rounded tile, a mouse body and two side keys.</summary>
public static class Brand
{
    /// <summary>Draws the mark inside the given square. Tile is filled with tileColor; the glyph is drawn in glyphColor.</summary>
    public static void DrawMark(Graphics g, RectangleF r, Color? tileColor = null, Color? glyphColor = null)
    {
        var tile = tileColor ?? Theme.Current.Primary;
        var glyph = glyphColor ?? Theme.Current.OnPrimary;
        var radius = r.Width * 0.24f;
        Ui.FillRound(g, tile, r, radius);
        // Mouse body: capsule on the right of the tile.
        var bw = r.Width * 0.34f;
        var bh = r.Height * 0.68f;
        var bx = r.X + r.Width * 0.42f;
        var by = r.Y + (r.Height - bh) / 2f;
        Ui.FillRound(g, glyph, new RectangleF(bx, by, bw, bh), bw / 2f);
        // Wheel slit: a thin tile-coloured slot in the top of the body.
        Ui.FillRound(g, tile, new RectangleF(bx + bw / 2f - r.Width * 0.025f, by + bh * 0.14f, r.Width * 0.05f, bh * 0.24f), r.Width * 0.025f);
        // Two side keys on the left edge of the body.
        var kw = r.Width * 0.13f;
        var kh = r.Height * 0.17f;
        Ui.FillRound(g, glyph, new RectangleF(r.X + r.Width * 0.22f, by + bh * 0.16f, kw, kh), kw * 0.35f);
        Ui.FillRound(g, glyph, new RectangleF(r.X + r.Width * 0.22f, by + bh * 0.50f, kw, kh), kw * 0.35f);
    }
}

public enum IconKind
{
    None,
    Layout,
    Layers,
    Pulse,
    Sliders,
    Info,
    Mouse,
    Play,
    Pause,
    Plus,
    Edit,
    Copy,
    Trash,
    Upload,
    Download,
    Check,
    Close,
    ChevronRight,
    ChevronDown,
    ChevronUp,
    ArrowUp,
    ArrowDown,
    ArrowRight,
    Power,
    Sun,
    Moon,
    Minimize,
    Maximize,
    Restore,
    Refresh,
    Warning,
    Record,
    Folder,
    Stop,
}

/// <summary>Small hand-drawn vector icons (16px grid, 1.6px stroke), so no icon font or image assets are needed.</summary>
public static class IconPainter
{
    public static void Draw(Graphics g, IconKind kind, RectangleF r, Color color, float stroke = 1.6f)
    {
        if (kind == IconKind.None) return;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(color);
        float x = r.X, y = r.Y, w = r.Width, h = r.Height, cx = r.X + w / 2f, cy = r.Y + h / 2f;

        switch (kind)
        {
            case IconKind.Layout:
                DrawRoundedSquare(g, pen, x + w * 0.1f, y + h * 0.1f, w * 0.34f, h * 0.34f, 1.5f);
                DrawRoundedSquare(g, pen, x + w * 0.56f, y + h * 0.1f, w * 0.34f, h * 0.34f, 1.5f);
                DrawRoundedSquare(g, pen, x + w * 0.1f, y + h * 0.56f, w * 0.34f, h * 0.34f, 1.5f);
                DrawRoundedSquare(g, pen, x + w * 0.56f, y + h * 0.56f, w * 0.34f, h * 0.34f, 1.5f);
                break;

            case IconKind.Layers:
                g.DrawPolygon(pen, new[] { new PointF(cx, y + h * 0.14f), new PointF(x + w * 0.9f, y + h * 0.36f), new PointF(cx, y + h * 0.58f), new PointF(x + w * 0.1f, y + h * 0.36f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.1f, y + h * 0.62f), new PointF(cx, y + h * 0.84f), new PointF(x + w * 0.9f, y + h * 0.62f) });
                break;

            case IconKind.Pulse:
                g.DrawLines(pen, new[]
                {
                    new PointF(x + w * 0.06f, cy), new PointF(x + w * 0.28f, cy), new PointF(x + w * 0.4f, y + h * 0.2f),
                    new PointF(x + w * 0.56f, y + h * 0.82f), new PointF(x + w * 0.68f, cy), new PointF(x + w * 0.94f, cy),
                });
                break;

            case IconKind.Sliders:
                for (var i = 0; i < 3; i++)
                {
                    var ly = y + h * (0.24f + i * 0.26f);
                    g.DrawLine(pen, x + w * 0.1f, ly, x + w * 0.9f, ly);
                }
                g.FillEllipse(brush, x + w * 0.6f - 2.4f, y + h * 0.24f - 2.4f, 4.8f, 4.8f);
                g.FillEllipse(brush, x + w * 0.32f - 2.4f, y + h * 0.5f - 2.4f, 4.8f, 4.8f);
                g.FillEllipse(brush, x + w * 0.64f - 2.4f, y + h * 0.76f - 2.4f, 4.8f, 4.8f);
                break;

            case IconKind.Info:
                g.DrawEllipse(pen, x + w * 0.1f, y + h * 0.1f, w * 0.8f, h * 0.8f);
                g.DrawLine(pen, cx, y + h * 0.46f, cx, y + h * 0.68f);
                g.FillEllipse(brush, cx - 1.3f, y + h * 0.31f - 1.3f, 2.6f, 2.6f);
                break;

            case IconKind.Mouse:
                // Body outline with the split between the left and right button.
                DrawRoundRectPath(g, pen, x + w * 0.24f, y + h * 0.08f, w * 0.52f, h * 0.84f, w * 0.26f);
                g.DrawLine(pen, cx, y + h * 0.08f, cx, y + h * 0.36f);
                g.DrawLine(pen, x + w * 0.24f, y + h * 0.36f, x + w * 0.76f, y + h * 0.36f);
                using (var wheelPen = new Pen(color, stroke + 0.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(wheelPen, cx, y + h * 0.2f, cx, y + h * 0.3f);
                break;

            case IconKind.Play:
                g.FillPolygon(brush, new[] { new PointF(x + w * 0.3f, y + h * 0.18f), new PointF(x + w * 0.82f, cy), new PointF(x + w * 0.3f, y + h * 0.82f) });
                break;

            case IconKind.Pause:
                g.FillRectangle(brush, x + w * 0.28f, y + h * 0.2f, w * 0.15f, h * 0.6f);
                g.FillRectangle(brush, x + w * 0.57f, y + h * 0.2f, w * 0.15f, h * 0.6f);
                break;

            case IconKind.Stop:
                Ui.FillRound(g, color, new RectangleF(x + w * 0.24f, y + h * 0.24f, w * 0.52f, h * 0.52f), 1.5f);
                break;

            case IconKind.Record:
                g.FillEllipse(brush, x + w * 0.26f, y + h * 0.26f, w * 0.48f, h * 0.48f);
                break;

            case IconKind.Plus:
                g.DrawLine(pen, cx, y + h * 0.2f, cx, y + h * 0.8f);
                g.DrawLine(pen, x + w * 0.2f, cy, x + w * 0.8f, cy);
                break;

            case IconKind.Edit:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.16f, y + h * 0.84f), new PointF(x + w * 0.2f, y + h * 0.62f), new PointF(x + w * 0.7f, y + h * 0.12f), new PointF(x + w * 0.88f, y + h * 0.3f), new PointF(x + w * 0.38f, y + h * 0.8f), new PointF(x + w * 0.16f, y + h * 0.84f) });
                break;

            case IconKind.Copy:
                DrawRoundedSquare(g, pen, x + w * 0.32f, y + h * 0.3f, w * 0.56f, h * 0.58f, 2);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.68f, y + h * 0.3f), new PointF(x + w * 0.68f, y + h * 0.12f), new PointF(x + w * 0.12f, y + h * 0.12f), new PointF(x + w * 0.12f, y + h * 0.68f), new PointF(x + w * 0.32f, y + h * 0.68f) });
                break;

            case IconKind.Trash:
                g.DrawLine(pen, x + w * 0.14f, y + h * 0.26f, x + w * 0.86f, y + h * 0.26f);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.36f, y + h * 0.26f), new PointF(x + w * 0.38f, y + h * 0.12f), new PointF(x + w * 0.62f, y + h * 0.12f), new PointF(x + w * 0.64f, y + h * 0.26f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.24f, y + h * 0.26f), new PointF(x + w * 0.3f, y + h * 0.88f), new PointF(x + w * 0.7f, y + h * 0.88f), new PointF(x + w * 0.76f, y + h * 0.26f) });
                g.DrawLine(pen, x + w * 0.43f, y + h * 0.44f, x + w * 0.44f, y + h * 0.72f);
                g.DrawLine(pen, x + w * 0.57f, y + h * 0.44f, x + w * 0.56f, y + h * 0.72f);
                break;

            case IconKind.Upload:
                g.DrawLine(pen, cx, y + h * 0.64f, cx, y + h * 0.14f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.2f, y + h * 0.32f), new PointF(cx, y + h * 0.14f), new PointF(cx + w * 0.2f, y + h * 0.32f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.14f, y + h * 0.62f), new PointF(x + w * 0.14f, y + h * 0.86f), new PointF(x + w * 0.86f, y + h * 0.86f), new PointF(x + w * 0.86f, y + h * 0.62f) });
                break;

            case IconKind.Download:
                g.DrawLine(pen, cx, y + h * 0.14f, cx, y + h * 0.64f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.2f, y + h * 0.46f), new PointF(cx, y + h * 0.64f), new PointF(cx + w * 0.2f, y + h * 0.46f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.14f, y + h * 0.62f), new PointF(x + w * 0.14f, y + h * 0.86f), new PointF(x + w * 0.86f, y + h * 0.86f), new PointF(x + w * 0.86f, y + h * 0.62f) });
                break;

            case IconKind.Check:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.16f, y + h * 0.52f), new PointF(x + w * 0.4f, y + h * 0.76f), new PointF(x + w * 0.84f, y + h * 0.26f) });
                break;

            case IconKind.Close:
                g.DrawLine(pen, x + w * 0.26f, y + h * 0.26f, x + w * 0.74f, y + h * 0.74f);
                g.DrawLine(pen, x + w * 0.74f, y + h * 0.26f, x + w * 0.26f, y + h * 0.74f);
                break;

            case IconKind.ChevronRight:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.38f, y + h * 0.22f), new PointF(x + w * 0.64f, cy), new PointF(x + w * 0.38f, y + h * 0.78f) });
                break;

            case IconKind.ChevronDown:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.22f, y + h * 0.38f), new PointF(cx, y + h * 0.62f), new PointF(x + w * 0.78f, y + h * 0.38f) });
                break;

            case IconKind.ChevronUp:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.22f, y + h * 0.62f), new PointF(cx, y + h * 0.38f), new PointF(x + w * 0.78f, y + h * 0.62f) });
                break;

            case IconKind.ArrowUp:
                g.DrawLine(pen, cx, y + h * 0.84f, cx, y + h * 0.18f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.22f, y + h * 0.4f), new PointF(cx, y + h * 0.18f), new PointF(cx + w * 0.22f, y + h * 0.4f) });
                break;

            case IconKind.ArrowDown:
                g.DrawLine(pen, cx, y + h * 0.16f, cx, y + h * 0.82f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.22f, y + h * 0.6f), new PointF(cx, y + h * 0.82f), new PointF(cx + w * 0.22f, y + h * 0.6f) });
                break;

            case IconKind.ArrowRight:
                g.DrawLine(pen, x + w * 0.18f, cy, x + w * 0.82f, cy);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.58f, y + h * 0.28f), new PointF(x + w * 0.82f, cy), new PointF(x + w * 0.58f, y + h * 0.72f) });
                break;

            case IconKind.Power:
                g.DrawArc(pen, x + w * 0.16f, y + h * 0.22f, w * 0.68f, h * 0.68f, -55, 290);
                g.DrawLine(pen, cx, y + h * 0.1f, cx, y + h * 0.46f);
                break;

            case IconKind.Sun:
                g.DrawEllipse(pen, cx - w * 0.17f, cy - h * 0.17f, w * 0.34f, h * 0.34f);
                for (var i = 0; i < 8; i++)
                {
                    var a = i * MathF.PI / 4f;
                    g.DrawLine(pen, cx + MathF.Cos(a) * w * 0.32f, cy + MathF.Sin(a) * h * 0.32f, cx + MathF.Cos(a) * w * 0.43f, cy + MathF.Sin(a) * h * 0.43f);
                }
                break;

            case IconKind.Moon:
                using (var moonPath = new GraphicsPath())
                {
                    moonPath.AddArc(x + w * 0.14f, y + h * 0.1f, w * 0.72f, h * 0.8f, 60, 240);
                    moonPath.AddArc(x + w * 0.34f, y + h * 0.16f, w * 0.6f, h * 0.7f, 150, -190);
                    moonPath.CloseFigure();
                    g.FillPath(brush, moonPath);
                }
                break;

            case IconKind.Minimize:
                g.DrawLine(pen, x + w * 0.26f, cy, x + w * 0.74f, cy);
                break;

            case IconKind.Maximize:
                g.DrawRectangle(pen, x + w * 0.26f, y + h * 0.26f, w * 0.48f, h * 0.48f);
                break;

            case IconKind.Restore:
                g.DrawRectangle(pen, x + w * 0.2f, y + h * 0.32f, w * 0.48f, h * 0.48f);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.36f, y + h * 0.32f), new PointF(x + w * 0.36f, y + h * 0.2f), new PointF(x + w * 0.8f, y + h * 0.2f), new PointF(x + w * 0.8f, y + h * 0.64f), new PointF(x + w * 0.68f, y + h * 0.64f) });
                break;

            case IconKind.Refresh:
                g.DrawArc(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f, -40, 290);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.6f, y + h * 0.1f), new PointF(x + w * 0.84f, y + h * 0.22f), new PointF(x + w * 0.68f, y + h * 0.4f) });
                break;

            case IconKind.Warning:
                g.DrawLines(pen, new[] { new PointF(cx, y + h * 0.14f), new PointF(x + w * 0.92f, y + h * 0.84f), new PointF(x + w * 0.08f, y + h * 0.84f), new PointF(cx, y + h * 0.14f) });
                g.DrawLine(pen, cx, y + h * 0.4f, cx, y + h * 0.6f);
                g.FillEllipse(brush, cx - 1.3f, y + h * 0.7f - 1.3f, 2.6f, 2.6f);
                break;

            case IconKind.Folder:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.1f, y + h * 0.3f), new PointF(x + w * 0.1f, y + h * 0.82f), new PointF(x + w * 0.9f, y + h * 0.82f), new PointF(x + w * 0.9f, y + h * 0.34f), new PointF(x + w * 0.46f, y + h * 0.34f), new PointF(x + w * 0.38f, y + h * 0.2f), new PointF(x + w * 0.1f, y + h * 0.2f), new PointF(x + w * 0.1f, y + h * 0.3f) });
                break;
        }

        g.Restore(state);
    }

    private static void DrawRoundedSquare(Graphics g, Pen pen, float x, float y, float w, float h, float rad)
    {
        using var path = Ui.Round(new RectangleF(x, y, w, h), rad);
        g.DrawPath(pen, path);
    }

    private static void DrawRoundRectPath(Graphics g, Pen pen, float x, float y, float w, float h, float rad)
    {
        using var path = Ui.Round(new RectangleF(x, y, w, h), rad);
        g.DrawPath(pen, path);
    }
}
