using System.Text;

namespace MouseMaster.Core.Keys;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>Virtual key table and key name catalog (Windows virtual-key codes).</summary>
public static class KeyCatalog
{
    public const int VkShift = 0x10;
    public const int VkControl = 0x11;
    public const int VkMenu = 0x12; // Alt
    public const int VkLWin = 0x5B;
    public const int VkRWin = 0x5C;

    private static readonly Dictionary<string, int> NameToVk = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<int, string> VkToName = new();

    static KeyCatalog()
    {
        // Letters
        for (var c = 'A'; c <= 'Z'; c++) Add(c.ToString(), c);
        // Top row digits
        for (var d = 0; d <= 9; d++) Add(d.ToString(), 0x30 + d);
        // Function keys
        for (var i = 1; i <= 24; i++) Add("F" + i, 0x6F + i);

        Add("Escape", 0x1B); AddAlias("Esc", "Escape");
        Add("Tab", 0x09);
        Add("CapsLock", 0x14);
        Add("Backspace", 0x08); AddAlias("Back", "Backspace");
        Add("Enter", 0x0D); AddAlias("Return", "Enter");
        Add("Space", 0x20); AddAlias("Spacebar", "Space");
        Add("Insert", 0x2D); AddAlias("Ins", "Insert");
        Add("Delete", 0x2E); AddAlias("Del", "Delete");
        Add("Home", 0x24);
        Add("End", 0x23);
        Add("PageUp", 0x21); AddAlias("PgUp", "PageUp"); AddAlias("Prior", "PageUp");
        Add("PageDown", 0x22); AddAlias("PgDn", "PageDown"); AddAlias("Next", "PageDown");
        Add("Up", 0x26); AddAlias("ArrowUp", "Up");
        Add("Down", 0x28); AddAlias("ArrowDown", "Down");
        Add("Left", 0x25); AddAlias("ArrowLeft", "Left");
        Add("Right", 0x27); AddAlias("ArrowRight", "Right");
        Add("PrintScreen", 0x2C); AddAlias("PrtSc", "PrintScreen");
        Add("ScrollLock", 0x91); AddAlias("Scroll", "ScrollLock");
        Add("Pause", 0x13); AddAlias("Break", "Pause");
        Add("NumLock", 0x90);
        Add("Apps", 0x5D); AddAlias("Menu", "Apps"); AddAlias("ContextMenu", "Apps");

        // Numeric keypad
        for (var n = 0; n <= 9; n++) Add("NumPad" + n, 0x60 + n);
        Add("Multiply", 0x6A); AddAlias("NumPadMultiply", "Multiply");
        Add("Add", 0x6B); AddAlias("NumPadAdd", "Add");
        Add("Subtract", 0x6D); AddAlias("NumPadSubtract", "Subtract");
        Add("Decimal", 0x6E); AddAlias("NumPadDecimal", "Decimal");
        Add("Divide", 0x6F); AddAlias("NumPadDivide", "Divide");
        Add("Separator", 0x6C);

        // Media keys
        Add("VolumeMute", 0xAD); AddAlias("Volume_Mute", "VolumeMute"); AddAlias("Mute", "VolumeMute");
        Add("VolumeDown", 0xAE); AddAlias("Volume_Down", "VolumeDown");
        Add("VolumeUp", 0xAF); AddAlias("Volume_Up", "VolumeUp");
        Add("MediaNextTrack", 0xB0); AddAlias("MediaNext", "MediaNextTrack"); AddAlias("NextTrack", "MediaNextTrack");
        Add("MediaPrevTrack", 0xB1); AddAlias("MediaPrev", "MediaPrevTrack"); AddAlias("PrevTrack", "MediaPrevTrack");
        Add("MediaStop", 0xB2); AddAlias("Stop", "MediaStop");
        Add("MediaPlayPause", 0xB3); AddAlias("PlayPause", "MediaPlayPause"); AddAlias("MediaPlay", "MediaPlayPause"); AddAlias("Play", "MediaPlayPause");

        // Browser keys
        Add("BrowserBack", 0xA6);
        Add("BrowserForward", 0xA7);
        Add("BrowserRefresh", 0xA8);
        Add("BrowserStop", 0xA9);
        Add("BrowserSearch", 0xAA);
        Add("BrowserFavorites", 0xAB);
        Add("BrowserHome", 0xAC);

        // OEM punctuation keys
        Add("Semicolon", 0xBA); AddAlias("OEM_Semicolon", "Semicolon"); AddAlias("OEM_1", "Semicolon");
        Add("Plus", 0xBB); AddAlias("OEM_Plus", "Plus"); AddAlias("Equals", "Plus");
        Add("Comma", 0xBC); AddAlias("OEM_Comma", "Comma");
        Add("Minus", 0xBD); AddAlias("OEM_Minus", "Minus");
        Add("Period", 0xBE); AddAlias("OEM_Period", "Period");
        Add("Slash", 0xBF); AddAlias("OEM_Question", "Slash"); AddAlias("OEM_2", "Slash");
        Add("Tilde", 0xC0); AddAlias("OEM_Tilde", "Tilde"); AddAlias("OEM_3", "Tilde");
        Add("OpenBracket", 0xDB); AddAlias("OEM_OpenBrackets", "OpenBracket"); AddAlias("OEM_4", "OpenBracket");
        Add("Backslash", 0xDC); AddAlias("OEM_Pipe", "Backslash"); AddAlias("OEM_5", "Backslash");
        Add("CloseBracket", 0xDD); AddAlias("OEM_CloseBrackets", "CloseBracket"); AddAlias("OEM_6", "CloseBracket");
        Add("Quotes", 0xDE); AddAlias("OEM_Quotes", "Quotes"); AddAlias("OEM_7", "Quotes");
        Add("OEM_8", 0xDF);
        Add("OEM_102", 0xE2);
    }

    private static void Add(string name, int vk)
    {
        NameToVk[name] = vk;
        VkToName[vk] = name;
    }

    private static void AddAlias(string alias, string canonical) => NameToVk[alias] = NameToVk[canonical];

    public static bool TryParseModifier(string token, out KeyModifiers modifier)
    {
        switch (token.Trim().ToLowerInvariant())
        {
            case "ctrl": case "control": case "ctl": modifier = KeyModifiers.Ctrl; return true;
            case "alt": case "menu": modifier = KeyModifiers.Alt; return true;
            case "shift": modifier = KeyModifiers.Shift; return true;
            case "win": case "windows": case "super": case "meta": case "lwin": modifier = KeyModifiers.Win; return true;
            default: modifier = KeyModifiers.None; return false;
        }
    }

    public static bool TryGetVirtualKey(string name, out int vk)
    {
        if (NameToVk.TryGetValue(name.Trim(), out vk)) return true;
        // Accept raw hex/dec virtual keys like "VK_91" or "0x5B".
        var n = name.Trim();
        var prefixed = n.StartsWith("VK_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        if (n.StartsWith("VK_", StringComparison.OrdinalIgnoreCase)) n = n[3..];
        if (prefixed)
        {
            if (n.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) n = n[2..];
            if (int.TryParse(n, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out vk) && vk > 0 && vk < 0xFF)
                return true;
        }
        vk = 0;
        return false;
    }

    public static string NameFromVirtualKey(int vk)
        => VkToName.TryGetValue(vk, out var name) ? name : $"VK_{vk:X2}";

    public static bool IsKnownVirtualKey(int vk) => VkToName.ContainsKey(vk);

    public static bool IsModifierVirtualKey(int vk) => vk is VkShift or VkControl or VkMenu or VkLWin or VkRWin
        or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5;

    public static KeyModifiers ModifierForVirtualKey(int vk) => vk switch
    {
        VkShift or 0xA0 or 0xA1 => KeyModifiers.Shift,
        VkControl or 0xA2 or 0xA3 => KeyModifiers.Ctrl,
        VkMenu or 0xA4 or 0xA5 => KeyModifiers.Alt,
        VkLWin or VkRWin => KeyModifiers.Win,
        _ => KeyModifiers.None,
    };

    /// <summary>Keys that need KEYEVENTF_EXTENDEDKEY when injected.</summary>
    public static bool IsExtendedKey(int vk) => vk is
        0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or // nav cluster
        0x2C or 0x2D or 0x2E or // print screen, insert, delete
        0x5B or 0x5C or 0x5D or // win keys, apps
        0x6F or 0xA3 or 0xA5 or // numpad divide, right ctrl, right alt
        0x90 or // num lock
        0xA6 or 0xA7 or 0xA8 or 0xA9 or 0xAA or 0xAB or 0xAC or // browser keys
        0xAD or 0xAE or 0xAF or 0xB0 or 0xB1 or 0xB2 or 0xB3; // media keys

    /// <summary>Media and browser keys that must be sent as virtual keys (no scan code).</summary>
    public static bool IsVirtualKeyOnly(int vk) => vk is >= 0xA6 and <= 0xB3;
}

/// <summary>A parsed keyboard shortcut: modifiers plus one main key.</summary>
public readonly record struct KeyCombo(KeyModifiers Modifiers, int VirtualKey, string KeyName)
{
    public const string ModifierSeparator = "+";

    public bool IsEmpty => VirtualKey == 0;

    public static bool TryParse(string? text, out KeyCombo combo, out string? error)
    {
        combo = default;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "The shortcut is empty.";
            return false;
        }

        var tokens = text.Split('+', StringSplitOptions.TrimEntries);
        if (tokens.Any(t => t.Length == 0))
        {
            error = $"'{text}' is not a valid shortcut. Use a form like Ctrl+Shift+T.";
            return false;
        }

        var modifiers = KeyModifiers.None;
        string? mainName = null;

        foreach (var token in tokens)
        {
            if (KeyCatalog.TryParseModifier(token, out var mod))
            {
                if (mainName != null)
                {
                    error = $"'{token}' must come before the main key in '{text}'.";
                    return false;
                }
                modifiers |= mod;
                continue;
            }

            if (mainName != null)
            {
                error = $"'{text}' has more than one main key. Use a sequence or a macro for several keys.";
                return false;
            }

            if (!KeyCatalog.TryGetVirtualKey(token, out var vk))
            {
                error = $"Unknown key '{token}' in '{text}'.";
                return false;
            }

            if (KeyCatalog.IsModifierVirtualKey(vk))
            {
                modifiers |= KeyCatalog.ModifierForVirtualKey(vk);
                continue;
            }

            mainName = KeyCatalog.NameFromVirtualKey(vk);
            combo = new KeyCombo(modifiers, vk, mainName);
        }

        if (mainName == null)
        {
            combo = default;
            error = $"'{text}' has no main key. Add a key such as T, F5 or MediaPlayPause.";
            return false;
        }

        combo = new KeyCombo(modifiers, combo.VirtualKey, mainName);
        return true;
    }

    public static KeyCombo Parse(string text)
    {
        if (!TryParse(text, out var combo, out var error))
            throw new FormatException(error ?? $"Invalid shortcut '{text}'.");
        return combo;
    }

    public static bool IsValid(string? text) => TryParse(text, out _, out _);

    public static KeyCombo FromVirtualKey(int vk) => new(KeyModifiers.None, vk, KeyCatalog.NameFromVirtualKey(vk));

    public IEnumerable<int> ModifierVirtualKeys()
    {
        if (Modifiers.HasFlag(KeyModifiers.Ctrl)) yield return KeyCatalog.VkControl;
        if (Modifiers.HasFlag(KeyModifiers.Alt)) yield return KeyCatalog.VkMenu;
        if (Modifiers.HasFlag(KeyModifiers.Shift)) yield return KeyCatalog.VkShift;
        if (Modifiers.HasFlag(KeyModifiers.Win)) yield return KeyCatalog.VkLWin;
    }

    public IEnumerable<int> ModifierVirtualKeysReversed()
    {
        if (Modifiers.HasFlag(KeyModifiers.Win)) yield return KeyCatalog.VkLWin;
        if (Modifiers.HasFlag(KeyModifiers.Shift)) yield return KeyCatalog.VkShift;
        if (Modifiers.HasFlag(KeyModifiers.Alt)) yield return KeyCatalog.VkMenu;
        if (Modifiers.HasFlag(KeyModifiers.Ctrl)) yield return KeyCatalog.VkControl;
    }

    /// <summary>Canonical text such as "Ctrl+Shift+T".</summary>
    public string ToDisplayString()
    {
        if (IsEmpty) return "";
        var sb = new StringBuilder();
        if (Modifiers.HasFlag(KeyModifiers.Ctrl)) sb.Append("Ctrl+");
        if (Modifiers.HasFlag(KeyModifiers.Alt)) sb.Append("Alt+");
        if (Modifiers.HasFlag(KeyModifiers.Shift)) sb.Append("Shift+");
        if (Modifiers.HasFlag(KeyModifiers.Win)) sb.Append("Win+");
        sb.Append(KeyName);
        return sb.ToString();
    }

    public override string ToString() => ToDisplayString();
}
