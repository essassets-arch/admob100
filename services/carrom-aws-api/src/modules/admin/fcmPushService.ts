import crypto from "node:crypto";
import type { AppEnv } from "../../config/env.js";
import type { AdminPushCampaignRecord, AdminPushDeviceRecord } from "./adminTypes.js";

interface GoogleServiceAccount {
  project_id: string;
  client_email: string;
  private_key: string;
  token_uri?: string;
}

export interface PushProviderStatus {
  fcmConfigured: boolean;
  pushCenterConfigured: boolean;
  mode: "FCM_LIVE" | "PUSH_CENTER" | "TEST_PREVIEW";
  projectId: string | null;
  pushCenterUrl: string | null;
}

export interface PushDispatchResult {
  status: AdminPushCampaignRecord["status"];
  deliveryMode: "FCM_LIVE" | "PUSH_CENTER" | "TEST_PREVIEW";
  targetedDevices: number;
  deliveredCount: number;
  failedCount: number;
  invalidTokens: string[];
  errorSummary: string | null;
}

function parseServiceAccount(raw?: string): GoogleServiceAccount | null {
  const trimmed = raw?.trim();
  if (!trimmed) return null;
  const candidates: string[] = [trimmed];
  if (!trimmed.startsWith("{")) {
    try {
      candidates.push(Buffer.from(trimmed, "base64").toString("utf8"));
    } catch {
      // ignore invalid base64
    }
  }
  for (const candidate of candidates) {
    try {
      const obj = JSON.parse(candidate) as Partial<GoogleServiceAccount>;
      if (
        typeof obj.project_id === "string" &&
        obj.project_id.trim() &&
        typeof obj.client_email === "string" &&
        obj.client_email.trim() &&
        typeof obj.private_key === "string" &&
        obj.private_key.includes("PRIVATE KEY")
      ) {
        return {
          project_id: obj.project_id.trim(),
          client_email: obj.client_email.trim(),
          private_key: obj.private_key.replace(/\\n/g, "\n"),
          token_uri:
            typeof obj.token_uri === "string" && obj.token_uri.startsWith("https://")
              ? obj.token_uri
              : "https://oauth2.googleapis.com/token",
        };
      }
    } catch {
      // try next candidate
    }
  }
  return null;
}

function b64url(input: Buffer | string): string {
  return Buffer.from(input).toString("base64url");
}

export class CarromPushDispatcher {
  private readonly serviceAccount: GoogleServiceAccount | null;
  private readonly pushCenterUrl: string | null;
  private readonly pushCenterToken: string | null;
  private readonly fetchImpl: typeof fetch;
  private cachedAccessToken: { token: string; expiresAtMs: number } | null = null;

  constructor(env: AppEnv, fetchImpl: typeof fetch = fetch) {
    this.serviceAccount = parseServiceAccount(env.FCM_SERVICE_ACCOUNT_JSON);
    const centerUrl = env.ESS_PUSH_API_URL?.trim().replace(/\/+$/, "") || "";
    const centerTok = env.ESS_PUSH_ADMIN_TOKEN?.trim() || "";
    this.pushCenterUrl = centerUrl && centerTok ? centerUrl : null;
    this.pushCenterToken = centerUrl && centerTok ? centerTok : null;
    this.fetchImpl = fetchImpl;
  }

  getProviderStatus(): PushProviderStatus {
    if (this.serviceAccount) {
      return {
        fcmConfigured: true,
        pushCenterConfigured: Boolean(this.pushCenterUrl),
        mode: "FCM_LIVE",
        projectId: this.serviceAccount.project_id,
        pushCenterUrl: this.pushCenterUrl,
      };
    }
    if (this.pushCenterUrl) {
      return {
        fcmConfigured: false,
        pushCenterConfigured: true,
        mode: "PUSH_CENTER",
        projectId: "ess-multigame-notifications",
        pushCenterUrl: this.pushCenterUrl,
      };
    }
    return {
      fcmConfigured: false,
      pushCenterConfigured: false,
      mode: "TEST_PREVIEW",
      projectId: "ess-multigame-notifications",
      pushCenterUrl: null,
    };
  }

  private async getFcmAccessToken(): Promise<string> {
    if (!this.serviceAccount) {
      throw new Error("FCM service account is not configured.");
    }
    const nowMs = Date.now();
    if (this.cachedAccessToken && this.cachedAccessToken.expiresAtMs - nowMs > 300_000) {
      return this.cachedAccessToken.token;
    }

    const iat = Math.floor(nowMs / 1000);
    const exp = iat + 3600;
    const tokenUri = this.serviceAccount.token_uri || "https://oauth2.googleapis.com/token";
    const header = b64url(JSON.stringify({ alg: "RS256", typ: "JWT" }));
    const claims = b64url(
      JSON.stringify({
        iss: this.serviceAccount.client_email,
        scope: "https://www.googleapis.com/auth/firebase.messaging",
        aud: tokenUri,
        iat,
        exp,
      })
    );
    const unsigned = `${header}.${claims}`;
    const signer = crypto.createSign("RSA-SHA256");
    signer.update(unsigned);
    signer.end();
    const signature = signer.sign(this.serviceAccount.private_key).toString("base64url");
    const assertion = `${unsigned}.${signature}`;

    const body = new URLSearchParams({
      grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer",
      assertion,
    });
    const res = await this.fetchImpl(tokenUri, {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: body.toString(),
      signal: AbortSignal.timeout(8000),
    });
    if (!res.ok) {
      const txt = await res.text().catch(() => "");
      throw new Error(`Google OAuth token exchange failed (${res.status}): ${txt.slice(0, 180)}`);
    }
    const data = (await res.json()) as { access_token?: string; expires_in?: number };
    if (!data.access_token) {
      throw new Error("Google OAuth response did not contain an access_token.");
    }
    const expiresInSec = Number(data.expires_in) || 3500;
    this.cachedAccessToken = {
      token: data.access_token,
      expiresAtMs: nowMs + expiresInSec * 1000,
    };
    return data.access_token;
  }

  async dispatchCampaign(
    campaign: Pick<
      AdminPushCampaignRecord,
      "id" | "title" | "body" | "deepLink" | "audience" | "platform" | "countryCode"
    >,
    devices: AdminPushDeviceRecord[]
  ): Promise<PushDispatchResult> {
    const uniqueByToken = new Map<string, AdminPushDeviceRecord>();
    for (const d of devices) {
      if (d.token && !uniqueByToken.has(d.token)) uniqueByToken.set(d.token, d);
    }
    const targetList = [...uniqueByToken.values()];

    // Path 1: Direct Firebase Cloud Messaging HTTP v1
    if (this.serviceAccount) {
      if (targetList.length === 0) {
        return {
          status: "NO_DEVICES",
          deliveryMode: "FCM_LIVE",
          targetedDevices: 0,
          deliveredCount: 0,
          failedCount: 0,
          invalidTokens: [],
          errorSummary: "No matching registered player devices found for this filter.",
        };
      }

      let accessToken: string;
      try {
        accessToken = await this.getFcmAccessToken();
      } catch (err) {
        return {
          status: "FAILED",
          deliveryMode: "FCM_LIVE",
          targetedDevices: targetList.length,
          deliveredCount: 0,
          failedCount: targetList.length,
          invalidTokens: [],
          errorSummary: err instanceof Error ? err.message : "Failed to authenticate with Firebase.",
        };
      }

      const endpoint = `https://fcm.googleapis.com/v1/projects/${encodeURIComponent(this.serviceAccount.project_id)}/messages:send`;
      let deliveredCount = 0;
      let failedCount = 0;
      const invalidTokens: string[] = [];
      let firstError: string | null = null;

      const batchSize = 10;
      for (let i = 0; i < targetList.length; i += batchSize) {
        const chunk = targetList.slice(i, i + batchSize);
        await Promise.all(
          chunk.map(async (device) => {
            try {
              const res = await this.fetchImpl(endpoint, {
                method: "POST",
                headers: {
                  Authorization: `Bearer ${accessToken}`,
                  "Content-Type": "application/json",
                },
                body: JSON.stringify({
                  message: {
                    token: device.token,
                    notification: {
                      title: campaign.title,
                      body: campaign.body,
                    },
                    data: {
                      campaignId: campaign.id,
                      gameId: "carrom_clash_021",
                      deepLink: campaign.deepLink || "carromclash://lobby",
                    },
                    android: {
                      priority: "HIGH",
                      notification: {
                        channel_id: "ess_carrom_alerts",
                        sound: "default",
                      },
                    },
                    apns: {
                      payload: {
                        aps: {
                          sound: "default",
                        },
                      },
                    },
                  },
                }),
                signal: AbortSignal.timeout(8000),
              });
              if (res.ok) {
                deliveredCount += 1;
                return;
              }
              failedCount += 1;
              const rawErr = await res.text().catch(() => "");
              if (
                res.status === 404 ||
                rawErr.includes("UNREGISTERED") ||
                rawErr.includes("registration-token-not-registered")
              ) {
                invalidTokens.push(device.token);
              }
              if (!firstError) {
                firstError = `FCM HTTP ${res.status}: ${rawErr.slice(0, 140)}`;
              }
            } catch (err) {
              failedCount += 1;
              if (!firstError) {
                firstError = err instanceof Error ? err.message : "Network error sending notification";
              }
            }
          })
        );
      }

      const status: AdminPushCampaignRecord["status"] =
        deliveredCount === targetList.length
          ? "SENT"
          : deliveredCount > 0
            ? "PARTIAL"
            : "FAILED";

      return {
        status,
        deliveryMode: "FCM_LIVE",
        targetedDevices: targetList.length,
        deliveredCount,
        failedCount,
        invalidTokens,
        errorSummary: firstError,
      };
    }

    // Path 2: ESS Multi-Game Push Center API Relay
    if (this.pushCenterUrl && this.pushCenterToken) {
      try {
        const res = await this.fetchImpl(`${this.pushCenterUrl}/api/v1/campaigns`, {
          method: "POST",
          headers: {
            Authorization: `Bearer ${this.pushCenterToken}`,
            "Content-Type": "application/json",
          },
          body: JSON.stringify({
            packageName: "com.emperorsmartsolutions.carromclash",
            title: campaign.title,
            body: campaign.body,
            deepLink: campaign.deepLink,
            audience: campaign.audience,
            platform: campaign.platform,
            countryCode: campaign.countryCode,
          }),
          signal: AbortSignal.timeout(8000),
        });
        if (res.ok) {
          const payload = (await res.json().catch(() => ({}))) as {
            targetedCount?: number;
            deliveredCount?: number;
          };
          const targeted = Number(payload.targetedCount ?? targetList.length) || targetList.length;
          const delivered = Number(payload.deliveredCount ?? targeted) || 0;
          return {
            status: "SENT",
            deliveryMode: "PUSH_CENTER",
            targetedDevices: targeted,
            deliveredCount: delivered,
            failedCount: 0,
            invalidTokens: [],
            errorSummary: null,
          };
        }
        const txt = await res.text().catch(() => "");
        return {
          status: "FAILED",
          deliveryMode: "PUSH_CENTER",
          targetedDevices: targetList.length,
          deliveredCount: 0,
          failedCount: Math.max(1, targetList.length),
          invalidTokens: [],
          errorSummary: `Push Center HTTP ${res.status}: ${txt.slice(0, 140)}`,
        };
      } catch (err) {
        return {
          status: "FAILED",
          deliveryMode: "PUSH_CENTER",
          targetedDevices: targetList.length,
          deliveredCount: 0,
          failedCount: Math.max(1, targetList.length),
          invalidTokens: [],
          errorSummary: err instanceof Error ? err.message : "Could not reach Push Center.",
        };
      }
    }

    // Path 3: Honest Test Preview mode (no Firebase credentials configured on this server)
    return {
      status: "DRY_RUN",
      deliveryMode: "TEST_PREVIEW",
      targetedDevices: targetList.length,
      deliveredCount: 0,
      failedCount: 0,
      invalidTokens: [],
      errorSummary:
        "Preview recorded only — add Firebase credentials on this server to send live notifications to phones.",
    };
  }
}
