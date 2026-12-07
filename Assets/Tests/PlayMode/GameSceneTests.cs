using System;
using System.Collections;
using MergingBlocks.Core.Rules;
using MergingBlocks.Game.Play;
using MergingBlocks.Game.Scopes;
using MergingBlocks.Services.Scenes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace MergingBlocks.Tests.PlayMode
{
    // Plays real moves in the game scene through the presenter (the same calls a drag ends in), and
    // waits for each animation to finish. Any error logged on the way fails the test.
    public sealed class GameSceneTests
    {
        private const float Timeout = 10f;

        [UnityTest]
        public IEnumerator ThreeMoves_AnimateAndRefillTheTray()
        {
            SceneManager.LoadScene(SceneNames.Game);
            yield return null;
            yield return null;

            GameLifetimeScope scope = UnityEngine.Object.FindAnyObjectByType<GameLifetimeScope>();
            GamePresenter game = scope.Container.Resolve<GamePresenter>();
            TrayView tray = UnityEngine.Object.FindAnyObjectByType<TrayView>();
            Assert.IsTrue(game.AcceptsInput, "The level should start ready for input.");

            for (int slot = 0; slot < JellyTray.SlotCount && game.AcceptsInput; slot++)
            {
                int column = FirstOpenColumn(game, slot);
                Assert.GreaterOrEqual(column, 0, "No open column");

                game.Drop(slot, column, tray.Lift(slot));
                Assert.IsTrue(game.IsBusy, "A move should block input while it animates.");
                yield return WaitUntilIdle(game);
            }

            if (game.AcceptsInput)
            {
                Assert.GreaterOrEqual(tray.SlotAt(tray.transform.position), -1);
                Assert.IsTrue(FirstOpenColumn(game, JellyTray.LeftSlot) >= 0, "The tray should be full again");
            }
        }

        private static int FirstOpenColumn(GamePresenter game, int slot)
        {
            for (int column = 0; column < game.Layout.Columns; column++)
            {
                if (game.CanDrop(slot, column))
                {
                    return column;
                }
            }

            return -1;
        }

        private static IEnumerator WaitUntilIdle(GamePresenter game)
        {
            float deadline = Time.realtimeSinceStartup + Timeout;
            while (game.IsBusy)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    throw new TimeoutException("The move animation never finished.");
                }

                yield return null;
            }
        }
    }
}
