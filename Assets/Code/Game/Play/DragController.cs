using DG.Tweening;
using MergingBlocks.Core.Model;
using MergingBlocks.Game.Feel;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace MergingBlocks.Game.Play
{
    // Pick up a jelly from the tray, drag it over the board, let go to drop it into the column under
    // it. While dragging, the cell it would land on is highlighted. Letting go anywhere that cannot
    // take it sends it back to its slot.
    //
    // Reads Pointer.current, which is the mouse in the editor and the touchscreen on a phone.
    public sealed class DragController : ITickable
    {
        // The dragged jelly floats this many cells above the finger, so the finger does not hide it.
        private const float LiftInCells = 1.3f;
        private const float GrowSeconds = 0.12f;

        private readonly Camera _camera;
        private readonly GamePresenter _game;
        private readonly BoardView _board;
        private readonly TrayView _tray;
        private readonly FeelPlayer _feel;

        private int _slot = -1;
        private JellyView _view;
        private int _column = -1;

        public DragController(Camera camera, GamePresenter game, BoardView board, TrayView tray, FeelPlayer feel)
        {
            _feel = feel;
            _camera = camera;
            _game = game;
            _board = board;
            _tray = tray;
        }

        public bool IsDragging => _slot >= 0;

        public void Tick()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            Vector2 world = _camera.ScreenToWorldPoint(pointer.position.ReadValue());
            if (!IsDragging)
            {
                if (pointer.press.wasPressedThisFrame && _game.AcceptsInput && !IsOverUi())
                {
                    Begin(world);
                }

                return;
            }

            if (pointer.press.isPressed)
            {
                Move(world);
            }
            else
            {
                End();
            }
        }

        // A press on a button or an open panel (settings, result) belongs to the UI, not the board.
        private static bool IsOverUi()
        {
            EventSystem events = EventSystem.current;
            return events != null && events.IsPointerOverGameObject();
        }

        private void Begin(Vector2 world)
        {
            int slot = _tray.SlotAt(world);
            if (slot < 0)
            {
                return;
            }

            _slot = slot;
            _view = _tray.Lift(slot);
            _view.ResizeTo(_game.Layout.CellSize, GrowSeconds);
            _view.transform.DOKill();
            _view.Squash(-_board.Skin.PickupSquash, _board.Skin.SquashSeconds)
                .SetTarget(_view.transform)
                .SetLink(_view.gameObject);
            _feel.PickedUp();
            Move(world);
        }

        private void Move(Vector2 world)
        {
            BoardLayout layout = _game.Layout;
            Vector3 position = world + Vector2.up * layout.CellSize * LiftInCells;
            _view.transform.position = position;

            // Only over the board (or just under it) counts as aiming at a column.
            bool overBoard = position.y > layout.Bounds.yMin - layout.CellSize * 0.5f;
            _column = overBoard ? layout.ColumnAt(position.x) : -1;

            if (_column >= 0 && _game.CanDrop(_slot, _column) && _game.TryGetLanding(_column, out Cell cell))
            {
                _board.ShowLanding(cell, _view.Jelly, _view.IsHidden);
                _board.ShowBeam(cell, position.y - _view.Size * 0.5f);
            }
            else
            {
                _column = -1;
                _board.HideLanding();
            }
        }

        private void End()
        {
            if (_column >= 0 && _game.CanDrop(_slot, _column))
            {
                _game.Drop(_slot, _column, _view);
            }
            else
            {
                _board.HideLanding();
                _tray.Return(_slot, _view);
                _feel.PutBack();
            }

            _slot = -1;
            _view = null;
            _column = -1;
        }
    }
}
