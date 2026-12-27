using System.Diagnostics;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using MouseMaster.Core.Localization;

namespace MouseMaster.App;

/// <summary>About page: calm brand block, version, links, feature list and facts.</summary>
public sealed class AboutPage : PageBase
{
    public AboutPage(AppController controller) : base(controller, "", "", centerOnTall: true)
    {
        TitleText.Visibility = Visibility.Collapsed;
        SubtitleText.Visibility = Visibility.Collapsed;
        Body.MaxWidth = 900;
        Body.HorizontalAlignment = HorizontalAlignment.Stretch;

        var card = Ui.CardBorder(28);
        var root = new StackPanel { Spacing = 18 };

        // Brand block.
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
        var iconFile = Path.Combine(AppContext.BaseDirectory, "Assets", "appicon.png");
        FrameworkElement mark;
        if (File.Exists(iconFile)) mark = new Image { Source = new BitmapImage(new Uri(iconFile)), Width = 56, Height = 56, VerticalAlignment = VerticalAlignment.Center };
        else mark = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(12), Background = Ui.AccentBrush, Child = Ui.Icon("\uE962", 26, Ui.AccentTextBrush) };
        brand.Children.Add(mark);
        var brandText = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        brandText.Children.Add(Ui.TextBlock(L.T("app.name"), 24, true));
        brandText.Children.Add(Ui.Caption(L.T("about.tagline")));
        var version = "v" + (typeof(AboutPage).Assembly.GetName().Version?.ToString(3) ?? "2.0.0");
        var versionRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 4, 0, 0) };
        versionRow.Children.Add(Ui.Chip(version, Ui.AccentSoft, Ui.AccentBrush, Ui.Text));
        versionRow.Children.Add(Ui.Chip(L.T("about.licenseValue"), Ui.Subtle, Ui.ControlBorder, Ui.Text2));
        brandText.Children.Add(versionRow);
        brand.Children.Add(brandText);
        root.Children.Add(brand);

        root.Children.Add(new Border { Height = 1, Background = Ui.Divider });
        root.Children.Add(new TextBlock { Text = L.T("about.description"), FontSize = 14, Foreground = Ui.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left, LineHeight = 21 });

        // Features: two columns.
        var features = new StackPanel { Spacing = 10 };
        features.Children.Add(new TextBlock { Text = L.T("about.features"), FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text });
        var grid = new Grid { ColumnSpacing = 28, RowSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var items = new[] { "about.f1", "about.f2", "about.f3", "about.f4", "about.f5", "about.f6", "about.f7", "about.f8" };
        for (var i = 0; i < items.Length; i++)
        {
            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.Children.Add(Ui.Icon("\uE73E", 13, Ui.Text2));
            var t = new TextBlock { Text = L.T(items[i]), FontSize = 13, Foreground = Ui.Text, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(t, 1);
            row.Children.Add(t);
            Grid.SetRow(row, i / 2);
            Grid.SetColumn(row, i % 2);
            if (i / 2 >= grid.RowDefinitions.Count) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.Children.Add(row);
        }
        features.Children.Add(grid);
        root.Children.Add(features);

        // Facts.
        root.Children.Add(new Border { Height = 1, Background = Ui.Divider });
        var facts = new StackPanel { Spacing = 0 };
        facts.Children.Add(FactRow(L.T("about.version"), version, mono: true));
        facts.Children.Add(FactRow(L.T("about.engine"), L.T("about.engineValue"), mono: true));
        facts.Children.Add(FactRow(L.T("about.platform"), L.T("about.platformValue"), mono: false));
        facts.Children.Add(FactRow(L.T("about.license"), L.T("about.licenseValue"), mono: false));
        root.Children.Add(facts);

        // Links.
        var links = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var repo = Ui.StdButton(L.T("about.source"), "\uE71B");
        repo.Click += (_, _) => OpenUrl("https://github.com/BlizzardVSCODE/mouse-manager-pro");
        var issues = Ui.StdButton(L.T("about.issues"), "\uE8FD");
        issues.Click += (_, _) => OpenUrl("https://github.com/BlizzardVSCODE/mouse-manager-pro/issues");
        links.Children.Add(repo);
        links.Children.Add(issues);
        root.Children.Add(links);

        root.Children.Add(Ui.Caption(L.T("about.inspired")));
        root.Children.Add(Ui.Caption(L.T("about.madeWith")));

        card.Child = root;
        Body.Children.Add(card);
    }

    private static Grid FactRow(string label, string value, bool mono)
    {
        var g = new Grid { ColumnSpacing = 16, Padding = new Thickness(0, 9, 0, 9) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = Ui.Text2, VerticalAlignment = VerticalAlignment.Center });
        var v = new TextBlock
        {
            Text = value,
            FontSize = mono ? 12 : 13,
            Foreground = Ui.Text,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            FontFamily = mono ? new FontFamily("Cascadia Mono, Consolas") : new FontFamily("Segoe UI Variable Text"),
            Style = mono ? null : null,
        };
        if (mono) v.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        Grid.SetColumn(v, 1);
        g.Children.Add(v);
        var wrap = new Grid();
        wrap.Children.Add(g);
        wrap.Children.Add(new Border { Height = 1, Background = Ui.Divider, VerticalAlignment = VerticalAlignment.Bottom });
        return wrap;
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}
