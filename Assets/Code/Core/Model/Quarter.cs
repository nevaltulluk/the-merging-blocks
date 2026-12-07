using System;

namespace MergingBlocks.Core.Model
{
    // The four quarters of a jelly's 2x2 sub-grid.
    public enum Quarter
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3
    }

    // A set of quarters, one bit each, so a piece's footprint is a single byte to compare and combine.
    [Flags]
    public enum QuarterMask : byte
    {
        None = 0,
        TopLeft = 1 << Quarter.TopLeft,
        TopRight = 1 << Quarter.TopRight,
        BottomLeft = 1 << Quarter.BottomLeft,
        BottomRight = 1 << Quarter.BottomRight,

        Top = TopLeft | TopRight,
        Bottom = BottomLeft | BottomRight,
        Left = TopLeft | BottomLeft,
        Right = TopRight | BottomRight,
        All = Top | Bottom
    }

    public static class Quarters
    {
        public const int Count = 4;

        public static QuarterMask ToMask(this Quarter quarter) => (QuarterMask)(1 << (int)quarter);

        public static bool Contains(this QuarterMask mask, Quarter quarter) => (mask & quarter.ToMask()) != 0;

        public static int CountQuarters(this QuarterMask mask)
        {
            int bits = (int)mask;
            int count = 0;
            while (bits != 0)
            {
                bits &= bits - 1;
                count++;
            }

            return count;
        }

        // Pieces are rectangles inside the 2x2: one quarter (1x1), a full row or column (2x1 / 1x2) or
        // all four (2x2). Two diagonal quarters or three in an L are not one piece.
        public static bool IsRectangle(this QuarterMask mask)
        {
            return mask is QuarterMask.TopLeft or QuarterMask.TopRight or QuarterMask.BottomLeft
                or QuarterMask.BottomRight or QuarterMask.Top or QuarterMask.Bottom
                or QuarterMask.Left or QuarterMask.Right or QuarterMask.All;
        }

        // The quarters on the side of a jelly that faces the given direction: the ones that touch the
        // neighbouring jelly there.
        public static QuarterMask Edge(Direction side)
        {
            return side switch
            {
                Direction.Up => QuarterMask.Top,
                Direction.Down => QuarterMask.Bottom,
                Direction.Left => QuarterMask.Left,
                Direction.Right => QuarterMask.Right,
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, null)
            };
        }

        // The quarter across a jelly's edge from this one, in the neighbouring jelly on that side.
        // TopRight of a jelly touches TopLeft of the jelly to its right, and BottomRight of the one above.
        public static Quarter Across(this Quarter quarter, Direction side)
        {
            return side switch
            {
                Direction.Left or Direction.Right => (Quarter)((int)quarter ^ 1), // flip column
                Direction.Up or Direction.Down => (Quarter)((int)quarter ^ 2), // flip row
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, null)
            };
        }
    }
}
