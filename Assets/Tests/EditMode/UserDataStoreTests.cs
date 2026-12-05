using System.Collections.Generic;
using MergingBlocks.Services.Files;
using MergingBlocks.Services.Progress;
using NUnit.Framework;
using UnityEngine;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class UserDataStoreTests
    {
        private const string Path = "memory://userdata.json";

        // Round-trips through real JSON so the test also covers what JsonUtility does to the data.
        private sealed class InMemoryFileStore : IFileStore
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

            public bool TryWrite<T>(FileType fileType, string path, T data)
            {
                _files[path] = JsonUtility.ToJson(data);
                return true;
            }
        }

        [Test]
        public void FreshSave_StartsAtLevelOne()
        {
            UserDataStore store = new UserDataStore(new InMemoryFileStore(), Path);

            Assert.AreEqual(1, store.CurrentLevel);
        }

        [Test]
        public void AdvanceLevel_IsPersisted()
        {
            InMemoryFileStore files = new InMemoryFileStore();
            UserDataStore store = new UserDataStore(files, Path);

            store.AdvanceLevel();
            store.AdvanceLevel();

            Assert.AreEqual(3, new UserDataStore(files, Path).CurrentLevel);
        }

        [Test]
        public void SetCurrentLevel_ClampsToOne()
        {
            UserDataStore store = new UserDataStore(new InMemoryFileStore(), Path);

            store.SetCurrentLevel(-4);

            Assert.AreEqual(1, store.CurrentLevel);
        }
    }
}
