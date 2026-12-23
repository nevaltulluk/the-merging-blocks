using DG.Tweening;
using MergingBlocks.Core.Rules;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // The three jellies under the board. Views come from the board's pool; when one is picked up it
    // leaves the tray, and comes back here only if the drop was not allowed.
    public sealed class TrayView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] _slotBackgrounds = new SpriteRenderer[JellyTray.SlotCount];

        private readonly JellyView[] _views = new JellyView[JellyTray.SlotCount];
        private readonly Vector3[] _anchors = new Vector3[JellyTray.SlotCount];
        private BoardView _board;
        private JellySkin _skin;
        private float _jellySize;
        private float _pickRadius;

        public float JellySize => _jellySize;

        // Lays the three slots out evenly across the area.
        public void Build(Rect area, BoardView board, JellySkin skin)
        {
            _board = board;
            _skin = skin;

            float slotWidth = area.width / JellyTray.SlotCount;
            _jellySize = Mathf.Min(slotWidth * 0.72f, area.height * 0.8f);
            _pickRadius = slotWidth * 0.5f;

            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                _anchors[slot] = new Vector3(area.xMin + slotWidth * (slot + 0.5f), area.center.y, 0f);

                SpriteRenderer background = _slotBackgrounds[slot];
                background.sprite = skin.CellInset;
                background.drawMode = SpriteDrawMode.Sliced;
                background.size = Vector2.one * _jellySize * 1.2f;
                background.color = skin.CellColor;
                background.sortingOrder = BoardView.CellOrder;
                background.transform.position = _anchors[slot];
            }
        }

        // Shows the tray's jellies, popping in the ones not already shown.
        public void Show(JellyTray tray)
        {
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                if (!tray.HasJelly(slot) || _views[slot] != null)
                {
                    continue;
                }

                SlotJelly jelly = tray.Get(slot);
                JellyView view = _board.Spawn(jelly.Jelly, _jellySize);
                view.SetHidden(jelly.Hidden);
                view.SetSortingOrder(BoardView.JellyOrder);
                view.transform.position = _anchors[slot];
                view.transform.localScale = Vector3.zero;
                view.transform.DOScale(1f, _skin.TrayPopSeconds).SetEase(Ease.OutBack).SetDelay(slot * 0.06f)
                    .SetLink(view.gameObject);
                _views[slot] = view;
            }
        }

        // Fresh Tray: the shown jellies shrink away and the tray's new ones pop in where they were.
        public void Replace(JellyTray tray)
        {
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                JellyView old = _views[slot];
                if (old == null)
                {
                    continue;
                }

                _views[slot] = null;
                old.transform.DOKill();
                old.transform.DOScale(0f, _skin.TrayPopSeconds * 0.5f).SetEase(Ease.InBack)
                    .OnComplete(() => _board.Release(old))
                    .SetLink(old.gameObject);
            }

            Show(tray);
        }

        // Hint: the jelly in this slot bounces to draw the eye.
        public void Nudge(int slot)
        {
            JellyView view = _views[slot];
            if (view == null)
            {
                return;
            }

            view.transform.DOComplete();
            view.transform.DOPunchScale(Vector3.one * 0.25f, 0.6f, 6, 0.6f).SetLoops(2).SetLink(view.gameObject);
        }

        // Where the jelly in this slot rests.
        public Vector3 SlotPosition(int slot) => _anchors[slot];

        // The slot holding a jelly under this world point, or -1.
        public int SlotAt(Vector2 world)
        {
            int best = -1;
            float bestDistance = _pickRadius;
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                if (_views[slot] == null)
                {
                    continue;
                }

                float distance = Vector2.Distance(world, _anchors[slot]);
                if (distance < bestDistance)
                {
                    best = slot;
                    bestDistance = distance;
                }
            }

            return best;
        }

        // Takes the view out of the tray for dragging.
        public JellyView Lift(int slot)
        {
            JellyView view = _views[slot];
            _views[slot] = null;
            view.transform.DOKill();
            view.transform.localScale = Vector3.one;
            view.SetSortingOrder(BoardView.DraggedOrder);
            return view;
        }

        // Puts a dragged view back in its slot.
        public void Return(int slot, JellyView view)
        {
            _views[slot] = view;
            view.SetSortingOrder(BoardView.JellyOrder);
            view.transform.DOKill();
            DOTween.Sequence()
                .Append(view.transform.DOMove(_anchors[slot], _skin.ReturnSeconds).SetEase(Ease.OutQuad))
                .Join(view.Settle(_skin.ReturnSeconds))
                .Append(view.Squash(_skin.FallSquash, _skin.SquashSeconds))
                .SetTarget(view.transform)
                .SetLink(view.gameObject);
            view.ResizeTo(_jellySize, _skin.ReturnSeconds);
        }
    }
}
