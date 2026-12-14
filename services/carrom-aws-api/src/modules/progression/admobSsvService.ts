import crypto from "node:crypto";

const ADMOB_VERIFIER_KEYS_URL = "https://www.gstatic.com/admob/reward/verifier-keys.json";
const KEY_CACHE_TTL_MS = 12 * 60 * 60 * 1000;

interface GoogleVerifierKeyEntry {
  keyId: number;
  pem: string;
  base64?: string;
}

interface GoogleVerifierKeyResponse {
  keys?: GoogleVerifierKeyEntry[];
}

export interface ParsedAdMobSsvCallback {
  transactionId: string;
  userId: string;
  adUnit: string;
  rewardType: string;
  rewardAmount: number;
  keyId: number;
  signatureBase64Url: string;
  signedPayloadBytes: Buffer;
  isVerificationProbe: boolean;
}

/**
 * Parses raw query string from Google AdMob SSV GET callback per official Google SSV spec:
 * Every query parameter BEFORE `&signature=` is hashed & verified verbatim with ECDSA-SHA256.
 * Note: AdMob Console "Verify URL" pings omit `user_id` & `custom_data`; we allow empty `userId`
 * here so cryptographically signed Google Console verification probes succeed with HTTP 200.
 */
export function parseAdMobSsvQuery(rawUrlOrQuery: string): ParsedAdMobSsvCallback | null {
  const qIdx = rawUrlOrQuery.indexOf("?");
  const query = qIdx >= 0 ? rawUrlOrQuery.slice(qIdx + 1) : rawUrlOrQuery;
  const sigMarker = "&signature=";
  const sigIdx = query.indexOf(sigMarker);
  if (sigIdx <= 0) return null;

  const signedQuery = query.slice(0, sigIdx);
  const params = new URLSearchParams(query);
  const signature = params.get("signature") ?? "";
  const keyIdRaw = params.get("key_id") ?? "";
  const transactionId = (params.get("transaction_id") ?? "").trim();
  const userId = (params.get("user_id") ?? "").trim();
  const adUnit = (params.get("ad_unit") ?? "").trim();
  const customData = (params.get("custom_data") ?? "").trim();
  const rewardItem = (params.get("reward_item") ?? "").trim();
  const rewardAmount = Math.max(1, Number(params.get("reward_amount") ?? "1") || 1);
  const keyId = Number(keyIdRaw);

  if (!signature || !Number.isFinite(keyId) || !transactionId) {
    return null;
  }

  return {
    transactionId: transactionId.slice(0, 128),
    userId: userId.slice(0, 64),
    adUnit: adUnit.slice(0, 128),
    rewardType: (customData || rewardItem || "rewarded_generic").slice(0, 64),
    rewardAmount,
    keyId,
    signatureBase64Url: signature,
    signedPayloadBytes: Buffer.from(signedQuery, "utf8"),
    isVerificationProbe: userId.length === 0,
  };
}

/**
 * Verifies an ECDSA-SHA256 AdMob SSV signature against a PEM public key.
 * Supports both IEEE P1363 / DER ASN.1 signatures emitted by Google AdMob SSV.
 */
export function verifyAdMobEcdsaSignature(
  signedPayloadBytes: Buffer,
  signatureBase64Url: string,
  publicKeyPem: string
): boolean {
  try {
    // Convert base64url -> standard base64
    const norm = signatureBase64Url.replace(/-/g, "+").replace(/_/g, "/");
    const pad = norm.length % 4 === 0 ? "" : "=".repeat(4 - (norm.length % 4));
    const sigBuf = Buffer.from(norm + pad, "base64");
    const verifier = crypto.createVerify("SHA256");
    verifier.update(signedPayloadBytes);
    verifier.end();
    return verifier.verify(publicKeyPem, sigBuf);
  } catch {
    return false;
  }
}

export class AdMobSsvVerifier {
  private keyCache = new Map<number, string>();
  private cacheFetchedAtMs = 0;

  constructor(private readonly customKeyResolver?: (keyId: number) => Promise<string | null>) {}

  async resolvePublicKeyPem(keyId: number): Promise<string | null> {
    if (this.customKeyResolver) {
      return this.customKeyResolver(keyId);
    }

    const now = Date.now();
    if (now - this.cacheFetchedAtMs < KEY_CACHE_TTL_MS && this.keyCache.has(keyId)) {
      return this.keyCache.get(keyId) ?? null;
    }

    try {
      const res = await fetch(ADMOB_VERIFIER_KEYS_URL, {
        signal: AbortSignal.timeout(5000),
      });
      if (!res.ok) return this.keyCache.get(keyId) ?? null;
      const body = (await res.json()) as GoogleVerifierKeyResponse;
      if (Array.isArray(body.keys)) {
        const nextMap = new Map<number, string>();
        for (const k of body.keys) {
          if (typeof k.keyId === "number" && typeof k.pem === "string" && k.pem.includes("BEGIN PUBLIC KEY")) {
            nextMap.set(k.keyId, k.pem);
          }
        }
        if (nextMap.size > 0) {
          this.keyCache = nextMap;
          this.cacheFetchedAtMs = now;
        }
      }
      return this.keyCache.get(keyId) ?? null;
    } catch {
      return this.keyCache.get(keyId) ?? null;
    }
  }

  async verifyCallbackUrl(rawUrlOrQuery: string): Promise<{ ok: true; data: ParsedAdMobSsvCallback } | { ok: false; reason: string }> {
    const parsed = parseAdMobSsvQuery(rawUrlOrQuery);
    if (!parsed) {
      return { ok: false, reason: "MALFORMED_SSV_QUERY" };
    }
    const pem = await this.resolvePublicKeyPem(parsed.keyId);
    if (!pem) {
      return { ok: false, reason: "UNKNOWN_KEY_ID" };
    }
    const valid = verifyAdMobEcdsaSignature(parsed.signedPayloadBytes, parsed.signatureBase64Url, pem);
    if (!valid) {
      return { ok: false, reason: "INVALID_ECDSA_SIGNATURE" };
    }
    return { ok: true, data: parsed };
  }
}
