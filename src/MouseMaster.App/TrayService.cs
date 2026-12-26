using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Tray icon with a right-click menu: pause, enable, profile switch, exit.</summary>
public sealed class TrayService : IDisposable
{
    private readonly AppController _controller;
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu;

    public TrayService(AppController controller, Icon icon)
    {
        _controller = controller;
        _menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Font = Ui.Small,
            Padding = new Padding(4, 4, 4, 4),
            ImageScalingSize = new Size(16, 16),
        };
        _menu.Opening += (_, _) => { BuildMenu(); ApplyMenuTheme(); };

        _icon = new NotifyIcon
        {
            Icon = icon,
            Visible = true,
            ContextMenuStrip = _menu,
            Text = L.T("app.name"),
        };
        _icon.DoubleClick += (_, _) => _controller.RequestShow();
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) _controller.RequestShow(); };
    }

    private void ApplyMenuTheme()
    {
        var pal = Theme.Current;
        _menu.BackColor = pal.Surface;
        _menu.ForeColor = pal.Text;
        _menu.Renderer = new TrayRenderer(new TrayColorTable(pal));
        foreach (ToolStripItem item in _menu.Items) ApplyItemTheme(item, pal);
    }

    private static void ApplyItemTheme(ToolStripItem item, Palette pal)
    {
        item.BackColor = pal.Surface;
        item.ForeColor = pal.Text;
        if (item is ToolStripMenuItem mi && mi.HasDropDownItems)
        {
            mi.DropDown.BackColor = pal.Surface;
            mi.DropDown.ForeColor = pal.Text;
            mi.DropDown.Font = Ui.Small;
            mi.DropDown.Padding = new Padding(4, 4, 4, 4);
            mi.DropDown.Renderer = new TrayRenderer(new TrayColorTable(pal));
            foreach (ToolStripItem sub in mi.DropDownItems) ApplyItemTheme(sub, pal);
        }
    }

    private ToolStripMenuItem Item(string text, Action onClick, bool checkable = false, bool @checked = false, bool bold = false)
    {
        var item = new ToolStripMenuItem(text)
        {
            Checked = checkable && @checked,
            Font = bold ? Ui.SmallSemi : Ui.Small,
            ForeColor = Theme.Current.Text,
        };
        if (checkable) item.CheckOnClick = false;
        item.Click += (_, _) => onClick();
        return item;
    }

    private void BuildMenu()
    {
        _menu.Items.Clear();
        var c = _controller;

        _menu.Items.Add(Item(L.T("tray.open"), () => c.RequestShow(), bold: true));
        _menu.Items.Add(new ToolStripSeparator());

        // Enable / disable master switch.
        _menu.Items.Add(Item(L.T("tray.enabled"), () => c.SetEnabled(!c.Config.Enabled), checkable: true, @checked: c.Config.Enabled));

        // Pause / resume.
        var paused = c.IsPaused || !c.Config.Enabled;
        _menu.Items.Add(Item(L.T(paused ? "tray.resume" : "tray.pause"), () => c.TogglePause()));
        _menu.Items.Add(new ToolStripSeparator());

        // Profiles submenu.
        var profilesMenu = new ToolStripMenuItem(L.T("tray.profiles")) { ForeColor = Theme.Current.Text };
        var effective = c.EffectiveProfile;
        if (c.Config.AutoMode)
        {
            var fg = c.ForegroundProcess;
            var linked = MouseMaster.Core.AppMatching.ProfileResolver.FindLinked(c.Config.Profiles, fg);
            var autoText = linked != null ? L.F("profiles.source.auto", MouseMaster.Core.AppMatching.AppMatcher.Clean(fg)) : L.T("tray.auto");
            profilesMenu.DropDownItems.Add(new ToolStripMenuItem(autoText) { Enabled = false });
            profilesMenu.DropDownItems.Add(new ToolStripSeparator());
        }
        foreach (var profile in c.Config.Profiles)
        {
            var id = profile.Id;
            var inUse = effective != null && effective.Id == profile.Id;
            var label = profile.Name + (profile.Apps.Count > 0 ? "  [" + string.Join(", ", profile.Apps) + "]" : "");
            var item = new ToolStripMenuItem(label) { Checked = inUse };
            item.Click += (_, _) => c.SelectProfileManually(id);
            profilesMenu.DropDownItems.Add(item);
        }
        _menu.Items.Add(profilesMenu);

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Item(L.T("tray.exit"), () => c.RequestExit()));
    }

    public void UpdateText()
    {
        var c = _controller;
        var status = !c.Config.Enabled ? L.T("status.off") : c.IsPaused ? L.T("status.paused") : L.T("status.active");
        var name = c.EffectiveProfile?.Name ?? "";
        var text = $"{L.T("app.name")} - {status}" + (name.Length > 0 && c.Config.Enabled ? $" - {name}" : "");
        if (text.Length > 62) text = text[..62];
        try { _icon.Text = text; } catch { /* ignore */ }
    }

    public void ShowBalloon(string text)
    {
        try
        {
            _icon.BalloonTipTitle = L.T("app.name");
            _icon.BalloonTipText = text;
            _icon.ShowBalloonTip(2200);
        }
        catch { /* ignore */ }
    }

    public void Dispose()
    {
        try { _icon.Visible = false; _icon.Dispose(); } catch { }
        try { _menu.Dispose(); } catch { }
    }

    /// <summary>Flat menu renderer: surface background, hairline separators, Surface2 hover row.</summary>
    private sealed class TrayRenderer : ToolStripProfessionalRenderer
    {
        public TrayRenderer(TrayColorTable table) : base(table) { RoundedEdges = false; }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var pal = Theme.Current;
            var rect = new RectangleF(3, 0, e.Item.Width - 6, e.Item.Height);
            if (e.Item.Selected && e.Item.Enabled)
            {
                Ui.Prepare(e.Graphics);
                Ui.FillRound(e.Graphics, pal.Surface2, rect, 4);
            }
            else if (e.Item.Pressed)
            {
                Ui.Prepare(e.Graphics);
                Ui.FillRound(e.Graphics, pal.Hover, rect, 4);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var y = e.Item.Height / 2;
            using var pen = new Pen(Theme.Current.Border, 1f);
            e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
        }
    }

    private sealed class TrayColorTable : ProfessionalColorTable
    {
        private readonly Palette _p;
        public TrayColorTable(Palette p) { _p = p; UseSystemColors = false; }
        public override Color MenuItemSelected => _p.Surface2;
        public override Color MenuItemSelectedGradientBegin => _p.Surface2;
        public override Color MenuItemSelectedGradientEnd => _p.Surface2;
        public override Color MenuItemBorder => _p.Surface2;
        public override Color MenuBorder => _p.Border;
        public override Color MenuItemPressedGradientBegin => _p.Hover;
        public override Color MenuItemPressedGradientEnd => _p.Hover;
        public override Color ToolStripDropDownBackground => _p.Surface;
        public override Color ImageMarginGradientBegin => _p.Surface;
        public override Color ImageMarginGradientMiddle => _p.Surface;
        public override Color ImageMarginGradientEnd => _p.Surface;
        public override Color SeparatorDark => _p.Border;
        public override Color SeparatorLight => _p.Border;
        public override Color CheckBackground => _p.PrimarySoft;
        public override Color CheckSelectedBackground => _p.PrimarySoft;
        public override Color CheckPressedBackground => _p.PrimarySoft;
        public override Color ToolStripBorder => _p.Border;
    }
}
