using System;

namespace MergingBlocks.Core.Model
{
    public enum Direction
    {
        Up = 0,
        Down = 1,
        Left = 2,
        Right = 3
    }

    public static class Directions
    {
        // Fixed order, so anything that walks neighbours does so the same way every run.
        public static readonly Direction[] All = { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

        public static Direction Opposite(this Direction direction)
        {
            return direction switch
            {
                Direction.Up => Direction.Down,
                Direction.Down => Direction.Up,
                Direction.Left => Direction.Right,
                Direction.Right => Direction.Left,
                _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
            };
        }
    }

    // A board position. X grows to the right, Y grows upward with row 0 at the bottom, which is the
    // way gravity pulls.
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Step(Direction direction)
        {
            return direction switch
            {
                Direction.Up => new Cell(X, Y + 1),
                Direction.Down => new Cell(X, Y - 1),
                Direction.Left => new Cell(X - 1, Y),
                Direction.Right => new Cell(X + 1, Y),
                _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
            };
        }

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        public override string ToString() => $"({X}, {Y})";
    }
}
