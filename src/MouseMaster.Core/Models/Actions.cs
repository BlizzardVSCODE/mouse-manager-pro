using MouseMaster.Core.Keys;

namespace MouseMaster.Core.Models;

public enum ActionKind
{
    /// <summary>Not mapped: the button keeps its normal Windows function.</summary>
    None = 0,
    /// <summary>The button is swallowed and does nothing.</summary>
    Disabled = 1,
    /// <summary>A single key or a key combo such as Ctrl+Shift+T.</summary>
    Combo = 2,
    /// <summary>Keys typed one after another.</summary>
    Sequence = 3,
    /// <summary>Keys, combos and delays, with repeat.</summary>
    Macro = 4,
}

public static class MacroStepKinds
{
    public const string Keys = "keys";
    public const string Delay = "delay";
}

public sealed class MacroStep
{
    public string Kind { get; set; } = MacroStepKinds.Keys;
    public string Keys { get; set; } = "";
    public int DelayMs { get; set; }

    public bool IsDelay => string.Equals(Kind, MacroStepKinds.Delay, StringComparison.OrdinalIgnoreCase);

    public static MacroStep Key(string keys) => new() { Kind = MacroStepKinds.Keys, Keys = keys };
    public static MacroStep Delay(int milliseconds) => new() { Kind = MacroStepKinds.Delay, DelayMs = Math.Max(0, milliseconds) };

    public MacroStep Clone() => new() { Kind = Kind, Keys = Keys, DelayMs = DelayMs };

    public string Describe() => IsDelay ? $"{DelayMs} ms" : Keys;
}

public sealed class ButtonAction
{
    public ActionKind Kind { get; set; } = ActionKind.None;

    /// <summary>Key or combo for <see cref="ActionKind.Combo"/>, e.g. "Ctrl+Shift+T" or "MediaPlayPause".</summary>
    public string Keys { get; set; } = "";

    /// <summary>Steps for <see cref="ActionKind.Sequence"/> and <see cref="ActionKind.Macro"/>.</summary>
    public List<MacroStep> Steps { get; set; } = new();

    /// <summary>How many times a sequence or macro plays. 1..100.</summary>
    public int Repeat { get; set; } = 1;

    /// <summary>For <see cref="ActionKind.Combo"/>: hold the keys while the mouse button is held.</summary>
    public bool Hold { get; set; } = true;

    public bool IsPassThrough => Kind == ActionKind.None;

    public static ButtonAction None() => new() { Kind = ActionKind.None };

    public static ButtonAction Disabled() => new() { Kind = ActionKind.Disabled };

    public static ButtonAction Combo(string keys, bool hold = true) => new()
    {
        Kind = ActionKind.Combo,
        Keys = keys.Trim(),
        Hold = hold,
        Repeat = 1,
    };

    public static ButtonAction Sequence(IEnumerable<string> keys) => new()
    {
        Kind = ActionKind.Sequence,
        Steps = keys.Select(k => MacroStep.Key(k.Trim())).ToList(),
        Repeat = 1,
    };

    public static ButtonAction Macro(IEnumerable<MacroStep> steps, int repeat = 1) => new()
    {
        Kind = ActionKind.Macro,
        Steps = steps.Select(s => s.Clone()).ToList(),
        Repeat = Math.Clamp(repeat, 1, 100),
    };

    public ButtonAction Clone() => new()
    {
        Kind = Kind,
        Keys = Keys,
        Steps = Steps.Select(s => s.Clone()).ToList(),
        Repeat = Repeat,
        Hold = Hold,
    };

    /// <summary>
    /// Converts a plain text action like the free Mouse Manager used:
    /// "Disabled", a combo ("PageUp", "Ctrl+C") or empty.
    /// </summary>
    public static ButtonAction ParseLegacy(string? text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0) return None();
        if (string.Equals(t, "Disabled", StringComparison.OrdinalIgnoreCase)) return Disabled();
        // Old profiles stored simultaneous keys separated by spaces (e.g. "Ctrl PageUp").
        if (t.Contains(' '))
        {
            var parts = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1 && KeyCatalog.TryParseModifier(parts[0], out _) && parts.Length == 2)
                return Combo(parts[0] + "+" + parts[1]);
            return Sequence(parts);
        }
        return Combo(t);
    }

    /// <summary>Neutral one-line summary (not localized) used in logs and test output.</summary>
    public string Summarize()
    {
        switch (Kind)
        {
            case ActionKind.None: return "";
            case ActionKind.Disabled: return "Disabled";
            case ActionKind.Combo:
                return Hold ? Keys : Keys + " (tap)";
            case ActionKind.Sequence:
                var text = string.Join(" \u2192 ", Steps.Select(s => s.Describe()));
                return Repeat > 1 ? $"{text} \u00d7 {Repeat}" : text;
            case ActionKind.Macro:
                var macro = string.Join(" ", Steps.Select(s => s.IsDelay ? $"wait {s.DelayMs}ms" : s.Keys));
                return Repeat > 1 ? $"Macro [{macro}] \u00d7 {Repeat}" : $"Macro [{macro}]";
            default: return "";
        }
    }
}

public static class ActionValidator
{
    public const int MinRepeat = 1;
    public const int MaxRepeat = 100;
    public const int MaxDelayMs = 600_000;

    /// <summary>Returns a list of human readable problems. Empty means the action is valid.</summary>
    public static List<string> Validate(ButtonAction? action)
    {
        var errors = new List<string>();
        if (action == null) return errors;

        switch (action.Kind)
        {
            case ActionKind.None:
            case ActionKind.Disabled:
                return errors;

            case ActionKind.Combo:
                if (!KeyCombo.TryParse(action.Keys, out _, out var comboError))
                    errors.Add(comboError ?? "The shortcut is not valid.");
                break;

            case ActionKind.Sequence:
                if (action.Steps.Count == 0) errors.Add("Add at least one key.");
                for (var i = 0; i < action.Steps.Count; i++)
                {
                    var step = action.Steps[i];
                    if (step.IsDelay)
                    {
                        if (step.DelayMs < 0 || step.DelayMs > MaxDelayMs) errors.Add($"Step {i + 1}: the delay must be 0 to {MaxDelayMs} ms.");
                    }
                    else if (!KeyCombo.TryParse(step.Keys, out _, out var e))
                    {
                        errors.Add($"Step {i + 1}: {e}");
                    }
                }
                break;

            case ActionKind.Macro:
                if (action.Steps.Count == 0) errors.Add("Add at least one step.");
                for (var i = 0; i < action.Steps.Count; i++)
                {
                    var step = action.Steps[i];
                    if (step.IsDelay)
                    {
                        if (step.DelayMs < 0 || step.DelayMs > MaxDelayMs) errors.Add($"Step {i + 1}: the delay must be 0 to {MaxDelayMs} ms.");
                    }
                    else if (!KeyCombo.TryParse(step.Keys, out _, out var e))
                    {
                        errors.Add($"Step {i + 1}: {e}");
                    }
                }
                break;
        }

        if ((action.Kind == ActionKind.Sequence || action.Kind == ActionKind.Macro) && (action.Repeat < MinRepeat || action.Repeat > MaxRepeat))
            errors.Add($"Repeat must be between {MinRepeat} and {MaxRepeat}.");

        return errors;
    }

    public static bool IsValid(ButtonAction? action) => Validate(action).Count == 0;
}
