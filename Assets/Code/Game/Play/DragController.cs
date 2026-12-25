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
        // The aimed column holds until the jelly is this far from its middle, in cells. Past half a
        // cell, so a finger resting on the line between two columns does not flicker between them.
        private const float ColumnHold = 0.6f;
        private const float TiltSharpness = 16f;

        private readonly Camera _camera;
        private readonly GamePresenter _game;
        private readonly BoardView _board;
        private readonly TrayView _tray;
        private readonly FeelPlayer _feel;

        private int _slot = -1;
        private JellyView _view;
        private int _column = -1;
        private Vector2 _grabOffset;
        private float _heldSeconds;
        private float _lastX;
        private float _tilt;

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
            _board.Watch(_view);
            _grabOffset = (Vector2)_view.transform.position - world;
            _heldSeconds = 0f;
            _lastX = world.x;
            _tilt = 0f;
            Move(world);
        }

        private void Move(Vector2 world)
        {
            BoardLayout layout = _game.Layout;
            // Aim from where the jelly is heading, so the short rise never changes the column.
            Vector2 lifted = Vector2.up * layout.CellSize * LiftInCells;
            Vector3 position = world + lifted;
            Hold(world, lifted, layout.CellSize);

            // Only over the board (or just under it) counts as aiming at a column.
            int aimed = _column;
            bool overBoard = position.y > layout.Bounds.yMin - layout.CellSize * 0.5f;
            if (!overBoard)
            {
                _column = -1;
            }
            else if (_column < 0 || Mathf.Abs(position.x - layout.CellCenter(new Cell(_column, 0)).x) > layout.CellSize * ColumnHold)
            {
                _column = layout.ColumnAt(position.x);
            }

            if (_column >= 0 && _game.CanDrop(_slot, _column) && _game.TryGetLanding(_column, out Cell cell))
            {
                _board.ShowLanding(cell, _view.Jelly, _view.IsHidden);
                _board.ShowBeam(cell, position.y - _view.Size * 0.5f);
                if (_column != aimed)
                {
                    _feel.Aimed();
                }
            }
            else
            {
                _column = -1;
                _board.HideLanding();
            }
        }

        // Rises from the tray to above the finger, then stays with it exactly. Its weight shows in the
        // lean and the shadow, never in lag.
        private void Hold(Vector2 world, Vector2 lifted, float cell)
        {
            JellySkin skin = _board.Skin;
            float delta = Time.deltaTime;
            _heldSeconds += delta;
            float rise = skin.LiftSeconds > 0f ? Mathf.Clamp01(_heldSeconds / skin.LiftSeconds) : 1f;
            rise = 1f - (1f - rise) * (1f - rise);
            _view.transform.position = world + Vector2.Lerp(_grabOffset, lifted, rise);
            _view.SetLift(rise);

            if (delta > 0f)
            {
                float speed = (world.x - _lastX) / (cell * delta);
                float lean = Mathf.Clamp(speed * skin.TiltPerSpeed, -skin.MaxTilt, skin.MaxTilt);
                _tilt = Mathf.Lerp(_tilt, lean, 1f - Mathf.Exp(-TiltSharpness * delta));
                _view.transform.localRotation = Quaternion.Euler(0f, 0f, _tilt);
            }

            _lastX = world.x;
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
                _board.StopWatching();
                _tray.Return(_slot, _view);
                _feel.PutBack();
            }

            _slot = -1;
            _view = null;
            _column = -1;
        }
    }
}
