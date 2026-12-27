using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Models;
using Xunit;

namespace MouseMaster.Tests;

public class ProfileResolverTests
{
    private static AppConfig ConfigWithApps()
    {
        var cfg = AppConfig.CreateDefault();
        cfg.FindProfile("browser")!.Apps.Add("chrome.exe");
        cfg.FindProfile("browser")!.Apps.Add("firefox.exe");
        return cfg;
    }

    [Fact]
    public void Default_config_is_valid_and_has_two_profiles()
    {
        var cfg = AppConfig.CreateDefault();
        Assert.True(cfg.IsValid());
        Assert.Equal(2, cfg.Profiles.Count);
        Assert.Equal("PageUp", cfg.FindProfile("default")!.ActionFor(ButtonCatalog.X1).Keys);
        Assert.Equal("PageDown", cfg.FindProfile("default")!.ActionFor(ButtonCatalog.X2).Keys);
    }

    [Fact]
    public void Auto_mode_picks_the_linked_profile_for_the_foreground_app()
    {
        var cfg = ConfigWithApps();
        var active = ProfileResolver.Resolve(cfg, "chrome.exe");
        Assert.Equal("browser", active!.Id);
        Assert.Equal(ProfileSource.AutoApp, ProfileResolver.DescribeSource(cfg, "chrome.exe", out var same));
        Assert.Equal("browser", same!.Id);
    }

    [Fact]
    public void Auto_mode_falls_back_to_default_for_unlinked_apps()
    {
        var cfg = ConfigWithApps();
        Assert.Equal("default", ProfileResolver.Resolve(cfg, "notepad.exe")!.Id);
        Assert.Equal("default", ProfileResolver.Resolve(cfg, null)!.Id);
    }

    [Fact]
    public void Manual_override_wins_in_auto_mode_and_is_cleared_on_app_change()
    {
        var cfg = ConfigWithApps();
        ProfileResolver.SelectManually(cfg, "default");
        Assert.Equal("default", ProfileResolver.Resolve(cfg, "chrome.exe")!.Id);
        Assert.Equal(ProfileSource.ManualOverride, ProfileResolver.DescribeSource(cfg, "chrome.exe", out _));

        // Same app keeps the override.
        Assert.False(ProfileResolver.OnForegroundChanged(cfg, "chrome.exe", "CHROME.EXE"));
        Assert.Equal("default", cfg.ManualOverrideProfileId);

        // Foreground app change clears the override, so auto mode takes over again.
        Assert.True(ProfileResolver.OnForegroundChanged(cfg, "explorer.exe", "chrome.exe"));
        Assert.Null(cfg.ManualOverrideProfileId);
        Assert.Equal("browser", ProfileResolver.Resolve(cfg, "chrome.exe")!.Id);
    }

    [Fact]
    public void Manual_override_survives_switching_to_the_remapper_own_window()
    {
        var cfg = ConfigWithApps();
        ProfileResolver.SelectManually(cfg, "default");

        // Opening the MouseMaster window must not drop the manual override.
        Assert.False(ProfileResolver.OnForegroundChanged(cfg, "chrome.exe", "MouseMaster.exe", "mousemaster"));
        Assert.Equal("default", cfg.ManualOverrideProfileId);
        Assert.False(ProfileResolver.OnForegroundChanged(cfg, "MouseMaster.exe", "MouseMaster", "mousemaster"));
        Assert.Equal("default", cfg.ManualOverrideProfileId);

        // Switching to any other app still clears it.
        Assert.True(ProfileResolver.OnForegroundChanged(cfg, "MouseMaster.exe", "notepad.exe", "mousemaster"));
        Assert.Null(cfg.ManualOverrideProfileId);
    }

    [Fact]
    public void Manual_override_does_not_change_the_default_profile()
    {
        var cfg = ConfigWithApps();
        ProfileResolver.SelectManually(cfg, "browser");
        Assert.Equal("default", cfg.ActiveProfileId);
        Assert.Equal("browser", cfg.ManualOverrideProfileId);
        // The override applies everywhere until the foreground app changes.
        Assert.Equal("browser", ProfileResolver.Resolve(cfg, "notepad.exe")!.Id);
        Assert.Equal(ProfileSource.ManualOverride, ProfileResolver.DescribeSource(cfg, "notepad.exe", out _));

        Assert.True(ProfileResolver.OnForegroundChanged(cfg, "notepad.exe", "other.exe"));
        Assert.Null(cfg.ManualOverrideProfileId);
        // After the override ends, the default profile is still the fallback.
        Assert.Equal("default", ProfileResolver.Resolve(cfg, "other.exe")!.Id);
        Assert.Equal(ProfileSource.Manual, ProfileResolver.DescribeSource(cfg, "other.exe", out _));
    }

    [Fact]
    public void Manual_mode_ignores_app_links()
    {
        var cfg = ConfigWithApps();
        cfg.AutoMode = false;
        ProfileResolver.SelectManually(cfg, "default");
        Assert.Equal("default", ProfileResolver.Resolve(cfg, "chrome.exe")!.Id);
        Assert.Equal(ProfileSource.Manual, ProfileResolver.DescribeSource(cfg, "chrome.exe", out _));
    }

    [Fact]
    public void Disabled_master_switch_returns_no_profile()
    {
        var cfg = ConfigWithApps();
        cfg.Enabled = false;
        Assert.Null(ProfileResolver.Resolve(cfg, "chrome.exe"));
        Assert.Equal(ProfileSource.Disabled, ProfileResolver.DescribeSource(cfg, "chrome.exe", out _));
    }

    [Fact]
    public void Selecting_an_unknown_profile_throws()
    {
        var cfg = ConfigWithApps();
        Assert.Throws<ArgumentException>(() => ProfileResolver.SelectManually(cfg, "does-not-exist"));
    }

    [Theory]
    [InlineData("chrome.exe", "chrome.exe", true)]
    [InlineData("Chrome", "chrome.EXE", true)]
    [InlineData("chrome", "chrome", true)]
    [InlineData("chrome.exe", "chrome", true)]
    [InlineData("chrome.exe", "chromium.exe", false)]
    [InlineData("chrome.exe", "chrome.exe.old", false)]
    [InlineData("chrome.exe", null, false)]
    [InlineData("", "chrome.exe", false)]
    public void App_matcher_handles_case_and_exe_suffix(string pattern, string? process, bool expected)
    {
        Assert.Equal(expected, AppMatcher.Matches(pattern, process));
    }

    [Fact]
    public void App_matcher_extracts_file_name_from_a_path()
    {
        Assert.Equal("chrome.exe", AppMatcher.Normalize(@"C:\Program Files\Google\Chrome\Application\chrome.exe"));
        Assert.Equal("chrome.exe", AppMatcher.Normalize("\"chrome\""));
        Assert.True(AppMatcher.Matches("/usr/bin/firefox", "firefox.exe"));
        Assert.True(AppMatcher.MatchesAny(new[] { "code.exe", "chrome.exe" }, "chrome.exe"));
        Assert.False(AppMatcher.MatchesAny(Array.Empty<string>(), "chrome.exe"));
        Assert.True(AppMatcher.IsUsable("chrome.exe"));
        Assert.False(AppMatcher.IsUsable("not an app"));
        Assert.False(AppMatcher.IsUsable(""));
    }

    [Fact]
    public void First_linked_profile_wins_if_two_link_the_same_app()
    {
        var cfg = ConfigWithApps();
        var second = new Profile { Id = "x", Name = "Second", Apps = { "chrome.exe" } };
        cfg.Profiles.Add(second);
        Assert.Equal("browser", ProfileResolver.FindLinked(cfg.Profiles, "chrome.exe")!.Id);
    }
}

public class ProfileModelTests
{
    [Fact]
    public void SetAction_removes_none_and_stores_others()
    {
        var p = new Profile { Name = "Test" };
        p.SetAction(ButtonCatalog.X1, ButtonAction.Combo("Ctrl+C"));
        Assert.Single(p.Buttons);
        Assert.Equal(ActionKind.Combo, p.ActionFor(ButtonCatalog.X1).Kind);
        Assert.Equal(ActionKind.None, p.ActionFor(ButtonCatalog.Middle).Kind);

        p.SetAction(ButtonCatalog.X1, ButtonAction.None());
        Assert.Empty(p.Buttons);
        Assert.Equal(0, p.MappedCount);
    }

    [Fact]
    public void Clone_keeps_data_and_can_take_a_new_identity()
    {
        var p = new Profile { Id = "abc", Name = "Work", Apps = { "excel.exe" } };
        p.SetAction(ButtonCatalog.X2, ButtonAction.Combo("Ctrl+S"));

        var same = p.Clone();
        Assert.Equal("abc", same.Id);
        same.Buttons[ButtonCatalog.X2].Keys = "Ctrl+P";
        Assert.Equal("Ctrl+S", p.ActionFor(ButtonCatalog.X2).Keys);

        var copy = p.Clone(newIdentity: true);
        Assert.NotEqual("abc", copy.Id);
        Assert.Equal("Work", copy.Name);
        Assert.Equal("excel.exe", Assert.Single(copy.Apps));
        Assert.Equal("Ctrl+S", copy.ActionFor(ButtonCatalog.X2).Keys);
    }

    [Fact]
    public void Clone_survives_null_collections_and_null_actions()
    {
        var p = new Profile { Id = "broken", Name = null!, Apps = null!, Buttons = new Dictionary<int, ButtonAction> { [4] = null!, [5] = ButtonAction.Combo("Ctrl+C") } };
        var copy = p.Clone(newIdentity: true);
        Assert.Equal("", copy.Name);
        Assert.Empty(copy.Apps);
        Assert.Single(copy.Buttons);
        Assert.Equal("Ctrl+C", copy.ActionFor(5).Keys);
    }

    [Fact]
    public void Summary_lists_mapped_buttons()
    {
        var p = new Profile();
        p.SetAction(ButtonCatalog.X1, ButtonAction.Combo("PageUp"));
        p.SetAction(ButtonCatalog.X2, ButtonAction.Disabled());
        var s = p.Summary();
        Assert.Contains("4: PageUp", s);
        Assert.Contains("5: Disabled", s);
        Assert.Equal(2, p.MappedCount);
    }

    [Fact]
    public void Normalize_repairs_a_broken_config()
    {
        var cfg = new AppConfig
        {
            ActiveProfileId = "missing",
            Language = "fr",
            Theme = "neon",
            Profiles = new List<Profile>
            {
                new() { Id = "", Name = "  ", Apps = { "chrome.exe", "chrome.exe", " " } },
                new() { Id = "default", Name = "Default" },
                new() { Id = "default", Name = "Duplicate id" },
                null!,
            },
        };
        cfg.Normalize();
        Assert.Equal("en", cfg.Language);
        Assert.Equal("system", cfg.Theme);
        Assert.Equal(3, cfg.Profiles.Count);
        Assert.NotNull(cfg.FindProfile(cfg.ActiveProfileId));
        Assert.All(cfg.Profiles, p => Assert.False(string.IsNullOrWhiteSpace(p.Id)));
        Assert.All(cfg.Profiles, p => Assert.False(string.IsNullOrWhiteSpace(p.Name)));
        Assert.Equal(new[] { "chrome.exe" }, cfg.Profiles[0].Apps);
        Assert.Equal(3, cfg.Profiles.Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public void Normalize_creates_a_default_profile_when_empty()
    {
        var cfg = new AppConfig { Profiles = new List<Profile>() };
        cfg.Normalize();
        Assert.Single(cfg.Profiles);
        Assert.Equal(cfg.Profiles[0].Id, cfg.ActiveProfileId);
    }
}
