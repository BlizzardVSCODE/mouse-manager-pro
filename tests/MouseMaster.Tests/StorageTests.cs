using System.Text.Json;
using MouseMaster.Core.Models;
using MouseMaster.Core.Storage;
using Xunit;

namespace MouseMaster.Tests;

public class StorageTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "MouseMasterTests-" + Guid.NewGuid().ToString("N"));

    public StorageTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    [Fact]
    public void Config_round_trips_through_json()
    {
        var cfg = AppConfig.CreateDefault();
        cfg.Language = "de";
        cfg.Theme = "dark";
        cfg.AutoMode = false;
        cfg.MasterHotkey = "Ctrl+Alt+P";
        cfg.RepeatWhileHeld = true;
        var profile = cfg.FindProfile("default")!;
        profile.SetAction(ButtonCatalog.Middle, ButtonAction.Sequence(new[] { "H", "E", "L", "L", "O" }));
        profile.SetAction(ButtonCatalog.X2, ButtonAction.Macro(new[] { MacroStep.Key("Ctrl+C"), MacroStep.Delay(250), MacroStep.Key("Ctrl+V") }, 2));
        profile.SetAction(ButtonCatalog.WheelUp, ButtonAction.Disabled());
        profile.Apps.Add("notepad.exe");

        var json = ConfigStore.Serialize(cfg);
        var back = ConfigStore.Deserialize(json);

        Assert.Equal("de", back.Language);
        Assert.Equal("dark", back.Theme);
        Assert.False(back.AutoMode);
        Assert.Equal("Ctrl+Alt+P", back.MasterHotkey);
        Assert.True(back.RepeatWhileHeld);
        var p = back.FindProfile("default")!;
        Assert.Equal(ActionKind.Sequence, p.ActionFor(ButtonCatalog.Middle).Kind);
        Assert.Equal(5, p.ActionFor(ButtonCatalog.Middle).Steps.Count);
        var macro = p.ActionFor(ButtonCatalog.X2);
        Assert.Equal(ActionKind.Macro, macro.Kind);
        Assert.Equal(2, macro.Repeat);
        Assert.Equal(250, macro.Steps[1].DelayMs);
        Assert.Equal(ActionKind.Disabled, p.ActionFor(ButtonCatalog.WheelUp).Kind);
        Assert.Equal("notepad.exe", Assert.Single(p.Apps));
        // Enum values are stored as readable strings.
        Assert.Contains("\"macro\"", json);
        Assert.Contains("\"delay\"", json);
    }

    [Fact]
    public void Save_and_load_file()
    {
        var path = Path.Combine(_dir, "config.json");
        var cfg = AppConfig.CreateDefault();
        cfg.Profiles[0].Name = "Saved";
        ConfigStore.Save(path, cfg);

        var loaded = ConfigStore.Load(path, out var warning);
        Assert.Null(warning);
        Assert.Equal("Saved", loaded.Profiles[0].Name);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Missing_file_gives_defaults()
    {
        var cfg = ConfigStore.Load(Path.Combine(_dir, "nope.json"), out var warning);
        Assert.Null(warning);
        Assert.True(cfg.IsValid());
        Assert.NotEmpty(cfg.Profiles);
    }

    [Fact]
    public void Broken_file_gives_defaults_and_a_backup()
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, "{ this is not json !!");
        var cfg = ConfigStore.Load(path, out var warning);
        Assert.NotNull(warning);
        Assert.True(cfg.IsValid());
        Assert.Contains(Directory.GetFiles(_dir), f => f.EndsWith(".bak"));
    }

    [Fact]
    public void Export_bundle_has_format_header_and_imports_with_fresh_ids()
    {
        var cfg = AppConfig.CreateDefault();
        cfg.FindProfile("default")!.SetAction(ButtonCatalog.Middle, ButtonAction.Combo("Ctrl+T"));

        var json = ProfileTransfer.Export(cfg.Profiles);
        using (var doc = JsonDocument.Parse(json))
        {
            Assert.Equal("MouseMaster.Profiles", doc.RootElement.GetProperty("format").GetString());
            Assert.Equal(2, doc.RootElement.GetProperty("profiles").GetArrayLength());
        }

        var target = AppConfig.CreateDefault();
        var before = target.Profiles.Select(p => p.Id).ToHashSet();
        var result = ProfileTransfer.Import(json, target);

        Assert.True(result.Success);
        Assert.Equal(2, result.Added.Count);
        Assert.Equal(4, target.Profiles.Count);
        Assert.All(result.Added, p => Assert.DoesNotContain(p.Id, before));
        Assert.Equal(4, target.Profiles.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(target.Profiles, p => p.Name == "Default (2)");
        var importedDefault = target.Profiles.Single(p => p.Name == "Default (2)");
        Assert.Equal("Ctrl+T", importedDefault.ActionFor(ButtonCatalog.Middle).Keys);
    }

    [Fact]
    public void Import_accepts_single_profile_array_and_full_config()
    {
        var single = JsonSerializer.Serialize(new Profile { Name = "Solo", Buttons = { [4] = ButtonAction.Combo("Ctrl+K") } }, ConfigStore.JsonOptions);
        var cfg = AppConfig.CreateDefault();
        var r1 = ProfileTransfer.Import(single, cfg);
        Assert.True(r1.Success);
        Assert.Equal("Solo", r1.Added[0].Name);
        Assert.Equal("Ctrl+K", r1.Added[0].ActionFor(4).Keys);

        var array = "[" + single + "," + single + "]";
        var r2 = ProfileTransfer.Import(array, cfg);
        Assert.Equal(2, r2.Added.Count);
        Assert.Equal(2, r2.Added.Select(p => p.Name).Distinct().Count());

        var fullConfig = ConfigStore.Serialize(AppConfig.CreateDefault());
        var r3 = ProfileTransfer.Import(fullConfig, cfg);
        Assert.Equal(2, r3.Added.Count);
    }

    [Fact]
    public void Import_reports_bad_input_and_skips_invalid_buttons()
    {
        var cfg = AppConfig.CreateDefault();
        Assert.False(ProfileTransfer.Import("", cfg).Success);
        Assert.False(ProfileTransfer.Import("not json", cfg).Success);
        Assert.False(ProfileTransfer.Import("{\"hello\": 1}", cfg).Success);
        Assert.False(ProfileTransfer.Import("[]", cfg).Success);

        var json = """{"name":"Broken","buttons":{"4":{"kind":"combo","keys":"Ctrl+C"},"5":{"kind":"combo","keys":"Ctrl+"}}}""";
        var result = ProfileTransfer.Import(json, cfg);
        Assert.True(result.Success);
        Assert.Single(result.Warnings);
        Assert.Equal("Ctrl+C", result.Added[0].ActionFor(4).Keys);
        Assert.Equal(ActionKind.None, result.Added[0].ActionFor(5).Kind);
    }

    [Fact]
    public void Explicit_empty_master_hotkey_survives_a_round_trip()
    {
        var cfg = AppConfig.CreateDefault();
        cfg.MasterHotkey = "";
        cfg.Normalize();
        Assert.Equal("", cfg.MasterHotkey);

        var path = Path.Combine(_dir, "config.json");
        ConfigStore.Save(path, cfg);
        var loaded = ConfigStore.Load(path, out var warning);
        Assert.Null(warning);
        Assert.Equal("", loaded.MasterHotkey);

        // A missing value still falls back to the default.
        var missing = new AppConfig();
        missing.MasterHotkey = null!;
        missing.Normalize();
        Assert.Equal("Ctrl+Alt+M", missing.MasterHotkey);
    }
}
