using System.Diagnostics;
using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App.Pages;

/// <summary>Profiles page: compact profile list, detail panel, app links, import and export.</summary>
public sealed class ProfilesPage : PageBase
{
    private const int ListX = Space.PageX;
    private const int ListW = 340;
    private const int RowH = 56;
    private const int BodyTop = Space.PageTop + 72;
    private const int DetailGap = 16;
    private const int PanelPad = 20;
    private const int AppRowH = 34;
    private const int AppRowGap = 4;

    private readonly MMButton _newBtn, _renameBtn, _dupBtn, _deleteBtn, _importBtn, _exportAllBtn;
    private readonly MMButton _setDefaultBtn, _linkAppBtn, _exportOneBtn;
    private readonly ToggleSwitch _autoSwitch;
    private readonly List<MMButton> _allButtons = new();

    private string _selectedId = "";
    private int _hoverIndex = -1;
    private int _hoverApp = -1;
    private int _hoverClearOverride = -1;
    private bool _loading;
    private string? _banner;

    public ProfilesPage(AppController controller) : base(controller)
    {
        AutoScroll = false;
        _newBtn = AddButton(L.T("profiles.add"), ButtonKind.Primary, IconKind.None, () => AddProfile());
        _renameBtn = AddButton(L.T("profiles.rename"), ButtonKind.Secondary, IconKind.None, () => RenameProfile());
        _dupBtn = AddButton(L.T("profiles.duplicate"), ButtonKind.Secondary, IconKind.None, () => DuplicateProfile());
        _deleteBtn = AddButton(L.T("profiles.delete"), ButtonKind.Danger, IconKind.None, () => DeleteProfile());
        _importBtn = AddButton(L.T("profiles.import"), ButtonKind.Secondary, IconKind.None, () => ImportProfiles());
        _exportAllBtn = AddButton(L.T("profiles.exportAll"), ButtonKind.Secondary, IconKind.None, () => ExportAll());
        foreach (var b in new[] { _newBtn, _renameBtn, _dupBtn, _deleteBtn, _importBtn, _exportAllBtn }) { b.SetSmall(true); Controls.Add(b); }

        _setDefaultBtn = AddButton(L.T("profiles.setDefault"), ButtonKind.Secondary, IconKind.Check, () => SetDefault());
        _linkAppBtn = AddButton(L.T("profiles.addApp"), ButtonKind.Secondary, IconKind.Plus, () => LinkApp());
        _exportOneBtn = AddButton(L.T("profiles.exportOne"), ButtonKind.Secondary, IconKind.Download, () => ExportOne());
        foreach (var b in new[] { _setDefaultBtn, _linkAppBtn, _exportOneBtn }) { b.SetSmall(true); Controls.Add(b); }

        _autoSwitch = new ToggleSwitch { BackColor = Theme.Current.Bg, AccessibleName = L.T("profiles.autoMode") };
        _autoSwitch.CheckedChanged += (_, _) => { if (!_loading) Controller.SetAutoMode(_autoSwitch.Checked); };
        Controls.Add(_autoSwitch);

        Controller.ConfigChanged += OnExternalChange;
        Controller.StatusChanged += OnExternalChange;
        Reload();
    }

    private MMButton AddButton(string text, ButtonKind kind, IconKind icon, Action onClick)
    {
        var b = new MMButton { Text = text, Kind = kind, Icon = icon, BackColor = Theme.Current.Bg };
        b.Click += (_, _) => { if (!_loading) onClick(); };
        _allButtons.Add(b);
        return b;
    }

    private void OnExternalChange()
    {
        if (IsDisposed) return;
        var effectiveId = Controller.EffectiveProfile?.Id;
        if (string.IsNullOrEmpty(_selectedId) || Controller.Config.FindProfile(_selectedId) == null)
            _selectedId = effectiveId ?? (Controller.Config.Profiles.Count > 0 ? Controller.Config.Profiles[0].Id : "");
        Reload();
    }

    private Profile? Selected => Controller.Config.FindProfile(_selectedId);

    public override void Reload()
    {
        if (IsDisposed) return;
        _loading = true;
        var profiles = Controller.Config.Profiles;
        if (string.IsNullOrEmpty(_selectedId) || Controller.Config.FindProfile(_selectedId) == null)
            _selectedId = Controller.EffectiveProfile?.Id ?? (profiles.Count > 0 ? profiles[0].Id : "");
        _autoSwitch.SetCheckedSilent(Controller.Config.AutoMode);
        _loading = false;
        LayoutControls();
        Invalidate();
    }

    public override void ApplyTheme()
    {
        base.ApplyTheme();
        foreach (var b in _allButtons) b.BackColor = Theme.Current.Bg;
        _autoSwitch.BackColor = Theme.Current.Bg;
        foreach (var b in _allButtons) b.Invalidate();
        Invalidate(true);
    }

    // ------------------------------------------------------------------ actions

    private void AddProfile()
    {
        var suggested = string.Format(L.T("profiles.newName"), Controller.Config.Profiles.Count + 1);
        using var dlg = new TextInputDialog(Controller, L.T("dlg.newProfileTitle"), "", L.T("dlg.nameLabel"), suggested, "Work", v => string.IsNullOrWhiteSpace(v) ? L.T("dlg.nameEmpty") : v.Trim().Length > 60 ? L.T("dlg.nameTooLong") : null, L.T("common.add"));
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        var p = Controller.AddProfile(dlg.Result);
        _selectedId = p.Id;
        Reload();
    }

    private void RenameProfile()
    {
        var p = Selected;
        if (p == null) return;
        using var dlg = new TextInputDialog(Controller, L.T("profiles.renameTitle"), "", L.T("dlg.nameLabel"), p.Name, "Work", v => string.IsNullOrWhiteSpace(v) ? L.T("dlg.nameEmpty") : v.Trim().Length > 60 ? L.T("dlg.nameTooLong") : null);
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        Controller.RenameProfile(p.Id, dlg.Result);
        Reload();
    }

    private void DuplicateProfile()
    {
        var p = Selected;
        if (p == null) return;
        var copy = Controller.DuplicateProfile(p.Id);
        if (copy != null) _selectedId = copy.Id;
        Reload();
    }

    private void DeleteProfile()
    {
        var p = Selected;
        if (p == null) return;
        if (Controller.Config.Profiles.Count <= 1)
        {
            ConfirmDialog.Info(Controller, L.T("profiles.deleteTitle"), L.T("profiles.keepOne"));
            return;
        }
        if (!ConfirmDialog.Ask(Controller, L.T("profiles.deleteTitle"), L.F("profiles.deleteConfirm", p.Name), L.T("profiles.delete"), L.T("common.cancel"), danger: true)) return;
        var wasIndex = Controller.Config.Profiles.IndexOf(p);
        Controller.DeleteProfile(p.Id);
        var list = Controller.Config.Profiles;
        _selectedId = list[Math.Clamp(wasIndex, 0, list.Count - 1)].Id;
        Reload();
    }

    private void SetDefault()
    {
        var p = Selected;
        if (p == null) return;
        Controller.SetDefaultProfile(p.Id);
        Reload();
    }

    private void LinkApp()
    {
        var p = Selected;
        if (p == null) return;
        using var dlg = new LinkAppDialog(Controller, p.Id, p.Name);
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        var (result, movedFrom) = Controller.LinkApp(p.Id, dlg.Result);
        if (result == AppController.LinkResult.Moved && movedFrom != null)
            ConfirmDialog.Info(Controller, L.T("profiles.linkedApps"), L.F("profiles.appLinkedElsewhere", AppMatcher.Clean(dlg.Result), movedFrom));
        Reload();
    }

    private void UnlinkApp(string app)
    {
        var p = Selected;
        if (p == null) return;
        Controller.UnlinkApp(p.Id, app);
        Reload();
    }

    private void ImportProfiles()
    {
        using var dlg = new OpenFileDialog { Title = L.T("profiles.importTitle"), Filter = L.T("profiles.importFilter"), CheckFileExists = true };
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        try
        {
            var info = new FileInfo(dlg.FileName);
            if (info.Length > 5 * 1024 * 1024)
            {
                ConfirmDialog.Info(Controller, L.T("profiles.importTitle"), L.T("profiles.importFailed") + " (max 5 MB)");
                return;
            }
            var json = File.ReadAllText(dlg.FileName);
            var result = Controller.ImportProfiles(json);
            if (result.Success)
            {
                _selectedId = result.Added[0].Id;
                var extra = result.Warnings.Count > 0 ? "\n\n" + string.Join("\n", result.Warnings) : "";
                ConfirmDialog.Info(Controller, L.T("profiles.importTitle"), L.F("profiles.importDone", result.Added.Count) + extra);
            }
            else
            {
                var msg = L.T("profiles.importFailed") + (result.Warnings.Count > 0 ? "\n\n" + string.Join("\n", result.Warnings) : "");
                ConfirmDialog.Info(Controller, L.T("profiles.importTitle"), msg);
            }
            Reload();
        }
        catch (Exception ex)
        {
            ConfirmDialog.Info(Controller, L.T("profiles.importTitle"), L.T("profiles.importFailed") + "\n\n" + ex.Message);
        }
    }

    private void ExportAll()
    {
        using var dlg = new SaveFileDialog { Title = L.T("profiles.exportAll"), Filter = L.T("profiles.exportFilter"), FileName = "mousemaster-profiles.json" };
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        try
        {
            Controller.ExportProfiles(dlg.FileName);
            _banner = L.F("profiles.exportDone", Controller.Config.Profiles.Count, dlg.FileName);
            Invalidate();
        }
        catch (Exception ex)
        {
            ConfirmDialog.Info(Controller, L.T("profiles.exportAll"), ex.Message);
        }
    }

    private void ExportOne()
    {
        var p = Selected;
        if (p == null) return;
        using var dlg = new SaveFileDialog { Title = L.T("profiles.exportOne"), Filter = L.T("profiles.exportFilter"), FileName = SafeFileName(p.Name) + ".mousemaster.json" };
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        try
        {
            Controller.ExportProfiles(dlg.FileName, p.Id);
            _banner = L.F("profiles.exportOneDone", p.Name, dlg.FileName);
            Invalidate();
        }
        catch (Exception ex)
        {
            ConfirmDialog.Info(Controller, L.T("profiles.exportOne"), ex.Message);
        }
    }

    private static string SafeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name.Trim();
    }

    // ------------------------------------------------------------------ layout

    private const int FooterH = 56;
    private const int ColMax = 760;

    private int DetailX => ListX + ListW + DetailGap;
    private int DetailW => Math.Max(380, ContentW - ListW - DetailGap);
    private int MaxDetailH => Math.Max(280, ClientSize.Height - BodyTop - 24);
    private int ColX => DetailX + PanelPad;
    private int ColW => Math.Min(DetailW - PanelPad * 2, ColMax);
    private bool OverrideActive => Controller.Source == ProfileSource.ManualOverride && Controller.EffectiveProfile != null;

    /// <summary>Height the detail panel needs for its content: header, linked apps and the footer row.</summary>
    private int NaturalDetailH
    {
        get
        {
            var p = Selected;
            if (p == null) return 280;
            var appsH = p.Apps.Count == 0 ? 48 : p.Apps.Count * (AppRowH + AppRowGap) + 4;
            return 232 + appsH + 12 + FooterH + 2;
        }
    }

    private int DetailH => Math.Min(MaxDetailH, Math.Max(280, NaturalDetailH));
    private Rectangle DetailRect => new(DetailX, BodyTop, DetailW, DetailH);
    private int FooterTop => DetailRect.Bottom - FooterH;
    private int AppsLimit => FooterTop - (OverrideActive ? 54 : 10);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutControls();
    }

    private int ListPanelH => Math.Max(RowH + 1, Controller.Config.Profiles.Count * RowH + 1);
    private int ButtonsY => BodyTop + ListPanelH + 16;

    private void LayoutControls()
    {
        if (_newBtn == null) return;
        var y = ButtonsY;
        var gap = 6;
        var w = (ListW - gap * 2) / 3;
        _newBtn.SetBounds(ListX, y, w, Space.ControlHSmall);
        _renameBtn.SetBounds(ListX + w + gap, y, w, Space.ControlHSmall);
        _dupBtn.SetBounds(ListX + (w + gap) * 2, y, w, Space.ControlHSmall);
        _deleteBtn.SetBounds(ListX, y + Space.ControlHSmall + gap, w, Space.ControlHSmall);
        _importBtn.SetBounds(ListX + w + gap, y + Space.ControlHSmall + gap, w, Space.ControlHSmall);
        _exportAllBtn.SetBounds(ListX + (w + gap) * 2, y + Space.ControlHSmall + gap, w, Space.ControlHSmall);

        var d = DetailRect;
        var showDetail = Selected != null;
        _setDefaultBtn.Visible = showDetail && Controller.Config.ActiveProfileId != Selected!.Id;
        _autoSwitch.Visible = showDetail;
        _linkAppBtn.Visible = showDetail;
        _exportOneBtn.Visible = showDetail;
        if (!showDetail) return;
        var ix = ColX;
        var iw = ColW;
        _setDefaultBtn.SetBounds(ix + iw - 132, d.Y + 16, 132, Space.ControlHSmall);
        _autoSwitch.Location = new Point(ix + iw - _autoSwitch.Width, d.Y + 111);
        _linkAppBtn.SetBounds(ix + iw - 112, d.Y + 194, 112, Space.ControlHSmall);
        _exportOneBtn.SetBounds(ix + iw - 126, FooterTop + 13, 126, Space.ControlHSmall);
    }

    // ------------------------------------------------------------------ hit testing

    private RectangleF ListRect => new(ListX, BodyTop, ListW, ListPanelH);

    private int RowAt(Point p)
    {
        if (!ListRect.Contains(p)) return -1;
        var idx = (int)((p.Y - BodyTop) / RowH);
        return idx >= 0 && idx < Controller.Config.Profiles.Count ? idx : -1;
    }

    private int AppsTop => BodyTop + 232;

    private List<RectangleF> AppRowRects(Profile profile)
    {
        var result = new List<RectangleF>();
        var limit = AppsLimit;
        for (var i = 0; i < profile.Apps.Count; i++)
        {
            var y = AppsTop + i * (AppRowH + AppRowGap);
            if (y + AppRowH > limit) break;
            result.Add(new RectangleF(ColX, y, ColW, AppRowH));
        }
        return result;
    }

    private int AppRowAt(Point p)
    {
        var profile = Selected;
        if (profile == null) return -1;
        var rects = AppRowRects(profile);
        for (var i = 0; i < rects.Count; i++)
            if (rects[i].Contains(p)) return i;
        return -1;
    }

    private RectangleF OverrideBannerRect()
    {
        return new RectangleF(ColX, FooterTop - 48, ColW, 36);
    }

    private RectangleF ClearOverrideRect()
    {
        var b = OverrideBannerRect();
        return new RectangleF(b.Right - 74, b.Y + 6, 64, 28);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var row = RowAt(e.Location);
        var app = AppRowAt(e.Location);
        var clear = Controller.Source == ProfileSource.ManualOverride && ClearOverrideRect().Contains(e.Location) ? 1 : -1;
        if (row != _hoverIndex || app != _hoverApp || clear != _hoverClearOverride)
        {
            _hoverIndex = row;
            _hoverApp = app;
            _hoverClearOverride = clear;
            Cursor = row >= 0 || app >= 0 || clear == 1 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _hoverApp = -1;
        _hoverClearOverride = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var row = RowAt(e.Location);
        if (row >= 0)
        {
            _selectedId = Controller.Config.Profiles[row].Id;
            _banner = null;
            _hoverApp = -1;
            Reload();
            return;
        }
        if (Controller.Source == ProfileSource.ManualOverride && ClearOverrideRect().Contains(e.Location))
        {
            Controller.ClearOverride();
            return;
        }
        var app = AppRowAt(e.Location);
        if (app >= 0)
        {
            var profile = Selected;
            if (profile != null && app < profile.Apps.Count) UnlinkApp(profile.Apps[app]);
        }
    }

    // ------------------------------------------------------------------ paint

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);
        PaintHeader(g, L.T("profiles.title"), L.T("profiles.subtitle"));

        var config = Controller.Config;
        var effective = Controller.EffectiveProfile;

        // --- profile list: one flat panel, hairline separated rows
        var list = ListRect;
        Ui.FillRound(g, pal.Surface, list, Space.RadiusPanel);
        for (var i = 0; i < config.Profiles.Count; i++)
        {
            var p = config.Profiles[i];
            var row = new RectangleF(list.X + 1, list.Y + i * RowH, list.Width - 2, RowH);
            DrawProfileRow(g, pal, p, row, p.Id == _selectedId, effective != null && effective.Id == p.Id, i == _hoverIndex, i == config.Profiles.Count - 1);
        }
        if (config.Profiles.Count == 0)
        {
            Ui.Text(g, L.T("profiles.list"), Ui.Small, pal.Muted, new Rectangle((int)list.X + 18, (int)list.Y + 16, (int)list.Width - 36, RowH - 32), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
        Ui.StrokeRound(g, pal.Border, 1f, list, Space.RadiusPanel);

        // --- confirmation line under the action buttons
        if (!string.IsNullOrEmpty(_banner))
        {
            var by = ButtonsY + Space.ControlHSmall * 2 + 6 + 10;
            Ui.Text(g, _banner, Ui.Caption, pal.Accent, new Rectangle(ListX, by, ListW, 36), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }

        // --- detail panel: sized to its content, capped at the page height
        var d = DetailRect;
        Ui.FillRound(g, pal.Surface, d, Space.RadiusPanel);
        Ui.StrokeRound(g, pal.Border, 1f, d, Space.RadiusPanel);

        var profile = Selected;
        var ix = ColX;
        var iw = ColW;
        if (profile == null)
        {
            // Real empty state: centred icon, title, one plain sentence.
            var cy = d.Y + d.Height / 2 - 44;
            IconPainter.Draw(g, IconKind.Layers, new RectangleF(d.X + d.Width / 2f - 14, cy, 28, 28), pal.Muted, 1.5f);
            Ui.Text(g, L.T("profiles.list"), Ui.H3, pal.Text, new Rectangle((int)d.X + 20, cy + 40, (int)d.Width - 40, 22), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            Ui.Text(g, L.T("profiles.subtitle"), Ui.Small, pal.Muted, new Rectangle((int)d.X + 40, cy + 66, (int)d.Width - 80, 40), TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            return;
        }

        // name + plain text tags
        var nameW = Math.Min(Ui.Measure(profile.Name, Ui.H2).Width, iw - 250);
        Ui.Text(g, profile.Name, Ui.H2, pal.Text, new Rectangle(ix, d.Y + 18, (int)nameW + 4, 28), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        var tx = ix + nameW + 12;
        if (effective != null && effective.Id == profile.Id)
        {
            Ui.Text(g, L.T("profiles.current"), Ui.CaptionSemi, pal.Accent, tx, d.Y + 22, 90, 20);
            tx += Ui.Measure(L.T("profiles.current"), Ui.CaptionSemi).Width + 10;
        }
        if (Controller.Config.ActiveProfileId == profile.Id && !(effective != null && effective.Id == profile.Id))
        {
            Ui.Text(g, L.T("profiles.isDefault"), Ui.CaptionSemi, pal.Muted, tx, d.Y + 22, 90, 20);
        }

        Ui.Text(g, profile.Summary(6), Ui.Small, pal.Muted, new Rectangle(ix, d.Y + 52, iw, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.F("profiles.mappedCount", profile.MappedCount), Ui.SmallSemi, pal.Text, ix, d.Y + 76, iw, 20);

        // hairline
        using (var pen = new Pen(pal.Border, 1f))
        {
            g.DrawLine(pen, ix, d.Y + 104, ix + iw, d.Y + 104);
            g.DrawLine(pen, ix, d.Y + 190, ix + iw, d.Y + 190);
        }

        // --- auto mode row
        Ui.Text(g, L.T("profiles.autoMode"), Ui.BodySemi, pal.Text, ix, d.Y + 114, iw - 50, 20);
        Ui.Text(g, L.T("profiles.autoModeHint"), Ui.Small, pal.Muted, new Rectangle(ix, d.Y + 136, iw - 54, 42), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // --- linked apps
        Ui.Text(g, L.T("profiles.linkedApps"), Ui.BodySemi, pal.Text, ix, d.Y + 200, iw - 130, 20);
        if (profile.Apps.Count == 0)
        {
            Ui.Text(g, L.T("profiles.noApps"), Ui.Small, pal.Muted, new Rectangle(ix, AppsTop, iw - 60, 40), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
        else
        {
            var rects = AppRowRects(profile);
            for (var i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                var hover = i == _hoverApp;
                Ui.FillRound(g, hover ? pal.Hover : pal.Surface2, r, Space.Radius);
                Ui.StrokeRound(g, hover ? Theme.Alpha(pal.Danger, 140) : pal.Border, 1f, r, Space.Radius);
                Ui.Text(g, profile.Apps[i], Ui.Mono, pal.Text, new Rectangle((int)r.X + 10, (int)r.Y, (int)r.Width - 40, (int)r.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                IconPainter.Draw(g, IconKind.Close, new RectangleF(r.Right - 24, r.Y + (r.Height - 12) / 2f, 12, 12), hover ? pal.Danger : pal.Muted, 1.5f);
            }
            var shown = rects.Count;
            if (shown < profile.Apps.Count)
            {
                Ui.Text(g, "+" + (profile.Apps.Count - shown), Ui.Caption, pal.Muted, new Rectangle(ix, AppsTop + shown * (AppRowH + AppRowGap), iw, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        // --- manual override banner: flat, amber bar on the left, just above the footer
        if (OverrideActive && effective != null)
        {
            var banner = OverrideBannerRect();
            Ui.FillRound(g, pal.Surface2, banner, Space.Radius);
            Ui.FillRound(g, pal.Primary, new RectangleF(banner.X, banner.Y + 8, 3, Math.Max(0, banner.Height - 16)), 1.5f);
            Ui.Text(g, L.F("profiles.overrideActive", effective.Name), Ui.Small, pal.Text, new Rectangle((int)banner.X + 14, (int)banner.Y, (int)banner.Width - 96, (int)banner.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var cr = ClearOverrideRect();
            Ui.Text(g, L.T("profiles.clearOverride"), Ui.SmallSemi, _hoverClearOverride == 1 ? pal.Text : pal.Primary, new Rectangle((int)cr.X, (int)cr.Y, (int)cr.Width, (int)cr.Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        // --- sticky footer row: hairline, plain tip on the left, Export button on the right
        using (var fp = new Pen(pal.Border, 1f)) g.DrawLine(fp, ix, FooterTop, ix + iw, FooterTop);
        Ui.Text(g, L.T("profiles.tip"), Ui.Small, pal.Muted, new Rectangle(ix, FooterTop + 14, iw - 140, 36), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    private void DrawProfileRow(Graphics g, Palette pal, Profile p, RectangleF rect, bool selected, bool inUse, bool hover, bool last)
    {
        if (selected)
        {
            Ui.FillRound(g, pal.Surface2, new RectangleF(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8), Space.Radius);
            Ui.FillRound(g, pal.Primary, new RectangleF(rect.X + 4, rect.Y + 16, 3, rect.Height - 32), 1.5f);
        }
        else if (hover)
        {
            Ui.FillRound(g, Theme.Alpha(pal.Surface2, 140), new RectangleF(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8), Space.Radius);
        }
        if (!last)
        {
            using var pen = new Pen(pal.Border, 1f);
            g.DrawLine(pen, rect.X + 16, rect.Bottom - 1, rect.Right - 16, rect.Bottom - 1);
        }

        var tx = rect.X + 18;
        var tw = rect.Width - 36;
        Ui.Text(g, p.Name, Ui.BodySemi, pal.Text, new Rectangle((int)tx, (int)rect.Y + 9, (int)tw - 64, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        if (inUse)
        {
            Ui.Text(g, L.T("profiles.current"), Ui.CaptionSemi, pal.Accent, new Rectangle((int)(rect.Right - 18 - 110), (int)rect.Y + 10, 110, 18), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        else if (Controller.Config.ActiveProfileId == p.Id)
        {
            Ui.Text(g, L.T("profiles.isDefault"), Ui.CaptionSemi, pal.Muted, new Rectangle((int)(rect.Right - 18 - 110), (int)rect.Y + 10, 110, 18), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        Ui.Text(g, p.Summary(3), Ui.Small, pal.Muted, new Rectangle((int)tx, (int)rect.Y + 30, (int)tw, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Controller.ConfigChanged -= OnExternalChange;
            Controller.StatusChanged -= OnExternalChange;
        }
        base.Dispose(disposing);
    }
}
