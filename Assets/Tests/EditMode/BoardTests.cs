using System;
using System.Collections.Generic;
using MergingBlocks.Core.Model;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class BoardTests
    {
        private static readonly JellyColor Red = JellyColor.FromIndex(1);
        private static readonly JellyColor Blue = JellyColor.FromIndex(2);

        private Board _board;

        [SetUp]
        public void SetUp() => _board = new Board(3, 4);

        [Test]
        public void New_IsEmptyAndClearedNotFull()
        {
            Assert.AreEqual(12, _board.CellCount);
            Assert.AreEqual(0, _board.JellyCount);
            Assert.AreEqual(12, _board.EmptyCount);
            Assert.IsTrue(_board.IsCleared);
            Assert.IsFalse(_board.IsFull);
        }

        [Test]
        public void BadSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Board(0, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Board(3, 0));
        }

        [Test]
        public void IsInside_ChecksAllFourEdges()
        {
            Assert.IsTrue(_board.IsInside(new Cell(0, 0)));
            Assert.IsTrue(_board.IsInside(new Cell(2, 3)));
            Assert.IsFalse(_board.IsInside(new Cell(-1, 0)));
            Assert.IsFalse(_board.IsInside(new Cell(0, -1)));
            Assert.IsFalse(_board.IsInside(new Cell(3, 0)));
            Assert.IsFalse(_board.IsInside(new Cell(0, 4)));
        }

        [Test]
        public void Place_StoresTheJellyAndCountsIt()
        {
            Cell cell = new Cell(1, 2);
            Jelly jelly = Jelly.SplitVertical(Red, Blue);

            _board.Place(cell, jelly);

            Assert.AreEqual(jelly, _board.Get(cell));
            Assert.IsTrue(_board.HasJelly(cell));
            Assert.IsFalse(_board.CanPlace(cell));
            Assert.AreEqual(1, _board.JellyCount);
            Assert.IsFalse(_board.IsCleared);
        }

        [Test]
        public void Place_OnTakenCell_Throws()
        {
            Cell cell = new Cell(0, 0);
            _board.Place(cell, Jelly.Solid(Red));

            Assert.Throws<InvalidOperationException>(() => _board.Place(cell, Jelly.Solid(Blue)));
            Assert.AreEqual(1, _board.JellyCount);
        }

        [Test]
        public void Place_OutsideOrInvalid_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => _board.Place(new Cell(5, 5), Jelly.Solid(Red)));
            Assert.Throws<ArgumentException>(() => _board.Place(new Cell(0, 0), new Jelly(Red, Red, Red, Blue)));
            Assert.Throws<ArgumentException>(() => _board.Place(new Cell(0, 0), Jelly.Empty));
        }

        [Test]
        public void Set_KeepsTheCountRight()
        {
            Cell cell = new Cell(2, 1);

            _board.Set(cell, Jelly.Solid(Red));
            _board.Set(cell, Jelly.Solid(Blue)); // replacing is not a new jelly
            Assert.AreEqual(1, _board.JellyCount);

            _board.Clear(cell);
            _board.Clear(cell); // clearing twice is not two removals
            Assert.AreEqual(0, _board.JellyCount);
        }

        [Test]
        public void FillingEveryCell_MakesItFull()
        {
            FillAll(_board);

            Assert.IsTrue(_board.IsFull);
            Assert.AreEqual(0, _board.EmptyCount);
            Assert.IsFalse(_board.CanPlace(new Cell(0, 0)));
        }

        [Test]
        public void Neighbours_StopAtTheEdges()
        {
            Assert.IsTrue(_board.TryGetNeighbour(new Cell(1, 1), Direction.Up, out Cell up));
            Assert.AreEqual(new Cell(1, 2), up);
            Assert.IsTrue(_board.TryGetNeighbour(new Cell(1, 1), Direction.Left, out Cell left));
            Assert.AreEqual(new Cell(0, 1), left);

            Assert.IsFalse(_board.TryGetNeighbour(new Cell(0, 0), Direction.Down, out _));
            Assert.IsFalse(_board.TryGetNeighbour(new Cell(0, 0), Direction.Left, out _));
            Assert.IsFalse(_board.TryGetNeighbour(new Cell(2, 3), Direction.Up, out _));
            Assert.IsFalse(_board.TryGetNeighbour(new Cell(2, 3), Direction.Right, out _));
        }

        [Test]
        public void CollectCells_SplitsEmptyFromTaken_BottomRowFirst()
        {
            _board.Place(new Cell(2, 0), Jelly.Solid(Red));
            _board.Place(new Cell(0, 3), Jelly.Solid(Blue));
            List<Cell> cells = new List<Cell> { new Cell(9, 9) };

            _board.CollectJellyCells(cells);
            CollectionAssert.AreEqual(new[] { new Cell(2, 0), new Cell(0, 3) }, cells);

            _board.CollectEmptyCells(cells);
            Assert.AreEqual(10, cells.Count);
            Assert.AreEqual(new Cell(0, 0), cells[0]);
            CollectionAssert.DoesNotContain(cells, new Cell(2, 0));
        }

        [Test]
        public void Clone_IsEqualButIndependent()
        {
            _board.Place(new Cell(1, 1), Jelly.Solid(Red));

            Board copy = _board.Clone();
            Assert.IsTrue(copy.ContentEquals(_board));
            Assert.AreEqual(_board.JellyCount, copy.JellyCount);

            copy.Place(new Cell(0, 0), Jelly.Solid(Blue));
            Assert.IsFalse(copy.ContentEquals(_board));
            Assert.IsTrue(_board.IsEmptyCell(new Cell(0, 0)));
        }

        [Test]
        public void CopyFrom_OverwritesContentAndCount()
        {
            Board other = new Board(3, 4);
            other.Place(new Cell(2, 2), Jelly.Solid(Blue));
            _board.Place(new Cell(0, 0), Jelly.Solid(Red));
            _board.Place(new Cell(1, 0), Jelly.Solid(Red));

            _board.CopyFrom(other);

            Assert.IsTrue(_board.ContentEquals(other));
            Assert.AreEqual(1, _board.JellyCount);
        }

        [Test]
        public void CopyFrom_DifferentSize_Throws()
        {
            Assert.Throws<ArgumentException>(() => _board.CopyFrom(new Board(4, 3)));
        }

        [Test]
        public void ToString_PrintsTopRowFirst()
        {
            Board small = new Board(2, 2);
            small.Place(new Cell(0, 1), Jelly.Solid(Red));

            string[] lines = small.ToString().Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            Assert.AreEqual("[1 1 / 1 1] [ ]", lines[0]);
            Assert.AreEqual("[ ] [ ]", lines[1]);
        }

        private static void FillAll(Board board)
        {
            for (int y = 0; y < board.Rows; y++)
            {
                for (int x = 0; x < board.Columns; x++)
                {
                    board.Place(new Cell(x, y), Jelly.Solid(Red));
                }
            }
        }
    }
}
