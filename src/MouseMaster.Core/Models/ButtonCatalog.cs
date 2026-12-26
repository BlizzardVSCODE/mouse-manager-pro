namespace MouseMaster.Core.Models;

/// <summary>
/// Mouse button numbering used across MouseMaster.
/// 3 = wheel click (middle), 4 = XButton1 (back), 5 = XButton2 (forward),
/// 6..20 = extra buttons reported through Raw Input (gaming mice),
/// 30..33 = wheel up, wheel down, tilt left, tilt right.
/// </summary>
public static class ButtonCatalog
{
    public const int Middle = 3;
    public const int X1 = 4;
    public const int X2 = 5;
    public const int FirstRaw = 6;
    public const int LastRaw = 20;
    public const int WheelUp = 30;
    public const int WheelDown = 31;
    public const int TiltLeft = 32;
    public const int TiltRight = 33;

    public static readonly int[] StandardButtons = { X1, X2, Middle };
    public static readonly int[] RawButtons = Enumerable.Range(FirstRaw, LastRaw - FirstRaw + 1).ToArray();
    public static readonly int[] WheelButtons = { WheelUp, WheelDown, TiltLeft, TiltRight };
    public static readonly int[] AllButtons = StandardButtons.Concat(RawButtons).Concat(WheelButtons).ToArray();

    public static bool IsWheel(int button) => button is WheelUp or WheelDown or TiltLeft or TiltRight;
    public static bool IsRaw(int button) => button >= FirstRaw && button <= LastRaw;

    /// <summary>Returns the localization key for the button name.</summary>
    public static string NameKey(int button) => button switch
    {
        Middle => "btn.middle",
        X1 => "btn.x1",
        X2 => "btn.x2",
        WheelUp => "btn.wheelUp",
        WheelDown => "btn.wheelDown",
        TiltLeft => "btn.tiltLeft",
        TiltRight => "btn.tiltRight",
        _ => "btn.raw"
    };

    /// <summary>Stable technical name (used in logs and the test page).</summary>
    public static string TechnicalName(int button) => button switch
    {
        Middle => "Mouse 3 · Wheel click",
        X1 => "Mouse 4 · XButton1",
        X2 => "Mouse 5 · XButton2",
        WheelUp => "Wheel up",
        WheelDown => "Wheel down",
        TiltLeft => "Wheel tilt left",
        TiltRight => "Wheel tilt right",
        _ => $"Mouse {button} (Raw Input)"
    };
}
