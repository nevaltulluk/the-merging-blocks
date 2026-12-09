using System.Collections.Generic;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    // A generated jelly and what it can do on the board it was made for.
    public readonly struct SlotJelly
    {
        public readonly Jelly Jelly;

        // The column where this jelly does the most, and what it does there. For the left slot that
        // best outcome is the one being kept low; for the others it is the one being made high.
        public readonly int BestColumn;
        public readonly MoveStats Best;

        // The player sees only the jelly's shape, not its colors, until it is dropped.
        public readonly bool Hidden;

        public SlotJelly(Jelly jelly, int bestColumn, MoveStats best, bool hidden = false)
        {
            Jelly = jelly;
            BestColumn = bestColumn;
            Best = best;
            Hidden = hidden;
        }

        public SlotJelly WithHidden(bool hidden) => new SlotJelly(Jelly, BestColumn, Best, hidden);

        public override string ToString() => $"{(Hidden ? "hidden " : "")}{Jelly} best in column {BestColumn}: {Best}";
    }

    // The three jellies offered once the previous three are placed.
    public readonly struct SlotOffer
    {
        public readonly SlotJelly Left;
        public readonly SlotJelly Middle;
        public readonly SlotJelly Right;

        public SlotOffer(SlotJelly left, SlotJelly middle, SlotJelly right)
        {
            Left = left;
            Middle = middle;
            Right = right;
        }
    }

    // Makes the three slot jellies by trying every valid jelly in every column on a copy of the board
    // and keeping the numbers each move gives, chain reactions included.
    //
    //   Left:   a 4-color jelly whose best column gives the fewest blasts (then clears the fewest).
    //           Wherever the player puts it, it cannot blast more than that: the minimum is
    //           guaranteed.
    //   Middle: the jelly (any color count) whose best column clears the most jellies, then blasts
    //           the most as a tie-break.
    //   Right:  a 2-color jelly whose best column gives the most blasts, then clears the most.
    //
    // Levels with fewer than 4 colors cannot make a 4-color jelly; the left slot then uses as many
    // colors as the level has. Ties between equal jellies are broken at random with the caller's
    // seeded random source, so offers vary but replays stay the same.
    //
    // Cost: up to ~3,000 jellies x columns. A move only blasts if the dropped jelly matches a
    // neighbour of its landing cell, which is checked first and skips the simulation for most tries.
    public sealed class SlotJellyGenerator
    {
        public const int LeftColorCount = 4;
        public const int RightColorCount = 2;

        private readonly JellyCatalog _catalog;
        private readonly MoveResolver _resolver = new MoveResolver();
        private readonly List<Jelly> _candidates = new List<Jelly>();
        private Board _scratch;

        public SlotJellyGenerator(int colors)
        {
            _catalog = new JellyCatalog(colors);
            for (int count = 1; count <= Quarters.Count; count++)
            {
                IReadOnlyList<Jelly> group = _catalog.WithColorCount(count);
                for (int i = 0; i < group.Count; i++)
                {
                    _candidates.Add(group[i]);
                }
            }

            LeftColors = System.Math.Min(LeftColorCount, colors);
        }

        public int Colors => _catalog.Colors;

        // Colors in the left slot's jelly: 4, or fewer when the level has fewer colors.
        public int LeftColors { get; }

        public SlotOffer Generate(Board board, SeededRandom random) => Generate(board, random, default);

        // Same rules, but each slot skips the jelly `avoid` holds in that slot (the Fresh Tray powerup
        // must not hand back what the player already has). A slot falls back to the jelly it avoids
        // only when it has no other choice, e.g. a level with a single color.
        public SlotOffer Generate(Board board, SeededRandom random, SlotOffer avoid)
        {
            Pick left = Pick.Lowest();
            Pick middle = Pick.Highest();
            Pick right = Pick.Highest();
            SlotJelly avoidedLeft = default;
            SlotJelly avoidedMiddle = default;
            SlotJelly avoidedRight = default;

            foreach (Jelly jelly in _candidates)
            {
                Evaluate(board, jelly, out int blastColumn, out MoveStats mostBlasts, out int clearColumn,
                    out MoveStats mostCleared);

                int colorCount = jelly.ColorCount;
                if (colorCount == LeftColors)
                {
                    SlotJelly candidate = new SlotJelly(jelly, blastColumn, mostBlasts);
                    if (jelly == avoid.Left.Jelly)
                    {
                        avoidedLeft = candidate;
                    }
                    else
                    {
                        left.Offer(candidate, mostBlasts.Blasts, mostBlasts.ClearedJellies, random);
                    }
                }

                if (colorCount == RightColorCount)
                {
                    SlotJelly candidate = new SlotJelly(jelly, blastColumn, mostBlasts);
                    if (jelly == avoid.Right.Jelly)
                    {
                        avoidedRight = candidate;
                    }
                    else
                    {
                        right.Offer(candidate, mostBlasts.Blasts, mostBlasts.ClearedJellies, random);
                    }
                }

                SlotJelly middleCandidate = new SlotJelly(jelly, clearColumn, mostCleared);
                if (jelly == avoid.Middle.Jelly)
                {
                    avoidedMiddle = middleCandidate;
                }
                else
                {
                    middle.Offer(middleCandidate, mostCleared.ClearedJellies, mostCleared.Blasts, random);
                }
            }

            return new SlotOffer(
                left.HasResult ? left.Result : avoidedLeft,
                middle.HasResult ? middle.Result : avoidedMiddle,
                right.HasResult ? right.Result : avoidedRight);
        }

        // What dropping this jelly does in its best column, measured two ways: by blasts (then
        // cleared) and by cleared jellies (then blasts). A full board leaves both at column -1.
        public void Evaluate(Board board, Jelly jelly, out int blastColumn, out MoveStats mostBlasts,
            out int clearColumn, out MoveStats mostCleared)
        {
            blastColumn = -1;
            clearColumn = -1;
            mostBlasts = default;
            mostCleared = default;

            for (int column = 0; column < board.Columns; column++)
            {
                if (!board.TryGetDropCell(column, out Cell cell))
                {
                    continue;
                }

                MoveStats stats = TouchesAMatch(board, cell, jelly) ? Simulate(board, column, jelly) : default;

                if (blastColumn < 0 || IsBetter(stats.Blasts, stats.ClearedJellies, mostBlasts.Blasts, mostBlasts.ClearedJellies))
                {
                    blastColumn = column;
                    mostBlasts = stats;
                }

                if (clearColumn < 0 || IsBetter(stats.ClearedJellies, stats.Blasts, mostCleared.ClearedJellies, mostCleared.Blasts))
                {
                    clearColumn = column;
                    mostCleared = stats;
                }
            }
        }

        private MoveStats Simulate(Board board, int column, Jelly jelly)
        {
            if (_scratch == null || _scratch.Columns != board.Columns || _scratch.Rows != board.Rows)
            {
                _scratch = new Board(board.Columns, board.Rows);
            }

            _scratch.CopyFrom(board);
            return _resolver.Drop(_scratch, column, jelly);
        }

        // Without a match at the landing cell nothing blasts, so nothing else can happen either.
        private static bool TouchesAMatch(Board board, Cell cell, Jelly jelly)
        {
            foreach (Direction side in Directions.All)
            {
                Cell next = cell.Step(side);
                if (board.HasJelly(next) && jelly.MatchesAcross(side, board.Get(next)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsBetter(int primary, int secondary, int bestPrimary, int bestSecondary)
        {
            return primary > bestPrimary || (primary == bestPrimary && secondary > bestSecondary);
        }

        // Keeps the best offer seen so far by (primary, secondary), picking uniformly among equals
        // (reservoir sampling: the k-th equal replaces the kept one with chance 1/k).
        private struct Pick
        {
            private bool _lowest;
            private bool _any;
            private int _primary;
            private int _secondary;
            private int _ties;

            public SlotJelly Result;

            public bool HasResult => _any;

            public static Pick Lowest() => new Pick { _lowest = true };
            public static Pick Highest() => new Pick { _lowest = false };

            public void Offer(SlotJelly candidate, int primary, int secondary, SeededRandom random)
            {
                int order = !_any ? 1 : Compare(primary, secondary);
                if (order > 0)
                {
                    _any = true;
                    _primary = primary;
                    _secondary = secondary;
                    _ties = 1;
                    Result = candidate;
                }
                else if (order == 0)
                {
                    _ties++;
                    if (random.Next(_ties) == 0)
                    {
                        Result = candidate;
                    }
                }
            }

            // > 0 when the new numbers are better than the kept ones.
            private int Compare(int primary, int secondary)
            {
                int result = primary != _primary ? primary.CompareTo(_primary) : secondary.CompareTo(_secondary);
                return _lowest ? -result : result;
            }
        }
    }
}
