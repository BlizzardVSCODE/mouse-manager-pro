using MouseMaster.Core.Models;
using Xunit;

namespace MouseMaster.Tests;

public class ActionTests
{
    [Fact]
    public void None_passes_through_and_disabled_does_not()
    {
        Assert.True(ButtonAction.None().IsPassThrough);
        Assert.False(ButtonAction.Disabled().IsPassThrough);
        Assert.Empty(ActionValidator.Validate(ButtonAction.None()));
        Assert.Empty(ActionValidator.Validate(ButtonAction.Disabled()));
    }

    [Fact]
    public void Combo_action_validation()
    {
        Assert.True(ActionValidator.IsValid(ButtonAction.Combo("Ctrl+Shift+T")));
        Assert.True(ActionValidator.IsValid(ButtonAction.Combo("MediaPlayPause")));
        Assert.False(ActionValidator.IsValid(ButtonAction.Combo("Ctrl+")));
        Assert.False(ActionValidator.IsValid(ButtonAction.Combo("")));
    }

    [Fact]
    public void Sequence_requires_valid_steps()
    {
        Assert.True(ActionValidator.IsValid(ButtonAction.Sequence(new[] { "H", "E", "L", "L", "O" })));
        Assert.False(ActionValidator.IsValid(ButtonAction.Sequence(Array.Empty<string>())));
        Assert.False(ActionValidator.IsValid(ButtonAction.Sequence(new[] { "H", "Nope" })));

        var withDelay = new ButtonAction
        {
            Kind = ActionKind.Sequence,
            Steps = { MacroStep.Key("A"), MacroStep.Delay(120), MacroStep.Key("B") },
        };
        Assert.True(ActionValidator.IsValid(withDelay));
        Assert.Equal("A \u2192 120 ms \u2192 B", withDelay.Summarize());
    }

    [Fact]
    public void Macro_validation_and_summary()
    {
        var macro = ButtonAction.Macro(new[] { MacroStep.Key("Ctrl+C"), MacroStep.Delay(200), MacroStep.Key("Ctrl+V") }, 3);
        Assert.True(ActionValidator.IsValid(macro));
        Assert.Contains("\u00d7 3", macro.Summarize());
        Assert.Equal(3, macro.Repeat);

        var badRepeat = ButtonAction.Macro(new[] { MacroStep.Key("A") }, 500);
        Assert.Equal(100, badRepeat.Repeat); // clamped

        var invalid = new ButtonAction { Kind = ActionKind.Macro, Steps = { MacroStep.Key("NotAKey") } };
        Assert.False(ActionValidator.IsValid(invalid));
    }

    [Fact]
    public void Clone_is_deep()
    {
        var original = ButtonAction.Macro(new[] { MacroStep.Key("Ctrl+C") }, 2);
        var clone = original.Clone();
        clone.Steps[0].Keys = "Ctrl+X";
        clone.Repeat = 9;
        Assert.Equal("Ctrl+C", original.Steps[0].Keys);
        Assert.Equal(2, original.Repeat);
    }

    [Theory]
    [InlineData("Disabled", ActionKind.Disabled)]
    [InlineData("PageUp", ActionKind.Combo)]
    [InlineData("Ctrl PageUp", ActionKind.Combo)]
    [InlineData("A B C", ActionKind.Sequence)]
    [InlineData("", ActionKind.None)]
    public void Legacy_text_parses(string text, ActionKind expected)
    {
        Assert.Equal(expected, ButtonAction.ParseLegacy(text).Kind);
    }

    [Fact]
    public void Legacy_combined_keys_become_a_combo()
    {
        var action = ButtonAction.ParseLegacy("Ctrl PageUp");
        Assert.Equal("Ctrl+PageUp", action.Keys);
    }
}
