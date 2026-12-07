using System;
using System.Collections.Generic;
using System.IO;
using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Files;
using UnityEngine;

namespace MergingBlocks.Services.Levels
{
    // Saved levels: one JSON file per level in a folder. Reading and writing go through IFileStore like
    // the rest of the save data; only listing the folder touches the disk directly.
    public sealed class LevelStore
    {
        public const string Extension = ".json";

        private readonly IFileStore _files;

        public LevelStore(IFileStore files, string folder)
        {
            _files = files;
            Folder = folder;
        }

        public string Folder { get; }

        public string PathFor(string name) => Path.Combine(Folder, SafeFileName(name) + Extension);

        public bool TrySave(LevelData level)
        {
            if (level == null || string.IsNullOrWhiteSpace(level.Name))
            {
                Debug.LogError($"[{nameof(LevelStore)}] A level needs a name to be saved.");
                return false;
            }

            return _files.TryWrite(FileType.Json, PathFor(level.Name), level);
        }

        public bool TryLoad(string name, out LevelData level) => TryLoadPath(PathFor(name), out level);

        // Loads and checks a level file from any path (the editor can open files from anywhere).
        // Failing the checks counts as failing to load: a level that cannot build a board is no level.
        public bool TryLoadPath(string path, out LevelData level)
        {
            if (!_files.TryLoad(FileType.Json, path, out level) || level == null)
            {
                level = null;
                return false;
            }

            if (!level.TryCreateBoard(out _, out string error))
            {
                Debug.LogError($"[{nameof(LevelStore)}] {path} is not a playable level: {error}");
                level = null;
                return false;
            }

            if (string.IsNullOrWhiteSpace(level.Name))
            {
                level.Name = Path.GetFileNameWithoutExtension(path);
            }

            return true;
        }

        // Names of the saved levels, sorted.
        public List<string> ListNames()
        {
            List<string> names = new List<string>();
            if (!Directory.Exists(Folder))
            {
                return names;
            }

            foreach (string path in Directory.GetFiles(Folder, "*" + Extension))
            {
                names.Add(Path.GetFileNameWithoutExtension(path));
            }

            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        // Keeps a level name usable as a file name on every platform.
        private static string SafeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = name.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0 || chars[i] == '/' || chars[i] == '\\')
                {
                    chars[i] = '_';
                }
            }

            return new string(chars);
        }
    }
}
