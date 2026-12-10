using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class HiddenJellyTests
    {
        private static readonly LevelParams Level = new LevelParams(31, 4, 5, 7, 0.4f);

        private static GameSession Start(float hiddenRate)
        {
            return new GameSession(LevelGenerator.Generate(Level), Level.Colors, Level.Seed, hiddenRate: hiddenRate);
        }

        [Test]
        public void NoHiddenRate_HidesNothing()
        {
            GameSession session = Start(0f);

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                Assert.IsFalse(session.Tray.Get(slot).Hidden);
            }
        }

        [Test]
        public void FullHiddenRate_HidesEverySlot()
        {
            GameSession session = Start(1f);

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                Assert.IsTrue(session.Tray.Get(slot).Hidden);
            }
        }

        // Hiding is rolled after the jellies are picked, so the first set is the same jellies.
        [Test]
        public void Hiding_DoesNotChangeWhichJelliesAreOffered()
        {
            GameSession plain = Start(0f);
            GameSession hidden = Start(1f);

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                Assert.AreEqual(plain.Tray.Get(slot).Jelly, hidden.Tray.Get(slot).Jelly);
            }
        }

        [Test]
        public void HiddenJelly_LandsAsItsRealColors()
        {
            GameSession session = Start(1f);
            Jelly jelly = session.Tray.Get(0).Jelly;
            int column = 0;
            while (!session.CanPlay(0, column))
            {
                column++;
            }

            MoveRecord record = new MoveRecord();
            session.Play(0, column, record);

            Assert.AreEqual(jelly, record.Jelly);
        }

        [Test]
        public void SameSeed_HidesTheSameSlots()
        {
            GameSession first = Start(0.5f);
            GameSession second = Start(0.5f);

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                Assert.AreEqual(first.Tray.Get(slot).Hidden, second.Tray.Get(slot).Hidden);
            }
        }

        [Test]
        public void FreshTray_RollsHiddenToo()
        {
            GameSession session = Start(1f);
            session.ReplaceTray();

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                Assert.IsTrue(session.Tray.Get(slot).Hidden);
            }
        }

        [Test]
        public void Params_RejectARateOutsideZeroToOne()
        {
            Assert.IsFalse(new LevelParams(1, 4, 5, 6, 0.4f, hiddenRate: 1.5f).IsValid());
            Assert.IsFalse(new LevelParams(1, 4, 5, 6, 0.4f, hiddenRate: -0.1f).IsValid());
            Assert.IsTrue(new LevelParams(1, 4, 5, 6, 0.4f, hiddenRate: 0.3f).IsValid());
        }
    }
}
