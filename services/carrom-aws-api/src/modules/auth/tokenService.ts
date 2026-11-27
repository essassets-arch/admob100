import crypto from "node:crypto";
import { createRemoteJWKSet, jwtVerify, SignJWT } from "jose";
import type { AppEnv } from "../../config/env.js";

export interface AccessTokenClaims {
  sub: string;
  role: string;
  provider: string;
}

export interface VerifiedOAuthIdentity {
  provider: "google" | "apple";
  subject: string;
  emailMasked?: string;
  displayName?: string;
}

const GOOGLE_JWKS = createRemoteJWKSet(new URL("https://www.googleapis.com/oauth2/v3/certs"));
const APPLE_JWKS = createRemoteJWKSet(new URL("https://appleid.apple.com/auth/keys"));

export function sha256Hex(raw: string): string {
  return crypto.createHash("sha256").update(raw).digest("hex");
}

export function maskEmail(email?: string): string | undefined {
  if (!email || !email.includes("@")) return undefined;
  const [local, domain] = email.split("@");
  if (!local || !domain) return undefined;
  const prefix = local.slice(0, Math.min(2, local.length));
  return `${prefix}***@${domain}`;
}

export class TokenService {
  private readonly secretKey: Uint8Array;
  private readonly googleClientIds: string[];
  private readonly appleClientIds: string[];

  constructor(private readonly env: AppEnv) {
    this.secretKey = new TextEncoder().encode(env.JWT_SECRET);
    this.googleClientIds = env.GOOGLE_CLIENT_IDS.split(",")
      .map((s) => s.trim())
      .filter(Boolean);
    this.appleClientIds = env.APPLE_CLIENT_IDS.split(",")
      .map((s) => s.trim())
      .filter(Boolean);
  }

  async signAccessToken(claims: AccessTokenClaims): Promise<string> {
    return new SignJWT({ role: claims.role, provider: claims.provider })
      .setProtectedHeader({ alg: "HS256" })
      .setSubject(claims.sub)
      .setIssuer("carrom-clash-api")
      .setAudience("carrom-clash-client")
      .setIssuedAt()
      .setExpirationTime("15m")
      .sign(this.secretKey);
  }

  async verifyAccessToken(token: string): Promise<AccessTokenClaims | null> {
    try {
      const { payload } = await jwtVerify(token, this.secretKey, {
        issuer: "carrom-clash-api",
        audience: "carrom-clash-client",
      });
      if (typeof payload.sub !== "string") return null;
      return {
        sub: payload.sub,
        role: typeof payload.role === "string" ? payload.role : "PLAYER",
        provider: typeof payload.provider === "string" ? payload.provider : "guest",
      };
    } catch {
      return null;
    }
  }

  generateRefreshToken(): { raw: string; hash: string } {
    const raw = `crt_${crypto.randomBytes(36).toString("base64url")}`;
    return { raw, hash: sha256Hex(raw) };
  }

  async verifyOAuthToken(
    provider: "google" | "apple",
    idToken: string
  ): Promise<VerifiedOAuthIdentity> {
    // Dev/test synthetic token strictly blocked in production
    if (idToken.startsWith("dev:")) {
      if (this.env.NODE_ENV === "production" || !this.env.ALLOW_DEV_OAUTH_TOKENS) {
        throw Object.assign(new Error("Dev OAuth tokens are disabled."), { statusCode: 403 });
      }
      const parts = idToken.split(":");
      const subject = parts[1]?.trim();
      const email = parts[2]?.trim();
      const displayName = parts[3]?.trim();
      if (!subject || subject.length < 3) {
        throw Object.assign(new Error("Invalid dev OAuth token."), { statusCode: 400 });
      }
      return {
        provider,
        subject: `${provider}_${subject}`,
        emailMasked: maskEmail(email),
        displayName,
      };
    }

    const audiences = provider === "google" ? this.googleClientIds : this.appleClientIds;
    if (audiences.length === 0) {
      throw Object.assign(
        new Error(`OAuth ${provider} client IDs are not configured on this server.`),
        { statusCode: 503 }
      );
    }

    const jwks = provider === "google" ? GOOGLE_JWKS : APPLE_JWKS;
    const issuer =
      provider === "google"
        ? ["https://accounts.google.com", "accounts.google.com"]
        : "https://appleid.apple.com";

    const { payload } = await jwtVerify(idToken, jwks, {
      issuer,
      audience: audiences,
    });
    if (typeof payload.sub !== "string" || !payload.sub) {
      throw Object.assign(new Error("OAuth token missing subject claim."), { statusCode: 401 });
    }
    return {
      provider,
      subject: payload.sub,
      emailMasked: maskEmail(typeof payload.email === "string" ? payload.email : undefined),
      displayName: typeof payload.name === "string" ? payload.name.slice(0, 32) : undefined,
    };
  }
}
