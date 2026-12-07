using System;
using System.Collections;
using MergingBlocks.Core.Rules;
using MergingBlocks.Game.Level;
using MergingBlocks.Game.Play;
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
    // Drives the real scenes through the actual buttons: boot -> menu -> level, played until it ends,
    // -> result screen -> its button -> back to the menu.
    public sealed class AppFlowTests
    {
        private const float Timeout = 10f;
        private const int MaxMoves = 200;

        private IUserDataStore _progress;
        private int _levelBefore;

        [UnityTest]
        public IEnumerator Boot_Menu_PlayToTheEnd_ResultScreen_BackToMenu()
        {
            // An earlier test may have left the menu open, so see the boot scene before waiting for it.
            SceneManager.LoadScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Menu);

            RootLifetimeScope root = UnityEngine.Object.FindAnyObjectByType<RootLifetimeScope>();
            Assert.IsNotNull(root, "VContainerSettings should spawn the root scope.");

            _progress = root.Container.Resolve<IUserDataStore>();
            _levelBefore = _progress.CurrentLevel;

            Press("PlayButton");
            yield return WaitForScene(SceneNames.Game);

            GamePresenter game = Resolve<GamePresenter>();
            Assert.IsNull(GameObject.Find("WinButton"), "The Win shortcut should be gone.");

            // Plays the right slot's best column whenever it has one, else anything that fits.
            for (int move = 0; move < MaxMoves && game.Session.State == GameState.Playing; move++)
            {
                (int slot, int column) = PickMove(game);
                TrayView tray = UnityEngine.Object.FindAnyObjectByType<TrayView>();
                game.Drop(slot, column, tray.Lift(slot));
                yield return WaitUntil(() => !game.IsBusy, "The move animation never finished.");
            }

            GameState end = game.Session.State;
            Assert.AreNotEqual(GameState.Playing, end, $"The level did not end in {MaxMoves} moves.");

            LevelScreenView screen = UnityEngine.Object.FindAnyObjectByType<LevelScreenView>();
            yield return WaitUntil(() => screen.IsShowingResult, "The result screen never showed.");
            yield return WaitUntilInteractable("PrimaryButton");

            if (end == GameState.Won)
            {
                Assert.AreEqual(_levelBefore + 1, _progress.CurrentLevel, "Winning should advance and save progress.");

                Press("PrimaryButton");
                yield return WaitForNewGameScene();
                Assert.AreEqual(_levelBefore + 1, CurrentLevelNumber(), "Next level should load the following level.");
            }
            else
            {
                Assert.AreEqual(_levelBefore, _progress.CurrentLevel, "Losing should not move progress.");

                Press("PrimaryButton");
                yield return WaitForNewGameScene();
                Assert.AreEqual(_levelBefore, CurrentLevelNumber(), "Retry should load the same level.");
            }

            Press("BackButton");
            yield return WaitForScene(SceneNames.Menu);
        }

        [UnityTest]
        public IEnumerator LoseScreen_Retry_ReloadsTheSameLevel_AndMenuGoesBack()
        {
            // An earlier test may have left the menu open, so see the boot scene before waiting for it.
            SceneManager.LoadScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Menu);
            _progress = UnityEngine.Object.FindAnyObjectByType<RootLifetimeScope>().Container.Resolve<IUserDataStore>();
            _levelBefore = _progress.CurrentLevel;

            Press("PlayButton");
            yield return WaitForScene(SceneNames.Game);

            // Losing for real depends on the level's tuning, so show the end state directly: this
            // checks the screen and its buttons, and GameSessionTests check when a board is lost.
            LevelScreenView screen = UnityEngine.Object.FindAnyObjectByType<LevelScreenView>();
            screen.Show(GameState.Lost, 12);
            yield return WaitUntilInteractable("PrimaryButton");
            Assert.AreEqual(_levelBefore, _progress.CurrentLevel);

            Press("PrimaryButton");
            yield return WaitForNewGameScene();
            Assert.AreEqual(_levelBefore, CurrentLevelNumber());

            screen = UnityEngine.Object.FindAnyObjectByType<LevelScreenView>();
            Assert.IsFalse(screen.IsShowingResult, "A retried level should start without the result screen.");
            screen.Show(GameState.Lost, 3);
            yield return WaitUntilInteractable("MenuButton");

            Press("MenuButton");
            yield return WaitForScene(SceneNames.Menu);
        }

        // The tests write the editor save file, so leave it as it was found.
        [TearDown]
        public void RestoreProgress() => _progress?.SetCurrentLevel(_levelBefore);

        private static (int Slot, int Column) PickMove(GamePresenter game)
        {
            JellyTray tray = game.Session.Tray;
            for (int slot = JellyTray.SlotCount - 1; slot >= 0; slot--)
            {
                if (tray.HasJelly(slot) && game.CanDrop(slot, tray.Get(slot).BestColumn))
                {
                    return (slot, tray.Get(slot).BestColumn);
                }
            }

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                for (int column = 0; column < game.Layout.Columns; column++)
                {
                    if (game.CanDrop(slot, column))
                    {
                        return (slot, column);
                    }
                }
            }

            throw new InvalidOperationException("No move left while the game is still playing.");
        }

        private static T Resolve<T>()
        {
            return UnityEngine.Object.FindAnyObjectByType<GameLifetimeScope>().Container.Resolve<T>();
        }

        private static int CurrentLevelNumber()
        {
            return UnityEngine.Object.FindAnyObjectByType<RootLifetimeScope>().Container.Resolve<SceneLoader>()
                .SelectedLevelNumber;
        }

        private static void Press(string buttonName)
        {
            GameObject go = GameObject.Find(buttonName);
            Assert.IsNotNull(go, $"No {buttonName} in {SceneManager.GetActiveScene().name}.");
            go.GetComponent<Button>().onClick.Invoke();
        }

        private static IEnumerator WaitUntilInteractable(string buttonName)
        {
            yield return WaitUntil(() =>
            {
                GameObject go = GameObject.Find(buttonName);
                return go != null && go.GetComponentInParent<CanvasGroup>().interactable;
            }, $"{buttonName} never became pressable.");
        }

        // Reloading the game scene keeps its name, so wait for the old scope to go and a new one to come.
        private static IEnumerator WaitForNewGameScene()
        {
            GameLifetimeScope old = UnityEngine.Object.FindAnyObjectByType<GameLifetimeScope>();
            yield return WaitUntil(() =>
            {
                GameLifetimeScope scope = UnityEngine.Object.FindAnyObjectByType<GameLifetimeScope>();
                return scope != null && scope != old;
            }, "The game scene never reloaded.");
            yield return null;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, string failure)
        {
            float deadline = Time.realtimeSinceStartup + Timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    throw new TimeoutException(failure);
                }

                yield return null;
            }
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
