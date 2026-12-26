using System.ComponentModel;

namespace MouseMaster.App;

/// <summary>Base class for custom painted controls.</summary>
public abstract class ThemedControl : Control
{
    protected ThemedControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
    }
}

public enum ButtonKind
{
    Primary,
    Secondary,
    Ghost,
    Danger,
}

/// <summary>Button with rest, hover, press, focus and disabled states and a 120 ms hover fade.</summary>
public sealed class MMButton : ThemedControl
{
    private readonly System.Windows.Forms.Timer _timer;
    private float _hover;
    private float _press;
    private bool _isHover;
    private bool _isPress;

    public ButtonKind Kind { get; set; } = ButtonKind.Secondary;
    public IconKind Icon { get; set; } = IconKind.None;
    public bool Small { get; set; }
    public int Radius { get; set; } = Space.Radius;

    public MMButton()
    {
        Cursor = Cursors.Hand;
        TabStop = true;
        Height = Space.ControlH;
        Font = Ui.SmallSemi;
        AccessibleRole = AccessibleRole.PushButton;
        _timer = new System.Windows.Forms.Timer { Interval = 15 };
        _timer.Tick += (_, _) =>
        {
            var target = _isHover ? 1f : 0f;
            _hover += Math.Sign(target - _hover) * 0.25f;
            if (Math.Abs(target - _hover) < 0.25f) _hover = target;
            var pTarget = _isPress ? 1f : 0f;
            _press += Math.Sign(pTarget - _press) * 0.34f;
            if (Math.Abs(pTarget - _press) < 0.34f) _press = pTarget;
            if (_hover == target && _press == pTarget) _timer.Stop();
            Invalidate();
        };
    }

    public void SetSmall(bool small)
    {
        Small = small;
        Height = small ? Space.ControlHSmall : Space.ControlH;
        Font = Ui.SmallSemi;
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        AccessibleName = Text;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _isHover = true; _timer.Start(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _isHover = false; _isPress = false; _timer.Start(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) { _isPress = true; _timer.Start(); Focus(); }
        else if (e.Button == MouseButtons.Right) { _isPress = true; _timer.Start(); Focus(); }
    }

    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _isPress = false; _timer.Start(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); }
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    public void ApplyTheme() { Font = Ui.SmallSemi; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        if (_press > 0.5f) rect = new RectangleF(rect.X, rect.Y + 1f, rect.Width, rect.Height - 1f);

        Color fill, border = Color.Transparent, textColor;
        switch (Kind)
        {
            case ButtonKind.Primary:
                fill = Theme.Blend(pal.Primary, Theme.Blend(pal.Primary, pal.Text, 0.16f), _hover);
                fill = Theme.Blend(fill, Color.Black, _press * 0.12f);
                textColor = pal.OnPrimary;
                break;
            case ButtonKind.Danger:
                fill = Theme.Blend(pal.Surface, pal.DangerSoft, _hover);
                fill = Theme.Blend(fill, pal.Danger, _press * 0.18f);
                border = Theme.Alpha(pal.Danger, 120);
                textColor = pal.Danger;
                break;
            case ButtonKind.Ghost:
                fill = Theme.Blend(Color.FromArgb(0, pal.Surface2), pal.Surface2, _hover);
                fill = Theme.Blend(fill, pal.Hover, _press * 0.6f);
                textColor = Theme.Blend(pal.Muted, pal.Text, _hover);
                break;
            default:
                fill = Theme.Blend(pal.Surface2, pal.Hover, _hover);
                fill = Theme.Blend(fill, pal.StrongBorder, _press * 0.35f);
                border = _hover > 0.5f ? pal.StrongBorder : pal.Border;
                textColor = pal.Text;
                break;
        }

        if (!Enabled)
        {
            fill = Theme.Alpha(fill, Kind == ButtonKind.Ghost ? 0 : 70);
            textColor = Theme.Alpha(textColor, 90);
            border = Theme.Alpha(border, 60);
        }

        Ui.FillRound(g, fill, rect, Radius);
        if (border != Color.Transparent && border.A > 0) Ui.StrokeRound(g, border, 1f, rect, Radius);
        if (Focused && Enabled && Ui.KeyboardNav) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), Radius);

        var font = Font;
        var text = Text ?? "";
        var iconSize = Small ? 14f : 15f;
        var gap = Icon != IconKind.None && text.Length > 0 ? 6f : 0f;
        var textSize = text.Length > 0 ? Ui.Measure(text, font) : Size.Empty;
        var total = iconSize * (Icon != IconKind.None ? 1 : 0) + (Icon != IconKind.None ? gap : 0) + (text.Length > 0 ? textSize.Width : 0);
        var startX = (Width - total) / 2f;
        var cy = Height / 2f;

        if (Icon != IconKind.None)
        {
            IconPainter.Draw(g, Icon, new RectangleF(startX, cy - iconSize / 2f, iconSize, iconSize), textColor, Small ? 1.5f : 1.6f);
            startX += iconSize + gap;
        }
        if (text.Length > 0)
        {
            var maxW = (int)Math.Max(0, Width - startX - 6);
            Ui.Text(g, text, font, textColor, new Rectangle((int)startX, 0, maxW, Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}

/// <summary>Square icon-only button (title strip, small list actions).</summary>
public sealed class IconButton : ThemedControl
{
    private bool _hover;
    private bool _press;
    public IconKind Icon { get; set; } = IconKind.Close;
    public float GlyphSize { get; set; } = 14f;
    public Color? IconColor { get; set; }
    public Color? HoverBackground { get; set; }
    public bool Pill { get; set; }
    public float Radius { get; set; } = 4;

    public IconButton()
    {
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _press = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _press = true; Focus(); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _press = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        var rect = new RectangleF(0, 0, Width, Height);
        if (_hover || _press || (Focused && Ui.KeyboardNav))
        {
            var bg = HoverBackground ?? pal.Surface2;
            var alpha = HoverBackground is Color hb && hb.R > 150 && hb.G < 100 ? (_press ? 255 : (_hover ? 255 : 180)) : (_press ? 255 : (_hover ? 255 : 0));
            var fill = Theme.Alpha(bg, alpha);
            Ui.FillRound(g, fill, rect, Pill ? Height / 2f : Radius);
        }
        var color = IconColor ?? pal.Muted;
        if (_hover) color = Theme.Blend(color, pal.Text, 0.5f);
        if (!Enabled) color = Theme.Alpha(color, 80);
        var s = GlyphSize;
        IconPainter.Draw(g, Icon, new RectangleF((Width - s) / 2f, (Height - s) / 2f, s, s), color, 1.5f);
        if (Focused && Ui.KeyboardNav) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), Pill ? Height / 2f : Radius);
    }
}

/// <summary>Sidebar navigation entry. Selected state: lighter row, amber bar on the left, amber icon.</summary>
public sealed class NavButton : ThemedControl
{
    private bool _hover;
    public IconKind Icon { get; set; } = IconKind.Layout;
    private bool _selected;
    public int HintNumber { get; set; }

    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    public NavButton()
    {
        Height = 34;
        Cursor = Cursors.Hand;
        Font = Ui.Small;
        TabStop = true;
        AccessibleRole = AccessibleRole.PageTab;
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); AccessibleName = Text; }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        var rect = new RectangleF(0, 0, Width, Height);
        if (Selected)
        {
            Ui.FillRound(g, pal.Surface2, rect, Space.Radius);
            Ui.FillRound(g, pal.Primary, new RectangleF(rect.X, (Height - 16) / 2f, 3, 16), 1.5f);
        }
        else if (_hover)
        {
            Ui.FillRound(g, Theme.Alpha(pal.Surface2, 150), rect, Space.Radius);
        }
        if (Focused && Ui.KeyboardNav) Ui.FocusRing(g, rect, Space.Radius);

        var iconColor = Selected ? pal.Primary : Theme.Blend(pal.Muted, pal.Text, _hover ? 0.45f : 0f);
        IconPainter.Draw(g, Icon, new RectangleF(12, (Height - 16) / 2f, 16, 16), iconColor, 1.6f);
        var textColor = Selected ? pal.Text : Theme.Blend(pal.Muted, pal.Text, _hover ? 0.5f : 0f);
        Ui.Text(g, Text, Selected ? Ui.SmallSemi : Ui.Small, textColor, new Rectangle(36, 0, Width - 36 - (HintNumber > 0 ? 26 : 8), Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        if (HintNumber > 0)
        {
            Ui.Text(g, HintNumber.ToString(), Ui.KeyFont, Theme.Alpha(pal.Muted, Selected ? 200 : 130), new Rectangle(Width - 24, 0, 18, Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>On/off switch. 36 x 20 track, dark knob on amber, 120 ms slide.</summary>
public sealed class ToggleSwitch : ThemedControl
{
    private readonly System.Windows.Forms.Timer _timer;
    private float _knob;
    private bool _checked;
    private bool _hover;

    public event EventHandler? CheckedChanged;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            _timer.Start();
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch()
    {
        Size = new Size(38, 22);
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.CheckButton;
        _timer = new System.Windows.Forms.Timer { Interval = 15 };
        _timer.Tick += (_, _) =>
        {
            var target = _checked ? 1f : 0f;
            _knob += Math.Sign(target - _knob) * 0.22f;
            if (Math.Abs(target - _knob) < 0.22f) { _knob = target; _timer.Stop(); }
            Invalidate();
        };
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); AccessibleName = Text; }

    public void SetCheckedSilent(bool value)
    {
        _checked = value;
        _knob = value ? 1f : 0f;
        Invalidate();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Checked = !Checked;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { e.Handled = true; Checked = !Checked; }
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        var track = new RectangleF(0.5f, (Height - 20) / 2f + 0.5f, Width - 1f, 19f);
        var off = pal.IsDark ? pal.Surface2 : Color.FromArgb(0xD9, 0xD9, 0xD3);
        var on = Theme.Blend(pal.Primary, Theme.Blend(pal.Primary, pal.Text, 0.15f), _hover ? 1f : 0f);
        var fill = Theme.Blend(off, on, _knob);
        Ui.FillRound(g, fill, track, 9.5f);
        if (_knob < 0.5f) Ui.StrokeRound(g, _hover ? pal.StrongBorder : pal.Border, 1f, track, 9.5f);
        var knobColor = Theme.Blend(pal.Muted, pal.OnPrimary, _knob);
        if (!Enabled) knobColor = Theme.Alpha(knobColor, 110);
        var knobX = track.X + 3 + (track.Width - 6 - 14) * _knob;
        Ui.FillRound(g, knobColor, new RectangleF(knobX, track.Y + 3f, 14, 14), 7f);
        if (Focused && Ui.KeyboardNav) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), 10f);
    }
}

/// <summary>Segmented option picker. Left and Right keys change the selection.</summary>
public sealed class SegmentedControl : ThemedControl
{
    private string[] _options = Array.Empty<string>();
    private int _selected;
    private int _hoverIndex = -1;

    public event EventHandler? SelectionChanged;

    public string[] Options
    {
        get => _options;
        set { _options = value ?? Array.Empty<string>(); if (_selected >= _options.Length) _selected = 0; Invalidate(); }
    }

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            if (value < 0 || value >= _options.Length || value == _selected) return;
            _selected = value;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public SegmentedControl()
    {
        Height = 32;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.Grouping;
    }

    public void SetSelectedSilent(int index)
    {
        if (index < 0 || index >= _options.Length) return;
        _selected = index;
        Invalidate();
    }

    private int IndexAt(int x)
    {
        if (_options.Length == 0) return -1;
        var pad = 2;
        var w = (Width - pad * 2) / (float)_options.Length;
        var idx = (int)((x - pad) / w);
        return idx < 0 || idx >= _options.Length ? -1 : idx;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var idx = IndexAt(e.X);
        if (idx != _hoverIndex) { _hoverIndex = idx; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hoverIndex = -1; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var idx = IndexAt(e.X);
        if (idx >= 0) { Focus(); SelectedIndex = idx; }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left) { e.Handled = true; SelectedIndex = Math.Max(0, _selected - 1); }
        if (e.KeyCode == Keys.Right) { e.Handled = true; SelectedIndex = Math.Min(_options.Length - 1, _selected + 1); }
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        var outer = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        Ui.FillRound(g, pal.Surface2, outer, Space.Radius);
        Ui.StrokeRound(g, pal.Border, 1f, outer, Space.Radius);
        if (_options.Length == 0) { if (Focused && Ui.KeyboardNav) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), Space.Radius); return; }
        var pad = 2f;
        var w = (Width - pad * 2) / _options.Length;
        var sel = new RectangleF(pad + _selected * w, pad, w, Height - pad * 2);
        Ui.FillRound(g, pal.Primary, sel, 4f);

        for (var i = 0; i < _options.Length; i++)
        {
            var item = new RectangleF(pad + i * w, pad, w, Height - pad * 2);
            var selected = i == _selected;
            var color = selected ? pal.OnPrimary : (_hoverIndex == i ? pal.Text : pal.Muted);
            Ui.Text(g, _options[i], selected ? Ui.SmallSemi : Ui.Small, color, new Rectangle((int)item.X, (int)item.Y, (int)item.Width, (int)item.Height), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
        if (Focused && Ui.KeyboardNav) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), Space.Radius);
    }
}

/// <summary>Panel container: surface fill, 1px hairline, 8 px radius. Set BackColor to the page background colour.</summary>
public class Card : Panel
{
    public int Radius { get; set; } = Space.RadiusPanel;
    public bool Highlight { get; set; }
    public bool DrawBorder { get; set; } = true;
    public Color? FillOverride { get; set; }

    public Card()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Theme.Dark.Bg;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        g.Clear(BackColor);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        Ui.FillRound(g, FillOverride ?? pal.Surface, rect, Radius);
        if (DrawBorder) Ui.StrokeRound(g, Highlight ? pal.Primary : pal.Border, Highlight ? 1.5f : 1f, rect, Radius);
    }
}

/// <summary>Text input: hairline field, amber border and ring when focused.</summary>
public sealed class MMTextBox : ThemedControl
{
    private readonly TextBox _inner = new();
    private bool _focused;

    public event EventHandler? ValueChanged;

    public string Value
    {
        get => _inner.Text;
        set => _inner.Text = value ?? "";
    }

    public string Placeholder
    {
        get => _inner.PlaceholderText;
        set => _inner.PlaceholderText = value ?? "";
    }

    public bool Monospace
    {
        get => _inner.Font == Ui.Mono;
        set => _inner.Font = value ? Ui.Mono : Ui.Body;
    }

    public void SelectAll() => _inner.SelectAll();
    public void FocusInput() => _inner.Focus();

    public MMTextBox()
    {
        Height = Space.ControlH;
        TabStop = false;
        _inner.BorderStyle = BorderStyle.None;
        _inner.Font = Ui.Small;
        _inner.BackColor = Theme.Dark.Surface2;
        _inner.ForeColor = Theme.Dark.Text;
        _inner.GotFocus += (_, _) => { _focused = true; Invalidate(); };
        _inner.LostFocus += (_, _) => { _focused = false; Invalidate(); };
        _inner.TextChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
        _inner.KeyDown += (_, e) => OnKeyDown(e);
        Controls.Add(_inner);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); AccessibleName = Text; }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _inner.SetBounds(10, Math.Max(0, (Height - _inner.PreferredHeight) / 2), Math.Max(10, Width - 20), _inner.PreferredHeight);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        _inner.Focus();
    }

    public void ApplyTheme()
    {
        _inner.BackColor = Theme.Current.Surface2;
        _inner.ForeColor = Theme.Current.Text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.Prepare(g);
        var pal = Theme.Current;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        Ui.FillRound(g, pal.Surface2, rect, Space.Radius);
        Ui.StrokeRound(g, _focused ? pal.Primary : pal.Border, _focused ? 1.5f : 1f, rect, Space.Radius);
        if (_focused) Ui.FocusRing(g, new RectangleF(0, 0, Width, Height), Space.Radius);
    }
}

/// <summary>Horizontal hairline rule.</summary>
public sealed class Divider : ThemedControl
{
    public Divider()
    {
        Height = 1;
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var pen = new Pen(Theme.Current.Border, 1f);
        e.Graphics.DrawLine(pen, 0, 0, Width, 0);
    }
}
