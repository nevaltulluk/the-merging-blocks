using System;

namespace MergingBlocks.Core.Model
{
    // One color a jelly piece can have. The model only needs to tell colors apart, so it is a small
    // index; what each index looks like on screen is the view's palette. Index 0 is reserved for
    // None: an empty quarter, which only exists while a move is resolving (after a blast, before the
    // remaining colors expand into it).
    public readonly struct JellyColor : IEquatable<JellyColor>
    {
        public const int MaxColors = 8;

        public static readonly JellyColor None = default;

        private readonly byte _value;

        private JellyColor(byte value) => _value = value;

        // Colors are numbered 1..MaxColors so that default(JellyColor) is None.
        public static JellyColor FromIndex(int index)
        {
            if (index < 1 || index > MaxColors)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Color index must be 1..{MaxColors}.");
            }

            return new JellyColor((byte)index);
        }

        public int Index => _value;
        public bool IsNone => _value == 0;

        public bool Equals(JellyColor other) => _value == other._value;
        public override bool Equals(object obj) => obj is JellyColor other && Equals(other);
        public override int GetHashCode() => _value;

        public static bool operator ==(JellyColor a, JellyColor b) => a._value == b._value;
        public static bool operator !=(JellyColor a, JellyColor b) => a._value != b._value;

        public override string ToString() => IsNone ? "-" : _value.ToString();
    }
}
