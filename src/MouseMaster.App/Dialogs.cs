using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Macros;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Fluent ContentDialogs: info, confirm, text prompt, choice, app link, shortcut capture and macro recorder.</summary>
public static class Dialogs
{
    private static ContentDialog Make(XamlRoot root, string title, object content, string? primary, string? close, bool accent = true)
    {
        var d = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = content,
            PrimaryButtonText = primary,
            CloseButtonText = close,
            DefaultButton = primary != null ? ContentDialogButton.Primary : ContentDialogButton.Close,
            RequestedTheme = Ui.IsDark ? ElementTheme.Dark : ElementTheme.Light,
            FlowDirection = FlowDirection.LeftToRight,
        };
        if (accent && primary != null) d.PrimaryButtonStyle = (Style)Application.Current.Resources["AccentButtonStyle"];
        if (primary == null) d.PrimaryButtonText = "";
        if (close == null) { d.CloseButtonText = ""; d.CloseButtonStyle = (Style)Application.Current.Resources["DefaultButtonStyle"]; }
        d.Resources["ContentDialogMaxWidth"] = 640d;
        d.Resources["ContentDialogMinWidth"] = 420d;
        return d;
    }

    public static async Task InfoAsync(XamlRoot root, string title, string message)
    {
        var d = Make(root, title, new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, LineHeight = 20 }, L.T("common.ok"), null);
        await d.ShowAsync();
    }

    public static async Task<bool> AskAsync(XamlRoot root, string title, string message, string okText, string cancelText, bool danger = false)
    {
        var d = Make(root, title, new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, LineHeight = 20 }, okText, cancelText, accent: !danger);
        return await d.ShowAsync() == ContentDialogResult.Primary;
    }

    public static async Task<string?> TextInputAsync(XamlRoot root, string title, string label, string initial, string placeholder, Func<string, string?> validate, string? okText = null)
    {
        var box = new TextBox { Text = initial, PlaceholderText = placeholder, Header = label, MaxLength = 2000 };
        var error = new TextBlock { Foreground = Ui.Critical, FontSize = 12, Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap };
        var panel = new StackPanel { Spacing = 8, MinWidth = 360 };
        panel.Children.Add(box);
        panel.Children.Add(error);
        var d = Make(root, title, panel, okText ?? L.T("common.save"), L.T("common.cancel"));
        string? result = null;
        d.PrimaryButtonClick += (_, args) =>
        {
            var value = box.Text.Trim();
            var err = validate(value);
            if (err != null)
            {
                args.Cancel = true;
                error.Text = err;
                error.Visibility = Visibility.Visible;
                return;
            }
            result = value;
        };
        box.TextChanged += (_, _) => error.Visibility = Visibility.Collapsed;
        d.Opened += (_, _) => { box.Focus(FocusState.Programmatic); box.SelectAll(); };
        var r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? result : null;
    }

    public static async Task<int?> ChoiceAsync(XamlRoot root, string title, string hint, IReadOnlyList<(string Text, string? Sub)> items, int selectedIndex)
    {
        var list = new ListView { SelectionMode = ListViewSelectionMode.Single, MaxHeight = 340, MinWidth = 380 };
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(Ui.Caption(hint));
        var indices = new List<int>();
        for (var i = 0; i < items.Count; i++)
        {
            var it = items[i];
            var row = new StackPanel { Padding = new Thickness(4, 6, 4, 6), Spacing = 2 };
            row.Children.Add(new TextBlock { Text = it.Text, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            if (!string.IsNullOrEmpty(it.Sub)) row.Children.Add(Ui.Caption(it.Sub));
            list.Items.Add(row);
            indices.Add(i);
        }
        if (items.Count > 0) list.SelectedIndex = Math.Clamp(selectedIndex, 0, items.Count - 1);
        panel.Children.Add(list);
        var d = Make(root, title, panel, L.T("common.select"), L.T("common.cancel"));
        int? picked = null;
        d.PrimaryButtonClick += (_, args) =>
        {
            if (list.SelectedIndex < 0) { args.Cancel = true; return; }
            picked = list.SelectedIndex;
        };
        list.DoubleTapped += (_, _) => { if (list.SelectedIndex >= 0) { picked = list.SelectedIndex; d.Hide(); } };
        var r = await d.ShowAsync();
        if (r == ContentDialogResult.Primary && list.SelectedIndex >= 0) picked = list.SelectedIndex;
        return picked;
    }

    public static async Task<string?> LinkAppAsync(XamlRoot root, AppController controller, string profileId, string profileName)
    {
        var box = new TextBox { PlaceholderText = L.T("profiles.appPlaceholder"), Header = L.T("profiles.pickAppHint") };
        var list = new ListView { MaxHeight = 220, MinWidth = 380, SelectionMode = ListViewSelectionMode.Single };
        var error = new TextBlock { Foreground = Ui.Critical, FontSize = 12, Visibility = Visibility.Collapsed };
        var refresh = Ui.StdButton(L.T("profiles.refresh"), "\uE72C");

        void Populate()
        {
            list.Items.Clear();
            try
            {
                var own = Process.GetCurrentProcess().ProcessName;
                var apps = Process.GetProcesses()
                    .Where(p => p.Id != Environment.ProcessId && p.MainWindowHandle != IntPtr.Zero && !string.IsNullOrWhiteSpace(p.MainWindowTitle))
                    .Select(p => p.ProcessName + ".exe")
                    .Where(n => !string.Equals(n, own + ".exe", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                foreach (var a in apps) list.Items.Add(new TextBlock { Text = a, Padding = new Thickness(2, 4, 2, 4) });
            }
            catch { }
        }

        refresh.Click += (_, _) => Populate();
        list.SelectionChanged += (_, _) => { if (list.SelectedItem is TextBlock tb) { box.Text = tb.Text; error.Visibility = Visibility.Collapsed; } };

        var panel = new StackPanel { Spacing = 10, MinWidth = 380 };
        panel.Children.Add(box);
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(list, 0);
        Grid.SetColumn(refresh, 1);
        refresh.Margin = new Thickness(8, 0, 0, 0);
        refresh.VerticalAlignment = VerticalAlignment.Top;
        row.Children.Add(list);
        row.Children.Add(refresh);
        panel.Children.Add(row);
        panel.Children.Add(error);

        var d = Make(root, L.F("profiles.pickAppTitle", profileName), panel, L.T("profiles.link"), L.T("common.cancel"));
        string? result = null;
        d.PrimaryButtonClick += (_, args) =>
        {
            var value = box.Text.Trim();
            if (!MouseMaster.Core.AppMatching.AppMatcher.IsUsable(value)) { args.Cancel = true; error.Text = L.T("profiles.appInvalid"); error.Visibility = Visibility.Visible; return; }
            var clean = MouseMaster.Core.AppMatching.AppMatcher.Clean(value);
            var profile = controller.Config.FindProfile(profileId);
            if (profile != null && profile.Apps.Any(a => MouseMaster.Core.AppMatching.AppMatcher.Matches(a, clean)))
            {
                args.Cancel = true; error.Text = L.T("profiles.appExists"); error.Visibility = Visibility.Visible; return;
            }
            result = clean;
        };
        d.Opened += (_, _) => { Populate(); box.Focus(FocusState.Programmatic); };
        var r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? result : null;
    }

    public static async Task<string?> CaptureComboAsync(XamlRoot root, string heading, string hint, bool allowClear = false)
    {
        var capture = new KeyboardCaptureService();
        var pressedOrder = new List<int>();
        var down = new HashSet<int>();
        var anything = false;
        var preview = "";
        var statusText = new TextBlock { Text = L.T("capture.waiting"), Foreground = Ui.Text2, FontSize = 12 };
        var previewBox = new Border
        {
            Background = Ui.Subtle,
            BorderBrush = Ui.ControlBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Height = 72,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        var panel = new StackPanel { Spacing = 10, MinWidth = 400 };
        panel.Children.Add(Ui.Caption(hint));
        panel.Children.Add(previewBox);
        panel.Children.Add(statusText);

        var d = Make(root, heading, panel, L.T("common.save"), L.T("common.cancel"));
        string? result = null;
        TaskCompletionSource<string?> tcs = new();
        void Finish(string? value) { if (tcs.Task.IsCompleted) return; result = value; tcs.TrySetResult(value); d.Hide(); }

        string BuildLive()
        {
            var mods = KeyModifiers.None; var mainVk = 0;
            foreach (var vk in pressedOrder.Where(down.Contains))
            {
                var m = KeyCatalog.ModifierForVirtualKey(vk);
                if (m != KeyModifiers.None) mods |= m; else mainVk = vk;
            }
            var parts = new List<string>();
            if (mods.HasFlag(KeyModifiers.Ctrl)) parts.Add("Ctrl");
            if (mods.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
            if (mods.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
            if (mods.HasFlag(KeyModifiers.Win)) parts.Add("Win");
            if (mainVk != 0) parts.Add(KeyCatalog.NameFromVirtualKey(mainVk));
            return string.Join("+", parts);
        }

        void Render()
        {
            var sp = (StackPanel)previewBox.Child;
            sp.Children.Clear();
            if (preview.Length == 0)
            {
                sp.Children.Add(new TextBlock { Text = L.T("capture.waiting"), Foreground = Ui.Text2 });
                return;
            }
            foreach (var part in preview.Split('+', StringSplitOptions.RemoveEmptyEntries))
            {
                var isMain = !KeyCatalog.TryParseModifier(part, out _);
                sp.Children.Add(new Border
                {
                    Background = isMain ? Ui.AccentSoft : Ui.Subtle,
                    BorderBrush = isMain ? Ui.AccentBrush : Ui.ControlBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(10, 4, 10, 5),
                    Child = new TextBlock { Text = part, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = isMain ? Ui.Text : Ui.Text2 },
                });
            }
        }

        void HandleKey(int vk, bool isDown)
        {
            if (isDown)
            {
                if (vk == 0x1B) { Finish(null); return; }
                if (vk == 0x08 && allowClear && down.Count == 0) { Finish(""); return; }
                anything = true;
                if (down.Add(vk)) pressedOrder.Add(vk);
            }
            else
            {
                down.Remove(vk);
                if (down.Count == 0 && anything)
                {
                    anything = false;
                    var mods = KeyModifiers.None; var mainVk = 0;
                    foreach (var k in pressedOrder)
                    {
                        var m = KeyCatalog.ModifierForVirtualKey(k);
                        if (m != KeyModifiers.None) mods |= m; else mainVk = k;
                    }
                    if (mainVk == 0)
                    {
                        statusText.Text = L.T("capture.modifierOnly");
                        pressedOrder.Clear();
                        preview = "";
                        Render();
                        return;
                    }
                    if (KeyCombo.TryParse(KeyCatalog.NameFromVirtualKey(mainVk), out var mainCombo, out _))
                    {
                        var withMods = new KeyCombo(mods | mainCombo.Modifiers, mainCombo.VirtualKey, mainCombo.KeyName);
                        Finish(withMods.ToDisplayString());
                        return;
                    }
                }
            }
            preview = BuildLive();
            statusText.Text = preview.Length > 0 && down.Count == 0 ? L.T("capture.modifierOnly") : "";
            Render();
        }

        void OnKey(int vk, bool downFlag) => d.DispatcherQueue.TryEnqueue(() => HandleKey(vk, downFlag));
        capture.KeyEvent += OnKey;
        d.Opened += (_, _) =>
        {
            if (!capture.Start()) statusText.Text = capture.LastError ?? "Keyboard capture failed.";
            Render();
        };
        d.Closing += (_, _) => { capture.KeyEvent -= OnKey; try { capture.Dispose(); } catch { } };
        _ = d.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.IsFaulted || t.IsCanceled) tcs.TrySetResult(null);
        }, TaskScheduler.FromCurrentSynchronizationContext());
        var res = await tcs.Task;
        try { capture.Dispose(); } catch { }
        return res;
    }

    public static async Task<List<MacroStep>?> RecordMacroAsync(XamlRoot root)
    {
        var capture = new KeyboardCaptureService();
        var recorder = new MacroRecorder();
        var watch = new Stopwatch();
        var status = new TextBlock { Text = "", Foreground = Ui.Text2, FontSize = 12 };
        var preview = new TextBlock { Text = L.T("mapping.recordingMacro"), Foreground = Ui.Text, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis };
        var panel = new StackPanel { Spacing = 10, MinWidth = 400 };
        panel.Children.Add(Ui.Caption(L.T("mapping.recordingMacro")));
        panel.Children.Add(new Border { Background = Ui.Subtle, BorderBrush = Ui.Critical, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 12, 12, 12), Child = preview });
        panel.Children.Add(status);
        var d = Make(root, L.T("mapping.recordMacro"), panel, L.T("mapping.stopRecording"), L.T("common.cancel"));
        var timer = d.DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(100);
        List<MacroStep>? steps = null;
        void Update()
        {
            status.Text = L.F("mapping.recordStatus", recorder.Steps.Count, watch.Elapsed.TotalSeconds);
            preview.Text = string.Join("   ", recorder.Steps.TakeLast(4).Select(s => s.IsDelay ? $"wait {s.DelayMs} ms" : s.Keys));
        }
        timer.Tick += (_, _) => Update();
        var stoppedWithF12 = false;
        d.PrimaryButtonClick += (_, _) => { capture.Stop(); steps = recorder.Finish(); };
        d.Closing += (_, _) => { timer.Stop(); try { capture.KeyEvent -= OnCaptureKey; capture.Dispose(); } catch { } };
        void OnCaptureKey(int vk, bool isDown)
        {
            if (vk == 0x1B) { if (isDown) d.DispatcherQueue.TryEnqueue(() => { steps = null; d.Hide(); }); return; }
            if (vk == 0x7B) { if (isDown) d.DispatcherQueue.TryEnqueue(() => { capture.Stop(); steps = recorder.Finish(); stoppedWithF12 = true; d.Hide(); }); return; }
            recorder.KeyEvent(vk, isDown, watch.Elapsed.TotalMilliseconds);
            d.DispatcherQueue.TryEnqueue(Update);
        }
        d.Opened += (_, _) =>
        {
            watch.Start(); recorder.Start();
            capture.KeyEvent += OnCaptureKey;
            if (!capture.Start()) status.Text = capture.LastError ?? "Keyboard capture failed.";
            timer.Start();
        };
        var r = await d.ShowAsync();
        if (r == ContentDialogResult.Primary || stoppedWithF12) return steps ?? recorder.Finish();
        return null;
    }
}

/// <summary>The "/" action palette: search box on top, grouped results, keycap hints and recents.</summary>
public sealed class PaletteDialog
{
    private readonly AppController _c;
    private readonly XamlRoot _root;
    private readonly bool _keyOnly;
    private readonly ContentDialog _dialog;
    private readonly TextBox _box;
    private readonly StackPanel _list;
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _footer;
    private readonly List<CatalogAction> _flat = new();
    private readonly List<Border> _rows = new();
    private int _selected;
    private TaskCompletionSource<ButtonAction?> _tcs = new();

    public PaletteDialog(AppController controller, XamlRoot root, string initialQuery, bool keyOnly)
    {
        _c = controller;
        _root = root;
        _keyOnly = keyOnly;
        _box = new TextBox
        {
            PlaceholderText = L.T("palette.placeholder"),
            FontSize = 15,
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            Padding = new Thickness(12, 10, 12, 10),
        };
        _box.Text = initialQuery ?? "";
        _box.TextChanged += (_, _) => Rebuild();
        _box.KeyDown += OnBoxKeyDown;

        _list = new StackPanel { Spacing = 1, Padding = new Thickness(8, 4, 8, 8) };
        _scroll = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 400, MinHeight = 120 };
        _footer = new TextBlock { Text = L.T("palette.hint"), FontSize = 11, Foreground = Ui.Text3, Margin = new Thickness(14, 0, 14, 10) };

        var body = new StackPanel { Width = 560, Spacing = 0 };
        body.Children.Add(new Border
        {
            Background = Ui.Layer,
            BorderBrush = Ui.ControlBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(12, 8, 12, 8),
            Child = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) } },
                Children =
                {
                    WithColumn(Ui.Icon("\uE721", 14, Ui.Text2), 0),
                    WithColumn(_box, 1),
                },
            },
        });
        body.Children.Add(new Border { Height = 1, Background = Ui.Divider });
        body.Children.Add(_scroll);
        body.Children.Add(_footer);

        _dialog = new ContentDialog
        {
            XamlRoot = root,
            Content = body,
            RequestedTheme = Ui.IsDark ? ElementTheme.Dark : ElementTheme.Light,
            CloseButtonText = "",
            CloseButtonStyle = (Style)Application.Current.Resources["DefaultButtonStyle"],
        };
        _dialog.Resources["ContentDialogMaxWidth"] = 640d;
        _dialog.Resources["ContentDialogMinWidth"] = 600d;
        _dialog.Resources["ContentDialogPadding"] = new Thickness(0);
        _dialog.Opened += (_, _) => { Rebuild(); _box.Focus(FocusState.Programmatic); _box.SelectionStart = _box.Text.Length; };
        _dialog.Closing += (_, _) => _tcs.TrySetResult(null);

        var tb = new TextBlock { Text = L.T("palette.title"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text2, Margin = new Thickness(16, 12, 16, 0) };
        body.Children.Insert(0, tb);
    }

    private static T WithColumn<T>(T element, int col) where T : FrameworkElement { Grid.SetColumn(element, col); return element; }

    public Task<ButtonAction?> ShowAsync()
    {
        _tcs = new TaskCompletionSource<ButtonAction?>();
        _ = _dialog.ShowAsync().AsTask().ContinueWith(t => { if (t.IsFaulted || t.IsCanceled) _tcs.TrySetResult(null); }, TaskScheduler.FromCurrentSynchronizationContext());
        return _tcs.Task;
    }

    public void Close() => _dialog.Hide();
    public void Hide() => _dialog.Hide();

    private void Rebuild()
    {
        var query = _box.Text;
        var results = ActionSearch.Search(query, _keyOnly);
        _flat.Clear();
        _rows.Clear();
        _list.Children.Clear();
        _selected = 0;
        string? lastGroup = null;
        var index = 0;
        foreach (var action in results)
        {
            if (action.GroupKey != lastGroup)
            {
                lastGroup = action.GroupKey;
                _list.Children.Add(new TextBlock
                {
                    Text = ActionCatalog.GroupTitle(action.GroupKey),
                    FontSize = 12,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = Ui.Text2,
                    Margin = new Thickness(10, 10, 10, 4),
                });
            }
            _flat.Add(action);
            var rowIndex = index++;
            var row = BuildRow(action, rowIndex);
            _rows.Add(row);
            _list.Children.Add(row);
        }
        if (_flat.Count == 0)
        {
            _list.Children.Add(new TextBlock { Text = L.T("palette.noMatches"), Foreground = Ui.Text2, Margin = new Thickness(12, 18, 12, 18), TextWrapping = TextWrapping.Wrap });
        }
        UpdateSelection();
        _footer.Text = L.T("palette.hint");
    }

    private Border BuildRow(CatalogAction action, int index)
    {
        var grid = new Grid { ColumnSpacing = 12, Padding = new Thickness(10, 8, 10, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = new Border
        {
            Width = 32, Height = 32, CornerRadius = new CornerRadius(4), Background = Ui.Subtle,
            Child = Ui.Icon(action.IsCustom ? "\uE765" : action.GroupKey switch
            {
                "palette.group.common" => "\uE8C8",
                "palette.group.media" => "\uE8D6",
                "palette.group.browser" => "\uE774",
                "palette.group.keys" => "\uE765",
                "palette.group.system" => "\uE756",
                "palette.group.recent" => "\uE81C",
                _ => "\uE8FD",
            }, 15, Ui.Text2),
        };
        Grid.SetColumn(icon, 0);
        grid.Children.Add(icon);
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
        texts.Children.Add(new TextBlock { Text = action.Name, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, TextTrimming = TextTrimming.CharacterEllipsis });
        texts.Children.Add(new TextBlock { Text = action.Description, FontSize = 12, Foreground = Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis });
        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);
        if (!string.IsNullOrEmpty(action.Chip))
        {
            var chip = Ui.KeyCaps(action.Chip);
            Grid.SetColumn(chip, 2);
            grid.Children.Add(chip);
        }
        var border = new Border
        {
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            Child = grid,
            Tag = index,
        };
        border.PointerEntered += (_, _) => { _selected = index; UpdateSelection(); };
        border.PointerPressed += (_, _) => _ = PickAsync(action);
        return border;
    }

    private void UpdateSelection()
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            var selected = i == _selected;
            _rows[i].Background = selected ? Ui.SubtleStrong : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            _rows[i].BorderBrush = selected ? Ui.AccentBrush : null;
            _rows[i].BorderThickness = selected ? new Thickness(3, 0, 0, 0) : new Thickness(0);
        }
        if (_selected >= 0 && _selected < _rows.Count)
        {
            try { _rows[_selected].StartBringIntoView(); } catch { }
        }
    }

    private void OnBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Down) { e.Handled = true; if (_flat.Count > 0) { _selected = (_selected + 1) % _flat.Count; UpdateSelection(); } }
        else if (e.Key == Windows.System.VirtualKey.Up) { e.Handled = true; if (_flat.Count > 0) { _selected = (_selected - 1 + _flat.Count) % _flat.Count; UpdateSelection(); } }
        else if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; if (_selected >= 0 && _selected < _flat.Count) _ = PickAsync(_flat[_selected]); }
        else if (e.Key == Windows.System.VirtualKey.Escape) { e.Handled = true; _dialog.Hide(); }
    }

    private async Task PickAsync(CatalogAction action)
    {
        var picked = action.Build();
        if (action.NeedsInput)
        {
            string title, label, initial = "";
            Func<string, string?> validate;
            switch (action.Id)
            {
                case "typetext":
                    title = L.T("palette.prompt.typeTitle"); label = L.T("palette.prompt.typeLabel");
                    validate = v => string.IsNullOrEmpty(v) ? L.T("palette.prompt.typeInvalid") : v.Length > ActionValidator.MaxTextLength ? L.T("dlg.nameTooLong") : null;
                    break;
                case "openprogram":
                    title = L.T("palette.prompt.programTitle"); label = L.T("palette.prompt.programLabel");
                    validate = v => string.IsNullOrWhiteSpace(v) ? L.T("palette.prompt.programInvalid") : null;
                    break;
                case "openfolder":
                    title = L.T("palette.prompt.folderTitle"); label = L.T("palette.prompt.folderLabel");
                    validate = v => string.IsNullOrWhiteSpace(v) ? L.T("palette.prompt.folderInvalid") : null;
                    break;
                default:
                    title = L.T("palette.prompt.urlTitle"); label = L.T("palette.prompt.urlLabel");
                    validate = v => ActionValidator.IsWebAddress(v) ? null : L.T("palette.prompt.urlInvalid");
                    break;
            }
            _dialog.Hide();
            var value = await Dialogs.TextInputAsync(_root, title, label, initial, "", validate, L.T("common.ok"));
            if (value == null) { _tcs.TrySetResult(null); return; }
            picked = action.Id switch
            {
                "typetext" => ButtonAction.TypeText(value),
                "openprogram" => ButtonAction.OpenProgram(value),
                "openfolder" => ButtonAction.OpenFolder(value),
                _ => ButtonAction.OpenUrl(value),
            };
        }
        if (!action.IsCustom && !action.Id.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)) RecentActions.Touch(action.Id);
        if (!_dialog.DispatcherQueue.HasThreadAccess) { _dialog.DispatcherQueue.TryEnqueue(() => { _dialog.Hide(); _tcs.TrySetResult(picked); }); }
        else { _dialog.Hide(); _tcs.TrySetResult(picked); }
    }
}
