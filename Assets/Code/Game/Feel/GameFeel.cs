using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.Feel
{
    // Everything about how a move feels rather than looks: sounds, pop bursts, combo text, camera shake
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

        [Tooltip("Each color pops a little higher than the one before it, so colors sound different.")]
        [SerializeField, Range(0f, 0.2f)] private float _popPitchPerColor = 0.07f;

        [Tooltip("Pops and the combo sound rise with each link of a chain.")]
        [SerializeField, Range(0f, 0.3f)] private float _pitchPerChain = 0.1f;

        [Header("Pop bursts")]
        [Tooltip("A white dot, tinted with the piece's color.")]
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

        [Header("Combo text")]
        [SerializeField] private TMP_FontAsset _comboFont;
        [SerializeField] private string[] _comboWords = { "Nice!", "Great!", "Amazing!", "Incredible!" };
        [SerializeField] private Color[] _comboColors =
        {
            new Color(1f, 0.93f, 0.55f),
            new Color(1f, 0.75f, 0.35f),
            new Color(1f, 0.5f, 0.55f),
            new Color(0.85f, 0.55f, 1f)
        };
        [SerializeField] private Color _comboOutline = new Color(0.10f, 0.09f, 0.17f);
        [Tooltip("Font size for the first combo; each further link adds Combo Size Step.")]
        [SerializeField] private float _comboSize = 10f;
        [SerializeField] private float _comboSizeStep = 1.5f;
        [Tooltip("The combo text stops growing at this size, so very long chains still fit the board.")]
        [SerializeField] private float _comboMaxSize = 16f;
        [SerializeField] private float _comboSeconds = 0.9f;

        [Header("Camera shake")]
        [Tooltip("Chains this long or longer shake the camera, a little harder with each further link.")]
        [SerializeField, Min(1)] private int _shakeFromChain = 3;
        [SerializeField] private float _shakeStrength = 0.1f;
        [Tooltip("Extra strength per link past the first shake, as a share of Shake Strength.")]
        [SerializeField, Range(0f, 1f)] private float _shakeGrowth = 0.4f;
        [SerializeField] private float _shakeMaxStrength = 0.16f;
        [Tooltip("Each further shake in the same move is scaled by this, so long chains settle down instead of rattling.")]
        [SerializeField, Range(0f, 1f)] private float _shakeRepeatFalloff = 0.6f;
        [SerializeField] private float _shakeSeconds = 0.25f;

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
        public float PopPitchPerColor => _popPitchPerColor;
        public float PitchPerChain => _pitchPerChain;

        public Sprite Particle => _particle;
        public int BurstCount => _burstCount;
        public float BurstRadius => _burstRadius;
        public float BurstGravity => _burstGravity;
        public float BurstDrag => _burstDrag;
        public float ParticleSize => _particleSize;
        public float BurstSeconds => _burstSeconds;

        public TMP_FontAsset ComboFont => _comboFont;
        public Color ComboOutline => _comboOutline;
        public float ComboSize => _comboSize;
        public float ComboSizeStep => _comboSizeStep;
        public float ComboMaxSize => _comboMaxSize;
        public float ComboSeconds => _comboSeconds;

        public int ShakeFromChain => _shakeFromChain;
        public float ShakeStrength => _shakeStrength;
        public float ShakeGrowth => _shakeGrowth;
        public float ShakeMaxStrength => _shakeMaxStrength;
        public float ShakeRepeatFalloff => _shakeRepeatFalloff;
        public float ShakeSeconds => _shakeSeconds;

        public bool Haptics => _haptics;
        public int HapticsFromChain => _hapticsFromChain;

        // chain is 2 for the first combo (the second link of a chain).
        public string ComboWord(int chain) => Pick(_comboWords, chain - 2, "Combo!");

        public Color ComboColor(int chain) => Pick(_comboColors, chain - 2, Color.white);

        private static T Pick<T>(T[] values, int index, T fallback)
        {
            return values == null || values.Length == 0 ? fallback : values[Mathf.Clamp(index, 0, values.Length - 1)];
        }
    }
}
