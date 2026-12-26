namespace MouseMaster.Core.Models;

/// <summary>Everything MouseMaster stores in %APPDATA%\MouseMaster\config.json.</summary>
public sealed class AppConfig
{
    public int Version { get; set; } = 1;

    /// <summary>Master enable switch (tray toggle / hotkey pause).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Switch profiles automatically when a linked app is in front.</summary>
    public bool AutoMode { get; set; } = true;

    /// <summary>The profile used when no linked app is in front.</summary>
    public string? ActiveProfileId { get; set; }

    /// <summary>Temporary profile picked from the tray in auto mode. Cleared when the foreground app changes.</summary>
    public string? ManualOverrideProfileId { get; set; }

    public string MasterHotkey { get; set; } = "Ctrl+Alt+M";

    public bool StartWithWindows { get; set; } = false;

    /// <summary>Re-send the key-down while a mapped button is held (keyboard auto-repeat style).</summary>
    public bool RepeatWhileHeld { get; set; } = false;

    /// <summary>"system", "dark" or "light".</summary>
    public string Theme { get; set; } = "system";

    /// <summary>"en" or "de".</summary>
    public string Language { get; set; } = "en";

    public bool ShowNotifications { get; set; } = true;

    public List<Profile> Profiles { get; set; } = new();

    public static AppConfig CreateDefault()
    {
        var defaultProfile = new Profile { Id = "default", Name = "Default" };
        defaultProfile.SetAction(ButtonCatalog.X1, ButtonAction.Combo("PageUp"));
        defaultProfile.SetAction(ButtonCatalog.X2, ButtonAction.Combo("PageDown"));

        var browserProfile = new Profile { Id = "browser", Name = "Browser" };
        browserProfile.SetAction(ButtonCatalog.X1, ButtonAction.Combo("BrowserBack"));
        browserProfile.SetAction(ButtonCatalog.X2, ButtonAction.Combo("BrowserForward"));
        browserProfile.SetAction(ButtonCatalog.Middle, ButtonAction.Combo("Ctrl+T"));

        return new AppConfig
        {
            Enabled = true,
            AutoMode = true,
            ActiveProfileId = defaultProfile.Id,
            Profiles = new List<Profile> { defaultProfile, browserProfile },
        };
    }

    /// <summary>Repairs broken values after load or import and makes sure there is at least one profile.</summary>
    public void Normalize()
    {
        Version = 1;
        if (Profiles == null) Profiles = new List<Profile>();

        // Drop null profiles and duplicate ids, then fix empty names / null collections.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var clean = new List<Profile>();
        foreach (var p in Profiles)
        {
            if (p == null) continue;
            if (string.IsNullOrWhiteSpace(p.Id) || !seen.Add(p.Id)) p.Id = Profile.NewId();
            seen.Add(p.Id);
            if (string.IsNullOrWhiteSpace(p.Name)) p.Name = "Profile";
            p.Name = p.Name.Trim();
            p.Buttons ??= new Dictionary<int, ButtonAction>();
            p.Apps ??= new List<string>();
            p.Apps = p.Apps.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var badKeys = p.Buttons.Where(kv => kv.Value == null || kv.Value.Kind == ActionKind.None || kv.Key < 3).Select(kv => kv.Key).ToList();
            foreach (var k in badKeys) p.Buttons.Remove(k);
            foreach (var kv in p.Buttons) kv.Value.Steps ??= new List<MacroStep>();
            clean.Add(p);
        }
        Profiles = clean;

        if (Profiles.Count == 0)
        {
            var def = new Profile { Id = "default", Name = "Default" };
            def.SetAction(ButtonCatalog.X1, ButtonAction.Combo("PageUp"));
            def.SetAction(ButtonCatalog.X2, ButtonAction.Combo("PageDown"));
            Profiles.Add(def);
        }

        if (string.IsNullOrWhiteSpace(ActiveProfileId) || Profiles.All(p => !string.Equals(p.Id, ActiveProfileId, StringComparison.OrdinalIgnoreCase)))
            ActiveProfileId = Profiles[0].Id;

        if (!string.IsNullOrWhiteSpace(ManualOverrideProfileId) && Profiles.All(p => !string.Equals(p.Id, ManualOverrideProfileId, StringComparison.OrdinalIgnoreCase)))
            ManualOverrideProfileId = null;

        // Only a missing (null) value falls back to the default. An explicit empty string means "no hotkey".
        MasterHotkey = MasterHotkey == null ? "Ctrl+Alt+M" : MasterHotkey.Trim();
        if (Theme is not ("system" or "dark" or "light")) Theme = "system";
        if (Language is not ("en" or "de")) Language = "en";
    }

    public Profile? FindProfile(string? id)
        => id == null ? null : Profiles.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    public bool IsValid()
        => Profiles.Count > 0 && FindProfile(ActiveProfileId) != null;
}
