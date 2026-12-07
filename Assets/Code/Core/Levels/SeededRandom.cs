using System;

namespace MergingBlocks.Core.Levels
{
    // A small deterministic random source: the same seed gives the same sequence on every platform
    // and Unity version, which UnityEngine.Random and System.Random do not promise. That is what
    // makes a level's seed enough to rebuild it.
    //
    // xorshift64* with the seed spread by SplitMix64, so neighbouring seeds (1001, 1002, ...) still
    // start far apart.
    public sealed class SeededRandom
    {
        private ulong _state;

        public SeededRandom(int seed)
        {
            ulong z = unchecked((ulong)seed + 0x9E3779B97F4A7C15UL);
            z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
            z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
            z ^= z >> 31;

            // xorshift must never hold zero, or it stays at zero.
            _state = z != 0 ? z : 0x9E3779B97F4A7C15UL;
        }

        public uint NextUInt()
        {
            _state ^= _state >> 12;
            _state ^= _state << 25;
            _state ^= _state >> 27;
            return (uint)(unchecked(_state * 0x2545F4914F6CDD1DUL) >> 32);
        }

        // 0 <= value < maxExclusive. Multiply-shift rather than modulo, so low values are not favoured.
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Must be positive.");
            }

            return (int)(((ulong)NextUInt() * (ulong)maxExclusive) >> 32);
        }

        // min <= value < maxExclusive.
        public int Range(int min, int maxExclusive) => min + Next(maxExclusive - min);

        // 0 <= value < 1.
        public float NextFloat() => (NextUInt() >> 8) * (1f / (1 << 24));

        public void Shuffle<T>(T[] items, int count)
        {
            for (int i = count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
