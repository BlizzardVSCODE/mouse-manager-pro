using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

namespace MouseMaster.App;

/// <summary>Colour set for one theme.</summary>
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
}

public static class Theme
{
    public static readonly Palette Dark = new()
    {
        IsDark = true,
        Bg = Color.FromArgb(0x0B, 0x0F, 0x1A),
        Surface = Color.FromArgb(0x11, 0x18, 0x27),
        Surface2 = Color.FromArgb(0x18, 0x21, 0x36),
        Hover = Color.FromArgb(0x1E, 0x2A, 0x44),
        Text = Color.FromArgb(0xE8, 0xED, 0xF7),
        Muted = Color.FromArgb(0x8C, 0x9A, 0xB5),
        Border = Color.FromArgb(0x24, 0x30, 0x49),
        Primary = Color.FromArgb(0x4C, 0x8D, 0xFF),
        PrimarySoft = Color.FromArgb(0x1D, 0x30, 0x5C),
        OnPrimary = Color.FromArgb(0x06, 0x12, 0x2B),
        Accent = Color.FromArgb(0x3D, 0xDC, 0x97),
        AccentSoft = Color.FromArgb(0x14, 0x38, 0x30),
        Danger = Color.FromArgb(0xFF, 0x6B, 0x6B),
        DangerSoft = Color.FromArgb(0x3A, 0x1D, 0x24),
    };

    public static readonly Palette Light = new()
    {
        IsDark = false,
        Bg = Color.FromArgb(0xF4, 0xF6, 0xFB),
        Surface = Color.FromArgb(0xFF, 0xFF, 0xFF),
        Surface2 = Color.FromArgb(0xEE, 0xF2, 0xF9),
        Hover = Color.FromArgb(0xE6, 0xEC, 0xF7),
        Text = Color.FromArgb(0x10, 0x18, 0x28),
        Muted = Color.FromArgb(0x5B, 0x66, 0x7A),
        Border = Color.FromArgb(0xE1, 0xE7, 0xF0),
        Primary = Color.FromArgb(0x25, 0x63, 0xEB),
        PrimarySoft = Color.FromArgb(0xE0, 0xEA, 0xFF),
        OnPrimary = Color.FromArgb(0xFF, 0xFF, 0xFF),
        Accent = Color.FromArgb(0x0E, 0x9F, 0x6E),
        AccentSoft = Color.FromArgb(0xDD, 0xF5, 0xEA),
        Danger = Color.FromArgb(0xDC, 0x26, 0x26),
        DangerSoft = Color.FromArgb(0xFC, 0xE4, 0xE4),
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

/// <summary>Fonts and drawing helpers with a consistent modern look.</summary>
public static class Ui
{
    public static readonly string UiFamily = Pick("Segoe UI Variable Display", "Segoe UI", "Arial");
    public static readonly string MonoFamily = Pick("Cascadia Mono", "Consolas", "Courier New");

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

    public static Font H1 => Font(32, FontStyle.Bold);
    public static Font H2 => Font(22, FontStyle.Bold);
    public static Font H3 => Font(16, FontStyle.Bold);
    public static Font Body => Font(14.5f);
    public static Font BodySemi => Font(14.5f, FontStyle.Bold);
    public static Font Small => Font(13);
    public static Font SmallSemi => Font(13, FontStyle.Bold);
    public static Font Caption => Font(11.5f);
    public static Font CaptionSemi => Font(11.5f, FontStyle.Bold);
    public static Font Mono => Font(13, FontStyle.Regular, mono: true);
    public static Font MonoSemi => Font(13, FontStyle.Bold, mono: true);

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
        using var path = Round(rect, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    public static void StrokeRound(Graphics g, Color color, float width, RectangleF rect, float radius)
    {
        using var path = Round(rect, radius);
        using var pen = new Pen(color, width) { Alignment = PenAlignment.Center };
        g.DrawPath(pen, path);
    }

    public static void FillGradientRound(Graphics g, Color from, Color to, RectangleF rect, float radius, float angle = 135f)
    {
        using var path = Round(rect, radius);
        using var brush = new LinearGradientBrush(new RectangleF(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4), from, to, angle);
        g.FillPath(brush, path);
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
}

/// <summary>Small hand-drawn vector icons, so no icon font or image assets are needed.</summary>
public static class IconPainter
{
    public static void Draw(Graphics g, IconKind kind, RectangleF r, Color color, float stroke = 1.7f)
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
                DrawRoundedSquare(g, pen, x + w * 0.08f, y + h * 0.08f, w * 0.36f, h * 0.36f, 2);
                DrawRoundedSquare(g, pen, x + w * 0.56f, y + h * 0.08f, w * 0.36f, h * 0.36f, 2);
                DrawRoundedSquare(g, pen, x + w * 0.08f, y + h * 0.56f, w * 0.36f, h * 0.36f, 2);
                DrawRoundedSquare(g, pen, x + w * 0.56f, y + h * 0.56f, w * 0.36f, h * 0.36f, 2);
                break;

            case IconKind.Layers:
                g.DrawPolygon(pen, new[] { new PointF(cx, y + h * 0.12f), new PointF(x + w * 0.92f, y + h * 0.36f), new PointF(cx, y + h * 0.6f), new PointF(x + w * 0.08f, y + h * 0.36f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.08f, y + h * 0.56f), new PointF(cx, y + h * 0.8f), new PointF(x + w * 0.92f, y + h * 0.56f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.08f, y + h * 0.74f), new PointF(cx, y + h * 0.98f), new PointF(x + w * 0.92f, y + h * 0.74f) });
                break;

            case IconKind.Pulse:
                g.DrawLines(pen, new[]
                {
                    new PointF(x + w * 0.05f, cy), new PointF(x + w * 0.28f, cy), new PointF(x + w * 0.4f, y + h * 0.18f),
                    new PointF(x + w * 0.56f, y + h * 0.84f), new PointF(x + w * 0.68f, cy), new PointF(x + w * 0.95f, cy),
                });
                break;

            case IconKind.Sliders:
                for (var i = 0; i < 3; i++)
                {
                    var ly = y + h * (0.2f + i * 0.3f);
                    g.DrawLine(pen, x + w * 0.08f, ly, x + w * 0.92f, ly);
                    var kx = x + w * (i == 1 ? 0.34f : 0.66f);
                    using var bg = new SolidBrush(color);
                    g.FillEllipse(Brushes.Transparent, 0, 0, 0, 0);
                }
                g.FillEllipse(brush, x + w * 0.56f - 2.2f, y + h * 0.2f - 2.2f, 4.4f, 4.4f);
                g.FillEllipse(brush, x + w * 0.26f - 2.2f, y + h * 0.5f - 2.2f, 4.4f, 4.4f);
                g.FillEllipse(brush, x + w * 0.56f - 2.2f, y + h * 0.8f - 2.2f, 4.4f, 4.4f);
                break;

            case IconKind.Info:
                g.DrawEllipse(pen, x + w * 0.08f, y + h * 0.08f, w * 0.84f, h * 0.84f);
                g.DrawLine(pen, cx, y + h * 0.44f, cx, y + h * 0.68f);
                g.FillEllipse(brush, cx - 1.4f, y + h * 0.28f - 1.4f, 2.8f, 2.8f);
                break;

            case IconKind.Mouse:
                g.DrawRoundRectPath(pen, x + w * 0.22f, y + h * 0.06f, w * 0.56f, h * 0.88f, w * 0.28f);
                g.DrawLine(pen, cx, y + h * 0.06f, cx, y + h * 0.36f);
                using (var wheelPen = new Pen(color, stroke + 0.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(wheelPen, cx, y + h * 0.2f, cx, y + h * 0.32f);
                break;

            case IconKind.Play:
                g.FillPolygon(brush, new[] { new PointF(x + w * 0.3f, y + h * 0.16f), new PointF(x + w * 0.84f, cy), new PointF(x + w * 0.3f, y + h * 0.84f) });
                break;

            case IconKind.Pause:
                using (var b = new SolidBrush(color))
                {
                    g.FillRectangle(b, x + w * 0.26f, y + h * 0.18f, w * 0.17f, h * 0.64f);
                    g.FillRectangle(b, x + w * 0.57f, y + h * 0.18f, w * 0.17f, h * 0.64f);
                }
                break;

            case IconKind.Plus:
                g.DrawLine(pen, cx, y + h * 0.2f, cx, y + h * 0.8f);
                g.DrawLine(pen, x + w * 0.2f, cy, x + w * 0.8f, cy);
                break;

            case IconKind.Edit:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.16f, y + h * 0.84f), new PointF(x + w * 0.2f, y + h * 0.62f), new PointF(x + w * 0.7f, y + h * 0.12f), new PointF(x + w * 0.88f, y + h * 0.3f), new PointF(x + w * 0.38f, y + h * 0.8f), new PointF(x + w * 0.16f, y + h * 0.84f) });
                break;

            case IconKind.Copy:
                DrawRoundedSquare(g, pen, x + w * 0.32f, y + h * 0.3f, w * 0.58f, h * 0.6f, 2);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.68f, y + h * 0.3f), new PointF(x + w * 0.68f, y + h * 0.12f), new PointF(x + w * 0.1f, y + h * 0.12f), new PointF(x + w * 0.1f, y + h * 0.68f), new PointF(x + w * 0.32f, y + h * 0.68f) });
                break;

            case IconKind.Trash:
                g.DrawLine(pen, x + w * 0.14f, y + h * 0.26f, x + w * 0.86f, y + h * 0.26f);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.36f, y + h * 0.26f), new PointF(x + w * 0.38f, y + h * 0.1f), new PointF(x + w * 0.62f, y + h * 0.1f), new PointF(x + w * 0.64f, y + h * 0.26f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.22f, y + h * 0.26f), new PointF(x + w * 0.28f, y + h * 0.9f), new PointF(x + w * 0.72f, y + h * 0.9f), new PointF(x + w * 0.78f, y + h * 0.26f) });
                g.DrawLine(pen, x + w * 0.42f, y + h * 0.44f, x + w * 0.44f, y + h * 0.74f);
                g.DrawLine(pen, x + w * 0.58f, y + h * 0.44f, x + w * 0.56f, y + h * 0.74f);
                break;

            case IconKind.Upload:
                g.DrawLine(pen, cx, y + h * 0.66f, cx, y + h * 0.12f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.2f, y + h * 0.32f), new PointF(cx, y + h * 0.12f), new PointF(cx + w * 0.2f, y + h * 0.32f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.12f, y + h * 0.62f), new PointF(x + w * 0.12f, y + h * 0.88f), new PointF(x + w * 0.88f, y + h * 0.88f), new PointF(x + w * 0.88f, y + h * 0.62f) });
                break;

            case IconKind.Download:
                g.DrawLine(pen, cx, y + h * 0.12f, cx, y + h * 0.66f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.2f, y + h * 0.46f), new PointF(cx, y + h * 0.66f), new PointF(cx + w * 0.2f, y + h * 0.46f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.12f, y + h * 0.62f), new PointF(x + w * 0.12f, y + h * 0.88f), new PointF(x + w * 0.88f, y + h * 0.88f), new PointF(x + w * 0.88f, y + h * 0.62f) });
                break;

            case IconKind.Check:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.14f, y + h * 0.52f), new PointF(x + w * 0.4f, y + h * 0.78f), new PointF(x + w * 0.86f, y + h * 0.24f) });
                break;

            case IconKind.Close:
                g.DrawLine(pen, x + w * 0.24f, y + h * 0.24f, x + w * 0.76f, y + h * 0.76f);
                g.DrawLine(pen, x + w * 0.76f, y + h * 0.24f, x + w * 0.24f, y + h * 0.76f);
                break;

            case IconKind.ChevronRight:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.36f, y + h * 0.2f), new PointF(x + w * 0.66f, cy), new PointF(x + w * 0.36f, y + h * 0.8f) });
                break;

            case IconKind.ChevronDown:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.2f, y + h * 0.36f), new PointF(cx, y + h * 0.64f), new PointF(x + w * 0.8f, y + h * 0.36f) });
                break;

            case IconKind.ChevronUp:
                g.DrawLines(pen, new[] { new PointF(x + w * 0.2f, y + h * 0.64f), new PointF(cx, y + h * 0.36f), new PointF(x + w * 0.8f, y + h * 0.64f) });
                break;

            case IconKind.ArrowUp:
                g.DrawLine(pen, cx, y + h * 0.86f, cx, y + h * 0.16f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.24f, y + h * 0.4f), new PointF(cx, y + h * 0.16f), new PointF(cx + w * 0.24f, y + h * 0.4f) });
                break;

            case IconKind.ArrowDown:
                g.DrawLine(pen, cx, y + h * 0.14f, cx, y + h * 0.84f);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.24f, y + h * 0.6f), new PointF(cx, y + h * 0.84f), new PointF(cx + w * 0.24f, y + h * 0.6f) });
                break;

            case IconKind.ArrowRight:
                g.DrawLine(pen, x + w * 0.16f, cy, x + w * 0.84f, cy);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.58f, y + h * 0.26f), new PointF(x + w * 0.84f, cy), new PointF(x + w * 0.58f, y + h * 0.74f) });
                break;

            case IconKind.Power:
                g.DrawArc(pen, x + w * 0.14f, y + h * 0.2f, w * 0.72f, h * 0.72f, -55, 290);
                g.DrawLine(pen, cx, y + h * 0.08f, cx, y + h * 0.46f);
                break;

            case IconKind.Sun:
                g.DrawEllipse(pen, cx - w * 0.18f, cy - h * 0.18f, w * 0.36f, h * 0.36f);
                for (var i = 0; i < 8; i++)
                {
                    var a = i * MathF.PI / 4f;
                    g.DrawLine(pen, cx + MathF.Cos(a) * w * 0.32f, cy + MathF.Sin(a) * h * 0.32f, cx + MathF.Cos(a) * w * 0.44f, cy + MathF.Sin(a) * h * 0.44f);
                }
                break;

            case IconKind.Moon:
                using (var moonPath = new GraphicsPath())
                {
                    moonPath.AddArc(x + w * 0.14f, y + h * 0.1f, w * 0.72f, h * 0.8f, 60, 240);
                    moonPath.AddArc(x + w * 0.34f, y + h * 0.16f, w * 0.6f, h * 0.7f, 150, -190);
                    moonPath.CloseFigure();
                    using var mb = new SolidBrush(color);
                    g.FillPath(mb, moonPath);
                }
                break;

            case IconKind.Minimize:
                g.DrawLine(pen, x + w * 0.24f, cy, x + w * 0.76f, cy);
                break;

            case IconKind.Maximize:
                g.DrawRectangle(pen, x + w * 0.24f, y + h * 0.24f, w * 0.52f, h * 0.52f);
                break;

            case IconKind.Restore:
                g.DrawRectangle(pen, x + w * 0.18f, y + h * 0.3f, w * 0.5f, h * 0.5f);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.36f, y + h * 0.3f), new PointF(x + w * 0.36f, y + h * 0.18f), new PointF(x + w * 0.82f, y + h * 0.18f), new PointF(x + w * 0.82f, y + h * 0.64f), new PointF(x + w * 0.68f, y + h * 0.64f) });
                break;

            case IconKind.Refresh:
                g.DrawArc(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f, -40, 290);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.6f, y + h * 0.08f), new PointF(x + w * 0.86f, y + h * 0.2f), new PointF(x + w * 0.68f, y + h * 0.4f) });
                break;

            case IconKind.Warning:
                g.DrawLines(pen, new[] { new PointF(cx, y + h * 0.12f), new PointF(x + w * 0.94f, y + h * 0.86f), new PointF(x + w * 0.06f, y + h * 0.86f), new PointF(cx, y + h * 0.12f) });
                g.DrawLine(pen, cx, y + h * 0.4f, cx, y + h * 0.62f);
                g.FillEllipse(brush, cx - 1.4f, y + h * 0.71f - 1.4f, 2.8f, 2.8f);
                break;
        }

        g.Restore(state);
    }

    private static void DrawRoundedSquare(Graphics g, Pen pen, float x, float y, float w, float h, float rad)
    {
        using var path = Ui.Round(new RectangleF(x, y, w, h), rad);
        g.DrawPath(pen, path);
    }

    private static void DrawRoundRectPath(this Graphics g, Pen pen, float x, float y, float w, float h, float rad)
    {
        using var path = Ui.Round(new RectangleF(x, y, w, h), rad);
        g.DrawPath(pen, path);
    }
}
