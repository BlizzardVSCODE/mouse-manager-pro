using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MouseMaster.Core.Localization;
using Windows.UI;
using WinColor = Windows.UI.Color;

namespace MouseMaster.App;

/// <summary>Fluent tokens and small builders shared by all pages. Colors follow the effective light/dark theme.</summary>
public static class Ui
{
    public static bool IsDark { get; set; }
    public static WinColor Accent { get; set; } = ColorFromHex("#9DBE9B");
    public static WinColor AccentText { get; set; } = ColorFromHex("#101410");

    public static WinColor ColorFromHex(string hex)
    {
        hex = hex.TrimStart('#');
        var a = hex.Length == 8 ? Convert.ToByte(hex[..2], 16) : (byte)255;
        var o = hex.Length == 8 ? 2 : 0;
        return WinColor.FromArgb(a, Convert.ToByte(hex.Substring(o, 2), 16), Convert.ToByte(hex.Substring(o + 2, 2), 16), Convert.ToByte(hex.Substring(o + 4, 2), 16));
    }

    public static SolidColorBrush B(Color c) => new(c);
    public static SolidColorBrush B(string hex) => new(ColorFromHex(hex));

    public static Brush Text => IsDark ? B("#FFFFFF") : B("#E4000000");
    public static Brush Text2 => IsDark ? B("#C5FFFFFF") : B("#9E000000");
    public static Brush Text3 => IsDark ? B("#87FFFFFF") : B("#72000000");
    public static Brush Card => IsDark ? B("#14FFFFFF") : B("#E6FFFFFF");
    public static Brush CardStroke => IsDark ? B("#17FFFFFF") : B("#1A000000");
    public static Brush Layer => IsDark ? B("#0FFFFFFF") : B("#80FFFFFF");
    public static Brush Subtle => IsDark ? B("#0FFFFFFF") : B("#0A000000");
    public static Brush SubtleStrong => IsDark ? B("#17FFFFFF") : B("#12000000");
    public static Brush Control => IsDark ? B("#14FFFFFF") : B("#B3FFFFFF");
    public static Brush ControlBorder => IsDark ? B("#1FFFFFFF") : B("#14000000");
    public static Brush Divider => IsDark ? B("#17FFFFFF") : B("#14000000");
    public static Brush AccentBrush => B(Accent);
    public static Brush AccentSoft => IsDark ? B("#33" + Hex(Accent)) : B("#1F" + Hex(Accent));
    public static Brush Success => IsDark ? B("#6CCB5F") : B("#0F7B0F");
    public static Brush Caution => IsDark ? B("#FCE100") : B("#9D5D00");
    public static Brush Critical => IsDark ? B("#FF99A4") : B("#C42B1C");
    public static Brush CriticalSoft => IsDark ? B("#33FF99A4") : B("#1FC42B1C");
    public static Brush AccentTextBrush => B(AccentText);
    public static Brush CardSolid => IsDark ? B("#2A2A2A") : B("#F7F7F7");

    private static string Hex(WinColor c) => $"{c.R:X2}{c.G:X2}{c.B:X2}";

    public static FontIcon Icon(string glyph, double size = 16, Brush? color = null)
        => new() { Glyph = glyph, FontSize = size, Foreground = color ?? Text, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };

    public static Border CardBorder(double padding = 16, double radius = 6) => new()
    {
        Background = Card,
        BorderBrush = CardStroke,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(radius),
        Padding = new Thickness(padding),
    };


    public static TextBlock TextBlock(string text, double size = 14, bool bold = false, Brush? color = null, bool wrap = true)
        => new()
        {
            Text = text,
            FontSize = size,
            FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
            Foreground = color ?? Text,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            LineHeight = Math.Round(size * 1.38),
        };

    public static TextBlock Caption(string text, Brush? color = null)
        => new()
        {
            Text = text,
            FontSize = 12,
            Foreground = color ?? Text2,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 17,
        };

    /// <summary>Small keycap chip such as Ctrl or K.</summary>
    public static Border KeyCap(string text)
    {
        return new Border
        {
            Background = IsDark ? B("#14FFFFFF") : B("#B3FFFFFF"),
            BorderBrush = IsDark ? B("#1FFFFFFF") : B("#14000000"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(6, 1, 6, 2),
            Margin = new Thickness(0, 0, 3, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                FontSize = 11,
                Foreground = Text,
            },
        };
    }

    public static Border KeyCapElement(string part) => new()
    {
        Background = IsDark ? B("#14FFFFFF") : B("#B3FFFFFF"),
        BorderBrush = IsDark ? B("#1FFFFFFF") : B("#14000000"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(3),
        Padding = new Thickness(6, 1, 6, 2),
        Child = new TextBlock { Text = part.Trim(), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11, Foreground = Text },
    };

    public static StackPanel KeyCaps(string combo)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        if (string.IsNullOrWhiteSpace(combo)) return panel;
        foreach (var part in combo.Split('+', StringSplitOptions.RemoveEmptyEntries))
            panel.Children.Add(KeyCapElement(part));
        return panel;
    }

    public static Border Chip(string text, Brush? fill = null, Brush? stroke = null, Brush? fore = null)
    {
        return new Border
        {
            Background = fill ?? AccentSoft,
            BorderBrush = stroke ?? AccentBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 1, 6, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = text, FontSize = 11, Foreground = fore ?? Text, TextTrimming = TextTrimming.CharacterEllipsis },
        };
    }

    public static Button AccentButton(string text, string? glyph = null)
    {
        var b = new Button { Content = text, Style = (Style)Application.Current.Resources["AccentButtonStyle"], MinHeight = 32 };
        if (glyph != null) b.Content = ButtonContent(glyph, text);
        return b;
    }

    public static StackPanel ButtonContent(string glyph, string text)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        p.Children.Add(new FontIcon { Glyph = glyph, FontSize = 14 });
        p.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        return p;
    }

    public static Button StdButton(string text, string? glyph = null)
    {
        var b = new Button { Content = glyph != null ? ButtonContent(glyph, text) : text, MinHeight = 32 };
        return b;
    }
}

/// <summary>Base page with a title, subtitle and scrolling body that fills the window height.</summary>
public abstract class PageBase : UserControl
{
    protected readonly AppController C;
    protected readonly StackPanel Body = new() { Spacing = 16, Padding = new Thickness(32, 4, 32, 28) };
    protected readonly TextBlock TitleText;
    protected readonly TextBlock SubtitleText;
    private readonly ScrollViewer _scroll;
    private readonly Grid _wrap;

    protected PageBase(AppController controller, string title, string subtitle, bool centerOnTall = false)
    {
        C = controller;
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var header = new StackPanel { Padding = new Thickness(32, 20, 32, 6), Spacing = 2 };
        TitleText = Ui.TextBlock(title, 26, true);
        SubtitleText = Ui.Caption(subtitle);
        SubtitleText.FontSize = 13;
        SubtitleText.Visibility = string.IsNullOrEmpty(subtitle) ? Visibility.Collapsed : Visibility.Visible;
        header.Children.Add(TitleText);
        header.Children.Add(SubtitleText);
        root.Children.Add(header);
        _wrap = new Grid { VerticalAlignment = centerOnTall ? VerticalAlignment.Center : VerticalAlignment.Top };
        _wrap.Children.Add(Body);
        _scroll = new ScrollViewer
        {
            Content = _wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0),
        };
        if (centerOnTall)
        {
            _scroll.SizeChanged += (_, _) =>
            {
                var vh = _scroll.ViewportHeight;
                if (vh > 0) _wrap.MinHeight = vh;
            };
        }
        Grid.SetRow(_scroll, 1);
        root.Children.Add(_scroll);
        Content = root;
        Loaded += (_, _) => Reload();
    }

    public virtual void Reload() { }
    protected virtual void OnLanguageChanged() { }
}
