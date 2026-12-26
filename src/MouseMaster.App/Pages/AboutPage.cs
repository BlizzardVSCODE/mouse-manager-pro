using MouseMaster.Core.Localization;

namespace MouseMaster.App.Pages;

/// <summary>About page: brand sheet with version, what the app does, platform and license rows.</summary>
public sealed class AboutPage : PageBase
{
    private const int X = Space.PageX;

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
        var y = Space.PageTop;

        // Brand block: mark, name, tagline, version on the right.
        Brand.DrawMark(g, new RectangleF(X, y, 56, 56));
        var titleX = X + 72;
        Ui.Text(g, L.T("about.title"), Ui.H1, pal.Text, titleX, y + 2, w - 220, 32);
        Ui.Text(g, L.T("about.tagline"), Ui.Small, pal.Muted, new Rectangle(titleX, y + 34, w - 220, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        var version = "v" + (typeof(AboutPage).Assembly.GetName().Version?.ToString(3) ?? "1.0.0") + "  MIT";
        Ui.Text(g, version, Ui.Mono, pal.Muted, new Rectangle(X + w - 200, y + 20, 200, 20), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using (var pen = new Pen(pal.Border, 1f)) g.DrawLine(pen, X, y + 76, X + w, y + 76);

        // Description
        var descY = y + 94;
        var descW = Math.Min(720, w);
        var descH = TextRenderer.MeasureText(g, L.T("about.description"), Ui.Body, new Size(descW, 200), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        Ui.Text(g, L.T("about.description"), Ui.Body, pal.Muted, new Rectangle(X, descY, descW, descH + 6), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        // Feature list: two columns of plain rows with a small amber check and hairline dividers.
        var featY = descY + descH + 28;
        Ui.Text(g, L.T("about.features"), Ui.SmallSemi, pal.Text, X, featY, w, 18);
        var items = new[] { "about.f1", "about.f2", "about.f3", "about.f4", "about.f5", "about.f6", "about.f7", "about.f8" };
        var colGap = 32;
        var colW = (w - colGap) / 2;
        var qRowH = 36;
        var listY = featY + 28;
        const int rows = 4;
        for (var row = 0; row < rows; row++)
        {
            var lineY = listY + row * qRowH + qRowH;
            using (var pen = new Pen(pal.Border, 1f))
            {
                g.DrawLine(pen, X, lineY, X + colW, lineY);
                g.DrawLine(pen, X + colW + colGap, lineY, X + colW + colGap + colW, lineY);
            }
        }
        for (var i = 0; i < items.Length; i++)
        {
            var col = i % 2;
            var row = i / 2;
            var ix = X + col * (colW + colGap);
            var iy = listY + row * qRowH;
            IconPainter.Draw(g, IconKind.Check, new RectangleF(ix + 2, iy + 10, 14, 14), pal.Muted, 1.8f);
            Ui.Text(g, L.T(items[i]), Ui.Small, pal.Text, new Rectangle(ix + 26, iy, colW - 26, qRowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        // Meta rows
        var metaY = listY + rows * qRowH + 24;
        var meta = new[]
        {
            (L.T("about.engine"), L.T("about.engineValue"), true),
            (L.T("about.platform"), L.T("about.platformValue"), false),
            (L.T("about.license"), L.T("about.licenseValue"), false),
        };
        var metaW = Math.Min(720, w);
        for (var i = 0; i < meta.Length; i++)
        {
            var ry = metaY + i * 34;
            Ui.Text(g, meta[i].Item1, Ui.Small, pal.Muted, X, ry, 150, 34, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            Ui.Text(g, meta[i].Item2, meta[i].Item3 ? Ui.Mono : Ui.Small, pal.Text, new Rectangle(X + 160, ry, metaW - 160, 34), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            using var pen = new Pen(pal.Border, 1f);
            g.DrawLine(pen, X, ry + 34, X + metaW, ry + 34);
        }

        // Note
        var noteY = metaY + meta.Length * 34 + 16;
        Ui.Text(g, L.T("about.inspired"), Ui.Caption, pal.Muted, new Rectangle(X, noteY, metaW, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
    }
}
