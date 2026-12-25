using MergingBlocks.Core.Model;
using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // Everything about how the board looks and moves, in one asset so the art and the timings can be
    // swapped or tuned without touching code. The model only knows color indices; this maps them to
    // real colors.
    [CreateAssetMenu(menuName = "Merging Blocks/Jelly Skin", fileName = "JellySkin")]
    public sealed class JellySkin : ScriptableObject
    {
        [Header("Art")]
        [Tooltip("A white, 9-sliced rounded square. Tinted per color, so it should be white.")]
        [SerializeField] private Sprite _roundedSquare;

        // The faked 3D look: a body with a baked bevel (tinted), an untinted gloss drawn over it, a soft
        // shadow under each jelly, and cells shaded to look sunk into the board.
        [Tooltip("Grayscale 9-sliced body with a baked bevel. Tinted per color.")]
        [SerializeField] private Sprite _jellyBody;

        [Tooltip("Optional shared material for the colored pieces; base, cells and shadows keep their own material.")]
        [SerializeField] private Material _jellyMaterial;

        [Tooltip("White gloss with alpha, drawn untinted over each piece.")]
        [SerializeField] private Sprite _jellyShine;

        [Tooltip("Soft blurred rounded square, 9-sliced, with a transparent margin around the shape.")]
        [SerializeField] private Sprite _shadow;

        [Tooltip("Margin around the shape in the shadow sprite, in pixels.")]
        [SerializeField] private float _shadowMarginPixels = 32f;

        [Tooltip("9-sliced sheet of ice drawn over a frozen jelly. Empty falls back to a tinted jelly body.")]
        [SerializeField] private Sprite _iceOverlay;

        [Tooltip("Cover drawn over a hidden jelly in place of its colors. Empty falls back to a grey jelly with a question mark.")]
        [SerializeField] private Sprite _hiddenOverlay;

        [Tooltip("Grayscale 9-sliced cell with a baked inner shadow. Tinted with the cell color.")]
        [SerializeField] private Sprite _cellInset;

        [Tooltip("Grayscale 9-sliced backplate with an opaque center. Tinted with the board color.")]
        [SerializeField] private Sprite _boardFrame;

        [Tooltip("Color index 1 is the first entry.")]
        [SerializeField] private Color[] _colors =
        {
            new Color(1.00f, 0.29f, 0.18f), // red
            new Color(0.17f, 0.55f, 0.98f), // blue
            new Color(0.42f, 0.95f, 0.11f), // green
            new Color(0.99f, 0.87f, 0.15f), // yellow
            new Color(0.64f, 0.30f, 0.98f), // purple
            new Color(1.00f, 0.56f, 0.10f), // orange
            new Color(0.10f, 0.86f, 0.93f), // cyan
            new Color(1.00f, 0.36f, 0.72f)  // pink
        };

        [SerializeField] private Color _boardColor = new Color(0.22f, 0.21f, 0.31f);
        [SerializeField] private Color _cellColor = new Color(0.16f, 0.15f, 0.22f);
        [SerializeField] private Color _highlightColor = new Color(1f, 1f, 1f, 0.18f);

        [Tooltip("Border drawn around the cell a dragged jelly would land on.")]
        [SerializeField] private Color _landingRingColor = Color.white;
        [Tooltip("Width of that border, as a fraction of a cell.")]
        [SerializeField, Range(0.005f, 0.1f)] private float _landingRingWidth = 0.03f;
        [Tooltip("Beam from the dragged jelly down to its landing cell; strongest at the bottom.")]
        [SerializeField] private Color _beamColor = new Color(1f, 1f, 1f, 0.22f);
        [SerializeField, Range(0.1f, 1f)] private float _beamWidth = 0.86f;
        [SerializeField] private Color _jellyBaseColor = new Color(0.07f, 0.06f, 0.11f, 0.6f);
        [SerializeField, Range(0f, 1f)] private float _ghostAlpha = 0.45f;
        [SerializeField] private Color _shadowColor = new Color(0f, 0f, 0f, 0.3f);
        [SerializeField, Range(0f, 1f)] private float _shineAlpha = 0.75f;

        [Header("Frozen jellies")]
        [Tooltip("Tint of the ice over a frozen jelly with one layer, multiplied over the ice art. Blue pushes the art bluer; white shows it as drawn.")]
        [SerializeField] private Color _iceColor = new Color(0.55f, 0.8f, 1f, 0.85f);
        [Tooltip("Extra opacity for each layer past the first.")]
        [SerializeField, Range(0f, 0.3f)] private float _iceAlphaPerLayer = 0.15f;
        [Tooltip("How far the ice reaches past the jelly, as a fraction of a cell.")]
        [SerializeField, Range(0f, 0.1f)] private float _iceOverhang = 0.02f;
        [SerializeField] private float _crackSeconds = 0.25f;

        [Header("Hidden jellies")]
        [Tooltip("Color of every piece of a jelly whose colors are not shown yet.")]
        [SerializeField] private Color _hiddenColor = new Color(0.55f, 0.56f, 0.64f);
        [SerializeField] private Color _hiddenMarkColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("Font for the question mark. Empty uses the TextMesh Pro default.")]
        [SerializeField] private TMP_FontAsset _hiddenMarkFont;
        [Tooltip("Height of the question mark as a fraction of the jelly.")]
        [SerializeField, Range(0.1f, 1f)] private float _hiddenMarkSize = 0.6f;
        [SerializeField] private float _revealSeconds = 0.2f;

        [Header("Shape (fractions of a cell)")]
        [SerializeField, Range(0f, 0.2f)] private float _cellPadding = 0.015f;
        [SerializeField, Range(0f, 0.2f)] private float _jellyPadding = 0.018f;
        [SerializeField, Range(0f, 0.2f)] private float _pieceGap = 0.018f;
        [SerializeField, Range(0f, 0.3f)] private float _shadowDrop = 0.025f;
        [SerializeField, Range(0f, 0.3f)] private float _boardPadding = 0.1f;

        [Header("Jelly fusion")]
        [SerializeField] private Shader _joinShader;
        [SerializeField, Min(0.1f)] private float _firstJoinSeconds = 0.32f;
        [Tooltip("Each further link of a chain fuses this much sooner, down to Blast Seconds.")]
        [SerializeField, Range(0f, 0.1f)] private float _joinSpeedUp = 0.03f;
        public Shader JoinShader => _joinShader;

        // The first link is slow enough to follow; the chain then gathers pace.
        public float JoinSeconds(int round) => Mathf.Max(_blastSeconds, _firstJoinSeconds - _joinSpeedUp * round);

        [Header("Holding a jelly")]
        [Tooltip("How long a picked up jelly takes to rise from the tray to above the finger.")]
        [SerializeField, Range(0f, 0.3f)] private float _liftSeconds = 0.1f;
        [Tooltip("Extra distance to the shadow while held, as a fraction of a cell.")]
        [SerializeField, Range(0f, 0.4f)] private float _heldShadowDrop = 0.13f;
        [Tooltip("Degrees it leans back for each cell per second of sideways speed, and the most it leans.")]
        [SerializeField, Range(0f, 3f)] private float _tiltPerSpeed = 0.9f;
        [SerializeField, Range(0f, 30f)] private float _maxTilt = 10f;
        public float LiftSeconds => _liftSeconds;
        public float HeldShadowDrop => _heldShadowDrop;
        public float TiltPerSpeed => _tiltPerSpeed;
        public float MaxTilt => _maxTilt;

        [Header("End of a long chain")]
        [Tooltip("Chains this long or longer end with the whole board giving under the last pop.")]
        [SerializeField, Min(2)] private int _settleFromChain = 4;
        [SerializeField, Range(0f, 0.3f)] private float _settleSquash = 0.09f;
        [Tooltip("How much later it reaches each column further from the pop, in seconds.")]
        [SerializeField, Range(0f, 0.1f)] private float _settleDelayPerCell = 0.022f;
        public int SettleFromChain => _settleFromChain;
        public float SettleSquash => _settleSquash;
        public float SettleDelayPerCell => _settleDelayPerCell;

        [Header("Timing (seconds)")]
        [Tooltip("A fall of three cells. Longer falls take longer and land harder, shorter ones less.")]
        [SerializeField] private float _dropSeconds = 0.14f;
        [SerializeField] private float _returnSeconds = 0.2f;
        [SerializeField] private float _blastSeconds = 0.22f;
        [SerializeField] private float _expandSeconds = 0.18f;
        [SerializeField] private float _fallSecondsPerCell = 0.07f;
        [SerializeField] private float _trayPopSeconds = 0.25f;

        [Header("Squash and stretch (fraction of the size)")]
        [SerializeField, Range(0f, 0.4f)] private float _pickupSquash = 0.14f;
        [SerializeField, Range(0f, 0.4f)] private float _dropStretch = 0.12f;
        [SerializeField, Range(0f, 0.4f)] private float _landSquash = 0.1f;
        [SerializeField, Range(0f, 0.4f)] private float _fallStretch = 0.08f;
        [SerializeField, Range(0f, 0.4f)] private float _fallSquash = 0.14f;

        [Tooltip("How far a matched piece stretches toward the piece it matched before it pops.")]
        [SerializeField, Range(0f, 0.5f)] private float _mergeStretch = 0.22f;
        [SerializeField] private float _squashSeconds = 0.22f;

        public Sprite RoundedSquare => _roundedSquare;
        public Sprite JellyBody => _jellyBody != null ? _jellyBody : _roundedSquare;
        public Material JellyMaterial => _jellyMaterial;
        public Sprite JellyShine => _jellyShine;
        public Sprite Shadow => _shadow;
        public Sprite CellInset => _cellInset != null ? _cellInset : _roundedSquare;
        public Sprite BoardFrame => _boardFrame != null ? _boardFrame : JellyBody;
        public float BoardPadding => _boardPadding;
        public Color ShadowColor => _shadowColor;
        public float ShineAlpha => _shineAlpha;
        public float ShadowDrop => _shadowDrop;

        // The shadow sprite's transparent margin in world units, so the shadow can be sized to its shape.
        public float ShadowMargin => _shadow != null ? _shadowMarginPixels / _shadow.pixelsPerUnit : 0f;
        public Color BoardColor => _boardColor;
        public Color CellColor => _cellColor;
        public Color HighlightColor => _highlightColor;
        public Color LandingRingColor => _landingRingColor;
        public float LandingRingWidth => _landingRingWidth;
        public Color BeamColor => _beamColor;
        public float BeamWidth => _beamWidth;
        public Color JellyBaseColor => _jellyBaseColor;
        public float GhostAlpha => _ghostAlpha;

        public Color IceColor(int layers)
        {
            Color color = _iceColor;
            color.a = Mathf.Clamp01(color.a + _iceAlphaPerLayer * (layers - 1));
            return color;
        }

        public Sprite IceOverlay => _iceOverlay != null ? _iceOverlay : JellyBody;
        public Sprite HiddenOverlay => _hiddenOverlay;
        public float IceOverhang => _iceOverhang;
        public float CrackSeconds => _crackSeconds;

        public Color HiddenColor => _hiddenColor;
        public Color HiddenMarkColor => _hiddenMarkColor;
        public TMP_FontAsset HiddenMarkFont => _hiddenMarkFont;
        public float HiddenMarkSize => _hiddenMarkSize;
        public float RevealSeconds => _revealSeconds;

        public float CellPadding => _cellPadding;
        public float JellyPadding => _jellyPadding;
        public float PieceGap => _pieceGap;

        public float DropSeconds => _dropSeconds;
        public float ReturnSeconds => _returnSeconds;
        public float BlastSeconds => _blastSeconds;
        public float ExpandSeconds => _expandSeconds;
        public float FallSecondsPerCell => _fallSecondsPerCell;
        public float TrayPopSeconds => _trayPopSeconds;

        public float PickupSquash => _pickupSquash;
        public float DropStretch => _dropStretch;
        public float LandSquash => _landSquash;
        public float FallStretch => _fallStretch;
        public float FallSquash => _fallSquash;
        public float MergeStretch => _mergeStretch;
        public float SquashSeconds => _squashSeconds;

#if UNITY_EDITOR
        // Swapped-in art is drawn 9-sliced, so a sprite without borders stretches its rounded corners.
        // Point that out as soon as the sprite is assigned, rather than when the board looks wrong.
        private void OnValidate()
        {
            WarnIfNotSliced(_roundedSquare, nameof(_roundedSquare));
            WarnIfNotSliced(_jellyBody, nameof(_jellyBody));
            WarnIfNotSliced(_jellyShine, nameof(_jellyShine));
            WarnIfNotSliced(_shadow, nameof(_shadow));
            WarnIfNotSliced(_cellInset, nameof(_cellInset));
            WarnIfNotSliced(_boardFrame, nameof(_boardFrame));
        }

        private void WarnIfNotSliced(Sprite sprite, string field)
        {
            if (sprite != null && sprite.border == Vector4.zero)
            {
                Debug.LogWarning($"[{nameof(JellySkin)}] {field}: {sprite.name} has no 9-slice borders, so its " +
                                 "corners will stretch. Set them in the Sprite Editor.", this);
            }
        }
#endif

        public Color ColorOf(JellyColor color)
        {
            if (color.IsNone || _colors == null || _colors.Length == 0)
            {
                return Color.clear;
            }

            return _colors[(color.Index - 1) % _colors.Length];
        }
    }
}
