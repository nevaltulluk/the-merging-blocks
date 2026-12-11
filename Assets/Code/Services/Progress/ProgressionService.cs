using System;
using System.Collections.Generic;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Signals;

namespace MergingBlocks.Services.Progress
{
    // The rules for what finishing a level does to the save: winning the level the player is on moves
    // them to the next one and earns its powerups. Replaying an earlier level, playing a saved level
    // file, or losing changes nothing. Listens for LevelCompleted and answers with LevelRewarded.
    //
    // Subscribes for its whole life (it lives in the root scope), so it is built eagerly there.
    public sealed class ProgressionService : IDisposable
    {
        private readonly SignalBus _signals;
        private readonly IUserDataStore _progress;

        public ProgressionService(SignalBus signals, IUserDataStore progress)
        {
            _signals = signals;
            _progress = progress;
            _signals.Subscribe<LevelCompleted>(OnLevelCompleted);
        }

        public void Dispose() => _signals.Unsubscribe<LevelCompleted>(OnLevelCompleted);

        private void OnLevelCompleted(LevelCompleted level)
        {
            if (!level.Won || level.IsSavedLevel || level.Level != _progress.CurrentLevel)
            {
                return;
            }

            _progress.AdvanceLevel();

            List<PowerupReward> granted = new List<PowerupReward>();
            foreach (Powerup powerup in PowerupRewards.ForLevel(level.Level))
            {
                int added = _progress.AddPowerup(powerup);
                if (added > 0)
                {
                    granted.Add(new PowerupReward(powerup, added));
                }
            }

            _signals.Fire(new LevelRewarded(level.Level, granted));
        }
    }
}
