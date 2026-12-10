using System;
using MergingBlocks.Services.Files;
using MergingBlocks.Services.Powerups;
using UnityEngine;

namespace MergingBlocks.Services.Progress
{
    // The save file. Loaded synchronously on construction: it is a small local read, and the menu has
    // to know which level the player is on before it draws anything.
    public sealed class UserDataStore : IUserDataStore
    {
        private readonly IFileStore _files;
        private readonly string _path;
        private readonly UserData _data;

        // One constructor, path included: the composition root decides where the file lives, and tests
        // point the store at a throwaway location the same way.
        public UserDataStore(IFileStore files, string path)
        {
            _files = files;
            _path = path;

            if (!_files.TryLoad(FileType.Json, _path, out _data) || _data == null)
            {
                _data = new UserData();
            }

            // Kept in memory until the next save: until then nothing has been spent, so handing them
            // out again after a restart changes nothing.
            if (!_data.StarterPowerupsGiven)
            {
                _data.StarterPowerupsGiven = true;
                _data.HintCount = Mathf.Max(_data.HintCount, PowerupRewards.StarterCount);
                _data.FreshTrayCount = Mathf.Max(_data.FreshTrayCount, PowerupRewards.StarterCount);
            }
        }

        // Levels are 1-based, so a fresh file - where the field deserializes to 0 - reads as level 1
        // without a fix-up pass after every load.
        public int CurrentLevel => Mathf.Max(1, _data.CurrentLevel);

        public void SetCurrentLevel(int number)
        {
            _data.CurrentLevel = Mathf.Max(1, number);

            // A level ends far less often than a frame, so writing on every change costs nothing and
            // leaves no question about when progress is flushed.
            Save();
        }

        public void AdvanceLevel() => SetCurrentLevel(CurrentLevel + 1);

        public event Action SettingsChanged;

        public bool SoundOn => !_data.SoundOff;

        public bool HapticsOn => !_data.HapticsOff;

        public void SetSoundOn(bool on)
        {
            if (SoundOn == on)
            {
                return;
            }

            _data.SoundOff = !on;
            Save();
            SettingsChanged?.Invoke();
        }

        public void SetHapticsOn(bool on)
        {
            if (HapticsOn == on)
            {
                return;
            }

            _data.HapticsOff = !on;
            Save();
            SettingsChanged?.Invoke();
        }

        public event Action PowerupsChanged;

        public int GetPowerupCount(Powerup powerup)
        {
            return powerup switch
            {
                Powerup.Hint => _data.HintCount,
                Powerup.FreshTray => _data.FreshTrayCount,
                _ => throw new ArgumentOutOfRangeException(nameof(powerup), powerup, null)
            };
        }

        public bool TrySpendPowerup(Powerup powerup)
        {
            int count = GetPowerupCount(powerup);
            if (count <= 0)
            {
                return false;
            }

            SetPowerupCount(powerup, count - 1);
            return true;
        }

        public int AddPowerup(Powerup powerup, int amount = 1)
        {
            int count = GetPowerupCount(powerup);
            int added = Mathf.Clamp(PowerupRewards.MaxCount - count, 0, Mathf.Max(0, amount));
            if (added > 0)
            {
                SetPowerupCount(powerup, count + added);
            }

            return added;
        }

        private void SetPowerupCount(Powerup powerup, int count)
        {
            switch (powerup)
            {
                case Powerup.Hint:
                    _data.HintCount = count;
                    break;
                case Powerup.FreshTray:
                    _data.FreshTrayCount = count;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(powerup), powerup, null);
            }

            Save();
            PowerupsChanged?.Invoke();
        }

        public event Action GoldChanged;

        public int Gold => Mathf.Max(0, _data.Gold);

        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            // Saturating, so a very long session of free packs cannot wrap the balance negative.
            _data.Gold = (int)Math.Min(int.MaxValue, (long)Gold + amount);
            Save();
            GoldChanged?.Invoke();
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || amount > Gold)
            {
                return false;
            }

            if (amount > 0)
            {
                _data.Gold = Gold - amount;
                Save();
                GoldChanged?.Invoke();
            }

            return true;
        }

        public bool Save() => _files.TryWrite(FileType.Json, _path, _data);
    }
}
