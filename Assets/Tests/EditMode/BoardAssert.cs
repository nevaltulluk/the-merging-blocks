using System.Collections.Generic;
using MergingBlocks.Core.Model;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    internal static class BoardAssert
    {
        private static readonly List<Cell> Cells = new List<Cell>();

        // What every board between moves promises: valid jellies, nothing floating but frozen jellies,
        // and no two touching quarters of unfrozen neighbouring jellies with the same color. The message (which prints the board) is
        // only built on failure, since random-play tests call this after every move.
        public static void AtRest(Board board, string context = null)
        {
            board.CollectJellyCells(Cells);
            foreach (Cell cell in Cells)
            {
                Jelly jelly = board.Get(cell);
                if (!jelly.IsValid)
                {
                    Fail(board, context, $"{cell} {jelly} is not valid");
                }

                // Frozen jellies stay put, so they may have holes under them.
                if (cell.Y > 0 && !board.IsFrozen(cell) && !board.HasJelly(cell.Step(Direction.Down)))
                {
                    Fail(board, context, $"{cell} floats");
                }

                foreach (Direction side in Directions.All)
                {
                    Cell next = cell.Step(side);
                    if (board.IsLive(cell) && board.IsLive(next) && jelly.MatchesAcross(side, board.Get(next)))
                    {
                        Fail(board, context, $"{cell} matches {next}");
                    }
                }
            }
        }

        private static void Fail(Board board, string context, string problem)
        {
            Assert.Fail($"{problem}\n{context}\n{board}");
        }
    }
}
