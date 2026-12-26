using System.Diagnostics;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Macros;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Base class for borderless, themed modal dialogs.</summary>
public abstract class ThemedDialog : Form
{
    protected readonly AppController Controller;
    protected string HeadingText;
    protected string SubText = "";
    protected MMButton? OkBtn;
    protected MMButton? CancelBtn;
    private bool _drag;
    private Point _dragStart;
    private readonly Theme.OwnerToken _themeToken;

    protected ThemedDialog(AppController controller, string heading, int width, int height)
    {
        Controller = controller;
        HeadingText = heading;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        ClientSize = new Size(width, height);
        BackColor = Theme.Current.Surface;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        _themeToken = Theme.Subscribe(() => { BackColor = Theme.Current.Surface; Invalidate(true); });

        MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { _drag = true; _dragStart = e.Location; } };
        MouseMove += (_, e) => { if (_drag) Location = new Point(Location.X + e.X - _dragStart.X, Location.Y + e.Y - _dragStart.Y); };
        MouseUp += (_, _) => _drag = false;

        CreateParams cp = base.CreateParams;
        cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
    }

    protected void AddButtons(string okText, string cancelText, bool danger = false, int? cancelWidth = null)
    {
        var w = cancelWidth ?? 104;
        OkBtn = new MMButton { Text = okText, Kind = danger ? ButtonKind.Danger : ButtonKind.Primary, Size = new Size(116, 38), Location = new Point(ClientSize.Width - 24 - 116, ClientSize.Height - 58), BackColor = Theme.Current.Surface };
        CancelBtn = new MMButton { Text = cancelText, Kind = ButtonKind.Secondary, Size = new Size(w, 38), Location = new Point(ClientSize.Width - 24 - 116 - 10 - w, ClientSize.Height - 58), BackColor = Theme.Current.Surface };
        OkBtn.Click += (_, _) => OnAccept();
        CancelBtn.Click += (_, _) => OnCancel();
        Controls.Add(OkBtn);
        Controls.Add(CancelBtn);
        OkBtn.ApplyTheme();
        CancelBtn.ApplyTheme();
    }

    protected virtual void OnAccept() { }
    protected virtual void OnCancel() { DialogResult = DialogResult.Cancel; Close(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) { e.Handled = true; OnCancel(); }
        else if (e.KeyCode == Keys.Enter && !e.Shift && ActiveControl is not MMTextBox) { e.Handled = true; OnAccept(); }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _themeToken.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Surface);
        Ui.StrokeRound(g, pal.Border, 1f, new RectangleF(0.5f, 0.5f, ClientSize.Width - 1, ClientSize.Height - 1), 0);
        Ui.Text(g, HeadingText, Ui.H3, pal.Text, 24, 20, ClientSize.Width - 48, 26);
        if (!string.IsNullOrEmpty(SubText))
        {
            Ui.Text(g, SubText, Ui.Small, pal.Muted, new Rectangle(24, 48, ClientSize.Width - 48, 38), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>Single line text prompt with validation.</summary>
public sealed class TextInputDialog : ThemedDialog
{
    private readonly MMTextBox _box;
    private readonly Label _error;
    private readonly Func<string, string?> _validate;
    public string Result { get; private set; } = "";

    public TextInputDialog(AppController controller, string heading, string subText, string label, string initial, string placeholder, Func<string, string?> validate, string? okText = null)
        : base(controller, heading, 460, 230)
    {
        SubText = "";
        _validate = validate;
        Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Theme.Current.Muted, Font = Ui.SmallSemi, BackColor = Color.Transparent, Location = new Point(24, 70) });
        _box = new MMTextBox { Value = initial, Placeholder = placeholder, Location = new Point(24, 94), Size = new Size(412, 42), BackColor = Theme.Current.Surface };
        _box.ApplyTheme();
        _box.ValueChanged += (_, _) => { _error!.Text = ""; };
        Controls.Add(_box);
        _error = new Label { Text = "", AutoSize = false, ForeColor = Theme.Current.Danger, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 142), Size = new Size(412, 20) };
        Controls.Add(_error);
        AddButtons(okText ?? L.T("common.save"), L.T("common.cancel"));
        Shown += (_, _) => { _box.SelectAll(); FocusBox(); };
    }

    private void FocusBox()
    {
        foreach (Control c in _box.Controls) if (c is TextBox tb) { tb.Focus(); tb.SelectAll(); }
    }

    protected override void OnAccept()
    {
        var value = _box.Value.Trim();
        var error = _validate(value);
        if (error != null)
        {
            _error.Text = error;
            FocusBox();
            return;
        }
        Result = value;
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Info or confirm dialog.</summary>
public sealed class ConfirmDialog : ThemedDialog
{
    private readonly string _message;
    private readonly bool _justOk;

    private ConfirmDialog(AppController controller, string heading, string message, string okText, string? cancelText, bool danger, bool justOk)
        : base(controller, heading, 460, 200)
    {
        _message = message;
        _justOk = justOk;
        SubText = "";
        if (cancelText == null) AddButtons(okText, "", danger);
        else AddButtons(okText, cancelText, danger);
        if (CancelBtn != null) CancelBtn.Visible = !justOk;
        if (justOk && OkBtn != null) { CancelBtn!.Visible = false; }
    }

    public static bool Ask(AppController controller, string heading, string message, string okText, string cancelText, bool danger = false)
    {
        using var dlg = new ConfirmDialog(controller, heading, message, okText, cancelText, danger, false);
        return dlg.ShowDialog(controller.FindOwner()) == DialogResult.OK;
    }

    public static void Info(AppController controller, string heading, string message)
    {
        using var dlg = new ConfirmDialog(controller, heading, message, L.T("common.ok"), null, false, true);
        dlg.ShowDialog(controller.FindOwner());
    }

    protected override void OnAccept()
    {
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnCancel()
    {
        DialogResult = _justOk ? DialogResult.OK : DialogResult.Cancel;
        Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var pal = Theme.Current;
        var g = e.Graphics;
        Ui.Text(g, _message, Ui.Body, pal.Muted, new Rectangle(24, 62, ClientSize.Width - 48, ClientSize.Height - 62 - 76), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
    }
}

/// <summary>Records one shortcut from the keyboard: hold the keys, release all to accept.</summary>
public sealed class ComboCaptureDialog : ThemedDialog
{
    private readonly KeyboardCaptureService _capture = new();
    private readonly List<int> _pressedOrder = new();
    private readonly HashSet<int> _down = new();
    private readonly bool _allowClear;
    private readonly string _hint;
    private readonly Label _status;
    private bool _anythingPressed;
    private string _preview = "";

    public string Result { get; private set; } = "";

    public ComboCaptureDialog(AppController controller, string heading, string hint, bool allowClear = false)
        : base(controller, heading, 500, 240)
    {
        SubText = "";
        _allowClear = allowClear;
        _hint = hint;
        _status = new Label { Text = L.T("capture.waiting"), AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 176), Size = new Size(300, 22) };
        Controls.Add(_status);
        AddButtons(L.T("common.save"), L.T("common.cancel"));
        Shown += (_, _) =>
        {
            _capture.KeyEvent += OnKeyEvent;
            if (!_capture.Start()) { _status.Text = _capture.LastError ?? "Keyboard capture failed."; }
            ActiveControl = null;
        };
        FormClosed += (_, _) => { _capture.KeyEvent -= OnKeyEvent; _capture.Dispose(); };
    }

    private void OnKeyEvent(int vk, bool isDown)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(new Action(() => HandleKey(vk, isDown)));
    }

    private void HandleKey(int vk, bool isDown)
    {
        if (isDown)
        {
            if (vk == 0x1B) { OnCancel(); return; }
            if (vk == 0x08 && _allowClear && _down.Count == 0) { Result = ""; DialogResult = DialogResult.OK; Close(); return; }
            _anythingPressed = true;
            if (_down.Add(vk)) _pressedOrder.Add(vk);
        }
        else
        {
            _down.Remove(vk);
            if (_down.Count == 0 && _anythingPressed)
            {
                _anythingPressed = false;
                var text = BuildComboText(_pressedOrder);
                if (text.Length == 0)
                {
                    _status.Text = L.T("capture.modifierOnly");
                    _pressedOrder.Clear();
                    _preview = "";
                    Invalidate();
                    return;
                }
                _preview = text;
                Invalidate();
                Result = text;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
        }

        _preview = BuildLiveText();
        _status.Text = _preview.Length > 0 && _down.Count == 0 ? L.T("capture.modifierOnly") : "";
        Invalidate();
    }

    private static string BuildComboText(IEnumerable<int> ordered)
    {
        var mods = KeyModifiers.None;
        var mainVk = 0;
        foreach (var vk in ordered)
        {
            var m = KeyCatalog.ModifierForVirtualKey(vk);
            if (m != KeyModifiers.None) mods |= m;
            else mainVk = vk;
        }
        if (mainVk == 0) return "";
        // Reuse the parser so capture and typing accept exactly the same combos.
        if (!KeyCombo.TryParse(KeyCatalog.NameFromVirtualKey(mainVk), out var mainCombo, out _)) return "";
        var withMods = new KeyCombo(mods | mainCombo.Modifiers, mainCombo.VirtualKey, mainCombo.KeyName);
        return withMods.ToDisplayString();
    }

    private string BuildLiveText()
    {
        var mods = KeyModifiers.None;
        var mainVk = 0;
        foreach (var vk in _pressedOrder.Where(_down.Contains))
        {
            var m = KeyCatalog.ModifierForVirtualKey(vk);
            if (m != KeyModifiers.None) mods |= m;
            else mainVk = vk;
        }
        var parts = new List<string>();
        if (mods.HasFlag(KeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (mods.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (mods.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (mods.HasFlag(KeyModifiers.Win)) parts.Add("Win");
        if (mainVk != 0) parts.Add(KeyCatalog.NameFromVirtualKey(mainVk));
        return string.Join("+", parts);
    }

    protected override void OnAccept()
    {
        if (!KeyCombo.TryParse(_preview, out var combo, out _)) return;
        Result = combo.ToDisplayString();
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var pal = Theme.Current;
        Ui.Text(g, _hint, Ui.Small, pal.Muted, new Rectangle(24, 52, ClientSize.Width - 48, 40), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        var box = new RectangleF(24, 96, ClientSize.Width - 48, 68);
        Ui.FillRound(g, pal.Surface2, box, 14);
        Ui.StrokeRound(g, _down.Count > 0 ? pal.Primary : pal.Border, _down.Count > 0 ? 1.6f : 1f, box, 14);

        if (_preview.Length == 0)
        {
            Ui.Text(g, L.T("capture.waiting"), Ui.BodySemi, pal.Muted, new Rectangle(44, 96, ClientSize.Width - 88, 68), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        var parts = Ui.SplitKeys(_preview);
        var x = 42f;
        foreach (var part in parts)
        {
            var isMain = !KeyCatalog.TryParseModifier(part, out _);
            var w = Math.Max(34f, Ui.Measure(part, Ui.MonoSemi).Width + 22f);
            var chip = new RectangleF(x, 116, w, 28);
            Ui.FillRound(g, isMain ? pal.AccentSoft : pal.Surface, chip, 8);
            Ui.StrokeRound(g, isMain ? Theme.Alpha(pal.Accent, 120) : pal.Border, 1f, chip, 8);
            Ui.Text(g, part, Ui.MonoSemi, isMain ? pal.Accent : pal.Text, new Rectangle((int)chip.X, (int)chip.Y, (int)chip.Width, (int)chip.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            x += w + 8;
        }
    }
}

/// <summary>Records keys (with timing) into macro steps until Stop is pressed.</summary>
public sealed class MacroRecordDialog : ThemedDialog
{
    private readonly KeyboardCaptureService _capture = new();
    private readonly MacroRecorder _recorder = new();
    private readonly Stopwatch _watch = new();
    private readonly System.Windows.Forms.Timer _uiTimer = new() { Interval = 100 };
    private readonly Label _status;
    public List<MacroStep> Steps { get; private set; } = new();

    public MacroRecordDialog(AppController controller)
        : base(controller, L.T("mapping.recordMacro"), 520, 250)
    {
        _status = new Label { Text = "", AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 178), Size = new Size(340, 22) };
        Controls.Add(_status);
        AddButtons(L.T("mapping.stopRecording"), L.T("common.cancel"));
        OkBtn!.Size = new Size(150, 38);
        OkBtn.Location = new Point(ClientSize.Width - 24 - 150, ClientSize.Height - 58);
        CancelBtn!.Location = new Point(OkBtn.Location.X - 10 - CancelBtn.Width, ClientSize.Height - 58);
        OkBtn.Kind = ButtonKind.Primary;

        Shown += (_, _) =>
        {
            _watch.Start();
            _recorder.Start();
            _capture.KeyEvent += OnKey;
            if (!_capture.Start()) _status.Text = _capture.LastError ?? "Keyboard capture failed.";
            _uiTimer.Tick += (_, _) => UpdateStatus();
            _uiTimer.Start();
        };
        FormClosed += (_, _) =>
        {
            _uiTimer.Stop();
            _uiTimer.Dispose();
            _capture.KeyEvent -= OnKey;
            _capture.Dispose();
        };
    }

    private void OnKey(int vk, bool isDown)
    {
        if (IsDisposed) return;
        // Esc cancels the recording, F12 stops and keeps what was recorded. Neither key becomes a step.
        if (vk == 0x1B) { if (isDown && IsHandleCreated) BeginInvoke(new Action(OnCancel)); return; }
        if (vk == 0x7B) { if (isDown && IsHandleCreated) BeginInvoke(new Action(OnAccept)); return; }
        var ms = _watch.Elapsed.TotalMilliseconds;
        _recorder.KeyEvent(vk, isDown, ms);
        if (IsHandleCreated) BeginInvoke(new Action(UpdateStatus));
    }

    private void UpdateStatus()
    {
        _status.Text = L.F("mapping.recordStatus", _recorder.Steps.Count, _watch.Elapsed.TotalSeconds);
        Invalidate();
    }

    protected override void OnAccept()
    {
        _capture.Stop();
        Steps = _recorder.Finish();
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnCancel()
    {
        _recorder.Finish();
        DialogResult = DialogResult.Cancel;
        Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var pal = Theme.Current;
        Ui.Text(g, L.T("mapping.recordingMacro"), Ui.Small, pal.Muted, new Rectangle(24, 52, ClientSize.Width - 48, 44), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        var box = new RectangleF(24, 106, ClientSize.Width - 48, 58);
        Ui.FillRound(g, pal.Surface2, box, 14);
        Ui.StrokeRound(g, Theme.Alpha(pal.Danger, 150), 1.5f, box, 14);
        var pulse = (float)((Math.Sin(Environment.TickCount64 / 300.0) + 1) / 2);
        using (var b = new SolidBrush(Theme.Alpha(pal.Danger, (int)(110 + pulse * 145))))
            g.FillEllipse(b, 42, 106 + 29 - 6, 12, 12);
        var lines = string.Join("  ", _recorder.Steps.TakeLast(4).Select(s => s.IsDelay ? $"⏸ {s.DelayMs}ms" : s.Keys));
        Ui.Text(g, lines.Length > 0 ? lines : L.T("mapping.recordingMacro"), Ui.Mono, lines.Length > 0 ? pal.Text : pal.Muted, new Rectangle(66, 106, ClientSize.Width - 96, 58), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Picks a running app or lets the user type a process name.</summary>
public sealed class LinkAppDialog : ThemedDialog
{
    private readonly MMTextBox _box;
    private readonly Label _error;
    private readonly ListBox _list;
    private readonly string _profileId;
    public string Result { get; private set; } = "";

    public LinkAppDialog(AppController controller, string profileId, string profileName)
        : base(controller, L.F("profiles.pickAppTitle", profileName), 480, 430)
    {
        _profileId = profileId;
        SubText = "";
        Controls.Add(new Label { Text = L.T("profiles.pickAppHint"), AutoSize = true, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 56) });
        _box = new MMTextBox { Placeholder = L.T("profiles.appPlaceholder"), Location = new Point(24, 82), Size = new Size(432, 40), BackColor = Theme.Current.Surface };
        _box.ApplyTheme();
        Controls.Add(_box);
        _error = new Label { Text = "", AutoSize = false, ForeColor = Theme.Current.Danger, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 126), Size = new Size(432, 18) };
        Controls.Add(_error);

        _list = new ListBox
        {
            Location = new Point(24, 168),
            Size = new Size(432, 172),
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Current.Surface2,
            ForeColor = Theme.Current.Text,
            Font = Ui.Small,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 30,
        };
        _list.DrawItem += DrawListItem;
        _list.SelectedIndexChanged += (_, _) =>
        {
            if (_list.SelectedItem is string app) { _box.Value = app; _error.Text = ""; }
        };
        _list.DoubleClick += (_, _) => OnAccept();
        Controls.Add(_list);
        IconButton refresh = new() { Icon = IconKind.Refresh, Size = new Size(32, 32), Location = new Point(432, 128), BackColor = Theme.Current.Surface, IconColor = Theme.Current.Muted, Pill = true };
        refresh.Click += (_, _) => Populate();
        Controls.Add(refresh);

        AddButtons(L.T("profiles.link"), L.T("common.cancel"), cancelWidth: 96);
        Shown += (_, _) => { Populate(); _box.SelectAll(); foreach (Control c in _box.Controls) if (c is TextBox tb) tb.Focus(); };
    }

    private void DrawListItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var pal = Theme.Current;
        var g = e.Graphics;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using (var bg = new SolidBrush(selected ? pal.PrimarySoft : pal.Surface2)) g.FillRectangle(bg, e.Bounds);
        var text = _list.Items[e.Index]?.ToString() ?? "";
        Ui.Text(g, text, selected ? Ui.SmallSemi : Ui.Small, selected ? pal.Text : pal.Muted, new Rectangle(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 24, e.Bounds.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    private void Populate()
    {
        _list.Items.Clear();
        var own = Process.GetCurrentProcess().ProcessName;
        try
        {
            var apps = Process.GetProcesses()
                .Where(p => p.Id != Environment.ProcessId && p.MainWindowHandle != IntPtr.Zero && !string.IsNullOrWhiteSpace(p.MainWindowTitle))
                .Select(p => p.ProcessName + ".exe")
                .Where(n => !string.Equals(n, own + ".exe", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            foreach (var a in apps) _list.Items.Add(a);
        }
        catch
        {
            // listing running apps is optional
        }
    }

    protected override void OnAccept()
    {
        var value = _box.Value.Trim();
        if (!MouseMaster.Core.AppMatching.AppMatcher.IsUsable(value))
        {
            _error.Text = L.T("profiles.appInvalid");
            return;
        }
        var clean = MouseMaster.Core.AppMatching.AppMatcher.Clean(value);
        var profile = Controller.Config.FindProfile(_profileId);
        if (profile != null && profile.Apps.Any(a => MouseMaster.Core.AppMatching.AppMatcher.Matches(a, clean)))
        {
            _error.Text = L.T("profiles.appExists");
            return;
        }
        Result = clean;
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Lets the user pick one entry from a short list (used to choose the profile to edit).</summary>
public sealed class ChoiceDialog : ThemedDialog
{
    private readonly List<(string Text, string? Sub)> _items;
    private readonly ListBox _list;
    public int SelectedIndex { get; private set; }

    public ChoiceDialog(AppController controller, string heading, string hint, IReadOnlyList<(string Text, string? Sub)> items, int selectedIndex)
        : base(controller, heading, 460, 400)
    {
        _items = items.ToList();
        SelectedIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, _items.Count - 1));
        SubText = "";
        Controls.Add(new Label { Text = hint, AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 52), Size = new Size(412, 36) });
        _list = new ListBox
        {
            Location = new Point(24, 96),
            Size = new Size(412, 232),
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Current.Surface2,
            ForeColor = Theme.Current.Text,
            Font = Ui.Small,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 40,
        };
        _list.DrawItem += DrawItem;
        _list.DoubleClick += (_, _) => OnAccept();
        foreach (var it in _items) _list.Items.Add(it.Text);
        if (_list.Items.Count > 0) _list.SelectedIndex = SelectedIndex;
        Controls.Add(_list);
        AddButtons(L.T("common.select"), L.T("common.cancel"), cancelWidth: 96);
        Shown += (_, _) => _list.Focus();
    }

    private void DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var pal = Theme.Current;
        var g = e.Graphics;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using (var bg = new SolidBrush(selected ? pal.PrimarySoft : pal.Surface2)) g.FillRectangle(bg, e.Bounds);
        Ui.Prepare(g);
        var item = _items[e.Index];
        Ui.Text(g, item.Text, selected ? Ui.SmallSemi : Ui.Small, selected ? pal.Text : pal.Muted, new Rectangle(e.Bounds.X + 12, e.Bounds.Y + (item.Sub != null ? 4 : 0), e.Bounds.Width - 24, item.Sub != null ? 18 : e.Bounds.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        if (item.Sub != null)
            Ui.Text(g, item.Sub, Ui.Caption, pal.Muted, new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 21, e.Bounds.Width - 24, 16), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    protected override void OnAccept()
    {
        if (_list.SelectedIndex < 0) return;
        SelectedIndex = _list.SelectedIndex;
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Small helper to find the top-most window of the app for centering dialogs.</summary>
public static class ControllerExtensions
{
    public static IWin32Window? FindOwner(this AppController controller)
    {
        foreach (Form f in Application.OpenForms)
            if (f.Visible && f is not ThemedDialog) return f;
        return Form.ActiveForm ?? (Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null);
    }
}
