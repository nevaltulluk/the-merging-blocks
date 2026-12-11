using System.Collections.Generic;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Signals;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class ProgressionServiceTests
    {
        private const string Path = "memory://userdata.json";

        private SignalBus _signals;
        private UserDataStore _store;
        private ProgressionService _service;
        private List<LevelRewarded> _rewarded;

        [SetUp]
        public void SetUp()
        {
            _signals = new SignalBus();
            _store = new UserDataStore(new InMemoryFileStore(), Path);
            _service = new ProgressionService(_signals, _store);
            _rewarded = new List<LevelRewarded>();
            _signals.Subscribe<LevelRewarded>(_rewarded.Add);
        }

        [TearDown]
        public void TearDown() => _service.Dispose();

        [Test]
        public void WinningTheCurrentLevel_AdvancesAndGrantsItsPowerups()
        {
            _store.SetCurrentLevel(1);
            int hints = _store.GetPowerupCount(Powerup.Hint);

            _signals.Fire(new LevelCompleted(1, false, true, 7));

            Assert.AreEqual(2, _store.CurrentLevel);
            Assert.AreEqual(hints + 1, _store.GetPowerupCount(Powerup.Hint));
            Assert.AreEqual(1, _rewarded.Count);
            Assert.AreEqual(1, _rewarded[0].Level);
            Assert.AreEqual(1, _rewarded[0].Rewards.Count);
            Assert.AreEqual(Powerup.Hint, _rewarded[0].Rewards[0].Powerup);
            Assert.AreEqual(1, _rewarded[0].Rewards[0].Count);
        }

        [Test]
        public void MilestoneLevel_GrantsOneOfEach()
        {
            _store.SetCurrentLevel(PowerupRewards.MilestoneEvery);

            _signals.Fire(new LevelCompleted(PowerupRewards.MilestoneEvery, false, true, 3));

            Assert.AreEqual(2, _rewarded[0].Rewards.Count);
        }

        [Test]
        public void RewardsAtTheCap_AreLeftOutOfTheSignal()
        {
            _store.SetCurrentLevel(1);
            _store.AddPowerup(Powerup.Hint, PowerupRewards.MaxCount);

            _signals.Fire(new LevelCompleted(1, false, true, 7));

            Assert.AreEqual(2, _store.CurrentLevel, "Progress still moves on.");
            Assert.AreEqual(1, _rewarded.Count);
            Assert.AreEqual(0, _rewarded[0].Rewards.Count);
        }

        [Test]
        public void Losing_ChangesNothing()
        {
            _store.SetCurrentLevel(3);
            int hints = _store.GetPowerupCount(Powerup.Hint);

            _signals.Fire(new LevelCompleted(3, false, false, 20));

            Assert.AreEqual(3, _store.CurrentLevel);
            Assert.AreEqual(hints, _store.GetPowerupCount(Powerup.Hint));
            Assert.IsEmpty(_rewarded);
        }

        [Test]
        public void ReplayingAnEarlierLevel_ChangesNothing()
        {
            _store.SetCurrentLevel(4);

            _signals.Fire(new LevelCompleted(2, false, true, 5));

            Assert.AreEqual(4, _store.CurrentLevel);
            Assert.IsEmpty(_rewarded);
        }

        [Test]
        public void WinningASavedLevelFile_ChangesNothing()
        {
            _store.SetCurrentLevel(1);

            // A saved level reports the player's current level number, but is not on the level path.
            _signals.Fire(new LevelCompleted(1, true, true, 5));

            Assert.AreEqual(1, _store.CurrentLevel);
            Assert.IsEmpty(_rewarded);
        }

        [Test]
        public void AfterDispose_LevelsNoLongerCount()
        {
            _store.SetCurrentLevel(1);
            _service.Dispose();

            _signals.Fire(new LevelCompleted(1, false, true, 5));

            Assert.AreEqual(1, _store.CurrentLevel);
        }
    }
}
