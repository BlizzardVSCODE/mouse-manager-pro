using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>
/// Command palette for picking an action. One search box on top, grouped rows with name,
/// plain description and a keycap chip, keyboard first with a 180 ms fade.
/// </summary>
public sealed class ActionPaletteDialog : Form
{
    public const int FadeMs = 180;
    private const int DialogW = 560;
    private const int HeaderH = 60;
    private const int GroupH = 28;
    private const int RowH = 52;
    private const int FooterH = 40;
    private const int Pad = 8;

    private readonly AppController _controller;
    private readonly bool _keyOnly;
    private readonly TextBox _box;
    private readonly System.Windows.Forms.Timer _fade = new() { Interval = 15 };
    private IReadOnlyList<CatalogAction> _results = Array.Empty<CatalogAction>();
    private int _selected;

    public ButtonAction? Result { get; private set; }
    public CatalogAction? Picked { get; private set; }

    private sealed class Row
    {
        public bool Header;
        public string Title = "";
        public CatalogAction? Action;
        public int ItemIndex = -1;
        public Rectangle Rect;
    }

    public ActionPaletteDialog(AppController controller, string initialQuery = "", bool keyOnly = false)
    {
        _controller = controller;
        _keyOnly = keyOnly;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Theme.Current.Surface;
        DoubleBuffered = true;
        AccessibleName = L.T("palette.title");
        Opacity = 0;

        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = Ui.Body,
            BackColor = Theme.Current.Surface,
            ForeColor = Theme.Current.Text,
            AccessibleName = L.T("palette.title"),
            Text = initialQuery ?? "",
        };
        _box.TextChanged += (_, _) => { OnQueryChanged(); Invalidate(); };
        _box.KeyDown += OnBoxKeyDown;
        Controls.Add(_box);

        _fade.Tick += (_, _) =>
        {
            Opacity = Math.Min(1, Opacity + _fade.Interval / (double)FadeMs * 1.15);
            if (Opacity >= 1) _fade.Stop();
        };

        _results = ActionSearch.Search(_box.Text, _keyOnly);
        _selected = 0;
        ApplyLayout();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            var pref = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(Handle, 33, ref pref, sizeof(int));
        }
        catch { /* older Windows builds */ }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CenterOnOwner();
        _box.Focus();
        _box.SelectAll();
        _fade.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _fade.Stop();
        _fade.Dispose();
        base.OnFormClosed(e);
    }

    private void CenterOnOwner()
    {
        var owner = Owner;
        if (owner != null && !owner.IsDisposed && owner.Visible)
        {
            Location = new Point(owner.Left + (owner.Width - Width) / 2, owner.Top + (owner.Height - Height) / 2);
        }
        else
        {
            Location = new Point((Screen.PrimaryScreen?.WorkingArea.Width ?? 1280) / 2 - Width / 2, (Screen.PrimaryScreen?.WorkingArea.Height ?? 800) / 2 - Height / 2);
        }
    }

    // ------------------------------------------------------------------ search

    private void OnQueryChanged()
    {
        _results = ActionSearch.Search(_box.Text, _keyOnly);
        _selected = 0;
        ApplyLayout();
        Invalidate();
    }

    private int VisibleCount => Math.Min(ActionSearch.VisibleLimit, _results.Count);

    private List<Row> BuildRows()
    {
        var rows = new List<Row>();
        var y = HeaderH + Pad;
        string? lastGroup = null;
        for (var i = 0; i < VisibleCount; i++)
        {
            var item = _results[i];
            if (item.GroupKey != lastGroup)
            {
                rows.Add(new Row { Header = true, Title = ActionCatalog.GroupTitle(item.GroupKey), Rect = new Rectangle(0, y, DialogW, GroupH) });
                y += GroupH;
                lastGroup = item.GroupKey;
            }
            rows.Add(new Row { Action = item, ItemIndex = i, Rect = new Rectangle(Pad, y, DialogW - Pad * 2, RowH) });
            y += RowH;
        }
        return rows;
    }

    private void ApplyLayout()
    {
        var rows = BuildRows();
        var listBottom = rows.Count == 0 ? HeaderH + 70 : rows[^1].Rect.Bottom;
        var h = listBottom + Pad + FooterH;
        var oldHeight = Height;
        ClientSize = new Size(DialogW, h);
        _box.SetBounds(46, (HeaderH - _box.PreferredHeight) / 2, DialogW - 46 - 16, _box.PreferredHeight);
        if (IsHandleCreated && Visible && oldHeight != h) CenterOnOwner();
    }

    private CatalogAction? SelectedAction
    {
        get
        {
            if (_selected < 0 || _selected >= VisibleCount) return null;
            return _results[_selected];
        }
    }

    private void MoveSelection(int delta)
    {
        if (VisibleCount == 0) return;
        _selected = Math.Clamp(_selected + delta, 0, VisibleCount - 1);
        Invalidate();
    }

    private void Confirm()
    {
        var item = SelectedAction;
        if (item == null) return;
        ButtonAction? built = item.NeedsInput ? PromptInput(item) : item.Build();
        if (built == null) return;
        Result = built;
        Picked = item;
        RecentActions.Touch(item.Id);
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Cancel()
    {
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private ButtonAction? PromptInput(CatalogAction item)
    {
        string heading, label, placeholder;
        Func<string, string?> validate;
        Func<string, ButtonAction> make;
        switch (item.Id)
        {
            case "typetext":
                heading = L.T("palette.prompt.typeTitle");
                label = L.T("palette.prompt.typeLabel");
                placeholder = "Hello";
                validate = v => string.IsNullOrWhiteSpace(v) ? L.T("palette.prompt.typeInvalid")
                    : v.Length > ActionValidator.MaxTextLength ? L.F("palette.prompt.typeInvalid") : null;
                make = v => ButtonAction.TypeText(v);
                break;
            case "openprogram":
                heading = L.T("palette.prompt.programTitle");
                label = L.T("palette.prompt.programLabel");
                placeholder = @"C:\Windows\notepad.exe";
                validate = v => string.IsNullOrWhiteSpace(v) || v.Length > ActionValidator.MaxTargetLength ? L.T("palette.prompt.programInvalid") : null;
                make = v => ButtonAction.OpenProgram(v);
                break;
            case "openfolder":
                heading = L.T("palette.prompt.folderTitle");
                label = L.T("palette.prompt.folderLabel");
                placeholder = @"C:\Users";
                validate = v => string.IsNullOrWhiteSpace(v) || v.Length > ActionValidator.MaxTargetLength ? L.T("palette.prompt.folderInvalid") : null;
                make = v => ButtonAction.OpenFolder(v);
                break;
            default:
                heading = L.T("palette.prompt.urlTitle");
                label = L.T("palette.prompt.urlLabel");
                placeholder = "https://example.com";
                validate = v => ActionValidator.IsWebAddress(v) ? null : L.T("palette.prompt.urlInvalid");
                make = v => ButtonAction.OpenUrl(v);
                break;
        }

        using var dlg = new TextInputDialog(_controller, heading, "", label, "", placeholder, validate, L.T("common.add"));
        if (dlg.ShowDialog(this) != DialogResult.OK) return null;
        return make(dlg.Result);
    }

    // ------------------------------------------------------------------ keyboard and mouse

    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down:
                MoveSelection(1);
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Up:
                MoveSelection(-1);
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Enter:
                Confirm();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Escape:
                Cancel();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Down: MoveSelection(1); return true;
            case Keys.Up: MoveSelection(-1); return true;
            case Keys.Enter: Confirm(); return true;
            case Keys.Escape: Cancel(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private int ItemIndexAt(Point p)
    {
        foreach (var row in BuildRows())
            if (!row.Header && row.Rect.Contains(p)) return row.ItemIndex;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var idx = ItemIndexAt(e.Location);
        Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
        if (idx >= 0 && idx != _selected)
        {
            _selected = idx;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var idx = ItemIndexAt(e.Location);
        if (idx >= 0)
        {
            _selected = idx;
            Invalidate();
            Confirm();
        }
    }

    // ------------------------------------------------------------------ paint

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Surface);

        // Search header: slash keycap, then the field, then a hairline.
        Ui.KeyCap(g, "/", 16, (HeaderH - 20) / 2, pal.Muted);
        if (_box.Text.Length == 0)
            Ui.Text(g, L.T("palette.placeholder"), Ui.Small, pal.Muted, new Rectangle(46, 0, Width - 46 - 16, HeaderH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        using (var pen = new Pen(pal.Border, 1f)) g.DrawLine(pen, 0, HeaderH - 1, Width, HeaderH - 1);

        if (_results.Count == 0)
        {
            var rect = new Rectangle(28, HeaderH + 14, Width - 56, 54);
            Ui.Text(g, L.T("palette.noMatches"), Ui.Small, pal.Muted, rect, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
        else
        {
            foreach (var row in BuildRows())
            {
                if (row.Header)
                {
                    Ui.Text(g, row.Title, Ui.CaptionSemi, pal.Muted, row.Rect.X + 20, row.Rect.Y + 7, row.Rect.Width - 40, 18);
                    continue;
                }
                DrawRow(g, pal, row);
            }
        }

        // Footer: hairline, key hints left, match count right.
        var footerY = Height - FooterH;
        using (var pen = new Pen(pal.Border, 1f)) g.DrawLine(pen, 0, footerY, Width, footerY);
        DrawFooterHints(g, pal, footerY);

        var shown = VisibleCount;
        var rest = Math.Max(0, _results.Count - shown);
        var countText = L.F("palette.matches", _results.Count) + (rest > 0 ? "  " + L.F("palette.more", rest) : "");
        Ui.Text(g, countText, Ui.Caption, pal.Muted, new Rectangle(Width - 16 - 240, footerY, 240, FooterH), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // Inset frame with a visible edge against the window behind it.
        using (var pen = new Pen(pal.StrongBorder, 1f)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    private void DrawFooterHints(Graphics g, Palette pal, int footerY)
    {
        var x = 16;
        var ky = footerY + (FooterH - 20) / 2;
        void Hint(string key, string verb)
        {
            x = Ui.KeyCap(g, key, x, ky, pal.Muted);
            if (verb.Length == 0) { x += 8; return; }
            var w = Ui.Measure(verb, Ui.Caption).Width;
            Ui.Text(g, verb, Ui.Caption, pal.Muted, new Rectangle(x, ky, w + 4, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            x += w + 14;
        }
        Hint("Up", "");
        Hint("Down", L.T("palette.footerMove"));
        Hint("Enter", L.T("palette.footerPick"));
        Hint("Esc", L.T("palette.footerClose"));
    }

    private void DrawRow(Graphics g, Palette pal, Row row)
    {
        var rect = row.Rect;
        var selected = row.ItemIndex == _selected;
        if (selected)
        {
            Ui.FillRound(g, pal.Surface2, rect, Space.Radius);
            Ui.FillRound(g, pal.Primary, new RectangleF(rect.X + 1, rect.Y + 12, 3, rect.Height - 24), 1.5f);
        }
        var item = row.Action!;
        var chipW = Ui.KeyCapsWidth(item.Chip);
        var textX = rect.X + 16;
        var textW = Math.Max(60, rect.Width - 16 - chipW - 20);
        Ui.Text(g, item.Name, selected ? Ui.BodySemi : Ui.Body, selected ? pal.Text : pal.Text, new Rectangle(textX, rect.Y + 6, textW, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, item.Description, Ui.Caption, pal.Muted, new Rectangle(textX, rect.Y + 27, textW, 16), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.DrawKeyCapsRight(g, item.Chip, rect.Right - 14, rect.Y + (RowH - 20) / 2, selected ? pal.Text : pal.Muted);
    }
}
