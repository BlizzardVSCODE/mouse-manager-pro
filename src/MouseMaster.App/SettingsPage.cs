using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MouseMaster.Core.Localization;

namespace MouseMaster.App;

/// <summary>Settings page: theme, language, startup, hotkey and data. Content stays centered in tall windows.</summary>
public sealed class SettingsPage : PageBase
{
    private bool _updating;
    private readonly ComboBox _themeBox = new() { MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly ComboBox _langBox = new() { MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly ToggleSwitch _startSwitch = new() { OnContent = "", OffContent = "", MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly ToggleSwitch _notifySwitch = new() { OnContent = "", OffContent = "", MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly ToggleSwitch _repeatSwitch = new() { OnContent = "", OffContent = "", MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly StackPanel _hotkeyCaps = new() { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _hotkeyOff = new() { Foreground = Ui.Text2, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _configPath = new() { FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12, Foreground = Ui.Text2, TextWrapping = TextWrapping.Wrap };

    public SettingsPage(AppController controller) : base(controller, L.T("settings.title"), L.T("settings.subtitle"), centerOnTall: true)
    {
        Body.MaxWidth = 900;
        Body.HorizontalAlignment = HorizontalAlignment.Stretch;

        _themeBox.Items.Add(L.T("theme.system"));
        _themeBox.Items.Add(L.T("theme.dark"));
        _themeBox.Items.Add(L.T("theme.light"));
        _themeBox.SelectionChanged += (_, _) =>
        {
            if (_updating) return;
            C.SetTheme(_themeBox.SelectedIndex switch { 1 => "dark", 2 => "light", _ => "system" });
        };
        _langBox.Items.Add(L.T("settings.lang.en"));
        _langBox.Items.Add(L.T("settings.lang.de"));
        _langBox.SelectionChanged += (_, _) =>
        {
            if (_updating) return;
            C.SetLanguage(_langBox.SelectedIndex == 1 ? "de" : "en");
        };
        _startSwitch.Toggled += (_, _) => { if (!_updating && _startSwitch.IsOn != C.Config.StartWithWindows) C.SetStartWithWindows(_startSwitch.IsOn); };
        _notifySwitch.Toggled += (_, _) => { if (!_updating && _notifySwitch.IsOn != C.Config.ShowNotifications) C.SetNotifications(_notifySwitch.IsOn); };
        _repeatSwitch.Toggled += (_, _) => { if (!_updating && _repeatSwitch.IsOn != C.Config.RepeatWhileHeld) C.SetRepeatWhileHeld(_repeatSwitch.IsOn); };

        Body.Spacing = 8;
        Body.Children.Add(new TextBlock { Text = L.T("settings.appearance"), FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, Margin = new Thickness(2, 0, 0, 0) });
        Body.Children.Add(Group(
            Row(L.T("settings.theme"), null, _themeBox),
            Row(L.T("settings.language"), null, _langBox)));

        Body.Children.Add(new TextBlock { Text = L.T("settings.behavior"), FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, Margin = new Thickness(2, 6, 0, 0) });
        var hotkeyRow = BuildHotkeyRow();
        Body.Children.Add(Group(
            Row(L.T("settings.startWithWindows"), L.T("settings.startWithWindowsHint"), _startSwitch),
            Row(L.T("settings.notifications"), L.T("settings.notificationsHint"), _notifySwitch),
            Row(L.T("settings.repeat"), L.T("settings.repeatHint"), _repeatSwitch),
            hotkeyRow));

        Body.Children.Add(new TextBlock { Text = L.T("settings.data"), FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, Margin = new Thickness(2, 6, 0, 0) });
        var openFolder = Ui.StdButton(L.T("settings.openFolder"), "\uE8B7");
        openFolder.Click += (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(C.DataDirectory);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + C.DataDirectory + "\"") { UseShellExecute = true });
            }
            catch (Exception ex) { _ = Dialogs.InfoAsync(XamlRoot, L.T("settings.dataFolder"), ex.Message); }
        };
        var reset = Ui.StdButton(L.T("settings.reset"), "\uE72C");
        reset.Click += async (_, _) =>
        {
            var ok = await Dialogs.AskAsync(XamlRoot, L.T("settings.resetTitle"), L.T("settings.resetConfirm"), L.T("settings.reset"), L.T("common.cancel"), danger: true);
            if (!ok) return;
            C.ResetAll();
            await Dialogs.InfoAsync(XamlRoot, L.T("settings.resetTitle"), L.T("settings.resetDone"));
            Reload();
        };
        var dataRow = new Grid { ColumnSpacing = 12, Padding = new Thickness(16, 10, 16, 10) };
        dataRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dataRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var pathPanel = new StackPanel { Spacing = 2 };
        pathPanel.Children.Add(new TextBlock { Text = L.T("settings.dataFolder"), FontSize = 14, Foreground = Ui.Text });
        pathPanel.Children.Add(_configPath);
        pathPanel.Children.Add(Ui.Caption(L.T("settings.aboutStorage")));
        dataRow.Children.Add(pathPanel);
        var dataButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        dataButtons.Children.Add(openFolder);
        dataButtons.Children.Add(reset);
        Grid.SetColumn(dataButtons, 1);
        dataRow.Children.Add(dataButtons);
        Body.Children.Add(Group(dataRow));

        Loaded += (_, _) => Reload();
    }

    private static Border Group(params FrameworkElement[] rows)
    {
        var card = Ui.CardBorder(0);
        var sp = new StackPanel();
        for (var i = 0; i < rows.Length; i++)
        {
            if (i > 0) sp.Children.Add(new Border { Height = 1, Background = Ui.Divider, Margin = new Thickness(16, 0, 16, 0) });
            sp.Children.Add(rows[i]);
        }
        card.Child = sp;
        return card;
    }

    private static Grid Row(string title, string? subtitle, FrameworkElement control)
    {
        var g = new Grid { ColumnSpacing = 16, Padding = new Thickness(16, 9, 16, 9) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var texts = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = title, FontSize = 14, Foreground = Ui.Text, TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrEmpty(subtitle)) texts.Children.Add(Ui.Caption(subtitle));
        g.Children.Add(texts);
        control.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(control, 1);
        g.Children.Add(control);
        return g;
    }

    private FrameworkElement BuildHotkeyRow()
    {
        var g = new Grid { ColumnSpacing = 12, Padding = new Thickness(16, 9, 16, 9) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var texts = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = L.T("settings.hotkey"), FontSize = 14, Foreground = Ui.Text });
        var hotkeyCaps = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        hotkeyCaps.Children.Add(_hotkeyCaps);
        hotkeyCaps.Children.Add(_hotkeyOff);
        texts.Children.Add(hotkeyCaps);
        texts.Children.Add(Ui.Caption(L.T("settings.hotkeyHint")));
        g.Children.Add(texts);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        var change = Ui.StdButton(L.T("settings.change"), "\uE70F");
        change.Click += async (_, _) =>
        {
            var res = await Dialogs.CaptureComboAsync(XamlRoot, L.T("settings.hotkey"), L.T("capture.hotkeyHint"), allowClear: true);
            if (res == null) return;
            if (!C.TrySetHotkey(res, out var error))
                await Dialogs.InfoAsync(XamlRoot, L.T("settings.hotkey"), error ?? L.T("settings.hotkeyFailed"));
            Reload();
        };
        var clear = Ui.StdButton(L.T("settings.clear"));
        clear.Click += async (_, _) =>
        {
            if (!C.TrySetHotkey("", out var error))
                await Dialogs.InfoAsync(XamlRoot, L.T("settings.hotkey"), error ?? L.T("settings.hotkeyFailed"));
            Reload();
        };
        buttons.Children.Add(change);
        buttons.Children.Add(clear);
        Grid.SetColumn(buttons, 1);
        g.Children.Add(buttons);
        return g;
    }

    public override void Reload()
    {
        if (XamlRoot == null) return;
        _updating = true;
        var c = C.Config;
        _themeBox.SelectedIndex = c.Theme switch { "dark" => 1, "light" => 2, _ => 0 };
        _langBox.SelectedIndex = L.Language == "de" ? 1 : 0;
        _startSwitch.IsOn = c.StartWithWindows;
        _notifySwitch.IsOn = c.ShowNotifications;
        _repeatSwitch.IsOn = c.RepeatWhileHeld;

        _hotkeyCaps.Children.Clear();
        var hotkey = c.MasterHotkey ?? "";
        if (string.IsNullOrWhiteSpace(hotkey))
        {
            _hotkeyCaps.Visibility = Visibility.Collapsed;
            _hotkeyOff.Visibility = Visibility.Visible;
            _hotkeyOff.Text = L.T("settings.hotkeyOff");
        }
        else
        {
            _hotkeyCaps.Visibility = Visibility.Visible;
            _hotkeyOff.Visibility = Visibility.Collapsed;
            foreach (var part in hotkey.Split('+', StringSplitOptions.RemoveEmptyEntries)) _hotkeyCaps.Children.Add(Ui.KeyCapElement(part));
        }
        _configPath.Text = Path.Combine(C.DataDirectory, "config.json");
        _updating = false;
    }
}
