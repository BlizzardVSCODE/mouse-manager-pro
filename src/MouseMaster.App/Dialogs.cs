using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Macros;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Base class for borderless, themed modal dialogs (Bench: surface, hairline, 8 px radius, key hints).</summary>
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

    protected const int Margin = 24;
    protected const int FooterGap = 20;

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
        AccessibleName = heading;
        _themeToken = Theme.Subscribe(() =>
        {
            BackColor = Theme.Current.Surface;
            RecolorControls();
            Invalidate(true);
        });

        MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { _drag = true; _dragStart = e.Location; } };
        MouseMove += (_, e) => { if (_drag) Location = new Point(Location.X + e.X - _dragStart.X, Location.Y + e.Y - _dragStart.Y); };
        MouseUp += (_, _) => _drag = false;

        CreateParams cp = base.CreateParams;
        cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            var pref = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(Handle, 33, ref pref, sizeof(int));
        }
        catch { /* older Windows builds */ }
    }

    private static int ButtonWidth(string text) => Math.Max(88, Ui.Measure(text, Ui.SmallSemi).Width + 30);

    protected void AddButtons(string okText, string cancelText, bool danger = false, int? cancelWidth = null)
    {
        var h = Space.ControlH;
        var okW = ButtonWidth(okText);
        var y = ClientSize.Height - FooterGap - h;
        OkBtn = new MMButton
        {
            Text = okText,
            Kind = danger ? ButtonKind.Danger : ButtonKind.Primary,
            Size = new Size(okW, h),
            Location = new Point(ClientSize.Width - Margin - okW, y),
            BackColor = Theme.Current.Surface,
        };
        Controls.Add(OkBtn);
        OkBtn.ApplyTheme();
        if (!string.IsNullOrEmpty(cancelText))
        {
            var canW = cancelWidth ?? ButtonWidth(cancelText);
            CancelBtn = new MMButton
            {
                Text = cancelText,
                Kind = ButtonKind.Secondary,
                Size = new Size(canW, h),
                Location = new Point(OkBtn.Left - 8 - canW, y),
                BackColor = Theme.Current.Surface,
            };
            CancelBtn.Click += (_, _) => OnCancel();
            Controls.Add(CancelBtn);
            CancelBtn.ApplyTheme();
        }
        OkBtn.Click += (_, _) => OnAccept();
    }

    protected virtual void OnAccept() { }
    protected virtual void OnCancel() { DialogResult = DialogResult.Cancel; Close(); }

    /// <summary>True when one of the text inputs inside this dialog has the keyboard focus.</summary>
    protected bool IsTextInputFocused() => HasFocusedTextBox(this);

    private static bool HasFocusedTextBox(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is TextBox tb && tb.Focused) return true;
            if (HasFocusedTextBox(c)) return true;
        }
        return false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) { e.Handled = true; OnCancel(); return; }
        if (e.KeyCode != Keys.Enter || e.Shift || e.Alt) return;
        // A focused button handles Enter itself; a text field keeps Enter as text input.
        if (ActiveControl is MMButton || IsTextInputFocused()) return;
        e.Handled = true;
        OnAccept();
    }

    /// <summary>Re-applies palette colours to hosted WinForms controls after a theme change.</summary>
    protected virtual void RecolorControls()
    {
        var pal = Theme.Current;
        foreach (Control c in Controls)
        {
            if (c is Label l) l.ForeColor = Equals(l.Tag, "error") ? pal.Danger : pal.Muted;
            else if (c is ListBox lb) { lb.BackColor = pal.Surface; lb.ForeColor = pal.Text; lb.Invalidate(); }
            else if (c is MMTextBox box) box.ApplyTheme();
            else if (c is IconButton ib) { ib.IconColor = pal.Muted; ib.BackColor = pal.Surface; ib.Invalidate(); }
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _themeToken.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>Draws the heading and, if present, the sub text. Returns the y below the heading block.</summary>
    private int PaintHead(Graphics g, Palette pal)
    {
        Ui.Text(g, HeadingText, Ui.H2, pal.Text, Margin, 20, ClientSize.Width - Margin * 2, 26);
        if (!string.IsNullOrEmpty(SubText))
        {
            Ui.Text(g, SubText, Ui.Small, pal.Muted, new Rectangle(Margin, 48, ClientSize.Width - Margin * 2, 36), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            return 84;
        }
        return 52;
    }

    private void PaintKeyHints(Graphics g, Palette pal)
    {
        if (OkBtn == null) return;
        var y = OkBtn.Top + (OkBtn.Height - 20) / 2;
        var limit = (CancelBtn != null && CancelBtn.Visible ? CancelBtn.Left : OkBtn.Left) - KeyHintLayout.ButtonGap;
        var x = Margin;
        var itemGap = 12;

        // Each hint is measured at its real caption width (English and German) and drawn fully inside
        // the free space left of the buttons. A hint that does not fit is hidden instead of clipped.
        void Hint(string shortcut, string caption)
        {
            var chipWidths = Ui.SplitKeys(shortcut).Select(Ui.KeyCapWidth).ToArray();
            var captionW = caption.Length > 0 ? Ui.Measure(caption, Ui.Caption).Width + 2 : 0;
            var w = KeyHintLayout.TotalWidth(chipWidths, captionW);
            var gap = x > Margin ? itemGap : 0;
            if (!KeyHintLayout.FitsAt(x, gap, w, limit)) return;
            x += gap;
            Ui.DrawKeyCaps(g, shortcut, x, y, pal.Muted);
            if (captionW > 0)
            {
                var captionX = x + Ui.KeyCapsWidth(shortcut) + KeyHintLayout.CaptionGap;
                Ui.Text(g, caption, Ui.Caption, pal.Muted, new Rectangle(captionX, y, captionW, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            x += w;
        }

        if (CancelBtn != null && CancelBtn.Visible) Hint("Esc", L.T("common.cancel"));
        Hint("Enter", L.T("common.ok"));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(pal.Surface);
        // Hairline frame, square: the DWM rounds the window corners on Windows 11.
        using (var pen = new Pen(pal.StrongBorder, 1f)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        PaintHead(g, pal);
        PaintKeyHints(g, pal);
    }
}

/// <summary>Single line text prompt with validation.</summary>
public sealed class TextInputDialog : ThemedDialog
{
    private readonly MMTextBox _box;
    private readonly Label _label;
    private readonly Label _error;
    private readonly Func<string, string?> _validate;
    public string Result { get; private set; } = "";

    public TextInputDialog(AppController controller, string heading, string subText, string label, string initial, string placeholder, Func<string, string?> validate, string? okText = null)
        : base(controller, heading, 460, 226)
    {
        SubText = "";
        _validate = validate;
        _label = new Label { Text = label, AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 60), Size = new Size(412, 18) };
        Controls.Add(_label);
        _box = new MMTextBox { Value = initial, Placeholder = placeholder, Location = new Point(24, 82), Size = new Size(412, Space.ControlH), BackColor = Theme.Current.Surface, AccessibleName = label, Text = label };
        _box.ApplyTheme();
        _box.ValueChanged += (_, _) => { _error!.Text = ""; };
        Controls.Add(_box);
        _error = new Label { Text = "", AutoSize = false, ForeColor = Theme.Current.Danger, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 120), Size = new Size(412, 18), Tag = "error" };
        Controls.Add(_error);
        AddButtons(okText ?? L.T("common.save"), L.T("common.cancel"));
        Shown += (_, _) => { _box.SelectAll(); _box.FocusInput(); };
    }

    protected override void OnAccept()
    {
        var value = _box.Value.Trim();
        var error = _validate(value);
        if (error != null)
        {
            _error.Text = error;
            _box.FocusInput();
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
        AddButtons(okText, cancelText ?? "", danger);
        if (justOk && CancelBtn != null) CancelBtn.Visible = false;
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
        var bottom = (OkBtn != null ? OkBtn.Top : ClientSize.Height - FooterGap) - 12;
        Ui.Text(g, _message, Ui.Body, pal.Text, new Rectangle(Margin, 56, ClientSize.Width - Margin * 2, Math.Max(20, bottom - 56)), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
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
        : base(controller, heading, 500, 244)
    {
        SubText = "";
        _allowClear = allowClear;
        _hint = hint;
        _status = new Label { Text = L.T("capture.waiting"), AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 162), Size = new Size(440, 20) };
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

    protected override void RecolorControls()
    {
        base.RecolorControls();
        if (_status != null) _status.ForeColor = Theme.Current.Muted;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var pal = Theme.Current;
        Ui.Text(g, _hint, Ui.Small, pal.Muted, new Rectangle(Margin, 52, ClientSize.Width - Margin * 2, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        var active = _down.Count > 0;
        var box = new RectangleF(Margin + 0.5f, 96.5f, ClientSize.Width - Margin * 2 - 1f, 55f);
        Ui.FillRound(g, pal.Surface2, box, Space.Radius);
        Ui.StrokeRound(g, active ? pal.Primary : pal.StrongBorder, active ? 1.5f : 1f, box, Space.Radius);

        if (_preview.Length == 0)
        {
            Ui.Text(g, L.T("capture.waiting"), Ui.Small, pal.Muted, new Rectangle(Margin + 14, 96, ClientSize.Width - Margin * 2 - 28, 55), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        var parts = Ui.SplitKeys(_preview);
        var x = (float)Margin + 14f;
        foreach (var part in parts)
        {
            var isMain = !KeyCatalog.TryParseModifier(part, out _);
            var w = Math.Max(30f, Ui.Measure(part, Ui.MonoSemi).Width + 18f);
            var chip = new RectangleF(x, 110.5f, w, 26f);
            if (isMain)
            {
                Ui.FillRound(g, pal.PrimarySoft, chip, 4);
                Ui.StrokeRound(g, pal.Primary, 1f, chip, 4);
            }
            else
            {
                Ui.FillRound(g, pal.Surface, chip, 4);
                Ui.StrokeRound(g, pal.StrongBorder, 1f, chip, 4);
            }
            Ui.Text(g, part, Ui.MonoSemi, isMain ? pal.Primary : pal.Text, new Rectangle((int)chip.X, (int)chip.Y, (int)chip.Width, (int)chip.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            x += w + 6;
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
        : base(controller, L.T("mapping.recordMacro"), 520, 256)
    {
        SubText = "";
        _status = new Label { Text = "", AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 164), Size = new Size(440, 20) };
        Controls.Add(_status);
        AddButtons(L.T("mapping.stopRecording"), L.T("common.cancel"));

        Shown += (_, _) =>
        {
            _watch.Start();
            _recorder.Start();
            _capture.KeyEvent += OnKey;
            if (!_capture.Start()) _status.Text = _capture.LastError ?? "Keyboard capture failed.";
            _uiTimer.Tick += (_, _) => UpdateStatus();
            _uiTimer.Start();
            ActiveControl = null;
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

    protected override void RecolorControls()
    {
        base.RecolorControls();
        if (_status != null) _status.ForeColor = Theme.Current.Muted;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var pal = Theme.Current;
        Ui.Text(g, L.T("mapping.recordingMacro"), Ui.Small, pal.Muted, new Rectangle(Margin, 52, ClientSize.Width - Margin * 2, 34), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        var box = new RectangleF(Margin + 0.5f, 98.5f, ClientSize.Width - Margin * 2 - 1f, 49f);
        Ui.FillRound(g, pal.Surface2, box, Space.Radius);
        Ui.StrokeRound(g, Theme.Alpha(pal.Danger, 200), 1f, box, Space.Radius);
        // Recording lamp: small steady dot in the danger colour, no glow.
        using (var b = new SolidBrush(pal.Danger))
            g.FillEllipse(b, Margin + 14, 118, 9, 9);
        var lines = string.Join("   ", _recorder.Steps.TakeLast(4).Select(s => s.IsDelay ? $"wait {s.DelayMs} ms" : s.Keys));
        Ui.Text(g, lines.Length > 0 ? lines : L.T("mapping.recordingMacro"), Ui.Mono, lines.Length > 0 ? pal.Text : pal.Muted, new Rectangle(Margin + 34, 98, ClientSize.Width - Margin * 2 - 48, 49), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Picks a running app or lets the user type a process name.</summary>
public sealed class LinkAppDialog : ThemedDialog
{
    private readonly MMTextBox _box;
    private readonly Label _hint;
    private readonly Label _error;
    private readonly Card _listCard;
    private readonly ListBox _list;
    private readonly IconButton _refresh;
    private readonly string _profileId;
    public string Result { get; private set; } = "";

    public LinkAppDialog(AppController controller, string profileId, string profileName)
        : base(controller, L.F("profiles.pickAppTitle", profileName), 480, 404)
    {
        _profileId = profileId;
        SubText = "";
        _hint = new Label { Text = L.T("profiles.pickAppHint"), AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 52), Size = new Size(432, 18) };
        Controls.Add(_hint);
        _box = new MMTextBox { Placeholder = L.T("profiles.appPlaceholder"), Location = new Point(24, 76), Size = new Size(392, Space.ControlH), BackColor = Theme.Current.Surface, AccessibleName = L.T("profiles.appPlaceholder"), Text = L.T("profiles.appPlaceholder") };
        _box.ApplyTheme();
        Controls.Add(_box);
        _refresh = new IconButton { Icon = IconKind.Refresh, Size = new Size(32, 32), Location = new Point(424, 77), BackColor = Theme.Current.Surface, IconColor = Theme.Current.Muted, Radius = Space.Radius };
        _refresh.Click += (_, _) => Populate();
        Controls.Add(_refresh);
        _error = new Label { Text = "", AutoSize = false, ForeColor = Theme.Current.Danger, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 116), Size = new Size(432, 18), Tag = "error" };
        Controls.Add(_error);

        _listCard = new Card { Location = new Point(24, 142), Size = new Size(432, 194), BackColor = Theme.Current.Surface };
        Controls.Add(_listCard);
        _list = new ListBox
        {
            Location = new Point(5, 4),
            Size = new Size(422, 186),
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Current.Surface,
            ForeColor = Theme.Current.Text,
            Font = Ui.Small,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 28,
        };
        _list.DrawItem += DrawListItem;
        _list.SelectedIndexChanged += (_, _) =>
        {
            if (_list.SelectedItem is string app) { _box.Value = app; _error.Text = ""; }
        };
        _list.DoubleClick += (_, _) => OnAccept();
        _listCard.Controls.Add(_list);

        AddButtons(L.T("profiles.link"), L.T("common.cancel"));
        Shown += (_, _) => { Populate(); _box.SelectAll(); _box.FocusInput(); };
    }

    protected override void RecolorControls()
    {
        base.RecolorControls();
        var pal = Theme.Current;
        if (_hint != null) _hint.ForeColor = pal.Muted;
        if (_listCard != null) _listCard.BackColor = pal.Surface;
        if (_refresh != null) _refresh.BackColor = pal.Surface;
    }

    private void DrawListItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var pal = Theme.Current;
        var g = e.Graphics;
        Ui.Prepare(g);
        var selected = (e.State & DrawItemState.Selected) != 0;
        var row = new RectangleF(e.Bounds.X, e.Bounds.Y, e.Bounds.Width, e.Bounds.Height);
        using (var bg = new SolidBrush(selected ? pal.Surface2 : pal.Surface)) g.FillRectangle(bg, e.Bounds);
        if (selected) Ui.FillRound(g, pal.Primary, new RectangleF(row.X + 4, row.Y + (row.Height - 14) / 2f, 2.5f, 14), 1.25f);
        var text = _list.Items[e.Index]?.ToString() ?? "";
        Ui.Text(g, text, selected ? Ui.SmallSemi : Ui.Small, selected ? pal.Text : pal.Muted, new Rectangle(e.Bounds.X + 14, e.Bounds.Y, e.Bounds.Width - 26, e.Bounds.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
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
    private readonly Label _hint;
    private readonly Card _listCard;
    private readonly ListBox _list;
    public int SelectedIndex { get; private set; }

    public ChoiceDialog(AppController controller, string heading, string hint, IReadOnlyList<(string Text, string? Sub)> items, int selectedIndex)
        : base(controller, heading, 460, 400)
    {
        _items = items.ToList();
        SelectedIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, _items.Count - 1));
        SubText = "";
        _hint = new Label { Text = hint, AutoSize = false, ForeColor = Theme.Current.Muted, Font = Ui.Small, BackColor = Color.Transparent, Location = new Point(24, 52), Size = new Size(412, 34) };
        Controls.Add(_hint);
        _listCard = new Card { Location = new Point(24, 92), Size = new Size(412, 224), BackColor = Theme.Current.Surface };
        Controls.Add(_listCard);
        _list = new ListBox
        {
            Location = new Point(5, 4),
            Size = new Size(402, 216),
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Current.Surface,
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
        _listCard.Controls.Add(_list);
        AddButtons(L.T("common.select"), L.T("common.cancel"));
        Shown += (_, _) => _list.Focus();
    }

    protected override void RecolorControls()
    {
        base.RecolorControls();
        var pal = Theme.Current;
        if (_hint != null) _hint.ForeColor = pal.Muted;
        if (_listCard != null) _listCard.BackColor = pal.Surface;
    }

    private void DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var pal = Theme.Current;
        var g = e.Graphics;
        Ui.Prepare(g);
        var selected = (e.State & DrawItemState.Selected) != 0;
        using (var bg = new SolidBrush(selected ? pal.Surface2 : pal.Surface)) g.FillRectangle(bg, e.Bounds);
        if (selected) Ui.FillRound(g, pal.Primary, new RectangleF(e.Bounds.X + 4, e.Bounds.Y + (e.Bounds.Height - 14) / 2f, 2.5f, 14), 1.25f);
        var item = _items[e.Index];
        Ui.Text(g, item.Text, selected ? Ui.SmallSemi : Ui.Small, selected ? pal.Text : (item.Sub != null ? pal.Text : pal.Muted), new Rectangle(e.Bounds.X + 14, e.Bounds.Y + (item.Sub != null ? 4 : 0), e.Bounds.Width - 26, item.Sub != null ? 18 : e.Bounds.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        if (item.Sub != null)
            Ui.Text(g, item.Sub, Ui.Caption, pal.Muted, new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 21, e.Bounds.Width - 26, 15), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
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
