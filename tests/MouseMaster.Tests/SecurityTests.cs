using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Models;
using MouseMaster.Core.Storage;
using Xunit;

namespace MouseMaster.Tests;

public class SecurityTests
{
    private static (MouseMasterEngine engine, RecordingInputSender sender, Profile profile) Create()
    {
        var profile = new Profile { Id = "p", Name = "P" };
        var sender = new RecordingInputSender();
        var engine = new MouseMasterEngine(sender, () => profile);
        return (engine, sender, profile);
    }

    [Fact]
    public void Engine_rejects_a_macro_whose_delay_is_out_of_range()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(5, new ButtonAction
        {
            Kind = ActionKind.Macro,
            Steps = { MacroStep.Key("A"), MacroStep.Delay(ActionValidator.MaxDelayMs + 1) },
            Repeat = 1,
        });
        var events = new List<ButtonEventInfo>();
        engine.ButtonEvent += events.Add;

        Assert.False(engine.ProcessButton(5, true, MouseEventSource.Hook));
        Assert.Empty(sender.Events);
        Assert.Equal("invalid action", events.Single().Note);
    }

    [Fact]
    public void Engine_rejects_a_sequence_with_a_null_step_without_throwing()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(5, new ButtonAction
        {
            Kind = ActionKind.Sequence,
            Steps = { MacroStep.Key("A"), null! },
        });

        Assert.False(engine.ProcessButton(5, true, MouseEventSource.Hook));
        Assert.Empty(sender.Events);
    }

    [Fact]
    public void Validator_limits_step_count_and_rejects_null_steps()
    {
        var tooMany = new ButtonAction { Kind = ActionKind.Macro };
        for (var i = 0; i < ActionValidator.MaxSteps + 1; i++) tooMany.Steps.Add(MacroStep.Key("A"));
        Assert.False(ActionValidator.IsValid(tooMany));

        var atLimit = new ButtonAction { Kind = ActionKind.Sequence };
        for (var i = 0; i < ActionValidator.MaxSteps; i++) atLimit.Steps.Add(MacroStep.Key("A"));
        Assert.True(ActionValidator.IsValid(atLimit));

        var withNull = new ButtonAction { Kind = ActionKind.Sequence, Steps = { MacroStep.Key("A"), null! } };
        Assert.False(ActionValidator.IsValid(withNull));
    }

    [Fact]
    public void Clone_drops_null_steps_and_empty_steps_keep_the_action_cloneable()
    {
        var action = new ButtonAction { Kind = ActionKind.Sequence, Steps = { MacroStep.Key("A"), null! } };
        var clone = action.Clone();
        Assert.Single(clone.Steps);

        var noSteps = new ButtonAction { Kind = ActionKind.Macro, Steps = null! };
        Assert.Empty(noSteps.Clone().Steps);
    }

    [Theory]
    [InlineData("C:\\Folder", true)]
    [InlineData("C:\\My \"Tools\"", false)]
    [InlineData("C:\\Folder\nC:\\Windows", false)]
    [InlineData("\\\\server\\share", true)]
    public void OpenFolder_validation_rejects_quotes_and_control_characters(string path, bool valid)
    {
        Assert.Equal(valid, ActionValidator.IsValid(ButtonAction.OpenFolder(path)));
    }

    [Fact]
    public void OpenProgram_validation_blocks_control_characters_and_protocol_addresses()
    {
        Assert.True(ActionValidator.IsValid(ButtonAction.OpenProgram("C:\\Windows\\notepad.exe", "--flag \"value\"")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenProgram("C:\\Windows\\notepad.exe", "a\nb")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenProgram("C:\\Windows\\notepad.exe\necho pwned", "")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenProgram("C:\\\"quoted\\\"\\app.exe", "")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenProgram("https://example.com", "")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenProgram("ms-settings://privacy", "")));
    }

    [Fact]
    public void Validator_reports_control_characters()
    {
        Assert.True(ActionValidator.HasControlChars("a\r\nb"));
        Assert.True(ActionValidator.HasControlChars("a\tb"));
        Assert.False(ActionValidator.HasControlChars("C:\\Folder"));
        Assert.False(ActionValidator.HasControlChars(null));
    }

    [Fact]
    public void Import_skips_a_profile_button_with_an_out_of_range_macro_delay()
    {
        var json = """
        {"name":"Imported","buttons":{
          "4":{"kind":"combo","keys":"Ctrl+C"},
          "5":{"kind":"macro","repeat":1,"steps":[{"kind":"delay","delayMs":2000000}]}
        }}
        """;
        var cfg = AppConfig.CreateDefault();
        var result = ProfileTransfer.Import(json, cfg);
        Assert.True(result.Success);
        Assert.Single(result.Warnings);
        Assert.Equal("Ctrl+C", result.Added[0].ActionFor(4).Keys);
        Assert.Equal(ActionKind.None, result.Added[0].ActionFor(5).Kind);
    }

}
