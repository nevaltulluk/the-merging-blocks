using System.Collections.Generic;
using MergingBlocks.Services.Files;
using UnityEngine;

namespace MergingBlocks.Tests.EditMode
{
    // Round-trips through real JSON so the test also covers what JsonUtility does to the data.
    internal sealed class InMemoryFileStore : IFileStore
    {
        private readonly Dictionary<string, string> _files = new();

        public bool TryLoad<T>(FileType fileType, string path, out T data)
        {
            data = default;
            if (!_files.TryGetValue(path, out string json))
            {
                return false;
            }

            data = JsonUtility.FromJson<T>(json);
            return data != null;
        }

        // Puts raw text at a path, for tests that load a broken or hand-written file.
        public void WriteText(string path, string json) => _files[path] = json;

        public bool TryWrite<T>(FileType fileType, string path, T data)
        {
            _files[path] = JsonUtility.ToJson(data);
            return true;
        }
    }
}
