using System;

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

        bool Save();
    }
}
