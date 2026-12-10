using System;
using MergingBlocks.Services.Powerups;

namespace MergingBlocks.Services.Progress
{
    public interface IUserDataStore
    {
        // Raised after the sound or haptics setting changes (and has been saved).
        event Action SettingsChanged;

        // 1-based. A fresh save reads as level 1.
        int CurrentLevel { get; }

        void SetCurrentLevel(int number);

        void AdvanceLevel();

        bool SoundOn { get; }

        bool HapticsOn { get; }

        void SetSoundOn(bool on);

        void SetHapticsOn(bool on);

        // Raised after a powerup count changes (and has been saved).
        event Action PowerupsChanged;

        int GetPowerupCount(Powerup powerup);

        // Takes one away and saves. False, changing nothing, when there are none.
        bool TrySpendPowerup(Powerup powerup);

        // Adds up to `amount`, stopping at PowerupRewards.MaxCount, and saves. Returns how many were added.
        int AddPowerup(Powerup powerup, int amount = 1);

        // Raised after the gold balance changes (and has been saved).
        event Action GoldChanged;

        int Gold { get; }

        // Adds gold (a non-positive amount does nothing) and saves.
        void AddGold(int amount);

        // Takes the amount away and saves. False, changing nothing, when there is not enough.
        bool TrySpendGold(int amount);

        bool Save();
    }
}
