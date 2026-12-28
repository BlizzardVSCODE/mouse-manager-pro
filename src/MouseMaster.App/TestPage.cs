using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Test page: live button detection, keys sent and a recent events log.</summary>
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
    private string _lastNote = "";
    private string _lastButton = "";
    private bool _pendingRefresh;
    private bool _subscribed;
    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer _timer;

    private readonly Border _statusDot = new() { Width = 9, Height = 9, CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _statusWord = new() { FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _cellDetected = new() { FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _cellResult = new() { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _cellSent = new() { FontSize = 13, FontFamily = new FontFamily("Cascadia Mono, Consolas"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly InfoBar _pausedBar = new() { Severity = InfoBarSeverity.Warning, IsClosable = false, IsOpen = false };
    private readonly Grid _tilesGrid = new() { ColumnSpacing = 0 };
    private readonly StackPanel _extraPanel = new() { Spacing = 6, Visibility = Visibility.Collapsed };
    private readonly StackPanel _keysPanel = new() { Spacing = 6 };
    private readonly StackPanel _eventsPanel = new() { Spacing = 0 };
    private readonly Grid _lowerGrid = new() { ColumnSpacing = 16 };

            public TestPage(AppController controller) : base(controller, L.T("test.title"), "")
    {
        foreach (var b in TileButtons) _tiles[b] = new ButtonTile { Button = b };
        _timer = DispatcherQueue.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(250);
        _timer.Tick += (_, _) => { if (_pendingRefresh) { _pendingRefresh = false; RefreshView(); } };

        // Readout strip: four cells.
        var stripCard = Ui.CardBorder(0);
        var strip = new Grid { Height = 62 };
        for (var i = 0; i < 4; i++) strip.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 0 ? new GridLength(150) : new GridLength(1, GridUnitType.Star) });
        var c0 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Padding = new Thickness(16, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        c0.Children.Add(_statusDot);
        c0.Children.Add(_statusWord);
        strip.Children.Add(c0);
        AddCell(strip, 1, L.T("test.col.detected"), _cellDetected);
        AddCell(strip, 2, L.T("test.col.handled"), _cellResult);
        AddCell(strip, 3, L.T("test.col.sent"), _cellSent);
        stripCard.Child = strip;
        Body.Children.Add(stripCard);
        Body.Children.Add(_pausedBar);

        // Button tiles card.
        var tilesCard = Ui.CardBorder(12);
        var tilesWrap = new StackPanel { Spacing = 8 };
        for (var i = 0; i < TileButtons.Length; i++) _tilesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        tilesWrap.Children.Add(_tilesGrid);
        tilesWrap.Children.Add(_extraPanel);
        tilesCard.Child = tilesWrap;
        Body.Children.Add(tilesCard);

        // Lower area: keys sent (300) + recent events (fill).
        _lowerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(290) });
        _lowerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _lowerGrid.MinHeight = 300;

        var keysCard = Ui.CardBorder(16);
        _keysPanel.Children.Add(new TextBlock { Text = L.T("test.sentKeys"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text });
        keysCard.Child = _keysPanel;
        keysCard.VerticalAlignment = VerticalAlignment.Stretch;
        Grid.SetColumn(keysCard, 0);
        _lowerGrid.Children.Add(keysCard);

        var eventsCard = Ui.CardBorder(16);
        var eventsRoot = new Grid();
        eventsRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        eventsRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var eventsHead = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        eventsHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        eventsHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        eventsHead.Children.Add(new TextBlock { Text = L.T("test.recent"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, VerticalAlignment = VerticalAlignment.Center });
        var clear = Ui.StdButton(L.T("test.clear"));
        clear.Click += (_, _) =>
        {
            lock (_gate) { _rows.Clear(); _lastKeys = ""; _lastButton = ""; _lastNote = ""; }
            RefreshView();
        };
        Grid.SetColumn(clear, 1);
        eventsHead.Children.Add(clear);
        eventsRoot.Children.Add(eventsHead);
        var eventsScroll = new ScrollViewer { Content = _eventsPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetRow(eventsScroll, 1);
        eventsRoot.Children.Add(eventsScroll);
        eventsCard.Child = eventsRoot;
        Grid.SetColumn(eventsCard, 1);
        _lowerGrid.Children.Add(eventsCard);
        Body.Children.Add(_lowerGrid);

        Loaded += (_, _) => Subscribe();
        Unloaded += (_, _) => Unsubscribe();
    }

    private static void AddCell(Grid grid, int col, string label, FrameworkElement value)
    {
        var border = new Border { BorderBrush = Ui.Divider, BorderThickness = new Thickness(1, 0, 0, 0), Padding = new Thickness(16, 0, 12, 0) };
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        sp.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Ui.Text2 });
        sp.Children.Add(value);
        border.Child = sp;
        Grid.SetColumn(border, col);
        grid.Children.Add(border);
    }

    private void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
        C.ButtonEvent += OnButtonEvent;
        C.KeyActivity += OnKeyActivity;
        C.StatusChanged += OnStatus;
        _timer.Start();
        Reload();
    }

    private void Unsubscribe()
    {
        if (!_subscribed) return;
        _subscribed = false;
        C.ButtonEvent -= OnButtonEvent;
        C.KeyActivity -= OnKeyActivity;
        C.StatusChanged -= OnStatus;
        _timer.Stop();
    }

    private void OnStatus() => _pendingRefresh = true;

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
            }
            else tile.Down = false;

            var detected = ButtonLabel(info.Button) + ", " + L.T(info.IsDown ? "test.down" : "test.up");
            var paused = C.IsPaused || !C.Config.Enabled;
            string result, keys;
            var handled = info.Handled;
            if (paused)
            {
                var expected = C.EffectiveProfile?.ActionFor(info.Button) ?? ButtonAction.None();
                handled = expected.Kind != ActionKind.None;
                keys = "";
                result = handled ? L.T("test.handled.yes") + ", " + L.T(C.Config.Enabled ? "status.paused" : "status.off") : L.T("test.handled.no");
            }
            else
            {
                result = handled ? L.T("test.handled.yes") : L.T("test.handled.no");
                keys = info.IsDown ? info.ActionSummary : "";
                if (info.Note != null && info.IsDown) keys = info.Note;
                if (!info.IsDown && info.SentKeys.Length > 0 && info.SentKeys != info.ActionSummary) keys = info.SentKeys;
            }
            if (info.IsDown && info.Handled && !paused)
            {
                if (info.SentKeys.Length > 0) tile.LastSent = info.SentKeys;
                if (info.ActionSummary.Length > 0)
                {
                    _lastKeys = info.SentKeys.Length > 0 ? info.SentKeys : info.ActionSummary;
                    _lastButton = ButtonLabel(info.Button);
                    _lastNote = info.ActionSummary;
                }
            }
            _rows.Insert(0, new EventRow { Time = info.TimestampUtc.ToLocalTime(), Detected = detected, Result = result, Keys = keys, Handled = handled });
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
                _lastButton = info.Button > 0 ? ButtonLabel(info.Button) : "";
                _lastNote = info.Phase;
            }
        }
        _pendingRefresh = true;
    }

    public override void Reload()
    {
        if (XamlRoot == null) return;
        RefreshView();
    }

    private void RefreshView()
    {
        var live = !C.IsPaused && C.Config.Enabled;
        _statusWord.Text = live ? L.T("test.live") : C.IsPaused ? L.T("status.paused") : L.T("status.off");
        _statusWord.Foreground = Ui.Text;
        _statusDot.Background = live ? Ui.AccentBrush : C.IsPaused ? Ui.Caution : Ui.Text3;

        string lastKeys, lastNote, lastButton;
        EventRow? first;
        List<EventRow> rows;
        List<(int Button, ButtonTile Tile)> tiles;
        List<(int Button, ButtonTile Tile)> extras;
        lock (_gate)
        {
            lastKeys = _lastKeys; lastNote = _lastNote; lastButton = _lastButton;
            first = _rows.Count > 0 ? _rows[0] : null;
            rows = _rows.Take(40).ToList();
            tiles = TileButtons.Select(b => (b, _tiles[b])).ToList();
            extras = _tiles.Values.Where(t => t.Button >= ButtonCatalog.FirstRaw && t.Button <= ButtonCatalog.LastRaw && !TileButtons.Contains(t.Button)).Select(t => (t.Button, t)).OrderBy(t => t.Button).Take(7).ToList();
        }

        _cellDetected.Text = lastButton.Length > 0 ? lastButton : L.T("status.none");
        _cellDetected.Foreground = lastButton.Length > 0 ? Ui.Text : Ui.Text3;
        _cellResult.Text = first?.Result ?? L.T("status.none");
        _cellResult.Foreground = first == null ? Ui.Text3 : first.Handled ? Ui.Text : Ui.Text2;
        _cellSent.Text = lastKeys.Length > 0 ? lastKeys : L.T("test.nothingSent");
        _cellSent.Foreground = lastKeys.Length > 0 ? Ui.Text : Ui.Text3;

        _pausedBar.IsOpen = !live;
        _pausedBar.Title = "";
        _pausedBar.Message = L.T(C.Config.Enabled ? "test.pausedBanner" : "test.offBanner");

        // Tiles.
        _tilesGrid.Children.Clear();
        for (var i = 0; i < tiles.Count; i++)
        {
            var (button, tile) = tiles[i];
            var cell = BuildTile(button, tile);
            if (i > 0) cell.BorderThickness = new Thickness(1, 0, 0, 0);
            Grid.SetColumn(cell, i);
            _tilesGrid.Children.Add(cell);
        }
        _extraPanel.Children.Clear();
        _extraPanel.Visibility = extras.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (extras.Count > 0)
        {
            _extraPanel.Children.Add(new TextBlock { Text = L.T("mapping.sectionExtra"), FontSize = 12, Foreground = Ui.Text2 });
            var wrap = new VariableSizedWrapGrid { Orientation = Orientation.Horizontal, MaximumRowsOrColumns = 7 };
            foreach (var (button, tile) in extras)
            {
                var b = BuildTile(button, tile);
                b.BorderThickness = new Thickness(0);
                b.Width = 140;
                b.Margin = new Thickness(0, 0, 8, 0);
                wrap.Children.Add(b);
            }
            _extraPanel.Children.Add(wrap);
        }

        // Keys sent.
        while (_keysPanel.Children.Count > 1) _keysPanel.Children.RemoveAt(1);
        if (string.IsNullOrWhiteSpace(lastKeys))
        {
            _keysPanel.Children.Add(new TextBlock { Text = L.T("test.nothingSent"), FontSize = 14, Foreground = Ui.Text, Margin = new Thickness(0, 6, 0, 0) });
            _keysPanel.Children.Add(Ui.Caption(L.T("test.waiting")));
        }
        else
        {
            var wrap = new VariableSizedWrapGrid { Orientation = Orientation.Horizontal, MaximumRowsOrColumns = 4, Margin = new Thickness(0, 6, 0, 0) };
            foreach (var part in lastKeys.Split('+', StringSplitOptions.RemoveEmptyEntries))
            {
                var cap = new Border
                {
                    Background = Ui.Subtle, BorderBrush = Ui.ControlBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(10, 4, 10, 5), Margin = new Thickness(0, 0, 6, 6),
                    Child = new TextBlock { Text = part.Trim(), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text },
                };
                wrap.Children.Add(cap);
            }
            _keysPanel.Children.Add(wrap);
            var sub = lastButton.Length > 0 ? lastButton + (lastNote.Length > 0 && lastNote != lastKeys ? ", " + lastNote : "") : lastNote;
            if (sub.Length > 0) _keysPanel.Children.Add(Ui.Caption(sub));
        }
        var rawHint = Ui.Caption(L.T("test.rawHint"));
        rawHint.Margin = new Thickness(0, 14, 0, 0);
        _keysPanel.Children.Add(rawHint);

        // Events table.
        _eventsPanel.Children.Clear();
        if (rows.Count == 0)
        {
            var empty = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 18, 0, 0) };
            empty.Children.Add(Ui.Icon("\uE962", 16, Ui.Text2));
            empty.Children.Add(Ui.Caption(L.T("test.noEvents")));
            _eventsPanel.Children.Add(empty);
            return;
        }
        foreach (var row in rows)
        {
            var g = new Grid { Padding = new Thickness(0, 8, 0, 8), ColumnSpacing = 10 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(128) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            g.Children.Add(new TextBlock { Text = row.Time.ToString("HH:mm:ss"), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11, Foreground = Ui.Text2, VerticalAlignment = VerticalAlignment.Center });
            var det = new TextBlock { Text = row.Detected, FontSize = 12, Foreground = Ui.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(det, 1); g.Children.Add(det);
            var res = new TextBlock { Text = row.Result, FontSize = 12, Foreground = row.Handled ? Ui.Text : Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(res, 2); g.Children.Add(res);
            var keys = new TextBlock { Text = row.Keys, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11, Foreground = row.Keys.Length > 0 ? Ui.Text : Ui.Text3, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(keys, 3); g.Children.Add(keys);
            var border = new Border { BorderBrush = Ui.Divider, BorderThickness = new Thickness(0, 1, 0, 0), Child = g };
            _eventsPanel.Children.Add(border);
        }
    }

    private Border BuildTile(int button, ButtonTile tile)
    {
        var active = tile.Down;
        var sp = new StackPanel { Padding = new Thickness(10, 10, 10, 10), Spacing = 2 };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        head.Children.Add(Ui.Icon(TileGlyph(button), 12, active ? Ui.Text : Ui.Text2));
        head.Children.Add(new TextBlock { Text = TileLabel(button), FontSize = 12, Foreground = active ? Ui.Text : Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis });
        sp.Children.Add(head);
        var status = tile.Presses == 0 ? L.T("status.none") : active ? L.T("test.down") + ", " + tile.Presses : L.F("test.pressCount", tile.Presses);
        sp.Children.Add(new TextBlock { Text = status, FontSize = 11, Foreground = active ? Ui.AccentBrush : Ui.Text3, TextTrimming = TextTrimming.CharacterEllipsis });
        if (tile.LastSent.Length > 0 && !active)
            sp.Children.Add(new TextBlock { Text = tile.LastSent, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 10, Foreground = Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
        return new Border
        {
            Background = active ? Ui.AccentSoft : new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            CornerRadius = new CornerRadius(4),
            BorderBrush = Ui.Divider,
            Child = sp,
        };
    }

    private static string TileGlyph(int button) => button switch
    {
        ButtonCatalog.WheelUp => "\uE74A",
        ButtonCatalog.WheelDown => "\uE74B",
        ButtonCatalog.TiltLeft => "\uE76B",
        ButtonCatalog.TiltRight => "\uE76C",
        _ => "\uE962",
    };
}
