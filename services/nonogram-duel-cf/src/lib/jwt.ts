export interface AuthTokenPayload {
  sub: string;
  name: string;
  iat: number;
  exp: number;
}

const encoder = new TextEncoder();
const decoder = new TextDecoder();

function b64UrlEncode(bytes: Uint8Array): string {
  let binary = "";
  for (let i = 0; i < bytes.length; i++) binary += String.fromCharCode(bytes[i]);
  return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/g, "");
}

function b64UrlDecode(str: string): Uint8Array {
  const padded = str.replace(/-/g, "+").replace(/_/g, "/") + "===".slice((str.length + 3) % 4);
  const binary = atob(padded);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
  return bytes;
}

async function importHmacKey(secret: string): Promise<CryptoKey> {
  return crypto.subtle.importKey("raw", encoder.encode(secret), { name: "HMAC", hash: "SHA-256" }, false, ["sign", "verify"]);
}

export async function sha256Hex(input: string): Promise<string> {
  const digest = await crypto.subtle.digest("SHA-256", encoder.encode(input));
  return Array.from(new Uint8Array(digest))
    .map((b) => b.toString(16).padStart(2, "0"))
    .join("");
}

export async function signJwt(payload: Omit<AuthTokenPayload, "iat" | "exp">, secret: string, ttlSec = 60 * 60 * 24 * 30): Promise<string> {
  const now = Math.floor(Date.now() / 1000);
  const fullPayload: AuthTokenPayload = { ...payload, iat: now, exp: now + ttlSec };
  const h = b64UrlEncode(encoder.encode(JSON.stringify({ alg: "HS256", typ: "JWT" })));
  const p = b64UrlEncode(encoder.encode(JSON.stringify(fullPayload)));
  const data = `${h}.${p}`;
  const sig = await crypto.subtle.sign("HMAC", await importHmacKey(secret), encoder.encode(data));
  return `${data}.${b64UrlEncode(new Uint8Array(sig))}`;
}

export async function verifyJwt(token: string, secret: string): Promise<AuthTokenPayload | null> {
  const parts = token.split(".");
  if (parts.length !== 3) return null;
  try {
    const valid = await crypto.subtle.verify(
      "HMAC",
      await importHmacKey(secret),
      b64UrlDecode(parts[2]),
      encoder.encode(`${parts[0]}.${parts[1]}`),
    );
    if (!valid) return null;
    const payload = JSON.parse(decoder.decode(b64UrlDecode(parts[1]))) as AuthTokenPayload;
    if (!payload.sub || typeof payload.exp !== "number" || payload.exp < Math.floor(Date.now() / 1000)) return null;
    return payload;
  } catch {
    return null;
  }
}

export function extractBearerToken(request: Request): string | null {
  const auth = request.headers.get("Authorization");
  if (auth && auth.startsWith("Bearer ")) {
    const tok = auth.slice(7).trim();
    if (tok.length > 0) return tok;
  }
  const qp = new URL(request.url).searchParams.get("token");
  return qp && qp.length > 0 ? qp : null;
}

const ROOM_ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

export function generateNonogramRoomCode(): string {
  const bytes = new Uint8Array(3);
  crypto.getRandomValues(bytes);
  let suffix = "";
  for (let i = 0; i < 3; i++) suffix += ROOM_ALPHABET[bytes[i] % ROOM_ALPHABET.length];
  return `NONO-${suffix}`;
}

export function generateSecureId(prefix: string): string {
  return `${prefix}_${crypto.randomUUID().replace(/-/g, "").slice(0, 16)}`;
}

export function resolveJwtSecret(env: { JWT_SECRET?: string; APP_ENV?: string }): string {
  if (env.JWT_SECRET && env.JWT_SECRET.length >= 16) return env.JWT_SECRET;
  if (env.APP_ENV === "production") {
    throw new Error("JWT_SECRET is required in production.");
  }
  return "local-dev-ephemeral-emperor-nonogram-secret-2026";
}
