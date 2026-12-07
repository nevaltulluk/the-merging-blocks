using System;
using System.Collections.Generic;
using System.Diagnostics;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using NUnit.Framework;
using Debug = UnityEngine.Debug;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class SlotJellyGeneratorTests
    {
        private static readonly JellyColor Red = JellyColor.FromIndex(1);

        [Test]
        public void Slots_HaveTheRightColorCounts()
        {
            Board board = LevelGenerator.Generate(new LevelParams(5, 5, 5, 7, 0.4f));
            SlotOffer offer = new SlotJellyGenerator(5).Generate(board, new SeededRandom(1));

            Assert.AreEqual(4, offer.Left.Jelly.ColorCount);
            Assert.AreEqual(2, offer.Right.Jelly.ColorCount);
            Assert.IsTrue(offer.Left.Jelly.IsValid);
            Assert.IsTrue(offer.Middle.Jelly.IsValid);
            Assert.IsTrue(offer.Right.Jelly.IsValid);
        }

        [Test]
        public void ThreeColorLevel_LeftUsesThreeColors()
        {
            SlotJellyGenerator generator = new SlotJellyGenerator(3);
            Board board = LevelGenerator.Generate(new LevelParams(5, 3, 4, 5, 0.4f));

            Assert.AreEqual(3, generator.LeftColors);
            Assert.AreEqual(3, generator.Generate(board, new SeededRandom(1)).Left.Jelly.ColorCount);
        }

        [Test]
        public void EachSlot_IsTheBestPossible_ComparedWithBruteForce()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                int colors = 3 + seed % 4;
                LevelParams level = new LevelParams(seed, colors, 4 + seed % 3, 5 + seed % 3, 0.6f);
                Board board = PlayedBoard(level, seed);
                SlotJellyGenerator generator = new SlotJellyGenerator(colors);
                SlotOffer offer = generator.Generate(board, new SeededRandom(seed));

                Brute brute = new Brute(board, colors, generator.LeftColors);
                string where = $"{level}\n{board}";

                Assert.AreEqual(brute.LowestBestBlastsForLeft, offer.Left.Best.Blasts, "left " + where);
                Assert.AreEqual(brute.BestBlasts(offer.Left.Jelly), offer.Left.Best.Blasts, "left stats " + where);

                Assert.AreEqual(brute.HighestClearedForAny, offer.Middle.Best.ClearedJellies, "middle " + where);
                Assert.AreEqual(brute.BestCleared(offer.Middle.Jelly), offer.Middle.Best.ClearedJellies, "middle stats " + where);

                Assert.AreEqual(brute.HighestBestBlastsForTwoColors, offer.Right.Best.Blasts, "right " + where);
                Assert.AreEqual(brute.BestBlasts(offer.Right.Jelly), offer.Right.Best.Blasts, "right stats " + where);
            }
        }

        [Test]
        public void SameSeed_SameOffer()
        {
            Board board = LevelGenerator.Generate(new LevelParams(9, 5, 6, 8, 0.5f));
            SlotJellyGenerator generator = new SlotJellyGenerator(5);

            SlotOffer a = generator.Generate(board, new SeededRandom(42));
            SlotOffer b = generator.Generate(board, new SeededRandom(42));

            Assert.AreEqual(a.Left.Jelly, b.Left.Jelly);
            Assert.AreEqual(a.Middle.Jelly, b.Middle.Jelly);
            Assert.AreEqual(a.Right.Jelly, b.Right.Jelly);
        }

        [Test]
        public void Generate_DoesNotChangeTheBoard()
        {
            Board board = LevelGenerator.Generate(new LevelParams(9, 5, 6, 8, 0.5f));
            Board before = board.Clone();

            new SlotJellyGenerator(5).Generate(board, new SeededRandom(1));

            Assert.IsTrue(board.ContentEquals(before));
        }

        [Test]
        public void RightSlot_FindsTheOnlyBlast()
        {
            // One red jelly on an empty board: the right slot must offer a jelly with red on the edge
            // that touches it. With 5 colors there are 4-color jellies without red, so the left slot
            // can avoid blasting at all. (With exactly 4 colors it cannot: every 4-color jelly has
            // red, and each of its quarters touches the red jelly in one of the three columns.)
            Board board = new Board(3, 3);
            board.Set(new Cell(1, 0), Jelly.Solid(Red));

            SlotOffer offer = new SlotJellyGenerator(5).Generate(board, new SeededRandom(3));

            Assert.Greater(offer.Right.Best.Blasts, 0);
            Assert.IsTrue(offer.Right.Jelly.Contains(Red));
            Assert.AreEqual(0, offer.Left.Best.Blasts);
            Assert.IsFalse(offer.Left.Jelly.Contains(Red));
        }

        [Test]
        public void FullBoard_StillMakesAnOffer()
        {
            Board board = LevelGenerator.Generate(new LevelParams(2, 4, 4, 4, 1f));
            SlotOffer offer = new SlotJellyGenerator(4).Generate(board, new SeededRandom(1));

            Assert.AreEqual(-1, offer.Middle.BestColumn);
            Assert.IsTrue(offer.Middle.Jelly.IsValid);
        }

        [Test]
        public void Tray_RefillsOnlyWhenEmpty()
        {
            Board board = LevelGenerator.Generate(new LevelParams(9, 5, 6, 8, 0.5f));
            JellyTray tray = new JellyTray(new SlotJellyGenerator(5), new SeededRandom(1));

            Assert.IsTrue(tray.IsEmpty);
            tray.Refill(board);
            Assert.AreEqual(4, tray.Get(JellyTray.LeftSlot).Jelly.ColorCount);

            tray.Take(JellyTray.MiddleSlot);
            Assert.IsFalse(tray.HasJelly(JellyTray.MiddleSlot));
            Assert.Throws<InvalidOperationException>(() => tray.Take(JellyTray.MiddleSlot));
            Assert.Throws<InvalidOperationException>(() => tray.Refill(board));

            tray.Take(JellyTray.LeftSlot);
            tray.Take(JellyTray.RightSlot);
            Assert.IsTrue(tray.IsEmpty);
            tray.Refill(board);
            Assert.IsTrue(tray.HasJelly(JellyTray.RightSlot));
        }

        [Test]
        public void Timing_LargestBoardWithMostColors()
        {
            Board board = PlayedBoard(new LevelParams(77, 8, 10, 12, 0.6f), 77);
            SlotJellyGenerator generator = new SlotJellyGenerator(8);
            generator.Generate(board, new SeededRandom(1)); // warm-up: JIT and buffers

            Stopwatch timer = Stopwatch.StartNew();
            const int runs = 5;
            for (int i = 0; i < runs; i++)
            {
                generator.Generate(board, new SeededRandom(i));
            }

            double ms = timer.Elapsed.TotalMilliseconds / runs;
            Debug.Log($"[SlotJellyGenerator] 10x12, 8 colors: {ms:0.0} ms per offer");
            Assert.Less(ms, 250.0, "Generating an offer should not stall a frame for long");
        }

        // A generated board after a few random moves, so it is not just the tidy starting layout.
        private static Board PlayedBoard(LevelParams level, int seed)
        {
            Board board = LevelGenerator.Generate(level);
            JellyCatalog catalog = new JellyCatalog(level.Colors);
            IReadOnlyList<Jelly> twoColor = catalog.WithColorCount(2);
            SeededRandom random = new SeededRandom(seed);
            MoveResolver resolver = new MoveResolver();

            for (int move = 0; move < 6 && !board.IsFull; move++)
            {
                int column;
                do
                {
                    column = random.Next(board.Columns);
                }
                while (!board.CanDrop(column));

                resolver.Drop(board, column, twoColor[random.Next(twoColor.Count)]);
            }

            return board;
        }

        // Tries every jelly in every open column the plain way: always simulate, no shortcuts.
        private sealed class Brute
        {
            private readonly Board _board;
            private readonly MoveResolver _resolver = new MoveResolver();

            public Brute(Board board, int colors, int leftColors)
            {
                _board = board;
                JellyCatalog catalog = new JellyCatalog(colors);

                LowestBestBlastsForLeft = int.MaxValue;
                foreach (Jelly jelly in catalog.WithColorCount(leftColors))
                {
                    LowestBestBlastsForLeft = Math.Min(LowestBestBlastsForLeft, BestBlasts(jelly));
                }

                foreach (Jelly jelly in catalog.WithColorCount(2))
                {
                    HighestBestBlastsForTwoColors = Math.Max(HighestBestBlastsForTwoColors, BestBlasts(jelly));
                }

                for (int count = 1; count <= 4; count++)
                {
                    foreach (Jelly jelly in catalog.WithColorCount(count))
                    {
                        HighestClearedForAny = Math.Max(HighestClearedForAny, BestCleared(jelly));
                    }
                }
            }

            public int LowestBestBlastsForLeft { get; }
            public int HighestBestBlastsForTwoColors { get; }
            public int HighestClearedForAny { get; }

            public int BestBlasts(Jelly jelly)
            {
                int best = 0;
                for (int column = 0; column < _board.Columns; column++)
                {
                    if (_board.CanDrop(column))
                    {
                        best = Math.Max(best, _resolver.Drop(_board.Clone(), column, jelly).Blasts);
                    }
                }

                return best;
            }

            public int BestCleared(Jelly jelly)
            {
                int best = 0;
                for (int column = 0; column < _board.Columns; column++)
                {
                    if (_board.CanDrop(column))
                    {
                        best = Math.Max(best, _resolver.Drop(_board.Clone(), column, jelly).ClearedJellies);
                    }
                }

                return best;
            }
        }
    }
}
