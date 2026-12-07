using System;
using System.Collections.Generic;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Services.Levels;
using NUnit.Framework;
using UnityEngine;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class LevelGeneratorTests
    {
        [Test]
        public void SeededRandom_SameSeed_SameSequence()
        {
            SeededRandom a = new SeededRandom(1234);
            SeededRandom b = new SeededRandom(1234);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.NextUInt(), b.NextUInt());
            }
        }

        [Test]
        public void SeededRandom_StaysInRange_AndCoversIt()
        {
            SeededRandom random = new SeededRandom(7);
            bool[] seen = new bool[6];

            for (int i = 0; i < 1000; i++)
            {
                int value = random.Next(6);
                Assert.That(value, Is.InRange(0, 5));
                seen[value] = true;

                float f = random.NextFloat();
                Assert.That(f, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            }

            CollectionAssert.DoesNotContain(seen, false);
        }

        [Test]
        public void SeededRandom_NeighbourSeeds_Differ()
        {
            Assert.AreNotEqual(new SeededRandom(1001).NextUInt(), new SeededRandom(1002).NextUInt());
        }

        [Test]
        public void Catalog_HasEveryValidJellyOnce()
        {
            // 2 colors: 2 solid + 2 orientations x 2 orders of halves = 6, and nothing with 3 or 4.
            JellyCatalog two = new JellyCatalog(2);
            Assert.AreEqual(2, two.WithColorCount(1).Count);
            Assert.AreEqual(4, two.WithColorCount(2).Count);
            Assert.AreEqual(0, two.WithColorCount(3).Count);
            Assert.AreEqual(0, two.WithColorCount(4).Count);

            // 4 colors: 4 + 2*4*3 + 4 half positions*4*3*2 + 4! = 4 + 24 + 96 + 24.
            JellyCatalog four = new JellyCatalog(4);
            Assert.AreEqual(148, four.Count);
            foreach (Jelly jelly in four.WithColorCount(3))
            {
                Assert.IsTrue(jelly.IsValid, jelly.ToString());
                Assert.AreEqual(3, jelly.ColorCount);
            }
        }

        [Test]
        public void SameParams_SameBoard()
        {
            LevelParams level = new LevelParams(99, 5, 6, 8, 0.5f);

            Assert.IsTrue(LevelGenerator.Generate(level).ContentEquals(LevelGenerator.Generate(level)));
        }

        [Test]
        public void DifferentSeed_DifferentBoard()
        {
            Board a = LevelGenerator.Generate(new LevelParams(1, 4, 5, 7, 0.5f));
            Board b = LevelGenerator.Generate(new LevelParams(2, 4, 5, 7, 0.5f));

            Assert.IsFalse(a.ContentEquals(b));
        }

        [Test]
        public void FillRate_SetsTheJellyCount()
        {
            Assert.AreEqual(0, LevelGenerator.Generate(new LevelParams(1, 3, 4, 5, 0f)).JellyCount);
            Assert.AreEqual(6, LevelGenerator.Generate(new LevelParams(1, 3, 4, 5, 0.3f)).JellyCount);
            Assert.AreEqual(20, LevelGenerator.Generate(new LevelParams(1, 3, 4, 5, 1f)).JellyCount);
        }

        [Test]
        public void InvalidParams_Throw()
        {
            Assert.Throws<ArgumentException>(() => LevelGenerator.Generate(new LevelParams(1, 1, 4, 5, 0.5f)));
            Assert.Throws<ArgumentException>(() => LevelGenerator.Generate(new LevelParams(1, 9, 4, 5, 0.5f)));
            Assert.Throws<ArgumentException>(() => LevelGenerator.Generate(new LevelParams(1, 3, 2, 5, 0.5f)));
            Assert.Throws<ArgumentNullException>(() => LevelGenerator.Generate(null));
        }

        [Test]
        public void ManyLevels_AreAllStable()
        {
            // A sweep over sizes, color counts and fill rates, including the hardest corner: two
            // colors on a full board, where only a checkerboard of solid jellies fits.
            int[] colorOptions = { 2, 3, 4, 6, 8 };
            float[] fillOptions = { 0.2f, 0.5f, 0.8f, 1f };
            int seed = 0;
            foreach (int colors in colorOptions)
            {
                foreach (float fill in fillOptions)
                {
                    for (int size = 3; size <= 8; size += 5)
                    {
                        LevelParams level = new LevelParams(seed++, colors, size, size + 2, fill);
                        AssertStable(level, LevelGenerator.Generate(level));
                    }
                }
            }
        }

        [Test]
        public void DefaultLevelList_AllGenerate()
        {
            LevelList list = ScriptableObject.CreateInstance<LevelList>();
            try
            {
                for (int number = 1; number <= list.Count; number++)
                {
                    LevelParams level = list.Get(number);
                    AssertStable(level, LevelGenerator.Generate(level));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(list);
            }
        }

        // Everything a starting board promises.
        private static void AssertStable(LevelParams level, Board board)
        {
            string where = $"{level}\n{board}";
            Assert.AreEqual(level.GridColumns, board.Columns, where);
            Assert.AreEqual(level.GridRows, board.Rows, where);
            Assert.AreEqual(LevelGenerator.JellyCountFor(level), board.JellyCount, where);

            List<Cell> cells = new List<Cell>();
            board.CollectJellyCells(cells);
            foreach (Cell cell in cells)
            {
                Jelly jelly = board.Get(cell);
                Assert.IsTrue(jelly.IsValid, $"{cell} {jelly}\n{where}");

                for (int i = 0; i < Quarters.Count; i++)
                {
                    Assert.That(jelly[(Quarter)i].Index, Is.InRange(1, level.Colors), where);
                }

                // Resting: the cell below is the floor or another jelly.
                Assert.IsTrue(cell.Y == 0 || board.HasJelly(cell.Step(Direction.Down)), $"{cell} floats\n{where}");

                // Nothing waiting to blast.
                foreach (Direction side in Directions.All)
                {
                    Cell next = cell.Step(side);
                    if (board.HasJelly(next))
                    {
                        Assert.IsFalse(jelly.MatchesAcross(side, board.Get(next)), $"{cell} matches {next}\n{where}");
                    }
                }
            }
        }
    }
}
