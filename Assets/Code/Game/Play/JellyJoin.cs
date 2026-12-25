using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // One pooled effect per connected colour. Pairs use the original seam animation.
    // Larger shapes use adjacent tiles so shader cost stays local, even for long chains.
    internal sealed class JellyJoin
    {
        public const float Snap = 0.72f;
        private const float Span = 2.24f;
        private readonly SpriteRenderer _skin;
        private readonly Transform _groupRoot;
        private readonly List<SpriteRenderer> _tiles = new List<SpriteRenderer>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly Vector4[] _neighbours = new Vector4[9];
        private static readonly int Boxes = Shader.PropertyToID("_Boxes");
        private static readonly int BoxCount = Shader.PropertyToID("_BoxCount");
        private readonly SpriteRenderer[] _drops = new SpriteRenderer[6];
        private readonly Material _surface;
        private readonly Material _bead;
        private readonly Sprite _quad;
        private static readonly int Phase = Shader.PropertyToID("_Phase");
        private static readonly int LobeA = Shader.PropertyToID("_LobeA");
        private static readonly int LobeB = Shader.PropertyToID("_LobeB");

        public JellyJoin(Transform parent, Shader shader)
        {
            _surface = new Material(shader);
            _bead = new Material(shader);
            _bead.SetFloat(Phase, -1f);
            _quad = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                Vector2.one * 0.5f, 1f, 0, SpriteMeshType.FullRect);
            _skin = Create("Jelly contact", parent, _surface);
            _groupRoot = new GameObject("Jelly group").transform;
            _groupRoot.SetParent(parent, false);
            for (int i = 0; i < _drops.Length; i++)
                _drops[i] = Create("Jelly chunk", parent, _bead);
        }

        private SpriteRenderer Create(string name, Transform parent, Material material)
        {
            var sprite = new GameObject(name).AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(parent, false);
            sprite.sprite = _quad;
            sprite.sharedMaterial = material;
            sprite.sortingOrder = BoardView.JellyOrder + 8;
            sprite.enabled = false;
            return sprite;
        }

        // The views can still be in the tray or several rows away when the move is built.
        // Read the rendered rectangles only once they have landed and finished any reveal.
        public Tween Play(SpriteRenderer[] pieces, float cell, float seconds, float expandSeconds, int round,
            System.Action<Vector3> pop)
        {
            Vector3 contact = default;
            Color color = default;
            bool vertical = false;
            // Later links throw bigger chunks further.
            float power = 1f + 0.16f * Mathf.Min(round, 4);
            Sequence join = DOTween.Sequence();
            join.AppendCallback(() =>
            {
                _surface.SetFloat(Phase, 0f);
                color = pieces[0].color;
                if (pieces.Length == 2)
                    contact = ShowPair(pieces[0], pieces[1], cell, out vertical);
                else
                    contact = ShowGroup(pieces, cell, out vertical);
                foreach (var piece in pieces) piece.gameObject.SetActive(false);
            });
            join.Append(DOVirtual.Float(0, 1, seconds * Snap, t =>
            {
                _surface.SetFloat(Phase, t);
                if (pieces.Length > 2)
                {
                    // Gather the last bit into a bead. A scaled-down L or T would still
                    // look rigid for the last frame just before it breaks apart.
                    float squeeze = Mathf.InverseLerp(0.68f, 0.98f, t);
                    _groupRoot.localScale = Vector3.one * Mathf.SmoothStep(1f, 0.01f, squeeze);
                    if (t > 0.76f)
                    {
                        float diameter = Mathf.SmoothStep(0f, 0.49f, Mathf.InverseLerp(0.76f, 0.89f, t));
                        diameter *= Mathf.SmoothStep(1f, 0.69f, Mathf.InverseLerp(0.89f, 1f, t));
                        _skin.transform.localScale = Vector3.one * (cell * diameter);
                        _skin.enabled = true;
                    }
                }
            }).SetEase(Ease.Linear));
            join.AppendCallback(() =>
            {
                HideSurface();
                pop?.Invoke(contact);
                Scatter(contact, cell, vertical, 0f, power);
                foreach (var drop in _drops)
                {
                    drop.color = color;
                    drop.enabled = true;
                }
            });
            // Chunks fly across the seam while the surviving colours inflate into place.
            float flight = Mathf.Min(0.235f, seconds * (1f - Snap) + expandSeconds);
            join.Append(DOVirtual.Float(0, 1, flight,
                t => Scatter(contact, cell, vertical, t, power)).SetEase(Ease.Linear));
            join.AppendCallback(Hide);
            return join;
        }

        private Vector3 ShowPair(SpriteRenderer a, SpriteRenderer b, float cell, out bool vertical)
        {
            Vector3 delta = CellCenter(a) - CellCenter(b);
            vertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
            Vector3 seam = (CellCenter(a) + CellCenter(b)) * 0.5f;
            Vector3 lo = Vector3.Max(a.bounds.min, b.bounds.min);
            Vector3 hi = Vector3.Min(a.bounds.max, b.bounds.max);
            Vector3 contact = (lo + hi) * 0.5f;
            if (vertical) contact.y = seam.y;
            else contact.x = seam.x;
            _surface.SetVector(LobeA, RectFor(a, contact, cell));
            _surface.SetVector(LobeB, RectFor(b, contact, cell));
            _skin.sharedMaterial = _surface;
            _skin.color = a.color;
            _skin.transform.position = contact;
            _skin.transform.localScale = Vector3.one * (cell * Span);
            _skin.enabled = true;
            return contact;
        }

        private Vector3 ShowGroup(SpriteRenderer[] pieces, float cell, out bool vertical)
        {
            // Choose a point inside the jelly even on hollow or U-shaped matches.
            Bounds bounds = pieces[0].bounds;
            foreach (var piece in pieces) bounds.Encapsulate(piece.bounds);
            vertical = bounds.size.y > bounds.size.x;
            Vector3 contact = pieces[0].bounds.ClosestPoint(bounds.center);
            foreach (var piece in pieces)
            {
                Vector3 point = piece.bounds.ClosestPoint(bounds.center);
                if ((point - bounds.center).sqrMagnitude < (contact - bounds.center).sqrMagnitude)
                    contact = point;
            }

            _skin.sharedMaterial = _bead;
            _skin.transform.position = contact;
            _skin.color = pieces[0].color;
            _groupRoot.localScale = Vector3.one;
            _groupRoot.position = contact;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (i == _tiles.Count) _tiles.Add(Create("Jelly tile", _groupRoot, _surface));
                var tile = _tiles[i];
                Vector3 center = CellCenter(pieces[i]);
                tile.transform.position = center;
                tile.transform.localScale = Vector3.one * cell;
                tile.color = pieces[i].color;
                // Each cell contains at most one rectangle of this colour. Only the eight
                // neighbouring cells can contribute to the outline inside this tile.
                int count = 0;
                foreach (var other in pieces)
                {
                    Vector3 delta = CellCenter(other) - center;
                    if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) < 1.5f * cell)
                        _neighbours[count++] = RectFor(other, center, cell);
                }
                _properties.SetFloat(BoxCount, count);
                _properties.SetVectorArray(Boxes, _neighbours);
                tile.SetPropertyBlock(_properties);
                tile.enabled = true;
            }
            return contact;
        }

        // A piece hangs from its jelly's body, which shifts as it squashes; the jelly itself stays put.
        private static Vector3 CellCenter(SpriteRenderer piece) => piece.transform.parent.parent.position;

        private static Vector4 RectFor(SpriteRenderer piece, Vector3 origin, float cell)
        {
            Vector3 offset = (piece.transform.position - origin) / cell;
            Vector2 half = piece.size * (0.5f / cell);
            return new Vector4(offset.x, offset.y, half.x, half.y);
        }

        private void Scatter(Vector3 origin, float cell, bool vertical, float t, float power)
        {
            float travel = 1f - Mathf.Pow(1f - t, 2.6f);
            for (int i = 0; i < _drops.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float angle = (i / 2 - 1) * 0.65f + side * 0.14f;
                Vector3 ray = new Vector3(side * Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                if (!vertical) ray = new Vector3(ray.y, ray.x, 0f);
                float distance = i == 2 || i == 3 ? 0.80f : 0.54f + i * 0.032f;
                distance *= power;
                Transform bead = _drops[i].transform;
                bead.position = origin + cell * (ray * (distance * travel) + Vector3.up * (0.35f * travel - 0.52f * t * t));
                float diameter = (i == 2 || i == 5 ? 0.18f : i == 0 || i == 3 ? 0.12f : 0.085f);
                float width = cell * diameter * power * (1f - t * t);
                float stretch = 1f + 0.4f * (1f - travel);
                bead.localScale = new Vector3(width * stretch, width / stretch, 1f);
                bead.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg + side * 140f * travel);
            }
        }

        private void HideSurface()
        {
            if (_skin != null) _skin.enabled = false;
            foreach (var tile in _tiles)
                if (tile != null) tile.enabled = false;
        }

        public void Hide()
        {
            HideSurface();
            foreach (var drop in _drops)
                if (drop != null) drop.enabled = false;
        }

        public void Dispose()
        {
            Object.Destroy(_surface);
            Object.Destroy(_bead);
            Object.Destroy(_quad);
        }
    }
}
