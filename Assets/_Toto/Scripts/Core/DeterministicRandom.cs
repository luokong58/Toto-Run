// Toto 快跑 - deterministic random number generator (engine independent).
namespace Toto.Sim
{
    /// <summary>
    /// Small, fast, fully deterministic PRNG (xorshift128+ seeded with SplitMix64).
    /// The same seed always produces the same sequence on every platform, which is
    /// what makes track generation reproducible from a seed.
    /// </summary>
    public sealed class DeterministicRandom
    {
        private ulong _s0;
        private ulong _s1;

        public int Seed { get; private set; }

        public DeterministicRandom(int seed)
        {
            Reset(seed);
        }

        public void Reset(int seed)
        {
            Seed = seed;
            ulong x = unchecked((ulong)(long)seed) ^ 0x9E3779B97F4A7C15UL;
            _s0 = SplitMix(ref x);
            _s1 = SplitMix(ref x);
            if (_s0 == 0 && _s1 == 0) _s1 = 1;
        }

        private static ulong SplitMix(ref ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                ulong z = x;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public ulong NextULong()
        {
            unchecked
            {
                ulong s1 = _s0;
                ulong s0 = _s1;
                _s0 = s0;
                s1 ^= s1 << 23;
                _s1 = s1 ^ s0 ^ (s1 >> 17) ^ (s0 >> 26);
                return _s1 + s0;
            }
        }

        /// <summary>Uniform double in [0, 1).</summary>
        public double NextDouble()
        {
            return (NextULong() >> 11) * (1.0 / 9007199254740992.0);
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat()
        {
            return (float)NextDouble();
        }

        /// <summary>Integer in [minInclusive, maxExclusive).</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextULong() % span);
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }

        public bool Chance(double probability)
        {
            return NextDouble() < probability;
        }

        /// <summary>Picks an index according to non-negative weights. Returns -1 if all weights are zero.</summary>
        public int PickWeighted(float[] weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++) if (weights[i] > 0f) total += weights[i];
            if (total <= 0f) return -1;
            float r = NextFloat() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                r -= weights[i];
                if (r < 0f) return i;
            }
            for (int i = weights.Length - 1; i >= 0; i--) if (weights[i] > 0f) return i;
            return -1;
        }
    }
}
