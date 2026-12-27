using MouseMaster.Core.Interop;

namespace MouseMaster.Core.Keys;

/// <summary>Abstraction over key injection so the engine can be unit tested.</summary>
public interface IInputSender
{
    void KeyDown(KeyCombo combo);
    void KeyUp(KeyCombo combo);
    void Tap(KeyCombo combo);
}

/// <summary>Sends real keyboard input with SendInput. Thread safe.</summary>
public sealed class SendInputKeySender : IInputSender
{
    public const nuint ExtraInfoSignature = 0x4D4D4B00; // "MMK" marker on our own injected keys

    private readonly object _gate = new();

    // Small gap between key down and key up so games and apps see a complete press.
    private const int TapHoldMs = 12;

    public void KeyDown(KeyCombo combo)
    {
        if (combo.IsEmpty) return;
        lock (_gate)
        {
            foreach (var mod in combo.ModifierVirtualKeys()) SendKey(mod, up: false);
            SendKey(combo.VirtualKey, up: false);
        }
    }

    public void KeyUp(KeyCombo combo)
    {
        if (combo.IsEmpty) return;
        lock (_gate)
        {
            SendKey(combo.VirtualKey, up: true);
            foreach (var mod in combo.ModifierVirtualKeysReversed()) SendKey(mod, up: true);
        }
    }

    public void Tap(KeyCombo combo)
    {
        if (combo.IsEmpty) return;
        lock (_gate)
        {
            foreach (var mod in combo.ModifierVirtualKeys()) SendKey(mod, up: false);
            SendKey(combo.VirtualKey, up: false);
            Thread.Sleep(TapHoldMs);
            SendKey(combo.VirtualKey, up: true);
            foreach (var mod in combo.ModifierVirtualKeysReversed()) SendKey(mod, up: true);
        }
    }

    /// <summary>Low level single key event. Exposed for the integration test runner.</summary>
    public static void SendKey(int virtualKey, bool up)
    {
        var scan = (ushort)(NativeMethods.MapVirtualKey((uint)virtualKey, 0) & 0xFF);
        var flags = 0u;
        if (KeyCatalog.IsVirtualKeyOnly(virtualKey)) scan = 0;
        else if (scan != 0) flags |= NativeMethods.KEYEVENTF_SCANCODE;
        if (KeyCatalog.IsExtendedKey(virtualKey)) flags |= NativeMethods.KEYEVENTF_EXTENDEDKEY;
        if (up) flags |= NativeMethods.KEYEVENTF_KEYUP;

        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = (ushort)((flags & NativeMethods.KEYEVENTF_SCANCODE) != 0 ? 0 : virtualKey),
                    wScan = scan,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = ExtraInfoSignature,
                },
            },
        };
        NativeMethods.SendInput(1, ref input, System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.INPUT>());
    }

    /// <summary>Low level single character event that does not depend on the keyboard layout.</summary>
    public static void SendUnicodeChar(char c, bool up)
    {
        var flags = NativeMethods.KEYEVENTF_UNICODE;
        if (up) flags |= NativeMethods.KEYEVENTF_KEYUP;
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = 0,
                    wScan = c,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = ExtraInfoSignature,
                },
            },
        };
        NativeMethods.SendInput(1, ref input, System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.INPUT>());
    }
}

/// <summary>Records sent keys. Used by unit tests and the test page preview.</summary>
public sealed class RecordingInputSender : IInputSender
{
    private readonly object _gate = new();
    public List<string> Events { get; } = new();

    public void KeyDown(KeyCombo combo) { lock (_gate) Events.Add("down:" + combo.ToDisplayString()); }
    public void KeyUp(KeyCombo combo) { lock (_gate) Events.Add("up:" + combo.ToDisplayString()); }
    public void Tap(KeyCombo combo) { lock (_gate) Events.Add("tap:" + combo.ToDisplayString()); }
}
