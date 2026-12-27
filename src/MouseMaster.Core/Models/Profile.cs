namespace MouseMaster.Core.Models;

/// <summary>A set of button mappings, optionally linked to one or more apps.</summary>
public sealed class Profile
{
    public string Id { get; set; } = NewId();

    public string Name { get; set; } = "New profile";

    /// <summary>Mappings keyed by mouse button number. Unmapped buttons pass through.</summary>
    public Dictionary<int, ButtonAction> Buttons { get; set; } = new();

    /// <summary>Process names this profile switches to automatically, e.g. "chrome.exe".</summary>
    public List<string> Apps { get; set; } = new();

    public static string NewId() => Guid.NewGuid().ToString("N")[..8];

    public ButtonAction ActionFor(int button)
        => Buttons.TryGetValue(button, out var action) && action != null ? action : ButtonAction.None();

    public void SetAction(int button, ButtonAction? action)
    {
        if (action == null || action.Kind == ActionKind.None) Buttons.Remove(button);
        else Buttons[button] = action;
    }

    public Profile Clone(bool newIdentity = false) => new()
    {
        Id = newIdentity ? NewId() : Id,
        Name = Name ?? "",
        Buttons = (Buttons ?? new Dictionary<int, ButtonAction>())
            .Where(kv => kv.Value != null)
            .ToDictionary(kv => kv.Key, kv => kv.Value.Clone()),
        Apps = (Apps ?? new List<string>()).ToList(),
    };

    /// <summary>Number of mapped buttons (anything other than pass-through).</summary>
    public int MappedCount => Buttons.Count(kv => kv.Value != null && kv.Value.Kind != ActionKind.None);

    /// <summary>Short technical summary like "4: PageUp · 5: PageDown".</summary>
    public string Summary(int maxItems = 4)
    {
        var parts = Buttons
            .Where(kv => kv.Value != null && kv.Value.Kind != ActionKind.None)
            .OrderBy(kv => kv.Key)
            .Select(kv => $"{kv.Key}: {(kv.Value.Kind == ActionKind.Disabled ? "Disabled" : kv.Value.Summarize())}")
            .Take(maxItems)
            .ToList();
        var text = parts.Count == 0 ? "(no mappings)" : string.Join("  \u00b7  ", parts);
        if (MappedCount > maxItems) text += $"  +{MappedCount - maxItems}";
        return text;
    }
}
