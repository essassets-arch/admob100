import crypto from "node:crypto";
import type { FastifyRequest } from "fastify";
import { Redis } from "ioredis";
import { jwtVerify, SignJWT } from "jose";
import type { PlatformEnv } from "../../config/env.js";

export type AdminRole = "SUPER_ADMIN" | "LIVE_OPS" | "FINANCE" | "RISK" | "SUPPORT";

export interface PlayerTokenClaims {
  sub: string;
  role: "PLAYER";
  displayName: string;
}

export interface AdminTokenClaims {
  sub: string;
  email: string;
  role: AdminRole;
  allowedGameIds: string[];
}

/**
 * Memory-hard OWASP scrypt password hashing (zero C++ native rebuild issues on Windows/Alpine).
 */
export function hashPasswordScrypt(password: string): string {
  const salt = crypto.randomBytes(16).toString("hex");
  const key = crypto.scryptSync(password, salt, 64, { N: 16384, r: 8, p: 1 }).toString("hex");
  return `scrypt$16384$8$1$${salt}$${key}`;
}

export function verifyPasswordScrypt(password: string, stored: string): boolean {
  const parts = stored.split("$");
  if (parts.length !== 6 || parts[0] !== "scrypt") return false;
  const N = Number(parts[1]);
  const r = Number(parts[2]);
  const p = Number(parts[3]);
  const salt = parts[4];
  const expectedHex = parts[5];
  const actualBuf = crypto.scryptSync(password, salt, 64, { N, r, p });
  const expectedBuf = Buffer.from(expectedHex, "hex");
  if (actualBuf.length !== expectedBuf.length) return false;
  return crypto.timingSafeEqual(actualBuf, expectedBuf);
}

export function safeTimingEqual(a: string, b: string): boolean {
  const ba = Buffer.from(a, "utf8");
  const bb = Buffer.from(b, "utf8");
  if (ba.length !== bb.length) return false;
  return crypto.timingSafeEqual(ba, bb);
}

export function sha256Hex(input: string): string {
  return crypto.createHash("sha256").update(input, "utf8").digest("hex");
}

/**
 * Safe Proxy IP Trust Extractor (ess-security-fortress Manual 01):
 * Never blindly trusts the leftmost client-injected X-Forwarded-For entry!
 * Extracts the exact entry `trustProxyHops` from the right of the XFF chain.
 */
export function extractTrustedClientIp(req: FastifyRequest, trustProxyHops: number): string {
  const socketIp = req.socket?.remoteAddress || req.ip || "127.0.0.1";
  if (trustProxyHops <= 0) return socketIp;
  const xffRaw = req.headers["x-forwarded-for"];
  if (!xffRaw) return socketIp;
  const chain = (Array.isArray(xffRaw) ? xffRaw.join(",") : xffRaw)
    .split(",")
    .map((s) => s.trim())
    .filter(Boolean);
  if (chain.length === 0) return socketIp;
  // Walk `trustProxyHops` from the right so prepended spoofed client IPs are ignored!
  const idx = Math.max(0, chain.length - trustProxyHops);
  return chain[idx] || socketIp;
}

/**
 * Magic-byte verification for Audio/Meme uploads (blocks polyglots / disguised executables).
 */
export function verifyAudioMagicBytes(buf: Buffer): { valid: boolean; mime?: string; reason?: string } {
  if (buf.length < 12) return { valid: false, reason: "FILE_TOO_SMALL" };
  if (buf.length > 256 * 1024) return { valid: false, reason: "FILE_EXCEEDS_256KB_LIMIT" };

  // WAV: RIFF....WAVE
  if (buf.subarray(0, 4).toString("ascii") === "RIFF" && buf.subarray(8, 12).toString("ascii") === "WAVE") {
    return { valid: true, mime: "audio/wav" };
  }
  // OGG: OggS
  if (buf.subarray(0, 4).toString("ascii") === "OggS") {
    return { valid: true, mime: "audio/ogg" };
  }
  // WebM/EBML: 1A 45 DF A3
  if (buf[0] === 0x1a && buf[1] === 0x45 && buf[2] === 0xdf && buf[3] === 0xa3) {
    return { valid: true, mime: "audio/webm" };
  }
  // MP3: ID3 or MPEG sync FF FB / FF F3 / FF F2
  if (
    buf.subarray(0, 3).toString("ascii") === "ID3" ||
    (buf[0] === 0xff && (buf[1] === 0xfb || buf[1] === 0xf3 || buf[1] === 0xf2))
  ) {
    return { valid: true, mime: "audio/mpeg" };
  }
  return { valid: false, reason: "INVALID_AUDIO_MAGIC_BYTES" };
}

/**
 * Distributed Redis Sliding-Window Rate Limiter (Lua atomic script) with Fail-Closed/Fail-Open policy
 * and isolated local test/dev memory fallback when REDIS_URL is unset.
 */
const SLIDING_WINDOW_LUA = `
local key = KEYS[1]
local now = tonumber(ARGV[1])
local windowMs = tonumber(ARGV[2])
local limit = tonumber(ARGV[3])
local member = ARGV[4]
redis.call('ZREMRANGEBYSCORE', key, 0, now - windowMs)
local current = redis.call('ZCARD', key)
if current >= limit then
  return {0, current}
end
redis.call('ZADD', key, now, member)
redis.call('PEXPIRE', key, windowMs + 1000)
return {1, current + 1}
`;

export interface RateLimitCheckResult {
  allowed: boolean;
  remaining: number;
  retryAfterSec: number;
}

export class DistributedRateLimiter {
  private readonly redis: Redis | null;
  private readonly memoryBuckets = new Map<string, number[]>();

  constructor(redisUrl?: string) {
    if (redisUrl && redisUrl.trim().length > 0) {
      this.redis = new Redis(redisUrl, { lazyConnect: true, maxRetriesPerRequest: 1 });
    } else {
      this.redis = null;
    }
  }

  async consume(
    key: string,
    limit: number,
    windowMs: number,
    failClosed = true,
  ): Promise<RateLimitCheckResult> {
    const now = Date.now();
    if (this.redis) {
      try {
        const res = (await this.redis.eval(
          SLIDING_WINDOW_LUA,
          1,
          `ess:rl:${key}`,
          String(now),
          String(windowMs),
          String(limit),
          `${now}-${crypto.randomBytes(4).toString("hex")}`,
        )) as [number, number];
        const ok = res[0] === 1;
        return {
          allowed: ok,
          remaining: Math.max(0, limit - res[1]),
          retryAfterSec: ok ? 0 : Math.ceil(windowMs / 1000),
        };
      } catch {
        return {
          allowed: !failClosed,
          remaining: failClosed ? 0 : limit,
          retryAfterSec: failClosed ? Math.ceil(windowMs / 1000) : 0,
        };
      }
    }

    // Local dev/test fallback
    const arr = this.memoryBuckets.get(key) ?? [];
    const cutoff = now - windowMs;
    while (arr.length > 0 && arr[0] <= cutoff) arr.shift();
    if (arr.length >= limit) {
      this.memoryBuckets.set(key, arr);
      return { allowed: false, remaining: 0, retryAfterSec: Math.ceil(windowMs / 1000) };
    }
    arr.push(now);
    this.memoryBuckets.set(key, arr);
    return { allowed: true, remaining: Math.max(0, limit - arr.length), retryAfterSec: 0 };
  }

  async close(): Promise<void> {
    if (this.redis) {
      await this.redis.quit().catch(() => undefined);
    }
  }
}

export class PlatformTokenService {
  private readonly accessSecret: Uint8Array;
  private readonly adminSecret: Uint8Array;

  constructor(private readonly env: PlatformEnv) {
    this.accessSecret = new TextEncoder().encode(env.JWT_ACCESS_SECRET);
    this.adminSecret = new TextEncoder().encode(env.ADMIN_JWT_SECRET);
  }

  async signPlayerAccessToken(claims: PlayerTokenClaims): Promise<string> {
    return new SignJWT({ role: claims.role, displayName: claims.displayName })
      .setProtectedHeader({ alg: "HS256" })
      .setSubject(claims.sub)
      .setIssuedAt()
      .setExpirationTime("15m")
      .sign(this.accessSecret);
  }

  async verifyPlayerAccessToken(token: string): Promise<PlayerTokenClaims> {
    const { payload } = await jwtVerify(token, this.accessSecret);
    if (payload.role !== "PLAYER" || typeof payload.sub !== "string") {
      throw new Error("INVALID_PLAYER_TOKEN");
    }
    return {
      sub: payload.sub,
      role: "PLAYER",
      displayName: typeof payload.displayName === "string" ? payload.displayName : "Player",
    };
  }

  async signAdminAccessToken(claims: AdminTokenClaims): Promise<string> {
    return new SignJWT({
      email: claims.email,
      role: claims.role,
      allowedGameIds: claims.allowedGameIds,
    })
      .setProtectedHeader({ alg: "HS256" })
      .setSubject(claims.sub)
      .setIssuedAt()
      .setExpirationTime("1h")
      .sign(this.adminSecret);
  }

  async verifyAdminAccessToken(token: string): Promise<AdminTokenClaims> {
    const { payload } = await jwtVerify(token, this.adminSecret);
    if (typeof payload.sub !== "string" || typeof payload.email !== "string" || typeof payload.role !== "string") {
      throw new Error("INVALID_ADMIN_TOKEN");
    }
    return {
      sub: payload.sub,
      email: payload.email,
      role: payload.role as AdminRole,
      allowedGameIds: Array.isArray(payload.allowedGameIds)
        ? payload.allowedGameIds.filter((x): x is string => typeof x === "string")
        : [],
    };
  }

  verifyInternalPodKey(headerVal: string | undefined): boolean {
    if (!headerVal) return false;
    return safeTimingEqual(headerVal, this.env.ESS_INTERNAL_SERVICE_KEY);
  }
}

export function adminCanAccessGame(claims: AdminTokenClaims, gameId: string): boolean {
  if (claims.role === "SUPER_ADMIN") return true;
  return claims.allowedGameIds.includes("*") || claims.allowedGameIds.includes(gameId);
}
