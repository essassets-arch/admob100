import crypto from "node:crypto";
import { SignJWT, jwtVerify, createRemoteJWKSet } from "jose";
import type { AppEnv } from "../../config/env.js";

export type AuthProviderName = "guest" | "google" | "apple" | "facebook" | "snapchat";
export type SocialOAuthProvider = "google" | "apple" | "facebook" | "snapchat";

export interface AccessTokenClaims {
  sub: string;
  role: "PLAYER" | "MODERATOR" | "ADMIN";
  provider: AuthProviderName;
}

export interface AdminTokenClaims {
  sub: string;
  email: string;
  adminRole: "SUPER_ADMIN" | "LIVEOPS_EDITOR" | "CHAT_MODERATOR";
}

export interface VerifiedOAuthIdentity {
  provider: SocialOAuthProvider;
  subject: string;
  emailMasked?: string;
  suggestedName?: string;
  avatarUrl?: string;
}

const GOOGLE_JWKS = createRemoteJWKSet(new URL("https://www.googleapis.com/oauth2/v3/certs"));
const APPLE_JWKS = createRemoteJWKSet(new URL("https://appleid.apple.com/auth/keys"));
const FACEBOOK_JWKS = createRemoteJWKSet(new URL("https://limited.facebook.com/.well-known/oauth/openid/jwks/"));

export function sha256Hex(raw: string): string {
  return crypto.createHash("sha256").update(raw).digest("hex");
}

export function generateOpaqueRefreshToken(): string {
  return crypto.randomBytes(36).toString("base64url");
}

export function maskEmail(email?: string): string | undefined {
  if (!email || !email.includes("@")) return undefined;
  const [local, domain] = email.split("@");
  const head = local.slice(0, 2);
  return `${head}***@${domain}`;
}

export class TokenService {
  private readonly secretKey: Uint8Array;
  private readonly env: AppEnv;

  constructor(env: AppEnv) {
    this.env = env;
    this.secretKey = new TextEncoder().encode(env.JWT_SECRET);
  }

  async signAccessToken(claims: AccessTokenClaims): Promise<string> {
    return new SignJWT({ role: claims.role, provider: claims.provider })
      .setProtectedHeader({ alg: "HS256" })
      .setSubject(claims.sub)
      .setIssuer("inkclash-aws-api")
      .setAudience("inkclash-client")
      .setIssuedAt()
      .setExpirationTime("15m")
      .sign(this.secretKey);
  }

  async verifyAccessToken(token: string): Promise<AccessTokenClaims> {
    const { payload } = await jwtVerify(token, this.secretKey, {
      issuer: "inkclash-aws-api",
      audience: "inkclash-client",
    });
    if (!payload.sub) throw new Error("INVALID_TOKEN_SUB");
    return {
      sub: payload.sub,
      role: (payload.role as AccessTokenClaims["role"]) || "PLAYER",
      provider: (payload.provider as AuthProviderName) || "guest",
    };
  }

  async signAdminAccessToken(claims: AdminTokenClaims): Promise<string> {
    return new SignJWT({ email: claims.email, adminRole: claims.adminRole })
      .setProtectedHeader({ alg: "HS256" })
      .setSubject(claims.sub)
      .setIssuer("inkclash-aws-api")
      .setAudience("inkclash-admin")
      .setIssuedAt()
      .setExpirationTime("60m")
      .sign(this.secretKey);
  }

  async verifyAdminAccessToken(token: string): Promise<AdminTokenClaims> {
    const { payload } = await jwtVerify(token, this.secretKey, {
      issuer: "inkclash-aws-api",
      audience: "inkclash-admin",
    });
    if (!payload.sub || typeof payload.email !== "string" || typeof payload.adminRole !== "string") {
      throw new Error("INVALID_ADMIN_TOKEN");
    }
    return {
      sub: payload.sub,
      email: payload.email,
      adminRole: payload.adminRole as AdminTokenClaims["adminRole"],
    };
  }

  /**
   * Verifies Google, Apple, Facebook (OIDC Limited Login JWKS), or Snapchat (OAuth 2.0 + PKCE `/v1/me`).
   * Dev synthetic tokens (`dev-<provider>:<subId>`) are accepted ONLY when `ALLOW_DEV_OAUTH_TOKENS=true`
   * in non-production environments (hard-blocked at startup in production).
   */
  async verifyOAuthIdToken(provider: SocialOAuthProvider, idToken: string): Promise<VerifiedOAuthIdentity> {
    if (this.env.ALLOW_DEV_OAUTH_TOKENS && this.env.NODE_ENV !== "production") {
      const prefix = `dev-${provider}:`;
      if (idToken.startsWith(prefix) && idToken.length > prefix.length + 2) {
        const sub = idToken.slice(prefix.length).trim();
        return {
          provider,
          subject: sub,
          emailMasked: maskEmail(`${sub}@example.com`),
          suggestedName: sub.slice(0, 24),
        };
      }
    }

    if (provider === "snapchat") {
      // Official Snap OAuth 2.0 user profile introspection (replaces deprecated wrapper Login Kit SDK)
      const res = await fetch("https://kit.snapchat.com/v1/me", {
        method: "POST",
        headers: {
          Authorization: `Bearer ${idToken}`,
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ query: "{me{externalId displayName bitmoji{avatar}}}" }),
        signal: AbortSignal.timeout(8000),
      });
      if (!res.ok) throw new Error("SNAPCHAT_OAUTH_REJECTED");
      const json = (await res.json()) as {
        data?: { me?: { externalId?: string; displayName?: string; bitmoji?: { avatar?: string } } };
      };
      const me = json.data?.me;
      if (!me?.externalId) throw new Error("SNAPCHAT_MISSING_EXTERNAL_ID");
      return {
        provider: "snapchat",
        subject: me.externalId,
        suggestedName: me.displayName?.slice(0, 32),
        avatarUrl: me.bitmoji?.avatar,
      };
    }

    const jwks = provider === "google" ? GOOGLE_JWKS : provider === "apple" ? APPLE_JWKS : FACEBOOK_JWKS;
    const issuers =
      provider === "google"
        ? ["https://accounts.google.com", "accounts.google.com"]
        : provider === "apple"
          ? ["https://appleid.apple.com"]
          : ["https://www.facebook.com", "https://limited.facebook.com"];
    const rawAudiences =
      provider === "google"
        ? this.env.GOOGLE_CLIENT_IDS
        : provider === "apple"
          ? this.env.APPLE_CLIENT_IDS
          : this.env.FACEBOOK_APP_IDS;
    const audiences = rawAudiences
      .split(",")
      .map((s) => s.trim())
      .filter(Boolean);

    if (this.env.NODE_ENV === "production" && audiences.length === 0) {
      throw new Error(`OAUTH_${provider.toUpperCase()}_AUDIENCE_UNCONFIGURED`);
    }

    const { payload } = await jwtVerify(idToken, jwks, {
      issuer: issuers,
      ...(audiences.length > 0 ? { audience: audiences } : {}),
    });

    if (!payload.sub) throw new Error("OAUTH_MISSING_SUBJECT");
    const email = typeof payload.email === "string" ? payload.email : undefined;
    const name = typeof payload.name === "string" ? payload.name : undefined;
    return {
      provider,
      subject: payload.sub,
      emailMasked: maskEmail(email),
      suggestedName: name,
    };
  }
}
