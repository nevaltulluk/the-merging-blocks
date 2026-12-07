using System;
using MergingBlocks.Services.Files;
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

        public bool Save() => _files.TryWrite(FileType.Json, _path, _data);
    }
}
