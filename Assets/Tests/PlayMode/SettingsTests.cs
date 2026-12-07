using System;
using System.Collections;
using MergingBlocks.Game.Scopes;
using MergingBlocks.Game.UI;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Tests.PlayMode
{
    // Opens settings from the menu through the real buttons, flips both toggles, and checks they are
    // saved and applied (sound through the listener's master volume).
    public sealed class SettingsTests
    {
        private const float Timeout = 10f;

        private IUserDataStore _store;
        private bool _soundBefore;
        private bool _hapticsBefore;

        [UnityTest]
        public IEnumerator Menu_OpenSettings_ToggleBoth_SavedAndApplied()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Menu);

            _store = UnityEngine.Object.FindAnyObjectByType<RootLifetimeScope>().Container.Resolve<IUserDataStore>();
            _soundBefore = _store.SoundOn;
            _hapticsBefore = _store.HapticsOn;
            _store.SetSoundOn(true);
            _store.SetHapticsOn(true);

            SettingsView settings = UnityEngine.Object.FindAnyObjectByType<SettingsView>();
            Assert.IsFalse(settings.IsOpen);

            Press("SettingsButton");
            Assert.IsTrue(settings.IsOpen);
            Assert.AreEqual(1f, AudioListener.volume);

            PressToggle("SoundRow");
            Assert.IsFalse(_store.SoundOn);
            Assert.AreEqual(0f, AudioListener.volume, "Sound off should mute everything.");
            Assert.AreEqual("Off", Find("SoundRow").Find("Toggle/State").GetComponent<TMPro.TMP_Text>().text);

            PressToggle("HapticsRow");
            Assert.IsFalse(_store.HapticsOn);

            PressToggle("SoundRow");
            Assert.AreEqual(1f, AudioListener.volume);

            Press("CloseButton");
            Assert.IsFalse(settings.IsOpen);
            yield return null;
        }

        [TearDown]
        public void Restore()
        {
            if (_store != null)
            {
                _store.SetSoundOn(_soundBefore);
                _store.SetHapticsOn(_hapticsBefore);
            }
        }

        private static void PressToggle(string row) => Find(row).Find("Toggle").GetComponent<Button>().onClick.Invoke();

        private static void Press(string name) => Find(name).GetComponent<Button>().onClick.Invoke();

        private static Transform Find(string name)
        {
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            Assert.Fail($"No active {name} in {SceneManager.GetActiveScene().name}.");
            return null;
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + Timeout;
            while (SceneManager.GetActiveScene().name != sceneName)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    throw new TimeoutException($"Never reached {sceneName}.");
                }

                yield return null;
            }

            yield return null;
        }
    }
}
