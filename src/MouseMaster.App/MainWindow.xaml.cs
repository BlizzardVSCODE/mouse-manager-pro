using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Localization;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.UI;
using Windows.UI.ViewManagement;
using WinRT.Interop;

namespace MouseMaster.App;

public enum PageId
{
    Buttons,
    Profiles,
    Test,
    Settings,
    About,
}

public sealed partial class MainWindow : Window
{
    private const int MinWidthDip = 900;
    private const int MinHeightDip = 620;

    private readonly AppController _c = new();
    private readonly bool _startMinimized;
    private readonly Dictionary<PageId, PageBase> _pages = new();
    private readonly List<NavigationViewItem> _navItems = new();
    private PageId _current = PageId.Buttons;
    private PageBase? _activePage;
    private string _appliedLanguage = "";
    private string _appliedTheme = "";
    private bool _reallyExit;
    private bool _hintShown;
    private bool _initialized;
    private bool _enforcingSize;
    private AppWindow? _appWindow;
    private UISettings? _uiSettings;

    public MainWindow(bool startMinimized)
    {
        _startMinimized = startMinimized;
        InitializeComponent();
        Title = "Mouse Manager Pro";

        _appWindow = AppWindow;
        _navItems.AddRange(new[] { NavButtons, NavProfiles, NavTest, NavSettings, NavAbout });
        foreach (var item in _navItems) item.Tag = (string)item.Tag;

        // App icon in the title bar, loaded from the extracted assets next to the exe.
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "appicon.png");
            if (File.Exists(iconPath)) TitleIcon.Source = new BitmapImage(new Uri(iconPath));
        }
        catch { /* icon is cosmetic */ }

        // Real Mica material with the official Windows App SDK backdrop; acrylic is the fallback.
        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            try { SystemBackdrop = new DesktopAcrylicBackdrop(); } catch { /* plain background */ }
        }

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);

        try { _uiSettings = new UISettings(); } catch { }

        _appWindow.Resize(new SizeInt32(1340, 860));
        CenterOnDisplay();
        _appWindow.Changed += OnAppWindowChanged;
        _appWindow.Closing += OnAppWindowClosing;
        Root.ActualThemeChanged += (_, _) => OnSystemThemeChanged();

        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Number1, Windows.System.VirtualKeyModifiers.Control, () => Navigate(PageId.Buttons)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Number2, Windows.System.VirtualKeyModifiers.Control, () => Navigate(PageId.Profiles)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Number3, Windows.System.VirtualKeyModifiers.Control, () => Navigate(PageId.Test)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Number4, Windows.System.VirtualKeyModifiers.Control, () => Navigate(PageId.Settings)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Number5, Windows.System.VirtualKeyModifiers.Control, () => Navigate(PageId.About)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Left, Windows.System.VirtualKeyModifiers.Menu, () => StepPage(-1)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.Right, Windows.System.VirtualKeyModifiers.Menu, () => StepPage(1)));
        Root.KeyboardAccelerators.Add(MakeAccel(Windows.System.VirtualKey.K, Windows.System.VirtualKeyModifiers.Control, () => OpenPaletteForCurrent()));
        Root.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = Windows.System.VirtualKey.K, Modifiers = Windows.System.VirtualKeyModifiers.None });
        Root.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = Windows.System.VirtualKey.Divide, Modifiers = Windows.System.VirtualKeyModifiers.None });

        // Slash key opens the palette on the Buttons page (unless the user is typing in a text field).
        Root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(OnRootKeyDown), handledEventsToo: true);

        Nav.PaneOpened += (_, _) => PaneStatus.Visibility = Visibility.Visible;
        Nav.PaneClosed += (_, _) => PaneStatus.Visibility = Visibility.Collapsed;

        Root.Loaded += (_, _) => OnLoaded();
    }

    private static KeyboardAccelerator MakeAccel(Windows.System.VirtualKey key, Windows.System.VirtualKeyModifiers mods, Action action)
    {
        var acc = new KeyboardAccelerator { Key = key, Modifiers = mods };
        acc.Invoked += (_, e) => { e.Handled = true; action(); };
        return acc;
    }

    private void OnLoaded()
    {
        if (_initialized) return;
        _initialized = true;

        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "mousemaster.ico");
        System.Drawing.Icon? icon = File.Exists(iconPath) ? new System.Drawing.Icon(iconPath) : null;
        _c.Init(WindowNative.GetWindowHandle(this), icon);
        _c.ShowRequested += ShowFromTray;
        _c.ExitRequested += ExitFromTray;
        _c.ConfigChanged += OnConfigChanged;
        _c.StatusChanged += OnStatusChanged;

        _appliedLanguage = L.Language;
        _appliedTheme = _c.Config.Theme;
        ApplyAppearance();
        BuildPages();
        UpdateNavTexts();
        UpdatePane();

        var saved = LoadLastPage();
        Navigate(saved, save: false);

        if (_startMinimized)
        {
            _appWindow?.Hide();
            return;
        }
        _c.OnHotkeyRegistrationFailedOnStartup();

        var shotDir = Environment.GetEnvironmentVariable("MM_SHOT_DIR");
        if (!string.IsNullOrEmpty(shotDir)) DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, async () => await RunShotsAsync(shotDir));

        if (_c.HookError != null)
        {
            _ = Dialogs.InfoAsync(Root.XamlRoot, L.T("error.title"), L.F("error.hookFailed", _c.HookError) + "\n\n" + L.T("error.hookFailedHint"));
        }
        if (!string.IsNullOrEmpty(_c.LoadWarning))
        {
            _ = Dialogs.InfoAsync(Root.XamlRoot, L.T("error.configResetTitle"), L.T("error.configReset") + "\n\n" + _c.LoadWarning);
        }
    }

    // ------------------------------------------------------------------ appearance

    private static bool IsSystemDark()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    private void ApplyAppearance()
    {
        var theme = _c.Config.Theme;
        Root.RequestedTheme = theme == "dark" ? ElementTheme.Dark : theme == "light" ? ElementTheme.Light : ElementTheme.Default;
        Ui.IsDark = theme == "dark" || (theme == "system" && IsSystemDark());

        // One accent: the Windows accent colour, with a readable text colour on top of it.
        try
        {
            Ui.Accent = _uiSettings?.GetColorValue(UIColorType.Accent) ?? Ui.ColorFromHex("#005FB8");
            var lum = (0.2126 * Ui.Accent.R + 0.7152 * Ui.Accent.G + 0.0722 * Ui.Accent.B) / 255.0;
            Ui.AccentText = lum > 0.62 ? Ui.ColorFromHex("#000000") : Ui.ColorFromHex("#FFFFFF");
        }
        catch { }

        ApplyTitleBarColors();
    }

    private void ApplyTitleBarColors()
    {
        try
        {
            var tb = _appWindow!.TitleBar;
            tb.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
            tb.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
            tb.ButtonForegroundColor = Ui.IsDark ? Ui.ColorFromHex("#FFFFFF") : Ui.ColorFromHex("#1A1A1A");
            tb.ButtonInactiveForegroundColor = Ui.IsDark ? Ui.ColorFromHex("#87FFFFFF") : Ui.ColorFromHex("#72000000");
            tb.ButtonHoverBackgroundColor = Ui.IsDark ? Ui.ColorFromHex("#17FFFFFF") : Ui.ColorFromHex("#12000000");
            tb.ButtonHoverForegroundColor = tb.ButtonForegroundColor;
            tb.ButtonPressedBackgroundColor = Ui.IsDark ? Ui.ColorFromHex("#0FFFFFFF") : Ui.ColorFromHex("#0A000000");
            tb.ButtonPressedForegroundColor = tb.ButtonInactiveForegroundColor;
        }
        catch { /* older builds */ }
    }

    private void OnSystemThemeChanged()
    {
        if (!_initialized) return;
        if (_c.Config.Theme != "system") return;
        Ui.IsDark = IsSystemDark();
        ApplyTitleBarColors();
    }

    // ------------------------------------------------------------------ window

    private void CenterOnDisplay()
    {
        try
        {
            var area = DisplayArea.GetFromWindowId(_appWindow!.Id, DisplayAreaFallback.Primary).WorkArea;
            var w = 1340; var h = 860;
            _appWindow.MoveAndResize(new RectInt32(area.X + Math.Max(0, (area.Width - w) / 2), area.Y + Math.Max(0, (area.Height - h) / 2), w, h));
        }
        catch { }
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (!args.DidSizeChange || _enforcingSize) return;
        var size = sender.Size;
        var scale = Root.XamlRoot?.RasterizationScale ?? 1.25;
        var w = Math.Max((int)(MinWidthDip * scale), size.Width);
        var h = Math.Max((int)(MinHeightDip * scale), size.Height);
        if (w != size.Width || h != size.Height)
        {
            _enforcingSize = true;
            sender.Resize(new SizeInt32(w, h));
            _enforcingSize = false;
        }
    }

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_reallyExit) return;
        args.Cancel = true;
        _appWindow?.Hide();
        if (!_hintShown)
        {
            _hintShown = true;
            _c.Notify(L.T("tray.hiddenRunning"));
        }
    }

    public void ShowFromTray()
    {
        try
        {
            _appWindow?.Show();
            var hwnd = WindowNative.GetWindowHandle(this);
            ShowWindow(hwnd, 9 /* SW_RESTORE */);
            SetForegroundWindow(hwnd);
            Activate();
            if (!_c.HookRunning && _c.Config.Enabled) _c.RetryHook();
            _activePage?.Reload();
        }
        catch (Exception ex) { AppLog.Write("ShowFromTray", ex); }
    }

    private async void ExitFromTray()
    {
        var ok = await Dialogs.AskAsync(Root.XamlRoot, L.T("tray.exitTitle"), L.T("tray.exitConfirm"), L.T("tray.exit"), L.T("common.cancel"), danger: false);
        if (!ok) return;
        _reallyExit = true;
        _c.Dispose();
        Close();
    }

    // ------------------------------------------------------------------ navigation

    private void BuildPages()
    {
        _pages.Clear();
        _pages[PageId.Buttons] = new ButtonsPage(_c, this);
        _pages[PageId.Profiles] = new ProfilesPage(_c);
        _pages[PageId.Test] = new TestPage(_c);
        _pages[PageId.Settings] = new SettingsPage(_c);
        _pages[PageId.About] = new AboutPage(_c);
    }

    private void UpdateNavTexts()
    {
        TitleText.Text = L.T("app.name");
        NavButtons.Content = L.T("nav.buttons");
        NavProfiles.Content = L.T("nav.profiles");
        NavTest.Content = L.T("nav.test");
        NavSettings.Content = L.T("nav.settings");
        NavAbout.Content = L.T("nav.about");
        EnableLabel.Text = L.T("tray.enabled");
        ToolTipService.SetToolTip(TitleText, L.T("nav.hint"));
    }

    public void Navigate(PageId id, bool save = true)
    {
        if (!_initialized) return;
        _current = id;
        var item = _navItems[(int)id];
        if (!ReferenceEquals(Nav.SelectedItem, item)) Nav.SelectedItem = item;
        if (!_pages.TryGetValue(id, out var page)) return;
        _activePage = page;
        PageHost.Children.Clear();
        PageHost.Children.Add(page);
        page.Reload();
        if (save) SaveLastPage(id);
        // Move keyboard focus off the navigation item, so no heavy focus box sits on the pane toggle at rest.
        _ = DispatcherQueue.TryEnqueue(() => { try { PageHost.Focus(FocusState.Programmatic); } catch { } });
    }

    private void StepPage(int delta)
    {
        var values = Enum.GetValues<PageId>();
        var next = Math.Clamp((int)_current + delta, 0, values.Length - 1);
        Navigate(values[next]);
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (!_initialized) return;
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag && Enum.TryParse<PageId>(tag, true, out var id))
        {
            if (id != _current) Navigate(id);
            else _activePage?.Reload();
        }
    }

    private string LastPageFile => Path.Combine(_c.DataDirectory, "ui-state.txt");

    private PageId LoadLastPage()
    {
        try
        {
            if (File.Exists(LastPageFile) && Enum.TryParse<PageId>(File.ReadAllText(LastPageFile).Trim(), true, out var id)) return id;
        }
        catch { }
        return PageId.Buttons;
    }

    private void SaveLastPage(PageId id)
    {
        try
        {
            Directory.CreateDirectory(_c.DataDirectory);
            File.WriteAllText(LastPageFile, id.ToString());
        }
        catch { }
    }

    // ------------------------------------------------------------------ controller events

    private void OnConfigChanged()
    {
        if (!_initialized) return;
        var languageChanged = _appliedLanguage != L.Language;
        var themeChanged = _appliedTheme != _c.Config.Theme;
        _appliedLanguage = L.Language;
        _appliedTheme = _c.Config.Theme;
        if (themeChanged) ApplyAppearance();
        if (languageChanged || themeChanged)
        {
            var current = _current;
            BuildPages();
            UpdateNavTexts();
            Navigate(current, save: false);
        }
        else
        {
            foreach (var p in _pages.Values) p.Reload();
        }
        UpdatePane();
    }

    private void OnStatusChanged()
    {
        if (!_initialized) return;
        UpdatePane();
        _activePage?.Reload();
    }

    private void UpdatePane()
    {
        var enabled = _c.Config.Enabled;
        var paused = _c.IsPaused;
        StatusLabel.Text = !enabled ? L.T("status.off") : paused ? L.T("status.paused") : L.T("status.active");
        StatusDot.Background = !enabled ? Ui.Text3 : paused ? Ui.Caution : Ui.Success;
        StatusLabel.Foreground = Ui.Text;
        StatusProfile.Foreground = Ui.Text2;
        EnableLabel.Foreground = Ui.Text2;

        var profile = _c.EffectiveProfile;
        var source = _c.DescribeSource(out _);
        StatusProfile.Text = profile == null ? L.T("profiles.source.disabled") : profile.Name;

        StatusHotkey.Children.Clear();
        var hotkey = _c.Config.MasterHotkey ?? "";
        if (!string.IsNullOrWhiteSpace(hotkey))
        {
            StatusHotkey.Children.Add(new FontIcon { Glyph = "\uE765", FontSize = 11, Foreground = Ui.Text3, VerticalAlignment = VerticalAlignment.Center });
            StatusHotkey.Children.Add(new TextBlock { Text = hotkey, FontSize = 11, Foreground = Ui.Text3, FontFamily = new FontFamily("Cascadia Mono, Consolas"), VerticalAlignment = VerticalAlignment.Center });
        }

        EnableSwitch.IsOn = enabled;
        PauseButton.Content = Ui.ButtonContent(paused || !enabled ? "\uE768" : "\uE769", L.T(paused || !enabled ? "tray.resume" : "tray.pause"));
        if (paused || !enabled) PauseButton.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        else PauseButton.Style = null;
    }

    private void EnableSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        if (EnableSwitch.IsOn != _c.Config.Enabled) _c.SetEnabled(EnableSwitch.IsOn);
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => _c.TogglePause();

    private void OnRootKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.K && e.Key != Windows.System.VirtualKey.Divide) return;
        if (e.Key == Windows.System.VirtualKey.K && IsModifierDown(Windows.System.VirtualKey.Control)) return; // handled by accelerator
        var focused = FocusManager.GetFocusedElement(Root.XamlRoot);
        if (focused is TextBox || focused is AutoSuggestBox || focused is PasswordBox) return;
        if (_current != PageId.Buttons) return;
        if (_pages.TryGetValue(PageId.Buttons, out var p) && p is ButtonsPage bp)
        {
            e.Handled = true;
            bp.OpenPalette(e.Key == Windows.System.VirtualKey.Divide ? "/" : "");
        }
    }

    private static bool IsModifierDown(Windows.System.VirtualKey key)
        => (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key) & Windows.UI.Core.CoreVirtualKeyStates.Down) != 0;

    private void OpenPaletteForCurrent()
    {
        if (_current != PageId.Buttons) return;
        if (_pages.TryGetValue(PageId.Buttons, out var p) && p is ButtonsPage bp) bp.OpenPalette();
    }

    // ------------------------------------------------------------------ screenshots (design review hook)

    private async Task RunShotsAsync(string shotDir)
    {
        try
        {
            Directory.CreateDirectory(shotDir);
            var theme = Environment.GetEnvironmentVariable("MM_SHOT_THEME");
            var lang = Environment.GetEnvironmentVariable("MM_SHOT_LANG");
            var prefix = Environment.GetEnvironmentVariable("MM_SHOT_PREFIX");
            if (string.IsNullOrEmpty(prefix)) prefix = string.IsNullOrEmpty(theme) ? "" : theme + "-";
            var query = Environment.GetEnvironmentVariable("MM_SHOT_QUERY") ?? "";
            var size = Environment.GetEnvironmentVariable("MM_SHOT_SIZE");
            if (!string.IsNullOrEmpty(size) && size.Contains('x'))
            {
                var parts = size.Split('x');
                if (int.TryParse(parts[0], out var w) && int.TryParse(parts[1], out var h))
                {
                    _appWindow!.MoveAndResize(new RectInt32(40, 40, Math.Max((int)(MinWidthDip * (Root.XamlRoot?.RasterizationScale ?? 1.25)), w), Math.Max((int)(MinHeightDip * (Root.XamlRoot?.RasterizationScale ?? 1.25)), h)));
                }
            }
            var pagesEnv = Environment.GetEnvironmentVariable("MM_SHOT_PAGES");
            HashSet<PageId>? wanted = null;
            if (!string.IsNullOrEmpty(pagesEnv))
            {
                wanted = new HashSet<PageId>();
                foreach (var s in pagesEnv.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (Enum.TryParse<PageId>(s.Trim(), true, out var pid)) wanted.Add(pid);
            }

            _c.ApplyShotOverrides(theme, lang);
            await Task.Delay(400);
            Activate();

            foreach (var page in Enum.GetValues<PageId>())
            {
                if (wanted != null && !wanted.Contains(page)) continue;
                Navigate(page, save: false);
                await Task.Delay(700);
                CaptureWindow(Path.Combine(shotDir, prefix + page.ToString().ToLowerInvariant() + ".png"));
                if (page == PageId.Buttons && _pages.TryGetValue(PageId.Buttons, out var p) && p is ButtonsPage bp)
                {
                    var dialog = bp.OpenPalette(query, direct: true);
                    if (dialog != null)
                    {
                        await Task.Delay(700);
                                CaptureWindow(Path.Combine(shotDir, prefix + "palette.png"));
                        dialog.Hide();
                        await Task.Delay(200);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Write("Shots", ex);
        }
        finally
        {
            Environment.Exit(0);
        }
    }

    private static bool IsMostlyBlack(System.Drawing.Bitmap bmp)
    {
        var w = bmp.Width; var h = bmp.Height;
        for (var i = 0; i < 9; i++)
        {
            var px = bmp.GetPixel(w * (1 + i % 3) / 4, h * (1 + i / 3) / 4);
            if (px.R + px.G + px.B > 30) return false;
        }
        return true;
    }

    private void CaptureWindow(string path)
    {
        try
        {
            var hwnd = WindowNative.GetWindowHandle(this);
            var rect = new RECT();
            DwmGetWindowAttribute(hwnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out rect, Marshal.SizeOf<RECT>());
            var x = rect.Left; var y = rect.Top;
            var w = Math.Max(1, rect.Right - rect.Left); var h = Math.Max(1, rect.Bottom - rect.Top);
            // PrintWindow renders the window itself off-screen, so other windows cannot cover the shot and
            // nothing has to be brought to the front or touched on the desktop.
            for (var attempt = 0; attempt < 8; attempt++)
            {
                using var bmp = new System.Drawing.Bitmap(w, h);
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    var hdc = g.GetHdc();
                    PrintWindow(hwnd, hdc, 2 /* PW_RENDERFULLCONTENT */);
                    g.ReleaseHdc(hdc);
                }
                if (IsMostlyBlack(bmp)) { Thread.Sleep(350); continue; }
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                return;
            }
        }
        catch (Exception ex)
        {
            AppLog.Write("Capture", ex);
        }
    }

    // ------------------------------------------------------------------ Win32

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT rect, int size);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);
}
