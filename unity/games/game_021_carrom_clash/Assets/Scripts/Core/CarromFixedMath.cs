using System;

namespace Emperor.CarromClash.Core
{
    /// <summary>
    /// Deterministic Fixed-Point Integer Math (SCALE = 1,000,000 micro-units).
    /// Guaranteed 1:1 bit-exact parity with TypeScript `fixedMath.ts` (BigInt).
    /// Zero floating-point trig or platform libm calls inside simulation steps.
    /// </summary>
    public static class CarromFixedMath
    {
        public const long SCALE = 1_000_000L;
        public const long HALF_SCALE = 500_000L;

        public static long MulFix(long a, long b)
        {
            return (a * b) / SCALE;
        }

        public static long DivFix(long a, long b)
        {
            if (b == 0L) return 0L;
            return (a * SCALE) / b;
        }

        public static long Clamp(long v, long min, long max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static long Abs(long v)
        {
            return v < 0L ? -v : v;
        }

        /// <summary>
        /// Exact integer floor(sqrt(n)) for non-negative signed 64-bit integer n.
        /// Bit-identical to TypeScript `isqrt64`.
        /// </summary>
        public static long ISqrt64(long n)
        {
            if (n <= 0L) return 0L;
            if (n < 4L) return 1L;

            ulong rem = (ulong)n;
            ulong bit = 1UL << 62;
            while (bit > rem)
            {
                bit >>= 2;
            }
            ulong res = 0UL;
            while (bit != 0UL)
            {
                ulong sum = res + bit;
                if (rem >= sum)
                {
                    rem -= sum;
                    res = (res >> 1) + bit;
                }
                else
                {
                    res >>= 1;
                }
                bit >>= 2;
            }
            return (long)res;
        }

        public static long ToMicro(double v)
        {
            return (long)Math.Round(v * 1_000_000.0, MidpointRounding.AwayFromZero);
        }

        public static double FromMicro(long v)
        {
            return v / 1_000_000.0;
        }
    }

    /// <summary>
    /// Exact FNV-1a 64-bit hash accumulator (unsigned 64-bit).
    /// Bit-identical to TypeScript `CarromHash64`.
    /// </summary>
    public struct CarromHash64
    {
        private const ulong FnvOffsetBasis = 0xcbf29ce484222325UL;
        private const ulong FnvPrime = 0x100000001b3UL;

        private ulong _hash;

        public static CarromHash64 Create()
        {
            return new CarromHash64 { _hash = FnvOffsetBasis };
        }

        public void WriteInt64(long value)
        {
            ulong u = unchecked((ulong)value);
            for (int i = 0; i < 8; i++)
            {
                byte b = (byte)(u & 0xffUL);
                _hash ^= b;
                _hash = unchecked(_hash * FnvPrime);
                u >>= 8;
            }
        }

        public void WriteInt32(int value)
        {
            WriteInt64(value);
        }

        public string ToHex()
        {
            return _hash.ToString("x16");
        }
    }
}
