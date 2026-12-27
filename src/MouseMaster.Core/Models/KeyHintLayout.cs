namespace MouseMaster.Core.Models;

/// <summary>
/// Layout math for keycap shortcut hints, shared by the Buttons page action bar and the dialog footers.
/// Pure numbers so the layout can be unit tested: hints either fit with a real gap or hide, never clip or overlap.
/// </summary>
public static class KeyHintLayout
{
    /// <summary>Gap between two keycap chips of one shortcut, in pixels.</summary>
    public const int ChipGap = 4;

    /// <summary>Gap between the last keycap chip and its caption, in pixels.</summary>
    public const int CaptionGap = 6;

    /// <summary>Minimum gap between the action buttons and a hint beside them, in pixels.</summary>
    public const int ButtonGap = 16;

    /// <summary>Width of a row of keycap chips with an optional caption after the last chip.</summary>
    public static int TotalWidth(IReadOnlyList<int> chipWidths, int captionWidth = 0)
    {
        var total = 0;
        for (var i = 0; i < chipWidths.Count; i++)
            total += Math.Max(0, chipWidths[i]) + (i < chipWidths.Count - 1 ? ChipGap : 0);
        if (captionWidth > 0)
            total += (chipWidths.Count > 0 ? CaptionGap : 0) + captionWidth;
        return total;
    }

    /// <summary>
    /// Left position of a right-aligned row inside [leftEdge, rightEdge].
    /// Null when the row does not fit and must hide.
    /// </summary>
    public static int? RightAlignedLeft(int leftEdge, int rightEdge, int rowWidth)
    {
        var available = rightEdge - leftEdge;
        if (rowWidth <= 0 || available <= 0 || rowWidth > available) return null;
        return rightEdge - rowWidth;
    }

    /// <summary>
    /// True when an item of itemWidth fits left-aligned at x with the given gap before it
    /// and ends at or before limit.
    /// </summary>
    public static bool FitsAt(int x, int gap, int itemWidth, int limit)
        => itemWidth > 0 && x + Math.Max(0, gap) + itemWidth <= limit;
}
