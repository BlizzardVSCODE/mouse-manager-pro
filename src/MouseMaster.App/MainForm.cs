using System.Reflection;
using System.Runtime.InteropServices;
using MouseMaster.App.Pages;
using MouseMaster.Core.Interop;
using MouseMaster.Core.Localization;

namespace MouseMaster.App;

public enum PageId
{
    Buttons,
    Profiles,
    Test,
    Settings,
    About,
}

/// <summary>Borderless main window with a custom sidebar, custom title strip and animated page changes.</summary>
public sealed class MainForm : Form
{
    private const int SidebarWidth = 224;
    private const int TitleHeight = 40;
    private const int ResizeEdge = 6;

    private readonly AppController _c;
    private readonly bool _startMinimized;
    private readonly Icon _appIcon;
    private readonly SidebarPanel _sidebar;
    private readonly Panel _content;
    private readonly IconButton[] _winButtons = new IconButton[3];
    private readonly NavButton[] _navButtons = new NavButton[5];
    private readonly Dictionary<PageId, PageBase> _pages = new();
    private readonly System.Windows.Forms.Timer _slideTimer = new() { Interval = 15 };
    private PageBase? _activePage;
    private PageId _current = PageId.Buttons;
    private string _appliedLanguage = "";
    private string _appliedTheme = "";
    private bool _reallyExit;
    private bool _hintShown;
    private int _slideStep;

    public MainForm(AppController controller, bool startMinimized)
    {
        _c = controller;
        _startMinimized = startMinimized;
        _appIcon = LoadAppIcon();

        Text = "Mouse Manager Pro";
        Icon = _appIcon;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1080, 700);
        Size = new Size(1220, 800);
        BackColor = Theme.Current.Bg;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;

        _sidebar = new SidebarPanel(_c);
        for (var i = 0; i < _navButtons.Length; i++)
        {
            var index = i;
            var btn = new NavButton { Text = NavText((PageId)i), Icon = NavIcon((PageId)i), HintNumber = i + 1, BackColor = Theme.Current.Surface };
            btn.Click += (_, _) => Navigate((PageId)index);
            _navButtons[i] = btn;
            _sidebar.Controls.Add(btn);
        }
        _sidebar.AttachNav(_navButtons);
        Controls.Add(_sidebar);

        _content = new Panel { BackColor = Theme.Current.Bg };
        Controls.Add(_content);

        // Title strip window buttons (minimize, maximize, close).
        for (var i = 0; i < 3; i++)
        {
            var index = i;
            var b = new IconButton
            {
                Icon = i == 0 ? IconKind.Minimize : i == 1 ? IconKind.Maximize : IconKind.Close,
                GlyphSize = i == 0 ? 11 : 12,
                Size = new Size(40, 28),
                BackColor = Theme.Current.Bg,
                IconColor = Theme.Current.Muted,
                HoverBackground = i == 2 ? Color.FromArgb(0xC4, 0x2B, 0x1C) : Theme.Current.Hover,
            };
            b.Click += (_, _) => OnWindowButton(index);
            _winButtons[i] = b;
            Controls.Add(b);
        }

        _slideTimer.Tick += (_, _) => SlideTick();
        Load += (_, _) => OnFirstLoad();
        Shown += (_, _) => OnFirstShown();
        Resize += (_, _) => LayoutShell();
        FormClosing += OnFormClosingHandler;
    }

    public Icon AppIcon => _appIcon;

    private static Icon LoadAppIcon()
    {
        try
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MouseMaster.assets.mousemaster.ico");
            if (s != null) return new Icon(s);
        }
        catch { }
        return SystemIcons.Application;
    }

    private static string NavText(PageId id) => id switch
    {
        PageId.Buttons => L.T("nav.buttons"),
        PageId.Profiles => L.T("nav.profiles"),
        PageId.Test => L.T("nav.test"),
        PageId.Settings => L.T("nav.settings"),
        _ => L.T("nav.about"),
    };

    private static IconKind NavIcon(PageId id) => id switch
    {
        PageId.Buttons => IconKind.Layout,
        PageId.Profiles => IconKind.Layers,
        PageId.Test => IconKind.Pulse,
        PageId.Settings => IconKind.Sliders,
        _ => IconKind.Info,
    };

    private void OnFirstLoad()
    {
        _c.ShowRequested += ShowFromTray;
        _c.ExitRequested += ExitFromTray;
        _c.ConfigChanged += OnConfigChanged;
        _c.StatusChanged += OnStatusChanged;
        Theme.Changed += OnThemeChanged;

        _c.Init(Handle, _appIcon);
        _appliedLanguage = L.Language;
        _appliedTheme = _c.Config.Theme;
        ApplyThemeToShell();
        LayoutShell();
        Navigate(PageId.Buttons, animate: false);
        _c.OnHotkeyRegistrationFailedOnStartup();
        UpdateSidebar();
    }

    private void OnFirstShown()
    {
        if (_startMinimized)
        {
            Hide();
            return;
        }
        if (_c.HookError != null)
        {
            ConfirmDialog.Info(_c, L.T("error.title"), L.F("error.hookFailed", _c.HookError) + "\n\n" + L.T("error.hookFailedHint"));
        }
        if (!string.IsNullOrEmpty(_c.LoadWarning))
        {
            ConfirmDialog.Info(_c, L.T("error.configResetTitle"), L.T("error.configReset") + "\n\n" + _c.LoadWarning);
        }
    }

    // ------------------------------------------------------------------ navigation

    private PageBase CreatePage(PageId id) => id switch
    {
        PageId.Buttons => new MappingPage(_c),
        PageId.Profiles => new ProfilesPage(_c),
        PageId.Test => new TestPage(_c),
        PageId.Settings => new SettingsPage(_c),
        _ => new AboutPage(_c),
    };

    public void Navigate(PageId id, bool animate = true)
    {
        _current = id;
        for (var i = 0; i < _navButtons.Length; i++) _navButtons[i].Selected = i == (int)id;

        if (!_pages.TryGetValue(id, out var page))
        {
            page = CreatePage(id);
            _pages[id] = page;
        }

        if (_activePage != null && !ReferenceEquals(_activePage, page))
        {
            _content.Controls.Remove(_activePage);
        }
        _activePage = page;
        if (!_content.Controls.Contains(page))
        {
            _content.Controls.Add(page);
        }
        page.BringToFront();
        page.Reload();
        if (animate)
        {
            page.Location = new Point(0, 14);
            _slideStep = 0;
            _slideTimer.Start();
        }
        else
        {
            page.Location = Point.Empty;
        }
    }

    private void SlideTick()
    {
        if (_activePage == null) { _slideTimer.Stop(); return; }
        _slideStep++;
        var offset = (int)Math.Round(14 * Math.Pow(0.55, _slideStep));
        _activePage.Location = new Point(0, offset);
        if (offset <= 0) { _slideTimer.Stop(); _activePage.Location = Point.Empty; }
    }

    private void RebuildPages()
    {
        foreach (var p in _pages.Values) p.Dispose();
        _pages.Clear();
        _activePage = null;
        for (var i = 0; i < _navButtons.Length; i++) _navButtons[i].Text = NavText((PageId)i);
        Navigate(_current, animate: false);
        UpdateSidebar();
    }

    // ------------------------------------------------------------------ controller events

    private void OnConfigChanged()
    {
        var languageChanged = _appliedLanguage != L.Language;
        var themeChanged = _appliedTheme != _c.Config.Theme;
        _appliedLanguage = L.Language;
        _appliedTheme = _c.Config.Theme;
        if (languageChanged || themeChanged)
        {
            RebuildPages();
            ApplyThemeToShell();
        }
        else
        {
            if (_activePage != null) _activePage.Reload();
        }
        UpdateSidebar();
    }

    private void OnStatusChanged()
    {
        UpdateSidebar();
        if (_current == PageId.Profiles && _activePage is not null) _activePage.Reload();
    }

    private void OnThemeChanged()
    {
        if (_appliedTheme != _c.Config.Theme) return; // config changed handler rebuilds pages
        ApplyThemeToShell();
        if (_activePage != null) _activePage.ApplyTheme();
    }

    private void ApplyThemeToShell()
    {
        var pal = Theme.Current;
        BackColor = pal.Bg;
        _content.BackColor = pal.Bg;
        _sidebar.BackColor = pal.Surface;
        for (var i = 0; i < _navButtons.Length; i++) _navButtons[i].BackColor = pal.Surface;
        for (var i = 0; i < 3; i++)
        {
            _winButtons[i].BackColor = pal.Bg;
            _winButtons[i].IconColor = pal.Muted;
            _winButtons[i].HoverBackground = i == 2 ? Color.FromArgb(0xC4, 0x2B, 0x1C) : pal.Hover;
            _winButtons[i].Invalidate();
        }
        _sidebar.Invalidate(true);
        foreach (var p in _pages.Values) p.ApplyTheme();
        Invalidate();
    }

    private void UpdateSidebar()
    {
        _sidebar.UpdateStatus();
        UpdateWindowButtons();
        Invalidate();
    }

    private void UpdateWindowButtons()
    {
        _winButtons[1].Icon = WindowState == FormWindowState.Maximized ? IconKind.Restore : IconKind.Maximize;
        _winButtons[1].Invalidate();
    }

    private void OnWindowButton(int index)
    {
        if (index == 0) WindowState = FormWindowState.Minimized;
        else if (index == 1) ToggleMaximize();
        else Hide();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        UpdateWindowButtons();
        LayoutShell();
    }

    // ------------------------------------------------------------------ layout

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutShell();
    }

    private void LayoutShell()
    {
        if (_sidebar == null || _content == null) return;
        var w = Math.Max(200, ClientSize.Width);
        var h = Math.Max(200, ClientSize.Height);
        _sidebar.SetBounds(0, 0, SidebarWidth, h);
        _content.SetBounds(SidebarWidth, TitleHeight, Math.Max(100, w - SidebarWidth), Math.Max(100, h - TitleHeight));
        var bx = w - 4;
        for (var i = 2; i >= 0; i--)
        {
            _winButtons[i].Location = new Point(bx - 40, 6);
            bx -= 40;
        }
        _sidebar.Invalidate();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Ui.KeyboardNav = false;
        base.OnMouseDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        Ui.KeyboardNav = true;
        base.OnKeyDown(e);
    }

    /// <summary>Ctrl+1 to Ctrl+5 switch pages. Ctrl+K opens the action palette on the Buttons page.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is >= (Keys.Control | Keys.D1) and <= (Keys.Control | Keys.D5))
        {
            var index = (int)(keyData & Keys.KeyCode) - (int)Keys.D1;
            Navigate((PageId)index);
            return true;
        }
        if (keyData == (Keys.Control | Keys.K) && _current == PageId.Buttons && _activePage is MappingPage mapping)
        {
            mapping.OpenPalette();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Screenshot hook: opens the action palette on the Buttons page without blocking.</summary>
    public ActionPaletteDialog? ShowPaletteForScreenshot(string query)
        => _activePage is MappingPage mapping ? mapping.OpenPalette(query, modal: false) : null;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var pal = Theme.Current;
        var g = e.Graphics;
        Ui.Prepare(g);
        var hint = L.T("nav.hint");
        if (string.IsNullOrWhiteSpace(hint)) return;
        var right = _winButtons[0].Left - 12;
        var size = Ui.Measure(hint, Ui.Caption);
        Ui.Text(g, hint, Ui.Caption, Theme.Alpha(pal.Muted, 190), new Rectangle(right - size.Width, 0, size.Width, TitleHeight), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    // ------------------------------------------------------------------ tray / close

    public void ShowFromTrayPublic() => ShowFromTray();

    private void ShowFromTray()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
        TopMost = true;
        TopMost = false;
        if (!_c.HookRunning && _c.Config.Enabled) _c.RetryHook();
        if (_activePage != null) _activePage.Reload();
    }

    private void ExitFromTray()
    {
        if (!ConfirmDialog.Ask(_c, L.T("tray.exitTitle"), L.T("tray.exitConfirm"), L.T("tray.exit"), L.T("common.cancel"), danger: false)) return;
        _reallyExit = true;
        _c.Dispose();
        Close();
    }

    private void OnFormClosingHandler(object? sender, FormClosingEventArgs e)
    {
        if (_reallyExit) return;
        if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.ApplicationExitCall || e.CloseReason == CloseReason.TaskManagerClosing)
        {
            _c.Dispose();
            return;
        }
        e.Cancel = true;
        Hide();
        if (!_hintShown)
        {
            _hintShown = true;
            _c.Notify(L.T("tray.hiddenRunning"));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Theme.Changed -= OnThemeChanged;
            _slideTimer.Dispose();
        }
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------------ Win32

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINTSTRUCT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINTSTRUCT ptReserved;
        public POINTSTRUCT ptMaxSize;
        public POINTSTRUCT ptMaxPosition;
        public POINTSTRUCT ptMinTrackSize;
        public POINTSTRUCT ptMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            var preference = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(Handle, 33, ref preference, sizeof(int));
        }
        catch { /* older Windows builds */ }
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x0084, WM_NCLBUTTONDBLCLK = 0x00A3, WM_HOTKEY = 0x0312, WM_GETMINMAXINFO = 0x0024;
        const int HTCLIENT = 1, HTCAPTION = 2, HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == AppController.HotkeyId)
        {
            _c.OnHotkeyPressed();
            return;
        }

        if (m.Msg == WM_GETMINMAXINFO)
        {
            base.WndProc(ref m);
            try
            {
                var monitor = MonitorFromWindow(Handle, 2);
                var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    var mmi = Marshal.PtrToStructure<MINMAXINFO>(m.LParam);
                    mmi.ptMaxPosition.X = info.rcWork.Left - info.rcMonitor.Left;
                    mmi.ptMaxPosition.Y = info.rcWork.Top - info.rcMonitor.Top;
                    mmi.ptMaxSize.X = info.rcWork.Right - info.rcWork.Left;
                    mmi.ptMaxSize.Y = info.rcWork.Bottom - info.rcWork.Top;
                    mmi.ptMaxTrackSize.X = info.rcWork.Right - info.rcWork.Left + 16;
                    mmi.ptMaxTrackSize.Y = info.rcWork.Bottom - info.rcWork.Top + 16;
                    Marshal.StructureToPtr(mmi, m.LParam, false);
                }
            }
            catch { }
            return;
        }

        if (m.Msg == WM_NCHITTEST)
        {
            base.WndProc(ref m);
            if ((int)m.Result == HTCLIENT)
            {
                var screen = new Point((short)(m.LParam.ToInt64() & 0xFFFF), (short)((m.LParam.ToInt64() >> 16) & 0xFFFF));
                var pt = PointToClient(screen);
                if (WindowState != FormWindowState.Maximized)
                {
                    var left = pt.X < ResizeEdge;
                    var right = pt.X >= ClientSize.Width - ResizeEdge;
                    var top = pt.Y < ResizeEdge;
                    var bottom = pt.Y >= ClientSize.Height - ResizeEdge;
                    if (left && top) { m.Result = HTTOPLEFT; return; }
                    if (right && top) { m.Result = HTTOPRIGHT; return; }
                    if (left && bottom) { m.Result = HTBOTTOMLEFT; return; }
                    if (right && bottom) { m.Result = HTBOTTOMRIGHT; return; }
                    if (left) { m.Result = HTLEFT; return; }
                    if (right) { m.Result = HTRIGHT; return; }
                    if (top) { m.Result = HTTOP; return; }
                    if (bottom) { m.Result = HTBOTTOM; return; }
                }
                // Title strip: right of the sidebar, top 44 px.
                if (pt.Y < TitleHeight && pt.X >= SidebarWidth)
                {
                    m.Result = HTCAPTION;
                    return;
                }
            }
            return;
        }

        if (m.Msg == WM_NCLBUTTONDBLCLK && m.WParam.ToInt32() == HTCAPTION)
        {
            ToggleMaximize();
            return;
        }

        base.WndProc(ref m);
    }

    /// <summary>Starts a window drag from a custom-painted area.</summary>
    public void BeginDrag()
    {
        ReleaseCapture();
        SendMessage(Handle, 0x00A1 /* WM_NCLBUTTONDOWN */, (IntPtr)2 /* HTCAPTION */, IntPtr.Zero);
    }
}

/// <summary>Sidebar: brand mark, compact navigation with key hints, and the live status block.</summary>
public sealed class SidebarPanel : Panel
{
    private readonly AppController _c;
    private readonly MMButton _pauseBtn;
    private readonly ToggleSwitch _enableSwitch;
    private NavButton[] _nav = Array.Empty<NavButton>();
    private Rectangle _statusRect;

    public SidebarPanel(AppController controller)
    {
        _c = controller;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Current.Surface;

        _pauseBtn = new MMButton { Kind = ButtonKind.Secondary, Size = new Size(112, 30), BackColor = Theme.Current.Surface };
        _pauseBtn.SetSmall(true);
        _pauseBtn.Click += (_, _) => _c.TogglePause();
        Controls.Add(_pauseBtn);

        _enableSwitch = new ToggleSwitch { Size = new Size(38, 22), BackColor = Theme.Current.Surface, AccessibleName = L.T("tray.enabled") };
        _enableSwitch.Click += (_, _) => _c.SetEnabled(_enableSwitch.Checked);
        Controls.Add(_enableSwitch);
    }

    public void AttachNav(NavButton[] nav) => _nav = nav;

    public void UpdateStatus()
    {
        var pal = Theme.Current;
        BackColor = pal.Surface;
        _pauseBtn.BackColor = pal.Surface;
        _enableSwitch.BackColor = pal.Surface;
        foreach (var n in _nav) n.BackColor = pal.Surface;

        var enabled = _c.Config.Enabled;
        var paused = _c.IsPaused;
        _enableSwitch.SetCheckedSilent(enabled);
        _pauseBtn.Text = L.T(paused || !enabled ? "tray.resume" : "tray.pause");
        _pauseBtn.Icon = paused || !enabled ? IconKind.Play : IconKind.Pause;
        _pauseBtn.Kind = paused || !enabled ? ButtonKind.Primary : ButtonKind.Secondary;
        _pauseBtn.ApplyTheme();
        LayoutChildren();
        Invalidate(true);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutChildren();
    }

    private void LayoutChildren()
    {
        for (var i = 0; i < _nav.Length; i++)
        {
            _nav[i].SetBounds(8, 84 + i * 36, Math.Max(120, Width - 16), 34);
        }
        const int statusH = 150;
        _statusRect = new Rectangle(0, Height - statusH, Width, statusH);
        _enableSwitch.Location = new Point(Width - 20 - _enableSwitch.Width, _statusRect.Y + 86);
        _pauseBtn.SetBounds(16, _statusRect.Bottom - 44, Math.Max(100, Width - 32), 30);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Surface);

        // right hairline
        using (var pen = new Pen(pal.Border, 1f)) g.DrawLine(pen, Width - 1, 0, Width - 1, Height);

        // brand: mark + name + tagline
        Brand.DrawMark(g, new RectangleF(16, 16, 28, 28));
        Ui.Text(g, L.T("app.name"), Ui.Font(13.5f, FontStyle.Bold), pal.Text, 52, 15, Width - 58, 18, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.T("app.tagline"), Ui.Caption, pal.Muted, 52, 33, Width - 58, 14);

        // status block: hairline on top, then plain rows
        using (var pen = new Pen(pal.Border, 1f)) g.DrawLine(pen, 0, _statusRect.Y, Width - 1, _statusRect.Y);

        var enabled = _c.Config.Enabled;
        var paused = _c.IsPaused;
        var dotColor = !enabled ? pal.Muted : paused ? pal.Warn : pal.Accent;
        var statusText = !enabled ? L.T("status.off") : paused ? L.T("status.paused") : L.T("status.active");

        var rowY = _statusRect.Y + 14;
        using (var dot = new SolidBrush(dotColor)) g.FillEllipse(dot, 18, rowY + 5, 8, 8);
        Ui.Text(g, statusText, Ui.SmallSemi, pal.Text, 32, rowY, 110, 18);

        var hotkey = _c.Config.MasterHotkey ?? "";
        if (!string.IsNullOrWhiteSpace(hotkey))
        {
            Ui.DrawKeyCapsRight(g, hotkey, Width - 16, rowY - 1, pal.Muted);
        }

        var profile = _c.EffectiveProfile;
        var source = _c.Source;
        var line = profile == null ? L.T("profiles.source.disabled") : L.T("status.profile") + ": " + profile.Name + (source == Core.AppMatching.ProfileSource.AutoApp ? " (auto)" : "");
        Ui.Text(g, line, Ui.Small, pal.Muted, new Rectangle(16, rowY + 24, Width - 32, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // enabled row
        Ui.Text(g, L.T("tray.enabled"), Ui.Small, pal.Muted, new Rectangle(16, _statusRect.Y + 88, _enableSwitch.Left - 24, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}
