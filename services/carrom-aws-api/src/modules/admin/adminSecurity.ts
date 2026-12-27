import crypto from "node:crypto";
import type { FastifyReply, FastifyRequest } from "fastify";
import type Redis from "ioredis";
import { jwtVerify, SignJWT } from "jose";
import type { AppEnv } from "../../config/env.js";
import type { CarromAdminRole } from "./adminTypes.js";

export interface CarromAdminClaims {
  sub: string;
  email: string;
  displayName: string;
  role: CarromAdminRole;
}

export const ADMIN_SESSION_COOKIE = "carrom_admin_session";
export const ADMIN_CSRF_COOKIE = "carrom_admin_csrf";

export function hashAdminPasswordScrypt(password: string): string {
  const salt = crypto.randomBytes(16).toString("hex");
  const key = crypto.scryptSync(password, salt, 64, { N: 16384, r: 8, p: 1 }).toString("hex");
  return `scrypt$16384$8$1$${salt}$${key}`;
}

export function verifyAdminPasswordScrypt(password: string, stored: string): boolean {
  const parts = stored.split("$");
  if (parts.length !== 6 || parts[0] !== "scrypt") return false;
  const N = Number(parts[1]);
  const r = Number(parts[2]);
  const p = Number(parts[3]);
  const salt = parts[4];
  const expectedHex = parts[5];
  if (!Number.isFinite(N) || !Number.isFinite(r) || !Number.isFinite(p) || !salt || !expectedHex) {
    return false;
  }
  const actualBuf = crypto.scryptSync(password, salt, 64, { N, r, p });
  const expectedBuf = Buffer.from(expectedHex, "hex");
  if (actualBuf.length !== expectedBuf.length) return false;
  return crypto.timingSafeEqual(actualBuf, expectedBuf);
}

export function sha256Hex(raw: string): string {
  return crypto.createHash("sha256").update(raw, "utf8").digest("hex");
}

export function safeTimingEqual(a: string, b: string): boolean {
  const ba = Buffer.from(a, "utf8");
  const bb = Buffer.from(b, "utf8");
  if (ba.length !== bb.length) return false;
  return crypto.timingSafeEqual(ba, bb);
}

export function parseCookieHeader(header?: string): Record<string, string> {
  const out: Record<string, string> = {};
  if (!header) return out;
  for (const part of header.split(";")) {
    const idx = part.indexOf("=");
    if (idx <= 0) continue;
    const k = part.slice(0, idx).trim();
    const v = part.slice(idx + 1).trim();
    if (k) {
      try {
        out[k] = decodeURIComponent(v);
      } catch {
        out[k] = v;
      }
    }
  }
  return out;
}

/**
 * Safe proxy IP extractor — counts trusted hops from the right of X-Forwarded-For
 * so client-injected leftmost spoof IPs cannot bypass rate limits.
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
  const idx = Math.max(0, chain.length - trustProxyHops);
  return chain[idx] || socketIp;
}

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

export class AdminRateLimiter {
  private readonly memoryBuckets = new Map<string, number[]>();

  constructor(private readonly redis: Redis | null) {}

  async consume(
    key: string,
    limit: number,
    windowMs: number,
    failClosed = true
  ): Promise<{ allowed: boolean; remaining: number; retryAfterSec: number }> {
    const now = Date.now();
    if (this.redis) {
      try {
        if (this.redis.status === "wait") await this.redis.connect();
        const res = (await this.redis.eval(
          SLIDING_WINDOW_LUA,
          1,
          `carrom:admin:rl:${key}`,
          String(now),
          String(windowMs),
          String(limit),
          `${now}-${crypto.randomBytes(4).toString("hex")}`
        )) as [number, number];
        const allowed = res[0] === 1;
        return {
          allowed,
          remaining: Math.max(0, limit - res[1]),
          retryAfterSec: allowed ? 0 : Math.ceil(windowMs / 1000),
        };
      } catch {
        return {
          allowed: !failClosed,
          remaining: failClosed ? 0 : limit,
          retryAfterSec: failClosed ? Math.ceil(windowMs / 1000) : 0,
        };
      }
    }

    const bucket = this.memoryBuckets.get(key) ?? [];
    const cutoff = now - windowMs;
    while (bucket.length > 0 && bucket[0] <= cutoff) bucket.shift();
    if (bucket.length >= limit) {
      this.memoryBuckets.set(key, bucket);
      return { allowed: false, remaining: 0, retryAfterSec: Math.ceil(windowMs / 1000) };
    }
    bucket.push(now);
    this.memoryBuckets.set(key, bucket);
    return { allowed: true, remaining: Math.max(0, limit - bucket.length), retryAfterSec: 0 };
  }
}

export class AdminTokenService {
  private readonly secretKey: Uint8Array;

  constructor(env: AppEnv) {
    // Strictly separate signing key from player JWT_SECRET so player tokens can never cross into admin routes
    const rawKey =
      env.ADMIN_JWT_SECRET && env.ADMIN_JWT_SECRET.trim().length >= 32
        ? env.ADMIN_JWT_SECRET.trim()
        : crypto.createHmac("sha256", env.JWT_SECRET).update("carrom-clash-admin-v1").digest("hex");
    this.secretKey = new TextEncoder().encode(rawKey);
  }

  async signToken(claims: CarromAdminClaims): Promise<string> {
    return new SignJWT({
      email: claims.email,
      displayName: claims.displayName,
      role: claims.role,
    })
      .setProtectedHeader({ alg: "HS256" })
      .setSubject(claims.sub)
      .setIssuer("carrom-clash-admin")
      .setAudience("carrom-clash-admin-console")
      .setIssuedAt()
      .setExpirationTime("8h")
      .sign(this.secretKey);
  }

  async verifyToken(token: string): Promise<CarromAdminClaims | null> {
    try {
      const { payload } = await jwtVerify(token, this.secretKey, {
        issuer: "carrom-clash-admin",
        audience: "carrom-clash-admin-console",
      });
      if (typeof payload.sub !== "string" || typeof payload.email !== "string") return null;
      const role = payload.role as CarromAdminRole;
      if (!["OWNER", "LIVE_OPS", "SUPPORT", "MODERATOR"].includes(role)) return null;
      return {
        sub: payload.sub,
        email: payload.email,
        displayName: typeof payload.displayName === "string" ? payload.displayName : payload.email,
        role,
      };
    } catch {
      return null;
    }
  }
}

export function buildSessionCookieHeaders(
  token: string,
  csrfToken: string,
  isProduction: boolean,
  maxAgeSec = 8 * 3600
): string[] {
  const securePart = isProduction ? "; Secure" : "";
  return [
    `${ADMIN_SESSION_COOKIE}=${encodeURIComponent(token)}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${maxAgeSec}${securePart}`,
    `${ADMIN_CSRF_COOKIE}=${encodeURIComponent(csrfToken)}; Path=/; SameSite=Lax; Max-Age=${maxAgeSec}${securePart}`,
  ];
}

export function buildClearSessionCookieHeaders(isProduction: boolean): string[] {
  const securePart = isProduction ? "; Secure" : "";
  return [
    `${ADMIN_SESSION_COOKIE}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0${securePart}`,
    `${ADMIN_CSRF_COOKIE}=; Path=/; SameSite=Lax; Max-Age=0${securePart}`,
  ];
}

export async function requireCarromAdmin(
  req: FastifyRequest,
  reply: FastifyReply,
  tokens: AdminTokenService,
  allowedRoles: readonly CarromAdminRole[]
): Promise<CarromAdminClaims | null> {
  const cookies = parseCookieHeader(req.headers.cookie);
  const authHeader = req.headers.authorization;
  const usingBearer = Boolean(authHeader?.startsWith("Bearer "));
  const rawToken = usingBearer
    ? authHeader!.slice(7).trim()
    : cookies[ADMIN_SESSION_COOKIE] ?? "";

  if (!rawToken) {
    reply.code(401).send({
      statusCode: 401,
      code: "ADMIN_UNAUTHORIZED",
      message: "Sign in to access Carrom Clash Admin.",
    });
    return null;
  }

  // Enforce CSRF double-submit check whenever authenticating via cookie on state-mutating methods
  const method = req.method.toUpperCase();
  if (!usingBearer && !["GET", "HEAD", "OPTIONS"].includes(method)) {
    const csrfCookie = cookies[ADMIN_CSRF_COOKIE] ?? "";
    const csrfHeader = String(req.headers["x-csrf-token"] ?? "");
    if (!csrfCookie || !csrfHeader || !safeTimingEqual(csrfCookie, csrfHeader)) {
      reply.code(403).send({
        statusCode: 403,
        code: "CSRF_TOKEN_INVALID",
        message: "Security token mismatch. Please refresh and try again.",
      });
      return null;
    }
  }

  const claims = await tokens.verifyToken(rawToken);
  if (!claims) {
    reply.code(401).send({
      statusCode: 401,
      code: "ADMIN_SESSION_EXPIRED",
      message: "Your session expired. Please sign in again.",
    });
    return null;
  }

  if (!allowedRoles.includes(claims.role)) {
    reply.code(403).send({
      statusCode: 403,
      code: "ADMIN_ROLE_FORBIDDEN",
      message: "Your account role does not allow this action.",
    });
    return null;
  }

  return claims;
}

export function verifyAudioDataUrlMagicBytes(dataUrl: string): { valid: boolean; reason?: string } {
  const commaIdx = dataUrl.indexOf(",");
  const b64 = commaIdx >= 0 ? dataUrl.slice(commaIdx + 1) : dataUrl;
  const buf = Buffer.from(b64, "base64");
  if (buf.length < 12) return { valid: false, reason: "Audio file is too small." };
  if (buf.length > 256 * 1024) return { valid: false, reason: "Audio clip must be 256 KB or smaller." };
  if (buf.subarray(0, 4).toString("ascii") === "RIFF" && buf.subarray(8, 12).toString("ascii") === "WAVE") {
    return { valid: true };
  }
  if (buf.subarray(0, 4).toString("ascii") === "OggS") return { valid: true };
  if (buf[0] === 0x1a && buf[1] === 0x45 && buf[2] === 0xdf && buf[3] === 0xa3) return { valid: true };
  if (
    buf.subarray(0, 3).toString("ascii") === "ID3" ||
    (buf[0] === 0xff && (buf[1] === 0xfb || buf[1] === 0xf3 || buf[1] === 0xf2))
  ) {
    return { valid: true };
  }
  return { valid: false, reason: "Unsupported audio file format. Upload WAV, MP3, OGG, or WebM." };
}
