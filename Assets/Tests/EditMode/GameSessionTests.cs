using System;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class GameSessionTests
    {
        private static readonly JellyColor Red = JellyColor.FromIndex(1);

        [Test]
        public void Start_FillsTheTray()
        {
            GameSession session = new GameSession(LevelGenerator.Generate(new LevelParams(3, 4, 5, 6, 0.4f)), 4, 3);

            Assert.AreEqual(GameState.Playing, session.State);
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                Assert.IsTrue(session.Tray.HasJelly(slot));
            }
        }

        // The game scene makes the next set on a worker thread from a copy of the board; that must
        // give exactly the jellies the immediate refill would, move for move.
        [Test]
        public void DeferredRefill_MatchesTheImmediateOne()
        {
            LevelParams level = new LevelParams(11, 4, 5, 6, 0.4f);
            GameSession now = new GameSession(LevelGenerator.Generate(level), 4, 11);
            GameSession later = new GameSession(LevelGenerator.Generate(level), 4, 11, refillOnPlay: false);

            for (int move = 0; move < 12 && now.State == GameState.Playing; move++)
            {
                int slot = FirstFilledSlot(now);
                int column = now.Tray.Get(slot).BestColumn;
                for (int c = 0; !now.CanPlay(slot, column) && c < now.Board.Columns; c++)
                {
                    column = c;
                }

                Assert.IsTrue(later.CanPlay(slot, column), $"Move {move}");

                now.Play(slot, column);
                later.Play(slot, column);
                Assert.AreEqual(now.TrayRefilled, later.NeedsRefill, $"Move {move}");
                if (later.NeedsRefill)
                {
                    Assert.IsFalse(later.CanPlay(JellyTray.LeftSlot, column), "Nothing plays before the refill");
                    later.Refill(later.CreateOffer(later.Board.Clone()));
                }

                Assert.IsTrue(now.Board.ContentEquals(later.Board), $"Move {move}");
                for (int s = 0; s < JellyTray.SlotCount; s++)
                {
                    Assert.AreEqual(now.Tray.HasJelly(s), later.Tray.HasJelly(s));
                    if (now.Tray.HasJelly(s))
                    {
                        Assert.AreEqual(now.Tray.Get(s).Jelly, later.Tray.Get(s).Jelly, $"Move {move}, slot {s}");
                    }
                }
            }
        }

        private static int FirstFilledSlot(GameSession session)
        {
            for (int slot = JellyTray.SlotCount - 1; slot >= 0; slot--)
            {
                if (session.Tray.HasJelly(slot))
                {
                    return slot;
                }
            }

            return -1;
        }

        [Test]
        public void TrayRefills_AfterTheThirdMoveOnly()
        {
            Board board = new Board(5, 6);
            board.Set(new Cell(4, 0), Jelly.Solid(Red));
            GameSession session = new GameSession(board, 4, 1);

            session.Play(JellyTray.LeftSlot, 0);
            Assert.IsFalse(session.TrayRefilled);
            Assert.IsFalse(session.CanPlay(JellyTray.LeftSlot, 1), "A used slot stays empty until the refill");

            session.Play(JellyTray.RightSlot, 1);
            Assert.IsFalse(session.TrayRefilled);

            session.Play(JellyTray.MiddleSlot, 2);
            Assert.IsTrue(session.TrayRefilled);
            Assert.IsTrue(session.Tray.HasJelly(JellyTray.LeftSlot));
            Assert.AreEqual(3, session.Moves);
        }

        [Test]
        public void ClearingTheBoard_Wins()
        {
            // A lone red jelly: the middle slot (most cleared) is solid red, which clears both.
            Board board = new Board(3, 3);
            board.Set(new Cell(1, 0), Jelly.Solid(Red));
            GameSession session = new GameSession(board, 2, 5);
            SlotJelly middle = session.Tray.Get(JellyTray.MiddleSlot);
            Assert.AreEqual(2, middle.Best.ClearedJellies);

            session.Play(JellyTray.MiddleSlot, middle.BestColumn);

            Assert.IsTrue(session.Board.IsCleared);
            Assert.AreEqual(GameState.Won, session.State);
            Assert.IsFalse(session.TrayRefilled);
        }

        [Test]
        public void EmptyBoard_IsWonFromTheStart()
        {
            GameSession session = new GameSession(new Board(3, 3), 3, 1);

            Assert.AreEqual(GameState.Won, session.State);
            Assert.IsFalse(session.CanPlay(JellyTray.LeftSlot, 0));
        }

        [Test]
        public void FillingTheBoard_Loses_AndStopsPlay()
        {
            // One open cell left; whatever goes there with no match fills the board.
            Board board = LevelGenerator.Generate(new LevelParams(4, 8, 3, 3, 1f));
            Cell open = new Cell(2, 2);
            board.Clear(open);
            GameSession session = new GameSession(board, 8, 4);

            // The left slot blasts as little as possible; with 8 colors it can avoid any match.
            Assert.AreEqual(0, session.Tray.Get(JellyTray.LeftSlot).Best.Blasts);
            session.Play(JellyTray.LeftSlot, open.X);

            Assert.AreEqual(GameState.Lost, session.State);
            Assert.IsFalse(session.TrayRefilled);
            Assert.Throws<InvalidOperationException>(() => session.Play(JellyTray.MiddleSlot, 0));
        }

        [Test]
        public void Play_FillsTheRecord()
        {
            Board board = new Board(4, 4);
            board.Set(new Cell(0, 0), Jelly.Solid(Red));
            GameSession session = new GameSession(board, 4, 2);
            MoveRecord record = new MoveRecord();

            session.Play(JellyTray.MiddleSlot, 3, record);

            Assert.AreEqual(new Cell(3, 0), record.Placed);
        }
    }
}
