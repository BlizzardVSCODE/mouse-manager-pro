using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App.Pages;

/// <summary>Buttons page: choose a mouse button on the left, edit its action on the right.</summary>
public sealed class MappingPage : PageBase
{
    private const int ListX = Space.PageX;
    private const int ListW = 340;
    private const int CardH = 48;
    private const int CardGap = 2;
    private const int HeaderH = 26;
    private const int SectionGap = 10;
    private const int ListTop = 96;
    private const int EdPad = 20;
    private const int EditorHeaderH = 46;
    private const int ModeY = 58;
    private const int ContentY = 100;
    private const int ComboBlockH = 140;
    private const int StepsBlockExtra = 78;
    private const int ActionHintRowH = 20;
    private const int ActionBarH = 82;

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
    private readonly EditorHeader _editorHeader;
    private readonly ActionBarHint _hintRow;
    private bool _emptyState;
    private RectangleF _emptyRect;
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
        _editor = new Card { Radius = Space.RadiusPanel, BackColor = Theme.Current.Bg };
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
        _comboPreview.Clicked += () => OpenPalette();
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

        _repeatMinus = new IconButton { Icon = IconKind.ArrowDown, GlyphSize = 11, Size = new Size(26, 26), BackColor = Theme.Current.Surface, HoverBackground = Theme.Current.Surface2, AccessibleName = L.T("mapping.repeat") + " -", Radius = 4 };
        _repeatMinus.Click += (_, _) => ChangeRepeat(-1);
        _stepsPanel.Controls.Add(_repeatMinus);

        _repeatPlus = new IconButton { Icon = IconKind.ArrowUp, GlyphSize = 11, Size = new Size(26, 26), BackColor = Theme.Current.Surface, HoverBackground = Theme.Current.Surface2, AccessibleName = L.T("mapping.repeat") + " +", Radius = 4 };
        _repeatPlus.Click += (_, _) => ChangeRepeat(+1);
        _stepsPanel.Controls.Add(_repeatPlus);

        _repeatLabel = new Label { Text = "1", Font = Ui.Mono, ForeColor = Theme.Current.Text, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter };
        _stepsPanel.Controls.Add(_repeatLabel);

        _stepsHint = new Label { Text = L.T("action.macroHint"), ForeColor = Theme.Current.Muted, Font = Ui.Caption, BackColor = Color.Transparent, AutoSize = false };
        _stepsPanel.Controls.Add(_stepsHint);

        _errorLabel = new Label { ForeColor = Theme.Current.Danger, Font = Ui.SmallSemi, BackColor = Color.Transparent, AutoSize = false };
        _editor.Controls.Add(_errorLabel);

        _resetBtn = new MMButton { Text = L.T("mapping.clear"), Kind = ButtonKind.Secondary, BackColor = Theme.Current.Surface };
        _resetBtn.Click += (_, _) => ResetDraft();
        _editor.Controls.Add(_resetBtn);

        _applyBtn = new MMButton { Text = L.T("mapping.apply"), Kind = ButtonKind.Primary, Icon = IconKind.Check, BackColor = Theme.Current.Surface };
        _applyBtn.Click += (_, _) => ApplyDraft();
        _editor.Controls.Add(_applyBtn);

        _noProfileLabel = new Label { Text = L.T("mapping.noProfile"), ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Theme.Current.Bg, AutoSize = false, Visible = false };
        Controls.Add(_noProfileLabel);

        _editorHeader = new EditorHeader { BackColor = Color.Transparent };
        _editor.Controls.Add(_editorHeader);
        _hintRow = new ActionBarHint { BackColor = Color.Transparent };
        _editor.Controls.Add(_hintRow);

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
        var stepsKind = _draft.Kind is ActionKind.Sequence or ActionKind.Macro;
        _shortcutPanel.Visible = !stepsKind;
        _stepsPanel.Visible = stepsKind;
        _recordBtn.Visible = _draft.Kind is ActionKind.Combo or ActionKind.None;
        _holdSeg.Visible = _draft.Kind == ActionKind.Combo;
        _noProfileLabel.Visible = !enabled;
        _editor.Enabled = enabled;
        foreach (Control c in _editor.Controls) c.Enabled = enabled;

        _comboPreview.Shortcut = _draft.Kind == ActionKind.Combo ? _draft.Keys : "";
        _comboPreview.Summary = FieldSummary(_draft);
        _comboPreview.Placeholder = L.T("palette.fieldHint");
        _comboPreview.Invalidate();
        _comboHint.Text = _draft.Kind switch
        {
            ActionKind.Combo => L.T("action.comboHint"),
            ActionKind.Disabled => L.T("action.disabledHint"),
            ActionKind.TypeText => L.T("act.typetext.desc"),
            ActionKind.OpenProgram => L.T("act.openprogram.desc"),
            ActionKind.OpenFolder => L.T("act.openfolder.desc"),
            ActionKind.OpenUrl => L.T("act.openurl.desc"),
            ActionKind.LockPc => L.T("act.lockpc.desc"),
            _ => L.T("action.noneHint"),
        };

        _stepList.Steps = _draft.Steps;
        _stepList.IsMacro = _draft.Kind == ActionKind.Macro;
        _stepList.Invalidate();
        _repeatLabel.Text = "× " + Math.Clamp(_draft.Repeat, 1, 100);
        _stepsHint.Text = _draft.Kind == ActionKind.Macro ? L.T("action.macroHint") : L.T("action.sequenceHint");
        _recordMacroBtn.Visible = true;

        _errorLabel.Text = _error ?? "";
        _errorLabel.Visible = !string.IsNullOrEmpty(_error);
        _editorHeader.Title = ButtonTitle(_selected);
        _editorHeader.IdText = ButtonIdText(_selected);
        _editorHeader.Invalidate();
        _hintRow.Invalidate();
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
        _editorHeader.Invalidate();
        _hintRow.Invalidate();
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
        if (kind != ActionKind.OpenProgram) _draft.Arguments = "";
        if (kind is not (ActionKind.TypeText or ActionKind.OpenProgram or ActionKind.OpenFolder or ActionKind.OpenUrl)) _draft.Target = "";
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
        _draft.Target = "";
        _draft.Arguments = "";
        _error = null;
        RefreshDraftUi();
    }

    /// <summary>Opens the action palette for the current button. Returns the dialog for screenshot hooks.</summary>
    public ActionPaletteDialog? OpenPalette(string initialQuery = "", bool modal = true, bool keyOnly = false)
    {
        if (EditingProfile == null || !_editor.Enabled) return null;
        var dlg = new ActionPaletteDialog(Controller, initialQuery, keyOnly);
        if (!modal)
        {
            dlg.Show(Controller.FindOwner());
            return dlg;
        }
        using (dlg)
        {
            if (dlg.ShowDialog(Controller.FindOwner()) == DialogResult.OK && dlg.Result != null)
                ApplyPicked(dlg.Result);
        }
        return null;
    }

    private void ApplyPicked(ButtonAction picked)
    {
        switch (picked.Kind)
        {
            case ActionKind.None:
                _draft = ButtonAction.None();
                break;
            case ActionKind.Sequence:
                if (_draft.Kind != ActionKind.Sequence) _draft = new ButtonAction { Kind = ActionKind.Sequence };
                break;
            case ActionKind.Macro:
                if (_draft.Kind != ActionKind.Macro) _draft = new ButtonAction { Kind = ActionKind.Macro };
                break;
            default:
                _draft = picked.Clone();
                break;
        }
        _error = null;
        RefreshDraftUi();
    }

    private void AddKeyStep()
    {
        using var dlg = new ActionPaletteDialog(Controller, "", keyOnly: true);
        if (dlg.ShowDialog(Controller.FindOwner()) != DialogResult.OK || dlg.Result == null) return;
        if (dlg.Result.Kind != ActionKind.Combo || !KeyCombo.IsValid(dlg.Result.Keys)) return;
        _draft.Steps.Add(MacroStep.Key(KeyCombo.Parse(dlg.Result.Keys).ToDisplayString()));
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
            using var dlg = new ActionPaletteDialog(Controller, step.Keys, keyOnly: true);
            if (dlg.ShowDialog(Controller.FindOwner()) == DialogResult.OK && dlg.Result != null && dlg.Result.Kind == ActionKind.Combo && KeyCombo.IsValid(dlg.Result.Keys))
                _draft.Steps[index] = MacroStep.Key(KeyCombo.Parse(dlg.Result.Keys).ToDisplayString());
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
        var top = ListTop;
        var availH = Math.Max(360, ClientSize.Height - top - 24);
        var editorX = ListX + ListW + 16;
        // Wide screens: the editor takes the extra room but never grows past 760 px.
        var editorW = Math.Clamp(w - ListW - 16, 380, 760);
        var innerW = editorW - EdPad * 2;

        var showEmpty = EditingProfile == null || !_rows.Any(r => r.Button == _selected);
        _emptyState = showEmpty;
        _editor.Visible = !showEmpty;
        _noProfileLabel.Visible = false;
        _emptyRect = new RectangleF(editorX, top, editorW, 168);
        if (showEmpty) return;

        // Content height depends on the action kind; the panel sizes to it.
        var stepsListH = 0;
        int contentBottom;
        if (_draft.Kind is ActionKind.Sequence or ActionKind.Macro)
        {
            var natural = _draft.Steps.Count == 0 ? 76 : _draft.Steps.Count * 36;
            var maxList = Math.Max(76, availH - ContentY - StepsBlockExtra - ActionBarH);
            stepsListH = Math.Min(natural, maxList);
            contentBottom = ContentY + stepsListH + StepsBlockExtra;
        }
        else
        {
            var comboLike = _draft.Kind is ActionKind.Combo or ActionKind.None;
            contentBottom = ContentY + (comboLike ? ComboBlockH : 100);
        }

        var panelH = contentBottom + ActionBarH;
        if (panelH > availH)
        {
            // Long step lists: fill the page, keep the action bar, let the list scroll.
            panelH = availH;
            if (_draft.Kind is ActionKind.Sequence or ActionKind.Macro)
            {
                stepsListH = Math.Max(76, panelH - ActionBarH - ContentY - StepsBlockExtra);
            }
        }
        _editor.SetBounds(editorX, top, editorW, panelH);

        _editorHeader.SetBounds(0, 0, editorW, EditorHeaderH);
        _modeSeg.SetBounds(EdPad, ModeY, innerW, 30);

        // Action field: clicking it opens the action palette for every simple kind.
        var comboLikeBlock = _draft.Kind is ActionKind.Combo or ActionKind.None;
        _shortcutPanel.SetBounds(EdPad, ContentY, innerW, comboLikeBlock ? ComboBlockH : 100);
        _comboPreview.SetBounds(0, 0, innerW, 56);
        _recordBtn.SetBounds(0, 66, 150, 30);
        _holdSeg.SetBounds(innerW - 170, 66, 170, 30);
        _comboHint.SetBounds(0, comboLikeBlock ? 104 : 66, innerW, 34);

        // Sequence / macro content: list, then the add buttons, then repeat
        _stepsPanel.SetBounds(EdPad, ContentY, innerW, stepsListH + StepsBlockExtra);
        _stepList.SetBounds(0, 0, innerW, stepsListH);
        var row1 = stepsListH + 10;
        _recordMacroBtn.SetBounds(0, row1, 132, 30);
        _addKeyBtn.SetBounds(140, row1, 92, 30);
        _addDelayBtn.SetBounds(240, row1, 96, 30);
        var row2 = row1 + 38;
        _repeatMinus.SetBounds(0, row2, 26, 26);
        _repeatLabel.SetBounds(26, row2, 46, 26);
        _repeatPlus.SetBounds(72, row2, 26, 26);
        _stepsHint.SetBounds(108, row2 - 2, Math.Max(80, innerW - 108), 30);

        // Sticky action bar at the bottom of the panel: Reset left and Apply right on the button row,
        // and the quiet Ctrl+Enter keycap hint right-aligned on its own row under Apply.
        // The button widths follow their labels so German (Übernehmen) never truncates.
        var hintY = panelH - 12 - ActionHintRowH;
        var buttonsY = hintY - 6 - 32;
        var hairY = buttonsY - 12;
        var resetW = Math.Max(170, Ui.Measure(L.T("mapping.clear"), Ui.SmallSemi).Width + 28);
        var applyW = Math.Max(104, Ui.Measure(L.T("mapping.apply"), Ui.SmallSemi).Width + 14 + 6 + 28);
        applyW = Math.Min(applyW, Math.Max(104, innerW - resetW - 24));
        _resetBtn.SetBounds(EdPad, buttonsY, resetW, 32);
        _applyBtn.SetBounds(editorW - EdPad - applyW, buttonsY, applyW, 32);
        _hintRow.SetBounds(EdPad, hintY, innerW, ActionHintRowH);

        // Error line sits just above the hairline.
        _errorLabel.SetBounds(EdPad, hairY - 26, innerW - 16, 22);
        _errorLabel.Visible = !string.IsNullOrEmpty(_error);
    }

    /// <summary>Ctrl+Enter applies the draft. Ctrl+K, "/" and a click on the action field open the palette.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (EditingProfile != null && _editor.Enabled)
        {
            if (keyData == (Keys.Control | Keys.K))
            {
                OpenPalette();
                return true;
            }
            if (keyData == (Keys)0xBF || keyData == Keys.Divide) // "/" and the keypad divide key
            {
                OpenPalette("/");
                return true;
            }
            if (keyData == (Keys.Control | Keys.Enter))
            {
                ApplyDraft();
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ------------------------------------------------------------------ painting (left list + header)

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
                if (lastSection != null) y += SectionGap;
                result.Add((y, HeaderH, -1, true, section));
                y += HeaderH;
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
                if (!first) h += SectionGap;
                h += HeaderH;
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

        // Profile picker on the right of the header: flat 28px field, not a pill.
        var profile = EditingProfile;
        var active = Controller.EffectiveProfile;
        var pillText = L.T("mapping.editProfile") + ": " + (profile?.Name ?? "—");
        var pillW = Math.Min(ContentW - 300, Math.Max(140, Ui.Measure(pillText, Ui.SmallSemi).Width + 54));
        var pill = new RectangleF(ListX + ContentW - pillW, 24, pillW, 28);
        _pillRect = pill;
        Ui.FillRound(g, _pillHover ? pal.Hover : pal.Surface, pill, Space.Radius);
        Ui.StrokeRound(g, _pillHover ? pal.StrongBorder : pal.Border, 1f, pill, Space.Radius);
        using (var dot = new SolidBrush(profile != null ? (profile == active ? pal.Primary : pal.Muted) : pal.Muted)) g.FillEllipse(dot, pill.X + 11, pill.Y + 10, 8, 8);
        Ui.Text(g, pillText, Ui.SmallSemi, pal.Text, new Rectangle((int)pill.X + 25, (int)pill.Y, (int)pill.Width - 50, (int)pill.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        IconPainter.Draw(g, IconKind.ChevronDown, new RectangleF(pill.Right - 22, pill.Y + 9, 10, 10), _pillHover ? pal.Text : pal.Muted, 1.6f);

        // Left list with clipping
        g.SetClip(new Rectangle(ListX - 6, ListTop, ListW + 12, ListHeight));
        foreach (var (y, h, button, header, headerKey) in BuildLayoutRows())
        {
            if (y + h < 0 || y > ListHeight) continue;
            if (header)
            {
                Ui.Text(g, L.T(headerKey!), Ui.SmallSemi, pal.Muted, ListX + 10, ListTop + y + 8, ListW - 16, 18);
                continue;
            }
            DrawButtonRow(g, pal, button, new RectangleF(ListX, ListTop + y, ListW, h));
        }
        g.ResetClip();

        // Scroll indicator
        var total = TotalListHeight();
        if (total > ListHeight)
        {
            var barH = Math.Max(40, (int)(ListHeight * (ListHeight / (float)total)));
            var barY = ListTop + (int)((ListHeight - barH) * (_listScroll / (float)Math.Max(1, total - ListHeight)));
            Ui.FillRound(g, pal.Hover, new RectangleF(ListX + ListW + 4, barY, 3, barH), 1.5f);
        }

        // Editor: a real empty state when there is no profile or no button to edit.
        if (_emptyState)
        {
            var r = _emptyRect;
            Ui.FillRound(g, pal.Surface, r, Space.RadiusPanel);
            Ui.StrokeRound(g, pal.Border, 1f, r, Space.RadiusPanel);
            var noProfile = EditingProfile == null;
            IconPainter.Draw(g, IconKind.Mouse, new RectangleF(r.X + r.Width / 2f - 14, r.Y + 36, 28, 28), pal.Muted, 1.6f);
            if (noProfile)
            {
                Ui.Text(g, L.T("mapping.noProfile"), Ui.H3, pal.Text, new Rectangle((int)r.X + 24, (int)r.Y + 82, (int)r.Width - 48, 24), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                Ui.Text(g, L.T("mapping.subtitle"), Ui.Small, pal.Muted, new Rectangle((int)r.X + 24, (int)r.Y + 110, (int)r.Width - 48, 22), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
            else
            {
                Ui.Text(g, L.T("mapping.subtitle"), Ui.Small, pal.Muted, new Rectangle((int)r.X + 24, (int)r.Y + 90, (int)r.Width - 48, 22), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }
    }

    private string ButtonIdText(int button) => button switch
    {
        ButtonCatalog.WheelUp => "\u2191",
        ButtonCatalog.WheelDown => "\u2193",
        ButtonCatalog.TiltLeft => "\u2190",
        ButtonCatalog.TiltRight => "\u2192",
        _ => button >= ButtonCatalog.FirstRaw ? "RAW" : button.ToString(),
    };

    private void DrawButtonRow(Graphics g, Palette pal, int button, RectangleF rect)
    {
        var profile = EditingProfile;
        var action = profile?.ActionFor(button) ?? ButtonAction.None();
        var selected = button == _selected;
        var hover = button == _hoverRow;

        if (selected)
        {
            Ui.FillRound(g, pal.Surface2, rect, Space.Radius);
            Ui.FillRound(g, pal.Primary, new RectangleF(rect.X, rect.Y + (rect.Height - 16) / 2f, 3, 16), 1.5f);
        }
        else if (hover)
        {
            Ui.FillRound(g, pal.Hover, rect, Space.Radius);
        }

        // small mono id box
        var badge = new RectangleF(rect.X + 12, rect.Y + (rect.Height - 24) / 2, 26, 24);
        Ui.FillRound(g, selected ? Theme.Alpha(pal.Primary, pal.IsDark ? 46 : 30) : pal.Surface2, badge, 4);
        Ui.Text(g, ButtonIdText(button), Ui.KeyFont, selected ? pal.Primary : pal.Muted, new Rectangle((int)badge.X, (int)badge.Y, (int)badge.Width, (int)badge.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var title = ButtonTitle(button);
        var textX = (int)rect.X + 46;
        var textW = (int)rect.Width - 46 - 26;
        Ui.Text(g, title, Ui.SmallSemi, selected ? pal.Text : Theme.Blend(pal.Text, pal.Muted, hover ? 0f : 0.25f), new Rectangle(textX, (int)rect.Y + 6, textW, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        Ui.Text(g, ActionSummary(action), Ui.Caption, pal.Muted, new Rectangle(textX, (int)rect.Y + 24, textW, 16), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        IconPainter.Draw(g, IconKind.ChevronRight, new RectangleF(rect.Right - 22, rect.Y + rect.Height / 2 - 5, 10, 10), selected ? pal.Primary : Theme.Alpha(pal.Muted, hover ? 210 : 130), 1.6f);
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
                var suffix = action.Hold ? "" : $" ({L.T("action.tap")})";
                return L.T("action.combo") + ": " + (action.Keys.Length > 0 ? action.Keys : "\u2014") + suffix;
            case ActionKind.Sequence:
                var seq = string.Join(" ", action.Steps.Select(s => s.IsDelay ? s.DelayMs + " ms" : s.Keys));
                return L.F("profiles.mappedCount", action.Steps.Count) + (seq.Length > 0 ? ": " + seq : "");
            case ActionKind.Macro:
                return L.F("mapping.macroSummary", action.Steps.Count, action.Repeat) + ": " + string.Join(" ", action.Steps.Take(3).Select(s => s.IsDelay ? s.DelayMs + "ms" : s.Keys)) + (action.Steps.Count > 3 ? " ..." : "");
            default:
                return FieldSummary(action);
        }
    }

    /// <summary>Plain one-line text for the action field on non-shortcut actions.</summary>
    private static string FieldSummary(ButtonAction action)
    {
        switch (action.Kind)
        {
            case ActionKind.None: return L.T("action.none");
            case ActionKind.Disabled: return L.T("mapping.summaryDisabled");
            case ActionKind.TypeText: return L.T("act.typetext.name") + ": " + action.Target;
            case ActionKind.OpenProgram:
                var prog = L.T("act.openprogram.name") + ": " + action.Target;
                return action.Arguments.Length > 0 ? prog + " " + action.Arguments : prog;
            case ActionKind.OpenFolder: return L.T("act.openfolder.name") + ": " + action.Target;
            case ActionKind.OpenUrl: return L.T("act.openurl.name") + ": " + action.Target;
            case ActionKind.LockPc: return L.T("act.lockpc.name");
            default: return "";
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Controller.StatusChanged -= OnStatusChanged;
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------------ inner controls

    /// <summary>Panel header: button name on the left, button id in mono on the right, hairline below.</summary>
    private sealed class EditorHeader : Control
    {
        public string Title = "";
        public string IdText = "";

        public EditorHeader()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // The Card behind already paints the surface and the rounded hairline.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Ui.Prepare(g);
            var pal = Theme.Current;
            Ui.Text(g, Title, Ui.H3, pal.Text, 20, 12, Width - 160, 22, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            Ui.Text(g, IdText, Ui.Mono, pal.Muted, new Rectangle(Width - 140, 12, 120, 22), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            using var pen = new Pen(pal.Border, 1f);
            g.DrawLine(pen, 20, Height - 1, Width - 20, Height - 1);
        }
    }

    /// <summary>
    /// Right-aligned Ctrl+Enter keycap hint on its own footer row under the Apply button.
    /// The row spans the inner panel width, so the hint can never paint over the buttons or clip:
    /// it is drawn fully inside its own row or hidden when the row is too narrow.
    /// </summary>
    private sealed class ActionBarHint : Control
    {
        public const string Shortcut = "Ctrl+Enter";

        public ActionBarHint()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            AccessibleName = Shortcut;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Transparent over the Card surface.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Ui.Prepare(g);
            var pal = Theme.Current;
            var chipWidths = Ui.SplitKeys(Shortcut).Select(Ui.KeyCapWidth).ToArray();
            var hintW = KeyHintLayout.TotalWidth(chipWidths);
            var left = KeyHintLayout.RightAlignedLeft(0, Width, hintW);
            if (left == null) return;
            Ui.DrawKeyCaps(g, Shortcut, left.Value, (Height - 20) / 2, pal.Muted);
        }
    }

    /// <summary>The action field: shows the current action as key chips or plain text. Clicking opens the palette.</summary>
    private sealed class ComboPreview : Control
    {
        public string Shortcut = "";
        public string Summary = "";
        public string Placeholder = "";
        public event Action? Clicked;
        private bool _hover;

        public ComboPreview()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            Clicked?.Invoke();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space) { e.Handled = true; Clicked?.Invoke(); }
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Ui.Prepare(g);
            var pal = Theme.Current;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Ui.FillRound(g, pal.Surface2, rect, Space.Radius);
            Ui.StrokeRound(g, _hover ? pal.Primary : pal.Border, _hover ? 1.5f : 1f, rect, Space.Radius);
            if (Focused && Ui.KeyboardNav) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), Space.Radius);

            // Small keycap reminder on the right: the palette opens with Ctrl+K.
            var hintText = "Ctrl+K";
            var hintW = Ui.KeyCapsWidth(hintText);
            var rightX = Width - 12;
            Ui.DrawKeyCapsRight(g, hintText, rightX, Height / 2 - 10 + 1, pal.Muted);
            var contentW = Math.Max(40, Width - 28 - hintW - 10);

            if (!string.IsNullOrWhiteSpace(Shortcut))
            {
                var parts = Ui.SplitKeys(Shortcut);
                var x = 14f;
                foreach (var part in parts)
                {
                    var isMain = !KeyCatalog.TryParseModifier(part, out _);
                    var font = Ui.Font(13, isMain ? FontStyle.Bold : FontStyle.Regular, mono: true);
                    var w = Math.Max(30f, Ui.Measure(part, font).Width + 18f);
                    if (x + w > 14 + contentW) break;
                    var chip = new RectangleF(x, Height / 2f - 14, w, 28);
                    Ui.FillRound(g, pal.Surface, chip, 4);
                    Ui.StrokeRound(g, isMain ? Theme.Alpha(pal.Primary, 170) : pal.Border, 1f, chip, 4);
                    Ui.Text(g, part, font, isMain ? pal.Primary : pal.Text, new Rectangle((int)chip.X, (int)chip.Y, (int)chip.Width, (int)chip.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    x += w + 4;
                }
                return;
            }
            if (!string.IsNullOrWhiteSpace(Summary))
            {
                Ui.Text(g, Summary, Ui.Body, pal.Text, new Rectangle(14, 0, (int)contentW, Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                return;
            }
            Ui.Text(g, Placeholder, Ui.Small, pal.Muted, new Rectangle(14, 0, (int)contentW, Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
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
        private const int RowH = 34;
        private const int Gap = 2;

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
            int[] xs = { Width - 88, Width - 58, Width - 28 };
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
                var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Math.Min(Height, 72) - 1f);
                Ui.FillRound(g, pal.Surface2, rect, Space.Radius);
                Ui.StrokeRound(g, pal.Border, 1f, rect, Space.Radius);
                Ui.Text(g, L.T("mapping.emptySteps"), Ui.Small, pal.Muted, new Rectangle(16, 0, Width - 32, (int)rect.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            g.SetClip(new Rectangle(0, 0, Width, Height));
            for (var i = 0; i < _steps.Count; i++)
            {
                var y = i * (RowH + Gap) - _scroll;
                if (y + RowH < 0 || y > Height) continue;
                var step = _steps[i];
                var row = new RectangleF(0, y, Width, RowH);
                var hover = i == _hoverRow;
                if (hover) Ui.FillRound(g, pal.Hover, row, 4);
                else if (i > 0)
                {
                    using var hair = new Pen(pal.Border, 1f);
                    g.DrawLine(hair, 0, y, Width, y);
                }

                Ui.Text(g, (i + 1).ToString(), Ui.KeyFont, pal.Muted, new Rectangle(6, y, 22, RowH), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                if (step.IsDelay)
                {
                    Ui.FillRound(g, pal.Surface2, new RectangleF(34, y + 7, 44, 20), 4);
                    Ui.Text(g, "pause", Ui.KeyFont, pal.Muted, new Rectangle(34, y + 7, 44, 20), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    Ui.Text(g, step.DelayMs + " ms", Ui.Mono, pal.Text, new Rectangle(88, y, Width - 190, RowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    Ui.Text(g, step.Keys, Ui.MonoSemi, pal.Text, new Rectangle(36, y, Width - 146, RowH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }

                // row action icons
                IconKind[] kinds = { IconKind.ArrowUp, IconKind.ArrowDown, IconKind.Trash };
                int[] xs = { Width - 88, Width - 58, Width - 28 };
                for (var a = 0; a < 3; a++)
                {
                    var isHover = i == _hoverRow && a == _hoverAction;
                    var enabled = a == 0 ? i > 0 : a == 1 ? i < _steps.Count - 1 : true;
                    var color = !enabled ? Theme.Alpha(pal.Muted, 70) : a == 2 && isHover ? pal.Danger : isHover ? pal.Text : pal.Muted;
                    var box = new RectangleF(xs[a], y + 5, 24, 24);
                    if (isHover) Ui.FillRound(g, a == 2 ? pal.DangerSoft : pal.Surface2, box, 4);
                    IconPainter.Draw(g, kinds[a], new RectangleF(xs[a] + 5, y + 10, 14, 14), color, 1.6f);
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
