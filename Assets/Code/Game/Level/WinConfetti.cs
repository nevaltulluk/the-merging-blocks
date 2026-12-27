using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Level
{
    // One UI mesh behind the kitten and all the labels. Only exists during a win.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WinConfetti : Graphic
    {
        private static readonly Color32[] Colors =
        {
            new Color32(255, 213, 62, 255), new Color32(255, 83, 103, 255),
            new Color32(112, 240, 76, 255), new Color32(67, 207, 255, 255),
            new Color32(210, 136, 255, 255), new Color32(255, 243, 154, 255)
        };

        private struct Piece
        {
            public float Delay, RiseTime, Height, Reach, Phase, Spin, Size;
            public Color32 Tint;
        }

        private readonly Piece[] _pieces = new Piece[72];
        private float _time;

        public static void Burst(RectTransform card, RectTransform mascot)
        {
            var layer = new GameObject("Win Confetti", typeof(RectTransform));
            layer.layer = card.gameObject.layer;
            var rect = (RectTransform)layer.transform;
            rect.SetParent(card, false);
            rect.SetAsFirstSibling();
            rect.sizeDelta = card.rect.size;
            rect.anchoredPosition = mascot.anchoredPosition;
            var confetti = layer.AddComponent<WinConfetti>();
            confetti.raycastTarget = false;
            confetti.Launch();
        }

        private void Launch()
        {
            // Local randomness keeps the celebration independent of the next level's rolls.
            var random = new System.Random();
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (int i = 0; i < _pieces.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                // Most pieces frame the kitten. A few clear the banner at the top.
                bool high = i % 10 < 2;
                float lift = Range(0f, 1f);
                _pieces[i] = new Piece
                {
                    Delay = Range(0f, 0.11f),
                    RiseTime = high ? 0.45f : 0.2f + 0.18f * lift,
                    Height = high ? Range(595f, 740f) : 105f + 280f * lift,
                    Reach = side * Range(high ? 0.23f : 0.42f, 1.03f),
                    Phase = Range(0f, Mathf.PI * 2f),
                    Spin = side * Range(3f, 9f),
                    Size = Range(10f, 18f),
                    Tint = Colors[random.Next(Colors.Length)]
                };
            }
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_time >= 2f)
            {
                Destroy(gameObject);
                return;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = rectTransform.rect.width * 0.5f;
            foreach (Piece piece in _pieces)
            {
                float t = _time - piece.Delay;
                if (t <= 0f)
                {
                    continue;
                }

                // A quick throw, then air resistance slows the paper as it flutters down.
                float rise = Mathf.Min(t / piece.RiseTime, 1f);
                float fall = Mathf.Max(0f, t - piece.RiseTime);
                float y = -100f + piece.Height * rise * (2f - rise) - 1000f * fall * fall / (1f + 0.6f * fall);
                // Let the inner pieces drift out of the way of the score and reward.
                float spread = Mathf.Lerp(Mathf.Abs(piece.Reach), 0.91f, 0.6f * fall * fall);
                float x = Mathf.Sign(piece.Reach) * spread * radius * (1f - 0.75f * Mathf.Exp(-9f * t));
                x += 26f * Mathf.Sin(piece.Phase + t * 8f);
                float fade = Mathf.Clamp01((1.85f - t) / 0.35f);
                DrawPaper(mesh, new Vector2(x, y), piece, t, fade);
            }
        }

        private static void DrawPaper(VertexHelper mesh, Vector2 center, Piece piece, float t, float fade)
        {
            float angle = piece.Phase + piece.Spin * t;
            float flip = Mathf.Cos(piece.Phase + piece.Spin * t * 2.1f);
            Vector2 along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * piece.Size;
            Vector2 across = new Vector2(-along.y, along.x) * (0.12f + 0.5f * Mathf.Abs(flip));
            Color tint = piece.Tint;
            if (flip < 0f)
            {
                tint *= 0.76f;
            }

            tint.a = fade;
            int start = mesh.currentVertCount;
            mesh.AddVert(center - along - across, tint, Vector2.zero);
            mesh.AddVert(center - along + across, tint, Vector2.zero);
            mesh.AddVert(center + along + across, tint, Vector2.zero);
            mesh.AddVert(center + along - across, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
