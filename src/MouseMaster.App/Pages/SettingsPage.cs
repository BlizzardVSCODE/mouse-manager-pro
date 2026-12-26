using System.Diagnostics;
using MouseMaster.Core.Localization;

namespace MouseMaster.App.Pages;

/// <summary>Settings page: appearance, startup, hotkey and data.</summary>
public sealed class SettingsPage : PageBase
{
    private const int X = 40;
    private const int CardAY = 116, CardAH = 182;
    private const int CardBY = 312, CardBH = 232;
    private const int CardCY = 558, CardCH = 96;

    private readonly SegmentedControl _themeSeg, _langSeg;
    private readonly ToggleSwitch _startSwitch, _notifySwitch, _repeatSwitch;
    private readonly MMButton _hotkeyChange, _hotkeyClear, _openFolder, _reset;
    private readonly List<Control> _refs = new();
    private bool _loading;

    public SettingsPage(AppController controller) : base(controller)
    {
        AutoScroll = false;

        _themeSeg = new SegmentedControl { Options = new[] { L.T("theme.system"), L.T("theme.dark"), L.T("theme.light") }, BackColor = Theme.Current.Bg };
        _themeSeg.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            var theme = _themeSeg.SelectedIndex switch { 1 => "dark", 2 => "light", _ => "system" };
            Controller.SetTheme(theme);
        };
        Controls.Add(_themeSeg);

        _langSeg = new SegmentedControl { Options = new[] { L.T("settings.lang.en"), L.T("settings.lang.de") }, BackColor = Theme.Current.Bg };
        _langSeg.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            Controller.SetLanguage(_langSeg.SelectedIndex == 1 ? "de" : "en");
        };
        Controls.Add(_langSeg);

        _startSwitch = new ToggleSwitch { BackColor = Theme.Current.Bg };
        _notifySwitch = new ToggleSwitch { BackColor = Theme.Current.Bg };
        _repeatSwitch = new ToggleSwitch { BackColor = Theme.Current.Bg };
        AddSwitch(_startSwitch, () => Controller.SetStartWithWindows(_startSwitch.Checked));
        AddSwitch(_notifySwitch, () => Controller.SetNotifications(_notifySwitch.Checked));
        AddSwitch(_repeatSwitch, () => Controller.SetRepeatWhileHeld(_repeatSwitch.Checked));

        _hotkeyChange = AddButton(L.T("settings.change"), ButtonKind.Secondary, IconKind.Edit, () => ChangeHotkey());
        _hotkeyClear = AddButton(L.T("settings.clear"), ButtonKind.Ghost, IconKind.None, () => ClearHotkey());
        _openFolder = AddButton(L.T("settings.openFolder"), ButtonKind.Secondary, IconKind.None, OpenFolder);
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
        var b = new MMButton { Text = text, Kind = kind, Icon = icon, BackColor = Theme.Current.Bg };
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
        _themeSeg.SetBounds(X + 22, CardAY + 40, Math.Min(W - 44, 460), 38);
        _langSeg.SetBounds(X + 22, CardAY + 116, Math.Min(W - 44, 360), 38);

        var swX = X + W - 22 - 46;
        _startSwitch.Location = new Point(swX, CardBY + 40);
        _notifySwitch.Location = new Point(swX, CardBY + 88);
        _repeatSwitch.Location = new Point(swX, CardBY + 136);

        var by = CardBY + 184;
        _hotkeyChange.SetBounds(X + W - 22 - 92, by, 92, 32);
        _hotkeyClear.SetBounds(X + W - 22 - 92 - 6 - 78, by, 78, 32);

        _openFolder.SetBounds(X + W - 22 - 122, CardCY + 32, 122, 32);
        _reset.SetBounds(X + W - 22 - 122 - 6 - 152, CardCY + 32, 152, 32);
    }

    public override void ApplyTheme()
    {
        base.ApplyTheme();
        foreach (var c in _refs) { c.BackColor = Theme.Current.Bg; c.Invalidate(); }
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

    private void DrawCard(Graphics g, Palette pal, int y, int h)
    {
        var rect = new RectangleF(X, y, W, h);
        Ui.FillRound(g, pal.Surface, rect, 18);
        Ui.StrokeRound(g, pal.Border, 1f, rect, 18);
    }

    private void DrawDivider(Graphics g, Palette pal, int y)
    {
        using var pen = new Pen(pal.Border, 1f);
        g.DrawLine(pen, X + 22, y, X + W - 22, y);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);
        PaintHeader(g, L.T("settings.title"), L.T("settings.subtitle"));

        // Appearance card
        DrawCard(g, pal, CardAY, CardAH);
        Ui.Text(g, L.T("settings.appearance").ToUpperInvariant(), Ui.CaptionSemi, pal.Primary, X + 22, CardAY + 16, 240, 16);
        Ui.Text(g, L.T("settings.theme"), Ui.SmallSemi, pal.Text, X + 22, CardAY + 38, 200, 18);
        // (theme segmented control is placed over the card at the same y)
        Ui.Text(g, L.T("settings.language"), Ui.SmallSemi, pal.Text, X + 22, CardAY + 114, 200, 18);

        // Behavior card
        DrawCard(g, pal, CardBY, CardBH);
        Ui.Text(g, L.T("settings.behavior").ToUpperInvariant(), Ui.CaptionSemi, pal.Primary, X + 22, CardBY + 12, 240, 16);
        DrawRowText(g, pal, X + 22, CardBY + 38, W - 44 - 70, L.T("settings.startWithWindows"), L.T("settings.startWithWindowsHint"));
        DrawDivider(g, pal, CardBY + 78);
        DrawRowText(g, pal, X + 22, CardBY + 86, W - 44 - 70, L.T("settings.notifications"), L.T("settings.notificationsHint"));
        DrawDivider(g, pal, CardBY + 126);
        DrawRowText(g, pal, X + 22, CardBY + 134, W - 44 - 70, L.T("settings.repeat"), L.T("settings.repeatHint"));
        DrawDivider(g, pal, CardBY + 174);
        DrawRowText(g, pal, X + 22, CardBY + 182, W - 44 - 360, L.T("settings.hotkey"), L.T("settings.hotkeyHint"));
        var hotkey = string.IsNullOrWhiteSpace(Controller.Config.MasterHotkey) ? L.T("settings.hotkeyOff") : Controller.Config.MasterHotkey;
        Ui.Text(g, hotkey, Ui.MonoSemi, string.IsNullOrWhiteSpace(Controller.Config.MasterHotkey) ? pal.Muted : pal.Text, new Rectangle(X + W - 22 - 350, CardBY + 186, 148, 30), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // Data card
        DrawCard(g, pal, CardCY, CardCH);
        Ui.Text(g, L.T("settings.data").ToUpperInvariant(), Ui.CaptionSemi, pal.Primary, X + 22, CardCY + 14, 240, 16);
        var path = Path.Combine(Controller.DataDirectory, "config.json");
        Ui.Text(g, path, Ui.Font(11.5f, FontStyle.Regular, mono: true), pal.Muted, new Rectangle(X + 22, CardCY + 38, W - 44 - 420, 40), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.PathEllipsis);
        Ui.Text(g, L.T("settings.aboutStorage"), Ui.Caption, pal.Muted, new Rectangle(X + 22, CardCY + 62, W - 44 - 440, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    private void DrawRowText(Graphics g, Palette pal, int x, int y, int w, string title, string subtitle)
    {
        Ui.Text(g, title, Ui.SmallSemi, pal.Text, x, y, w, 20);
        Ui.Text(g, subtitle, Ui.Caption, pal.Muted, new Rectangle(x, y + 20, w, 18), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }
}
