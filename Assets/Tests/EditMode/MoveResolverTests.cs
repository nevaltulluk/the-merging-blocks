using System;
using System.Collections.Generic;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class MoveResolverTests
    {
        private static readonly JellyColor Red = JellyColor.FromIndex(1);
        private static readonly JellyColor Blue = JellyColor.FromIndex(2);
        private static readonly JellyColor Green = JellyColor.FromIndex(3);
        private static readonly JellyColor Yellow = JellyColor.FromIndex(4);

        private MoveResolver _resolver;

        [SetUp]
        public void SetUp() => _resolver = new MoveResolver();

        // ---- Drop ----

        [Test]
        public void Drop_LandsOnTheLowestFreeCell()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(1, 0), Jelly.Solid(Red));

            Assert.IsTrue(board.TryGetDropCell(1, out Cell cell));
            Assert.AreEqual(new Cell(1, 1), cell);

            MoveRecord record = new MoveRecord();
            _resolver.Drop(board, 1, Jelly.Solid(Blue), record);

            Assert.AreEqual(new Cell(1, 1), record.Placed);
            Assert.AreEqual(Jelly.Solid(Blue), board.Get(new Cell(1, 1)));
        }

        [Test]
        public void Drop_IntoFullOrMissingColumn_Throws()
        {
            Board board = new Board(3, 1);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));

            Assert.IsFalse(board.CanDrop(0));
            Assert.IsFalse(board.CanDrop(3));
            Assert.Throws<InvalidOperationException>(() => _resolver.Drop(board, 0, Jelly.Solid(Blue)));
            Assert.Throws<InvalidOperationException>(() => _resolver.Drop(board, -1, Jelly.Solid(Blue)));
            Assert.Throws<ArgumentException>(() => _resolver.Drop(board, 1, new Jelly(Red, Red, Red, Blue)));
        }

        [Test]
        public void Drop_WithNoMatch_ChangesNothingElse()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));

            MoveStats stats = _resolver.Drop(board, 1, Jelly.Solid(Blue));

            Assert.AreEqual(0, stats.Blasts);
            Assert.AreEqual(0, stats.Rounds);
            Assert.AreEqual(2, board.JellyCount);
        }

        // ---- Blast and expand ----

        [Test]
        public void Blast_RemovesTheMatchingPieceOnBothSides_AndTheRestExpands()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.SplitVertical(Blue, Red));

            MoveRecord record = new MoveRecord();
            MoveStats stats = _resolver.Drop(board, 1, Jelly.SplitVertical(Red, Green), record);

            Assert.AreEqual(2, stats.Blasts);
            Assert.AreEqual(0, stats.ClearedJellies);
            Assert.AreEqual(1, stats.Rounds);
            Assert.AreEqual(Jelly.Solid(Blue), board.Get(new Cell(0, 0)));
            Assert.AreEqual(Jelly.Solid(Green), board.Get(new Cell(1, 0)));

            ResolveRound round = record.GetRound(0);
            Assert.AreEqual(2, round.Blasts.Count);
            Assert.AreEqual(2, round.Expands.Count);
            Assert.AreEqual(0, round.Falls.Count);
        }

        [Test]
        public void Blast_TakesTheWholePiece_NotJustTheTouchingQuarter()
        {
            Board board = new Board(3, 3);
            // Red covers the whole bottom row of this jelly, but only its bottom-right touches the drop.
            board.Set(new Cell(0, 0), Jelly.SplitHorizontal(Blue, Red));

            _resolver.Drop(board, 1, new Jelly(Yellow, Green, Red, Green));

            Assert.AreEqual(Jelly.Solid(Blue), board.Get(new Cell(0, 0)));
        }

        [Test]
        public void SameColorTwice_Clears_BothJellies()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));

            MoveStats stats = _resolver.Drop(board, 1, Jelly.Solid(Red));

            Assert.AreEqual(2, stats.ClearedJellies);
            Assert.IsTrue(board.IsCleared);
        }

        [Test]
        public void OneJelly_CanBlastWithSeveralNeighboursAtOnce()
        {
            // The drop lands on (1, 1), between a jelly with a red right edge and one with a green
            // left edge. The bottom row only holds things up and matches nothing.
            Board board = new Board(3, 2);
            board.Set(new Cell(0, 0), Jelly.SplitVertical(Red, Blue));
            board.Set(new Cell(1, 0), Jelly.Solid(Yellow));
            board.Set(new Cell(2, 0), Jelly.SplitVertical(Blue, Red));
            board.Set(new Cell(0, 1), Jelly.SplitVertical(Yellow, Red));
            board.Set(new Cell(2, 1), Jelly.SplitVertical(Green, Yellow));
            BoardAssert.AtRest(board);

            MoveStats stats = _resolver.Drop(board, 1, Jelly.SplitVertical(Red, Green));

            // Red with the left neighbour and green with the right one, all in the same round.
            Assert.AreEqual(1, stats.Rounds);
            Assert.AreEqual(4, stats.Blasts);
            Assert.AreEqual(1, stats.ClearedJellies);
            Assert.AreEqual(Jelly.Solid(Yellow), board.Get(new Cell(0, 1)));
            Assert.AreEqual(Jelly.Solid(Yellow), board.Get(new Cell(2, 1)));
            BoardAssert.AtRest(board);
        }

        // ---- Gravity and chains ----

        [Test]
        public void Gravity_JelliesAboveAClearedOneFall()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.Set(new Cell(0, 1), Jelly.Solid(Blue));
            board.Set(new Cell(0, 2), Jelly.Solid(Green));

            MoveRecord record = new MoveRecord();
            _resolver.Drop(board, 1, new Jelly(Red, Yellow, Red, Yellow), record);

            Assert.AreEqual(Jelly.Solid(Blue), board.Get(new Cell(0, 0)));
            Assert.AreEqual(Jelly.Solid(Green), board.Get(new Cell(0, 1)));
            Assert.IsTrue(board.IsEmptyCell(new Cell(0, 2)));

            ResolveRound round = record.GetRound(0);
            Assert.AreEqual(2, round.Falls.Count);
            Assert.AreEqual(new Cell(0, 1), round.Falls[0].From);
            Assert.AreEqual(new Cell(0, 0), round.Falls[0].To);
        }

        [Test]
        public void Chain_AFallingJellyStartsTheNextBlast()
        {
            // Red blasts and clears (0,0); blue falls from (0,1) onto the floor, right beside the
            // dropped jelly, which is solid blue after its red blasted. That is round two.
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.Set(new Cell(0, 1), Jelly.Solid(Blue));

            MoveRecord record = new MoveRecord();
            MoveStats stats = _resolver.Drop(board, 1, Jelly.SplitVertical(Red, Blue), record);

            Assert.AreEqual(2, stats.Rounds);
            Assert.AreEqual(4, stats.Blasts);
            Assert.AreEqual(3, stats.ClearedJellies);
            Assert.IsTrue(board.IsCleared);
            Assert.AreEqual(2, record.RoundCount);
            Assert.AreEqual(1, record.GetRound(0).Falls.Count);
        }

        [Test]
        public void Chain_AnExpandingJellyStartsTheNextBlast()
        {
            // (1,0) loses its red and turns solid yellow, which now touches the yellow bottom-left of
            // the jelly above it.
            Board board = new Board(3, 3);
            board.Set(new Cell(1, 0), Jelly.SplitVertical(Red, Yellow));
            board.Set(new Cell(1, 1), Jelly.SplitVertical(Yellow, Blue));
            BoardAssert.AtRest(board);

            MoveStats stats = _resolver.Drop(board, 0, Jelly.SplitVertical(Green, Red));

            Assert.AreEqual(2, stats.Rounds);
            Assert.AreEqual(4, stats.Blasts);
            Assert.AreEqual(1, stats.ClearedJellies);
            Assert.AreEqual(Jelly.Solid(Green), board.Get(new Cell(0, 0)));
            Assert.AreEqual(Jelly.Solid(Blue), board.Get(new Cell(1, 0)));
            Assert.IsTrue(board.IsEmptyCell(new Cell(1, 1)));
        }

        [Test]
        public void RandomPlay_AlwaysEndsAtRest_AndIsDeterministic()
        {
            // Plays generated levels to the end with random jellies in random columns, checking the
            // board after every move, then replays one and expects the same result.
            for (int seed = 0; seed < 40; seed++)
            {
                LevelParams level = new LevelParams(seed, 2 + seed % 5, 4 + seed % 4, 5 + seed % 4, 0.5f);
                Board first = Play(level, seed, out int moves, out int chains);
                Board again = Play(level, seed, out _, out _);

                Assert.IsTrue(first.ContentEquals(again), $"Replay of {level} differs");
                Assert.Greater(moves, 0);
                Assert.GreaterOrEqual(chains, 0);
            }
        }

        private Board Play(LevelParams level, int seed, out int moves, out int longestChain)
        {
            Board board = LevelGenerator.Generate(level);
            JellyCatalog catalog = new JellyCatalog(level.Colors);
            SeededRandom random = new SeededRandom(seed);
            MoveRecord record = new MoveRecord();
            moves = 0;
            longestChain = 0;

            while (!board.IsFull && !board.IsCleared && moves < 300)
            {
                int column;
                do
                {
                    column = random.Next(board.Columns);
                }
                while (!board.CanDrop(column));

                int count = 1 + random.Next(Math.Min(4, level.Colors));
                IReadOnlyList<Jelly> options = catalog.WithColorCount(count);
                Jelly jelly = options[random.Next(options.Count)];

                int before = board.JellyCount;
                MoveStats stats = _resolver.Drop(board, column, jelly, record);
                moves++;
                longestChain = Math.Max(longestChain, stats.Rounds);

                Assert.AreEqual(before + 1 - stats.ClearedJellies, board.JellyCount, "Jelly count drifted");
                Assert.AreEqual(stats.Rounds, record.RoundCount);
                BoardAssert.AtRest(board, level.ToString());
            }

            return board;
        }
    }

    public sealed class JellyExpanderTests
    {
        private static readonly JellyColor A = JellyColor.FromIndex(1);
        private static readonly JellyColor B = JellyColor.FromIndex(2);
        private static readonly JellyColor C = JellyColor.FromIndex(3);
        private static readonly JellyColor D = JellyColor.FromIndex(4);
        private static readonly JellyColor None = JellyColor.None;

        [Test]
        public void CompleteAndEmpty_AreLeftAlone()
        {
            Assert.AreEqual(new Jelly(A, B, C, D), JellyExpander.Expand(new Jelly(A, B, C, D)));
            Assert.AreEqual(Jelly.Empty, JellyExpander.Expand(Jelly.Empty));
        }

        [Test]
        public void OneColorLeft_FillsEverything()
        {
            Assert.AreEqual(Jelly.Solid(A), JellyExpander.Expand(new Jelly(A, None, None, None)));
            Assert.AreEqual(Jelly.Solid(B), JellyExpander.Expand(new Jelly(None, None, B, B)));
        }

        [Test]
        public void SingleHole_IsFilledFromAbove_NotFromTheSide()
        {
            Assert.AreEqual(new Jelly(A, B, C, B), JellyExpander.Expand(new Jelly(A, B, C, None)));
        }

        [Test]
        public void SingleHole_IsFilledFromBelow_WhenItIsOnTop()
        {
            Assert.AreEqual(new Jelly(C, B, C, D), JellyExpander.Expand(new Jelly(None, B, C, D)));
        }

        [Test]
        public void TopRowGone_BottomPiecesGrowUp()
        {
            Assert.AreEqual(Jelly.SplitVertical(C, D), JellyExpander.Expand(new Jelly(None, None, C, D)));
        }

        [Test]
        public void DiagonalLeft_GrowIntoColumns()
        {
            Assert.AreEqual(Jelly.SplitVertical(A, D), JellyExpander.Expand(new Jelly(A, None, None, D)));
        }

        [Test]
        public void HalfAndQuarterGone_QuarterGrowsUpIntoColumn()
        {
            // Top half A blasted, B (bottom-left) and C (bottom-right) remain.
            Assert.AreEqual(Jelly.SplitVertical(B, C), JellyExpander.Expand(new Jelly(None, None, B, C)));

            // Left column A blasted, B top-right and C bottom-right remain: no vertical move fits,
            // so they grow sideways.
            Assert.AreEqual(Jelly.SplitHorizontal(B, C), JellyExpander.Expand(new Jelly(None, B, None, C)));
        }

        [Test]
        public void EveryHoledJelly_ExpandsToAValidOne()
        {
            JellyCatalog catalog = new JellyCatalog(4);
            for (int count = 1; count <= 4; count++)
            {
                foreach (Jelly jelly in catalog.WithColorCount(count))
                {
                    // Blast every non-empty subset of quarters.
                    for (int bits = 1; bits < 15; bits++)
                    {
                        Jelly holed = jelly;
                        for (int q = 0; q < 4; q++)
                        {
                            if ((bits & (1 << q)) != 0)
                            {
                                holed = holed.With((Quarter)q, None);
                            }
                        }

                        Jelly result = JellyExpander.Expand(holed);
                        Assert.IsTrue(result.IsValid, $"{holed} -> {result}");
                        for (int q = 0; q < 4; q++)
                        {
                            JellyColor kept = holed[(Quarter)q];
                            Assert.IsTrue(kept.IsNone || kept == result[(Quarter)q], $"{holed} -> {result} moved a kept quarter");
                        }
                    }
                }
            }
        }
    }
}
