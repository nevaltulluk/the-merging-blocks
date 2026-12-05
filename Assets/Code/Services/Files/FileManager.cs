using System.Collections.Generic;
using UnityEngine;

namespace MergingBlocks.Services.Files
{
    // Routes a read or write to the loader for its format. JSON is the only format today; a binary or
    // encrypted one is a new entry in each dictionary, not a change to any caller.
    public sealed class FileManager : IFileStore
    {
        private readonly Dictionary<FileType, IFileLoader> _loaders = new()
        {
            { FileType.Json, new JsonFileLoader() }
        };

        private readonly Dictionary<FileType, IFileWriter> _writers = new()
        {
            { FileType.Json, new JsonFileWriter() }
        };

        public bool TryLoad<T>(FileType fileType, string path, out T data)
        {
            data = default;

            if (!_loaders.TryGetValue(fileType, out IFileLoader loader))
            {
                Debug.LogError($"[{nameof(FileManager)}] No loader registered for {fileType}.");
                return false;
            }

            return loader.TryLoadFile(path, out data);
        }

        public bool TryWrite<T>(FileType fileType, string path, T data)
        {
            if (!_writers.TryGetValue(fileType, out IFileWriter writer))
            {
                Debug.LogError($"[{nameof(FileManager)}] No writer registered for {fileType}.");
                return false;
            }

            return writer.TrySaveFile(path, data);
        }
    }
}
