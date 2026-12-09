using System;
using System.Collections.Generic;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Levels
{
    // Builds a level's starting board from its params. The same params always give the same board.
    //
    // What a starting board guarantees:
    // - GridFillRate of the cells hold a jelly (rounded to the nearest cell).
    // - It is at rest: jellies are stacked from the bottom of each column, nothing floats.
    // - Nothing is waiting to blast: no two touching quarters of neighbouring jellies share a color.
    // - Only colors 1..Colors are used.
    // - FrozenJellies of the jellies are frozen with IceLayers layers each. They are picked after the
    //   board is filled, from the same random stream, so adding ice to a level keeps its jellies.
    //
    // Cells are filled bottom row first, left to right, so each new jelly only has to avoid its left
    // and lower neighbours. A depth-first search backs up when a cell has no fitting jelly, which with
    // few colors and a full board does happen; if the search runs long it starts over with new column
    // heights from the same random stream, so the result stays deterministic.
    public static class LevelGenerator
    {
        public const int MaxAttempts = 50;
        private const int StepBudgetPerAttempt = 20000;

        // How often each color count is wanted, for 1..4 colors. Mostly two and three color jellies:
        // solid ones are dull and four color ones crowd the board.
        private static readonly int[] ColorCountWeights = { 0, 1, 4, 4, 2 };

        public static Board Generate(LevelParams level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            if (!level.IsValid())
            {
                throw new ArgumentException($"Invalid level params: {level}", nameof(level));
            }

            JellyCatalog catalog = new JellyCatalog(level.Colors);
            SeededRandom random = new SeededRandom(level.Seed);
            Board board = new Board(level.GridColumns, level.GridRows);
            int jellyCount = JellyCountFor(level);

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                List<Cell> cells = PickCells(level, jellyCount, random);
                Search search = new Search(board, catalog, cells, random);
                if (search.Run())
                {
                    Freeze(board, cells, level, random);
                    return board;
                }

                for (int i = 0; i < cells.Count; i++)
                {
                    board.Clear(cells[i]);
                }
            }

            throw new InvalidOperationException($"Could not generate a board for {level} in {MaxAttempts} attempts.");
        }

        private static void Freeze(Board board, List<Cell> cells, LevelParams level, SeededRandom random)
        {
            int count = Math.Min(level.FrozenJellies, cells.Count);
            if (count <= 0)
            {
                return;
            }

            Cell[] pool = cells.ToArray();
            random.Shuffle(pool, pool.Length);
            for (int i = 0; i < count; i++)
            {
                board.SetIce(pool[i], level.IceLayersOrDefault);
            }
        }

        public static int JellyCountFor(LevelParams level)
        {
            int count = (int)Math.Round(level.CellCount * (double)level.GridFillRate, MidpointRounding.AwayFromZero);
            return Math.Max(0, Math.Min(level.CellCount, count));
        }

        // Spreads the jellies over the columns one at a time into a random column that has room, then
        // lists the cells bottom row first so every jelly has its support filled before it.
        private static List<Cell> PickCells(LevelParams level, int jellyCount, SeededRandom random)
        {
            int[] heights = new int[level.GridColumns];
            int[] open = new int[level.GridColumns];
            int openCount = level.GridColumns;
            for (int x = 0; x < open.Length; x++)
            {
                open[x] = x;
            }

            for (int i = 0; i < jellyCount; i++)
            {
                int slot = random.Next(openCount);
                int column = open[slot];
                heights[column]++;
                if (heights[column] == level.GridRows)
                {
                    open[slot] = open[--openCount];
                }
            }

            List<Cell> cells = new List<Cell>(jellyCount);
            for (int y = 0; y < level.GridRows; y++)
            {
                for (int x = 0; x < level.GridColumns; x++)
                {
                    if (y < heights[x])
                    {
                        cells.Add(new Cell(x, y));
                    }
                }
            }

            return cells;
        }

        private sealed class Search
        {
            private readonly Board _board;
            private readonly JellyCatalog _catalog;
            private readonly List<Cell> _cells;
            private readonly SeededRandom _random;
            private int _steps;

            public Search(Board board, JellyCatalog catalog, List<Cell> cells, SeededRandom random)
            {
                _board = board;
                _catalog = catalog;
                _cells = cells;
                _random = random;
            }

            public bool Run() => Fill(0);

            private bool Fill(int index)
            {
                if (index == _cells.Count)
                {
                    return true;
                }

                Cell cell = _cells[index];
                int[] counts = ColorCountOrder();
                foreach (int count in counts)
                {
                    IReadOnlyList<Jelly> options = _catalog.WithColorCount(count);
                    if (options.Count == 0)
                    {
                        continue;
                    }

                    // Walk every option from a random start: uniform enough, and no shuffled copy.
                    int start = _random.Next(options.Count);
                    for (int i = 0; i < options.Count; i++)
                    {
                        if (++_steps > StepBudgetPerAttempt)
                        {
                            return false;
                        }

                        Jelly jelly = options[(start + i) % options.Count];
                        if (!Fits(cell, jelly))
                        {
                            continue;
                        }

                        _board.Set(cell, jelly);
                        if (Fill(index + 1))
                        {
                            return true;
                        }

                        _board.Clear(cell);
                        if (_steps > StepBudgetPerAttempt)
                        {
                            return false;
                        }
                    }
                }

                return false;
            }

            // Only the left and lower neighbours can be filled yet.
            private bool Fits(Cell cell, Jelly jelly)
            {
                Cell left = cell.Step(Direction.Left);
                if (_board.HasJelly(left) && jelly.MatchesAcross(Direction.Left, _board.Get(left)))
                {
                    return false;
                }

                Cell below = cell.Step(Direction.Down);
                return !(_board.HasJelly(below) && jelly.MatchesAcross(Direction.Down, _board.Get(below)));
            }

            // Color counts 1..4 in a weighted random order: the first is the preferred one, the rest
            // are fallbacks when nothing with the preferred count fits.
            private int[] ColorCountOrder()
            {
                int[] order = new int[Quarters.Count];
                int[] weights = (int[])ColorCountWeights.Clone();
                for (int i = 0; i < order.Length; i++)
                {
                    int total = 0;
                    for (int count = 1; count <= Quarters.Count; count++)
                    {
                        total += weights[count];
                    }

                    int roll = _random.Next(total);
                    for (int count = 1; count <= Quarters.Count; count++)
                    {
                        roll -= weights[count];
                        if (roll < 0)
                        {
                            order[i] = count;
                            weights[count] = 0;
                            break;
                        }
                    }
                }

                return order;
            }
        }
    }
}
