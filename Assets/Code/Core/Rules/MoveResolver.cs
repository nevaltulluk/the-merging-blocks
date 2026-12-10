using System;
using System.Collections.Generic;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    // Plays a move: drops a jelly into a column and resolves everything that follows until the board
    // is at rest again.
    //
    // Each round of the chain:
    //   1. Color Blast. Every jelly that changed (the dropped one at first) is checked against its
    //      neighbours. Where two touching quarters share a color, that color's whole piece blasts in
    //      both jellies. All matches in a round blast together.
    //   2. Color Expand. A jelly with every piece blasted is removed; any other blasted jelly fills its
    //      holes with its remaining colors (JellyExpander has the priority rule).
    //   3. Ice. A frozen jelly next to any jelly that blasted loses one layer of ice (at most one per
    //      round). Frozen jellies never match, so they never blast; once thawed they are checked
    //      like any changed jelly.
    //   4. Gravity. Jellies above an empty cell fall until they rest on a jelly or the bottom.
    //      Frozen jellies stay where they are, so a column falls in stretches between them.
    // Jellies that expanded or fell are the ones checked in the next round. A round only starts when
    // something blasted, and every blast removes at least one piece, so the chain always ends.
    //
    // Only changed jellies need checking because a board at rest has no touching matches: any new
    // match involves a jelly that just changed. The jelly generator runs this thousands of times per
    // turn, so a resolver keeps its buffers between calls and allocates nothing once sized.
    public sealed class MoveResolver
    {
        private QuarterMask[] _blastMasks = Array.Empty<QuarterMask>();
        private bool[] _changed = Array.Empty<bool>();
        private bool[] _cracked = Array.Empty<bool>();
        private readonly List<Cell> _crackedCells = new List<Cell>();
        private readonly List<Cell> _check = new List<Cell>();
        private readonly List<Cell> _blasted = new List<Cell>();

        // Drops the jelly into the column and resolves the move. The record, when given, receives every
        // step for the view; leave it out for simulated moves.
        public MoveStats Drop(Board board, int column, Jelly jelly, MoveRecord record = null)
        {
            if (!jelly.IsValid)
            {
                throw new ArgumentException($"{jelly} is not a valid jelly.", nameof(jelly));
            }

            if (!board.TryGetDropCell(column, out Cell cell))
            {
                throw new InvalidOperationException($"Column {column} is full or outside the board.");
            }

            board.Set(cell, jelly);
            record?.Reset(cell, jelly);
            return Resolve(board, cell, record);
        }

        private MoveStats Resolve(Board board, Cell placed, MoveRecord record)
        {
            EnsureBuffers(board);

            int blasts = 0;
            int cleared = 0;
            int rounds = 0;
            int cracks = 0;

            _check.Clear();
            _check.Add(placed);

            while (true)
            {
                FindMatches(board);
                if (_blasted.Count == 0)
                {
                    break;
                }

                rounds++;
                ResolveRound round = record?.NextRound();
                ApplyBlasts(board, round, ref blasts, ref cleared);
                ApplyCracks(board, round, ref cracks);
                ApplyGravity(board, round);
                CollectChanged(board);
            }

            return new MoveStats(blasts, cleared, rounds, cracks);
        }

        // Marks, for every jelly in _check and the neighbours it touches, the pieces that blast.
        private void FindMatches(Board board)
        {
            _blasted.Clear();
            foreach (Cell cell in _check)
            {
                if (!board.IsLive(cell))
                {
                    continue;
                }

                Jelly jelly = board.Get(cell);
                foreach (Direction side in Directions.All)
                {
                    Cell next = cell.Step(side);
                    if (!board.IsLive(next))
                    {
                        continue;
                    }

                    Jelly neighbour = board.Get(next);
                    QuarterMask edge = Quarters.Edge(side);
                    for (int i = 0; i < Quarters.Count; i++)
                    {
                        Quarter quarter = (Quarter)i;
                        if (!edge.Contains(quarter))
                        {
                            continue;
                        }

                        JellyColor color = jelly[quarter];
                        if (color.IsNone || color != neighbour[quarter.Across(side)])
                        {
                            continue;
                        }

                        Mark(board, cell, jelly.MaskOf(color));
                        Mark(board, next, neighbour.MaskOf(color));
                    }
                }
            }
        }

        private void Mark(Board board, Cell cell, QuarterMask mask)
        {
            int index = Index(board, cell);
            if (_blastMasks[index] == QuarterMask.None)
            {
                _blasted.Add(cell);
            }

            _blastMasks[index] |= mask;
        }

        private void ApplyBlasts(Board board, ResolveRound round, ref int blasts, ref int cleared)
        {
            Span<Piece> pieces = stackalloc Piece[Quarters.Count];
            foreach (Cell cell in _blasted)
            {
                int index = Index(board, cell);
                QuarterMask mask = _blastMasks[index];
                _blastMasks[index] = QuarterMask.None;

                Jelly before = board.Get(cell);
                Jelly holed = before;
                int count = before.CopyPieces(pieces);
                for (int p = 0; p < count; p++)
                {
                    if ((pieces[p].Quarters & mask) == QuarterMask.None)
                    {
                        continue;
                    }

                    blasts++;
                    round?.Blasts.Add(new PieceBlast(cell, pieces[p].Color, pieces[p].Quarters));
                    for (int q = 0; q < Quarters.Count; q++)
                    {
                        if (pieces[p].Quarters.Contains((Quarter)q))
                        {
                            holed = holed.With((Quarter)q, JellyColor.None);
                        }
                    }
                }

                if (holed.IsEmpty)
                {
                    board.Clear(cell);
                    cleared++;
                    round?.Cleared.Add(cell);
                    continue;
                }

                Jelly after = JellyExpander.Expand(holed);
                board.Set(cell, after);
                _changed[index] = true;
                round?.Expands.Add(new JellyExpand(cell, before, after));
            }
        }

        // Every frozen jelly next to a cell that blasted this round loses one layer. One that thaws is
        // marked changed, so the next round checks it for matches.
        private void ApplyCracks(Board board, ResolveRound round, ref int cracks)
        {
            if (board.FrozenCount == 0)
            {
                return;
            }

            foreach (Cell cell in _blasted)
            {
                foreach (Direction side in Directions.All)
                {
                    Cell next = cell.Step(side);
                    if (!board.IsFrozen(next))
                    {
                        continue;
                    }

                    int index = Index(board, next);
                    if (_cracked[index])
                    {
                        continue;
                    }

                    _cracked[index] = true;
                    _crackedCells.Add(next);
                    int left = board.IceAt(next) - 1;
                    board.SetIce(next, left);
                    cracks++;
                    round?.Cracks.Add(new IceCrack(next, left));
                    if (left == 0)
                    {
                        _changed[index] = true;
                    }
                }
            }

            foreach (Cell cell in _crackedCells)
            {
                _cracked[Index(board, cell)] = false;
            }

            _crackedCells.Clear();
        }

        // Compacts every column downward, keeping the order of the jellies in it. A frozen jelly does
        // not move and the jellies above it land on it. A jelly that moves takes its changed flag
        // along and is marked changed itself.
        private void ApplyGravity(Board board, ResolveRound round)
        {
            for (int x = 0; x < board.Columns; x++)
            {
                int landing = 0;
                for (int y = 0; y < board.Rows; y++)
                {
                    Cell from = new Cell(x, y);
                    if (!board.HasJelly(from))
                    {
                        continue;
                    }

                    if (board.IsFrozen(from))
                    {
                        landing = y + 1;
                        continue;
                    }

                    if (y != landing)
                    {
                        Cell to = new Cell(x, landing);
                        Jelly jelly = board.Get(from);
                        board.Set(to, jelly);
                        board.Clear(from);
                        _changed[Index(board, from)] = false;
                        _changed[Index(board, to)] = true;
                        round?.Falls.Add(new JellyFall(from, to, jelly));
                    }

                    landing++;
                }
            }
        }

        private void CollectChanged(Board board)
        {
            _check.Clear();
            for (int i = 0; i < _changed.Length; i++)
            {
                if (!_changed[i])
                {
                    continue;
                }

                _changed[i] = false;
                Cell cell = new Cell(i % board.Columns, i / board.Columns);
                if (board.HasJelly(cell))
                {
                    _check.Add(cell);
                }
            }
        }

        private void EnsureBuffers(Board board)
        {
            if (_blastMasks.Length != board.CellCount)
            {
                _blastMasks = new QuarterMask[board.CellCount];
                _changed = new bool[board.CellCount];
                _cracked = new bool[board.CellCount];
            }
        }

        private static int Index(Board board, Cell cell) => cell.Y * board.Columns + cell.X;
    }
}
