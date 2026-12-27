using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Buttons page: mouse button list on the left, action editor on the right, action palette via Ctrl+K or "/".</summary>
public sealed class ButtonsPage : PageBase
{
    private static readonly (string TitleKey, int[] Buttons)[] Sections =
    {
        ("mapping.sectionSide", new[] { ButtonCatalog.X1, ButtonCatalog.X2, ButtonCatalog.Middle }),
        ("mapping.sectionWheel", new[] { ButtonCatalog.WheelUp, ButtonCatalog.WheelDown, ButtonCatalog.TiltLeft, ButtonCatalog.TiltRight }),
        ("mapping.sectionExtra", ButtonCatalog.RawButtons),
    };

    private readonly MainWindow _window;
    private int _selected = ButtonCatalog.X1;
    private ButtonAction _draft = ButtonAction.None();
    private string? _error;
    private string? _editProfileId;
    private bool _updating;

    private readonly ListView _list = new() { SelectionMode = ListViewSelectionMode.Single };
    private readonly ComboBox _profileBox = new() { MinWidth = 200, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _emptyHint = new();
    private readonly Grid _editorRoot = new();
    private readonly TextBlock _editorTitle = new();
    private readonly TextBlock _editorId = new();
    private readonly ComboBox _modeBox = new() { HorizontalAlignment = HorizontalAlignment.Stretch, MinWidth = 220 };
    private readonly Button _actionButton = new() { HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, MinHeight = 44 };
    private readonly Button _recordButton = new();
    private readonly ComboBox _holdBox = new() { MinWidth = 150 };
    private readonly TextBlock _fieldHint = new();
    private readonly StackPanel _stepsPanel = new() { Spacing = 8 };
    private readonly StackPanel _stepsList = new() { Spacing = 4 };
    private readonly NumberBox _repeatBox = new() { Minimum = 1, Maximum = 100, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact, Value = 1, MinWidth = 140 };
    private readonly TextBlock _errorText = new() { Foreground = Ui.Critical, FontSize = 12, Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap };
    private readonly Button _applyButton;
    private readonly StackPanel _shortcutPanel = new() { Spacing = 10 };
    private readonly StackPanel _headerControls = new() { Orientation = Orientation.Horizontal, Spacing = 10 };

    public ButtonsPage(AppController controller, MainWindow window) : base(controller, L.T("mapping.title"), L.T("mapping.subtitle"))
    {
        _window = window;

        // Header: profile picker on the right.
        _profileBox.Header = L.T("mapping.editProfile");
        _profileBox.SelectionChanged += (_, _) => { if (!_updating) OnProfilePicked(); };
        ToolTipService.SetToolTip(_profileBox, L.T("mapping.chooseProfileHint"));

        var layout = new Grid { ColumnSpacing = 20 };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.MinHeight = 460;

        // Left: grouped button list in a card.
        var listCard = Ui.CardBorder(8);
        var listPanel = new Grid();
        listPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        listPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var listHeader = new StackPanel { Padding = new Thickness(10, 8, 10, 6) };
        listHeader.Children.Add(TextBlock(L.T("mapping.listTitle")));
        _list.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        _list.Padding = new Thickness(0, 0, 0, 12);
        _list.MinHeight = 320;
        _list.MaxHeight = 390;
        ScrollViewer.SetVerticalScrollBarVisibility(_list, ScrollBarVisibility.Auto);
        _list.SelectionChanged += (_, _) =>
        {
            if (_updating || _list.SelectedItem is not ListViewItem item || item.Tag is not int button) return;
            if (button == _selected) return;
            _selected = button;
            LoadDraft();
            RefreshEditor();
        };
        Grid.SetRow(_list, 1);
        listPanel.Children.Add(listHeader);
        listPanel.Children.Add(_list);
        listCard.Child = listPanel;
        Grid.SetColumn(listCard, 0);
        layout.Children.Add(listCard);

        // Right: editor card.
        var editorCard = Ui.CardBorder(0);
        _editorRoot.Padding = new Thickness(20);
        _editorRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _editorRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _editorRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var head = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 0, 0, 14) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _editorTitle.FontSize = 18;
        _editorTitle.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        _editorTitle.Foreground = Ui.Text;
        _editorId.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        _editorId.FontSize = 13;
        _editorId.Foreground = Ui.Text2;
        _editorId.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(_editorTitle);
        Grid.SetColumn(_editorId, 1);
        head.Children.Add(_editorId);
        _editorRoot.Children.Add(head);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var content = new StackPanel { Spacing = 14 };
        content.Children.Add(new TextBlock { Text = L.T("mapping.action"), FontSize = 13, Foreground = Ui.Text2 });
        content.Children.Add(_modeBox);
        _modeBox.SelectionChanged += (_, _) => { if (!_updating) OnModeChanged(); };

        // Shortcut / simple action panel.
        _actionButton.Click += (_, _) => OpenPalette();
        _shortcutPanel.Children.Add(_actionButton);
        _recordButton.Click += async (_, _) =>
        {
            var root = XamlRoot;
            var res = await Dialogs.CaptureComboAsync(root, L.T("capture.heading"), L.T("capture.hint"));
            if (res == null) return;
            _draft.Kind = ActionKind.Combo;
            _draft.Keys = res;
            _draft.Target = "";
            _draft.Arguments = "";
            _error = null;
            RefreshEditor();
        };
        _holdBox.Items.Add(L.T("action.hold"));
        _holdBox.Items.Add(L.T("action.tap"));
        _holdBox.SelectionChanged += (_, _) =>
        {
            if (_updating || _draft.Kind != ActionKind.Combo) return;
            _draft.Hold = _holdBox.SelectedIndex == 0;
            RefreshEditor();
        };
        var shortcutButtons = new Grid { ColumnSpacing = 10 };
        shortcutButtons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        shortcutButtons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        shortcutButtons.Children.Add(_recordButton);
        Grid.SetColumn(_holdBox, 1);
        shortcutButtons.Children.Add(_holdBox);
        _shortcutPanel.Children.Add(shortcutButtons);
        _fieldHint.FontSize = 12;
        _fieldHint.Foreground = Ui.Text2;
        _fieldHint.TextWrapping = TextWrapping.Wrap;
        _shortcutPanel.Children.Add(_fieldHint);
        content.Children.Add(_shortcutPanel);

        // Sequence / macro steps panel.
        var recordMacroButton = Ui.StdButton(L.T("mapping.recordMacro"), "\uE7C8");
        var addKeyButton = Ui.StdButton(L.T("mapping.addKey"), "\uE710");
        var addDelayButton = Ui.StdButton(L.T("mapping.addDelay"), "\uE823");
        recordMacroButton.Click += async (_, _) =>
        {
            var steps = await Dialogs.RecordMacroAsync(XamlRoot);
            if (steps == null) return;
            if (steps.Count == 0) { _error = L.T("mapping.emptySteps"); RefreshEditor(); return; }
            foreach (var s in steps) _draft.Steps.Add(s);
            _error = null;
            RefreshEditor();
        };
        addKeyButton.Click += async (_, _) =>
        {
            var dlg = new PaletteDialog(C, XamlRoot, "", keyOnly: true);
            var picked = await dlg.ShowAsync();
            if (picked == null || picked.Kind != ActionKind.Combo || !KeyCombo.IsValid(picked.Keys)) return;
            _draft.Steps.Add(MacroStep.Key(KeyCombo.Parse(picked.Keys).ToDisplayString()));
            _error = null;
            RefreshEditor();
        };
        addDelayButton.Click += async (_, _) =>
        {
            var value = await Dialogs.TextInputAsync(XamlRoot, L.T("dlg.delayTitle"), L.T("dlg.delayLabel"), "200", "200", v =>
            {
                if (!int.TryParse(v, out var ms) || ms < 0 || ms > ActionValidator.MaxDelayMs) return L.T("dlg.delayInvalid");
                return null;
            }, L.T("common.add"));
            if (value == null) return;
            _draft.Steps.Add(MacroStep.Delay(int.Parse(value)));
            _error = null;
            RefreshEditor();
        };
        var stepButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        stepButtons.Children.Add(recordMacroButton);
        stepButtons.Children.Add(addKeyButton);
        stepButtons.Children.Add(addDelayButton);
        _stepsPanel.Children.Add(_stepsList);
        _stepsPanel.Children.Add(stepButtons);
        var repeatRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        repeatRow.Children.Add(new TextBlock { Text = L.T("mapping.repeat"), VerticalAlignment = VerticalAlignment.Center });
        _repeatBox.ValueChanged += (_, _) => { if (!_updating) { _draft.Repeat = Math.Clamp((int)(double.IsNaN(_repeatBox.Value) ? 1 : _repeatBox.Value), 1, 100); RefreshEditor(); } };
        repeatRow.Children.Add(_repeatBox);
        repeatRow.Children.Add(new TextBlock { Text = L.T("mapping.repeatTimes"), VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Text2 });
        _stepsPanel.Children.Add(repeatRow);
        content.Children.Add(_stepsPanel);

        content.Children.Add(_errorText);

        // Footer: reset on the left, accent apply on the right.
        var footer = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 6, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var resetButton = Ui.StdButton(L.T("mapping.clear"));
        resetButton.Click += (_, _) => { _draft = ButtonAction.None(); _error = null; RefreshEditor(); };
        Grid.SetColumn(resetButton, 1);
        footer.Children.Add(resetButton);
        _applyButton = Ui.AccentButton(L.T("mapping.apply"), "\uE73E");
        _applyButton.Click += (_, _) => Apply();
        Grid.SetColumn(_applyButton, 2);
        footer.Children.Add(_applyButton);
        var footerArea = new StackPanel { Spacing = 6, Margin = new Thickness(0, 10, 0, 0) };
        footerArea.Children.Add(footer);

        var hintRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 6, Margin = new Thickness(0, 2, 0, 0) };
        hintRow.Children.Add(Ui.KeyCaps("Ctrl+Enter"));
        hintRow.Children.Add(Ui.Caption(L.T("mapping.apply")));
        footerArea.Children.Add(hintRow);

        scroll.Content = content;
        scroll.Padding = new Thickness(0, 0, 8, 0);
        Grid.SetRow(scroll, 1);
        _editorRoot.Children.Add(scroll);
        Grid.SetRow(footerArea, 2);
        _editorRoot.Children.Add(footerArea);
        editorCard.Child = _editorRoot;
        Grid.SetColumn(editorCard, 1);
        layout.Children.Add(editorCard);

        var emptyCard = Ui.CardBorder(24);
        _emptyHint.Text = L.T("mapping.noProfile");
        _emptyHint.TextWrapping = TextWrapping.Wrap;
        _emptyHint.Foreground = Ui.Text2;
        _emptyHint.TextAlignment = TextAlignment.Center;
        emptyCard.Child = _emptyHint;

        var bodyGrid = new Grid();
        bodyGrid.Children.Add(layout);
        bodyGrid.Children.Add(emptyCard);
        _emptyCard = emptyCard;
        Body.Children.Add(bodyGrid);

        var applyAccel = new KeyboardAccelerator { Key = Windows.System.VirtualKey.Enter, Modifiers = Windows.System.VirtualKeyModifiers.Control };
        applyAccel.Invoked += (_, e) => { e.Handled = true; if (EditorProfile != null) Apply(); };
        layout.KeyboardAccelerators.Add(applyAccel);
    }

    private readonly Border _emptyCard;

    private static TextBlock TextBlock(string text) => new() { Text = text, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text };

    private Profile? EditorProfile => C.Config.FindProfile(_editProfileId) ?? C.EffectiveProfile;

    private static string ButtonTitle(int button)
    {
        if (button >= ButtonCatalog.FirstRaw && button <= ButtonCatalog.LastRaw) return L.F("btn.raw", button - 5);
        return L.T(ButtonCatalog.NameKey(button));
    }

    private static string ButtonKey(int button) => button switch
    {
        ButtonCatalog.X1 => "4",
        ButtonCatalog.X2 => "5",
        ButtonCatalog.Middle => "3",
        ButtonCatalog.WheelUp => "↑",
        ButtonCatalog.WheelDown => "↓",
        ButtonCatalog.TiltLeft => "←",
        ButtonCatalog.TiltRight => "→",
        _ => (button - 5).ToString(),
    };

    private static string ActionSummary(ButtonAction action)
    {
        switch (action.Kind)
        {
            case ActionKind.None: return L.T("mapping.summaryNone");
            case ActionKind.Disabled: return L.T("mapping.summaryDisabled");
            case ActionKind.Combo:
                var suffix = action.Hold ? "" : $" ({L.T("action.tap")})";
                return (action.Keys.Length > 0 ? action.Keys : L.T("action.combo")) + suffix;
            case ActionKind.Sequence:
                var seq = string.Join(" ", action.Steps.Select(s => s.IsDelay ? s.DelayMs + " ms" : s.Keys));
                return L.T("action.sequence") + (seq.Length > 0 ? ": " + seq : "");
            case ActionKind.Macro:
                return L.F("mapping.macroSummary", action.Steps.Count, action.Repeat) + ": " + string.Join(" ", action.Steps.Take(3).Select(s => s.IsDelay ? s.DelayMs + "ms" : s.Keys)) + (action.Steps.Count > 3 ? " ..." : "");
            default:
                return FieldSummary(action);
        }
    }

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

    private void LoadDraft()
    {
        var profile = EditorProfile;
        _draft = profile?.ActionFor(_selected).Clone() ?? ButtonAction.None();
        _error = null;
    }

    public override void Reload()
    {
        if (XamlRoot == null) return;
        if (_editProfileId != null && C.Config.FindProfile(_editProfileId) == null) _editProfileId = null;
        if (EditorProfile == null) _editProfileId = null;
        _updating = true;

        // Profile picker items.
        _profileBox.Items.Clear();
        var profiles = C.Config.Profiles;
        var current = EditorProfile;
        var selectIndex = 0;
        for (var i = 0; i < profiles.Count; i++)
        {
            var p = profiles[i];
            _profileBox.Items.Add(p.Name);
            if (current != null && p.Id == current.Id) selectIndex = i;
        }
        if (_profileBox.Items.Count > 0) _profileBox.SelectedIndex = selectIndex;

        // Button list.
        _list.Items.Clear();
        ListViewItem? selectedItem = null;
        foreach (var (titleKey, buttons) in Sections)
        {
            _list.Items.Add(new TextBlock { Text = L.T(titleKey), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text2, Margin = new Thickness(4, 10, 4, 4) });
            foreach (var b in buttons)
            {
                var action = EditorProfile?.ActionFor(b) ?? ButtonAction.None();
                var row = new Grid { ColumnSpacing = 10, Padding = new Thickness(2, 6, 2, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var badge = new Border
                {
                    Width = 28, Height = 28, CornerRadius = new CornerRadius(4), Background = Ui.Subtle,
                    Child = new TextBlock { Text = ButtonKey(b), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12, Foreground = Ui.Text2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                };
                row.Children.Add(badge);
                var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 0 };
                texts.Children.Add(new TextBlock { Text = ButtonTitle(b), FontSize = 13, Foreground = Ui.Text, TextTrimming = TextTrimming.CharacterEllipsis });
                texts.Children.Add(new TextBlock { Text = ActionSummary(action), FontSize = 11, Foreground = action.Kind == ActionKind.None ? Ui.Text3 : Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis });
                Grid.SetColumn(texts, 1);
                row.Children.Add(texts);
                var item = new ListViewItem { Content = row, Tag = b, Padding = new Thickness(6, 2, 6, 2), MinHeight = 52 };
                _list.Items.Add(item);
                if (b == _selected) selectedItem = item;
            }
        }
        _list.SelectedItem = selectedItem;
        _updating = false;

        LoadDraft();
        RefreshEditor();
    }

    private void OnProfilePicked()
    {
        var profiles = C.Config.Profiles;
        var idx = _profileBox.SelectedIndex;
        if (idx < 0 || idx >= profiles.Count) return;
        var chosen = profiles[idx];
        _editProfileId = chosen.Id == C.EffectiveProfile?.Id ? null : chosen.Id;
        LoadDraft();
        RefreshEditor();
    }

    private void OnModeChanged()
    {
        if (_modeBox.SelectedIndex < 0) return;
        var kind = _modeBox.SelectedIndex switch { 1 => ActionKind.Sequence, 2 => ActionKind.Macro, 3 => ActionKind.Disabled, _ => ActionKind.Combo };
        if (kind == _draft.Kind) return;
        _draft.Kind = kind;
        _error = null;
        if (kind != ActionKind.OpenProgram) _draft.Arguments = "";
        if (kind is not (ActionKind.TypeText or ActionKind.OpenProgram or ActionKind.OpenFolder or ActionKind.OpenUrl)) _draft.Target = "";
        if (kind == ActionKind.Disabled) { _draft.Steps.Clear(); _draft.Keys = ""; }
        RefreshEditor();
    }

    private void RefreshEditor()
    {
        if (_editorRoot == null) return;
        var profile = EditorProfile;
        var available = profile != null;
        _emptyCard.Visibility = available ? Visibility.Collapsed : Visibility.Visible;
        _editorRoot.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        _emptyHint.Text = L.T("mapping.noProfile");
        if (!available) return;

        _updating = true;
        _editorTitle.Text = ButtonTitle(_selected);
        _editorId.Text = "ID " + ButtonKey(_selected);

        if (_modeBox.Items.Count == 0)
            foreach (var s in new[] { L.T("action.combo"), L.T("action.sequence"), L.T("action.macro"), L.T("action.disabled") }) _modeBox.Items.Add(s);
        _modeBox.SelectedIndex = _draft.Kind switch { ActionKind.Sequence => 1, ActionKind.Macro => 2, ActionKind.Disabled => 3, _ => 0 };

        var stepsKind = _draft.Kind is ActionKind.Sequence or ActionKind.Macro;
        _stepsPanel.Visibility = stepsKind ? Visibility.Visible : Visibility.Collapsed;
        _shortcutPanel.Visibility = stepsKind ? Visibility.Collapsed : Visibility.Visible;
        _recordButton.Content = Ui.ButtonContent("\uE70F", L.T("mapping.pressKeys"));
        _recordButton.Visibility = _draft.Kind is ActionKind.Combo or ActionKind.None ? Visibility.Visible : Visibility.Collapsed;
        _holdBox.Visibility = _draft.Kind == ActionKind.Combo ? Visibility.Visible : Visibility.Collapsed;
        _holdBox.SelectedIndex = _draft.Hold ? 0 : 1;

        _fieldHint.Text = _draft.Kind switch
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

        // Action field: keycap chips for shortcuts, plain text for the other kinds, palette hint at the right.
        var fieldGrid = new Grid { ColumnSpacing = 8 };
        fieldGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fieldGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Orientation = Orientation.Horizontal, Spacing = 0 };
        if (_draft.Kind == ActionKind.Combo && _draft.Keys.Length > 0)
            left.Children.Add(Ui.KeyCaps(_draft.Keys));
        else
        {
            var text = _draft.Kind == ActionKind.None ? L.T("palette.fieldHint") : FieldSummary(_draft);
            left.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = _draft.Kind == ActionKind.None ? Ui.Text2 : Ui.Text,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
            });
        }
        fieldGrid.Children.Add(left);
        var hintCaps = Ui.KeyCaps("Ctrl+K");
        Grid.SetColumn(hintCaps, 1);
        fieldGrid.Children.Add(hintCaps);
        _actionButton.Content = fieldGrid;

        if (stepsKind)
        {
            _stepsList.Children.Clear();
            if (_draft.Steps.Count == 0)
                _stepsList.Children.Add(new TextBlock { Text = L.T("mapping.emptySteps"), Foreground = Ui.Text2, FontSize = 12, Margin = new Thickness(4, 6, 4, 6) });
            for (var i = 0; i < _draft.Steps.Count; i++)
            {
                var index = i;
                var step = _draft.Steps[i];
                var row = new Border { Background = Ui.Subtle, CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 6, 6, 6) };
                var g = new Grid { ColumnSpacing = 6 };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                content.Children.Add(new TextBlock { Text = (i + 1).ToString(), FontSize = 11, Foreground = Ui.Text3, VerticalAlignment = VerticalAlignment.Center, MinWidth = 16 });
                if (step.IsDelay)
                    content.Children.Add(new TextBlock { Text = L.F("mapping.stepDelay", step.DelayMs), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12, Foreground = Ui.Text, VerticalAlignment = VerticalAlignment.Center });
                else
                    content.Children.Add(Ui.KeyCaps(step.Keys));
                var body = new Button { Content = content, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0), Padding = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Left };
                body.Click += async (_, _) => await EditStepAsync(index);
                g.Children.Add(body);
                var up = SmallIconButton("\uE74A", L.T("common.up"), index > 0);
                up.Click += (_, _) => { (_draft.Steps[index - 1], _draft.Steps[index]) = (_draft.Steps[index], _draft.Steps[index - 1]); RefreshEditor(); };
                Grid.SetColumn(up, 1); g.Children.Add(up);
                var down = SmallIconButton("\uE74B", L.T("common.down"), index < _draft.Steps.Count - 1);
                down.Click += (_, _) => { (_draft.Steps[index + 1], _draft.Steps[index]) = (_draft.Steps[index], _draft.Steps[index + 1]); RefreshEditor(); };
                Grid.SetColumn(down, 2); g.Children.Add(down);
                var del = SmallIconButton("\uE74D", L.T("common.delete"), true);
                del.Click += (_, _) => { _draft.Steps.RemoveAt(index); RefreshEditor(); };
                Grid.SetColumn(del, 3); g.Children.Add(del);
                row.Child = g;
                _stepsList.Children.Add(row);
            }
            _repeatBox.Value = _draft.Repeat;
        }

        _errorText.Text = _error ?? "";
        _errorText.Visibility = string.IsNullOrEmpty(_error) ? Visibility.Collapsed : Visibility.Visible;
        _updating = false;
    }

    private static Button SmallIconButton(string glyph, string tip, bool enabled) => new()
    {
        Content = new FontIcon { Glyph = glyph, FontSize = 10 },
        Padding = new Thickness(8, 6, 8, 6),
        MinWidth = 30,
        MinHeight = 28,
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
        BorderThickness = new Thickness(0),
        IsEnabled = enabled,
        VerticalAlignment = VerticalAlignment.Center,
        Tag = tip,
    };

    private async Task EditStepAsync(int index)
    {
        if (index < 0 || index >= _draft.Steps.Count) return;
        var step = _draft.Steps[index];
        if (step.IsDelay)
        {
            var value = await Dialogs.TextInputAsync(XamlRoot, L.T("dlg.delayTitle"), L.T("dlg.delayLabel"), step.DelayMs.ToString(), "200", v =>
            {
                if (!int.TryParse(v, out var ms) || ms < 0 || ms > ActionValidator.MaxDelayMs) return L.T("dlg.delayInvalid");
                return null;
            });
            if (value != null) _draft.Steps[index] = MacroStep.Delay(int.Parse(value));
        }
        else
        {
            var dlg = new PaletteDialog(C, XamlRoot, step.Keys, keyOnly: true);
            var picked = await dlg.ShowAsync();
            if (picked != null && picked.Kind == ActionKind.Combo && KeyCombo.IsValid(picked.Keys))
                _draft.Steps[index] = MacroStep.Key(KeyCombo.Parse(picked.Keys).ToDisplayString());
        }
        _error = null;
        RefreshEditor();
    }

    public void OpenPalette(string initialQuery = "")
    {
        if (EditorProfile == null) return;
        _ = OpenPaletteCoreAsync(initialQuery);
    }

    private async Task OpenPaletteCoreAsync(string initialQuery)
    {
        var dlg = new PaletteDialog(C, XamlRoot, initialQuery, keyOnly: false);
        var picked = await dlg.ShowAsync();
        if (picked == null) return;
        ApplyPicked(picked);
    }

    /// <summary>Screenshot hook: opens the palette without blocking and returns the dialog.</summary>
    public PaletteDialog? OpenPalette(string initialQuery, bool direct)
    {
        if (EditorProfile == null) return null;
        var dlg = new PaletteDialog(C, XamlRoot, initialQuery, keyOnly: false);
        _ = dlg.ShowAsync();
        return dlg;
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
        RefreshEditor();
    }

    private void Apply()
    {
        var profile = EditorProfile;
        if (profile == null) return;
        if (_draft.Kind == ActionKind.Combo && string.IsNullOrWhiteSpace(_draft.Keys))
        {
            _error = L.T("mapping.recordingHint");
            RefreshEditor();
            return;
        }
        var errors = ActionValidator.Validate(_draft);
        if (errors.Count > 0)
        {
            _error = errors[0];
            RefreshEditor();
            return;
        }
        profile.SetAction(_selected, _draft.Kind == ActionKind.None ? ButtonAction.None() : _draft.Clone());
        _error = null;
        C.ProfileEdited();
        C.Notify(L.T("mapping.applied"));
        Reload();
    }
}
