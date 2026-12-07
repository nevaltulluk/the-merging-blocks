using MergingBlocks.Core.Model;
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

        [Tooltip("Color index 1 is the first entry.")]
        [SerializeField] private Color[] _colors =
        {
            new Color(0.93f, 0.33f, 0.36f), // red
            new Color(0.29f, 0.56f, 0.95f), // blue
            new Color(0.36f, 0.80f, 0.45f), // green
            new Color(0.98f, 0.80f, 0.27f), // yellow
            new Color(0.66f, 0.42f, 0.90f), // purple
            new Color(0.98f, 0.56f, 0.24f), // orange
            new Color(0.30f, 0.82f, 0.84f), // teal
            new Color(0.95f, 0.50f, 0.78f)  // pink
        };

        [SerializeField] private Color _boardColor = new Color(0.16f, 0.15f, 0.24f);
        [SerializeField] private Color _cellColor = new Color(0.23f, 0.22f, 0.33f);
        [SerializeField] private Color _highlightColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color _jellyBaseColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField, Range(0f, 1f)] private float _ghostAlpha = 0.45f;

        [Header("Shape (fractions of a cell)")]
        [SerializeField, Range(0f, 0.2f)] private float _cellPadding = 0.04f;
        [SerializeField, Range(0f, 0.2f)] private float _jellyPadding = 0.05f;
        [SerializeField, Range(0f, 0.2f)] private float _pieceGap = 0.05f;

        [Header("Timing (seconds)")]
        [SerializeField] private float _dropSeconds = 0.14f;
        [SerializeField] private float _returnSeconds = 0.2f;
        [SerializeField] private float _blastSeconds = 0.22f;
        [SerializeField] private float _expandSeconds = 0.18f;
        [SerializeField] private float _fallSecondsPerCell = 0.07f;
        [SerializeField] private float _trayPopSeconds = 0.25f;

        public Sprite RoundedSquare => _roundedSquare;
        public Color BoardColor => _boardColor;
        public Color CellColor => _cellColor;
        public Color HighlightColor => _highlightColor;
        public Color JellyBaseColor => _jellyBaseColor;
        public float GhostAlpha => _ghostAlpha;

        public float CellPadding => _cellPadding;
        public float JellyPadding => _jellyPadding;
        public float PieceGap => _pieceGap;

        public float DropSeconds => _dropSeconds;
        public float ReturnSeconds => _returnSeconds;
        public float BlastSeconds => _blastSeconds;
        public float ExpandSeconds => _expandSeconds;
        public float FallSecondsPerCell => _fallSecondsPerCell;
        public float TrayPopSeconds => _trayPopSeconds;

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
