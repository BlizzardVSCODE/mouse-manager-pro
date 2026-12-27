using MouseMaster.Core.Models;
using Xunit;

namespace MouseMaster.Tests;

public class KeyHintLayoutTests
{
    [Fact]
    public void TotalWidth_adds_chip_gaps_and_an_optional_caption_gap()
    {
        int[] chips = { 38, 45 };
        Assert.Equal(38 + 4 + 45, KeyHintLayout.TotalWidth(chips));
        Assert.Equal(38 + 4 + 45 + 6 + 30, KeyHintLayout.TotalWidth(chips, 30));
    }

    [Fact]
    public void TotalWidth_handles_no_chips_and_ignores_negative_sizes()
    {
        Assert.Equal(0, KeyHintLayout.TotalWidth(Array.Empty<int>()));
        Assert.Equal(40, KeyHintLayout.TotalWidth(Array.Empty<int>(), 40));
        Assert.Equal(0, KeyHintLayout.TotalWidth(new[] { -10 }, -5));
    }

    [Fact]
    public void TotalWidth_keeps_a_single_chip_without_gap()
    {
        Assert.Equal(30, KeyHintLayout.TotalWidth(new[] { 30 }));
        Assert.Equal(30 + 6 + 22, KeyHintLayout.TotalWidth(new[] { 30 }, 22));
    }

    [Fact]
    public void RightAlignedLeft_puts_the_row_against_the_right_edge()
    {
        var left = KeyHintLayout.RightAlignedLeft(20, 360, 125);
        Assert.Equal(235, left);
        Assert.Equal(360, left + 125);
    }

    [Fact]
    public void RightAlignedLeft_hides_the_row_when_the_panel_is_too_narrow()
    {
        Assert.Null(KeyHintLayout.RightAlignedLeft(20, 360, 341));
        Assert.Null(KeyHintLayout.RightAlignedLeft(20, 40, 21));
        Assert.Null(KeyHintLayout.RightAlignedLeft(20, 360, 0));
        Assert.Null(KeyHintLayout.RightAlignedLeft(360, 20, 10));
    }

    [Fact]
    public void RightAlignedLeft_fits_a_row_exactly_as_wide_as_the_panel()
    {
        var left = KeyHintLayout.RightAlignedLeft(20, 360, 340);
        Assert.Equal(20, left);
    }

    [Fact]
    public void RightAlignedLeft_keeps_a_wider_german_caption_inside_the_panel()
    {
        // English caption "Apply" versus the wider German "Übernehmen".
        int[] chips = { 38, 45 };
        var english = KeyHintLayout.TotalWidth(chips, 34);
        var german = KeyHintLayout.TotalWidth(chips, 78);
        Assert.True(german > english);
        var englishLeft = KeyHintLayout.RightAlignedLeft(20, 360, english);
        var germanLeft = KeyHintLayout.RightAlignedLeft(20, 360, german);
        Assert.NotNull(englishLeft);
        Assert.NotNull(germanLeft);
        Assert.True(germanLeft < englishLeft);
        Assert.True(germanLeft >= 20);
        Assert.Equal(360, germanLeft + german);
    }

    [Fact]
    public void FitsAt_reserves_the_gap_before_the_item_and_never_crosses_the_limit()
    {
        Assert.True(KeyHintLayout.FitsAt(24, 0, 100, 124));
        Assert.False(KeyHintLayout.FitsAt(24, 0, 100, 123));
        Assert.False(KeyHintLayout.FitsAt(24, 12, 100, 135));
        Assert.True(KeyHintLayout.FitsAt(24, 12, 100, 136));
        Assert.False(KeyHintLayout.FitsAt(24, 0, 0, 1000));
    }

    [Fact]
    public void FitsAt_keeps_dialog_hints_clear_of_the_buttons()
    {
        // Dialog footer: Esc + Abbrechen and Enter + OK must stop at limit before the first button.
        int[] esc = { 30 };
        int[] enter = { 46 };
        var cancelLimit = 356 - KeyHintLayout.ButtonGap;
        var x = 24;
        var escW = KeyHintLayout.TotalWidth(esc, 62);
        Assert.True(KeyHintLayout.FitsAt(x, 0, escW, cancelLimit));
        x += escW;
        var okW = KeyHintLayout.TotalWidth(enter, 24);
        Assert.True(KeyHintLayout.FitsAt(x, 12, okW, cancelLimit));

        // A narrow dialog drops the second hint instead of clipping it into the button row.
        var narrowLimit = x + 12 + okW - 1;
        Assert.False(KeyHintLayout.FitsAt(x, 12, okW, narrowLimit));
    }
}
