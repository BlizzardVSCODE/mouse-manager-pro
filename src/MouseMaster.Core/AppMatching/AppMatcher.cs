namespace MouseMaster.Core.AppMatching;

/// <summary>Matches process names such as "chrome.exe" against linked apps of profiles.</summary>
public static class AppMatcher
{
    /// <summary>
    /// Normalizes an app name or a full path: keeps only the file name, removes quotes and spaces,
    /// lowercases it and makes sure it ends with ".exe".
    /// </summary>
    public static string Normalize(string? app)
    {
        if (string.IsNullOrWhiteSpace(app)) return "";
        var value = app.Trim().Trim('"').Trim();
        if (value.Length == 0) return "";

        // Keep only the file name part of a full path.
        var slash = value.LastIndexOfAny(new[] { '\\', '/' });
        if (slash >= 0 && slash < value.Length - 1) value = value[(slash + 1)..];

        value = value.Trim().ToLowerInvariant();
        if (value.Length == 0) return "";
        if (!value.EndsWith(".exe", StringComparison.Ordinal)) value += ".exe";
        return value;
    }

    /// <summary>True when the process name matches one of the linked app patterns.</summary>
    public static bool Matches(string? pattern, string? processName)
    {
        var p = Normalize(pattern);
        var n = Normalize(processName);
        if (p.Length == 0 || n.Length == 0) return false;
        return string.Equals(p, n, StringComparison.Ordinal);
    }

    public static bool MatchesAny(IEnumerable<string>? patterns, string? processName)
    {
        if (patterns == null) return false;
        var n = Normalize(processName);
        if (n.Length == 0) return false;
        foreach (var pattern in patterns)
        {
            if (Matches(pattern, n)) return true;
        }
        return false;
    }

    /// <summary>Returns a clean display form ("chrome.exe") or an empty string if invalid.</summary>
    public static string Clean(string? app)
    {
        var value = app?.Trim().Trim('"').Trim() ?? "";
        if (value.Length == 0) return "";
        var slash = value.LastIndexOfAny(new[] { '\\', '/' });
        if (slash >= 0 && slash < value.Length - 1) value = value[(slash + 1)..];
        return value.ToLowerInvariant();
    }

    /// <summary>True if the text looks like a usable app entry (has at least one character before .exe).</summary>
    public static bool IsUsable(string? app)
    {
        var n = Normalize(app);
        return n.Length > 4 && n.IndexOfAny(new[] { ' ', '*', '?', '<', '>', '|', ':', '"' }) < 0;
    }
}
