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

export interface PushCenterDeviceCounts {
  total: number;
  android: number;
  ios: number;
  totalRegistered: number;
}

export interface PushDispatchResult {
  status: AdminPushCampaignRecord["status"];
  deliveryMode: "FCM_LIVE" | "PUSH_CENTER" | "TEST_PREVIEW";
  targetedDevices: number;
  deliveredCount: number;
  failedCount: number;
  invalidTokens: string[];
  remoteCampaignId?: string | null;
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

function extractCookieValue(res: Response, cookieName: string): string | null {
  const anyHeaders = res.headers as Headers & { getSetCookie?: () => string[] };
  const setCookies: string[] =
    typeof anyHeaders.getSetCookie === "function"
      ? anyHeaders.getSetCookie()
      : res.headers.get("set-cookie")
        ? [res.headers.get("set-cookie")!]
        : [];
  const prefix = `${cookieName}=`;
  for (const raw of setCookies) {
    const first = raw.split(";")[0]?.trim() || "";
    if (first.startsWith(prefix)) {
      const val = first.slice(prefix.length).trim();
      if (val) return decodeURIComponent(val);
    }
  }
  return null;
}

function mapRemoteCampaignStatus(status?: string): AdminPushCampaignRecord["status"] {
  switch ((status || "").toUpperCase()) {
    case "COMPLETED":
    case "QUEUED":
    case "SENDING":
      return "SENT";
    case "PARTIALLY_FAILED":
      return "PARTIAL";
    case "SCHEDULED":
      return "SCHEDULED";
    case "CANCELLED":
      return "CANCELLED";
    case "FAILED":
      return "FAILED";
    default:
      return "DRY_RUN";
  }
}

export class CarromPushDispatcher {
  private readonly serviceAccount: GoogleServiceAccount | null;
  private readonly pushCenterUrl: string | null;
  private readonly pushCenterStaticToken: string | null;
  private readonly pushCenterGameId: string | null;
  private readonly pushCenterEmail: string | null;
  private readonly pushCenterPassword: string | null;
  private readonly fetchImpl: typeof fetch;
  private cachedFcmToken: { token: string; expiresAtMs: number } | null = null;
  private cachedPushCenterToken: { token: string; expiresAtMs: number } | null = null;
  private cachedDeviceCounts: { counts: PushCenterDeviceCounts; expiresAtMs: number } | null = null;

  constructor(env: AppEnv, fetchImpl: typeof fetch = fetch) {
    this.serviceAccount = parseServiceAccount(env.FCM_SERVICE_ACCOUNT_JSON);
    const centerUrl = env.ESS_PUSH_API_URL?.trim().replace(/\/+$/, "") || "";
    const staticTok = env.ESS_PUSH_ADMIN_TOKEN?.trim() || "";
    const gameId = env.ESS_PUSH_GAME_ID?.trim() || "";
    const email = env.ESS_PUSH_BRIDGE_EMAIL?.trim() || "";
    const password = env.ESS_PUSH_BRIDGE_PASSWORD?.trim() || "";

    const hasCenterAuth = Boolean(staticTok || (email && password));
    this.pushCenterUrl = centerUrl && hasCenterAuth ? centerUrl : null;
    this.pushCenterStaticToken = centerUrl && staticTok ? staticTok : null;
    this.pushCenterGameId = centerUrl && gameId ? gameId : null;
    this.pushCenterEmail = centerUrl && email && password ? email : null;
    this.pushCenterPassword = centerUrl && email && password ? password : null;
    this.fetchImpl = fetchImpl;
  }

  isPushCenterReady(): boolean {
    return Boolean(this.pushCenterUrl && (this.pushCenterStaticToken || (this.pushCenterEmail && this.pushCenterPassword)));
  }

  getProviderStatus(): PushProviderStatus {
    if (this.isPushCenterReady()) {
      return {
        fcmConfigured: Boolean(this.serviceAccount),
        pushCenterConfigured: true,
        mode: "PUSH_CENTER",
        projectId: this.serviceAccount?.project_id || "ess-multigame-notifications",
        pushCenterUrl: this.pushCenterUrl,
      };
    }
    if (this.serviceAccount) {
      return {
        fcmConfigured: true,
        pushCenterConfigured: false,
        mode: "FCM_LIVE",
        projectId: this.serviceAccount.project_id,
        pushCenterUrl: null,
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

  private async getPushCenterAccessToken(forceRefresh = false): Promise<string> {
    if (this.pushCenterStaticToken) {
      return this.pushCenterStaticToken;
    }
    if (!this.pushCenterUrl || !this.pushCenterEmail || !this.pushCenterPassword) {
      throw new Error("Push Center credentials are not configured.");
    }
    const nowMs = Date.now();
    if (!forceRefresh && this.cachedPushCenterToken && this.cachedPushCenterToken.expiresAtMs - nowMs > 60_000) {
      return this.cachedPushCenterToken.token;
    }

    const res = await this.fetchImpl(`${this.pushCenterUrl}/api/v1/auth/login`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        email: this.pushCenterEmail,
        password: this.pushCenterPassword,
        rememberMe: true,
      }),
      signal: AbortSignal.timeout(8000),
    });
    if (!res.ok) {
      const txt = await res.text().catch(() => "");
      throw new Error(`Push Center sign-in failed (${res.status}): ${txt.slice(0, 140)}`);
    }

    const cookieToken = extractCookieValue(res, "ess_push_access");
    const jsonBody = (await res.json().catch(() => ({}))) as { accessToken?: string };
    const token = cookieToken || jsonBody.accessToken || "";
    if (!token) {
      throw new Error("Push Center login did not return an access token.");
    }
    this.cachedPushCenterToken = {
      token,
      expiresAtMs: nowMs + 12 * 60 * 1000,
    };
    return token;
  }

  private async pushCenterFetch(path: string, init: RequestInit = {}): Promise<Response> {
    if (!this.pushCenterUrl) {
      throw new Error("Push Center URL is not configured.");
    }
    const doFetch = async (token: string) =>
      this.fetchImpl(`${this.pushCenterUrl}${path}`, {
        ...init,
        headers: {
          ...(init.headers ?? {}),
          Authorization: `Bearer ${token}`,
        },
        signal: init.signal ?? AbortSignal.timeout(8000),
      });

    let token = await this.getPushCenterAccessToken(false);
    let res = await doFetch(token);
    if (res.status === 401 && !this.pushCenterStaticToken) {
      token = await this.getPushCenterAccessToken(true);
      res = await doFetch(token);
    }
    return res;
  }

  async fetchPushCenterDeviceCounts(forceRefresh = false): Promise<PushCenterDeviceCounts | null> {
    if (!this.isPushCenterReady() || !this.pushCenterGameId) return null;
    const nowMs = Date.now();
    if (!forceRefresh && this.cachedDeviceCounts && this.cachedDeviceCounts.expiresAtMs > nowMs) {
      return this.cachedDeviceCounts.counts;
    }

    try {
      const gid = encodeURIComponent(this.pushCenterGameId);
      const [allRes, androidRes, iosRes] = await Promise.all([
        this.pushCenterFetch(`/api/v1/installations/summary?gameId=${gid}`),
        this.pushCenterFetch(`/api/v1/installations/summary?gameId=${gid}&platform=ANDROID`),
        this.pushCenterFetch(`/api/v1/installations/summary?gameId=${gid}&platform=IOS`),
      ]);
      if (!allRes.ok) return null;
      const allData = (await allRes.json()) as {
        eligibleDevices?: number;
        totalRegistered?: number;
        androidCount?: number;
        iosCount?: number;
      };
      const androidData = androidRes.ok
        ? ((await androidRes.json()) as { eligibleDevices?: number })
        : null;
      const iosData = iosRes.ok
        ? ((await iosRes.json()) as { eligibleDevices?: number })
        : null;

      const android = Number(androidData?.eligibleDevices ?? allData.androidCount ?? 0) || 0;
      const ios = Number(iosData?.eligibleDevices ?? allData.iosCount ?? 0) || 0;
      const total = Number(allData.eligibleDevices ?? android + ios) || 0;
      const counts: PushCenterDeviceCounts = {
        total,
        android,
        ios,
        totalRegistered: Number(allData.totalRegistered ?? total) || total,
      };
      this.cachedDeviceCounts = { counts, expiresAtMs: nowMs + 20_000 };
      return counts;
    } catch {
      return this.cachedDeviceCounts?.counts ?? null;
    }
  }

  async fetchPushCenterCampaigns(limit = 50): Promise<AdminPushCampaignRecord[]> {
    if (!this.isPushCenterReady() || !this.pushCenterGameId) return [];
    try {
      const gid = encodeURIComponent(this.pushCenterGameId);
      const res = await this.pushCenterFetch(
        `/api/v1/campaigns?gameId=${gid}&limit=${Math.min(100, Math.max(1, limit))}&sortBy=createdAt&sortDir=desc`
      );
      if (!res.ok) return [];
      const data = (await res.json()) as {
        items?: Array<{
          id: string;
          title?: string;
          body?: string;
          deepLink?: string | null;
          status?: string;
          estimatedTargetCount?: number;
          submittedCount?: number;
          fcmAcceptedCount?: number;
          failedCount?: number;
          segmentFilterJson?: { platform?: string; countryCode?: string; inactiveAtLeastDays?: number; activeWithinDays?: number } | null;
          submittedAt?: string | null;
          completedAt?: string | null;
          createdAt?: string;
          createdBy?: { email?: string | null } | null;
        }>;
      };
      const items = Array.isArray(data.items) ? data.items : [];
      return items.map((c) => {
        const seg = c.segmentFilterJson ?? null;
        const platform =
          seg?.platform === "ANDROID" || seg?.platform === "IOS" ? seg.platform : "ALL";
        const audience: AdminPushCampaignRecord["audience"] = seg?.inactiveAtLeastDays
          ? "INACTIVE_3D"
          : seg?.activeWithinDays
            ? "NEW_USERS"
            : "ALL";
        const targeted = Number(c.estimatedTargetCount ?? c.submittedCount ?? 0) || 0;
        const delivered = Number(c.fcmAcceptedCount ?? 0) || 0;
        const failed = Number(c.failedCount ?? 0) || 0;
        return {
          id: c.id,
          remoteCampaignId: c.id,
          title: c.title || "Carrom Clash Notification",
          body: c.body || "",
          deepLink: c.deepLink || "carromclash://lobby",
          audience,
          platform,
          countryCode: (seg?.countryCode || "ALL").toUpperCase(),
          scheduledFor: null,
          status: mapRemoteCampaignStatus(c.status),
          deliveryMode: "PUSH_CENTER",
          estimatedRecipients: targeted,
          targetedDevices: targeted,
          deliveredCount: delivered,
          failedCount: failed,
          sentAt: c.completedAt || c.submittedAt || null,
          errorSummary: null,
          createdBy: c.createdBy?.email || "push-center",
          createdAt: c.createdAt || new Date().toISOString(),
        };
      });
    } catch {
      return [];
    }
  }

  private async getFcmAccessToken(): Promise<string> {
    if (!this.serviceAccount) {
      throw new Error("FCM service account is not configured.");
    }
    const nowMs = Date.now();
    if (this.cachedFcmToken && this.cachedFcmToken.expiresAtMs - nowMs > 300_000) {
      return this.cachedFcmToken.token;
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
    this.cachedFcmToken = {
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

    // Path 1: ESS Multi-Game Push Center (holds live Play Store & App Store device installations)
    if (this.isPushCenterReady()) {
      try {
        const segmentFilter: Record<string, unknown> = {};
        if (campaign.platform === "ANDROID" || campaign.platform === "IOS") {
          segmentFilter.platform = campaign.platform;
        }
        if (campaign.countryCode && campaign.countryCode.toUpperCase() !== "ALL" && campaign.countryCode.length === 2) {
          segmentFilter.countryCode = campaign.countryCode.toUpperCase();
        }
        if (campaign.audience === "INACTIVE_3D") {
          segmentFilter.inactiveAtLeastDays = 3;
        } else if (campaign.audience === "NEW_USERS") {
          segmentFilter.activeWithinDays = 7;
        }

        const createPayload: Record<string, unknown> = {
          name: `Carrom Admin: ${campaign.title}`.slice(0, 140),
          title: campaign.title,
          body: campaign.body,
          deepLink: campaign.deepLink || "carromclash://lobby",
          targetMode: "SINGLE_GAME",
          gameIds: this.pushCenterGameId ? [this.pushCenterGameId] : undefined,
          ...(Object.keys(segmentFilter).length > 0 ? { segmentFilter } : {}),
        };

        const createRes = await this.pushCenterFetch("/api/v1/campaigns", {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            "Idempotency-Key": `carrom_admin_${campaign.id}`.slice(0, 128),
          },
          body: JSON.stringify(createPayload),
          signal: AbortSignal.timeout(10_000),
        });
        if (!createRes.ok) {
          const txt = await createRes.text().catch(() => "");
          return {
            status: "FAILED",
            deliveryMode: "PUSH_CENTER",
            targetedDevices: targetList.length,
            deliveredCount: 0,
            failedCount: Math.max(1, targetList.length),
            invalidTokens: [],
            errorSummary: `Push Center create failed (${createRes.status}): ${txt.slice(0, 160)}`,
          };
        }

        const created = (await createRes.json()) as { id?: string; estimatedTargetCount?: number };
        const remoteId = created.id || null;
        if (!remoteId) {
          return {
            status: "FAILED",
            deliveryMode: "PUSH_CENTER",
            targetedDevices: 0,
            deliveredCount: 0,
            failedCount: 1,
            invalidTokens: [],
            errorSummary: "Push Center did not return a campaign ID.",
          };
        }

        const sendRes = await this.pushCenterFetch(`/api/v1/campaigns/${encodeURIComponent(remoteId)}/send`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({}),
          signal: AbortSignal.timeout(10_000),
        });
        if (!sendRes.ok) {
          const txt = await sendRes.text().catch(() => "");
          return {
            status: "FAILED",
            deliveryMode: "PUSH_CENTER",
            targetedDevices: Number(created.estimatedTargetCount ?? 0) || 0,
            deliveredCount: 0,
            failedCount: Math.max(1, Number(created.estimatedTargetCount ?? 0) || 1),
            invalidTokens: [],
            remoteCampaignId: remoteId,
            errorSummary: `Push Center send failed (${sendRes.status}): ${txt.slice(0, 160)}`,
          };
        }

        const sent = (await sendRes.json().catch(() => ({}))) as {
          status?: string;
          estimatedTargetCount?: number;
          submittedCount?: number;
          fcmAcceptedCount?: number;
          failedCount?: number;
        };
        this.cachedDeviceCounts = null;
        const targeted =
          Number(sent.estimatedTargetCount ?? created.estimatedTargetCount ?? sent.submittedCount ?? 0) || 0;
        const delivered = Number(sent.fcmAcceptedCount ?? 0) || 0;
        const failed = Number(sent.failedCount ?? 0) || 0;

        if (targeted === 0) {
          return {
            status: "NO_DEVICES",
            deliveryMode: "PUSH_CENTER",
            targetedDevices: 0,
            deliveredCount: 0,
            failedCount: 0,
            invalidTokens: [],
            remoteCampaignId: remoteId,
            errorSummary: "No matching eligible devices found for this filter.",
          };
        }

        return {
          status: mapRemoteCampaignStatus(sent.status || "QUEUED"),
          deliveryMode: "PUSH_CENTER",
          targetedDevices: targeted,
          deliveredCount: delivered > 0 ? delivered : targeted,
          failedCount: failed,
          invalidTokens: [],
          remoteCampaignId: remoteId,
          errorSummary: null,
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

    // Path 2: Direct Firebase Cloud Messaging HTTP v1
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
