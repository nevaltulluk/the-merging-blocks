using System;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class FrozenJellyTests
    {
        private static readonly JellyColor Red = JellyColor.FromIndex(1);
        private static readonly JellyColor Blue = JellyColor.FromIndex(2);
        private static readonly JellyColor Green = JellyColor.FromIndex(3);
        private static readonly JellyColor Yellow = JellyColor.FromIndex(4);

        private MoveResolver _resolver;

        [SetUp]
        public void SetUp() => _resolver = new MoveResolver();

        // ---- Board ----

        [Test]
        public void Ice_IsCountedAndLeavesWithItsJelly()
        {
            Board board = new Board(3, 3);
            Cell cell = new Cell(0, 0);
            board.Set(cell, Jelly.Solid(Red));
            board.SetIce(cell, 2);

            Assert.IsTrue(board.IsFrozen(cell));
            Assert.IsFalse(board.IsLive(cell));
            Assert.AreEqual(1, board.FrozenCount);

            board.Clear(cell);

            Assert.AreEqual(0, board.IceAt(cell));
            Assert.AreEqual(0, board.FrozenCount);
        }

        [Test]
        public void Ice_NeedsAJellyAndALegalCount()
        {
            Board board = new Board(3, 3);
            Assert.Throws<InvalidOperationException>(() => board.SetIce(new Cell(0, 0), 1));

            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            Assert.Throws<ArgumentOutOfRangeException>(() => board.SetIce(new Cell(0, 0), Board.MaxIce + 1));
        }

        [Test]
        public void CloneAndContentEquals_IncludeIce()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.SetIce(new Cell(0, 0), 1);

            Board copy = board.Clone();
            Assert.IsTrue(board.ContentEquals(copy));
            Assert.AreEqual(1, copy.FrozenCount);

            copy.SetIce(new Cell(0, 0), 0);
            Assert.IsFalse(board.ContentEquals(copy));
        }

        [Test]
        public void DropCell_IsOnTopOfAFrozenJelly_NotInTheHoleUnderIt()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 1), Jelly.Solid(Red));
            board.SetIce(new Cell(0, 1), 1);

            Assert.IsTrue(board.TryGetDropCell(0, out Cell cell));
            Assert.AreEqual(new Cell(0, 2), cell);
        }

        // ---- Resolver ----

        [Test]
        public void FrozenJelly_DoesNotBlast()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.SetIce(new Cell(0, 0), 1);

            MoveStats stats = _resolver.Drop(board, 1, Jelly.Solid(Red));

            Assert.AreEqual(0, stats.Rounds);
            Assert.AreEqual(0, stats.Cracks);
            Assert.AreEqual(1, board.IceAt(new Cell(0, 0)));
            Assert.AreEqual(2, board.JellyCount);
        }

        [Test]
        public void BlastNextToFrozenJelly_CracksOneLayer()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.SetIce(new Cell(0, 0), 2);
            board.Set(new Cell(1, 0), Jelly.Solid(Blue));

            MoveRecord record = new MoveRecord();
            MoveStats stats = _resolver.Drop(board, 1, Jelly.Solid(Blue), record);

            Assert.AreEqual(1, stats.Cracks);
            Assert.AreEqual(1, board.IceAt(new Cell(0, 0)));
            Assert.AreEqual(1, record.RoundCount);
            CollectionAssert.AreEqual(new[] { new IceCrack(new Cell(0, 0), 1) }, record.GetRound(0).Cracks);
        }

        [Test]
        public void FrozenJelly_CracksOncePerRound_EvenWithTwoBlastingNeighbours()
        {
            // Both blues touch the frozen red: one from the side, one from above.
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.SetIce(new Cell(0, 0), 2);
            board.Set(new Cell(1, 0), Jelly.Solid(Blue));
            board.Set(new Cell(0, 1), Jelly.Solid(Blue));

            MoveStats stats = _resolver.Drop(board, 1, Jelly.Solid(Blue));

            Assert.AreEqual(1, stats.Cracks);
            Assert.AreEqual(1, board.IceAt(new Cell(0, 0)));
        }

        [Test]
        public void ThawedJelly_BlastsInTheNextRound()
        {
            // Column 0: red, frozen red. Dropping blue on blue in column 1 cracks the ice, then the two
            // reds meet.
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.Set(new Cell(0, 1), Jelly.Solid(Red));
            board.SetIce(new Cell(0, 1), 1);
            board.Set(new Cell(1, 0), Jelly.Solid(Blue));

            MoveStats stats = _resolver.Drop(board, 1, Jelly.Solid(Blue));

            Assert.AreEqual(2, stats.Rounds);
            Assert.AreEqual(1, stats.Cracks);
            Assert.IsTrue(board.IsCleared);
        }

        [Test]
        public void FrozenJelly_DoesNotFall_AndHoldsUpTheJellyAbove()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Blue));
            board.Set(new Cell(0, 1), Jelly.Solid(Green));
            board.SetIce(new Cell(0, 1), 2);
            board.Set(new Cell(0, 2), Jelly.Solid(Yellow));

            _resolver.Drop(board, 1, Jelly.Solid(Blue));

            Assert.IsFalse(board.HasJelly(new Cell(0, 0)), "The blue below blasted");
            Assert.AreEqual(Jelly.Solid(Green), board.Get(new Cell(0, 1)));
            Assert.AreEqual(1, board.IceAt(new Cell(0, 1)));
            Assert.AreEqual(Jelly.Solid(Yellow), board.Get(new Cell(0, 2)));
            BoardAssert.AtRest(board);
        }

        [Test]
        public void ThawedJelly_FallsInTheSameRound()
        {
            Board board = new Board(3, 3);
            board.Set(new Cell(0, 0), Jelly.Solid(Blue));
            board.Set(new Cell(0, 1), Jelly.Solid(Green));
            board.SetIce(new Cell(0, 1), 1);
            board.Set(new Cell(0, 2), Jelly.Solid(Yellow));

            MoveRecord record = new MoveRecord();
            _resolver.Drop(board, 1, Jelly.Solid(Blue), record);

            Assert.AreEqual(Jelly.Solid(Green), board.Get(new Cell(0, 0)));
            Assert.AreEqual(Jelly.Solid(Yellow), board.Get(new Cell(0, 1)));
            Assert.IsFalse(board.IsFrozen(new Cell(0, 0)));
            Assert.AreEqual(2, record.GetRound(0).Falls.Count);
        }

        [Test]
        public void JelliesBelowAFrozenJelly_StillFall()
        {
            // Column 0 bottom up: red, blue, yellow, frozen green. The blue blasts with the dropped
            // blue; the yellow falls onto the red, the frozen green stays at the top.
            Board board = new Board(2, 4);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            board.Set(new Cell(0, 1), Jelly.Solid(Blue));
            board.Set(new Cell(0, 2), Jelly.Solid(Yellow));
            board.Set(new Cell(0, 3), Jelly.Solid(Green));
            board.SetIce(new Cell(0, 3), 1);
            board.Set(new Cell(1, 0), Jelly.Solid(Yellow));

            _resolver.Drop(board, 1, Jelly.Solid(Blue));

            Assert.AreEqual(Jelly.Solid(Yellow), board.Get(new Cell(0, 1)));
            Assert.IsFalse(board.HasJelly(new Cell(0, 2)));
            Assert.IsTrue(board.IsFrozen(new Cell(0, 3)));
        }

        // ---- Session ----

        [Test]
        public void Session_IsLost_WhenFrozenJelliesBlockEveryColumnTop()
        {
            Board board = new Board(3, 3);
            for (int x = 0; x < 3; x++)
            {
                board.Set(new Cell(x, 2), Jelly.Solid(JellyColor.FromIndex(x + 1)));
                board.SetIce(new Cell(x, 2), 1);
            }

            Assume.That(board.IsFull, Is.False);
            GameSession session = new GameSession(board, 3, 1);

            Assert.AreEqual(GameState.Lost, session.State);
        }

        [Test]
        public void RandomPlay_OnAFrozenLevel_StaysAtRest()
        {
            LevelParams level = new LevelParams(77, 4, 5, 7, 0.5f, frozenJellies: 5, iceLayers: 2);
            GameSession session = new GameSession(LevelGenerator.Generate(level), level.Colors, level.Seed);
            SeededRandom random = new SeededRandom(5);

            for (int move = 0; move < 60 && session.State == GameState.Playing; move++)
            {
                int slot = random.Next(JellyTray.SlotCount);
                int column = random.Next(session.Board.Columns);
                if (!session.CanPlay(slot, column))
                {
                    continue;
                }

                session.Play(slot, column);
                BoardAssert.AtRest(session.Board, $"move {move}");
            }
        }

        // ---- Levels ----

        [Test]
        public void Generator_FreezesTheRequestedJellies_AndKeepsTheBoardOtherwiseTheSame()
        {
            LevelParams plain = new LevelParams(42, 4, 5, 6, 0.5f);
            LevelParams frozen = new LevelParams(42, 4, 5, 6, 0.5f, frozenJellies: 4, iceLayers: 2);

            Board plainBoard = LevelGenerator.Generate(plain);
            Board frozenBoard = LevelGenerator.Generate(frozen);

            Assert.AreEqual(4, frozenBoard.FrozenCount);
            Board thawed = frozenBoard.Clone();
            for (int y = 0; y < thawed.Rows; y++)
            {
                for (int x = 0; x < thawed.Columns; x++)
                {
                    Cell cell = new Cell(x, y);
                    if (thawed.IsFrozen(cell))
                    {
                        Assert.AreEqual(2, thawed.IceAt(cell));
                        thawed.SetIce(cell, 0);
                    }
                }
            }

            Assert.IsTrue(plainBoard.ContentEquals(thawed));
        }

        [Test]
        public void Params_RejectMoreFrozenJelliesThanJellies()
        {
            Assert.IsFalse(new LevelParams(1, 4, 5, 6, 0.1f, frozenJellies: 10).IsValid());
            Assert.IsFalse(new LevelParams(1, 4, 5, 6, 0.5f, frozenJellies: 2, iceLayers: Board.MaxIce + 1).IsValid());
            Assert.IsTrue(new LevelParams(1, 4, 5, 6, 0.5f, frozenJellies: 2, iceLayers: 2).IsValid());
        }

        [Test]
        public void LevelData_RoundTripsIce()
        {
            LevelParams level = new LevelParams(9, 4, 5, 6, 0.5f, frozenJellies: 3, iceLayers: 2);
            LevelData data = LevelData.Generate("ice", level);

            Assert.IsTrue(data.TryCreateBoard(out Board board, out string error), error);
            Assert.IsTrue(LevelGenerator.Generate(level).ContentEquals(board));
        }

        [Test]
        public void LevelData_RejectsTooMuchIce()
        {
            LevelData data = LevelData.Generate("ice", new LevelParams(9, 4, 5, 6, 0.5f));
            data.Jellies[0].Ice = Board.MaxIce + 1;

            Assert.IsFalse(data.TryCreateBoard(out _, out string error));
            StringAssert.Contains("ice", error);
        }
    }
}
