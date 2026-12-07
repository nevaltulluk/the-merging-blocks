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
    

        [Test]
        public void FreshSave_HasSoundAndHapticsOn()
        {
            UserDataStore store = new UserDataStore(new InMemoryFileStore(), Path);

            Assert.IsTrue(store.SoundOn);
            Assert.IsTrue(store.HapticsOn);
        }

        // A save written before settings existed has no setting fields at all.
        [Test]
        public void OldSaveWithoutSettings_KeepsThemOn()
        {
            InMemoryFileStore files = new InMemoryFileStore();
            files.WriteText(Path, "{\"CurrentLevel\": 4}");

            UserDataStore store = new UserDataStore(files, Path);

            Assert.AreEqual(4, store.CurrentLevel);
            Assert.IsTrue(store.SoundOn);
            Assert.IsTrue(store.HapticsOn);
        }

        [Test]
        public void Settings_ArePersisted_AndRaiseChanged()
        {
            InMemoryFileStore files = new InMemoryFileStore();
            UserDataStore store = new UserDataStore(files, Path);
            int changes = 0;
            store.SettingsChanged += () => changes++;

            store.SetSoundOn(false);
            store.SetHapticsOn(false);
            store.SetHapticsOn(false);

            Assert.AreEqual(2, changes, "Setting a value it already has is not a change.");
            UserDataStore reloaded = new UserDataStore(files, Path);
            Assert.IsFalse(reloaded.SoundOn);
            Assert.IsFalse(reloaded.HapticsOn);
        }
    }
}
