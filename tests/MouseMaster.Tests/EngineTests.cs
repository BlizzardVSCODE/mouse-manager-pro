using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Models;
using Xunit;

namespace MouseMaster.Tests;

public class EngineTests
{
    private static (MouseMasterEngine engine, RecordingInputSender sender, Profile profile) Create()
    {
        var profile = new Profile { Id = "p", Name = "P" };
        var sender = new RecordingInputSender();
        var engine = new MouseMasterEngine(sender, () => profile);
        return (engine, sender, profile);
    }

    [Fact]
    public void Unmapped_button_passes_through()
    {
        var (engine, sender, _) = Create();
        Assert.False(engine.ProcessButton(ButtonCatalog.X1, true, MouseEventSource.Hook));
        Assert.False(engine.ProcessButton(ButtonCatalog.X1, false, MouseEventSource.Hook));
        Assert.Empty(sender.Events);
    }

    [Fact]
    public void Disabled_button_is_swallowed_and_sends_nothing()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Disabled());
        Assert.True(engine.ProcessButton(4, true, MouseEventSource.Hook));
        Assert.Empty(sender.Events);
        Assert.True(engine.ProcessButton(4, false, MouseEventSource.Hook));
        Assert.Empty(sender.Events);
        // After release the button is no longer swallowed by stale state.
        profile.SetAction(4, ButtonAction.None());
        Assert.False(engine.ProcessButton(4, true, MouseEventSource.Hook));
    }

    [Fact]
    public void Held_combo_sends_key_down_and_up_around_the_button_state()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Combo("Ctrl+Shift+T"));
        Assert.True(engine.ProcessButton(4, true, MouseEventSource.Hook));
        Assert.Equal(new[] { "down:Ctrl+Shift+T" }, sender.Events);
        Assert.True(engine.ProcessButton(4, false, MouseEventSource.Hook));
        Assert.Equal(new[] { "down:Ctrl+Shift+T", "up:Ctrl+Shift+T" }, sender.Events);
    }

    [Fact]
    public void Repeated_down_event_does_not_double_press()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Combo("Ctrl+C"));
        engine.ProcessButton(4, true, MouseEventSource.Hook);
        engine.ProcessButton(4, true, MouseEventSource.Hook);
        Assert.Single(sender.Events);
        engine.ProcessButton(4, false, MouseEventSource.Hook);
        engine.ProcessButton(4, false, MouseEventSource.Hook);
        Assert.Equal(2, sender.Events.Count);
    }

    [Fact]
    public async Task Tap_combo_sends_one_tap()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Combo("MediaPlayPause", hold: false));
        Assert.True(engine.ProcessButton(4, true, MouseEventSource.Hook));
        Assert.True(engine.ProcessButton(4, false, MouseEventSource.Hook));
        await WaitUntil(() => sender.Events.Count == 1);
        Assert.Equal("tap:MediaPlayPause", sender.Events[0]);
    }

    [Fact]
    public async Task Sequence_types_keys_in_order()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(5, ButtonAction.Sequence(new[] { "H", "I", "Enter" }));
        Assert.True(engine.ProcessButton(5, true, MouseEventSource.Hook));
        Assert.True(engine.ProcessButton(5, false, MouseEventSource.Hook));
        await WaitUntil(() => sender.Events.Count == 3);
        Assert.Equal(new[] { "tap:H", "tap:I", "tap:Enter" }, sender.Events);
    }

    [Fact]
    public async Task Macro_repeats_and_respects_delays()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(5, ButtonAction.Macro(new[] { MacroStep.Key("Ctrl+C"), MacroStep.Delay(40), MacroStep.Key("Ctrl+V") }, 2));
        engine.ProcessButton(5, true, MouseEventSource.Hook);
        engine.ProcessButton(5, false, MouseEventSource.Hook);
        await WaitUntil(() => sender.Events.Count == 4, 2000);
        Assert.Equal(new[] { "tap:Ctrl+C", "tap:Ctrl+V", "tap:Ctrl+C", "tap:Ctrl+V" }, sender.Events);
    }

    [Fact]
    public async Task Pressing_the_same_button_again_restarts_the_sequence()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(5, ButtonAction.Macro(new[] { MacroStep.Key("A"), MacroStep.Delay(150), MacroStep.Key("B") }, 1));
        engine.ProcessButton(5, true, MouseEventSource.Hook);
        // Wait for the first step instead of sleeping a fixed time, so a slow thread pool cannot lose the press.
        await WaitUntil(() => sender.Events.Count(e => e == "tap:A") == 1);
        engine.ProcessButton(5, false, MouseEventSource.Hook);
        engine.ProcessButton(5, true, MouseEventSource.Hook); // restarts
        await WaitUntil(() => sender.Events.Count(e => e == "tap:B") == 1, 1000);
        // The cancelled run never sent its B, so B appears exactly once and A twice.
        Assert.Equal(2, sender.Events.Count(e => e == "tap:A"));
        Assert.Equal(1, sender.Events.Count(e => e == "tap:B"));
    }

    [Fact]
    public async Task ReleaseAll_releases_held_keys_and_stops_running_macro()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Combo("Shift+F1"));
        profile.SetAction(5, ButtonAction.Macro(new[] { MacroStep.Key("X"), MacroStep.Delay(200), MacroStep.Key("Y") }, 1));
        engine.ProcessButton(4, true, MouseEventSource.Hook);
        engine.ProcessButton(5, true, MouseEventSource.Hook);
        await WaitUntil(() => sender.Events.Contains("tap:X"));
        engine.ReleaseAll();
        Assert.Contains("up:Shift+F1", sender.Events);
        await Task.Delay(260);
        Assert.DoesNotContain("tap:Y", sender.Events);
        // A late button-up after ReleaseAll must not send a second key-up.
        engine.ProcessButton(4, false, MouseEventSource.Hook);
        Assert.Single(sender.Events, e => e == "up:Shift+F1");
    }

    [Fact]
    public void Switching_profile_mid_hold_still_releases_the_old_combo()
    {
        var current = new Profile { Id = "a", Name = "A" };
        current.SetAction(4, ButtonAction.Combo("Ctrl+A"));
        var next = new Profile { Id = "b", Name = "B" };
        next.SetAction(4, ButtonAction.Combo("Ctrl+B"));
        var sender = new RecordingInputSender();
        var engine = new MouseMasterEngine(sender, () => current);
        engine.ProcessButton(4, true, MouseEventSource.Hook);
        current = next; // foreground app changed while the button was held
        engine.ProcessButton(4, false, MouseEventSource.Hook);
        Assert.Equal(new[] { "down:Ctrl+A", "up:Ctrl+A" }, sender.Events);
        engine.ProcessButton(4, true, MouseEventSource.Hook);
        Assert.Equal("down:Ctrl+B", sender.Events[2]);
    }

    [Fact]
    public async Task Wheel_notch_taps_and_is_swallowed_only_when_mapped()
    {
        var (engine, sender, profile) = Create();
        Assert.False(engine.ProcessButton(ButtonCatalog.WheelUp, true, MouseEventSource.Hook, isWheel: true));
        profile.SetAction(ButtonCatalog.WheelUp, ButtonAction.Combo("Ctrl+Plus"));
        Assert.True(engine.ProcessButton(ButtonCatalog.WheelUp, true, MouseEventSource.Hook, isWheel: true));
        // The tap runs on a worker thread; poll until it lands instead of sleeping a fixed time.
        await WaitUntil(() => sender.Events.Count == 1);
        Assert.Equal("tap:Ctrl+Plus", sender.Events[0]);
    }

    [Fact]
    public async Task Wheel_tilt_and_middle_click_can_be_disabled_or_mapped()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(ButtonCatalog.TiltLeft, ButtonAction.Disabled());
        profile.SetAction(ButtonCatalog.TiltRight, ButtonAction.Sequence(new[] { "A", "B" }));
        profile.SetAction(ButtonCatalog.Middle, ButtonAction.Combo("Ctrl+W", hold: false));
        Assert.True(engine.ProcessButton(ButtonCatalog.TiltLeft, true, MouseEventSource.Hook, isWheel: true));
        Assert.True(engine.ProcessButton(ButtonCatalog.TiltRight, true, MouseEventSource.Hook, isWheel: true));
        Assert.True(engine.ProcessButton(ButtonCatalog.Middle, true, MouseEventSource.Hook));
        await WaitUntil(() => sender.Events.Count == 3);
        Assert.Contains("tap:Ctrl+W", sender.Events);
        Assert.Contains("tap:A", sender.Events);
        Assert.Contains("tap:B", sender.Events);
    }

    [Fact]
    public async Task Raw_buttons_6_plus_use_the_same_mapping_logic()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(7, ButtonAction.Combo("Ctrl+F7", hold: false));
        Assert.True(engine.ProcessButton(7, true, MouseEventSource.Raw));
        await WaitUntil(() => sender.Events.Count == 1);
        Assert.Equal("tap:Ctrl+F7", sender.Events[0]);
    }

    [Fact]
    public void Invalid_combo_is_swallowed_without_sending()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Combo("Ctrl+"));
        var events = new List<ButtonEventInfo>();
        engine.ButtonEvent += events.Add;
        Assert.True(engine.ProcessButton(4, true, MouseEventSource.Hook));
        Assert.Empty(sender.Events);
        Assert.NotNull(events.Single().Note);
    }

    [Fact]
    public void Engine_offers_disabled_profile_returns_pass_through()
    {
        var sender = new RecordingInputSender();
        AppConfig cfg = AppConfig.CreateDefault();
        cfg.Enabled = false;
        var engine = new MouseMasterEngine(sender, () => ProfileResolver.Resolve(cfg, null));
        Assert.False(engine.ProcessButton(4, true, MouseEventSource.Hook));
    }

    [Fact]
    public void Events_are_raised_for_test_page()
    {
        var (engine, sender, profile) = Create();
        profile.SetAction(4, ButtonAction.Combo("Ctrl+C"));
        var events = new List<ButtonEventInfo>();
        var keys = new List<KeyActivityInfo>();
        engine.ButtonEvent += events.Add;
        engine.KeyActivity += keys.Add;
        engine.ProcessButton(4, true, MouseEventSource.Hook);
        engine.ProcessButton(4, false, MouseEventSource.Hook);
        Assert.Equal(2, events.Count);
        Assert.True(events[0].IsDown);
        Assert.True(events[0].Handled);
        Assert.Equal("Ctrl+C", events[0].SentKeys);
        Assert.Equal("down", keys[0].Phase);
        Assert.Equal("up", keys[1].Phase);
    }

    private static async Task WaitUntil(Func<bool> condition, int timeoutMs = 1000)
    {
        var start = Environment.TickCount64;
        while (!condition())
        {
            if (Environment.TickCount64 - start > timeoutMs) throw new Xunit.Sdk.XunitException("Condition was not met in time.");
            await Task.Delay(10);
        }
    }
}
