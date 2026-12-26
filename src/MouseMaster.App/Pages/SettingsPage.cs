using System.Diagnostics;
using MouseMaster.Core.Localization;

namespace MouseMaster.App.Pages;

/// <summary>Settings page: appearance, startup, hotkey and data. Flat Bench panels, compact rows.</summary>
public sealed class SettingsPage : PageBase
{
    private const int X = Space.PageX;
    private const int Y1 = 100, H1 = 152;
    private const int Y2 = Y1 + H1 + 16, H2 = 268;
    private const int Y3 = Y2 + H2 + 16, H3 = 106;
    private const int RowH = 52;

    private readonly SegmentedControl _themeSeg, _langSeg;
    private readonly ToggleSwitch _startSwitch, _notifySwitch, _repeatSwitch;
    private readonly MMButton _hotkeyChange, _hotkeyClear, _openFolder, _reset;
    private readonly List<Control> _refs = new();
    private bool _loading;

    public SettingsPage(AppController controller) : base(controller)
    {
        AutoScroll = false;

        _themeSeg = new SegmentedControl { Options = new[] { L.T("theme.system"), L.T("theme.dark"), L.T("theme.light") }, BackColor = Theme.Current.Surface, AccessibleName = L.T("settings.theme") };
        _themeSeg.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            var theme = _themeSeg.SelectedIndex switch { 1 => "dark", 2 => "light", _ => "system" };
            Controller.SetTheme(theme);
        };
        Controls.Add(_themeSeg);

        _langSeg = new SegmentedControl { Options = new[] { L.T("settings.lang.en"), L.T("settings.lang.de") }, BackColor = Theme.Current.Surface, AccessibleName = L.T("settings.language") };
        _langSeg.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            Controller.SetLanguage(_langSeg.SelectedIndex == 1 ? "de" : "en");
        };
        Controls.Add(_langSeg);

        _startSwitch = new ToggleSwitch { BackColor = Theme.Current.Surface, AccessibleName = L.T("settings.startWithWindows") };
        _notifySwitch = new ToggleSwitch { BackColor = Theme.Current.Surface, AccessibleName = L.T("settings.notifications") };
        _repeatSwitch = new ToggleSwitch { BackColor = Theme.Current.Surface, AccessibleName = L.T("settings.repeat") };
        AddSwitch(_startSwitch, () => Controller.SetStartWithWindows(_startSwitch.Checked));
        AddSwitch(_notifySwitch, () => Controller.SetNotifications(_notifySwitch.Checked));
        AddSwitch(_repeatSwitch, () => Controller.SetRepeatWhileHeld(_repeatSwitch.Checked));

        _hotkeyChange = AddButton(L.T("settings.change"), ButtonKind.Secondary, IconKind.Edit, () => ChangeHotkey());
        _hotkeyClear = AddButton(L.T("settings.clear"), ButtonKind.Ghost, IconKind.None, () => ClearHotkey());
        _openFolder = AddButton(L.T("settings.openFolder"), ButtonKind.Secondary, IconKind.Folder, OpenFolder);
        _reset = AddButton(L.T("settings.reset"), ButtonKind.Danger, IconKind.Refresh, ResetAll);

        Reload();
    }

    private void AddSwitch(ToggleSwitch sw, Action onChanged)
    {
        sw.CheckedChanged += (_, _) => { if (!_loading) onChanged(); };
        Controls.Add(sw);
        _refs.Add(sw);
    }

    private MMButton AddButton(string text, ButtonKind kind, IconKind icon, Action onClick)
    {
        var b = new MMButton { Text = text, Kind = kind, Icon = icon, BackColor = Theme.Current.Surface };
        b.SetSmall(true);
        b.Click += (_, _) => { if (!_loading) onClick(); };
        Controls.Add(b);
        _refs.Add(b);
        return b;
    }

    private int W => ContentW;

    public override void Reload()
    {
        if (IsDisposed) return;
        _loading = true;
        var c = Controller.Config;
        _themeSeg.SetSelectedSilent(c.Theme switch { "dark" => 1, "light" => 2, _ => 0 });
        _langSeg.SetSelectedSilent(L.Language == "de" ? 1 : 0);
        _startSwitch.SetCheckedSilent(c.StartWithWindows);
        _notifySwitch.SetCheckedSilent(c.ShowNotifications);
        _repeatSwitch.SetCheckedSilent(c.RepeatWhileHeld);
        _loading = false;
        LayoutControls();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutControls();
    }

    private void LayoutControls()
    {
        if (_themeSeg == null) return;
        // Appearance panel: label, then two 52 px rows.
        _themeSeg.SetBounds(X + W - 20 - 284, Y1 + 40 + (RowH - 32) / 2, 284, 32);
        _langSeg.SetBounds(X + W - 20 - 180, Y1 + 92 + (RowH - 32) / 2, 180, 32);

        // Behaviour panel: label, then three toggle rows and the hotkey row.
        var r = Y2 + 40;
        var swX = X + W - 20 - 38;
        _startSwitch.Location = new Point(swX, r + (RowH - 22) / 2);
        _notifySwitch.Location = new Point(swX, r + RowH + (RowH - 22) / 2);
        _repeatSwitch.Location = new Point(swX, r + RowH * 2 + (RowH - 22) / 2);

        var hotkeyRow = r + RowH * 3;
        _hotkeyChange.SetBounds(X + W - 20 - 86, hotkeyRow + (60 - 30) / 2, 86, 30);
        _hotkeyClear.SetBounds(_hotkeyChange.Left - 8 - 66, hotkeyRow + (60 - 30) / 2, 66, 30);

        // Data panel.
        _reset.SetBounds(X + W - 20 - 156, Y3 + 44, 156, 30);
        _openFolder.SetBounds(_reset.Left - 8 - 118, Y3 + 44, 118, 30);
    }

    public override void ApplyTheme()
    {
        base.ApplyTheme();
        foreach (var c in _refs) { c.BackColor = Theme.Current.Surface; c.Invalidate(); }
        _themeSeg.BackColor = Theme.Current.Surface;
        _langSeg.BackColor = Theme.Current.Surface;
        _themeSeg.Invalidate();
        _langSeg.Invalidate();
        Invalidate(true);
    }

    // ------------------------------------------------------------------ actions

    private void ChangeHotkey()
    {
        using var dlg = new ComboCaptureDialog(Controller, L.T("settings.hotkey"), L.T("capture.hotkeyHint"), allowClear: true);
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        if (!Controller.TrySetHotkey(dlg.Result, out var error))
        {
            ConfirmDialog.Info(Controller, L.T("settings.hotkey"), error ?? L.T("settings.hotkeyFailed"));
        }
        Reload();
    }

    private void ClearHotkey()
    {
        if (!Controller.TrySetHotkey("", out var error)) ConfirmDialog.Info(Controller, L.T("settings.hotkey"), error ?? L.T("settings.hotkeyFailed"));
        Reload();
    }

    private void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(Controller.DataDirectory);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Controller.DataDirectory + "\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ConfirmDialog.Info(Controller, L.T("settings.dataFolder"), ex.Message);
        }
    }

    private void ResetAll()
    {
        if (!ConfirmDialog.Ask(Controller, L.T("settings.resetTitle"), L.T("settings.resetConfirm"), L.T("settings.reset"), L.T("common.cancel"), danger: true)) return;
        Controller.ResetAll();
        ConfirmDialog.Info(Controller, L.T("settings.resetTitle"), L.T("settings.resetDone"));
    }

    // ------------------------------------------------------------------ paint

    private void DrawPanel(Graphics g, Palette pal, int y, int h)
    {
        var rect = new RectangleF(X + 0.5f, y + 0.5f, W - 1f, h - 1f);
        Ui.FillRound(g, pal.Surface, rect, Space.RadiusPanel);
        Ui.StrokeRound(g, pal.Border, 1f, rect, Space.RadiusPanel);
    }

    private void DrawDivider(Graphics g, Palette pal, int y)
    {
        using var pen = new Pen(pal.Border, 1f);
        g.DrawLine(pen, X + 20, y, X + W - 20, y);
    }

    private void DrawSectionLabel(Graphics g, Palette pal, int y, string text)
    {
        Ui.Text(g, text, Ui.SmallSemi, pal.Text, X + 20, y + 12, W - 40, 18);
    }

    private void DrawRowText(Graphics g, Palette pal, int x, int y, int w, int rowH, string title, string subtitle)
    {
        Ui.Text(g, title, Ui.Small, pal.Text, x, y + 8, w, 18);
        Ui.Text(g, subtitle, Ui.Caption, pal.Muted, new Rectangle(x, y + 27, w, 16), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);
        PaintHeader(g, L.T("settings.title"), L.T("settings.subtitle"));

        // Appearance
        DrawPanel(g, pal, Y1, H1);
        DrawSectionLabel(g, pal, Y1, L.T("settings.appearance"));
        var r1 = Y1 + 40;
        Ui.Text(g, L.T("settings.theme"), Ui.Small, pal.Text, X + 20, r1, W - 280, RowH, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        DrawDivider(g, pal, r1 + RowH);
        Ui.Text(g, L.T("settings.language"), Ui.Small, pal.Text, X + 20, r1 + RowH, W - 230, RowH, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // Behaviour
        DrawPanel(g, pal, Y2, H2);
        DrawSectionLabel(g, pal, Y2, L.T("settings.behavior"));
        var r = Y2 + 40;
        var textW = W - 40 - 70;
        DrawRowText(g, pal, X + 20, r, textW, RowH, L.T("settings.startWithWindows"), L.T("settings.startWithWindowsHint"));
        DrawDivider(g, pal, r + RowH);
        DrawRowText(g, pal, X + 20, r + RowH, textW, RowH, L.T("settings.notifications"), L.T("settings.notificationsHint"));
        DrawDivider(g, pal, r + RowH * 2);
        DrawRowText(g, pal, X + 20, r + RowH * 2, textW, RowH, L.T("settings.repeat"), L.T("settings.repeatHint"));
        DrawDivider(g, pal, r + RowH * 3);
        var hotkeyRow = r + RowH * 3;
        DrawRowText(g, pal, X + 20, hotkeyRow + 6, W - 40 - 300, 60, L.T("settings.hotkey"), L.T("settings.hotkeyHint"));
        var hotkey = Controller.Config.MasterHotkey ?? "";
        var keyRight = _hotkeyClear.Left - 12;
        if (string.IsNullOrWhiteSpace(hotkey))
        {
            Ui.Text(g, L.T("settings.hotkeyOff"), Ui.Small, pal.Muted, new Rectangle(keyRight - 120, hotkeyRow + 14, 120, 30), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
        else
        {
            Ui.DrawKeyCapsRight(g, hotkey, keyRight, hotkeyRow + 20, pal.Text);
        }

        // Data
        DrawPanel(g, pal, Y3, H3);
        DrawSectionLabel(g, pal, Y3, L.T("settings.data"));
        var path = Path.Combine(Controller.DataDirectory, "config.json");
        Ui.Text(g, path, Ui.Mono, pal.Muted, new Rectangle(X + 20, Y3 + 40, W - 40 - 300, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.PathEllipsis);
        Ui.Text(g, L.T("settings.aboutStorage"), Ui.Caption, pal.Muted, new Rectangle(X + 20, Y3 + 76, W - 40 - 300, 16), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }
}
