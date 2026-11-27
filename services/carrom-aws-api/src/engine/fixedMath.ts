/**
 * Deterministic Fixed-Point Integer Math (SCALE = 1,000,000 micro-units)
 * Guaranteed 1:1 bit-exact parity with C# `CarromFixedMath.cs` (Int64 / long).
 *
 * Rules:
 * - All arithmetic uses BigInt in TypeScript (mirroring signed 64-bit `long` in C#).
 * - Division truncates toward zero in both C# (`long / long`) and JS (`bigint / bigint`).
 * - Zero floating-point trig or libm calls inside simulation steps.
 */

export const SCALE = 1_000_000n;
export const HALF_SCALE = 500_000n;

export function mulFix(a: bigint, b: bigint): bigint {
  return (a * b) / SCALE;
}

export function divFix(a: bigint, b: bigint): bigint {
  if (b === 0n) return 0n;
  return (a * SCALE) / b;
}

export function clampBigInt(v: bigint, min: bigint, max: bigint): bigint {
  if (v < min) return min;
  if (v > max) return max;
  return v;
}

export function absBigInt(v: bigint): bigint {
  return v < 0n ? -v : v;
}

/**
 * Exact integer floor(sqrt(n)) for non-negative 64-bit integer n.
 * Bit-identical to C# `CarromFixedMath.ISqrt64`.
 */
export function isqrt64(n: bigint): bigint {
  if (n <= 0n) return 0n;
  if (n < 4n) return 1n;

  // Deterministic bit-by-bit restoring integer square root (no float seeds!)
  let bit = 1n << 62n;
  while (bit > n) {
    bit >>= 2n;
  }
  let res = 0n;
  let rem = n;
  while (bit !== 0n) {
    const sum = res + bit;
    if (rem >= sum) {
      rem -= sum;
      res = (res >> 1n) + bit;
    } else {
      res >>= 1n;
    }
    bit >>= 2n;
  }
  return res;
}

/**
 * Exact FNV-1a 64-bit hash accumulator (unsigned 64-bit masked).
 * Matches C# `CarromHash64` bit-for-bit.
 */
const FNV_OFFSET_BASIS = 0xcbf29ce484222325n;
const FNV_PRIME = 0x100000001b3n;
const MASK_64 = 0xffffffffffffffffn;

export class CarromHash64 {
  private hash: bigint = FNV_OFFSET_BASIS;

  writeInt64(value: bigint): void {
    // Feed little-endian 8 bytes of two's-complement 64-bit signed integer
    let u = BigInt.asUintN(64, value);
    for (let i = 0; i < 8; i++) {
      const byte = u & 0xffn;
      this.hash ^= byte;
      this.hash = (this.hash * FNV_PRIME) & MASK_64;
      u >>= 8n;
    }
  }

  writeInt32(value: number): void {
    this.writeInt64(BigInt(Math.trunc(value)));
  }

  toHex(): string {
    return this.hash.toString(16).padStart(16, "0");
  }
}

export function toMicro(v: number): bigint {
  return BigInt(Math.round(v * 1_000_000));
}

export function fromMicro(v: bigint): number {
  return Number(v) / 1_000_000;
}
