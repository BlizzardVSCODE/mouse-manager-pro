using MouseMaster.Core.Keys;
using Xunit;

namespace MouseMaster.Tests;

public class KeyComboTests
{
    [Theory]
    [InlineData("T", KeyModifiers.None, 0x54, "T")]
    [InlineData("Ctrl+Shift+T", KeyModifiers.Ctrl | KeyModifiers.Shift, 0x54, "Ctrl+Shift+T")]
    [InlineData("shift + ctrl + t", KeyModifiers.Ctrl | KeyModifiers.Shift, 0x54, "Ctrl+Shift+T")]
    [InlineData("Control+Alt+Delete", KeyModifiers.Ctrl | KeyModifiers.Alt, 0x2E, "Ctrl+Alt+Delete")]
    [InlineData("Alt+F4", KeyModifiers.Alt, 0x73, "Alt+F4")]
    [InlineData("Win+E", KeyModifiers.Win, 0x45, "Win+E")]
    [InlineData("F5", KeyModifiers.None, 0x74, "F5")]
    [InlineData("PageUp", KeyModifiers.None, 0x21, "PageUp")]
    [InlineData("MediaPlayPause", KeyModifiers.None, 0xB3, "MediaPlayPause")]
    [InlineData("VolumeUp", KeyModifiers.None, 0xAF, "VolumeUp")]
    [InlineData("Volume_Up", KeyModifiers.None, 0xAF, "VolumeUp")]
    [InlineData("MediaNextTrack", KeyModifiers.None, 0xB0, "MediaNextTrack")]
    [InlineData("Ctrl+VolumeMute", KeyModifiers.Ctrl, 0xAD, "Ctrl+VolumeMute")]
    [InlineData("1", KeyModifiers.None, 0x31, "1")]
    [InlineData("NumPad5", KeyModifiers.None, 0x65, "NumPad5")]
    [InlineData("OEM_Plus", KeyModifiers.None, 0xBB, "Plus")]
    public void Parses_valid_shortcuts(string text, KeyModifiers mods, int vk, string canonical)
    {
        Assert.True(KeyCombo.TryParse(text, out var combo, out var error));
        Assert.Null(error);
        Assert.Equal(mods, combo.Modifiers);
        Assert.Equal(vk, combo.VirtualKey);
        Assert.Equal(canonical, combo.ToDisplayString());
        Assert.Equal(canonical, combo.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("Ctrl")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+")]
    [InlineData("+T")]
    [InlineData("Ctrl+A+B")]
    [InlineData("NotAKey")]
    [InlineData("Ctrl+Banana")]
    public void Rejects_invalid_shortcuts(string? text)
    {
        Assert.False(KeyCombo.TryParse(text, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Modifier_order_is_canonical_for_display()
    {
        var combo = KeyCombo.Parse("Shift+Win+Alt+Ctrl+K");
        Assert.Equal("Ctrl+Alt+Shift+Win+K", combo.ToDisplayString());
    }

    [Fact]
    public void Modifier_keys_are_sent_in_order_and_released_in_reverse()
    {
        var combo = KeyCombo.Parse("Ctrl+Shift+T");
        Assert.Equal(new[] { 0x11, 0x10 }, combo.ModifierVirtualKeys().ToArray());
        Assert.Equal(new[] { 0x10, 0x11 }, combo.ModifierVirtualKeysReversed().ToArray());
        Assert.Equal(0x54, combo.VirtualKey);
    }

    [Fact]
    public void Accepts_keys_by_virtual_key_number()
    {
        Assert.True(KeyCombo.TryParse("VK_54", out var combo, out _));
        Assert.Equal(0x54, combo.VirtualKey);
        Assert.Equal("T", combo.KeyName);
    }

    [Fact]
    public void Extended_and_virtual_key_only_classification()
    {
        Assert.True(KeyCatalog.IsExtendedKey(0x27)); // Right arrow
        Assert.False(KeyCatalog.IsExtendedKey(0x54)); // T
        Assert.True(KeyCatalog.IsExtendedKey(0xB3)); // MediaPlayPause
        Assert.True(KeyCatalog.IsVirtualKeyOnly(0xB3));
        Assert.False(KeyCatalog.IsVirtualKeyOnly(0x54));
    }

    [Fact]
    public void Unknown_vk_gets_a_stable_name()
    {
        Assert.Equal("VK_E8", KeyCatalog.NameFromVirtualKey(0xE8));
    }
}
