using System;

namespace RatRpg.Core
{
    /// <summary>Deterministic xorshift64* RNG so simulations and saves are reproducible.</summary>
    public sealed class Rng
    {
        private ulong _s;

        public Rng(ulong seed)
        {
            _s = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public ulong State
        {
            get { return _s; }
            set { _s = value == 0 ? 0x9E3779B97F4A7C15UL : value; }
        }

        public ulong NextULong()
        {
            _s ^= _s >> 12;
            _s ^= _s << 25;
            _s ^= _s >> 27;
            return _s * 2685821657736338717UL;
        }

        /// <summary>[0,1)</summary>
        public double NextDouble()
        {
            return (NextULong() >> 11) * (1.0 / 9007199254740992.0);
        }

        /// <summary>[min, maxExclusive)</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            return min + (int)(NextULong() % (ulong)(maxExclusive - min));
        }

        public double Range(double min, double max)
        {
            return min + (max - min) * NextDouble();
        }

        public bool Chance(double p)
        {
            return NextDouble() < p;
        }

        public T Pick<T>(T[] arr)
        {
            return arr[Range(0, arr.Length)];
        }
    }
}
