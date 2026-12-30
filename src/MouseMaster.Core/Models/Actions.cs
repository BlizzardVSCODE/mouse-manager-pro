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
    /// <summary>Types a line of text into the active app.</summary>
    TypeText = 5,
    /// <summary>Starts a program or file by its path.</summary>
    OpenProgram = 6,
    /// <summary>Opens a folder in File Explorer.</summary>
    OpenFolder = 7,
    /// <summary>Opens a web address in the default browser.</summary>
    OpenUrl = 8,
    /// <summary>Locks Windows and shows the sign-in screen.</summary>
    LockPc = 9,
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

    /// <summary>Text for <see cref="ActionKind.TypeText"/>, path for OpenProgram and OpenFolder, address for OpenUrl.</summary>
    public string Target { get; set; } = "";

    /// <summary>Optional command line arguments for <see cref="ActionKind.OpenProgram"/>.</summary>
    public string Arguments { get; set; } = "";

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

    public static ButtonAction TypeText(string text) => new()
    {
        Kind = ActionKind.TypeText,
        Target = text ?? "",
    };

    public static ButtonAction OpenProgram(string path, string arguments = "") => new()
    {
        Kind = ActionKind.OpenProgram,
        Target = (path ?? "").Trim(),
        Arguments = (arguments ?? "").Trim(),
    };

    public static ButtonAction OpenFolder(string path) => new()
    {
        Kind = ActionKind.OpenFolder,
        Target = (path ?? "").Trim(),
    };

    public static ButtonAction OpenUrl(string url) => new()
    {
        Kind = ActionKind.OpenUrl,
        Target = (url ?? "").Trim(),
    };

    public static ButtonAction LockPc() => new() { Kind = ActionKind.LockPc };

    public ButtonAction Clone() => new()
    {
        Kind = Kind,
        Keys = Keys,
        Steps = (Steps ?? new List<MacroStep>()).Where(s => s != null).Select(s => s.Clone()).ToList(),
        Repeat = Repeat,
        Hold = Hold,
        Target = Target,
        Arguments = Arguments,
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
                var text = string.Join(" \u2192 ", (Steps ?? new List<MacroStep>()).Where(s => s != null).Select(s => s.Describe()));
                return Repeat > 1 ? $"{text} \u00d7 {Repeat}" : text;
            case ActionKind.Macro:
                var macro = string.Join(" ", (Steps ?? new List<MacroStep>()).Where(s => s != null).Select(s => s.IsDelay ? $"wait {s.DelayMs}ms" : s.Keys));
                return Repeat > 1 ? $"Macro [{macro}] \u00d7 {Repeat}" : $"Macro [{macro}]";
            case ActionKind.TypeText: return $"Type: {Target}";
            case ActionKind.OpenProgram: return Arguments.Length > 0 ? $"Open: {Target} {Arguments}" : $"Open: {Target}";
            case ActionKind.OpenFolder: return $"Folder: {Target}";
            case ActionKind.OpenUrl: return $"URL: {Target}";
            case ActionKind.LockPc: return "Lock PC";
            default: return "";
        }
    }
}

public static class ActionValidator
{
    public const int MinRepeat = 1;
    public const int MaxRepeat = 100;
    public const int MaxDelayMs = 600_000;
    public const int MaxTextLength = 2000;
    public const int MaxTargetLength = 1000;
    public const int MaxSteps = 500;

    /// <summary>Returns a list of human readable problems. Empty means the action is valid.</summary>
    public static List<string> Validate(ButtonAction? action)
    {
        var errors = new List<string>();
        if (action == null) return errors;

        switch (action.Kind)
        {
            case ActionKind.None:
            case ActionKind.Disabled:
            case ActionKind.LockPc:
                return errors;

            case ActionKind.TypeText:
                if (string.IsNullOrEmpty(action.Target)) errors.Add("Enter the text to type.");
                else if (action.Target.Length > MaxTextLength) errors.Add($"Keep the text under {MaxTextLength} characters.");
                break;

            case ActionKind.OpenProgram:
                if (string.IsNullOrWhiteSpace(action.Target)) errors.Add("Enter a program or file path.");
                else if (action.Target.Length > MaxTargetLength) errors.Add($"Keep the path under {MaxTargetLength} characters.");
                else if (HasControlChars(action.Target) || HasControlChars(action.Arguments)) errors.Add("The path and arguments must not contain line breaks or control characters.");
                else if (action.Target.Contains('"')) errors.Add("The path must not contain quote characters.");
                else if (action.Target.Contains("://", StringComparison.Ordinal)) errors.Add("Enter a program or file path, not a web or protocol address. Use the URL action for web addresses.");
                break;

            case ActionKind.OpenFolder:
                if (string.IsNullOrWhiteSpace(action.Target)) errors.Add("Enter a folder path.");
                else if (action.Target.Length > MaxTargetLength) errors.Add($"Keep the path under {MaxTargetLength} characters.");
                else if (HasControlChars(action.Target)) errors.Add("The folder path must not contain line breaks or control characters.");
                else if (action.Target.Contains('"')) errors.Add("The folder path must not contain quote characters.");
                break;

            case ActionKind.OpenUrl:
                if (string.IsNullOrWhiteSpace(action.Target)) errors.Add("Enter a web address.");
                else if (!IsWebAddress(action.Target)) errors.Add("Enter a web address that starts with http:// or https://.");
                break;

            case ActionKind.Combo:
                if (!KeyCombo.TryParse(action.Keys, out _, out var comboError))
                    errors.Add(comboError ?? "The shortcut is not valid.");
                break;

            case ActionKind.Sequence:
            case ActionKind.Macro:
            {
                var steps = action.Steps ?? new List<MacroStep>();
                if (steps.Count == 0) errors.Add(action.Kind == ActionKind.Sequence ? "Add at least one key." : "Add at least one step.");
                else if (steps.Count > MaxSteps) errors.Add($"Keep the action under {MaxSteps} steps.");
                for (var i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    if (step == null) { errors.Add($"Step {i + 1} is empty."); continue; }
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
        }

        if ((action.Kind == ActionKind.Sequence || action.Kind == ActionKind.Macro) && (action.Repeat < MinRepeat || action.Repeat > MaxRepeat))
            errors.Add($"Repeat must be between {MinRepeat} and {MaxRepeat}.");

        return errors;
    }

    public static bool IsValid(ButtonAction? action) => Validate(action).Count == 0;

    /// <summary>True for an absolute http or https web address.</summary>
    public static bool IsWebAddress(string? text)
        => Uri.TryCreate((text ?? "").Trim(), UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
           && !string.IsNullOrWhiteSpace(uri.Host);

    /// <summary>True when the text has a line break or another control character that can split a shell command line.</summary>
    public static bool HasControlChars(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (var c in text)
        {
            if (c < 0x20 || c == 0x7F) return true;
        }
        return false;
    }
}
