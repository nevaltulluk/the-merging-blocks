using MergingBlocks.Services.Files;
using MergingBlocks.Services.Progress;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class UserDataStoreTests
    {
        private const string Path = "memory://userdata.json";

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
