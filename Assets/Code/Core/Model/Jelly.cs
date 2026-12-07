using System;

namespace MergingBlocks.Core.Model
{
    // One colored piece of a jelly: a color and the quarters it covers.
    public readonly struct Piece : IEquatable<Piece>
    {
        public readonly JellyColor Color;
        public readonly QuarterMask Quarters;

        public Piece(JellyColor color, QuarterMask quarters)
        {
            Color = color;
            Quarters = quarters;
        }

        public int Size => Quarters.CountQuarters();

        public bool Equals(Piece other) => Color == other.Color && Quarters == other.Quarters;
        public override bool Equals(object obj) => obj is Piece other && Equals(other);
        public override int GetHashCode() => (Color.GetHashCode() * 31) ^ (int)Quarters;

        public override string ToString() => $"{Color}:{Quarters}";
    }

    // A jelly is a 2x2 sub-grid of colored quarters. Quarters of the same color form one piece, and a
    // piece must be a rectangle: 1x1, 2x1, 1x2 or 2x2. So a jelly holds 1 to 4 colors, each color
    // exactly once.
    //
    // A small immutable value (four bytes), so a board is a flat array of them and copying a board
    // for a simulated move costs one array copy. default(Jelly) is Empty: the cell holds nothing.
    public readonly struct Jelly : IEquatable<Jelly>
    {
        public static readonly Jelly Empty = default;

        private readonly JellyColor _topLeft;
        private readonly JellyColor _topRight;
        private readonly JellyColor _bottomLeft;
        private readonly JellyColor _bottomRight;

        public Jelly(JellyColor topLeft, JellyColor topRight, JellyColor bottomLeft, JellyColor bottomRight)
        {
            _topLeft = topLeft;
            _topRight = topRight;
            _bottomLeft = bottomLeft;
            _bottomRight = bottomRight;
        }

        // One color filling the whole jelly.
        public static Jelly Solid(JellyColor color) => new Jelly(color, color, color, color);

        // Two colors split into a top half and a bottom half.
        public static Jelly SplitHorizontal(JellyColor top, JellyColor bottom) => new Jelly(top, top, bottom, bottom);

        // Two colors split into a left half and a right half.
        public static Jelly SplitVertical(JellyColor left, JellyColor right) => new Jelly(left, right, left, right);

        public JellyColor this[Quarter quarter]
        {
            get
            {
                return quarter switch
                {
                    Quarter.TopLeft => _topLeft,
                    Quarter.TopRight => _topRight,
                    Quarter.BottomLeft => _bottomLeft,
                    Quarter.BottomRight => _bottomRight,
                    _ => throw new ArgumentOutOfRangeException(nameof(quarter), quarter, null)
                };
            }
        }

        public Jelly With(Quarter quarter, JellyColor color)
        {
            return new Jelly(
                quarter == Quarter.TopLeft ? color : _topLeft,
                quarter == Quarter.TopRight ? color : _topRight,
                quarter == Quarter.BottomLeft ? color : _bottomLeft,
                quarter == Quarter.BottomRight ? color : _bottomRight);
        }

        // Every quarter is None: no jelly at all.
        public bool IsEmpty => _topLeft.IsNone && _topRight.IsNone && _bottomLeft.IsNone && _bottomRight.IsNone;

        // No quarter is None. A jelly at rest is always complete; only mid-move does it have holes.
        public bool IsComplete => !_topLeft.IsNone && !_topRight.IsNone && !_bottomLeft.IsNone && !_bottomRight.IsNone;

        // The quarters that hold this color.
        public QuarterMask MaskOf(JellyColor color)
        {
            QuarterMask mask = QuarterMask.None;
            if (color.IsNone)
            {
                return mask;
            }

            if (_topLeft == color) mask |= QuarterMask.TopLeft;
            if (_topRight == color) mask |= QuarterMask.TopRight;
            if (_bottomLeft == color) mask |= QuarterMask.BottomLeft;
            if (_bottomRight == color) mask |= QuarterMask.BottomRight;
            return mask;
        }

        public bool Contains(JellyColor color) => MaskOf(color) != QuarterMask.None;

        // Fills the buffer with this jelly's pieces, one per color, in quarter order (the color of the
        // top-left quarter first). Returns how many were written. Allocation-free; a buffer of
        // Quarters.Count always fits.
        public int CopyPieces(Span<Piece> buffer)
        {
            int count = 0;
            QuarterMask seen = QuarterMask.None;
            for (int i = 0; i < Quarters.Count; i++)
            {
                Quarter quarter = (Quarter)i;
                JellyColor color = this[quarter];
                if (color.IsNone || seen.Contains(quarter))
                {
                    continue;
                }

                QuarterMask mask = MaskOf(color);
                seen |= mask;
                buffer[count++] = new Piece(color, mask);
            }

            return count;
        }

        public int ColorCount
        {
            get
            {
                Span<Piece> pieces = stackalloc Piece[Quarters.Count];
                return CopyPieces(pieces);
            }
        }

        // A jelly that can sit on the board: complete, and every color is one rectangular piece.
        // This rules out three quarters of one color (an L) and one color on two diagonal quarters.
        public bool IsValid
        {
            get
            {
                if (!IsComplete)
                {
                    return false;
                }

                Span<Piece> pieces = stackalloc Piece[Quarters.Count];
                int count = CopyPieces(pieces);
                for (int i = 0; i < count; i++)
                {
                    if (!pieces[i].Quarters.IsRectangle())
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        // Does any quarter on this jelly's edge facing `side` have the same color as the quarter it
        // touches in `neighbour` (the jelly on that side)? Colors only touch along a shared edge,
        // quarter to quarter: a jelly's top-right meets its right neighbour's top-left.
        public bool MatchesAcross(Direction side, Jelly neighbour)
        {
            QuarterMask edge = Quarters.Edge(side);
            for (int i = 0; i < Quarters.Count; i++)
            {
                Quarter quarter = (Quarter)i;
                if (!edge.Contains(quarter))
                {
                    continue;
                }

                JellyColor color = this[quarter];
                if (!color.IsNone && color == neighbour[quarter.Across(side)])
                {
                    return true;
                }
            }

            return false;
        }

        public bool Equals(Jelly other)
        {
            return _topLeft == other._topLeft && _topRight == other._topRight
                   && _bottomLeft == other._bottomLeft && _bottomRight == other._bottomRight;
        }

        public override bool Equals(object obj) => obj is Jelly other && Equals(other);

        public override int GetHashCode()
        {
            return _topLeft.Index | (_topRight.Index << 8) | (_bottomLeft.Index << 16) | (_bottomRight.Index << 24);
        }

        public static bool operator ==(Jelly a, Jelly b) => a.Equals(b);
        public static bool operator !=(Jelly a, Jelly b) => !a.Equals(b);

        // Top row, then bottom row: "[1 2 / 3 4]", or "[ ]" when empty.
        public override string ToString()
        {
            return IsEmpty ? "[ ]" : $"[{_topLeft} {_topRight} / {_bottomLeft} {_bottomRight}]";
        }
    }
}
