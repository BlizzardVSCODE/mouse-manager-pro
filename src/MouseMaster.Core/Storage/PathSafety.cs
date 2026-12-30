namespace MouseMaster.Core.Storage;

/// <summary>Small helpers that keep text from the environment or the user safe to use as a file name.</summary>
public static class PathSafety
{
    /// <summary>
    /// Returns a plain file name stem: only ASCII letters, digits, '-' and '_'.
    /// Path separators, dots and ".." never survive, so the result cannot leave its folder.
    /// Returns an empty string when nothing safe is left.
    /// </summary>
    public static string SafeFileStem(string? stem, int maxLength = 100)
    {
        if (string.IsNullOrWhiteSpace(stem)) return "";
        if (maxLength < 1) maxLength = 1;
        var kept = new List<char>(stem.Length);
        foreach (var c in stem.Trim())
        {
            if (c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-' or '_')
                kept.Add(c);
            if (kept.Count >= maxLength) break;
        }
        return new string(kept.ToArray());
    }
}
