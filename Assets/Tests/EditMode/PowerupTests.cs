using System.Collections.Generic;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Progress;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class PowerupTests
    {
        private const string Path = "memory://userdata.json";

        private static GameSession NewSession(int seed = 5, int colors = 5)
        {
            return new GameSession(LevelGenerator.Generate(new LevelParams(seed, colors, 6, 8, 0.4f)), colors, seed);
        }

        // --- Save ---

        [Test]
        public void FreshSave_StartsWithOneOfEach()
        {
            UserDataStore store = new UserDataStore(new InMemoryFileStore(), Path);

            Assert.AreEqual(PowerupRewards.StarterCount, store.GetPowerupCount(Powerup.Hint));
            Assert.AreEqual(PowerupRewards.StarterCount, store.GetPowerupCount(Powerup.FreshTray));
        }

        [Test]
        public void OldSave_GetsTheStarterPowerupsOnce()
        {
            InMemoryFileStore files = new InMemoryFileStore();
            files.WriteText(Path, "{\"CurrentLevel\": 4}");

            UserDataStore store = new UserDataStore(files, Path);
            Assert.IsTrue(store.TrySpendPowerup(Powerup.Hint));

            UserDataStore reloaded = new UserDataStore(files, Path);
            Assert.AreEqual(0, reloaded.GetPowerupCount(Powerup.Hint), "Spent, and not handed out again");
            Assert.AreEqual(1, reloaded.GetPowerupCount(Powerup.FreshTray));
        }

        [Test]
        public void Spend_StopsAtZero()
        {
            UserDataStore store = new UserDataStore(new InMemoryFileStore(), Path);

            Assert.IsTrue(store.TrySpendPowerup(Powerup.FreshTray));
            Assert.IsFalse(store.TrySpendPowerup(Powerup.FreshTray));
            Assert.AreEqual(0, store.GetPowerupCount(Powerup.FreshTray));
        }

        [Test]
        public void Add_StopsAtTheCap_AndIsPersisted()
        {
            InMemoryFileStore files = new InMemoryFileStore();
            UserDataStore store = new UserDataStore(files, Path);
            int changes = 0;
            store.PowerupsChanged += () => changes++;

            Assert.AreEqual(PowerupRewards.MaxCount - 1, store.AddPowerup(Powerup.Hint, 100));
            Assert.AreEqual(0, store.AddPowerup(Powerup.Hint));
            Assert.AreEqual(1, changes, "A capped add changes nothing");
            Assert.AreEqual(PowerupRewards.MaxCount, new UserDataStore(files, Path).GetPowerupCount(Powerup.Hint));
        }

        // --- Rewards ---

        [Test]
        public void Rewards_AlternateWithBothOnEveryFifthLevel()
        {
            CollectionAssert.AreEqual(new[] { Powerup.Hint }, PowerupRewards.ForLevel(1));
            CollectionAssert.AreEqual(new[] { Powerup.FreshTray }, PowerupRewards.ForLevel(2));
            CollectionAssert.AreEqual(new[] { Powerup.Hint }, PowerupRewards.ForLevel(3));
            CollectionAssert.AreEqual(new[] { Powerup.Hint, Powerup.FreshTray }, PowerupRewards.ForLevel(5));
            CollectionAssert.AreEqual(new[] { Powerup.Hint, Powerup.FreshTray }, PowerupRewards.ForLevel(10));
        }

        // --- Fresh Tray ---

        [Test]
        public void FreshTray_ChangesEveryJelly_AndKeepsEmptySlotsEmpty()
        {
            GameSession session = NewSession();
            int played = JellyTray.MiddleSlot;
            session.Play(played, session.Tray.Get(played).BestColumn);
            Assume.That(session.State, Is.EqualTo(GameState.Playing));

            Dictionary<int, Jelly> before = new Dictionary<int, Jelly>();
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                if (session.Tray.HasJelly(slot))
                {
                    before[slot] = session.Tray.Get(slot).Jelly;
                }
            }

            Board board = session.Board.Clone();
            session.ReplaceTray();

            Assert.IsFalse(session.Tray.HasJelly(played), "The played slot stays empty");
            foreach (KeyValuePair<int, Jelly> pair in before)
            {
                Assert.IsTrue(session.Tray.HasJelly(pair.Key));
                Assert.AreNotEqual(pair.Value, session.Tray.Get(pair.Key).Jelly, $"Slot {pair.Key}");
            }

            Assert.IsTrue(board.ContentEquals(session.Board), "The board is untouched");
            Assert.AreEqual(1, session.Moves, "Not a move");
        }

        [Test]
        public void FreshTray_KeepsTheSlotRules()
        {
            GameSession session = NewSession();
            session.ReplaceTray();

            Assert.AreEqual(SlotJellyGenerator.LeftColorCount, session.Tray.Get(JellyTray.LeftSlot).Jelly.ColorCount);
            Assert.AreEqual(SlotJellyGenerator.RightColorCount, session.Tray.Get(JellyTray.RightSlot).Jelly.ColorCount);
        }

        [Test]
        public void FreshTray_IsRefusedOnceTheLevelIsOver()
        {
            Board board = new Board(2, 2);
            GameSession session = new GameSession(board, 3, 1);
            Assume.That(session.State, Is.EqualTo(GameState.Won));

            Assert.IsFalse(session.CanChangeTray);
            Assert.Throws<System.InvalidOperationException>(session.ReplaceTray);
        }

        // --- Hint ---

        [Test]
        public void Hint_IsTheMoveThatBlastsTheMost()
        {
            int hints = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                GameSession session = NewSession(seed);
                if (!session.TryFindHint(out int slot, out int column))
                {
                    continue;
                }

                hints++;

                int hinted = Blasts(session.Board, column, session.Tray.Get(slot).Jelly);
                Assert.Greater(hinted, 0, $"Seed {seed}");
                for (int other = 0; other < JellyTray.SlotCount; other++)
                {
                    for (int c = 0; c < session.Board.Columns; c++)
                    {
                        if (session.Board.CanDrop(c))
                        {
                            Assert.LessOrEqual(Blasts(session.Board, c, session.Tray.Get(other).Jelly), hinted,
                                $"Seed {seed}: slot {other} column {c} beats the hint");
                        }
                    }
                }
            }

            Assert.Greater(hints, 0, "Some starting tray can blast");
        }

        [Test]
        public void Hint_IsRefusedOnceTheLevelIsOver()
        {
            GameSession session = new GameSession(new Board(2, 2), 3, 1);
            Assume.That(session.State, Is.EqualTo(GameState.Won));

            Assert.IsFalse(session.TryFindHint(out int slot, out int column));
            Assert.AreEqual(-1, slot);
            Assert.AreEqual(-1, column);
        }

        private static int Blasts(Board board, int column, Jelly jelly)
        {
            Board copy = board.Clone();
            return new MoveResolver().Drop(copy, column, jelly).Blasts;
        }
    }
}
