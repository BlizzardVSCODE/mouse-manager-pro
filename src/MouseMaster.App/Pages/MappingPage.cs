using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App.Pages;

/// <summary>Buttons page: choose a mouse button on the left, edit its action on the right.</summary>
public sealed class MappingPage : PageBase
{
    private const int ListX = 40;
    private const int ListW = 380;
    private const int CardH = 62;
    private const int CardGap = 10;
    private const int SectionGap = 34;

    private static readonly (string TitleKey, int[] Buttons)[] Sections =
    {
        ("mapping.sectionSide", new[] { ButtonCatalog.X1, ButtonCatalog.X2, ButtonCatalog.Middle }),
        ("mapping.sectionWheel", new[] { ButtonCatalog.WheelUp, ButtonCatalog.WheelDown, ButtonCatalog.TiltLeft, ButtonCatalog.TiltRight }),
        ("mapping.sectionExtra", ButtonCatalog.RawButtons),
    };

    private readonly List<(int Button, string Section)> _rows = new();
    private int _selected = ButtonCatalog.X1;
    private ButtonAction _draft = ButtonAction.None();
    private string? _error;

    private readonly Card _editor;
    private readonly SegmentedControl _modeSeg;
    private readonly SegmentedControl _holdSeg;
    private readonly Panel _shortcutPanel;
    private readonly ComboPreview _comboPreview;
    private readonly MMButton _recordBtn;
    private readonly Panel _stepsPanel;
    private readonly StepListPanel _stepList;
    private readonly MMButton _addKeyBtn;
    private readonly MMButton _addDelayBtn;
    private readonly MMButton _recordMacroBtn;
    private readonly IconButton _repeatMinus;
    private readonly IconButton _repeatPlus;
    private readonly MMButton _resetBtn;
    private readonly MMButton _applyBtn;
    private readonly Label _repeatLabel;
    private readonly Label _comboHint;
    private readonly Label _stepsHint;
    private readonly Label _errorLabel;
    private readonly Label _noProfileLabel;
    private int _listScroll;
    private int _hoverRow = -1;
    private string? _editProfileId;
    private bool _pillHover;
    private RectangleF _pillRect;

    /// <summary>The profile this page edits: the one picked in the header, or the active profile.</summary>
    private Profile? EditingProfile => Controller.Config.FindProfile(_editProfileId) ?? Controller.EffectiveProfile;

    public MappingPage(AppController controller) : base(controller)
    {
        AutoScroll = false;
        _editor = new Card { Radius = 18, BackColor = Theme.Current.Bg };
        Controls.Add(_editor);

        _modeSeg = new SegmentedControl
        {
            Options = new[] { L.T("action.combo"), L.T("action.sequence"), L.T("action.macro"), L.T("action.disabled") },
            BackColor = Theme.Current.Bg,
        };
        _modeSeg.SelectionChanged += (_, _) => OnModeChanged();
        _editor.Controls.Add(_modeSeg);

        _shortcutPanel = new Panel { BackColor = Theme.Current.Surface };
        _editor.Controls.Add(_shortcutPanel);

        _comboPreview = new ComboPreview { BackColor = Theme.Current.Surface };
        _shortcutPanel.Controls.Add(_comboPreview);

        _recordBtn = new MMButton { Text = L.T("mapping.pressKeys"), Kind = ButtonKind.Primary, Icon = IconKind.Edit, BackColor = Theme.Current.Surface };
        _recordBtn.SetSmall(true);
        _recordBtn.Click += (_, _) => RecordShortcut();
        _shortcutPanel.Controls.Add(_recordBtn);

        _holdSeg = new SegmentedControl { Options = new[] { L.T("action.holdShort"), L.T("action.tapShort") }, BackColor = Theme.Current.Surface };
        _holdSeg.SelectionChanged += (_, _) =>
        {
            if (_draft.Kind != ActionKind.Combo) return;
            _draft.Hold = _holdSeg.SelectedIndex == 0;
            _comboPreview.Invalidate();
            ValidateDraft();
        };
        _shortcutPanel.Controls.Add(_holdSeg);

        _comboHint = new Label { Text = L.T("action.comboHint"), ForeColor = Theme.Current.Muted, Font = Ui.Caption, BackColor = Color.Transparent, AutoSize = false };
        _shortcutPanel.Controls.Add(_comboHint);

        _stepsPanel = new Panel { BackColor = Theme.Current.Surface };
        _editor.Controls.Add(_stepsPanel);

        _stepList = new StepListPanel { BackColor = Theme.Current.Surface };
        _stepList.Changed += (_, _) => { _error = null; RefreshDraftUi(); };
        _stepList.EditRequested += (_, index) => EditStep(index);
        _stepsPanel.Controls.Add(_stepList);

        _addKeyBtn = new MMButton { Text = L.T("mapping.addKey"), Kind = ButtonKind.Secondary, Icon = IconKind.Plus, BackColor = Theme.Current.Surface };
        _addKeyBtn.SetSmall(true);
        _addKeyBtn.Click += (_, _) => AddKeyStep();
        _stepsPanel.Controls.Add(_addKeyBtn);

        _addDelayBtn = new MMButton { Text = L.T("mapping.addDelay"), Kind = ButtonKind.Secondary, Icon = IconKind.Plus, BackColor = Theme.Current.Surface };
        _addDelayBtn.SetSmall(true);
        _addDelayBtn.Click += (_, _) => AddDelayStep();
        _stepsPanel.Controls.Add(_addDelayBtn);

        _recordMacroBtn = new MMButton { Text = L.T("mapping.recordMacro"), Kind = ButtonKind.Primary, Icon = IconKind.Pulse, BackColor = Theme.Current.Surface };
        _recordMacroBtn.SetSmall(true);
        _recordMacroBtn.Click += (_, _) => RecordSteps();
        _stepsPanel.Controls.Add(_recordMacroBtn);

        _repeatMinus = new IconButton { Icon = IconKind.Close, GlyphSize = 10, Size = new Size(30, 30), BackColor = Theme.Current.Surface, HoverBackground = Theme.Current.Surface2 };
        _repeatMinus.Icon = IconKind.ArrowDown;
        _repeatMinus.Click += (_, _) => ChangeRepeat(-1);
        _stepsPanel.Controls.Add(_repeatMinus);

        _repeatPlus = new IconButton { Icon = IconKind.ArrowUp, GlyphSize = 10, Size = new Size(30, 30), BackColor = Theme.Current.Surface, HoverBackground = Theme.Current.Surface2 };
        _repeatPlus.Click += (_, _) => ChangeRepeat(+1);
        _stepsPanel.Controls.Add(_repeatPlus);

        _repeatLabel = new Label { Text = "1", Font = Ui.MonoSemi, ForeColor = Theme.Current.Text, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter };
        _stepsPanel.Controls.Add(_repeatLabel);

        _stepsHint = new Label { Text = L.T("action.macroHint"), ForeColor = Theme.Current.Muted, Font = Ui.Caption, BackColor = Color.Transparent, AutoSize = false };
        _stepsPanel.Controls.Add(_stepsHint);

        _errorLabel = new Label { ForeColor = Theme.Current.Danger, Font = Ui.SmallSemi, BackColor = Color.Transparent, AutoSize = false };
        _editor.Controls.Add(_errorLabel);

        _resetBtn = new MMButton { Text = L.T("mapping.clear"), Kind = ButtonKind.Ghost, BackColor = Theme.Current.Surface };
        _resetBtn.Click += (_, _) => ResetDraft();
        _editor.Controls.Add(_resetBtn);

        _applyBtn = new MMButton { Text = L.T("mapping.apply"), Kind = ButtonKind.Primary, Icon = IconKind.Check, BackColor = Theme.Current.Surface };
        _applyBtn.Click += (_, _) => ApplyDraft();
        _editor.Controls.Add(_applyBtn);

        _noProfileLabel = new Label { Text = L.T("mapping.noProfile"), ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Theme.Current.Bg, AutoSize = false, Visible = false };
        Controls.Add(_noProfileLabel);

        Controller.StatusChanged += OnStatusChanged;
        BuildRows();
        Reload();
    }

    private void OnStatusChanged()
    {
        if (IsDisposed) return;
        if (_editProfileId != null)
        {
            if (Controller.Config.FindProfile(_editProfileId) == null) { _editProfileId = null; Reload(); }
            else UpdateEnabledState();
            return;
        }
        var effective = Controller.EffectiveProfile;
        var key = effective?.Id + "|" + effective?.Buttons.Count;
        if (key != _loadedProfileKey) Reload();
        else UpdateEnabledState();
    }

    private string _loadedProfileKey = "";

    public override void Reload()
    {
        if (IsDisposed) return;
        if (_editProfileId != null && Controller.Config.FindProfile(_editProfileId) == null) _editProfileId = null;
        var effective = Controller.EffectiveProfile;
        _loadedProfileKey = (EditingProfile?.Id) + "|" + (EditingProfile?.Buttons.Count);
        if (effective == null && EditingProfile == null && !_rows.Any(r => r.Button == _selected))
        {
            _selected = ButtonCatalog.X1;
        }
        LoadDraft();
        RefreshDraftUi();
        LayoutAll();
        Invalidate();
    }

    public override void ApplyTheme()
    {
        base.ApplyTheme();
        RefreshColors();
        _comboPreview.Invalidate();
        _stepList.Invalidate();
        _modeSeg.Invalidate();
        _holdSeg.Invalidate();
        _noProfileLabel.BackColor = Theme.Current.Bg;
        Invalidate(true);
    }

    private void BuildRows()
    {
        _rows.Clear();
        foreach (var (titleKey, buttons) in Sections)
            foreach (var b in buttons)
                _rows.Add((b, titleKey));
    }

    // ------------------------------------------------------------------ data

    private void LoadDraft()
    {
        var profile = EditingProfile;
        _draft = profile?.ActionFor(_selected).Clone() ?? ButtonAction.None();
        _error = null;
    }

    private void RefreshDraftUi()
    {
        var pal = Theme.Current;
        var enabled = EditingProfile != null;

        // Mode segmented
        var modeIndex = _draft.Kind switch
        {
            ActionKind.Sequence => 1,
            ActionKind.Macro => 2,
            ActionKind.Disabled => 3,
            _ => 0,
        };
        _modeSeg.SetSelectedSilent(modeIndex);
        _holdSeg.SetSelectedSilent(_draft.Hold ? 0 : 1);
        _holdSeg.Visible = true;
        _shortcutPanel.Visible = _draft.Kind is ActionKind.Combo or ActionKind.None;
        _stepsPanel.Visible = _draft.Kind is ActionKind.Sequence or ActionKind.Macro;
        _noProfileLabel.Visible = !enabled;
        _editor.Enabled = enabled;
        foreach (Control c in _editor.Controls) c.Enabled = enabled;

        _comboPreview.Shortcut = _draft.Kind == ActionKind.Combo ? _draft.Keys : "";
        _comboPreview.Placeholder = L.T("mapping.recording");
        _comboPreview.Invalidate();

        _stepList.Steps = _draft.Steps;
        _stepList.IsMacro = _draft.Kind == ActionKind.Macro;
        _stepList.Invalidate();
        _repeatLabel.Text = "× " + Math.Clamp(_draft.Repeat, 1, 100);
        _stepsHint.Text = _draft.Kind == ActionKind.Macro ? L.T("action.macroHint") : L.T("action.sequenceHint");
        _recordMacroBtn.Visible = true;

        _errorLabel.Text = _error ?? "";
        RefreshColors();
        LayoutAll();
        Invalidate();
    }

    private void RefreshColors()
    {
        var pal = Theme.Current;
        BackColor = pal.Bg;
        _editor.BackColor = pal.Bg;
        _noProfileLabel.BackColor = pal.Bg;
        _noProfileLabel.ForeColor = pal.Muted;
        void Recolor(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Card card) card.BackColor = pal.Bg;
                else if (c is MMButton or IconButton or SegmentedControl) c.BackColor = pal.Surface;
                Recolor(c);
            }
        }
        Recolor(_editor);
        _comboPreview.BackColor = pal.Surface;
        _stepList.BackColor = pal.Surface;
        _shortcutPanel.BackColor = pal.Surface;
        _stepsPanel.BackColor = pal.Surface;
        _comboHint.ForeColor = pal.Muted;
        _stepsHint.ForeColor = pal.Muted;
        _errorLabel.ForeColor = pal.Danger;
        _repeatLabel.ForeColor = pal.Text;
    }

    private void OnModeChanged()
    {
        var kind = _modeSeg.SelectedIndex switch
        {
            1 => ActionKind.Sequence,
            2 => ActionKind.Macro,
            3 => ActionKind.Disabled,
            _ => ActionKind.Combo,
        };
        if (kind == _draft.Kind) return;
        _draft.Kind = kind;
        _error = null;
        if (kind == ActionKind.Disabled)
        {
            _draft.Steps.Clear();
            _draft.Keys = "";
        }
        RefreshDraftUi();
    }

    private void RecordShortcut()
    {
        using var dlg = new ComboCaptureDialog(Controller, L.T("capture.heading"), L.T("capture.hint"));
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        _draft.Kind = ActionKind.Combo;
        _draft.Keys = dlg.Result;
        _error = null;
        RefreshDraftUi();
    }

    private void AddKeyStep()
    {
        using var dlg = new TextInputDialog(Controller, L.T("dlg.keyTitle"), "", L.T("dlg.keyLabel"), "", "Ctrl+C", value =>
        {
            if (!KeyCombo.TryParse(value, out _, out _)) return L.T("dlg.keyInvalid");
            return null;
        }, L.T("common.add"));
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        _draft.Steps.Add(MacroStep.Key(KeyCombo.Parse(dlg.Result).ToDisplayString()));
        _error = null;
        RefreshDraftUi();
    }

    private void AddDelayStep()
    {
        using var dlg = new TextInputDialog(Controller, L.T("dlg.delayTitle"), "", L.T("dlg.delayLabel"), "200", "200", value =>
        {
            if (!int.TryParse(value, out var ms) || ms < 0 || ms > ActionValidator.MaxDelayMs) return L.T("dlg.delayInvalid");
            return null;
        }, L.T("common.add"));
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        _draft.Steps.Add(MacroStep.Delay(int.Parse(dlg.Result)));
        _error = null;
        RefreshDraftUi();
    }

    private void RecordSteps()
    {
        using var dlg = new MacroRecordDialog(Controller);
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        if (dlg.Steps.Count == 0)
        {
            _error = L.T("mapping.emptySteps");
            RefreshDraftUi();
            return;
        }
        foreach (var s in dlg.Steps) _draft.Steps.Add(s);
        _error = null;
        RefreshDraftUi();
    }

    private void EditStep(int index)
    {
        if (index < 0 || index >= _draft.Steps.Count) return;
        var step = _draft.Steps[index];
        if (step.IsDelay)
        {
            using var dlg = new TextInputDialog(Controller, L.T("dlg.delayTitle"), "", L.T("dlg.delayLabel"), step.DelayMs.ToString(), "200", value =>
            {
                if (!int.TryParse(value, out var ms) || ms < 0 || ms > ActionValidator.MaxDelayMs) return L.T("dlg.delayInvalid");
                return null;
            });
            if (dlg.ShowDialog(Controller.FindOwner()) == DialogResult.OK) _draft.Steps[index] = MacroStep.Delay(int.Parse(dlg.Result));
        }
        else
        {
            using var dlg = new TextInputDialog(Controller, L.T("dlg.keyTitle"), "", L.T("dlg.keyLabel"), step.Keys, "Ctrl+C", value =>
            {
                if (!KeyCombo.TryParse(value, out _, out _)) return L.T("dlg.keyInvalid");
                return null;
            });
            if (dlg.ShowDialog(Controller.FindOwner()) == DialogResult.OK) _draft.Steps[index] = MacroStep.Key(KeyCombo.Parse(dlg.Result).ToDisplayString());
        }
        _error = null;
        RefreshDraftUi();
    }

    private void ChangeRepeat(int delta)
    {
        _draft.Repeat = Math.Clamp(_draft.Repeat + delta, ActionValidator.MinRepeat, ActionValidator.MaxRepeat);
        RefreshDraftUi();
    }

    private void ResetDraft()
    {
        _draft = ButtonAction.None();
        _error = null;
        RefreshDraftUi();
    }

    private bool ValidateDraft()
    {
        var errors = ActionValidator.Validate(_draft);
        _error = errors.Count > 0 ? errors[0] : null;
        _errorLabel.Text = _error ?? "";
        return _error == null;
    }

    private void ApplyDraft()
    {
        var profile = EditingProfile;
        if (profile == null) return;
        if (_draft.Kind == ActionKind.Combo && string.IsNullOrWhiteSpace(_draft.Keys))
        {
            _error = L.T("mapping.recordingHint");
            _errorLabel.Text = _error;
            return;
        }
        var errors = ActionValidator.Validate(_draft);
        if (errors.Count > 0)
        {
            _error = errors[0];
            _errorLabel.Text = _error;
            return;
        }
        profile.SetAction(_selected, _draft.Kind == ActionKind.None ? ButtonAction.None() : _draft.Clone());
        _loadedProfileKey = profile.Id + "|" + profile.Buttons.Count;
        _error = null;
        Controller.ProfileEdited();
        Controller.Notify(L.T("mapping.applied"));
    }

    private void UpdateEnabledState()
    {
        var enabled = EditingProfile != null;
        _noProfileLabel.Visible = !enabled;
        _editor.Enabled = enabled;
        foreach (Control c in _editor.Controls) c.Enabled = enabled;
        Invalidate();
    }

    // ------------------------------------------------------------------ layout

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutAll();
    }

    private void LayoutAll()
    {
        if (_editor == null) return;
        var w = ContentW;
        var top = 124;
        var editorX = ListX + ListW + 24;
        var editorW = Math.Max(360, w - ListW - 24);
        var editorH = Math.Max(420, ClientSize.Height - top - 24);
        _editor.SetBounds(editorX, top, editorW, editorH);
        _noProfileLabel.SetBounds(editorX + 24, top + 20, editorW - 48, 24);

        var innerW = editorW - 48;
        var x = 24;
        var y = 82;
        _modeSeg.SetBounds(x, y, innerW, 40);

        // Shortcut section
        _shortcutPanel.SetBounds(x, y + 56, innerW, 190);
        var sw = innerW;
        _comboPreview.SetBounds(0, 0, sw, 72);
        _recordBtn.SetBounds(0, 86, 170, 34);
        _holdSeg.SetBounds(sw - 220, 86, 220, 34);
        _comboHint.SetBounds(0, 132, sw, 36);

        // Steps section
        _stepsPanel.SetBounds(x, y + 56, innerW, Math.Max(220, editorH - (y + 56) - 120));
        var spH = _stepsPanel.Height;
        _recordMacroBtn.SetBounds(0, spH - 84, 150, 34);
        _addKeyBtn.SetBounds(160, spH - 84, 120, 34);
        _addDelayBtn.SetBounds(290, spH - 84, 130, 34);
        _repeatMinus.SetBounds(0, spH - 40, 30, 30);
        _repeatLabel.SetBounds(30, spH - 40, 54, 30);
        _repeatPlus.SetBounds(84, spH - 40, 30, 30);
        _stepsHint.SetBounds(140, spH - 60, Math.Max(80, innerW - 140), 50);
        _stepList.SetBounds(0, 0, innerW, Math.Max(60, spH - 96));

        _errorLabel.SetBounds(x, editorH - 88, innerW - 250, 24);
        _resetBtn.SetBounds(x, editorH - 56, 190, 38);
        _applyBtn.SetBounds(editorW - 24 - 120, editorH - 56, 120, 38);
    }

    // ------------------------------------------------------------------ painting (left list + header)

    private int ListTop => 124;

    private int ListHeight => Math.Max(100, ClientSize.Height - ListTop - 24);

    private List<(int Y, int H, int Button, bool Header, string? HeaderKey)> BuildLayoutRows()
    {
        var result = new List<(int, int, int, bool, string?)>();
        var y = -_listScroll;
        string? lastSection = null;
        foreach (var (button, section) in _rows)
        {
            if (section != lastSection)
            {
                if (lastSection != null) y += 14;
                result.Add((y, 30, -1, true, section));
                y += 30;
                lastSection = section;
            }
            result.Add((y, CardH, button, false, null));
            y += CardH + CardGap;
        }
        return result;
    }

    private int TotalListHeight()
    {
        var h = 0;
        string? last = null;
        var first = true;
        foreach (var (_, section) in _rows)
        {
            if (section != last)
            {
                if (!first) h += 14;
                h += 30;
                last = section;
                first = false;
            }
            h += CardH + CardGap;
        }
        return h;
    }

    private void ClampScroll()
    {
        var max = Math.Max(0, TotalListHeight() - ListHeight);
        _listScroll = Math.Clamp(_listScroll, 0, max);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var pos = PointToClient(Cursor.Position);
        if (pos.X <= ListX + ListW && pos.Y >= ListTop)
        {
            _listScroll -= e.Delta / 120 * 48;
            ClampScroll();
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var row = HitTestRow(e.Location);
        var pill = _pillRect.Contains(e.Location);
        if (row != _hoverRow || pill != _pillHover) { _hoverRow = row; _pillHover = pill; Invalidate(); }
        Cursor = row >= 0 || pill ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverRow = -1;
        _pillHover = false;
        Invalidate();
    }

    private int HitTestRow(Point p)
    {
        if (p.X < ListX || p.X > ListX + ListW || p.Y < ListTop) return -1;
        foreach (var (y, h, button, header, _) in BuildLayoutRows())
        {
            if (header || button < 0) continue;
            var rect = new Rectangle(ListX, ListTop + y, ListW, h);
            if (rect.Contains(p)) return button;
        }
        return -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (_pillRect.Contains(e.Location)) { PickProfile(); return; }
        var button = HitTestRow(e.Location);
        if (button >= 0 && button != _selected)
        {
            _selected = button;
            LoadDraft();
            _error = null;
            RefreshDraftUi();
            EnsureSelectedVisible();
            Invalidate();
        }
    }

    private void PickProfile()
    {
        var profiles = Controller.Config.Profiles;
        var effectiveId = Controller.EffectiveProfile?.Id;
        var items = profiles.Select(p => (p.Name, (string?)(p.Id == effectiveId ? L.T("mapping.activeTag") + " · " + p.Summary(3) : p.Summary(3)))).ToList();
        var current = EditingProfile;
        var sel = current == null ? 0 : Math.Max(0, profiles.IndexOf(current));
        using var dlg = new ChoiceDialog(Controller, L.T("mapping.chooseProfile"), L.T("mapping.chooseProfileHint"), items, sel);
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK) return;
        if (dlg.SelectedIndex < 0 || dlg.SelectedIndex >= profiles.Count) return;
        var chosen = profiles[dlg.SelectedIndex];
        _editProfileId = chosen.Id == effectiveId ? null : chosen.Id;
        LoadDraft();
        _error = null;
        RefreshDraftUi();
        Invalidate();
    }

    private void EnsureSelectedVisible()
    {
        foreach (var (y, h, button, header, _) in BuildLayoutRows())
        {
            if (header || button != _selected) continue;
            if (y < 0) _listScroll += y - 6;
            else if (y + h > ListHeight) _listScroll += (y + h) - ListHeight + 6;
            ClampScroll();
            return;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Bg);
        var top = PaintHeader(g, L.T("mapping.title"), L.T("mapping.subtitle"));

        // Profile pill on the right of the header
        var profile = EditingProfile;
        var active = Controller.EffectiveProfile;
        var pillText = L.T("mapping.editProfile") + ": " + (profile?.Name ?? "—");
        var pillW = Math.Min(ContentW - 300, Math.Max(140, Ui.Measure(pillText, Ui.SmallSemi).Width + 64));
        var pill = new RectangleF(ListX + ContentW - pillW, 38, pillW, 32);
        _pillRect = pill;
        Ui.FillRound(g, _pillHover ? Theme.Blend(pal.Surface2, pal.Hover, 0.5f) : pal.Surface2, pill, 16);
        Ui.StrokeRound(g, _pillHover ? Theme.Alpha(pal.Primary, 140) : pal.Border, 1f, pill, 16);
        using (var dot = new SolidBrush(profile != null ? (profile == active ? pal.Primary : pal.Muted) : pal.Muted)) g.FillEllipse(dot, pill.X + 13, pill.Y + 12, 8, 8);
        Ui.Text(g, pillText, Ui.SmallSemi, pal.Text, new Rectangle((int)pill.X + 27, (int)pill.Y, (int)pill.Width - 58, (int)pill.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        IconPainter.Draw(g, IconKind.ArrowDown, new RectangleF(pill.Right - 26, pill.Y + 11, 10, 10), _pillHover ? pal.Text : pal.Muted, 1.7f);

        // Left list with clipping
        g.SetClip(new Rectangle(ListX - 6, ListTop, ListW + 12, ListHeight));
        foreach (var (y, h, button, header, headerKey) in BuildLayoutRows())
        {
            if (y + h < 0 || y > ListHeight) continue;
            if (header)
            {
                Ui.Text(g, L.T(headerKey!).ToUpperInvariant(), Ui.CaptionSemi, pal.Muted, ListX + 6, ListTop + y + 8, ListW - 12, 18);
                continue;
            }
            DrawButtonCard(g, pal, button, new RectangleF(ListX, ListTop + y, ListW, h));
        }
        g.ResetClip();

        // Scroll indicator
        var total = TotalListHeight();
        if (total > ListHeight)
        {
            var barH = Math.Max(40, (int)(ListHeight * (ListHeight / (float)total)));
            var barY = ListTop + (int)((ListHeight - barH) * (_listScroll / (float)Math.Max(1, total - ListHeight)));
            Ui.FillRound(g, pal.Border, new RectangleF(ListX + ListW + 6, barY, 4, barH), 2);
        }
    }

    private void DrawButtonCard(Graphics g, Palette pal, int button, RectangleF rect)
    {
        var profile = EditingProfile;
        var action = profile?.ActionFor(button) ?? ButtonAction.None();
        var selected = button == _selected;
        var hover = button == _hoverRow;

        var fill = selected ? Theme.Blend(pal.Surface, pal.Primary, pal.IsDark ? 0.10f : 0.05f) : hover ? Theme.Blend(pal.Surface, pal.Hover, 0.55f) : pal.Surface;
        Ui.FillRound(g, fill, rect, 14);
        Ui.StrokeRound(g, selected ? pal.Primary : pal.Border, selected ? 1.6f : 1f, rect, 14);

        // number badge
        var badge = new RectangleF(rect.X + 12, rect.Y + (rect.Height - 34) / 2, 34, 34);
        Ui.FillRound(g, selected ? Theme.Alpha(pal.Primary, pal.IsDark ? 55 : 40) : pal.Surface2, badge, 10);
        var badgeText = button switch
        {
            ButtonCatalog.WheelUp => "↑",
            ButtonCatalog.WheelDown => "↓",
            ButtonCatalog.TiltLeft => "←",
            ButtonCatalog.TiltRight => "→",
            _ => button.ToString(),
        };
        Ui.Text(g, badgeText, button >= 30 ? Ui.Font(15, FontStyle.Bold) : Ui.MonoSemi, selected ? pal.Primary : pal.Muted, new Rectangle((int)badge.X, (int)badge.Y, (int)badge.Width, (int)badge.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var title = ButtonTitle(button);
        Ui.Text(g, title, Ui.BodySemi, pal.Text, new Rectangle((int)rect.X + 56, (int)rect.Y + 10, (int)rect.Width - 84, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, ActionSummary(action), Ui.Small, pal.Muted, new Rectangle((int)rect.X + 56, (int)rect.Y + 32, (int)rect.Width - 84, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        IconPainter.Draw(g, IconKind.ChevronRight, new RectangleF(rect.Right - 28, rect.Y + rect.Height / 2 - 6, 12, 12), selected ? pal.Primary : pal.Muted, 1.6f);
    }

    private static string ButtonTitle(int button)
    {
        if (button >= ButtonCatalog.FirstRaw && button <= ButtonCatalog.LastRaw) return L.F("btn.raw", button - 5);
        return L.T(ButtonCatalog.NameKey(button));
    }

    private static string ActionSummary(ButtonAction action)
    {
        switch (action.Kind)
        {
            case ActionKind.None: return L.T("mapping.summaryNone");
            case ActionKind.Disabled: return L.T("mapping.summaryDisabled");
            case ActionKind.Combo:
                var suffix = action.Hold ? "" : $" · {L.T("action.tap")}";
                return L.T("action.combo") + " · " + (action.Keys.Length > 0 ? action.Keys : "—") + suffix;
            case ActionKind.Sequence:
                var seq = string.Join(" → ", action.Steps.Select(s => s.IsDelay ? s.DelayMs + " ms" : s.Keys));
                return L.F("profiles.mappedCount", action.Steps.Count) + (seq.Length > 0 ? " · " + seq : "");
            case ActionKind.Macro:
                return L.F("mapping.macroSummary", action.Steps.Count, action.Repeat) + " · " + string.Join(" ", action.Steps.Take(3).Select(s => s.IsDelay ? s.DelayMs + "ms" : s.Keys)) + (action.Steps.Count > 3 ? " …" : "");
            default: return "";
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Controller.StatusChanged -= OnStatusChanged;
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------------ inner controls

    /// <summary>Paints the recorded shortcut as key chips.</summary>
    private sealed class ComboPreview : Control
    {
        public string Shortcut = "";
        public string Placeholder = "";
        public ComboPreview()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Ui.Prepare(g);
            var pal = Theme.Current;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Ui.FillRound(g, pal.Surface2, rect, 14);
            Ui.StrokeRound(g, pal.Border, 1f, rect, 14);
            if (string.IsNullOrWhiteSpace(Shortcut))
            {
                Ui.Text(g, Placeholder, Ui.Small, pal.Muted, new Rectangle(20, 0, Width - 40, Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }
            var parts = Ui.SplitKeys(Shortcut);
            var x = 18f;
            foreach (var part in parts)
            {
                var isMain = !KeyCatalog.TryParseModifier(part, out _);
                var w = Math.Max(36f, Ui.Measure(part, Ui.Font(18, FontStyle.Bold, mono: true)).Width + 24f);
                var chip = new RectangleF(x, Height / 2f - 17, w, 34);
                Ui.FillRound(g, isMain ? pal.AccentSoft : pal.Surface, chip, 9);
                Ui.StrokeRound(g, isMain ? Theme.Alpha(pal.Accent, 130) : pal.Border, 1f, chip, 9);
                Ui.Text(g, part, Ui.Font(18, FontStyle.Bold, mono: true), isMain ? pal.Accent : pal.Text, new Rectangle((int)chip.X, (int)chip.Y, (int)chip.Width, (int)chip.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                x += w + 8;
                if (x > Width - 40) break;
            }
        }
    }

    /// <summary>Paints the macro/sequence steps with up/down/delete buttons.</summary>
    private sealed class StepListPanel : Control
    {
        private List<MacroStep> _steps = new();
        private bool _macro;
        private int _hoverRow = -1;
        private int _hoverAction = -1;
        private int _scroll;
        private const int RowH = 40;
        private const int Gap = 6;

        public event EventHandler? Changed;
        public event EventHandler<int>? EditRequested;

        public List<MacroStep> Steps
        {
            get => _steps;
            set { _steps = value ?? new List<MacroStep>(); _scroll = 0; }
        }

        public bool IsMacro
        {
            get => _macro;
            set => _macro = value;
        }

        public StepListPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Ui.Mono;
        }

        private int ContentHeight => _steps.Count == 0 ? 0 : _steps.Count * (RowH + Gap);
        private int VisibleHeight => Height;

        private (int Index, int Action) HitTest(Point p)
        {
            if (p.Y < 0 || p.Y > VisibleHeight) return (-1, -1);
            var y = p.Y + _scroll;
            var idx = y / (RowH + Gap);
            if (idx < 0 || idx >= _steps.Count) return (-1, -1);
            var rowTop = idx * (RowH + Gap);
            if (y > rowTop + RowH) return (-1, -1);
            int[] xs = { Width - 92, Width - 62, Width - 32 };
            for (var a = 0; a < xs.Length; a++)
                if (p.X >= xs[a] - 2 && p.X <= xs[a] + 26) return (idx, a);
            return (idx, -1);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var (idx, action) = HitTest(e.Location);
            if (idx != _hoverRow || action != _hoverAction) { _hoverRow = idx; _hoverAction = action; Invalidate(); }
            Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hoverRow = -1; _hoverAction = -1; Invalidate(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            var max = Math.Max(0, ContentHeight - VisibleHeight);
            _scroll = Math.Clamp(_scroll - e.Delta / 120 * (RowH + Gap), 0, max);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            var (idx, action) = HitTest(e.Location);
            if (idx < 0) return;
            if (action == 0 && idx > 0) { (_steps[idx - 1], _steps[idx]) = (_steps[idx], _steps[idx - 1]); Changed?.Invoke(this, EventArgs.Empty); }
            else if (action == 1 && idx < _steps.Count - 1) { (_steps[idx + 1], _steps[idx]) = (_steps[idx], _steps[idx + 1]); Changed?.Invoke(this, EventArgs.Empty); }
            else if (action == 2) { _steps.RemoveAt(idx); Changed?.Invoke(this, EventArgs.Empty); }
            else if (action == -1) EditRequested?.Invoke(this, idx);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            var (idx, action) = HitTest(e.Location);
            if (idx >= 0 && action == -1) EditRequested?.Invoke(this, idx);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Ui.Prepare(g);
            var pal = Theme.Current;
            g.Clear(pal.Surface);

            if (_steps.Count == 0)
            {
                var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Math.Min(Height, 88) - 1f);
                Ui.FillRound(g, pal.Surface2, rect, 12);
                Ui.StrokeRound(g, pal.Border, 1f, rect, 12);
                Ui.Text(g, L.T("mapping.emptySteps"), Ui.Small, pal.Muted, new Rectangle(16, 0, Width - 32, (int)rect.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }

            g.SetClip(new Rectangle(0, 0, Width, Height));
            for (var i = 0; i < _steps.Count; i++)
            {
                var y = i * (RowH + Gap) - _scroll;
                if (y + RowH < 0 || y > Height) continue;
                var step = _steps[i];
                var row = new RectangleF(0.5f, y + 0.5f, Width - 1f, RowH);
                var hover = i == _hoverRow;
                Ui.FillRound(g, hover ? pal.Hover : pal.Surface2, row, 10);
                Ui.StrokeRound(g, pal.Border, 1f, row, 10);

                Ui.Text(g, (i + 1).ToString(), Ui.Font(11, FontStyle.Regular, mono: true), pal.Muted, new Rectangle(10, y, 24, RowH), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                if (step.IsDelay)
                {
                    Ui.FillRound(g, Theme.Alpha(pal.Muted, 40), new RectangleF(38, y + 9, 46, 22), 6);
                    Ui.Text(g, "pause", Ui.Font(10.5f, FontStyle.Bold, mono: true), pal.Muted, new Rectangle(38, y + 9, 46, 22), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    Ui.Text(g, step.DelayMs + " ms", Ui.MonoSemi, pal.Text, new Rectangle(94, y, Width - 200, RowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    Ui.Text(g, step.Keys, Ui.MonoSemi, pal.Text, new Rectangle(40, y, Width - 150, RowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }

                // row action icons
                IconKind[] kinds = { IconKind.ArrowUp, IconKind.ArrowDown, IconKind.Trash };
                int[] xs = { Width - 92, Width - 62, Width - 32 };
                for (var a = 0; a < 3; a++)
                {
                    var isHover = i == _hoverRow && a == _hoverAction;
                    var enabled = a == 0 ? i > 0 : a == 1 ? i < _steps.Count - 1 : true;
                    var color = !enabled ? Theme.Alpha(pal.Muted, 70) : a == 2 && isHover ? pal.Danger : isHover ? pal.Text : pal.Muted;
                    var box = new RectangleF(xs[a], y + 8, 24, 24);
                    if (isHover) Ui.FillRound(g, a == 2 ? pal.DangerSoft : pal.Surface, box, 6);
                    IconPainter.Draw(g, kinds[a], new RectangleF(xs[a] + 5, y + 13, 14, 14), color, 1.6f);
                }
            }
            g.ResetClip();

            if (ContentHeight > Height)
            {
                var barH = Math.Max(24, (int)(Height * (Height / (float)ContentHeight)));
                var barY = (int)((Height - barH) * (_scroll / (float)Math.Max(1, ContentHeight - Height)));
                Ui.FillRound(g, pal.Border, new RectangleF(Width - 4, barY, 3, barH), 1.5f);
            }
        }
    }
}
