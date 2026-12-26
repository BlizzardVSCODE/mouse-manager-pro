using MouseMaster.Core.Macros;
using MouseMaster.Core.Models;
using Xunit;

namespace MouseMaster.Tests;

public class MacroRecorderTests
{
    private const int Ctrl = 0x11, Shift = 0x10, Alt = 0x12, A = 0x41, B = 0x42, C = 0x43, H = 0x48;

    [Fact]
    public void Single_key_becomes_one_step()
    {
        var r = new MacroRecorder();
        r.Start();
        r.KeyEvent(H, true, 0);
        r.KeyEvent(H, false, 80);
        var steps = r.Finish();
        var step = Assert.Single(steps);
        Assert.Equal("H", step.Keys);
        Assert.False(step.IsDelay);
    }

    [Fact]
    public void Held_modifiers_and_key_become_one_combo_step()
    {
        var r = new MacroRecorder();
        r.Start();
        r.KeyEvent(Ctrl, true, 0);
        r.KeyEvent(C, true, 40);
        r.KeyEvent(C, false, 90);
        r.KeyEvent(Ctrl, false, 130);
        var step = Assert.Single(r.Finish());
        Assert.Equal("Ctrl+C", step.Keys);
    }

    [Fact]
    public void Slow_gaps_become_delay_steps_rounded_to_10ms()
    {
        var r = new MacroRecorder();
        r.Start(350);
        r.KeyEvent(H, true, 0);
        r.KeyEvent(H, false, 60);
        r.KeyEvent(A, true, 550); // gap 490 ms
        r.KeyEvent(A, false, 600);
        r.KeyEvent(B, true, 700); // gap 100 ms -> no delay
        r.KeyEvent(B, false, 740);

        var steps = r.Finish();
        Assert.Equal(4, steps.Count);
        Assert.Equal("H", steps[0].Keys);
        Assert.True(steps[1].IsDelay);
        Assert.Equal(490, steps[1].DelayMs);
        Assert.Equal("A", steps[2].Keys);
        Assert.Equal("B", steps[3].Keys);
    }

    [Fact]
    public void Auto_repeat_and_orphan_releases_are_ignored()
    {
        var r = new MacroRecorder();
        r.Start();
        r.KeyEvent(A, true, 0);
        r.KeyEvent(A, true, 30);   // repeat
        r.KeyEvent(A, false, 60);
        r.KeyEvent(A, false, 70);  // orphan release
        r.KeyEvent(Shift, false, 80);
        var step = Assert.Single(r.Finish());
        Assert.Equal("A", step.Keys);
    }

    [Fact]
    public void Modifier_only_tap_emits_nothing()
    {
        var r = new MacroRecorder();
        r.Start();
        r.KeyEvent(Shift, true, 0);
        r.KeyEvent(Shift, false, 50);
        r.KeyEvent(Alt, true, 100);
        r.KeyEvent(Alt, false, 120);
        Assert.Empty(r.Finish());
    }

    [Fact]
    public void Finish_flushes_keys_that_are_still_held()
    {
        var r = new MacroRecorder();
        r.Start();
        r.KeyEvent(Ctrl, true, 0);
        r.KeyEvent(Shift, true, 10);
        r.KeyEvent(A, true, 20);
        var steps = r.Finish();
        var step = Assert.Single(steps);
        Assert.Equal("Ctrl+Shift+A", step.Keys);
        Assert.False(r.IsRecording);
        // Events after Finish are ignored.
        r.KeyEvent(B, true, 100);
        r.KeyEvent(B, false, 120);
        Assert.Single(r.Steps);
    }

    [Fact]
    public void Two_main_keys_held_together_become_two_steps_with_the_same_modifiers()
    {
        var r = new MacroRecorder();
        r.Start();
        r.KeyEvent(Ctrl, true, 0);
        r.KeyEvent(A, true, 10);
        r.KeyEvent(B, true, 20);
        r.KeyEvent(B, false, 30);
        r.KeyEvent(A, false, 40);
        r.KeyEvent(Ctrl, false, 50);
        var steps = r.Finish();
        Assert.Equal(new[] { "Ctrl+A", "Ctrl+B" }, steps.Select(s => s.Keys).ToArray());
    }
}
