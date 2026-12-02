import crypto from "node:crypto";
import { createRemoteJWKSet, jwtVerify, SignJWT } from "jose";
import type { AppEnv } from "../../config/env.js";

export interface AccessTokenClaims {
  sub: string;
  role: string;
  provider: string;
}

export type SocialOAuthProvider = "google" | "apple" | "facebook" | "snapchat";

export interface VerifiedOAuthIdentity {
  provider: SocialOAuthProvider;
  subject: string;
  emailMasked?: string;
  displayName?: string;
  avatarUrl?: string;
  avatarProvider?: "default" | "google" | "snapchat_bitmoji" | "facebook" | "apple";
}

function sanitizeSafeAvatarUrl(raw: unknown): string | undefined {
  if (typeof raw !== "string" || raw.length < 10 || raw.length > 512) return undefined;
  try {
    const u = new URL(raw);
    if (u.protocol !== "https:") return undefined;
    const host = u.hostname.toLowerCase();
    const allowedSuffixes = [
      "googleusercontent.com",
      "fbcdn.net",
      "fbsbx.com",
      "bitmoji.com",
      "sc-cdn.net",
      "snapchat.com",
    ];
    if (!allowedSuffixes.some((s) => host === s || host.endsWith("." + s))) {
      return undefined;
    }
    return u.toString();
  } catch {
    return undefined;
  }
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
    const gIds = env.GOOGLE_CLIENT_IDS.split(",")
      .map((s) => s.trim())
      .filter(Boolean);
    if (env.GOOGLE_OAUTH_CLIENT_ID.trim() && !gIds.includes(env.GOOGLE_OAUTH_CLIENT_ID.trim())) {
      gIds.push(env.GOOGLE_OAUTH_CLIENT_ID.trim());
    }
    this.googleClientIds = gIds;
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
    provider: SocialOAuthProvider,
    idToken: string,
    fromBroker = false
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
      const devAvatar = parts.length > 4 ? sanitizeSafeAvatarUrl(parts.slice(4).join(":").trim()) : undefined;
      if (!subject || subject.length < 3) {
        throw Object.assign(new Error("Invalid dev OAuth token."), { statusCode: 400 });
      }
      return {
        provider,
        subject: `${provider}_${subject}`,
        emailMasked: maskEmail(email),
        displayName,
        avatarUrl: devAvatar,
        avatarProvider:
          provider === "snapchat"
            ? "snapchat_bitmoji"
            : provider === "google" || provider === "facebook" || provider === "apple"
              ? provider
              : "default",
      };
    }

    if (provider === "snapchat") {
      if (!this.env.SNAPCHAT_CLIENT_ID) {
        throw Object.assign(
          new Error("OAuth snapchat production client ID is not configured on this server."),
          { statusCode: 503 }
        );
      }
      if (this.env.NODE_ENV === "production" && !fromBroker) {
        throw Object.assign(
          new Error("Snapchat sign-in must use the server OAuth PKCE broker flow."),
          { statusCode: 400, code: "USE_OAUTH_BROKER" }
        );
      }
      const res = await fetch("https://kit.snapchat.com/v1/me", {
        method: "POST",
        headers: {
          Authorization: `Bearer ${idToken}`,
          "Content-Type": "application/json",
        },
        body: JSON.stringify({
          query: "{ me { externalId displayName bitmoji { avatar } } }",
        }),
        signal: AbortSignal.timeout(5000),
      });
      if (!res.ok) {
        throw Object.assign(new Error("Snapchat Login Kit token verification failed."), { statusCode: 401 });
      }
      const body = (await res.json()) as {
        data?: { me?: { externalId?: string; displayName?: string; bitmoji?: { avatar?: string } } };
      };
      const me = body?.data?.me;
      if (!me?.externalId) {
        throw Object.assign(new Error("Snapchat token missing externalId."), { statusCode: 401 });
      }
      return {
        provider: "snapchat",
        subject: me.externalId,
        displayName: typeof me.displayName === "string" ? me.displayName.slice(0, 32) : undefined,
        avatarUrl: sanitizeSafeAvatarUrl(me.bitmoji?.avatar),
        avatarProvider: "snapchat_bitmoji",
      };
    }

    if (provider === "facebook") {
      if (!this.env.FACEBOOK_APP_ID || !this.env.FACEBOOK_APP_SECRET) {
        throw Object.assign(
          new Error("OAuth facebook production app credentials are not configured on this server."),
          { statusCode: 503 }
        );
      }
      const appToken = `${this.env.FACEBOOK_APP_ID}|${this.env.FACEBOOK_APP_SECRET}`;
      const dbgUrl = `https://graph.facebook.com/debug_token?input_token=${encodeURIComponent(idToken)}&access_token=${encodeURIComponent(appToken)}`;
      const dbgRes = await fetch(dbgUrl, { signal: AbortSignal.timeout(5000) });
      if (!dbgRes.ok) {
        throw Object.assign(new Error("Facebook token inspection failed."), { statusCode: 401 });
      }
      const dbg = (await dbgRes.json()) as { data?: { is_valid?: boolean; app_id?: string; user_id?: string } };
      if (!dbg?.data?.is_valid || dbg.data.app_id !== this.env.FACEBOOK_APP_ID || !dbg.data.user_id) {
        throw Object.assign(new Error("Invalid Facebook access token."), { statusCode: 401 });
      }
      const meUrl = `https://graph.facebook.com/v20.0/me?fields=id,name,email,picture.width(256).height(256)&access_token=${encodeURIComponent(idToken)}`;
      const meRes = await fetch(meUrl, { signal: AbortSignal.timeout(5000) });
      const me = meRes.ok
        ? ((await meRes.json()) as { id?: string; name?: string; email?: string; picture?: { data?: { url?: string } } })
        : {};
      return {
        provider: "facebook",
        subject: dbg.data.user_id,
        emailMasked: maskEmail(me.email),
        displayName: typeof me.name === "string" ? me.name.slice(0, 32) : undefined,
        avatarUrl: sanitizeSafeAvatarUrl(me.picture?.data?.url),
        avatarProvider: "facebook",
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
      avatarUrl: provider === "google" ? sanitizeSafeAvatarUrl(payload.picture) : undefined,
      avatarProvider: provider === "google" ? "google" : "apple",
    };
  }
}
