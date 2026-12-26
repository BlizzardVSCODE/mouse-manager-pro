using System.Diagnostics;
using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App.Pages;

/// <summary>Profiles page: list, edit, link apps, import and export.</summary>
public sealed class ProfilesPage : PageBase
{
    private const int ListX = 40;
    private const int ListW = 400;
    private const int CardH = 78;
    private const int CardGap = 10;
    private const int BodyTop = 126;

    private readonly MMButton _newBtn, _renameBtn, _dupBtn, _deleteBtn, _importBtn, _exportAllBtn;
    private readonly MMButton _setDefaultBtn, _linkAppBtn, _exportOneBtn;
    private readonly ToggleSwitch _autoSwitch;
    private readonly List<MMButton> _allButtons = new();

    private string _selectedId = "";
    private int _hoverIndex = -1;
    private int _hoverChip = -1;
    private int _hoverClearOverride = -1;
    private bool _loading;
    private string? _banner;

    public ProfilesPage(AppController controller) : base(controller)
    {
        AutoScroll = false;
        _newBtn = AddButton(L.T("profiles.add"), ButtonKind.Primary, IconKind.Plus, () => AddProfile());
        _renameBtn = AddButton(L.T("profiles.rename"), ButtonKind.Secondary, IconKind.Edit, () => RenameProfile());
        _dupBtn = AddButton(L.T("profiles.duplicate"), ButtonKind.Secondary, IconKind.Copy, () => DuplicateProfile());
        _deleteBtn = AddButton(L.T("profiles.delete"), ButtonKind.Danger, IconKind.Trash, () => DeleteProfile());
        _importBtn = AddButton(L.T("profiles.import"), ButtonKind.Ghost, IconKind.Upload, () => ImportProfiles());
        _exportAllBtn = AddButton(L.T("profiles.exportAll"), ButtonKind.Ghost, IconKind.Download, () => ExportAll());
        foreach (var b in new[] { _newBtn, _renameBtn, _dupBtn, _deleteBtn, _importBtn, _exportAllBtn }) { b.SetSmall(true); Controls.Add(b); }

        _setDefaultBtn = AddButton(L.T("profiles.setDefault"), ButtonKind.Secondary, IconKind.Check, () => SetDefault());
        _linkAppBtn = AddButton(L.T("profiles.addApp"), ButtonKind.Secondary, IconKind.Plus, () => LinkApp());
        _exportOneBtn = AddButton(L.T("profiles.exportOne"), ButtonKind.Ghost, IconKind.Download, () => ExportOne());
        foreach (var b in new[] { _setDefaultBtn, _linkAppBtn, _exportOneBtn }) Controls.Add(b);

        _autoSwitch = new ToggleSwitch { BackColor = Theme.Current.Bg };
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
            _selectedId = effectiveId ?? Controller.Config.Profiles[0].Id;
        Reload();
    }

    private Profile? Selected => Controller.Config.FindProfile(_selectedId);

    public override void Reload()
    {
        if (IsDisposed) return;
        _loading = true;
        var profiles = Controller.Config.Profiles;
        if (string.IsNullOrEmpty(_selectedId) || Controller.Config.FindProfile(_selectedId) == null)
            _selectedId = Controller.EffectiveProfile?.Id ?? profiles[0].Id;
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

    private int DetailX => ListX + ListW + 24;
    private int DetailW => Math.Max(380, ContentW - ListW - 24);
    private int DetailH => Math.Max(420, ClientSize.Height - BodyTop - 24);

    private Rectangle DetailRect => new(DetailX, BodyTop, DetailW, DetailH);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutControls();
    }

    private void LayoutControls()
    {
        if (_newBtn == null) return;
        var y = BodyTop + Math.Max(3, Controller.Config.Profiles.Count) * (CardH + CardGap) + 8;
        var h = 32;
        _newBtn.SetBounds(ListX, y, 118, h);
        _renameBtn.SetBounds(ListX + 126, y, 112, h);
        _dupBtn.SetBounds(ListX + 246, y, 116, h);
        _deleteBtn.SetBounds(ListX, y + 40, 96, h);
        _importBtn.SetBounds(ListX + 104, y + 40, 122, h);
        _exportAllBtn.SetBounds(ListX + 234, y + 40, 144, h);

        var d = DetailRect;
        var innerX = d.X + 24;
        var innerW = d.Width - 48;
        _setDefaultBtn.SetBounds(innerX + innerW - 150, d.Y + 22, 150, 34);
        _exportOneBtn.SetBounds(innerX + innerW - 130, d.Y + 158, 116, 32);
        _autoSwitch.Location = new Point(innerX + innerW - 24 - _autoSwitch.Width, d.Y + 238);
        _linkAppBtn.SetBounds(innerX + innerW - 130, d.Y + 298, 118, 32);
        _exportOneBtn.SetBounds(innerX + innerW - 130, d.Y + d.Height - 48, 130, 32);
        _exportOneBtn.SetSmall(true);
        _setDefaultBtn.SetSmall(true);
        _linkAppBtn.SetSmall(true);
    }

    // ------------------------------------------------------------------ mouse

    private int RowAt(Point p)
    {
        if (p.X < ListX || p.X > ListX + ListW || p.Y < BodyTop) return -1;
        var idx = (p.Y - BodyTop) / (CardH + CardGap);
        if (idx < 0 || idx >= Controller.Config.Profiles.Count) return -1;
        var top = BodyTop + idx * (CardH + CardGap);
        return p.Y <= top + CardH ? idx : -1;
    }

    private int ChipAt(Point p)
    {
        var profile = Selected;
        if (profile == null) return -1;
        for (var i = 0; i < profile.Apps.Count; i++)
            if (ChipRects(profile).Count > i && ChipRects(profile)[i].Contains(p)) return i;
        return -1;
    }

    private List<RectangleF> ChipRects(Profile profile)
    {
        var result = new List<RectangleF>();
        var d = DetailRect;
        var x = d.X + 24f;
        var y = d.Y + 344f;
        var maxX = d.Right - 24 - 130; // leave room for the Link app button
        foreach (var app in profile.Apps)
        {
            var w = Ui.Measure(app, Ui.Mono).Width + 46f;
            if (x + w > maxX) { x = d.X + 24f; y += 38f; }
            result.Add(new RectangleF(x, y, w, 32));
            x += w + 8;
        }
        return result;
    }

    private RectangleF ClearOverrideRect()
    {
        var d = DetailRect;
        var banner = new RectangleF(d.X + 24, d.Y + 398, d.Width - 48, 44);
        return new RectangleF(banner.Right - 112, banner.Y + 8, 100, 28);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var row = RowAt(e.Location);
        var chip = ChipAt(e.Location);
        var clear = ClearOverrideRect().Contains(e.Location) && Controller.Source == ProfileSource.ManualOverride ? 1 : -1;
        if (row != _hoverIndex || chip != _hoverChip || clear != _hoverClearOverride)
        {
            _hoverIndex = row;
            _hoverChip = chip;
            _hoverClearOverride = clear;
            Cursor = row >= 0 || chip >= 0 || clear == 1 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _hoverChip = -1;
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
            Invalidate();
            return;
        }
        if (Controller.Source == ProfileSource.ManualOverride && ClearOverrideRect().Contains(e.Location))
        {
            Controller.ClearOverride();
            return;
        }
        var chip = ChipAt(e.Location);
        if (chip >= 0)
        {
            var profile = Selected;
            if (profile != null && chip < profile.Apps.Count) UnlinkApp(profile.Apps[chip]);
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

        // Profile list
        for (var i = 0; i < config.Profiles.Count; i++)
        {
            var p = config.Profiles[i];
            var rect = new RectangleF(ListX, BodyTop + i * (CardH + CardGap), ListW, CardH);
            DrawProfileCard(g, pal, p, rect, p.Id == _selectedId, effective != null && effective.Id == p.Id, i == _hoverIndex);
        }

        // Export banner (small confirmation line under the action buttons)
        if (!string.IsNullOrEmpty(_banner))
        {
            var by = BodyTop + config.Profiles.Count * (CardH + CardGap) + 92;
            Ui.Text(g, _banner, Ui.Caption, pal.Accent, new Rectangle(ListX, by, ListW, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }

        // Detail card
        var d = DetailRect;
        Ui.FillRound(g, pal.Surface, d, 18);
        Ui.StrokeRound(g, pal.Border, 1f, d, 18);
        var profile = Selected;
        if (profile == null) return;

        var ix = d.X + 24;
        var iw = d.Width - 48;
        Ui.Text(g, L.T("profiles.detProfile").ToUpperInvariant(), Ui.CaptionSemi, pal.Primary, ix, d.Y + 22, 200, 16);
        Ui.Text(g, profile.Name, Ui.H2, pal.Text, ix, d.Y + 40, iw - 170, 32);
        var summary = profile.Summary(6);
        Ui.Text(g, summary, Ui.Small, pal.Muted, new Rectangle(ix, d.Y + 78, iw - 150, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.F("profiles.mappedCount", profile.MappedCount), Ui.SmallSemi, pal.Text, ix, d.Y + 108, 160, 22);
        Ui.Text(g, L.T("profiles.exportOneHint"), Ui.Caption, pal.Muted, ix, d.Y + 166, iw - 170, 20);

        // Auto mode row
        var autoRow = new RectangleF(ix, d.Y + 212, iw, 78);
        Ui.FillRound(g, pal.Surface2, autoRow, 12);
        Ui.StrokeRound(g, pal.Border, 1f, autoRow, 12);
        Ui.Text(g, L.T("profiles.autoMode"), Ui.SmallSemi, pal.Text, (int)autoRow.X + 16, (int)autoRow.Y + 12, (int)autoRow.Width - 90, 20);
        Ui.Text(g, L.T("profiles.autoModeHint"), Ui.Caption, pal.Muted, new Rectangle((int)autoRow.X + 16, (int)autoRow.Y + 32, (int)autoRow.Width - 90, 40), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        // Linked apps
        Ui.Text(g, L.T("profiles.linkedApps"), Ui.SmallSemi, pal.Text, ix, d.Y + 312, 200, 22);
        if (profile.Apps.Count == 0)
        {
            Ui.Text(g, L.T("profiles.noApps"), Ui.Small, pal.Muted, new Rectangle(ix, d.Y + 340, iw - 140, 44), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
        else
        {
            var rects = ChipRects(profile);
            for (var i = 0; i < profile.Apps.Count && i < rects.Count; i++)
            {
                var r = rects[i];
                var hover = i == _hoverChip;
                Ui.FillRound(g, hover ? pal.Hover : pal.Surface2, r, 16);
                Ui.StrokeRound(g, hover ? Theme.Alpha(pal.Danger, 140) : pal.Border, 1f, r, 16);
                using (var dot = new SolidBrush(pal.Primary)) g.FillEllipse(dot, r.X + 12, r.Y + 12, 8, 8);
                Ui.Text(g, profile.Apps[i], Ui.Mono, pal.Text, new Rectangle((int)r.X + 26, (int)r.Y, (int)r.Width - 44, (int)r.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                IconPainter.Draw(g, IconKind.Close, new RectangleF(r.Right - 24, r.Y + 10, 12, 12), hover ? pal.Danger : pal.Muted, 1.6f);
            }
        }

        // Override banner
        if (Controller.Source == ProfileSource.ManualOverride && effective != null)
        {
            var banner = new RectangleF(ix, d.Y + 398, iw, 44);
            Ui.FillRound(g, Theme.Alpha(pal.Primary, pal.IsDark ? 35 : 28), banner, 10);
            Ui.StrokeRound(g, Theme.Alpha(pal.Primary, 110), 1f, banner, 10);
            Ui.Text(g, L.F("profiles.overrideActive", effective.Name), Ui.Small, pal.Text, new Rectangle((int)banner.X + 14, (int)banner.Y, (int)banner.Width - 136, 44), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var cr = ClearOverrideRect();
            Ui.Text(g, L.T("profiles.clearOverride"), Ui.CaptionSemi, _hoverClearOverride == 1 ? pal.Text : pal.Primary, new Rectangle((int)cr.X, (int)cr.Y, (int)cr.Width, (int)cr.Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        // Footer hint
        var hint = L.T("profiles.tip");
        Ui.Text(g, hint, Ui.Caption, pal.Muted, new Rectangle(ix, (int)(d.Bottom - 104), iw - 150, 52), TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    private void DrawProfileCard(Graphics g, Palette pal, Profile p, RectangleF rect, bool selected, bool inUse, bool hover)
    {
        var fill = selected ? Theme.Blend(pal.Surface, pal.Primary, pal.IsDark ? 0.10f : 0.05f) : hover ? Theme.Blend(pal.Surface, pal.Hover, 0.55f) : pal.Surface;
        Ui.FillRound(g, fill, rect, 14);
        Ui.StrokeRound(g, selected ? pal.Primary : pal.Border, selected ? 1.6f : 1f, rect, 14);

        var x = rect.X + 16;
        var nameW = Ui.Measure(p.Name, Ui.BodySemi).Width;
        Ui.Text(g, p.Name, Ui.BodySemi, pal.Text, new Rectangle((int)x, (int)rect.Y + 12, (int)Math.Min(nameW + 4, rect.Width - 130), 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        var badgeX = x + Math.Min(nameW, rect.Width - 240) + 10;

        if (inUse)
        {
            var text = L.T("profiles.current");
            var w = Ui.Measure(text, Ui.CaptionSemi).Width + 18;
            var r = new RectangleF(badgeX, rect.Y + 14, w, 20);
            Ui.FillRound(g, pal.AccentSoft, r, 10);
            Ui.StrokeRound(g, Theme.Alpha(pal.Accent, 110), 1f, r, 10);
            Ui.Text(g, text, Ui.CaptionSemi, pal.Accent, new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            badgeX += w + 6;
        }
        if (Controller.Config.ActiveProfileId == p.Id)
        {
            var text = L.T("profiles.isDefault");
            var w = Ui.Measure(text, Ui.CaptionSemi).Width + 18;
            if (badgeX + w < rect.Right - 86)
            {
                var r = new RectangleF(badgeX, rect.Y + 14, w, 20);
                Ui.FillRound(g, pal.Surface2, r, 10);
                Ui.StrokeRound(g, pal.Border, 1f, r, 10);
                Ui.Text(g, text, Ui.CaptionSemi, pal.Muted, new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        Ui.Text(g, p.Summary(3), Ui.Small, pal.Muted, new Rectangle((int)rect.X + 16, (int)rect.Y + 40, (int)rect.Width - 110, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, L.F("profiles.mappedCount", p.MappedCount), Ui.Caption, pal.Muted, new Rectangle((int)rect.Right - 92, (int)rect.Y + 40, 78, 20), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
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
