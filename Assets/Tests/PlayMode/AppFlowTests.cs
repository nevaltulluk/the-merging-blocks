using System;
using System.Collections;
using MergingBlocks.Game.Scopes;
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
    // Drives the real scenes: boot -> menu -> level -> win -> menu, through the actual buttons.
    public sealed class AppFlowTests
    {
        private const float Timeout = 10f;

        private IUserDataStore _progress;
        private int _levelBefore;

        [UnityTest]
        public IEnumerator Boot_ReachesMenu_PlayAndWin_AdvancesProgress()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Menu);

            RootLifetimeScope root = UnityEngine.Object.FindAnyObjectByType<RootLifetimeScope>();
            Assert.IsNotNull(root, "VContainerSettings should spawn the root scope.");

            _progress = root.Container.Resolve<IUserDataStore>();
            _levelBefore = _progress.CurrentLevel;

            Press("PlayButton");
            yield return WaitForScene(SceneNames.Game);

            Press("WinButton");
            yield return WaitForScene(SceneNames.Menu);

            Assert.AreEqual(_levelBefore + 1, _progress.CurrentLevel);
        }

        // The test writes the editor save file, so leave it as it was found.
        [TearDown]
        public void RestoreProgress() => _progress?.SetCurrentLevel(_levelBefore);

        private static void Press(string buttonName)
        {
            GameObject go = GameObject.Find(buttonName);
            Assert.IsNotNull(go, $"No {buttonName} in {SceneManager.GetActiveScene().name}.");
            go.GetComponent<Button>().onClick.Invoke();
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + Timeout;

            while (SceneManager.GetActiveScene().name != sceneName)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    throw new TimeoutException($"Never reached {sceneName}; stuck in {SceneManager.GetActiveScene().name}.");
                }

                yield return null;
            }

            // One more frame so the new scene's Start methods have run.
            yield return null;
        }
    }
}
