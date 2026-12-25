using System;
using DG.Tweening;
using MergingBlocks.Core.Model;
using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // Each quarter mask draws one continuous surface, with a shadow under the whole jelly.
    // The material shapes the reflections. Skins without a material use a shine sprite.
    //
    // The tween methods update the view's idea of the jelly as soon as they are called, not when the
    // tween plays. A move's animation is built in order up front, so each call sees the state the
    // previous ones left.
    //
    // A frozen jelly gets a sheet of ice over it (SetIce, Crack). A hidden jelly wears the skin's
    // cover art (or, without it, grey pieces and a question mark) until Reveal shows its colors.
    public sealed class JellyView : MonoBehaviour
    {
        private static readonly int PieceSizeId = Shader.PropertyToID("_PieceSize");
        private static readonly int KittenId = Shader.PropertyToID("_Kitten");
        private MaterialPropertyBlock _pieceProperties;

        private const int ShadowOrder = 0;
        private const int BaseOrder = 1;
        private const int PieceOrder = 2;
        private const int ShineOrder = 3;
        private const int IceOrder = 4;
        private const int MarkOrder = 5;
        private const int CoverOrder = 5;

        [SerializeField] private SpriteRenderer _base;
        [SerializeField] private SpriteRenderer[] _pieces = new SpriteRenderer[Quarters.Count];

        private readonly JellyColor[] _pieceColors = new JellyColor[Quarters.Count];
        private SpriteRenderer[] _shines;
        private SpriteRenderer _shadow;
        private SpriteRenderer _ice;
        private SpriteRenderer _cover;
        private TextMeshPro _mark;
        private JellySkin _skin;
        // Holds everything drawn, so it can squash without moving or resizing the jelly itself.
        private Transform _body;
        private float _size;
        private float _alpha = 1f;
        private Tween _resize;

        // 0 resting on the board, 1 held above it: only the shadow shows the difference.
        private float _lift;
        private int _iceLayers;

        // 0 while revealed, 1 while hidden; in between while revealing.
        private float _hiddenAmount;

        public Jelly Jelly { get; private set; }
        public float Size => _size;
        public bool IsHidden => _hiddenAmount > 0f;

        public void Init(JellySkin skin)
        {
            _skin = skin;
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _base.transform.SetParent(_body, false);
            _base.sprite = skin.JellyBody;
            _base.drawMode = SpriteDrawMode.Sliced;

            _shadow = CreateRenderer("Shadow", _body, skin.Shadow);
            _shadow.gameObject.SetActive(skin.Shadow != null);

            _shines = new SpriteRenderer[_pieces.Length];
            for (int i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].transform.SetParent(_body, false);
                _pieces[i].sprite = skin.JellyBody;
                _pieces[i].drawMode = SpriteDrawMode.Sliced;
                if (skin.JellyMaterial != null)
                {
                    _pieces[i].sharedMaterial = skin.JellyMaterial;
                }
                _shines[i] = CreateRenderer("Shine", _pieces[i].transform, skin.JellyShine);
                _shines[i].gameObject.SetActive(skin.JellyShine != null && skin.JellyMaterial == null);
            }

            _ice = CreateRenderer("Ice", _body, skin.IceOverlay);
            _ice.gameObject.SetActive(false);

            // With cover art a hidden jelly wears it; without, it falls back to grey pieces and a mark.
            if (skin.HiddenOverlay != null)
            {
                // Drawn whole and scaled to fit, not 9-sliced: the cover is one picture (question marks
                // and all) with no slice borders, so it must keep its proportions at every jelly size.
                _cover = CreateRenderer("Hidden Cover", _body, skin.HiddenOverlay);
                _cover.drawMode = SpriteDrawMode.Simple;
                _cover.gameObject.SetActive(false);
            }
        }

        // Made on first use: most jellies are never hidden.
        private TextMeshPro Mark()
        {
            if (_mark != null)
            {
                return _mark;
            }

            GameObject child = new GameObject("Hidden Mark");
            child.transform.SetParent(_body, false);
            _mark = child.AddComponent<TextMeshPro>();
            if (_skin.HiddenMarkFont != null)
            {
                _mark.font = _skin.HiddenMarkFont;
            }

            _mark.text = "?";
            _mark.alignment = TextAlignmentOptions.Center;
            _mark.textWrappingMode = TextWrappingModes.NoWrap;
            _mark.sortingOrder = _base.sortingOrder - BaseOrder + MarkOrder;
            return _mark;
        }

        private static SpriteRenderer CreateRenderer(string name, Transform parent, Sprite sprite)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            return renderer;
        }

        // Shows the jelly at once, at the given width in world units, stopping anything it was playing.
        public void Show(Jelly jelly, float size)
        {
            DOTween.Kill(this);
            transform.DOKill();
            transform.localScale = Vector3.one;
            SetShape(Vector3.one);
            transform.localRotation = Quaternion.identity;
            _lift = 0f;
            _base.transform.localScale = Vector3.one;
            Jelly = jelly;
            _size = size;
            _iceLayers = 0;
            _ice.transform.DOKill();
            _ice.transform.localScale = Vector3.one;
            _hiddenAmount = 0f;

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
            _resize?.Kill();
            _resize = DOTween.To(() => _size, value =>
            {
                _size = value;
                Layout();
            }, size, seconds).SetTarget(this).SetLink(gameObject);
            return _resize;
        }

        // At once, dropping any resize still running. A quick flick can drop a jelly before it has
        // grown to board size, and the move's tweens are built from the size it has at that moment.
        public void SetSize(float size)
        {
            _resize?.Kill();
            _resize = null;
            _size = size;
            Layout();
        }

        public void SetLift(float lift)
        {
            _lift = lift;
            PlaceShadow();
        }

        // Comes back down level: the shadow closes in and any lean straightens out.
        // Not linked to the object, so it can be nested in a move's sequence.
        public Tween Settle(float seconds)
        {
            return DOTween.Sequence()
                .Join(DOTween.To(() => _lift, SetLift, 0f, seconds).SetEase(Ease.InQuad))
                .Join(transform.DOLocalRotate(Vector3.zero, seconds * 0.6f).SetEase(Ease.OutQuad));
        }

        private void PlaceShadow()
        {
            float drop = _skin.ShadowDrop + _skin.HeldShadowDrop * _lift;
            _shadow.transform.localPosition = new Vector3(0f, -_size * drop, 0f);
        }

        public void SetSortingOrder(int order)
        {
            _shadow.sortingOrder = order + ShadowOrder;
            _base.sortingOrder = order + BaseOrder;
            for (int i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].sortingOrder = order + PieceOrder;
                _shines[i].sortingOrder = order + ShineOrder;
            }

            _ice.sortingOrder = order + IceOrder;
            if (_cover != null)
            {
                _cover.sortingOrder = order + CoverOrder;
            }

            if (_mark != null)
            {
                _mark.sortingOrder = order + MarkOrder;
            }
        }

        // Freezes the jelly under this many layers of ice at once (0 for none).
        public void SetIce(int layers)
        {
            _iceLayers = layers;
            Layout();
        }

        // One layer of ice breaks: the ice jolts and thins, or is gone at once when it was the last. The
        // pieces that fly off are the feedback layer's.
        public Tween Crack(int layersLeft)
        {
            _iceLayers = layersLeft;
            Transform ice = _ice.transform;
            float seconds = _skin.CrackSeconds;
            if (layersLeft > 0)
            {
                Color thinner = WithAlpha(_skin.IceColor(layersLeft));
                return DOTween.Sequence()
                    .Append(ice.DOPunchScale(Vector3.one * 0.12f, seconds, 8, 0.6f))
                    .Join(DOTween.To(() => _ice.color, value => _ice.color = value, thinner, seconds))
                    .SetTarget(this);
            }

            return DOTween.Sequence()
                .AppendCallback(() =>
                {
                    _ice.gameObject.SetActive(false);
                    RefreshFaces();
                })
                .AppendInterval(seconds)
                .SetTarget(this);
        }

        // Shows the shape but not the colors.
        public void SetHidden(bool hidden)
        {
            _hiddenAmount = hidden ? 1f : 0f;
            Layout();
        }

        // The cover comes off at once (the feedback layer throws it clear); without cover art, the grey
        // and question mark fade into the real colors. It leaves the jelly's scale
        // alone: a reveal plays during the landing squash, and a punch of its own would settle back on
        // the scale it started from - the drop's tall stretch - leaving the jelly stuck tall and thin.
        public Tween Reveal()
        {
            if (!IsHidden)
            {
                return DOTween.Sequence();
            }

            // A move is built up front, so by the time this plays, Blast and ExpandTo have already
            // moved the view's idea of the jelly on to what is left after the chain. A full Layout here
            // would skip every piece that is about to blast (leaving it grey as it pops) and snap the
            // rest to their expanded size early. So the reveal recolors only the pieces the jelly
            // has now, as it lands, and leaves their shapes to the other tweens.
            JellyColor[] landed = (JellyColor[])_pieceColors.Clone();
            float seconds = _skin.RevealSeconds;
            if (_cover != null)
            {
                return DOTween.Sequence()
                    .AppendCallback(() =>
                    {
                        _hiddenAmount = 0f;
                        TintPieces(landed);
                        LayoutMark(InnerSize);
                    })
                    .AppendInterval(seconds)
                    .SetTarget(this);
            }

            return DOTween.Sequence()
                .Append(DOTween.To(() => _hiddenAmount, value =>
                {
                    _hiddenAmount = value;
                    TintPieces(landed);
                    LayoutMark(InnerSize);
                }, 0f, seconds).SetEase(Ease.OutQuad))
                .SetTarget(this);
        }

        // Colors each piece by its color in `colors` (by piece index), greyed by how hidden it is.
        private void TintPieces(JellyColor[] colors)
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                if (colors[i].IsNone)
                {
                    continue;
                }

                Color color = Color.Lerp(_skin.ColorOf(colors[i]), _skin.HiddenColor, _hiddenAmount);
                _pieces[i].color = WithAlpha(color);
                if (!IsHidden) SetGaze(_pieces[i], Vector2.zero, 0f);
            }
        }

        // For the ghost preview on the board.
        public void SetAlpha(float alpha)
        {
            _alpha = alpha;
            Layout();
        }

        // Retire the colour when building the move, but leave its sprite visible until
        // the shared surface takes over at playback. Show resets it when the view is reused.
        public SpriteRenderer TakeForJoin(JellyColor color)
        {
            int index = IndexOf(color);
            _pieceColors[index] = JellyColor.None;
            return _pieces[index];
        }

        // The piece of this color reaches toward the pieces it matched (`toward`, in cells: one unit
        // per matching side, zero when it has none), then pops away. Matched pieces on both sides of a
        // seam stretch into each other, so the match reads as one shape merging before it bursts.
        public Tween Blast(JellyColor color, Vector2 toward)
        {
            int index = IndexOf(color);
            if (index < 0)
            {
                return DOTween.Sequence();
            }

            _pieceColors[index] = JellyColor.None;
            Transform piece = _pieces[index].transform;
            float seconds = _skin.BlastSeconds;
            float reach = _skin.MergeStretch;

            // Longer along the pull, a little thinner across it, and shifted toward the seam.
            Vector2 pull = Vector2.ClampMagnitude(toward, 1f);
            Vector3 stretched = new Vector3(
                1f + reach * Mathf.Abs(pull.x) - reach * 0.4f * Mathf.Abs(pull.y),
                1f + reach * Mathf.Abs(pull.y) - reach * 0.4f * Mathf.Abs(pull.x),
                1f);
            if (pull == Vector2.zero)
            {
                stretched = Vector3.one * (1f + reach * 0.6f);
            }

            Vector3 shift = (Vector3)(pull * _size * reach * 0.5f);
            return DOTween.Sequence()
                .Append(piece.DOScale(stretched, seconds * 0.45f).SetEase(Ease.InOutQuad))
                .Join(piece.DOBlendableLocalMoveBy(shift, seconds * 0.45f).SetEase(Ease.InOutQuad))
                .Append(piece.DOScale(0f, seconds * 0.55f).SetEase(Ease.InBack))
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
                sequence.Join(DOTween.To(() => renderer.size, value => SetPieceSize(index, value), size,
                    _skin.ExpandSeconds).SetEase(Ease.OutBack));
            }

            return sequence;
        }

        // Flattens and widens, then wobbles back: a landing. A negative amount makes it tall and thin.
        // The bottom edge stays where it is, so the weight goes down into what it stands on.
        // `below` is how much the jellies under it flatten at the same time, together: it sinks with them,
        // so a stack closes up as one piece instead of opening gaps.
        // Not linked to the object, so it can be nested in a move's sequence.
        public Tween Squash(float amount, float seconds, float below = 0f)
        {
            float sink = below > 0f && amount > 0f ? below / amount : 0f;
            return DOTween.Sequence()
                .Append(ShapeTo(new Vector3(1f + amount, 1f - amount, 1f), seconds * 0.25f, sink).SetEase(Ease.OutQuad))
                .Append(ShapeTo(Vector3.one, seconds * 0.75f, sink).SetEase(Ease.OutElastic, 1.1f, 0.35f));
        }

        // Grows tall and thin over the whole time: falling fast.
        public Tween Stretch(float amount, float seconds) =>
            ShapeTo(new Vector3(1f - amount, 1f + amount, 1f), seconds).SetEase(Ease.InQuad);

        private Tween ShapeTo(Vector3 shape, float seconds, float sink = 0f) =>
            DOTween.To(() => _body.localScale, value => SetShape(value, sink), shape, seconds);

        private void SetShape(Vector3 shape, float sink = 0f)
        {
            _body.localScale = shape;
            float grown = shape.y - 1f;
            _body.localPosition = new Vector3(0f, (grown * 0.5f + Mathf.Min(0f, grown) * sink) * InnerSize, 0f);
        }

        // Where the piece of this color is now, for effects; false when the jelly has no such piece.
        public bool TryGetPiece(JellyColor color, out Transform piece)
        {
            int index = IndexOf(color);
            piece = index >= 0 ? _pieces[index].transform : null;
            return piece != null;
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

            // The shadow sits a little below the jelly, as if lit from above.
            float margin = _skin.ShadowMargin;
            _shadow.size = new Vector2(inner + margin * 2f, inner + margin * 2f);
            PlaceShadow();
            _shadow.color = WithAlpha(_skin.ShadowColor);
            LayoutIce(inner);
            LayoutMark(inner);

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
                Color color = Color.Lerp(_skin.ColorOf(pieces[p].Color), _skin.HiddenColor, _hiddenAmount);
                renderer.color = WithAlpha(color);
                PieceRect(pieces[p].Quarters, out Vector2 center, out Vector2 size);
                renderer.transform.localPosition = center;
                _shines[index].color = WithAlpha(new Color(1f, 1f, 1f, _skin.ShineAlpha));
                SetPieceSize(index, size);
            }
        }

        private void LayoutIce(float inner)
        {
            bool frozen = _iceLayers > 0;
            _ice.gameObject.SetActive(frozen);
            if (!frozen)
            {
                return;
            }

            float size = inner + _size * _skin.IceOverhang * 2f;
            _ice.size = new Vector2(size, size);
            _ice.color = WithAlpha(_skin.IceColor(_iceLayers));
        }

        private void LayoutMark(float inner)
        {
            if (_cover != null)
            {
                bool covered = _hiddenAmount > 0f;
                _cover.gameObject.SetActive(covered);
                if (covered)
                {
                    Vector2 art = _cover.sprite.bounds.size;
                    _cover.transform.localScale = new Vector3(inner / Mathf.Max(0.0001f, art.x),
                        inner / Mathf.Max(0.0001f, art.y), 1f);
                    _cover.color = WithAlpha(new Color(1f, 1f, 1f, _hiddenAmount));
                }

                return;
            }

            if (_hiddenAmount <= 0f)
            {
                if (_mark != null)
                {
                    _mark.gameObject.SetActive(false);
                }

                return;
            }

            TextMeshPro mark = Mark();
            mark.gameObject.SetActive(true);
            mark.rectTransform.sizeDelta = new Vector2(inner, inner);

            // TextMesh Pro's world text is about a tenth of a unit tall per point of font size.
            mark.fontSize = inner * _skin.HiddenMarkSize * 10f;
            Color color = _skin.HiddenMarkColor;
            color.a *= _hiddenAmount;
            mark.color = WithAlpha(color);
        }

        // Use the displayed ice, not the precomputed state at the end of the move.
        private float FaceScale => _alpha < 1f || IsHidden || _ice.gameObject.activeSelf
            ? 0f : 1f / Mathf.Max(InnerSize, 0.001f);

        private void RefreshFaces()
        {
            foreach (SpriteRenderer piece in _pieces)
                if (piece.gameObject.activeSelf) SetGaze(piece, Vector2.zero, 0f);
        }

        // One candidate per cell. Kittens stay dot-eyed. Prefer wide faces with room to look around.
        internal SpriteRenderer Watcher()
        {
            if (_skin.JellyMaterial == null || IsHidden || _iceLayers > 0) return null;
            SpriteRenderer best = null;
            for (int i = 0; i < _pieces.Length; i++)
            {
                SpriteRenderer piece = _pieces[i];
                if (_pieceColors[i].IsNone || Mathf.Max(piece.size.x, piece.size.y) < InnerSize * 0.75f)
                    continue;
                if (best == null || piece.size.x >= best.size.x)
                    best = piece;
            }
            return best;
        }

        internal void SetGaze(SpriteRenderer piece, Vector2 direction, float openness)
        {
            if (_skin.JellyMaterial == null) return;
            piece.GetPropertyBlock(_pieceProperties);
            _pieceProperties.SetVector(KittenId, new Vector4(direction.x, direction.y, openness, FaceScale));
            piece.SetPropertyBlock(_pieceProperties);
        }

        private void SetPieceSize(int index, Vector2 size)
        {
            _pieces[index].size = size;
            _shines[index].size = size;

            if (_skin.JellyMaterial != null)
            {
                // Reuse the block and preserve SpriteRenderer properties. No per-piece material instances.
                _pieceProperties ??= new MaterialPropertyBlock();
                _pieces[index].GetPropertyBlock(_pieceProperties);
                // Each half or quarter tells the shader which edges meet another color.
                Vector3 offset = _pieces[index].transform.localPosition * (4f / Mathf.Max(InnerSize, 0.001f));
                _pieceProperties.SetVector(PieceSizeId, new Vector4(size.x, size.y, offset.x, offset.y));
                _pieceProperties.SetVector(KittenId, new Vector4(0f, 0f, 0f, FaceScale));
                _pieces[index].SetPropertyBlock(_pieceProperties);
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
