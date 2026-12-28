using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;

namespace MouseMaster.App;

/// <summary>Profiles page: profile list, per-app links, import and export.</summary>
public sealed class ProfilesPage : PageBase
{
    private string _selectedId = "";
    private bool _updating;
    private readonly ListView _list = new() { SelectionMode = ListViewSelectionMode.Single };
    private readonly StackPanel _detail = new() { Spacing = 12 };
    private readonly Button _deleteBtn;

    public ProfilesPage(AppController controller) : base(controller, L.T("profiles.title"), "")
    {
        var layout = new Grid { ColumnSpacing = 16 };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.MinHeight = 460;

        // Left card: actions on top, list below.
        var leftCard = Ui.CardBorder(12, 6);
        var left = new StackPanel { Spacing = 10 };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var newBtn = Ui.AccentButton(L.T("profiles.add"), "\uE710");
        newBtn.Click += async (_, _) => await AddProfileAsync();
        actions.Children.Add(newBtn);
        var renameBtn = IconBtn("\uE70F", L.T("profiles.rename"), () => _ = RenameAsync());
        var dupBtn = IconBtn("\uE8C8", L.T("profiles.duplicate"), () => _ = DuplicateAsync());
        _deleteBtn = IconBtn("\uE74D", L.T("profiles.delete"), () => _ = DeleteAsync());
        actions.Children.Add(renameBtn);
        actions.Children.Add(dupBtn);
        actions.Children.Add(_deleteBtn);
        left.Children.Add(actions);
        _list.SelectionMode = ListViewSelectionMode.Single;
        _list.SelectionChanged += (_, _) =>
        {
            if (_updating || _list.SelectedItem is not ListViewItem item || item.Tag is not string id) return;
            _selectedId = id;
            BuildDetail();
        };
        _list.MinHeight = 240;
        _list.MaxHeight = 560;
        left.Children.Add(_list);
        var importBtn = Ui.StdButton(L.T("profiles.import"), "\uE8B5");
        importBtn.Click += async (_, _) => await ImportAsync();
        var exportAllBtn = Ui.StdButton(L.T("profiles.exportAll"), "\uE74E");
        exportAllBtn.Click += async (_, _) => await ExportAsync(null);
        var io = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        io.Children.Add(importBtn);
        io.Children.Add(exportAllBtn);
        left.Children.Add(io);
        leftCard.Child = left;
        Grid.SetColumn(leftCard, 0);
        layout.Children.Add(leftCard);

        // Right card: selected profile detail.
        var rightCard = Ui.CardBorder(16, 6);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        scroll.Content = _detail;
        rightCard.Child = scroll;
        Grid.SetColumn(rightCard, 1);
        layout.Children.Add(rightCard);

        Body.Children.Add(layout);
    }

    private static Button IconBtn(string glyph, string tip, Action click)
    {
        var b = new Button { Content = new FontIcon { Glyph = glyph, FontSize = 13 }, Padding = new Thickness(9, 7, 9, 7), MinWidth = 34, MinHeight = 32 };
        ToolTipService.SetToolTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private Profile? Selected => C.Config.FindProfile(_selectedId);

    public override void Reload()
    {
        if (XamlRoot == null) return;
        _updating = true;
        var profiles = C.Config.Profiles;
        if (string.IsNullOrEmpty(_selectedId) || C.Config.FindProfile(_selectedId) == null)
            _selectedId = C.EffectiveProfile?.Id ?? (profiles.Count > 0 ? profiles[0].Id : "");
        var effective = C.EffectiveProfile;

        _list.Items.Clear();
        ListViewItem? selectedItem = null;
        foreach (var p in profiles)
        {
            var row = new StackPanel { Padding = new Thickness(4, 4, 4, 4), Spacing = 2 };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            titleRow.Children.Add(new TextBlock { Text = p.Name, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 150, VerticalAlignment = VerticalAlignment.Center });
            if (p.Id == C.Config.ActiveProfileId) titleRow.Children.Add(Ui.Chip(L.T("profiles.isDefault"), Ui.Subtle, Ui.ControlBorder, Ui.Text2));
            if (effective != null && effective.Id == p.Id) titleRow.Children.Add(Ui.Chip(L.T("profiles.current"), Ui.AccentSoft, Ui.AccentBrush, Ui.Text));
            row.Children.Add(titleRow);
            var subs = p.MappedCount == 0 ? L.F("profiles.mappedCount", 0) : L.F("profiles.mappedCount", p.MappedCount) + (p.Apps.Count > 0 ? ", " + string.Join(", ", p.Apps) : "");
            row.Children.Add(new TextBlock { Text = subs, FontSize = 12, Foreground = Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis });
            var item = new ListViewItem
            {
                Content = row,
                Tag = p.Id,
                Padding = new Thickness(6, 2, 6, 2),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            _list.Items.Add(item);
            if (p.Id == _selectedId) selectedItem = item;
        }
        _list.SelectedItem = selectedItem;
        _updating = false;
        BuildDetail();
    }

    private void BuildDetail()
    {
        _updating = true;
        try
        {
            _detail.Children.Clear();
            var p = Selected;
            if (p == null)
            {
                _deleteBtn.IsEnabled = false;
                _detail.Children.Add(Ui.TextBlock(L.T("profiles.list"), 16, true));
                return;
            }
            _deleteBtn.IsEnabled = C.Config.Profiles.Count > 1 && p.Id != C.Config.ActiveProfileId;

            var effective = C.EffectiveProfile;

            // Name + plain state line.
            _detail.Children.Add(Ui.TextBlock(p.Name, 20, true));
            string state;
            if (effective == null) state = L.T("profiles.source.disabled");
            else if (effective.Id != p.Id) state = L.T("profiles.notInUse");
            else state = C.DescribeSource(out _);
            _detail.Children.Add(Ui.Caption(state));

            if (C.Config.ManualOverrideProfileId != null && C.Config.AutoMode)
            {
                var banner = new Grid { Background = Ui.AccentSoft, CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 8, 10, 8), ColumnSpacing = 8 };
                banner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                banner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var overrideName = C.Config.FindProfile(C.Config.ManualOverrideProfileId)?.Name ?? "";
                banner.Children.Add(new TextBlock { Text = L.F("profiles.overrideActive", overrideName), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 });
                var back = Ui.StdButton(L.T("profiles.clearOverride"));
                back.Click += (_, _) => C.ClearOverride();
                Grid.SetColumn(back, 1);
                banner.Children.Add(back);
                _detail.Children.Add(banner);
            }

            // Actions.
            var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            var def = Ui.StdButton(L.T("profiles.setDefault"), "\uE73E");
            def.IsEnabled = p.Id != C.Config.ActiveProfileId;
            def.Click += (_, _) => C.SetDefaultProfile(p.Id);
            actionRow.Children.Add(def);
            var export = Ui.StdButton(L.T("profiles.exportOne"), "\uE74E");
            export.Click += async (_, _) => await ExportAsync(p.Id);
            actionRow.Children.Add(export);
            _detail.Children.Add(actionRow);

            // Mapping summary.
            var mapCard = Ui.CardBorder(12, 4);
            var mapPanel = new StackPanel { Spacing = 6 };
            mapPanel.Children.Add(new TextBlock { Text = L.T("profiles.mappings"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text });
            if (p.MappedCount == 0) mapPanel.Children.Add(Ui.Caption(L.T("mapping.summaryNone")));
            foreach (var kv in p.Buttons.OrderBy(k => k.Key))
            {
                var line = new Grid { ColumnSpacing = 10 };
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var name = kv.Key >= ButtonCatalog.FirstRaw && kv.Key <= ButtonCatalog.LastRaw ? L.F("btn.raw", kv.Key - 5) : L.T(ButtonCatalog.NameKey(kv.Key));
                line.Children.Add(new TextBlock { Text = name, FontSize = 13, Foreground = Ui.Text2, TextTrimming = TextTrimming.CharacterEllipsis });
                var value = kv.Value.Kind == ActionKind.Disabled ? L.T("mapping.summaryDisabled") : kv.Value.Summarize();
                var v = new TextBlock { Text = value, FontSize = 13, Foreground = Ui.Text, TextTrimming = TextTrimming.CharacterEllipsis };
                Grid.SetColumn(v, 1);
                line.Children.Add(v);
                mapPanel.Children.Add(line);
            }
            mapCard.Child = mapPanel;
            _detail.Children.Add(mapCard);

            // Linked apps.
            var appsPanel = new StackPanel { Spacing = 8 };
            var appsHead = new Grid();
            appsHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            appsHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            appsHead.Children.Add(new TextBlock { Text = L.T("profiles.linkedApps"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ui.Text, VerticalAlignment = VerticalAlignment.Center });
            var linkBtn = Ui.StdButton(L.T("profiles.addApp"), "\uE710");
            linkBtn.Click += async (_, _) => await LinkAsync(p);
            Grid.SetColumn(linkBtn, 1);
            appsHead.Children.Add(linkBtn);
            appsPanel.Children.Add(appsHead);
            if (p.Apps.Count == 0)
            {
                appsPanel.Children.Add(Ui.Caption(L.T("profiles.noApps")));
            }
            else
            {
                foreach (var app in p.Apps.ToList())
                {
                    var appName = app;
                    var row = new Border { Background = Ui.Subtle, CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 4, 4, 4) };
                    var g = new Grid { ColumnSpacing = 8 };
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    g.Children.Add(Ui.Icon("\uE7F4", 14, Ui.Text2));
                    var appText = new TextBlock { Text = app, FontSize = 13, Foreground = Ui.Text, VerticalAlignment = VerticalAlignment.Center };
                    Grid.SetColumn(appText, 1);
                    g.Children.Add(appText);
                    var unlink = IconBtn("\uE711", L.T("common.remove"), () => C.UnlinkApp(p.Id, appName));
                    unlink.Padding = new Thickness(6);
                    unlink.MinWidth = 28;
                    unlink.MinHeight = 26;
                    Grid.SetColumn(unlink, 2);
                    g.Children.Add(unlink);
                    row.Child = g;
                    appsPanel.Children.Add(row);
                }
            }
            _detail.Children.Add(appsPanel);

            // Auto mode switch. The hint explains what the switch does, including when no app is linked yet.
            var anyLinked = C.Config.Profiles.Any(x => x.Apps.Count > 0);
            var autoRow = new Grid { ColumnSpacing = 12, Margin = new Thickness(0, 4, 0, 0) };
            autoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            autoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var autoTexts = new StackPanel { Spacing = 2 };
            var autoHint = new TextBlock
            {
                FontSize = 12,
                Foreground = Ui.Text2,
                TextWrapping = TextWrapping.Wrap,
                Text = L.T(anyLinked ? "profiles.autoModeHint" : "profiles.autoModeHintNoApps"),
            };
            var autoSwitch = new ToggleSwitch { OnContent = "", OffContent = "", MinWidth = 0 };
            autoSwitch.Toggled += (_, _) => { if (!_updating && autoSwitch.IsOn != C.Config.AutoMode) C.SetAutoMode(autoSwitch.IsOn); };
            autoTexts.Children.Add(new TextBlock { Text = L.T("profiles.autoMode"), FontSize = 13, Foreground = Ui.Text });
            autoTexts.Children.Add(autoHint);
            autoRow.Children.Add(autoTexts);
            autoSwitch.IsOn = C.Config.AutoMode;
            Grid.SetColumn(autoSwitch, 1);
            autoRow.Children.Add(autoSwitch);
            _detail.Children.Add(autoRow);
        }
        finally
        {
            _updating = false;
        }
    }

    // ------------------------------------------------------------------ actions

    private async Task AddProfileAsync()
    {
        var suggested = string.Format(L.T("profiles.newName"), C.Config.Profiles.Count + 1);
        var name = await Dialogs.TextInputAsync(XamlRoot, L.T("dlg.newProfileTitle"), L.T("dlg.nameLabel"), suggested, "Work",
            v => string.IsNullOrWhiteSpace(v) ? L.T("dlg.nameEmpty") : v.Trim().Length > 60 ? L.T("dlg.nameTooLong") : null, L.T("common.add"));
        if (name == null) return;
        var p = C.AddProfile(name);
        _selectedId = p.Id;
        Reload();
    }

    private async Task RenameAsync()
    {
        var p = Selected;
        if (p == null) return;
        var name = await Dialogs.TextInputAsync(XamlRoot, L.T("profiles.renameTitle"), L.T("dlg.nameLabel"), p.Name, "Work",
            v => string.IsNullOrWhiteSpace(v) ? L.T("dlg.nameEmpty") : v.Trim().Length > 60 ? L.T("dlg.nameTooLong") : null);
        if (name == null) return;
        C.RenameProfile(p.Id, name);
        Reload();
    }

    private async Task DuplicateAsync()
    {
        var p = Selected;
        if (p == null) return;
        var copy = C.DuplicateProfile(p.Id);
        if (copy != null) _selectedId = copy.Id;
        Reload();
        await Task.CompletedTask;
    }

    private async Task DeleteAsync()
    {
        var p = Selected;
        if (p == null) return;
        if (C.Config.Profiles.Count <= 1)
        {
            await Dialogs.InfoAsync(XamlRoot, L.T("profiles.deleteTitle"), L.T("profiles.keepOne"));
            return;
        }
        if (p.Id == C.Config.ActiveProfileId)
        {
            await Dialogs.InfoAsync(XamlRoot, L.T("profiles.deleteTitle"), L.T("profiles.cannotDeleteDefault"));
            return;
        }
        var ok = await Dialogs.AskAsync(XamlRoot, L.T("profiles.deleteTitle"), L.F("profiles.deleteConfirm", p.Name), L.T("common.delete"), L.T("common.cancel"), danger: true);
        if (!ok) return;
        C.DeleteProfile(p.Id);
        var profiles = C.Config.Profiles;
        _selectedId = profiles.Count > 0 ? profiles[0].Id : "";
        Reload();
    }

    private async Task LinkAsync(Profile p)
    {
        var result = await Dialogs.LinkAppAsync(XamlRoot, C, p.Id, p.Name);
        if (result == null) return;
        var (res, movedFrom) = C.LinkApp(p.Id, result);
        if (res == AppController.LinkResult.Moved)
            await Dialogs.InfoAsync(XamlRoot, L.T("profiles.linkedApps"), L.F("profiles.appLinkedElsewhere", result, movedFrom ?? ""));
        else if (res == AppController.LinkResult.Invalid)
            await Dialogs.InfoAsync(XamlRoot, L.T("profiles.linkedApps"), L.T("profiles.appInvalid"));
        Reload();
    }

    private async Task ImportAsync()
    {
        try
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker();
            picker.FileTypeFilter.Add(".json");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindowInstance!));
            var file = await picker.PickSingleFileAsync();
            if (file == null) return;
            var info = await file.GetBasicPropertiesAsync();
            if (info.Size > 5 * 1024 * 1024)
            {
                await Dialogs.InfoAsync(XamlRoot, L.T("profiles.importTitle"), L.T("profiles.importFailed"));
                return;
            }
            var json = await File.ReadAllTextAsync(file.Path);
            var result = C.ImportProfiles(json);
            if (!result.Success) await Dialogs.InfoAsync(XamlRoot, L.T("profiles.importTitle"), L.T("profiles.importFailed"));
            else await Dialogs.InfoAsync(XamlRoot, L.T("profiles.importTitle"), L.F("profiles.importDone", result.Added.Count));
            Reload();
        }
        catch (Exception ex)
        {
            AppLog.Write("Import", ex);
            await Dialogs.InfoAsync(XamlRoot, L.T("profiles.importTitle"), L.T("profiles.importFailed"));
        }
    }

    private async Task ExportAsync(string? profileId)
    {
        try
        {
            var picker = new Windows.Storage.Pickers.FileSavePicker();
            picker.FileTypeChoices.Add("JSON", new List<string> { ".json" });
            picker.SuggestedFileName = profileId == null ? "mouse-manager-profiles" : (Selected?.Name ?? "profile");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindowInstance!));
            var file = await picker.PickSaveFileAsync();
            if (file == null) return;
            var json = C.ProfileExportJson(profileId);
            await File.WriteAllTextAsync(file.Path, json);
            var count = profileId == null ? C.Config.Profiles.Count : 1;
            var msg = profileId == null ? L.F("profiles.exportDone", count, file.Path) : L.F("profiles.exportOneDone", Selected?.Name ?? "", file.Path);
            await Dialogs.InfoAsync(XamlRoot, L.T("profiles.exportAll"), msg);
        }
        catch (Exception ex)
        {
            AppLog.Write("Export", ex);
        }
    }
}
