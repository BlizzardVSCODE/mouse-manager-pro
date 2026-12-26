using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App.Pages;

/// <summary>Live view of pressed mouse buttons and the keys MouseMaster sends.</summary>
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

    public TestPage(AppController controller) : base(controller)
    {
        foreach (var b in TileButtons) _tiles[b] = new ButtonTile { Button = b };

        _clearBtn = new MMButton { Text = L.T("test.clear"), Kind = ButtonKind.Ghost, BackColor = Theme.Current.Bg, Size = new Size(84, 30) };
        _clearBtn.SetSmall(true);
        _clearBtn.Click += (_, _) => { lock (_gate) { _rows.Clear(); _lastKeys = ""; } Invalidate(); };
        Controls.Add(_clearBtn);

        Controller.ButtonEvent += OnButtonEvent;
        Controller.KeyActivity += OnKeyActivity;
        _refreshTimer.Tick += (_, _) => { if (_pendingRefresh) { _pendingRefresh = false; Invalidate(); } };
        _refreshTimer.Start();
    }

    private bool _pendingRefresh;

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

            var detected = ButtonLabel(info.Button) + " · " + (info.IsDown ? (ButtonCatalog.IsWheel(info.Button) ? L.T("test.down") : L.T("test.down")) : L.T("test.up"));

            // While paused or off the engine passes everything through. Show what would happen.
            var paused = _paused || !Controller.Config.Enabled;
            string result, keys;
            var handled = info.Handled;
            if (paused)
            {
                var expected = Controller.EffectiveProfile?.ActionFor(info.Button) ?? ButtonAction.None();
                handled = expected.Kind != ActionKind.None;
                keys = expected.Kind switch
                {
                    ActionKind.None => "",
                    ActionKind.Disabled => L.T("test.handled.yes"),
                    _ => expected.Summarize(),
                };
                result = expected.Kind == ActionKind.None ? L.T("test.handled.no") : L.T("test.handled.yes");
                if (expected.Kind != ActionKind.None) keys = (expected.Kind == ActionKind.Disabled ? L.T("summary.disabled") : expected.Summarize()) + " (" + L.T("status.paused") + ")";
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

    private static string ButtonGlyph(int button) => button switch
    {
        ButtonCatalog.WheelUp => "↑",
        ButtonCatalog.WheelDown => "↓",
        ButtonCatalog.TiltLeft => "←",
        ButtonCatalog.TiltRight => "→",
        _ => button.ToString(),
    };

    public override void Reload()
    {
        _paused = Controller.IsPaused;
        _clearBtn.BackColor = Theme.Current.Bg;
        LayoutControls();
        Invalidate();
    }

    public override void ApplyTheme()
    {
        base.ApplyTheme();
        _clearBtn.BackColor = Theme.Current.Bg;
        _clearBtn.Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutControls();
    }

    private void LayoutControls()
    {
        if (_clearBtn == null) return;
        _clearBtn.Location = new Point(40 + ContentW - _clearBtn.Width, 76);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);
        var top = PaintHeader(g, L.T("test.title"), L.T("test.subtitle"));

        // Live / paused banner
        var live = !Controller.IsPaused && Controller.Config.Enabled;
        var bannerText = live ? L.T("test.live") : L.T("test.pausedBanner");
        var bannerColor = live ? pal.Accent : Color.FromArgb(0xF5, 0xA5, 0x24);
        var pillW = Ui.Measure(bannerText, Ui.CaptionSemi).Width + 46;
        var pill = new RectangleF(40 + ContentW - pillW, 38, pillW, 30);
        Ui.FillRound(g, Theme.Alpha(bannerColor, pal.IsDark ? 35 : 28), pill, 15);
        Ui.StrokeRound(g, Theme.Alpha(bannerColor, 110), 1f, pill, 15);
        var pulse = (float)((Math.Sin(Environment.TickCount64 / 450.0) + 1) / 2);
        using (var b = new SolidBrush(Theme.Alpha(bannerColor, live ? (int)(140 + pulse * 115) : 255))) g.FillEllipse(b, pill.X + 13, pill.Y + 11, 8, 8);
        Ui.Text(g, bannerText, Ui.CaptionSemi, bannerColor, new Rectangle((int)pill.X + 27, (int)pill.Y, (int)pill.Width - 34, (int)pill.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // Button tiles
        var tileGap = 10;
        var tilesTop = 160;
        var tileW = (ContentW - tileGap * 6) / 7f;
        var tileH = 92f;
        var x = 40f;
        List<(int Button, ButtonTile Tile)> extra;
        lock (_gate)
        {
            extra = _tiles.Values.Where(t => t.Button > ButtonCatalog.LastRaw && !TileButtons.Contains(t.Button)).Select(t => (t.Button, t)).ToList();
        }
        foreach (var button in TileButtons)
        {
            ButtonTile tile;
            lock (_gate) tile = _tiles[button];
            DrawTile(g, pal, button, tile, new RectangleF(x, tilesTop, tileW, tileH));
            x += tileW + tileGap;
        }

        // Extra buttons (raw 6+) detected at runtime
        var extraTop = tilesTop + tileH + 12;
        var anyExtra = false;
        if (extra.Count > 0)
        {
            anyExtra = true;
            x = 40;
            foreach (var (button, tile) in extra.OrderBy(t => t.Button).Take(8))
            {
                DrawTile(g, pal, button, tile, new RectangleF(x, extraTop, tileW, tileH));
                x += tileW + tileGap;
            }
        }

        var bodyTop = anyExtra ? extraTop + (int)tileH + 22 : 160 + (int)tileH + 26;
        var bodyH = Math.Max(180, ClientSize.Height - bodyTop - 24);

        // Right: recent events card
        var rightW = Math.Max(420, ContentW - 340);
        var eventsRect = new RectangleF(40 + ContentW - rightW, bodyTop, rightW, bodyH);
        Ui.FillRound(g, pal.Surface, eventsRect, 18);
        Ui.StrokeRound(g, pal.Border, 1f, eventsRect, 18);
        Ui.Text(g, L.T("test.recent"), Ui.SmallSemi, pal.Text, (int)eventsRect.X + 22, (int)eventsRect.Y + 16, 200, 22);

        // column headers
        var listY = (int)eventsRect.Y + 54;
        Ui.Text(g, L.T("test.col.detected"), Ui.CaptionSemi, pal.Muted, (int)eventsRect.X + 76, listY, 200, 16);
        Ui.Text(g, L.T("test.col.handled"), Ui.CaptionSemi, pal.Muted, (int)eventsRect.Right - 254, listY, 110, 16);
        Ui.Text(g, L.T("test.col.sent"), Ui.CaptionSemi, pal.Muted, (int)eventsRect.Right - 138, listY, 124, 16);

        var rowsTop = listY + 24;
        var rowH = 44;
        var maxRows = Math.Max(1, (int)((eventsRect.Bottom - 16 - rowsTop) / rowH));
        List<EventRow> rows;
        lock (_gate) rows = _rows.Take(maxRows).ToList();
        if (rows.Count == 0)
        {
            Ui.Text(g, L.T("test.noEvents"), Ui.Small, pal.Muted, new Rectangle((int)eventsRect.X + 22, rowsTop, (int)eventsRect.Width - 44, 60), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
        else
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var ry = rowsTop + i * rowH;
                var rr = new RectangleF(eventsRect.X + 14, ry, eventsRect.Width - 28, rowH - 4);
                Ui.FillRound(g, pal.Surface2, rr, 10);
                Ui.Text(g, row.Time.ToString("HH:mm:ss"), Ui.Font(11, FontStyle.Regular, mono: true), pal.Muted, new Rectangle((int)rr.X + 10, (int)rr.Y, 56, (int)rr.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                Ui.Text(g, row.Detected, Ui.SmallSemi, pal.Text, new Rectangle((int)rr.X + 70, (int)rr.Y, (int)rr.Width - 320, (int)rr.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                Ui.Text(g, row.Result, Ui.CaptionSemi, row.Handled ? pal.Accent : pal.Muted, new Rectangle((int)rr.Right - 240, (int)rr.Y, 110, (int)rr.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                Ui.Text(g, row.Keys, Ui.Mono, row.Keys.Length > 0 ? pal.Text : pal.Muted, new Rectangle((int)rr.Right - 124, (int)rr.Y, 114, (int)rr.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }

        // Left: keys sent card
        var keysW = Math.Min(320, RightX(eventsRect) - 40 - 24);
        var keysRect = new RectangleF(40, bodyTop, Math.Max(240, ContentW - rightW - 24), bodyH);
        Ui.FillRound(g, pal.Surface, keysRect, 18);
        Ui.StrokeRound(g, pal.Border, 1f, keysRect, 18);
        Ui.Text(g, L.T("test.sentKeys").ToUpperInvariant(), Ui.CaptionSemi, pal.Primary, (int)keysRect.X + 22, (int)keysRect.Y + 18, 220, 16);

        string keysText;
        string note;
        string buttonName;
        lock (_gate)
        {
            keysText = _lastKeys;
            note = _lastKeysNote;
            buttonName = _lastKeysButton;
        }

        var ky = (int)keysRect.Y + 44;
        if (string.IsNullOrWhiteSpace(keysText))
        {
            Ui.Text(g, L.T("test.nothingSent"), Ui.BodySemi, pal.Muted, (int)keysRect.X + 22, ky, (int)keysRect.Width - 44, 32);
        }
        else
        {
            // Big mono keys line; wrap if too long.
            var font = Ui.Font(22, FontStyle.Bold, mono: true);
            var maxW = (int)keysRect.Width - 44;
            var display = keysText.Replace("+", " + ");
            var size = Ui.Measure(display, font);
            if (size.Width <= maxW)
            {
                Ui.Text(g, display, font, pal.Accent, new Rectangle((int)keysRect.X + 22, ky, maxW, 36), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                ky += 46;
            }
            else
            {
                var chips = Ui.SplitKeys(keysText);
                var cx = keysRect.X + 22;
                var cy = ky;
                foreach (var chip in chips)
                {
                    var w = Math.Max(34f, Ui.Measure(chip, Ui.MonoSemi).Width + 20f);
                    if (cx + w > keysRect.Right - 22) { cx = keysRect.X + 22; cy += 34; }
                    var cr = new RectangleF(cx, cy, w, 28);
                    var isMain = !KeyCatalog.TryParseModifier(chip, out _);
                    Ui.FillRound(g, isMain ? pal.AccentSoft : pal.Surface2, cr, 8);
                    Ui.StrokeRound(g, isMain ? Theme.Alpha(pal.Accent, 120) : pal.Border, 1f, cr, 8);
                    Ui.Text(g, chip, Ui.MonoSemi, isMain ? pal.Accent : pal.Text, new Rectangle((int)cr.X, (int)cr.Y, (int)cr.Width, (int)cr.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    cx += w + 8;
                }
                ky = cy + 40;
            }

            if (buttonName.Length > 0)
                Ui.Text(g, buttonName + (note.Length > 0 && note != keysText ? " · " + note : ""), Ui.Small, pal.Muted, new Rectangle((int)keysRect.X + 22, ky, maxW, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        var hint = L.T("test.rawHint");
        Ui.Text(g, hint, Ui.Caption, pal.Muted, new Rectangle((int)keysRect.X + 22, (int)keysRect.Bottom - 58, (int)keysRect.Width - 44, 40), TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
    }

    private static float RightX(RectangleF eventsRect) => eventsRect.X;

    private void DrawTile(Graphics g, Palette pal, int button, ButtonTile tile, RectangleF rect)
    {
        var active = tile.Down;
        var fill = active ? Theme.Blend(pal.Surface, pal.Primary, pal.IsDark ? 0.14f : 0.08f) : pal.Surface;
        Ui.FillRound(g, fill, rect, 14);
        Ui.StrokeRound(g, active ? pal.Primary : pal.Border, active ? 1.6f : 1f, rect, 14);

        var numFont = button >= 30 ? Ui.Font(15, FontStyle.Bold) : Ui.MonoSemi;
        Ui.Text(g, ButtonGlyph(button), numFont, active ? pal.Primary : pal.Muted, new Rectangle((int)rect.X + 14, (int)rect.Y + 10, (int)rect.Width - 24, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        Ui.Text(g, TileLabel(button), Ui.Font(12f, FontStyle.Bold), pal.Text, new Rectangle((int)rect.X + 14, (int)rect.Y + 38, (int)rect.Width - 26, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        var status = tile.Presses == 0 ? L.T("status.none") : active ? L.T("test.down") + " · " + tile.Presses : L.F("test.pressCount", tile.Presses);
        Ui.Text(g, status, Ui.Caption, active ? pal.Accent : pal.Muted, new Rectangle((int)rect.X + 14, (int)rect.Y + 62, (int)rect.Width - 24, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Controller.ButtonEvent -= OnButtonEvent;
            Controller.KeyActivity -= OnKeyActivity;
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
