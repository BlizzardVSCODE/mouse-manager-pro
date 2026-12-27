using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;

namespace MouseMaster.Core.Models;

/// <summary>One entry in the action palette: a name, a one-line description and a keycap chip.</summary>
public sealed class CatalogAction
{
    public string Id { get; init; } = "";
    public string GroupKey { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Chip { get; init; } = "";
    public string[] Terms { get; init; } = Array.Empty<string>();
    /// <summary>True when the action is one key combo and can be used as a macro or sequence step.</summary>
    public bool IsKeyStep { get; init; }
    /// <summary>True when the app must ask for a value before it can build the action.</summary>
    public bool NeedsInput { get; init; }
    public bool IsCustom { get; init; }
    public Func<ButtonAction> Build { get; init; } = () => ButtonAction.None();
}

/// <summary>Remembers the last actions picked from the palette, newest first.</summary>
public static class RecentActions
{
    public const int MaxItems = 5;
    private static readonly object Gate = new();
    private static readonly List<string> Items = new();

    public static IReadOnlyList<string> Ids
    {
        get { lock (Gate) return Items.ToList(); }
    }

    public static void Touch(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        lock (Gate)
        {
            Items.Remove(id);
            Items.Insert(0, id);
            if (Items.Count > MaxItems) Items.RemoveRange(MaxItems, Items.Count - MaxItems);
        }
    }

    public static void Clear()
    {
        lock (Gate) Items.Clear();
    }
}

/// <summary>Every action the app can do, in palette order. Localized names come from the L catalog.</summary>
public static class ActionCatalog
{
    private static readonly (string Id, string Group, string Chip, string Terms, bool KeyStep, bool NeedsInput)[] Specs =
    {
        // Common shortcuts
        ("copy", "palette.group.common", "Ctrl+C", "clipboard duplicate", true, false),
        ("paste", "palette.group.common", "Ctrl+V", "clipboard insert copy", true, false),
        ("cut", "palette.group.common", "Ctrl+X", "clipboard remove copy", true, false),
        ("undo", "palette.group.common", "Ctrl+Z", "revert last change", true, false),
        ("redo", "palette.group.common", "Ctrl+Y", "repeat change", true, false),
        ("selectall", "palette.group.common", "Ctrl+A", "select everything", true, false),
        ("save", "palette.group.common", "Ctrl+S", "store file", true, false),
        ("find", "palette.group.common", "Ctrl+F", "search text", true, false),
        ("print", "palette.group.common", "Ctrl+P", "printer paper", true, false),
        ("newtab", "palette.group.common", "Ctrl+T", "browser tab", true, false),
        ("closetab", "palette.group.common", "Ctrl+W", "browser tab", true, false),
        ("reopentab", "palette.group.common", "Ctrl+Shift+T", "browser tab restore", true, false),
        ("showdesktop", "palette.group.common", "Win+D", "minimize all windows desktop", true, false),
        ("taskmanager", "palette.group.common", "Ctrl+Shift+Esc", "processes cpu task", true, false),
        ("explorer", "palette.group.common", "Win+E", "file explorer files folder", true, false),
        ("run", "palette.group.common", "Win+R", "windows run command", true, false),
        ("screenshot", "palette.group.common", "PrintScreen", "screenshot screen capture snip print screen", true, false),

        // Media and volume
        ("volumeup", "palette.group.media", "VolumeUp", "media volume vol sound louder", true, false),
        ("volumedown", "palette.group.media", "VolumeDown", "media volume vol sound quieter", true, false),
        ("mute", "palette.group.media", "VolumeMute", "media volume vol mute silence sound", true, false),
        ("playpause", "palette.group.media", "MediaPlayPause", "media play pause music video", true, false),
        ("nexttrack", "palette.group.media", "MediaNextTrack", "media next track song music", true, false),
        ("prevtrack", "palette.group.media", "MediaPrevTrack", "media previous prev track song music", true, false),
        ("mediastop", "palette.group.media", "MediaStop", "media stop music", true, false),

        // Browser keys
        ("browserback", "palette.group.browser", "BrowserBack", "browser back web page previous", true, false),
        ("browserforward", "palette.group.browser", "BrowserForward", "browser forward next web page", true, false),
        ("browserrefresh", "palette.group.browser", "BrowserRefresh", "browser refresh reload web page", true, false),
        ("browserstop", "palette.group.browser", "BrowserStop", "browser stop loading web page", true, false),
        ("browserhome", "palette.group.browser", "BrowserHome", "browser home start page", true, false),
        ("browsersearch", "palette.group.browser", "BrowserSearch", "browser search web", true, false),
        ("favorites", "palette.group.browser", "BrowserFavorites", "browser favorites bookmarks", true, false),

        // Keys, text and control
        ("typetext", "palette.group.keys", "Text", "type text write string letters", false, true),
        ("sequence", "palette.group.keys", "Seq", "sequence keys one after another", false, false),
        ("macro", "palette.group.keys", "Macro", "macro keys repeat record steps", false, false),
        ("passthrough", "palette.group.keys", "Pass", "pass through normal windows function none", false, false),
        ("disable", "palette.group.keys", "Off", "disable off nothing block swallowed", false, false),

        // Programs and system
        ("openprogram", "palette.group.system", "App", "open program app start launch run exe", false, true),
        ("openfolder", "palette.group.system", "Folder", "open folder explorer directory files", false, true),
        ("openurl", "palette.group.system", "URL", "open url web link website address browser", false, true),
        ("lockpc", "palette.group.system", "Win+L", "lock pc windows screen workstation", false, false),
    };

    /// <summary>All catalog entries for the current language, in palette order.</summary>
    public static IReadOnlyList<CatalogAction> All()
    {
        var list = new List<CatalogAction>(Specs.Length);
        foreach (var s in Specs)
        {
            var id = s.Id;
            list.Add(new CatalogAction
            {
                Id = id,
                GroupKey = s.Group,
                Name = L.T("act." + id + ".name"),
                Description = L.T("act." + id + ".desc"),
                Chip = s.Chip,
                Terms = s.Terms.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                IsKeyStep = s.KeyStep,
                NeedsInput = s.NeedsInput,
                Build = () => BuildAction(id, s.Chip),
            });
        }
        return list;
    }

    private static ButtonAction BuildAction(string id, string chip) => id switch
    {
        "sequence" => new ButtonAction { Kind = ActionKind.Sequence },
        "macro" => new ButtonAction { Kind = ActionKind.Macro },
        "passthrough" => ButtonAction.None(),
        "disable" => ButtonAction.Disabled(),
        "lockpc" => ButtonAction.LockPc(),
        "typetext" => ButtonAction.TypeText(""),
        "openprogram" => ButtonAction.OpenProgram(""),
        "openfolder" => ButtonAction.OpenFolder(""),
        "openurl" => ButtonAction.OpenUrl(""),
        _ => ButtonAction.Combo(chip),
    };

    /// <summary>Localized group title for a group key.</summary>
    public static string GroupTitle(string groupKey) => L.T(groupKey);

    /// <summary>Finds a catalog entry by id, or null.</summary>
    public static CatalogAction? Find(string id) => All().FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Case-insensitive fuzzy search over the action catalog, plus the free-form shortcut entry.</summary>
public static class ActionSearch
{
    public const int VisibleLimit = 8;

    /// <summary>
    /// Returns matching actions, best first. A leading "/" is allowed and ignored.
    /// When the query parses as a key combo and no chip matches it exactly, a custom entry is added first.
    /// With an empty query, recent picks come first.
    /// </summary>
    public static IReadOnlyList<CatalogAction> Search(string? query, bool keyOnly = false)
    {
        var q = (query ?? "").Trim();
        if (q.StartsWith('/')) q = q[1..].Trim();
        var all = ActionCatalog.All().Where(a => !keyOnly || a.IsKeyStep).ToList();

        if (q.Length == 0)
        {
            if (keyOnly) return all;
            var result = new List<CatalogAction>();
            foreach (var id in RecentActions.Ids)
            {
                var entry = all.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));
                if (entry == null) continue;
                result.Add(new CatalogAction
                {
                    Id = entry.Id,
                    GroupKey = "palette.group.recent",
                    Name = entry.Name,
                    Description = entry.Description,
                    Chip = entry.Chip,
                    Terms = entry.Terms,
                    IsKeyStep = entry.IsKeyStep,
                    NeedsInput = entry.NeedsInput,
                    IsCustom = entry.IsCustom,
                    Build = entry.Build,
                });
            }
            result.AddRange(all);
            return result;
        }

        var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var scored = new List<(CatalogAction Action, int Score, int Index)>();
        for (var i = 0; i < all.Count; i++)
        {
            var score = Score(all[i], q, tokens);
            if (score > 0) scored.Add((all[i], score, i));
        }

        var ordered = scored
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Index)
            .Select(s => s.Action)
            .ToList();

        if (KeyCombo.TryParse(q, out var combo, out _))
        {
            var display = combo.ToDisplayString();
            var exact = all.Any(a => string.Equals(a.Chip, display, StringComparison.OrdinalIgnoreCase));
            if (!exact)
            {
                var custom = new CatalogAction
                {
                    Id = "custom:" + display,
                    GroupKey = "palette.group.keys",
                    Name = L.F("palette.custom", display),
                    Description = L.T("palette.customDesc"),
                    Chip = display,
                    IsKeyStep = true,
                    IsCustom = true,
                    Build = () => ButtonAction.Combo(display),
                };
                ordered.Insert(0, custom);
            }
        }

        return ordered;
    }

    private static int Score(CatalogAction action, string query, string[] tokens)
    {
        var total = 0;
        foreach (var token in tokens)
        {
            var s = ScoreToken(action, token);
            if (s == 0) return 0;
            total += s;
        }
        if (string.Equals(action.Name, query, StringComparison.OrdinalIgnoreCase)) total += 200;
        else if (action.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase)) total += 80;
        return total;
    }

    private static int ScoreToken(CatalogAction action, string token)
    {
        var name = action.Name;
        var chip = action.Chip;
        var desc = action.Description;
        var best = 0;

        if (name.StartsWith(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 100);
        else if (name.Contains(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 70);
        if (string.Equals(chip, token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 110);
        else if (chip.StartsWith(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 75);
        else if (chip.Contains(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 45);
        if (desc.Contains(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 40);
        foreach (var term in action.Terms)
        {
            if (string.Equals(term, token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 60);
            else if (term.StartsWith(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 50);
            else if (term.Contains(token, StringComparison.OrdinalIgnoreCase)) best = Math.Max(best, 30);
        }
        if (best > 0) return best;

        // Fuzzy fallback: letters of the token appear in order in the name.
        if (IsSubsequence(name, token)) return 12;
        foreach (var term in action.Terms)
            if (IsSubsequence(term, token)) return 8;
        return 0;
    }

    private static bool IsSubsequence(string text, string token)
    {
        var ti = 0;
        foreach (var c in text)
        {
            if (ti < token.Length && char.ToLowerInvariant(c) == char.ToLowerInvariant(token[ti])) ti++;
            if (ti == token.Length) return true;
        }
        return token.Length == 0;
    }
}
