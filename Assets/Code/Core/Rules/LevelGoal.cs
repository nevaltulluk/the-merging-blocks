using System;
using System.Collections.Generic;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    // What a level asks for: blast so many pieces of each of a few colors ("12 red, 9 green"), and on
    // levels with frozen jellies, break so many layers of ice. Every color piece that blasts counts
    // once, chain links included; every layer that cracks counts once. The level is won once every
    // target is reached.
    //
    // A clear-the-board goal instead asks for every jelly to go; it has no color or ice targets.
    public sealed class LevelGoal
    {
        // When a level does not list its targets, the colors with the most pieces on the starting
        // board are picked, up to this many, each asking for as many pieces as the board starts with.
        public const int AutoColors = 3;

        private readonly int[] _targets;
        private readonly int[] _blasted;
        private readonly List<JellyColor> _colors = new List<JellyColor>();
        private int _iceCracked;
        private Board _clearBoard;

        // targets[i] is how many pieces of color index i + 1 to blast; 0 means that color is not asked
        // for. ice is how many layers of ice to break, 0 for none.
        public LevelGoal(IReadOnlyList<int> targets, int ice = 0)
        {
            IceTarget = Math.Max(0, ice);
            _targets = new int[JellyColor.MaxColors];
            _blasted = new int[JellyColor.MaxColors];
            for (int i = 0; i < _targets.Length && targets != null && i < targets.Count; i++)
            {
                _targets[i] = Math.Max(0, targets[i]);
                if (_targets[i] > 0)
                {
                    _colors.Add(JellyColor.FromIndex(i + 1));
                }
            }
        }

        // The colors asked for, in color order.
        public IReadOnlyList<JellyColor> Colors => _colors;

        // Layers of ice to break; 0 when the level does not ask for any.
        public int IceTarget { get; }

        public bool HasIceTarget => IceTarget > 0;

        public int IceRemaining => IceRemainingBefore(0);

        // What was left before the last `notYetShown` cracks counted, for a view that is still
        // playing a move's animation.
        public int IceRemainingBefore(int notYetShown) => Math.Max(0, IceTarget - (_iceCracked - notYetShown));

        public bool IsEmpty => _colors.Count == 0 && !HasIceTarget && !ClearsBoard;

        // True for a clear-the-board goal.
        public bool ClearsBoard => _clearBoard != null;

        // Jellies still on the board, for a clear-the-board goal.
        public int JelliesRemaining => _clearBoard?.JellyCount ?? 0;

        public static LevelGoal ClearBoard(Board board)
        {
            return new LevelGoal(null) { _clearBoard = board ?? throw new ArgumentNullException(nameof(board)) };
        }

        public bool IsMet
        {
            get
            {
                if (ClearsBoard)
                {
                    return _clearBoard.IsCleared;
                }

                foreach (JellyColor color in _colors)
                {
                    if (Remaining(color) > 0)
                    {
                        return false;
                    }
                }

                return IceRemaining == 0 && !IsEmpty;
            }
        }

        public int Target(JellyColor color) => color.IsNone ? 0 : _targets[color.Index - 1];

        // What was left before the last `notYetShown` pieces of this color counted.
        public int RemainingBefore(JellyColor color, int notYetShown) =>
            color.IsNone ? 0 : Math.Max(0, _targets[color.Index - 1] - (_blasted[color.Index - 1] - notYetShown));

        public int Remaining(JellyColor color) =>
            color.IsNone ? 0 : Math.Max(0, _targets[color.Index - 1] - _blasted[color.Index - 1]);

        // The level's own color targets when it lists any, otherwise ones picked from the starting
        // board. Ice: the level's own count when above 0, otherwise every layer on the starting board
        // (none on a board without ice).
        public static LevelGoal For(IReadOnlyList<int> targets, int ice, Board board, bool clearBoard = false)
        {
            if (clearBoard)
            {
                return ClearBoard(board);
            }

            int iceTarget = ice > 0 ? ice : IceLayersOn(board);
            if (targets != null)
            {
                foreach (int target in targets)
                {
                    if (target > 0)
                    {
                        return new LevelGoal(targets, iceTarget);
                    }
                }
            }

            return FromBoard(board, AutoColors, iceTarget);
        }

        public static int IceLayersOn(Board board)
        {
            int layers = 0;
            for (int x = 0; x < board.Columns; x++)
            {
                for (int y = 0; y < board.Rows; y++)
                {
                    layers += board.IceAt(new Cell(x, y));
                }
            }

            return layers;
        }

        public static LevelGoal FromBoard(Board board, int colors = AutoColors, int ice = 0)
        {
            int[] pieces = new int[JellyColor.MaxColors];
            List<Cell> cells = new List<Cell>(board.JellyCount);
            board.CollectJellyCells(cells);
            Span<Piece> buffer = stackalloc Piece[Quarters.Count];
            foreach (Cell cell in cells)
            {
                int count = board.Get(cell).CopyPieces(buffer);
                for (int p = 0; p < count; p++)
                {
                    pieces[buffer[p].Color.Index - 1]++;
                }
            }

            // Most pieces first; equal counts keep color order.
            List<int> order = new List<int>();
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] > 0)
                {
                    order.Add(i);
                }
            }

            order.Sort((a, b) => pieces[a] != pieces[b] ? pieces[b].CompareTo(pieces[a]) : a.CompareTo(b));

            int[] targets = new int[JellyColor.MaxColors];
            for (int i = 0; i < order.Count && i < colors; i++)
            {
                targets[order[i]] = pieces[order[i]];
            }

            return new LevelGoal(targets, ice);
        }

        // Counts the pieces a move blasted and the ice it broke.
        public void Count(MoveRecord record)
        {
            for (int r = 0; r < record.RoundCount; r++)
            {
                ResolveRound round = record.GetRound(r);
                foreach (PieceBlast blast in round.Blasts)
                {
                    if (!blast.Color.IsNone)
                    {
                        _blasted[blast.Color.Index - 1]++;
                    }
                }

                _iceCracked += round.Cracks.Count;
            }
        }
    }
}
