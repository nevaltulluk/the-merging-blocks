using System;
using DG.Tweening;
using MergingBlocks.Core.Model;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // Draws one jelly: a soft base and one rounded rectangle per color piece. Pieces are laid out from
    // the jelly's quarter masks, so a 2x1 piece is one wide shape, not two squares.
    //
    // The tween methods update the view's idea of the jelly as soon as they are called, not when the
    // tween plays. A move's animation is built in order up front, so each call sees the state the
    // previous ones left.
    public sealed class JellyView : MonoBehaviour
    {
        private const int BaseOrder = 0;
        private const int PieceOrder = 1;

        [SerializeField] private SpriteRenderer _base;
        [SerializeField] private SpriteRenderer[] _pieces = new SpriteRenderer[Quarters.Count];

        private readonly JellyColor[] _pieceColors = new JellyColor[Quarters.Count];
        private JellySkin _skin;
        private float _size;
        private float _alpha = 1f;

        public Jelly Jelly { get; private set; }
        public float Size => _size;

        public void Init(JellySkin skin)
        {
            _skin = skin;
            _base.sprite = skin.RoundedSquare;
            _base.drawMode = SpriteDrawMode.Sliced;
            foreach (SpriteRenderer piece in _pieces)
            {
                piece.sprite = skin.RoundedSquare;
                piece.drawMode = SpriteDrawMode.Sliced;
            }
        }

        // Shows the jelly at once, at the given width in world units, stopping anything it was playing.
        public void Show(Jelly jelly, float size)
        {
            DOTween.Kill(this);
            transform.DOKill();
            transform.localScale = Vector3.one;
            _base.transform.localScale = Vector3.one;
            Jelly = jelly;
            _size = size;

            Span<Piece> pieces = stackalloc Piece[Quarters.Count];
            int count = jelly.CopyPieces(pieces);
            for (int i = 0; i < _pieces.Length; i++)
            {
                SpriteRenderer renderer = _pieces[i];
                renderer.transform.DOKill();
                renderer.transform.localScale = Vector3.one;
                renderer.gameObject.SetActive(i < count);
                _pieceColors[i] = i < count ? pieces[i].Color : JellyColor.None;
            }

            Layout();
        }

        // Resizes in place, keeping the jelly (used when it moves between the tray and the board).
        public Tween ResizeTo(float size, float seconds)
        {
            return DOTween.To(() => _size, value =>
            {
                _size = value;
                Layout();
            }, size, seconds).SetTarget(this);
        }

        public void SetSortingOrder(int order)
        {
            _base.sortingOrder = order + BaseOrder;
            foreach (SpriteRenderer piece in _pieces)
            {
                piece.sortingOrder = order + PieceOrder;
            }
        }

        // For the ghost preview on the board.
        public void SetAlpha(float alpha)
        {
            _alpha = alpha;
            Layout();
        }

        // The piece of this color swells, then pops away.
        public Tween Blast(JellyColor color)
        {
            int index = IndexOf(color);
            if (index < 0)
            {
                return DOTween.Sequence();
            }

            _pieceColors[index] = JellyColor.None;
            Transform piece = _pieces[index].transform;
            float seconds = _skin.BlastSeconds;
            return DOTween.Sequence()
                .Append(piece.DOScale(1.18f, seconds * 0.4f).SetEase(Ease.OutQuad))
                .Append(piece.DOScale(0f, seconds * 0.6f).SetEase(Ease.InBack))
                .SetTarget(this);
        }

        // The remaining pieces grow into the holes, ending as `after`.
        public Tween ExpandTo(Jelly after)
        {
            Jelly = after;
            Sequence sequence = DOTween.Sequence().SetTarget(this);
            Span<Piece> pieces = stackalloc Piece[Quarters.Count];
            int count = after.CopyPieces(pieces);
            for (int p = 0; p < count; p++)
            {
                int index = IndexOf(pieces[p].Color);
                if (index < 0)
                {
                    continue;
                }

                SpriteRenderer renderer = _pieces[index];
                PieceRect(pieces[p].Quarters, out Vector2 center, out Vector2 size);
                sequence.Join(renderer.transform.DOLocalMove(center, _skin.ExpandSeconds).SetEase(Ease.OutBack));
                sequence.Join(DOTween.To(() => renderer.size, value => renderer.size = value, size, _skin.ExpandSeconds)
                    .SetEase(Ease.OutBack));
            }

            return sequence;
        }

        // The whole jelly goes (its last piece has just blasted).
        public Tween Vanish()
        {
            Jelly = Jelly.Empty;
            return transform.DOScale(0f, _skin.BlastSeconds * 0.5f).SetEase(Ease.InBack);
        }

        private float InnerSize => _size * (1f - 2f * _skin.JellyPadding);

        // Places the base and every live piece for the current jelly, size and alpha.
        private void Layout()
        {
            float inner = InnerSize;
            _base.size = new Vector2(inner, inner);
            _base.color = WithAlpha(_skin.JellyBaseColor);

            Span<Piece> pieces = stackalloc Piece[Quarters.Count];
            int count = Jelly.CopyPieces(pieces);
            for (int p = 0; p < count; p++)
            {
                int index = IndexOf(pieces[p].Color);
                if (index < 0)
                {
                    continue;
                }

                SpriteRenderer renderer = _pieces[index];
                renderer.color = WithAlpha(_skin.ColorOf(pieces[p].Color));
                PieceRect(pieces[p].Quarters, out Vector2 center, out Vector2 size);
                renderer.transform.localPosition = center;
                renderer.size = size;
            }
        }

        private int IndexOf(JellyColor color)
        {
            for (int i = 0; i < _pieceColors.Length; i++)
            {
                if (!color.IsNone && _pieceColors[i] == color)
                {
                    return i;
                }
            }

            return -1;
        }

        // Where a piece sits inside the jelly: the quarters it covers, inset by the gap.
        private void PieceRect(QuarterMask mask, out Vector2 center, out Vector2 size)
        {
            float inner = InnerSize;
            float half = inner * 0.5f;
            float gap = _size * _skin.PieceGap;

            int left = (mask & QuarterMask.Left) != 0 ? 0 : 1;
            int right = (mask & QuarterMask.Right) != 0 ? 2 : 1;
            int bottom = (mask & QuarterMask.Bottom) != 0 ? 0 : 1;
            int top = (mask & QuarterMask.Top) != 0 ? 2 : 1;

            center = new Vector2(-inner * 0.5f + (left + right) * 0.5f * half, -inner * 0.5f + (bottom + top) * 0.5f * half);
            size = new Vector2(Mathf.Max(0.01f, (right - left) * half - gap), Mathf.Max(0.01f, (top - bottom) * half - gap));
        }

        private Color WithAlpha(Color color)
        {
            color.a *= _alpha;
            return color;
        }
    }
}
