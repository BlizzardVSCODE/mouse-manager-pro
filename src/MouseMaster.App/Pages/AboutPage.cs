using MouseMaster.Core.Localization;

namespace MouseMaster.App.Pages;

/// <summary>About page: logo, version, feature list, engine and license info.</summary>
public sealed class AboutPage : PageBase
{
    public AboutPage(AppController controller) : base(controller)
    {
        AutoScroll = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);
        var w = ContentW;
        var x = 40;
        var y = 34;

        // Logo tile
        var logo = new RectangleF(x, y, 68, 68);
        Ui.FillGradientRound(g, pal.Primary, pal.Accent, logo, 18, 135f);
        Ui.FillRound(g, Color.FromArgb(0x06, 0x12, 0x2B), new RectangleF(logo.X + 21, logo.Y + 12, 26, 44), 13f);
        Ui.FillRound(g, pal.Accent, new RectangleF(logo.X + 31, logo.Y + 18, 6.5f, 14), 3.2f);

        var titleX = x + 88;
        Ui.Text(g, L.T("about.title"), Ui.Font(30, FontStyle.Bold), pal.Text, titleX, y + 2, w - 260, 40);
        Ui.Text(g, L.T("about.tagline"), Ui.Body, pal.Muted, titleX, y + 42, w - 200, 24);

        var version = "v" + (typeof(AboutPage).Assembly.GetName().Version?.ToString(3) ?? "1.0.0");
        var pillText = version + " · MIT";
        var pillW = Ui.Measure(pillText, Ui.Font(12, FontStyle.Bold, mono: true)).Width + 30;
        var pill = new RectangleF(x + w - pillW, y + 12, pillW, 30);
        Ui.FillRound(g, pal.Surface2, pill, 15);
        Ui.StrokeRound(g, pal.Border, 1f, pill, 15);
        Ui.Text(g, pillText, Ui.Font(12, FontStyle.Bold, mono: true), pal.Muted, new Rectangle((int)pill.X, (int)pill.Y, (int)pill.Width, (int)pill.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Description
        var descY = y + 92;
        var descW = Math.Min(780, w);
        var descSize = TextRenderer.MeasureText(g, L.T("about.description"), Ui.Body, new Size(descW, 200), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        Ui.Text(g, L.T("about.description"), Ui.Body, pal.Muted, new Rectangle(x, descY, descW, descSize.Height + 6), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        // Feature card
        var featY = descY + descSize.Height + 22;
        var featH = 244;
        var featRect = new RectangleF(x, featY, w, featH);
        Ui.FillRound(g, pal.Surface, featRect, 18);
        Ui.StrokeRound(g, pal.Border, 1f, featRect, 18);
        Ui.Text(g, L.T("about.features").ToUpperInvariant(), Ui.CaptionSemi, pal.Primary, x + 22, featY + 16, 240, 16);

        var items = new[] { "about.f1", "about.f2", "about.f3", "about.f4", "about.f5", "about.f6", "about.f7", "about.f8" };
        var colW = (w - 44 - 24) / 2;
        var rowH = 44;
        for (var i = 0; i < items.Length; i++)
        {
            var col = i % 2;
            var row = i / 2;
            var ix = x + 22 + col * (colW + 24);
            var iy = featY + 46 + row * rowH;
            using (var circle = new SolidBrush(pal.AccentSoft))
                g.FillEllipse(circle, ix, iy + 7, 22, 22);
            IconPainter.Draw(g, IconKind.Check, new RectangleF(ix + 5, iy + 12, 12, 12), pal.Accent, 1.9f);
            Ui.Text(g, L.T(items[i]), Ui.Small, pal.Text, new Rectangle(ix + 32, iy, colW - 32, 36), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        // Meta card
        var metaY = featY + featH + 14;
        var metaH = 132;
        var metaRect = new RectangleF(x, metaY, w, metaH);
        Ui.FillRound(g, pal.Surface2, metaRect, 16);
        Ui.StrokeRound(g, pal.Border, 1f, metaRect, 16);
        Ui.Text(g, L.T("about.engine"), Ui.CaptionSemi, pal.Primary, x + 22, metaY + 16, 120, 18);
        Ui.Text(g, L.T("about.engineValue"), Ui.Mono, pal.Text, new Rectangle(x + 130, metaY + 14, w - 152, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.T("about.platform"), Ui.CaptionSemi, pal.Primary, x + 22, metaY + 48, 120, 18);
        Ui.Text(g, L.T("about.platformValue"), Ui.Small, pal.Text, new Rectangle(x + 130, metaY + 46, w - 152, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.T("about.license"), Ui.CaptionSemi, pal.Primary, x + 22, metaY + 80, 120, 18);
        Ui.Text(g, L.T("about.licenseValue"), Ui.Small, pal.Text, new Rectangle(x + 130, metaY + 78, w - 152, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.T("about.inspired"), Ui.Caption, pal.Muted, new Rectangle(x, metaY + metaH + 12, w, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}
