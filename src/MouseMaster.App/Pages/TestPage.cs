using System.Drawing.Drawing2D;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App.Pages;

/// <summary>Live readout of pressed mouse buttons and the keys Mouse Manager Pro sends.</summary>
public sealed class TestPage : PageBase
{
    private sealed class EventRow
    {
        public DateTime Time;
        public string Detected = "";
        public string Result = "";
        public string Keys = "";
        public bool Handled;
    }

    private sealed class ButtonTile
    {
        public int Button;
        public int Presses;
        public bool Down;
        public string LastSent = "";
        public DateTime LastSeen;
    }

    private static readonly int[] TileButtons =
    {
        ButtonCatalog.X1, ButtonCatalog.X2, ButtonCatalog.Middle,
        ButtonCatalog.WheelUp, ButtonCatalog.WheelDown, ButtonCatalog.TiltLeft, ButtonCatalog.TiltRight,
    };

    private readonly Dictionary<int, ButtonTile> _tiles = new();
    private readonly List<EventRow> _rows = new();
    private readonly object _gate = new();
    private string _lastKeys = "";
    private string _lastKeysNote = "";
    private string _lastKeysButton = "";
    private readonly MMButton _clearBtn;
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 400 };
    private bool _paused;
    private bool _pendingRefresh;

    public TestPage(AppController controller) : base(controller)
    {
        foreach (var b in TileButtons) _tiles[b] = new ButtonTile { Button = b };

        _clearBtn = new MMButton { Text = L.T("test.clear"), Kind = ButtonKind.Ghost, BackColor = Theme.Current.Bg, Size = new Size(72, 28), AccessibleName = L.T("test.clear") };
        _clearBtn.SetSmall(true);
        _clearBtn.Click += (_, _) =>
        {
            lock (_gate) { _rows.Clear(); _lastKeys = ""; _lastKeysButton = ""; _lastKeysNote = ""; }
            Invalidate();
        };
        Controls.Add(_clearBtn);

        Controller.ButtonEvent += OnButtonEvent;
        Controller.KeyActivity += OnKeyActivity;
        Controller.StatusChanged += OnStatusChanged;
        _refreshTimer.Tick += (_, _) => { if (_pendingRefresh) { _pendingRefresh = false; Invalidate(); } };
        _refreshTimer.Start();
    }

    private void OnStatusChanged()
    {
        _paused = Controller.IsPaused;
        _pendingRefresh = true;
    }

    private void OnButtonEvent(ButtonEventInfo info)
    {
        lock (_gate)
        {
            if (!_tiles.TryGetValue(info.Button, out var tile))
            {
                tile = new ButtonTile { Button = info.Button };
                _tiles[info.Button] = tile;
            }

            if (info.IsDown)
            {
                tile.Presses++;
                tile.Down = !info.Handled && !ButtonCatalog.IsWheel(info.Button);
                tile.LastSeen = DateTime.Now;
            }
            else
            {
                tile.Down = false;
                tile.LastSeen = DateTime.Now;
            }

            var detected = ButtonLabel(info.Button) + " · " + (info.IsDown ? L.T("test.down") : L.T("test.up"));

            // While paused or off the engine passes everything through. Show what would happen.
            var paused = _paused || !Controller.Config.Enabled;
            string result, keys;
            var handled = info.Handled;
            if (paused)
            {
                var expected = Controller.EffectiveProfile?.ActionFor(info.Button) ?? ButtonAction.None();
                handled = expected.Kind != ActionKind.None;
                keys = "";
                result = handled ? L.T("test.handled.yes") + " · " + L.T("status.paused") : L.T("test.handled.no");
            }
            else
            {
                result = handled ? L.T("test.handled.yes") : L.T("test.handled.no");
                keys = info.Note ?? "";
                if (info.IsDown)
                {
                    if (info.ActionSummary.Length > 0 && !handled) keys = "";
                    keys = info.ActionSummary;
                    if (info.Note != null) keys = info.Note;
                }
                else if (info.SentKeys.StartsWith("release", StringComparison.OrdinalIgnoreCase)) keys = "release " + info.SentKeys;
                else keys = info.SentKeys.Length > 0 && info.SentKeys != info.ActionSummary ? info.SentKeys : "";
                if (handled && info.IsDown && info.ActionSummary.Length > 0) keys = info.ActionSummary;
            }

            if (info.IsDown && info.Handled && !paused)
            {
                if (info.SentKeys.Length > 0) tile.LastSent = info.SentKeys;
                if (info.ActionSummary.Length > 0)
                {
                    _lastKeys = info.SentKeys.Length > 0 ? info.SentKeys : info.ActionSummary;
                    _lastKeysButton = ButtonLabel(info.Button);
                    _lastKeysNote = info.ActionSummary;
                }
            }

            _rows.Insert(0, new EventRow
            {
                Time = info.TimestampUtc.ToLocalTime(),
                Detected = detected,
                Result = result,
                Keys = keys,
                Handled = handled,
            });
            while (_rows.Count > 40) _rows.RemoveAt(_rows.Count - 1);
        }
        _pendingRefresh = true;
    }

    private void OnKeyActivity(ActivityInfo info)
    {
        lock (_gate)
        {
            if (info.Phase is "down" or "tap" or "repeat" or "release-all")
            {
                _lastKeys = info.Keys;
                _lastKeysButton = info.Button > 0 ? ButtonLabel(info.Button) : "";
                _lastKeysNote = info.Phase;
            }
        }
        _pendingRefresh = true;
    }

    private static string ButtonLabel(int button)
    {
        if (button >= ButtonCatalog.FirstRaw && button <= ButtonCatalog.LastRaw) return L.F("btn.raw", button - 5);
        return L.T(ButtonCatalog.NameKey(button));
    }

    private static string TileLabel(int button) => button switch
    {
        ButtonCatalog.X1 => L.T("tile.x1"),
        ButtonCatalog.X2 => L.T("tile.x2"),
        ButtonCatalog.Middle => L.T("tile.mid"),
        ButtonCatalog.WheelUp => L.T("tile.up"),
        ButtonCatalog.WheelDown => L.T("tile.down"),
        ButtonCatalog.TiltLeft => L.T("tile.left"),
        ButtonCatalog.TiltRight => L.T("tile.right"),
        _ => button >= ButtonCatalog.FirstRaw && button <= ButtonCatalog.LastRaw ? L.F("tile.raw", button - 5) : ButtonLabel(button),
    };

    public override void Reload()
    {
        _paused = Controller.IsPaused;
        _clearBtn.BackColor = Theme.Current.Bg;
        Invalidate();
    }

    public override void ApplyTheme()
    {
        base.ApplyTheme();
        _clearBtn.BackColor = Theme.Current.Surface;
        _clearBtn.Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);

        var x0 = Space.PageX;
        var cw = ContentW;
        var top = PaintHeader(g, L.T("test.title"), L.T("test.subtitle"));

        var live = !Controller.IsPaused && Controller.Config.Enabled;
        var statusWord = live ? L.T("test.live") : Controller.IsPaused ? L.T("status.paused") : L.T("status.off");
        var statusColor = live ? pal.Accent : Controller.IsPaused ? pal.Warn : pal.Muted;

        string lastKeys, lastNote, lastButton;
        EventRow? first;
        lock (_gate)
        {
            lastKeys = _lastKeys;
            lastNote = _lastKeysNote;
            lastButton = _lastKeysButton;
            first = _rows.Count > 0 ? _rows[0] : null;
        }

        // ------------------------------------------------------------------ readout strip (4 flat cells)
        var strip = new RectangleF(x0, top, cw, 58);
        Ui.FillRound(g, pal.Surface, strip, Space.RadiusPanel);
        Ui.StrokeRound(g, pal.Border, 1f, strip, Space.RadiusPanel);

        var cellsW = cw - 2f;
        var w1 = 150f;
        var w2 = Math.Max(170f, cellsW * 0.30f);
        var w3 = Math.Max(150f, cellsW * 0.24f);
        var w4 = cellsW - w1 - w2 - w3;
        var cx = strip.X;
        var midY = strip.Y + 14f;

        // cell 1: status light
        using (var dot = new SolidBrush(statusColor)) g.FillEllipse(dot, cx + 16f, strip.Y + 25f, 9f, 9f);
        Ui.Text(g, statusWord, Ui.BodySemi, pal.Text, new Rectangle((int)cx + 32, (int)strip.Y + 12, (int)w1 - 40, 34), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // cell 2: last button
        cx += w1;
        Ui.FillRound(g, pal.Border, new RectangleF(strip.X + w1, strip.Y + 1, 1, strip.Height - 2), 0);
        Ui.Text(g, L.T("test.col.detected"), Ui.Caption, pal.Muted, new Rectangle((int)cx + 16, (int)midY - 4, (int)w2 - 24, 16));
        Ui.Text(g, lastButton.Length > 0 ? lastButton : L.T("status.none"), Ui.BodySemi, lastButton.Length > 0 ? pal.Text : pal.Muted, new Rectangle((int)cx + 16, (int)midY + 12, (int)w2 - 24, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // cell 3: result
        cx += w2;
        Ui.FillRound(g, pal.Border, new RectangleF(cx, strip.Y + 1, 1, strip.Height - 2), 0);
        Ui.Text(g, L.T("test.col.handled"), Ui.Caption, pal.Muted, new Rectangle((int)cx + 16, (int)midY - 4, (int)w3 - 24, 16));
        var resultText = first?.Result ?? L.T("status.none");
        var resultColor = first == null ? pal.Muted : first.Handled ? pal.Text : pal.Muted;
        Ui.Text(g, resultText, Ui.Small, resultColor, new Rectangle((int)cx + 16, (int)midY + 12, (int)w3 - 24, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // cell 4: keys sent (mono, amber)
        cx += w3;
        Ui.FillRound(g, pal.Border, new RectangleF(strip.X + w1 + w2 + w3, strip.Y + 1, 1, strip.Height - 2), 0);
        Ui.Text(g, L.T("test.col.sent"), Ui.Caption, pal.Muted, new Rectangle((int)cx + 16, (int)midY - 4, (int)w4 - 24, 16));
        var keysValue = lastKeys.Length > 0 ? lastKeys : L.T("test.nothingSent");
        Ui.Text(g, keysValue, Ui.MonoSemi, lastKeys.Length > 0 ? pal.Primary : pal.Muted, new Rectangle((int)cx + 16, (int)midY + 12, (int)w4 - 24, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // separators
        Ui.FillRound(g, pal.Border, new RectangleF(strip.X + w1, strip.Y + 1, 1, strip.Height - 2), 0);
        Ui.FillRound(g, pal.Border, new RectangleF(strip.X + w1 + w2, strip.Y + 1, 1, strip.Height - 2), 0);

        var y = (int)strip.Bottom + 12;

        // ------------------------------------------------------------------ paused / off strip
        if (!live)
        {
            var pr = new RectangleF(x0, y, cw, 32);
            Ui.FillRound(g, pal.Surface, pr, Space.Radius);
            Ui.StrokeRound(g, Theme.Alpha(pal.Warn, 120), 1f, pr, Space.Radius);
            IconPainter.Draw(g, IconKind.Warning, new RectangleF(pr.X + 12, pr.Y + 8, 16, 16), pal.Warn, 1.6f);
            Ui.Text(g, L.T("test.pausedBanner"), Ui.Small, pal.Text, new Rectangle((int)pr.X + 36, (int)pr.Y, (int)pr.Width - 48, (int)pr.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            y += 44;
        }

        // ------------------------------------------------------------------ button tiles: one flat panel, 7 columns
        List<(int Button, ButtonTile Tile)> extra;
        lock (_gate)
        {
            extra = _tiles.Values.Where(t => t.Button > ButtonCatalog.LastRaw && !TileButtons.Contains(t.Button)).Select(t => (t.Button, t)).OrderBy(t => t.Button).Take(7).ToList();
        }

        const int tileH = 70;
        var tilesRect = new RectangleF(x0, y, cw, tileH);
        Ui.FillRound(g, pal.Surface, tilesRect, Space.RadiusPanel);
        Ui.StrokeRound(g, pal.Border, 1f, tilesRect, Space.RadiusPanel);
        var colW = (cw - 2f) / TileButtons.Length;
        for (var i = 0; i < TileButtons.Length; i++)
        {
            var button = TileButtons[i];
            ButtonTile tile;
            lock (_gate) tile = _tiles[button];
            var cell = new RectangleF(tilesRect.X + 1 + i * colW, tilesRect.Y + 1, colW, tilesRect.Height - 2);
            DrawTileCell(g, pal, button, tile, cell);
            if (i > 0) Ui.FillRound(g, pal.Border, new RectangleF(cell.X, cell.Y + 10, 1, cell.Height - 20), 0);
        }
        y += tileH + 10;

        // ------------------------------------------------------------------ extra raw buttons (6+) when detected
        if (extra.Count > 0)
        {
            const int extraH = 56;
            var extraRect = new RectangleF(x0, y, cw, extraH);
            Ui.FillRound(g, pal.Surface, extraRect, Space.RadiusPanel);
            Ui.StrokeRound(g, pal.Border, 1f, extraRect, Space.RadiusPanel);
            var cols = Math.Max(extra.Count, 1);
            var ew = (cw - 2f) / cols;
            for (var i = 0; i < extra.Count; i++)
            {
                var cell = new RectangleF(extraRect.X + 1 + i * ew, extraRect.Y + 1, ew, extraRect.Height - 2);
                DrawTileCell(g, pal, extra[i].Button, extra[i].Tile, cell);
                if (i > 0) Ui.FillRound(g, pal.Border, new RectangleF(cell.X, cell.Y + 8, 1, cell.Height - 16), 0);
            }
            y += extraH + 10;
        }

        // ------------------------------------------------------------------ lower area: keys panel + event log
        var bodyBottom = ClientSize.Height - 20;
        var bodyH = Math.Max(140, bodyBottom - y);
        var keysW = 300f;
        var keysRect = new RectangleF(x0, y, keysW, Math.Min(bodyH, 176));
        var eventsRect = new RectangleF(x0 + keysW + 12, y, cw - keysW - 12, bodyH);

        // keys panel
        Ui.FillRound(g, pal.Surface, keysRect, Space.RadiusPanel);
        Ui.StrokeRound(g, pal.Border, 1f, keysRect, Space.RadiusPanel);
        Ui.Text(g, L.T("test.sentKeys"), Ui.SmallSemi, pal.Text, new Rectangle((int)keysRect.X + 16, (int)keysRect.Y + 12, (int)keysRect.Width - 32, 20));

        var ky = (int)keysRect.Y + 44;
        var maxW = (int)keysRect.Width - 32;
        if (string.IsNullOrWhiteSpace(lastKeys))
        {
            Ui.Text(g, L.T("test.nothingSent"), Ui.Body, pal.Muted, new Rectangle((int)keysRect.X + 16, ky, maxW, 22));
            Ui.Text(g, L.T("test.waiting"), Ui.Small, Theme.Alpha(pal.Muted, 190), new Rectangle((int)keysRect.X + 16, ky + 26, maxW, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
        else
        {
            var chips = Ui.SplitKeys(lastKeys);
            var cxKey = (int)keysRect.X + 16;
            var cyKey = ky;
            foreach (var chip in chips)
            {
                var w = Ui.KeyCapWidth(chip);
                if (cxKey + w > keysRect.Right - 16) { cxKey = (int)keysRect.X + 16; cyKey += 26; }
                cxKey = Ui.KeyCap(g, chip, cxKey, cyKey, isModifier(chip) ? pal.Muted : pal.Text);
            }
            ky = cyKey + 34;
            var sub = lastButton.Length > 0 ? lastButton + (lastNote.Length > 0 && lastNote != lastKeys ? " · " + lastNote : "") : lastNote;
            if (sub.Length > 0)
                Ui.Text(g, sub, Ui.Small, pal.Muted, new Rectangle((int)keysRect.X + 16, ky, maxW, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        Ui.Text(g, L.T("test.rawHint"), Ui.Caption, pal.Muted, new Rectangle((int)keysRect.X + 16, (int)keysRect.Bottom - 52, maxW, 40), TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        // event log panel
        Ui.FillRound(g, pal.Surface, eventsRect, Space.RadiusPanel);
        Ui.StrokeRound(g, pal.Border, 1f, eventsRect, Space.RadiusPanel);
        Ui.Text(g, L.T("test.recent"), Ui.SmallSemi, pal.Text, new Rectangle((int)eventsRect.X + 16, (int)eventsRect.Y + 12, 200, 20));

        var clearX = (int)eventsRect.Right - 12 - _clearBtn.Width;
        var clearY = (int)eventsRect.Y + 9;
        if (_clearBtn.Left != clearX || _clearBtn.Top != clearY || _clearBtn.BackColor != pal.Surface)
        {
            _clearBtn.BackColor = pal.Surface;
            _clearBtn.Location = new Point(clearX, clearY);
        }
        _clearBtn.Visible = eventsRect.Height > 80;

        var colY = (int)eventsRect.Y + 42;
        Ui.FillRound(g, pal.Border, new RectangleF(eventsRect.X + 1, colY - 6, eventsRect.Width - 2, 1), 0);

        var keysColW = 170;
        var resColW = 136;
        var detX = (int)eventsRect.X + 88;
        var resX = (int)eventsRect.Right - keysColW - resColW - 12;
        var keysX = (int)eventsRect.Right - keysColW - 12;
        Ui.Text(g, L.T("test.col.detected"), Ui.Caption, pal.Muted, new Rectangle(detX, colY, Math.Max(60, resX - detX - 8), 16));
        Ui.Text(g, L.T("test.col.handled"), Ui.Caption, pal.Muted, new Rectangle(resX, colY, resColW, 16));
        Ui.Text(g, L.T("test.col.sent"), Ui.Caption, pal.Muted, new Rectangle(keysX, colY, keysColW, 16));

        var rowsTop = colY + 24;
        const int rowH = 30;
        var maxRows = Math.Max(1, (int)((eventsRect.Bottom - 10 - rowsTop) / rowH));
        List<EventRow> rows;
        lock (_gate) rows = _rows.Take(maxRows).ToList();
        if (rows.Count == 0)
        {
            var emptyY = rowsTop + Math.Max(8, (int)((eventsRect.Bottom - rowsTop) / 2) - 28);
            IconPainter.Draw(g, IconKind.Mouse, new RectangleF(eventsRect.X + 16, emptyY, 16, 16), Theme.Alpha(pal.Muted, 180), 1.6f);
            Ui.Text(g, L.T("test.noEvents"), Ui.Small, pal.Muted, new Rectangle((int)eventsRect.X + 40, emptyY - 3, (int)eventsRect.Width - 56, 40), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
        else
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var ry = rowsTop + i * rowH;
                if (i > 0) Ui.FillRound(g, Theme.Alpha(pal.Border, 170), new RectangleF(eventsRect.X + 12, ry, eventsRect.Width - 24, 1), 0);
                Ui.Text(g, row.Time.ToString("HH:mm:ss"), Ui.Font(11, FontStyle.Regular, mono: true), pal.Muted, new Rectangle((int)eventsRect.X + 16, ry, 62, rowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                Ui.Text(g, row.Detected, Ui.Small, pal.Text, new Rectangle(detX, ry, Math.Max(60, resX - detX - 8), rowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                var rowColor = row.Handled ? pal.Accent : pal.Muted;
                Ui.Text(g, row.Result, Ui.Small, rowColor, new Rectangle(resX, ry, resColW - 8, rowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                Ui.Text(g, row.Keys, Ui.Mono, row.Keys.Length > 0 ? pal.Text : Theme.Alpha(pal.Muted, 150), new Rectangle(keysX, ry, keysColW, rowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }
    }

    private static bool isModifier(string chip) => KeyCatalog.TryParseModifier(chip, out _);

    private void DrawTileCell(Graphics g, Palette pal, int button, ButtonTile tile, RectangleF cell)
    {
        var active = tile.Down;
        if (active)
        {
            Ui.FillRound(g, Theme.Alpha(pal.Primary, pal.IsDark ? 26 : 22), new RectangleF(cell.X, cell.Y, cell.Width, cell.Height), Space.Radius);
            Ui.FillRound(g, pal.Primary, new RectangleF(cell.X + 8, cell.Bottom - 2, cell.Width - 16, 2), 1);
        }

        DrawButtonGlyph(g, button, new RectangleF(cell.X + 12, cell.Y + 9, 14, 14), active ? pal.Primary : pal.Muted);

        var label = TileLabel(button);
        Ui.Text(g, label, Ui.Small, active ? pal.Text : Theme.Blend(pal.Muted, pal.Text, 0.55f), new Rectangle((int)cell.X + 32, (int)cell.Y + 7, (int)cell.Width - 38, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        var status = tile.Presses == 0 ? L.T("status.none") : active ? L.T("test.down") + " · " + tile.Presses : L.F("test.pressCount", tile.Presses);
        Ui.Text(g, status, Ui.Caption, active ? pal.Accent : pal.Muted, new Rectangle((int)cell.X + 12, (int)cell.Y + 34, (int)cell.Width - 20, 16), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        if (tile.LastSent.Length > 0 && !active)
        {
            Ui.Text(g, tile.LastSent, Ui.Font(10.5f, FontStyle.Regular, mono: true), Theme.Alpha(pal.Muted, 180), new Rectangle((int)cell.X + 12, (int)cell.Y + 50, (int)cell.Width - 20, 14), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }

    private static void DrawButtonGlyph(Graphics g, int button, RectangleF r, Color color)
    {
        switch (button)
        {
            case ButtonCatalog.WheelUp:
                IconPainter.Draw(g, IconKind.ArrowUp, r, color, 1.6f);
                return;
            case ButtonCatalog.WheelDown:
                IconPainter.Draw(g, IconKind.ArrowDown, r, color, 1.6f);
                return;
            case ButtonCatalog.TiltLeft:
                DrawTriangle(g, r, color, left: true);
                return;
            case ButtonCatalog.TiltRight:
                DrawTriangle(g, r, color, left: false);
                return;
            case ButtonCatalog.X1:
                Ui.Text(g, "4", Ui.MonoSemi, color, new Rectangle((int)r.X - 2, (int)r.Y - 1, (int)r.Width + 4, (int)r.Height + 2), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            case ButtonCatalog.X2:
                Ui.Text(g, "5", Ui.MonoSemi, color, new Rectangle((int)r.X - 2, (int)r.Y - 1, (int)r.Width + 4, (int)r.Height + 2), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            case ButtonCatalog.Middle:
                Ui.Text(g, "3", Ui.MonoSemi, color, new Rectangle((int)r.X - 2, (int)r.Y - 1, (int)r.Width + 4, (int)r.Height + 2), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            default:
                Ui.Text(g, button >= ButtonCatalog.FirstRaw ? (button - 5).ToString() : button.ToString(), Ui.MonoSemi, color, new Rectangle((int)r.X - 2, (int)r.Y - 1, (int)r.Width + 4, (int)r.Height + 2), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
        }
    }

    private static void DrawTriangle(Graphics g, RectangleF r, Color color, bool left)
    {
        var cy = r.Y + r.Height / 2f;
        var pts = left
            ? new[] { new PointF(r.X + r.Width * 0.2f, cy), new PointF(r.X + r.Width * 0.75f, r.Y + r.Height * 0.18f), new PointF(r.X + r.Width * 0.75f, r.Y + r.Height * 0.82f) }
            : new[] { new PointF(r.X + r.Width * 0.8f, cy), new PointF(r.X + r.Width * 0.25f, r.Y + r.Height * 0.18f), new PointF(r.X + r.Width * 0.25f, r.Y + r.Height * 0.82f) };
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, pts);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Controller.ButtonEvent -= OnButtonEvent;
            Controller.KeyActivity -= OnKeyActivity;
            Controller.StatusChanged -= OnStatusChanged;
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
