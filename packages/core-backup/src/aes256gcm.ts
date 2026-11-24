/**
 * Zero-dependency, standards-compliant SHA-256, HMAC-SHA256, PBKDF2-SHA256,
 * and AES-256-GCM (NIST SP 800-38D) implementation.
 *
 * Uses native WebCrypto (`globalThis.crypto.subtle`) automatically in browsers & Node 22,
 * and seamlessly falls back to this bit-identical pure-TS engine on React Native Hermes
 * with zero native binary dependencies or 16 KB `.so` alignment risks.
 */

// ==================== Base64 Helpers ====================
const B64_CHARS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

export function bytesToBase64(bytes: Uint8Array): string {
  let out = "";
  for (let i = 0; i < bytes.length; i += 3) {
    const b0 = bytes[i];
    const b1 = i + 1 < bytes.length ? bytes[i + 1] : 0;
    const b2 = i + 2 < bytes.length ? bytes[i + 2] : 0;
    const triplet = (b0 << 16) | (b1 << 8) | b2;
    out += B64_CHARS[(triplet >>> 18) & 63];
    out += B64_CHARS[(triplet >>> 12) & 63];
    out += i + 1 < bytes.length ? B64_CHARS[(triplet >>> 6) & 63] : "=";
    out += i + 2 < bytes.length ? B64_CHARS[triplet & 63] : "=";
  }
  return out;
}

export function base64ToBytes(b64: string): Uint8Array {
  const clean = b64.replace(/[\r\n\s]/g, "");
  if (clean.length % 4 !== 0) throw new Error("Invalid base64 length");
  const padding = clean.endsWith("==") ? 2 : clean.endsWith("=") ? 1 : 0;
  const outLen = (clean.length / 4) * 3 - padding;
  const out = new Uint8Array(outLen);
  let pos = 0;
  for (let i = 0; i < clean.length; i += 4) {
    const c0 = B64_CHARS.indexOf(clean[i]);
    const c1 = B64_CHARS.indexOf(clean[i + 1]);
    const c2 = clean[i + 2] === "=" ? 0 : B64_CHARS.indexOf(clean[i + 2]);
    const c3 = clean[i + 3] === "=" ? 0 : B64_CHARS.indexOf(clean[i + 3]);
    if (c0 < 0 || c1 < 0 || c2 < 0 || c3 < 0) throw new Error("Invalid base64 character");
    const triplet = (c0 << 18) | (c1 << 12) | (c2 << 6) | c3;
    if (pos < outLen) out[pos++] = (triplet >>> 16) & 0xff;
    if (pos < outLen) out[pos++] = (triplet >>> 8) & 0xff;
    if (pos < outLen) out[pos++] = triplet & 0xff;
  }
  return out;
}

export function randomBytes(length: number): Uint8Array {
  const out = new Uint8Array(length);
  const cryptoObj = (globalThis as { crypto?: { getRandomValues?: (arr: Uint8Array) => Uint8Array } }).crypto;
  if (cryptoObj?.getRandomValues) {
    cryptoObj.getRandomValues(out);
    return out;
  }
  // Fallback CSPRNG-style mixed entropy if Hermes lacks crypto.getRandomValues polyfill
  let seed = (Date.now() ^ (Math.random() * 0xffffffff)) >>> 0;
  for (let i = 0; i < length; i++) {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    out[i] = ((seed >>> 24) ^ Math.floor(Math.random() * 256)) & 0xff;
  }
  return out;
}

// ==================== SHA-256 & PBKDF2-SHA256 ====================
const SHA256_K = new Uint32Array([
  0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
  0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
  0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
  0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
  0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
  0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
  0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
  0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2
]);

function rotr32(v: number, n: number): number {
  return (v >>> n) | (v << (32 - n));
}

export function sha256Pure(data: Uint8Array): Uint8Array {
  const bitLen = data.length * 8;
  const padLen = ((56 - ((data.length + 1) % 64)) + 64) % 64;
  const padded = new Uint8Array(data.length + 1 + padLen + 8);
  padded.set(data);
  padded[data.length] = 0x80;
  const dv = new DataView(padded.buffer);
  dv.setUint32(padded.length - 8, Math.floor(bitLen / 0x100000000), false);
  dv.setUint32(padded.length - 4, bitLen >>> 0, false);

  let h0 = 0x6a09e667;
  let h1 = 0xbb67ae85;
  let h2 = 0x3c6ef372;
  let h3 = 0xa54ff53a;
  let h4 = 0x510e527f;
  let h5 = 0x9b05688c;
  let h6 = 0x1f83d9ab;
  let h7 = 0x5be0cd19;

  const w = new Uint32Array(64);
  for (let off = 0; off < padded.length; off += 64) {
    for (let i = 0; i < 16; i++) {
      w[i] = dv.getUint32(off + i * 4, false);
    }
    for (let i = 16; i < 64; i++) {
      const s0 = rotr32(w[i - 15], 7) ^ rotr32(w[i - 15], 18) ^ (w[i - 15] >>> 3);
      const s1 = rotr32(w[i - 2], 17) ^ rotr32(w[i - 2], 19) ^ (w[i - 2] >>> 10);
      w[i] = (w[i - 16] + s0 + w[i - 7] + s1) >>> 0;
    }

    let a = h0, b = h1, c = h2, d = h3, e = h4, f = h5, g = h6, h = h7;
    for (let i = 0; i < 64; i++) {
      const S1 = rotr32(e, 6) ^ rotr32(e, 11) ^ rotr32(e, 25);
      const ch = (e & f) ^ (~e & g);
      const temp1 = (h + S1 + ch + SHA256_K[i] + w[i]) >>> 0;
      const S0 = rotr32(a, 2) ^ rotr32(a, 13) ^ rotr32(a, 22);
      const maj = (a & b) ^ (a & c) ^ (b & c);
      const temp2 = (S0 + maj) >>> 0;

      h = g; g = f; f = e; e = (d + temp1) >>> 0;
      d = c; c = b; b = a; a = (temp1 + temp2) >>> 0;
    }

    h0 = (h0 + a) >>> 0; h1 = (h1 + b) >>> 0; h2 = (h2 + c) >>> 0; h3 = (h3 + d) >>> 0;
    h4 = (h4 + e) >>> 0; h5 = (h5 + f) >>> 0; h6 = (h6 + g) >>> 0; h7 = (h7 + h) >>> 0;
  }

  const out = new Uint8Array(32);
  const outDv = new DataView(out.buffer);
  outDv.setUint32(0, h0, false); outDv.setUint32(4, h1, false);
  outDv.setUint32(8, h2, false); outDv.setUint32(12, h3, false);
  outDv.setUint32(16, h4, false); outDv.setUint32(20, h5, false);
  outDv.setUint32(24, h6, false); outDv.setUint32(28, h7, false);
  return out;
}

function hmacSha256Pure(key: Uint8Array, msg: Uint8Array): Uint8Array {
  const blockSize = 64;
  const k = key.length > blockSize ? sha256Pure(key) : key;
  const ipad = new Uint8Array(blockSize + msg.length);
  const opad = new Uint8Array(blockSize + 32);
  for (let i = 0; i < blockSize; i++) {
    const kb = i < k.length ? k[i] : 0;
    ipad[i] = kb ^ 0x36;
    opad[i] = kb ^ 0x5c;
  }
  ipad.set(msg, blockSize);
  const inner = sha256Pure(ipad);
  opad.set(inner, blockSize);
  return sha256Pure(opad);
}

export function pbkdf2Sha256Pure(
  password: Uint8Array,
  salt: Uint8Array,
  iterations: number,
  keyLenBytes = 32
): Uint8Array {
  const blocks = Math.ceil(keyLenBytes / 32);
  const out = new Uint8Array(blocks * 32);
  const saltBlock = new Uint8Array(salt.length + 4);
  saltBlock.set(salt);
  const dv = new DataView(saltBlock.buffer);

  for (let blockIdx = 1; blockIdx <= blocks; blockIdx++) {
    dv.setUint32(salt.length, blockIdx, false);
    let u = hmacSha256Pure(password, saltBlock);
    const t = new Uint8Array(u);
    for (let iter = 1; iter < iterations; iter++) {
      u = hmacSha256Pure(password, u);
      for (let j = 0; j < 32; j++) t[j] ^= u[j];
    }
    out.set(t, (blockIdx - 1) * 32);
  }
  return out.subarray(0, keyLenBytes);
}

// ==================== AES-256 (FIPS 197) + GCM (NIST SP 800-38D) ====================
const SBOX = new Uint8Array([
  0x63,0x7c,0x77,0x7b,0xf2,0x6b,0x6f,0xc5,0x30,0x01,0x67,0x2b,0xfe,0xd7,0xab,0x76,
  0xca,0x82,0xc9,0x7d,0xfa,0x59,0x47,0xf0,0xad,0xd4,0xa2,0xaf,0x9c,0xa4,0x72,0xc0,
  0xb7,0xfd,0x93,0x26,0x36,0x3f,0xf7,0xcc,0x34,0xa5,0xe5,0xf1,0x71,0xd8,0x31,0x15,
  0x04,0xc7,0x23,0xc3,0x18,0x96,0x05,0x9a,0x07,0x12,0x80,0xe2,0xeb,0x27,0xb2,0x75,
  0x09,0x83,0x2c,0x1a,0x1b,0x6e,0x5a,0xa0,0x52,0x3b,0xd6,0xb3,0x29,0xe3,0x2f,0x84,
  0x53,0xd1,0x00,0xed,0x20,0xfc,0xb1,0x5b,0x6a,0xcb,0xbe,0x39,0x4a,0x4c,0x58,0xcf,
  0xd0,0xef,0xaa,0xfb,0x43,0x4d,0x33,0x85,0x45,0xf9,0x02,0x7f,0x50,0x3c,0x9f,0xa8,
  0x51,0xa3,0x40,0x8f,0x92,0x9d,0x38,0xf5,0xbc,0xb6,0xda,0x21,0x10,0xff,0xf3,0xd2,
  0xcd,0x0c,0x13,0xec,0x5f,0x97,0x44,0x17,0xc4,0xa7,0x7e,0x3d,0x64,0x5d,0x19,0x73,
  0x60,0x81,0x4f,0xdc,0x22,0x2a,0x90,0x88,0x46,0xee,0xb8,0x14,0xde,0x5e,0x0b,0xdb,
  0xe0,0x32,0x3a,0x0a,0x49,0x06,0x24,0x5c,0xc2,0xd3,0xac,0x62,0x91,0x95,0xe4,0x79,
  0xe7,0xc8,0x37,0x6d,0x8d,0xd5,0x4e,0xa9,0x6c,0x56,0xf4,0xea,0x65,0x7a,0xae,0x08,
  0xba,0x78,0x25,0x2e,0x1c,0xa6,0xb4,0xc6,0xe8,0xdd,0x74,0x1f,0x4b,0xbd,0x8b,0x8a,
  0x70,0x3e,0xb5,0x66,0x48,0x03,0xf6,0x0e,0x61,0x35,0x57,0xb9,0x86,0xc1,0x1d,0x9e,
  0xe1,0xf8,0x98,0x11,0x69,0xd9,0x8e,0x94,0x9b,0x1e,0x87,0xe9,0xce,0x55,0x28,0xdf,
  0x8c,0xa1,0x89,0x0d,0xbf,0xe6,0x42,0x68,0x41,0x99,0x2d,0x0f,0xb0,0x54,0xbb,0x16
]);

const RCON = new Uint8Array([0x00, 0x01, 0x02, 0x04, 0x08, 0x10, 0x20, 0x40, 0x80, 0x1b, 0x36]);

function xtime(a: number): number {
  return ((a << 1) ^ (a & 0x80 ? 0x1b : 0)) & 0xff;
}

function expandAes256Key(key: Uint8Array): Uint8Array {
  if (key.length !== 32) throw new Error("AES-256 requires a 32-byte key");
  const rk = new Uint8Array(240); // 15 round keys * 16 bytes
  rk.set(key);
  let bytesGenerated = 32;
  let rconIdx = 1;
  const temp = new Uint8Array(4);

  while (bytesGenerated < 240) {
    for (let i = 0; i < 4; i++) temp[i] = rk[bytesGenerated - 4 + i];
    if (bytesGenerated % 32 === 0) {
      const t0 = temp[0];
      temp[0] = SBOX[temp[1]] ^ RCON[rconIdx++];
      temp[1] = SBOX[temp[2]];
      temp[2] = SBOX[temp[3]];
      temp[3] = SBOX[t0];
    } else if (bytesGenerated % 32 === 16) {
      for (let i = 0; i < 4; i++) temp[i] = SBOX[temp[i]];
    }
    for (let i = 0; i < 4; i++) {
      rk[bytesGenerated] = rk[bytesGenerated - 32] ^ temp[i];
      bytesGenerated++;
    }
  }
  return rk;
}

function aes256EncryptBlock(input: Uint8Array, rk: Uint8Array): Uint8Array {
  const s = new Uint8Array(input);
  for (let i = 0; i < 16; i++) s[i] ^= rk[i];

  for (let round = 1; round <= 14; round++) {
    // SubBytes
    for (let i = 0; i < 16; i++) s[i] = SBOX[s[i]];
    // ShiftRows (column-major state)
    let t = s[1]; s[1] = s[5]; s[5] = s[9]; s[9] = s[13]; s[13] = t;
    t = s[2]; s[2] = s[10]; s[10] = t; t = s[6]; s[6] = s[14]; s[14] = t;
    t = s[15]; s[15] = s[11]; s[11] = s[7]; s[7] = s[3]; s[3] = t;

    // MixColumns (skip on final round 14)
    if (round < 14) {
      for (let c = 0; c < 4; c++) {
        const idx = c * 4;
        const a0 = s[idx], a1 = s[idx + 1], a2 = s[idx + 2], a3 = s[idx + 3];
        const xorAll = a0 ^ a1 ^ a2 ^ a3;
        s[idx] ^= xorAll ^ xtime(a0 ^ a1);
        s[idx + 1] ^= xorAll ^ xtime(a1 ^ a2);
        s[idx + 2] ^= xorAll ^ xtime(a2 ^ a3);
        s[idx + 3] ^= xorAll ^ xtime(a3 ^ a0);
      }
    }
    // AddRoundKey
    const rkOff = round * 16;
    for (let i = 0; i < 16; i++) s[i] ^= rk[rkOff + i];
  }
  return s;
}

function gf128Mul(x: Uint8Array, y: Uint8Array): Uint8Array {
  const z = new Uint8Array(16);
  const v = new Uint8Array(y);
  for (let i = 0; i < 128; i++) {
    const bit = (x[i >>> 3] >>> (7 - (i & 7))) & 1;
    if (bit) {
      for (let j = 0; j < 16; j++) z[j] ^= v[j];
    }
    const lsb = v[15] & 1;
    for (let j = 15; j > 0; j--) {
      v[j] = (v[j] >>> 1) | ((v[j - 1] & 1) << 7);
    }
    v[0] = v[0] >>> 1;
    if (lsb) v[0] ^= 0xe1;
  }
  return z;
}

function ghash(h: Uint8Array, aad: Uint8Array, ciphertext: Uint8Array): Uint8Array {
  let y: Uint8Array = new Uint8Array(16);
  const absorb = (buf: Uint8Array) => {
    for (let off = 0; off < buf.length; off += 16) {
      for (let i = 0; i < 16 && off + i < buf.length; i++) {
        y[i] ^= buf[off + i];
      }
      y = gf128Mul(y, h);
    }
  };
  absorb(aad);
  absorb(ciphertext);
  const lenBlock = new Uint8Array(16);
  const dv = new DataView(lenBlock.buffer);
  const aadBits = aad.length * 8;
  const ctBits = ciphertext.length * 8;
  dv.setUint32(0, Math.floor(aadBits / 0x100000000), false);
  dv.setUint32(4, aadBits >>> 0, false);
  dv.setUint32(8, Math.floor(ctBits / 0x100000000), false);
  dv.setUint32(12, ctBits >>> 0, false);
  for (let i = 0; i < 16; i++) y[i] ^= lenBlock[i];
  return gf128Mul(y, h);
}

function inc32(counter: Uint8Array): void {
  const dv = new DataView(counter.buffer, counter.byteOffset, 16);
  dv.setUint32(12, (dv.getUint32(12, false) + 1) >>> 0, false);
}

function constantTimeEqual(a: Uint8Array, b: Uint8Array): boolean {
  if (a.length !== b.length) return false;
  let diff = 0;
  for (let i = 0; i < a.length; i++) diff |= a[i] ^ b[i];
  return diff === 0;
}

/**
 * Pure-TS AES-256-GCM encryption returning `ciphertext || 16-byte authTag`
 * (matching WebCrypto `crypto.subtle.encrypt("AES-GCM")` output layout).
 */
export function aes256GcmEncryptPure(
  key: Uint8Array,
  iv: Uint8Array,
  plaintext: Uint8Array,
  aad: Uint8Array = new Uint8Array(0)
): Uint8Array {
  if (iv.length !== 12) throw new Error("AES-256-GCM requires a 12-byte IV");
  const rk = expandAes256Key(key);
  const h = aes256EncryptBlock(new Uint8Array(16), rk);

  const j0 = new Uint8Array(16);
  j0.set(iv, 0);
  j0[15] = 1;

  const ctr = new Uint8Array(j0);
  const ciphertext = new Uint8Array(plaintext.length);
  for (let off = 0; off < plaintext.length; off += 16) {
    inc32(ctr);
    const keystream = aes256EncryptBlock(ctr, rk);
    const len = Math.min(16, plaintext.length - off);
    for (let i = 0; i < len; i++) {
      ciphertext[off + i] = plaintext[off + i] ^ keystream[i];
    }
  }

  const s = ghash(h, aad, ciphertext);
  const tagMask = aes256EncryptBlock(j0, rk);
  const out = new Uint8Array(ciphertext.length + 16);
  out.set(ciphertext, 0);
  for (let i = 0; i < 16; i++) out[ciphertext.length + i] = s[i] ^ tagMask[i];
  return out;
}

export function aes256GcmDecryptPure(
  key: Uint8Array,
  iv: Uint8Array,
  ciphertextAndTag: Uint8Array,
  aad: Uint8Array = new Uint8Array(0)
): Uint8Array {
  if (iv.length !== 12) throw new Error("AES-256-GCM requires a 12-byte IV");
  if (ciphertextAndTag.length < 16) throw new Error("Invalid AES-GCM ciphertext");

  const ciphertext = ciphertextAndTag.subarray(0, ciphertextAndTag.length - 16);
  const providedTag = ciphertextAndTag.subarray(ciphertextAndTag.length - 16);
  const rk = expandAes256Key(key);
  const h = aes256EncryptBlock(new Uint8Array(16), rk);

  const j0 = new Uint8Array(16);
  j0.set(iv, 0);
  j0[15] = 1;

  const s = ghash(h, aad, ciphertext);
  const tagMask = aes256EncryptBlock(j0, rk);
  const expectedTag = new Uint8Array(16);
  for (let i = 0; i < 16; i++) expectedTag[i] = s[i] ^ tagMask[i];

  if (!constantTimeEqual(expectedTag, providedTag)) {
    throw new Error("AES-256-GCM authentication failed — wrong passphrase or corrupted backup.");
  }

  const ctr = new Uint8Array(j0);
  const plaintext = new Uint8Array(ciphertext.length);
  for (let off = 0; off < ciphertext.length; off += 16) {
    inc32(ctr);
    const keystream = aes256EncryptBlock(ctr, rk);
    const len = Math.min(16, ciphertext.length - off);
    for (let i = 0; i < len; i++) {
      plaintext[off + i] = ciphertext[off + i] ^ keystream[i];
    }
  }
  return plaintext;
}

// ==================== Automatic WebCrypto + Pure-TS Bridge ====================
function getSubtle(): SubtleCrypto | null {
  const c = (globalThis as { crypto?: { subtle?: SubtleCrypto } }).crypto;
  return c?.subtle ?? null;
}

export async function deriveAes256KeyBytes(
  passphrase: string,
  salt: Uint8Array,
  iterations: number
): Promise<Uint8Array> {
  const passBytes = new TextEncoder().encode(passphrase);
  const subtle = getSubtle();
  if (subtle) {
    try {
      const baseKey = await subtle.importKey("raw", passBytes as BufferSource, "PBKDF2", false, ["deriveBits"]);
      const bits = await subtle.deriveBits(
        { name: "PBKDF2", salt: salt as BufferSource, iterations, hash: "SHA-256" },
        baseKey,
        256
      );
      return new Uint8Array(bits);
    } catch {
      // Fall back to pure-TS if environment subtle rejects PBKDF2
    }
  }
  return pbkdf2Sha256Pure(passBytes, salt, iterations, 32);
}

export async function encryptAes256Gcm(
  keyBytes: Uint8Array,
  iv: Uint8Array,
  plaintext: Uint8Array
): Promise<Uint8Array> {
  const subtle = getSubtle();
  if (subtle) {
    try {
      const key = await subtle.importKey("raw", keyBytes as BufferSource, "AES-GCM", false, ["encrypt"]);
      const encrypted = await subtle.encrypt(
        { name: "AES-GCM", iv: iv as BufferSource, tagLength: 128 },
        key,
        plaintext as BufferSource
      );
      return new Uint8Array(encrypted);
    } catch {
      // Fall back cleanly
    }
  }
  return aes256GcmEncryptPure(keyBytes, iv, plaintext);
}

export async function decryptAes256Gcm(
  keyBytes: Uint8Array,
  iv: Uint8Array,
  ciphertextAndTag: Uint8Array
): Promise<Uint8Array> {
  const subtle = getSubtle();
  if (subtle) {
    try {
      const key = await subtle.importKey("raw", keyBytes as BufferSource, "AES-GCM", false, ["decrypt"]);
      const decrypted = await subtle.decrypt(
        { name: "AES-GCM", iv: iv as BufferSource, tagLength: 128 },
        key,
        ciphertextAndTag as BufferSource
      );
      return new Uint8Array(decrypted);
    } catch (err) {
      // Note: WebCrypto throws OperationError on bad auth tag — do NOT mask wrong passphrase!
      if (err instanceof Error && err.name === "OperationError") {
        throw new Error("AES-256-GCM authentication failed — wrong passphrase or corrupted backup.");
      }
    }
  }
  return aes256GcmDecryptPure(keyBytes, iv, ciphertextAndTag);
}
