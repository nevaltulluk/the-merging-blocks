using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.Feel
{
    // Everything about how a move feels rather than looks: sounds, pop bursts, the chain count, camera shake
    // and haptics. One asset, so each clip and number can be swapped or tuned without touching code.
    // Any clip left empty is simply not played.
    [CreateAssetMenu(menuName = "Merging Blocks/Game Feel", fileName = "GameFeel")]
    public sealed class GameFeel : ScriptableObject
    {
        [Header("Sounds")]
        [SerializeField] private AudioClip _pickup;
        [SerializeField] private AudioClip _putBack;
        [SerializeField] private AudioClip _land;
        [SerializeField] private AudioClip _pop;
        [SerializeField] private AudioClip _combo;
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _lose;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;

        [Tooltip("Semitones above the clip for each link of a chain, so a long chain plays a rising tune. The last one repeats.")]
        [SerializeField] private int[] _chainNotes = { 0, 2, 4, 7, 9, 12, 14, 16 };

        [Header("Pop bursts")]
        [Tooltip("A small white chip, tinted with the piece's color.")]
        [SerializeField] private Sprite _particle;
        [SerializeField, Range(0, 24)] private int _burstCount = 16;
        [Tooltip("How far the drops fly before drag stops them, in cells.")]
        [SerializeField, Range(0f, 2f)] private float _burstRadius = 0.75f;
        [Tooltip("Pull down on the drops, in cells per second squared.")]
        [SerializeField, Range(0f, 30f)] private float _burstGravity = 10f;
        [Tooltip("How quickly air slows the drops; higher stops them sooner.")]
        [SerializeField, Range(0.5f, 20f)] private float _burstDrag = 6f;
        [SerializeField, Range(0f, 1f)] private float _particleSize = 0.24f;
        [SerializeField] private float _burstSeconds = 0.4f;

        [Header("Chain count (stamped where the link popped, in its color)")]
        [Tooltip("The block the count sits on: the jelly body and its material, tinted with the link's color.")]
        [SerializeField] private Sprite _chainPlate;
        [SerializeField] private Material _chainPlateMaterial;
        [SerializeField] private TMP_FontAsset _comboFont;
        [Tooltip("Dilated font material drawn behind the number as its thick outline, as in the HUD.")]
        [SerializeField] private Material _chainOutlineMaterial;
        [Tooltip("Width of the x2 block, in cells; each further link adds Chain Count Step.")]
        [SerializeField, Range(0.2f, 3f)] private float _chainCountSize = 0.85f;
        [SerializeField, Range(0f, 1f)] private float _chainCountStep = 0.12f;
        [SerializeField, Range(0.2f, 4f)] private float _chainCountMaxSize = 1.4f;
        [SerializeField] private float _chainCountSeconds = 0.75f;

        [Header("Camera thump (the board is knocked down once and springs back)")]
        [Tooltip("Chains this long or longer thump the board, a little harder with each further link.")]
        [SerializeField, Min(1)] private int _shakeFromChain = 3;
        [SerializeField] private float _shakeStrength = 0.1f;
        [Tooltip("Extra strength per link past the first thump, as a share of Shake Strength.")]
        [SerializeField, Range(0f, 1f)] private float _shakeGrowth = 0.4f;
        [SerializeField] private float _shakeMaxStrength = 0.16f;
        [Tooltip("Each further thump in the same move is scaled by this, so the last one stands out.")]
        [SerializeField, Range(0f, 1f)] private float _shakeRepeatFalloff = 0.6f;
        [SerializeField] private float _shakeSeconds = 0.25f;

        [Header("End of a long chain")]
        [Tooltip("The last link of a chain this long or longer hits hardest: a bigger count, burst and thump.")]
        [SerializeField, Min(2)] private int _finishFromChain = 4;
        [Tooltip("How far the last thump knocks the board, in world units.")]
        [SerializeField] private float _finishStrength = 0.26f;
        [SerializeField, Range(1f, 2f)] private float _finishCountScale = 1.3f;
        [Tooltip("How much longer the last count stays than the others.")]
        [SerializeField, Range(1f, 3f)] private float _finishCountHold = 1.5f;

        [Header("Broken ice and mystery covers")]
        [Tooltip("How fast pieces of ice fly out, in cells per second.")]
        [SerializeField, Range(0f, 10f)] private float _shardSpeed = 3.8f;
        [SerializeField, Range(0.1f, 1.5f)] private float _shardSeconds = 0.55f;
        [Tooltip("How fast a mystery cover is thrown up, in cells per second.")]
        [SerializeField, Range(0f, 20f)] private float _coverSpeed = 10f;
        [SerializeField, Range(0.1f, 1.5f)] private float _coverSeconds = 0.5f;
        [Tooltip("Pull down on both, in cells per second squared.")]
        [SerializeField, Range(0f, 40f)] private float _pieceGravity = 20f;

        [Header("Haptics (phones only)")]
        [SerializeField] private bool _haptics = true;
        [SerializeField, Min(1)] private int _hapticsFromChain = 3;

        public AudioClip Pickup => _pickup;
        public AudioClip PutBack => _putBack;
        public AudioClip Land => _land;
        public AudioClip Pop => _pop;
        public AudioClip Combo => _combo;
        public AudioClip Win => _win;
        public AudioClip Lose => _lose;
        public float Volume => _volume;

        // round is 0 for the first link.
        public float ChainPitch(int round)
        {
            if (_chainNotes == null || _chainNotes.Length == 0)
            {
                return 1f;
            }

            return Mathf.Pow(2f, _chainNotes[Mathf.Clamp(round, 0, _chainNotes.Length - 1)] / 12f);
        }

        public Sprite Particle => _particle;
        public int BurstCount => _burstCount;
        public float BurstRadius => _burstRadius;
        public float BurstGravity => _burstGravity;
        public float BurstDrag => _burstDrag;
        public float ParticleSize => _particleSize;
        public float BurstSeconds => _burstSeconds;

        public Sprite ChainPlate => _chainPlate;
        public Material ChainPlateMaterial => _chainPlateMaterial;
        public TMP_FontAsset ComboFont => _comboFont;
        public Material ChainOutlineMaterial => _chainOutlineMaterial;
        public float ChainCountSeconds => _chainCountSeconds;

        // In cells. chain is 2 for the second link, the first one that is counted.
        public float ChainCountSize(int chain) =>
            Mathf.Min(_chainCountMaxSize, _chainCountSize + _chainCountStep * (chain - 2));

        public int ShakeFromChain => _shakeFromChain;
        public float ShakeStrength => _shakeStrength;
        public float ShakeGrowth => _shakeGrowth;
        public float ShakeMaxStrength => _shakeMaxStrength;
        public float ShakeRepeatFalloff => _shakeRepeatFalloff;
        public float ShakeSeconds => _shakeSeconds;

        public int FinishFromChain => _finishFromChain;
        public float FinishStrength => _finishStrength;
        public float FinishCountScale => _finishCountScale;
        public float FinishCountHold => _finishCountHold;

        public float ShardSpeed => _shardSpeed;
        public float ShardSeconds => _shardSeconds;
        public float CoverSpeed => _coverSpeed;
        public float CoverSeconds => _coverSeconds;
        public float PieceGravity => _pieceGravity;

        public bool Haptics => _haptics;
        public int HapticsFromChain => _hapticsFromChain;
    }
}
