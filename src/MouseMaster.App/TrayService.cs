using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Localization;

namespace MouseMaster.App;

/// <summary>Tray icon with a right-click menu: open, enable, pause, profile switch, exit.</summary>
public sealed class TrayService : IDisposable
{
    private readonly AppController _controller;
    private readonly System.Windows.Forms.NotifyIcon _icon;
    private readonly System.Windows.Forms.ContextMenuStrip _menu;

    public TrayService(AppController controller, System.Drawing.Icon icon)
    {
        _controller = controller;
        _menu = new System.Windows.Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Font = new System.Drawing.Font("Segoe UI Variable Text", 9f),
            Padding = new System.Windows.Forms.Padding(4),
            ImageScalingSize = new System.Drawing.Size(16, 16),
        };
        _menu.Opening += (_, _) => BuildMenu();

        _icon = new System.Windows.Forms.NotifyIcon
        {
            Icon = icon,
            Visible = true,
            ContextMenuStrip = _menu,
            Text = L.T("app.name"),
        };
        _icon.DoubleClick += (_, _) => _controller.RequestShow();
        _icon.MouseClick += (_, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) _controller.RequestShow(); };
    }

    private System.Windows.Forms.ToolStripMenuItem Item(string text, Action onClick, bool checkable = false, bool @checked = false, bool bold = false)
    {
        var item = new System.Windows.Forms.ToolStripMenuItem(text)
        {
            Checked = checkable && @checked,
            Font = bold ? new System.Drawing.Font("Segoe UI Variable Text", 9f, System.Drawing.FontStyle.Bold) : new System.Drawing.Font("Segoe UI Variable Text", 9f),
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
        _menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        _menu.Items.Add(Item(L.T("tray.enabled"), () => c.SetEnabled(!c.Config.Enabled), checkable: true, @checked: c.Config.Enabled));

        var paused = c.IsPaused;
        var pauseItem = Item(L.T(paused ? "tray.resume" : "tray.pause"), () => c.TogglePause());
        pauseItem.Enabled = c.Config.Enabled;
        _menu.Items.Add(pauseItem);
        _menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        var profilesMenu = new System.Windows.Forms.ToolStripMenuItem(L.T("tray.profiles"));
        var effective = c.EffectiveProfile;
        if (c.Config.AutoMode)
        {
            var fg = c.ForegroundProcess;
            var linked = ProfileResolver.FindLinked(c.Config.Profiles, fg);
            var autoText = linked != null ? L.F("profiles.source.auto", AppMatcher.Clean(fg)) : L.T("tray.auto");
            profilesMenu.DropDownItems.Add(new System.Windows.Forms.ToolStripMenuItem(autoText) { Enabled = false });
            profilesMenu.DropDownItems.Add(new System.Windows.Forms.ToolStripSeparator());
        }
        foreach (var profile in c.Config.Profiles)
        {
            var id = profile.Id;
            var inUse = effective != null && effective.Id == profile.Id;
            var label = profile.Name + (profile.Apps.Count > 0 ? "  [" + string.Join(", ", profile.Apps) + "]" : "");
            var item = new System.Windows.Forms.ToolStripMenuItem(label) { Checked = inUse };
            item.Click += (_, _) => c.SelectProfileManually(id);
            profilesMenu.DropDownItems.Add(item);
        }
        _menu.Items.Add(profilesMenu);

        _menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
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
}
