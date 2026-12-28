using MouseMaster.Core.Models;

namespace MouseMaster.Core.AppMatching;

/// <summary>
/// Pure logic that decides which profile is active.
/// Auto mode: a profile linked to the foreground app wins; otherwise the manual override (if any);
/// otherwise the selected default profile. Manual override is cleared when the foreground app changes.
/// </summary>
public static class ProfileResolver
{
    public static Profile? FindLinked(IEnumerable<Profile> profiles, string? foregroundProcess)
    {
        if (string.IsNullOrWhiteSpace(foregroundProcess)) return null;
        return profiles.FirstOrDefault(p => AppMatcher.MatchesAny(p.Apps, foregroundProcess));
    }

    public static Profile? Resolve(AppConfig config, string? foregroundProcess)
    {
        if (config == null || !config.Enabled) return null;
        var profiles = config.Profiles;

        if (config.AutoMode)
        {
            var overridden = config.FindProfile(config.ManualOverrideProfileId);
            if (overridden != null) return overridden;

            var linked = FindLinked(profiles, foregroundProcess);
            if (linked != null) return linked;
        }

        return config.FindProfile(config.ActiveProfileId) ?? profiles.FirstOrDefault();
    }

    /// <summary>
    /// Call when the foreground process changes. Clears the manual override so auto mode can take over again.
    /// Returns true when an override was cleared. Changes to <paramref name="ignoreProcess"/> (the remapper's own
    /// process, e.g. while the user is editing its window) never clear the override.
    /// </summary>
    public static bool OnForegroundChanged(AppConfig config, string? oldProcess, string? newProcess, string? ignoreProcess = null)
    {
        if (config == null) return false;
        var next = AppMatcher.Normalize(newProcess);
        if (string.Equals(AppMatcher.Normalize(oldProcess), next, StringComparison.Ordinal))
            return false;
        if (!string.IsNullOrEmpty(ignoreProcess) && string.Equals(next, AppMatcher.Normalize(ignoreProcess), StringComparison.Ordinal))
            return false;
        if (config.ManualOverrideProfileId == null) return false;
        config.ManualOverrideProfileId = null;
        return true;
    }

    /// <summary>Picks a profile manually (tray or UI). In auto mode this becomes a temporary override.</summary>
    public static void SelectManually(AppConfig config, string profileId)
    {
        var profile = config.FindProfile(profileId) ?? throw new ArgumentException("Profile not found: " + profileId, nameof(profileId));
        if (config.AutoMode)
        {
            // A manual pick in auto mode is temporary. Keep the default profile unchanged.
            config.ManualOverrideProfileId = profile.Id;
        }
        else
        {
            config.ActiveProfileId = profile.Id;
            config.ManualOverrideProfileId = null;
        }
    }

    /// <summary>Describes where the effective profile came from. Used by the UI and the tray.</summary>
    public static ProfileSource DescribeSource(AppConfig config, string? foregroundProcess, out Profile? profile)
    {
        profile = Resolve(config, foregroundProcess);
        if (profile == null) return ProfileSource.Disabled;
        if (config.AutoMode)
        {
            if (config.FindProfile(config.ManualOverrideProfileId) != null) return ProfileSource.ManualOverride;
            if (FindLinked(config.Profiles, foregroundProcess) is { } linked && ReferenceEquals(linked, profile)) return ProfileSource.AutoApp;
        }
        return ProfileSource.Manual;
    }
}

public enum ProfileSource
{
    Disabled,
    Manual,
    ManualOverride,
    AutoApp,
}
