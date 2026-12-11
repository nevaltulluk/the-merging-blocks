using System;
using System.Collections;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using MergingBlocks.Game.Play;
using MergingBlocks.Game.Scopes;
using MergingBlocks.Services.Scenes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace MergingBlocks.Tests.PlayMode
{
    // Drags jellies with a virtual mouse through the Input System, the same path a finger takes:
    // press on a tray slot, move over a column, let go. Also checks that holding a jelly over the
    // board does not allocate, since that runs every frame of a drag.
    public sealed class DragInputTests
    {
        private const float Timeout = 10f;
        private const int HoldTicks = 200;

        private readonly System.Collections.Generic.List<InputDevice> _silenced =
            new System.Collections.Generic.List<InputDevice>();

        private Mouse _mouse;
        private Camera _camera;
        private GamePresenter _game;
        private TrayView _tray;
        private DragController _drag;
        private InputSettings.EditorInputBehaviorInPlayMode _focusBehaviour;
        private InputSettings.BackgroundBehavior _backgroundBehaviour;

        [UnitySetUp]
        public IEnumerator LoadGame()
        {
            // In the editor, pointer input only reaches the game while the Game view has focus, and is
            // dropped while the app is in the background; a test run may have neither.
            _focusBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode;
            _backgroundBehaviour = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            // All input goes to the game now, so a real mouse or trackpad touched mid-test would become
            // Pointer.current and drop or move the drag. Only the virtual mouse may point.
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Pointer && device.enabled)
                {
                    InputSystem.DisableDevice(device);
                    _silenced.Add(device);
                }
            }

            _mouse = InputSystem.AddDevice<Mouse>();
            _mouse.MakeCurrent();

            SceneManager.LoadScene(SceneNames.Game);
            yield return null;
            yield return null;

            IObjectResolver container = UnityEngine.Object.FindAnyObjectByType<GameLifetimeScope>().Container;
            _game = container.Resolve<GamePresenter>();
            _drag = container.Resolve<DragController>();
            _camera = container.Resolve<Camera>();
            _tray = UnityEngine.Object.FindAnyObjectByType<TrayView>();
        }

        [TearDown]
        public void RemoveMouse()
        {
            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
            }

            foreach (InputDevice device in _silenced)
            {
                if (device.added)
                {
                    InputSystem.EnableDevice(device);
                }
            }

            _silenced.Clear();

            InputSystem.settings.editorInputBehaviorInPlayMode = _focusBehaviour;
            InputSystem.settings.backgroundBehavior = _backgroundBehaviour;
        }

        [UnityTest]
        public IEnumerator DragOntoAColumn_PlaysTheMove()
        {
            int slot = JellyTray.RightSlot;
            int column = _game.Session.Tray.Get(slot).BestColumn;
            Assert.IsTrue(_game.TryGetLanding(column, out Cell landing));

            yield return Press(_tray.SlotPosition(slot));
            Assert.IsTrue(_drag.IsDragging, "Pressing on a tray jelly should pick it up.");

            yield return MoveOver(landing);
            yield return Release(landing);

            Assert.AreEqual(1, _game.Session.Moves, "Letting go over the column should play the move.");
            Assert.IsFalse(_game.Session.Tray.HasJelly(slot));
            yield return WaitUntilIdle();
        }

        [UnityTest]
        public IEnumerator LettingGoOffTheBoard_PutsTheJellyBack()
        {
            int slot = JellyTray.LeftSlot;
            Vector3 home = _tray.SlotPosition(slot);

            yield return Press(home);
            Assert.IsTrue(_drag.IsDragging);

            Vector3 aside = home + Vector3.right * 0.4f;
            yield return Set(aside, true);
            yield return Set(aside, false);

            Assert.IsFalse(_drag.IsDragging);
            Assert.AreEqual(0, _game.Session.Moves);
            Assert.IsTrue(_game.Session.Tray.HasJelly(slot), "The jelly should still be in its slot.");
        }

        // With the settings panel open, a press lands on the panel, not on the tray under it.
        [UnityTest]
        public IEnumerator WithSettingsOpen_PressingTheTray_DoesNotPickUp()
        {
            MergingBlocks.Game.UI.SettingsView settings =
                UnityEngine.Object.FindAnyObjectByType<GameLifetimeScope>().Container.Resolve<MergingBlocks.Game.UI.SettingsView>();
            settings.Open();
            yield return null;

            yield return Press(_tray.SlotPosition(JellyTray.LeftSlot));
            Assert.IsFalse(_drag.IsDragging, "The tray is under the settings panel.");

            yield return Set(_tray.SlotPosition(JellyTray.LeftSlot), false);
            settings.Close();
            yield return null;

            yield return Press(_tray.SlotPosition(JellyTray.LeftSlot));
            Assert.IsTrue(_drag.IsDragging, "Closed again, the tray works.");
            yield return Set(_tray.SlotPosition(JellyTray.LeftSlot), false);
        }

        [UnityTest]
        public IEnumerator HoldingOverTheBoard_DoesNotAllocate()
        {
            int slot = JellyTray.RightSlot;
            int column = _game.Session.Tray.Get(slot).BestColumn;
            Assert.IsTrue(_game.TryGetLanding(column, out Cell landing));

            yield return Press(_tray.SlotPosition(slot));
            yield return MoveOver(landing);
            Assert.IsTrue(_drag.IsDragging, "The jelly should be held over the board.");

            // The pointer is held still over the column: every Tick runs the full drag update (read
            // the pointer, find the column, place the jelly, show the landing) for this frame's state.
            _drag.Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < HoldTicks; i++)
            {
                _drag.Tick();
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, allocated, $"{allocated} bytes over {HoldTicks} drag updates.");

            yield return Release(landing);
            yield return WaitUntilIdle();
        }

        private IEnumerator Press(Vector3 world)
        {
            yield return Set(world, false);
            yield return Set(world, true);
        }

        // The jelly floats above the finger, so the finger goes that far under the landing cell.
        private IEnumerator MoveOver(Cell landing)
        {
            Vector3 target = FingerFor(landing);
            Vector3 start = _camera.ScreenToWorldPoint(_mouse.position.ReadValue());
            for (int step = 1; step <= 5; step++)
            {
                yield return Set(Vector3.Lerp(start, target, step / 5f), true);
            }
        }

        private IEnumerator Release(Cell landing)
        {
            yield return Set(FingerFor(landing), false);
        }

        private Vector3 FingerFor(Cell landing)
        {
            return _game.Layout.CellCenter(landing) - Vector3.up * _game.Layout.CellSize * 0.9f;
        }

        private IEnumerator Set(Vector3 world, bool pressed)
        {
            Vector2 screen = _camera.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screen }.WithButton(MouseButton.Left, pressed));
            yield return null;
        }

        private IEnumerator WaitUntilIdle()
        {
            float deadline = Time.realtimeSinceStartup + Timeout;
            while (_game.IsBusy)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    throw new TimeoutException("The move never finished.");
                }

                yield return null;
            }
        }
    }
}
