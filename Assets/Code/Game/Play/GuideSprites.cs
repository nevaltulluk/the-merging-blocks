using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // The two drag guides drawn in code, so they need no art: a white rounded ring for the landing
    // cell (9-sliced, so it keeps its corners at any size) and a soft-edged fade for the drop beam.
    // The textures are made once; the ring's sprite is remade per board so its line width follows
    // the cell size.
    internal static class GuideSprites
    {
        private const int RingTexture = 64;
        private const float RingRadius = 16f;
        private const float RingWidth = 4f;
        private const int BeamTexture = 64;
        // Share of the beam's width, on each side, that fades out to its edge.
        private const float BeamEdgeSoftness = 0.3f;
        // Above 1 the fade toward the top speeds up, so the top half stays faint.
        private const float BeamTopFalloff = 1.8f;

        private static Texture2D _ring;
        private static Texture2D _beam;
        private static Sprite _beamSprite;

        // A ring whose line is `width` world units wide.
        public static Sprite Ring(float width)
        {
            if (_ring == null)
            {
                _ring = MakeRing();
            }

            float pixelsPerUnit = RingWidth / Mathf.Max(0.001f, width);
            float border = RingRadius + 2f;
            return Sprite.Create(_ring, new Rect(0, 0, RingTexture, RingTexture), new Vector2(0.5f, 0.5f),
                pixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        // One unit square, pivot at the top: soft on the left and right, strongest at the bottom and
        // fading out to nothing at the top. Scale it to the beam's width and height.
        public static Sprite Beam
        {
            get
            {
                if (_beamSprite == null)
                {
                    _beam = MakeBeam();
                    _beamSprite = Sprite.Create(_beam, new Rect(0, 0, BeamTexture, BeamTexture), new Vector2(0.5f, 1f), BeamTexture);
                }

                return _beamSprite;
            }
        }

        private static Texture2D MakeRing()
        {
            Texture2D texture = new Texture2D(RingTexture, RingTexture, TextureFormat.RGBA32, false)
            {
                name = "Landing Ring",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = RingTexture * 0.5f;
            Color32[] pixels = new Color32[RingTexture * RingTexture];
            for (int y = 0; y < RingTexture; y++)
            {
                for (int x = 0; x < RingTexture; x++)
                {
                    // Signed distance to a rounded square filling the texture: negative inside.
                    float px = Mathf.Abs(x + 0.5f - half) - (half - 0.5f - RingRadius);
                    float py = Mathf.Abs(y + 0.5f - half) - (half - 0.5f - RingRadius);
                    float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                    float distance = outside + Mathf.Min(Mathf.Max(px, py), 0f) - RingRadius;

                    float alpha = Mathf.Clamp01(0.5f - distance) * Mathf.Clamp01(0.5f + distance + RingWidth);
                    pixels[y * RingTexture + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D MakeBeam()
        {
            Texture2D texture = new Texture2D(BeamTexture, BeamTexture, TextureFormat.RGBA32, false)
            {
                name = "Drop Beam",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[BeamTexture * BeamTexture];
            for (int y = 0; y < BeamTexture; y++)
            {
                // y = 0 is the bottom row of the texture.
                float up = y / (BeamTexture - 1f);
                float vertical = Mathf.Pow(1f - up, BeamTopFalloff);
                for (int x = 0; x < BeamTexture; x++)
                {
                    // 0 at either edge, 1 across the middle.
                    float across = 1f - Mathf.Abs((x + 0.5f) / BeamTexture * 2f - 1f);
                    float side = Mathf.SmoothStep(0f, 1f, across / (2f * BeamEdgeSoftness));
                    pixels[y * BeamTexture + x] = new Color32(255, 255, 255, (byte)(vertical * side * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
