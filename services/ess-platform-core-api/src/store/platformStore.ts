import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  computeLevelFromTotalXp,
  ExecutableGameBibleSchema,
  type AudioMemeClip,
  type ExecutableGameBible,
} from "@emperor/ess-game-shared";
import type { PlatformEnv } from "../config/env.js";
import { hashPasswordScrypt, sha256Hex, type AdminRole } from "../modules/security/securityFortress.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = path.resolve(__dirname, "../../../..");

export interface RegisteredGameRecord {
  gameId: string;
  registrySlot: string;
  displayName: string;
  shortName: string;
  genre: string;
  category: string;
  engine: string;
  status: "ACTIVE" | "QA" | "PLANNED" | "MAINTENANCE";
  isFlagshipUnity: boolean;
  podLocalUrl: string | null;
  podProdUrl: string | null;
  webglLocalUrl: string | null;
  worldTheme: {
    name: string;
    bgPrimary: string;
    bgSurface: string;
    accentPrimary: string;
    accentSecondary: string;
    accentDanger: string;
    textPrimary: string;
  };
  capabilities: string[];
  livePodTelemetry: {
    ccu: number;
    activeTables: number;
    modeBreakdown: {
      oneVsOne: number;
      twoVsTwo: number;
      privateRooms: number;
    };
    lastHeartbeatAt: string | null;
    healthy: boolean;
  };
}

export interface BibleVersionEntry {
  version: number;
  status: "PUBLISHED" | "ARCHIVED";
  bible: ExecutableGameBible;
  publishedBy: string;
  publishedAt: string;
}

export interface AdminAccountRecord {
  id: string;
  email: string;
  displayName: string;
  passwordHash: string;
  role: AdminRole;
  allowedGameIds: string[];
  active: boolean;
  createdAt: string;
}

export interface PlayerRecord {
  userId: string;
  status: "ACTIVE" | "SUSPENDED" | "BANNED" | "DELETED";
  deviceKey: string;
  provider: string;
  displayName: string;
  countryCode: string;
  isUnder13SafeChat: boolean;
  createdAt: string;
}

export interface PlayerGameProfileRecord {
  gameId: string;
  userId: string;
  level: number;
  xp: number;
  trophies: number;
  goldenKeys: number;
  winStreak: number;
  onlineWins: number;
  offlineXpUtcDate: string;
  offlinePassXpUsed: number;
  offlineBotXpUsed: number;
  frozen: boolean;
}

export interface DoubleEntryRecord {
  id: string;
  txGroupId: string;
  gameId: string;
  debitAccount: string;
  creditAccount: string;
  currency: string;
  amountMinor: number;
  reason: string;
  idempotencyKey: string;
  actorId: string | null;
  createdAt: string;
}

export interface WinChestRecord {
  id: string;
  gameId: string;
  userId: string;
  slotIndex: number;
  rarity: "bronze" | "silver" | "gold" | "royal";
  unlocksAt: string;
  openedAt: string | null;
}

export interface AudioVaultItem extends AudioMemeClip {
  rejectionReason: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface AudioBinaryBlob {
  buf: Buffer;
  mime: string;
}

export interface ChatMessageRecord {
  id: string;
  gameId: string;
  channel: string;
  userId: string;
  displayName: string;
  kind: "text" | "quick" | "reaction" | "audio" | "gift";
  body: string;
  deleted: boolean;
  createdAt: string;
}

export interface ChatReportRecord {
  id: string;
  gameId: string;
  reportedUserId: string;
  reporterUserId: string;
  reason: string;
  transcript: Array<{ senderName: string; body: string; createdAt: string }>;
  status: "OPEN" | "MUTED" | "SHADOW_MUTED" | "DISMISSED";
  createdAt: string;
}

export interface UserMuteRecord {
  userId: string;
  untilAt: string;
  shadowMuted: boolean;
  reason: string;
}

export interface GlobalBanRecord {
  id: string;
  targetType: "USER" | "DEVICE" | "IP_HASH";
  targetValue: string;
  reason: string;
  bannedBy: string;
  active: boolean;
  createdAt: string;
}

export interface AdminAuditRecord {
  id: string;
  actorId: string;
  role: string;
  gameId: string | null;
  action: string;
  targetType: string;
  targetId: string;
  beforeJson: unknown;
  afterJson: unknown;
  reason: string;
  ipHash: string;
  createdAt: string;
}

interface RefreshTokenRecord {
  userId: string;
  familyId: string;
  tokenHash: string;
  used: boolean;
  revoked: boolean;
  expiresAtMs: number;
}

export function buildSeedWavClip(baseFreqHz: number, durationMs = 450): Buffer {
  const sampleRate = 16000;
  const numSamples = Math.max(800, Math.floor((sampleRate * durationMs) / 1000));
  const dataBytes = numSamples * 2;
  const buf = Buffer.alloc(44 + dataBytes);
  buf.write("RIFF", 0, "ascii");
  buf.writeUInt32LE(36 + dataBytes, 4);
  buf.write("WAVE", 8, "ascii");
  buf.write("fmt ", 12, "ascii");
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(1, 22);
  buf.writeUInt32LE(sampleRate, 24);
  buf.writeUInt32LE(sampleRate * 2, 28);
  buf.writeUInt16LE(2, 32);
  buf.writeUInt16LE(16, 34);
  buf.write("data", 36, "ascii");
  buf.writeUInt32LE(dataBytes, 40);

  for (let i = 0; i < numSamples; i++) {
    const t = i / sampleRate;
    const progress = i / numSamples;
    const env = Math.min(1, progress * 14) * Math.exp(-progress * 3.2);
    const freq = baseFreqHz * (progress > 0.45 ? 1.25 : 1.0);
    const sample =
      0.55 * Math.sin(2 * Math.PI * freq * t) +
      0.25 * Math.sin(2 * Math.PI * freq * 1.5 * t) +
      0.12 * Math.sin(2 * Math.PI * freq * 2.0 * t);
    const pcm = Math.max(-32767, Math.min(32767, Math.round(sample * env * 22000)));
    buf.writeInt16LE(pcm, 44 + i * 2);
  }
  return buf;
}

function defaultBibleForPortfolioApp(slot: string): ExecutableGameBible {
  return ExecutableGameBibleSchema.parse({
    bibleVersion: 1,
    playModes: {
      offlinePassAndPlay1v1: false,
      offlinePassAndPlay2v2: false,
      offlineVsBot: true,
      online1v1: false,
      online2v2: false,
      onlinePrivateRoom: false,
    },
    currencies: ["coins", "stars"],
    progression: {
      baseXp: 100,
      exponent: 1.45,
      xpAwards: {
        online1v1Win: 100,
        online2v2Win: 100,
        onlineLoss: 35,
        bonusHighlight: 20,
        offlinePassPlay: 20,
        offlineVsBot: 15,
        offlinePassPlayDailyXpCap: 100,
        offlineVsBotDailyXpCap: 75,
      },
      levelMilestones: [{ level: 2, rewardCoins: 500, rewardGems: 0, unlock: `MILESTONE_${slot}_T2` }],
    },
    dailyHooks: {
      spinner: {
        freePerDay: 1,
        maxRewardedSpinsPerDay: 2,
        slices: [
          { id: "p0", label: "100 Coins", rewardType: "coins", amount: 100, weight: 40 },
          { id: "p1", label: "250 Coins", rewardType: "coins", amount: 250, weight: 30 },
          { id: "p2", label: "500 Coins", rewardType: "coins", amount: 500, weight: 20 },
          { id: "p3", label: "1,000 Jackpot", rewardType: "coins", amount: 1000, weight: 10 },
        ],
      },
      coinBucket: { refillMinutes: 240, baseCoins: 600, levelBonusPerLevel: 40, rewardedMultiplier: 2 },
      winChests: { slots: 4, winsPerGoldenKey: 3 },
    },
    admob: {
      enabled: true,
      adFreeFirstNGames: 4,
      adFreeFirstHours: 12,
      interstitialCooldownSec: 150,
      interstitialEveryNMatches: 2,
      maxInterstitialsPerSession: 6,
      suppressInterstitialAfterRewardedSec: 90,
      rewardedWinMultiplier: 2,
      bannerInGameplay: false,
      bannerAllowedScreens: ["LOBBY"],
      appOpenCooldownHours: 4,
      skipAppOpenOnFirstLaunch: true,
      androidUnitIds: {
        rewarded: "ca-app-pub-3940256099942544/5224354917",
        interstitial: "ca-app-pub-3940256099942544/1033173712",
        banner: "ca-app-pub-3940256099942544/6300978111",
        appOpen: "ca-app-pub-3940256099942544/9257395921",
      },
      iosUnitIds: {
        rewarded: "ca-app-pub-3940256099942544/1712485313",
        interstitial: "ca-app-pub-3940256099942544/4411468910",
        banner: "ca-app-pub-3940256099942544/2934735716",
        appOpen: "ca-app-pub-3940256099942544/5575463023",
      },
      futureIapSkus: [],
    },
  });
}

export class PlatformCoreStore {
  public readonly storageMode: "memory" | "prisma" = "memory";
  public readonly games = new Map<string, RegisteredGameRecord>();
  public readonly bibles = new Map<string, BibleVersionEntry[]>();
  public readonly admins = new Map<string, AdminAccountRecord>();
  public readonly players = new Map<string, PlayerRecord>();
  private readonly deviceToUserId = new Map<string, string>();
  private readonly refreshTokens = new Map<string, RefreshTokenRecord>();
  public readonly gameProfiles = new Map<string, PlayerGameProfileRecord>();
  protected readonly walletBalances = new Map<string, bigint>();
  protected readonly ledgerIdempotency = new Map<string, DoubleEntryRecord>();
  public readonly ledger: DoubleEntryRecord[] = [];
  private readonly accountLocks = new Map<string, Promise<void>>();
  private readonly spinClaims = new Map<string, number>();
  private readonly bucketLastCollected = new Map<string, number>();
  public readonly winChests = new Map<string, WinChestRecord[]>();
  public readonly audioVault = new Map<string, AudioVaultItem>();
  public readonly audioBinaries = new Map<string, AudioBinaryBlob>();
  public readonly chatMessages: ChatMessageRecord[] = [];
  public readonly chatReports = new Map<string, ChatReportRecord>();
  public readonly userMutes = new Map<string, UserMuteRecord>();
  public readonly globalBans = new Map<string, GlobalBanRecord>();
  public readonly auditLogs: AdminAuditRecord[] = [];
  public readonly remoteConfigs = new Map<
    string,
    {
      gameId: string;
      maintenanceMode: boolean;
      minSupportedVersionCode: number;
      bannerInGameplayEnabled: boolean;
      botFallbackDelayMs: number;
      eventCoinMultiplier: number;
      announcementBanner: string;
      updatedBy: string;
      updatedAt: string;
    }
  >();

  public getOrInitRemoteConfig(gameId: string) {
    const existing = this.remoteConfigs.get(gameId);
    if (existing) return existing;
    const def = {
      gameId,
      maintenanceMode: false,
      minSupportedVersionCode: gameId === "carrom_clash_021" ? 5 : 1,
      bannerInGameplayEnabled: false,
      botFallbackDelayMs: 5000,
      eventCoinMultiplier: 1.0,
      announcementBanner: "",
      updatedBy: "system",
      updatedAt: new Date().toISOString(),
    };
    this.remoteConfigs.set(gameId, def);
    return def;
  }

  constructor(protected readonly env: PlatformEnv) {
    this.seedPortfolioAndFlagshipGames();
    this.seedAdmins();
    this.seedInitialAudioVault();
    if (this.env.NODE_ENV !== "production") {
      this.seedInitialSamplePlayers();
    }
  }

  private seedPortfolioAndFlagshipGames(): void {
    const appsDir = path.join(REPO_ROOT, "registry", "apps");
    if (fs.existsSync(appsDir)) {
      const files = fs.readdirSync(appsDir).filter((f) => f.endsWith(".json")).sort();
      for (const file of files) {
        try {
          const raw = JSON.parse(fs.readFileSync(path.join(appsDir, file), "utf8"));
          const slot = String(raw.id || "000").padStart(3, "0");
          const gameId = `app_${slot}_${String(raw.slug || "app").replace(/-/g, "_")}`;
          const rec: RegisteredGameRecord = {
            gameId,
            registrySlot: slot,
            displayName: String(raw.name || gameId),
            shortName: String(raw.shortName || raw.name || slot),
            genre: String(raw.category || "UTILITY"),
            category: String(raw.category || "Utility"),
            engine: String(raw.engine || "expo"),
            status: raw.status === "qa" ? "QA" : raw.status === "live_both" ? "ACTIVE" : "PLANNED",
            isFlagshipUnity: false,
            podLocalUrl: null,
            podProdUrl: null,
            webglLocalUrl: null,
            worldTheme: {
              name: String(raw.designIdentity?.archetype || "Editorial Studio"),
              bgPrimary: raw.designIdentity?.surfaceTheme === "dark" ? "#0F172A" : "#F8FAFC",
              bgSurface: raw.designIdentity?.surfaceTheme === "dark" ? "#1E293B" : "#FFFFFF",
              accentPrimary: String(raw.designIdentity?.primaryColor || "#1D4ED8"),
              accentSecondary: String(raw.designIdentity?.secondaryColor || "#0F172A"),
              accentDanger: String(raw.designIdentity?.accentColor || "#DC2626"),
              textPrimary: raw.designIdentity?.surfaceTheme === "dark" ? "#F8FAFC" : "#0F172A",
            },
            capabilities: ["LIVE_GAME_BIBLE", "ADMOB_POLICY", "RETENTION_HOOKS"],
            livePodTelemetry: {
              ccu: 0,
              activeTables: 0,
              modeBreakdown: { oneVsOne: 0, twoVsTwo: 0, privateRooms: 0 },
              lastHeartbeatAt: null,
              healthy: true,
            },
          };
          this.games.set(gameId, rec);
          this.bibles.set(gameId, [
            {
              version: 1,
              status: "PUBLISHED",
              bible: defaultBibleForPortfolioApp(slot),
              publishedBy: "system_seed",
              publishedAt: new Date().toISOString(),
            },
          ]);
        } catch {
          // Ignore malformed manifest file during bootstrap
        }
      }
    }

    const gamesDir = path.join(REPO_ROOT, "registry", "games");
    if (fs.existsSync(gamesDir)) {
      const files = fs.readdirSync(gamesDir).filter((f) => f.endsWith(".manifest.json")).sort();
      for (const file of files) {
        const raw = JSON.parse(fs.readFileSync(path.join(gamesDir, file), "utf8"));
        const parsedBible = ExecutableGameBibleSchema.parse(raw.defaultBible);
        const isProd = this.env.NODE_ENV === "production";
        const rec: RegisteredGameRecord = {
          gameId: raw.gameId,
          registrySlot: raw.registrySlot,
          displayName: raw.displayName,
          shortName: raw.shortName,
          genre: raw.genre,
          category: "Flagship Real-Time Unity 6.3 Game",
          engine: raw.engine,
          status: "ACTIVE",
          isFlagshipUnity: true,
          podLocalUrl: (isProd && raw.podProdUrl) ? raw.podProdUrl : (raw.podLocalUrl ?? null),
          podProdUrl: raw.podProdUrl ?? null,
          webglLocalUrl: raw.webglLocalUrl ?? null,
          worldTheme: raw.worldTheme,
          capabilities: raw.capabilities,
          livePodTelemetry: isProd
            ? {
                ccu: 0,
                activeTables: 0,
                modeBreakdown: { oneVsOne: 0, twoVsTwo: 0, privateRooms: 0 },
                lastHeartbeatAt: null,
                healthy: true,
              }
            : {
                ccu: raw.gameId === "carrom_clash_021" ? 184 : raw.gameId === "inkclash_001" ? 142 : 36,
                activeTables: raw.gameId === "carrom_clash_021" ? 48 : raw.gameId === "inkclash_001" ? 39 : 11,
                modeBreakdown:
                  raw.gameId === "carrom_clash_021"
                    ? { oneVsOne: 28, twoVsTwo: 14, privateRooms: 6 }
                    : raw.gameId === "inkclash_001"
                      ? { oneVsOne: 24, twoVsTwo: 10, privateRooms: 5 }
                      : { oneVsOne: 11, twoVsTwo: 0, privateRooms: 0 },
                lastHeartbeatAt: new Date().toISOString(),
                healthy: true,
              },
        };
        this.games.set(rec.gameId, rec);
        this.bibles.set(rec.gameId, [
          {
            version: parsedBible.bibleVersion,
            status: "PUBLISHED",
            bible: parsedBible,
            publishedBy: "system_manifest_seed",
            publishedAt: new Date().toISOString(),
          },
        ]);
      }
    }
  }

  private seedAdmins(): void {
    const now = new Date().toISOString();
    const accounts: Array<{ email: string; displayName: string; password: string; role: AdminRole; allowedGameIds: string[] }> = [
      {
        email: this.env.ADMIN_SUPER_EMAIL,
        displayName: "ESS Founder (Super Admin)",
        password: this.env.ADMIN_SUPER_PASSWORD,
        role: "SUPER_ADMIN",
        allowedGameIds: ["*"],
      },
    ];
    // Never seed hardcoded dev/demo admin credentials in production!
    if (this.env.NODE_ENV !== "production") {
      accounts.push(
        {
          email: "liveops@emperorsmartsolutions.com",
          displayName: "Aarav LiveOps",
          password: "LiveOps#2026!",
          role: "LIVE_OPS",
          allowedGameIds: ["carrom_clash_021", "inkclash_001"],
        },
        {
          email: "risk@emperorsmartsolutions.com",
          displayName: "Meera Risk & Safety",
          password: "RiskGuard#2026!",
          role: "RISK",
          allowedGameIds: ["*"],
        },
        {
          email: "finance@emperorsmartsolutions.com",
          displayName: "Rohan Treasury",
          password: "Treasury#2026!",
          role: "FINANCE",
          allowedGameIds: ["*"],
        },
      );
    }
    for (const acc of accounts) {
      const id = crypto.randomUUID();
      this.admins.set(acc.email.toLowerCase(), {
        id,
        email: acc.email.toLowerCase(),
        displayName: acc.displayName,
        passwordHash: hashPasswordScrypt(acc.password),
        role: acc.role,
        allowedGameIds: acc.allowedGameIds,
        active: true,
        createdAt: now,
      });
    }
  }

  private seedInitialAudioVault(): void {
    const now = new Date().toISOString();
    const seedClips: Array<{ item: AudioVaultItem; freqHz: number }> = [
      {
        freqHz: 523.25,
        item: {
          clipId: "clip_guj_rani_pappa_01",
          gameId: "carrom_clash_021",
          title: "Rani To Pappa Ni!",
          captionText: "Rani to pappa ni!",
          language: "gu-IN",
          triggerType: "ON_QUEEN_POCKET",
          audioUrl: "/v1/public/audio/clip_guj_rani_pappa_01",
          durationMs: 1850,
          loudnessLufs: -14.0,
          status: "APPROVED",
          approvedByAdminId: this.env.ADMIN_SUPER_EMAIL,
          rejectionReason: null,
          unlockMethod: "FREE_DEFAULT",
          priceCoins: 0,
          createdAt: now,
          updatedAt: now,
        },
      },
      {
        freqHz: 587.33,
        item: {
          clipId: "clip_hin_ustad_shot_02",
          gameId: "carrom_clash_021",
          title: "Kya Shot Hai Ustad!",
          captionText: "Kya cut mara hai ustad!",
          language: "hi-IN",
          triggerType: "MANUAL_SOUNDBOARD",
          audioUrl: "/v1/public/audio/clip_hin_ustad_shot_02",
          durationMs: 1420,
          loudnessLufs: -14.2,
          status: "APPROVED",
          approvedByAdminId: this.env.ADMIN_SUPER_EMAIL,
          rejectionReason: null,
          unlockMethod: "FREE_DEFAULT",
          priceCoins: 0,
          createdAt: now,
          updatedAt: now,
        },
      },
      {
        freqHz: 659.25,
        item: {
          clipId: "clip_en_cross_clear_03",
          gameId: "inkclash_001",
          title: "Cross-Clear Sensei!",
          captionText: "Pure logic cross-clear!",
          language: "en-IN",
          triggerType: "ON_CROSS_CLEAR",
          audioUrl: "/v1/public/audio/clip_en_cross_clear_03",
          durationMs: 1350,
          loudnessLufs: -13.9,
          status: "APPROVED",
          approvedByAdminId: this.env.ADMIN_SUPER_EMAIL,
          rejectionReason: null,
          unlockMethod: "FREE_DEFAULT",
          priceCoins: 0,
          createdAt: now,
          updatedAt: now,
        },
      },
      {
        freqHz: 392.0,
        item: {
          clipId: "clip_pending_guj_foul_04",
          gameId: "carrom_clash_021",
          title: "Arey Striker Gayo!",
          captionText: "Arey striker pocket ma gayo!",
          language: "gu-IN",
          triggerType: "ON_FOUL",
          audioUrl: "/v1/public/audio/clip_pending_guj_foul_04",
          durationMs: 1620,
          loudnessLufs: -14.1,
          status: "PENDING_APPROVAL",
          approvedByAdminId: null,
          rejectionReason: null,
          unlockMethod: "SHOP_COINS",
          priceCoins: 1500,
          createdAt: now,
          updatedAt: now,
        },
      },
      {
        freqHz: 698.46,
        item: {
          clipId: "clip_pending_hin_win_05",
          gameId: null,
          title: "Aaj Ka Champion!",
          captionText: "Aaj ka table champion!",
          language: "hi-IN",
          triggerType: "ON_WIN",
          audioUrl: "/v1/public/audio/clip_pending_hin_win_05",
          durationMs: 1940,
          loudnessLufs: -13.8,
          status: "PENDING_APPROVAL",
          approvedByAdminId: null,
          rejectionReason: null,
          unlockMethod: "SHOP_COINS",
          priceCoins: 2000,
          createdAt: now,
          updatedAt: now,
        },
      },
    ];
    for (const entry of seedClips) {
      this.audioVault.set(entry.item.clipId, entry.item);
      this.audioBinaries.set(entry.item.clipId, {
        buf: buildSeedWavClip(entry.freqHz, 420),
        mime: "audio/wav",
      });
    }
  }

  private seedInitialSamplePlayers(): void {
    const p1 = this.getOrCreateGuestPlayer("seed-device-arjun", "Arjun_Mumbai", "IN", false);
    const p2 = this.getOrCreateGuestPlayer("seed-device-meera", "Meera_Kyoto", "IN", false);
    this.ensureGameProfile("carrom_clash_021", p1.userId);
    this.ensureGameProfile("inkclash_001", p1.userId);
    this.ensureGameProfile("inkclash_001", p2.userId);

    const repId = crypto.randomUUID();
    this.chatReports.set(repId, {
      id: repId,
      gameId: "carrom_clash_021",
      reportedUserId: p2.userId,
      reporterUserId: p1.userId,
      reason: "Attempted external link share in Mumbai Gymkhana room",
      transcript: [
        { senderName: "Arjun_Mumbai", body: "Nice break shot!", createdAt: new Date().toISOString() },
        { senderName: "Meera_Kyoto", body: "Join [link removed] for free coins", createdAt: new Date().toISOString() },
      ],
      status: "OPEN",
      createdAt: new Date().toISOString(),
    });
  }

  getActiveBible(gameId: string): BibleVersionEntry | null {
    const versions = this.bibles.get(gameId);
    if (!versions || versions.length === 0) return null;
    return versions.find((v) => v.status === "PUBLISHED") ?? versions[versions.length - 1];
  }

  publishNewBible(gameId: string, bible: ExecutableGameBible, actorEmail: string): BibleVersionEntry {
    const versions = this.bibles.get(gameId) ?? [];
    for (const v of versions) v.status = "ARCHIVED";
    const nextVersion = versions.length > 0 ? Math.max(...versions.map((v) => v.version)) + 1 : 1;
    const entry: BibleVersionEntry = {
      version: nextVersion,
      status: "PUBLISHED",
      bible: { ...bible, bibleVersion: nextVersion },
      publishedBy: actorEmail,
      publishedAt: new Date().toISOString(),
    };
    versions.push(entry);
    this.bibles.set(gameId, versions);
    return entry;
  }

  rollbackBible(gameId: string, targetVersion: number, actorEmail: string): BibleVersionEntry | null {
    const versions = this.bibles.get(gameId);
    if (!versions) return null;
    const target = versions.find((v) => v.version === targetVersion);
    if (!target) return null;
    return this.publishNewBible(gameId, structuredClone(target.bible), actorEmail);
  }

  getOrCreateGuestPlayer(deviceKey: string, displayName: string, countryCode: string, isUnder13 = false): PlayerRecord {
    const existingId = this.deviceToUserId.get(deviceKey);
    if (existingId && this.players.has(existingId)) {
      return this.players.get(existingId)!;
    }
    const userId = crypto.randomUUID();
    const rec: PlayerRecord = {
      userId,
      status: "ACTIVE",
      deviceKey,
      provider: "guest",
      displayName: displayName.trim().slice(0, 32) || "Striker",
      countryCode: countryCode.trim().toUpperCase().slice(0, 2) || "IN",
      isUnder13SafeChat: isUnder13,
      createdAt: new Date().toISOString(),
    };
    this.players.set(userId, rec);
    this.deviceToUserId.set(deviceKey, userId);
    return rec;
  }

  issueRefreshToken(userId: string, familyId?: string): string {
    const raw = `ess_rt_${crypto.randomBytes(24).toString("hex")}`;
    const hash = sha256Hex(raw);
    this.refreshTokens.set(hash, {
      userId,
      familyId: familyId ?? crypto.randomUUID(),
      tokenHash: hash,
      used: false,
      revoked: false,
      expiresAtMs: Date.now() + 30 * 24 * 60 * 60 * 1000,
    });
    return raw;
  }

  rotateRefreshToken(rawToken: string): { ok: true; userId: string; nextRefreshToken: string } | { ok: false; code: string } {
    const hash = sha256Hex(rawToken);
    const rec = this.refreshTokens.get(hash);
    if (!rec) return { ok: false, code: "REFRESH_INVALID" };
    if (rec.revoked || rec.used) {
      for (const item of this.refreshTokens.values()) {
        if (item.familyId === rec.familyId) item.revoked = true;
      }
      return { ok: false, code: "REFRESH_REUSE_FAMILY_REVOKED" };
    }
    if (rec.expiresAtMs < Date.now()) {
      rec.revoked = true;
      return { ok: false, code: "REFRESH_EXPIRED" };
    }
    rec.used = true;
    const nextRefreshToken = this.issueRefreshToken(rec.userId, rec.familyId);
    return { ok: true, userId: rec.userId, nextRefreshToken };
  }

  ensureGameProfile(gameId: string, userId: string): PlayerGameProfileRecord {
    const key = `${gameId}:${userId}`;
    let prof = this.gameProfiles.get(key);
    if (!prof) {
      prof = {
        gameId,
        userId,
        level: 1,
        xp: 0,
        trophies: 1200,
        goldenKeys: 0,
        winStreak: 0,
        onlineWins: 0,
        offlineXpUtcDate: "",
        offlinePassXpUsed: 0,
        offlineBotXpUsed: 0,
        frozen: false,
      };
      this.gameProfiles.set(key, prof);
      this.transferDoubleEntrySync({
        gameId,
        debitAccount: `treasury:${gameId}`,
        creditAccount: `player:${userId}`,
        currency: "coins",
        amountMinor: 500,
        reason: "WELCOME_STARTER_COINS",
        idempotencyKey: `starter:${gameId}:${userId}`,
        actorId: "system",
      });
      this.bucketLastCollected.set(key, Date.now() - 4 * 60 * 60 * 1000);
      this.winChests.set(key, [
        {
          id: crypto.randomUUID(),
          gameId,
          userId,
          slotIndex: 0,
          rarity: "bronze",
          unlocksAt: new Date(Date.now() - 1000).toISOString(),
          openedAt: null,
        },
      ]);
    }
    return prof;
  }

  getWalletBalance(gameId: string, userId: string, currency: string): number {
    return Number(this.walletBalances.get(`${gameId}:${userId}:${currency}`) ?? 0n);
  }

  async transferDoubleEntry(params: {
    gameId: string;
    debitAccount: string;
    creditAccount: string;
    currency: string;
    amountMinor: number;
    reason: string;
    idempotencyKey: string;
    actorId: string | null;
  }): Promise<{ ok: true; entry: DoubleEntryRecord; replay: boolean } | { ok: false; code: string }> {
    const lockKeys = [params.debitAccount, params.creditAccount].sort();
    const lockId = `${params.gameId}:${lockKeys.join("|")}:${params.currency}`;
    const prev = this.accountLocks.get(lockId) ?? Promise.resolve();
    let release!: () => void;
    const next = new Promise<void>((res) => {
      release = res;
    });
    this.accountLocks.set(lockId, prev.then(() => next));
    await prev;
    try {
      return this.transferDoubleEntrySync(params);
    } finally {
      release();
    }
  }

  protected transferDoubleEntrySync(params: {
    gameId: string;
    debitAccount: string;
    creditAccount: string;
    currency: string;
    amountMinor: number;
    reason: string;
    idempotencyKey: string;
    actorId: string | null;
  }): { ok: true; entry: DoubleEntryRecord; replay: boolean } | { ok: false; code: string } {
    if (!Number.isInteger(params.amountMinor) || params.amountMinor <= 0) {
      return { ok: false, code: "INVALID_INTEGER_AMOUNT" };
    }
    const idemKey = `${params.gameId}:${params.idempotencyKey}`;
    const existing = this.ledgerIdempotency.get(idemKey);
    if (existing) {
      return { ok: true, entry: existing, replay: true };
    }

    const amt = BigInt(params.amountMinor);
    if (params.debitAccount.startsWith("player:")) {
      const uid = params.debitAccount.slice("player:".length);
      const prof = this.gameProfiles.get(`${params.gameId}:${uid}`);
      if (prof?.frozen) return { ok: false, code: "WALLET_FROZEN" };
      const balKey = `${params.gameId}:${uid}:${params.currency}`;
      const bal = this.walletBalances.get(balKey) ?? 0n;
      if (bal < amt) return { ok: false, code: "INSUFFICIENT_BALANCE" };
      this.walletBalances.set(balKey, bal - amt);
    }
    if (params.creditAccount.startsWith("player:")) {
      const uid = params.creditAccount.slice("player:".length);
      const balKey = `${params.gameId}:${uid}:${params.currency}`;
      const bal = this.walletBalances.get(balKey) ?? 0n;
      this.walletBalances.set(balKey, bal + amt);
    }

    const entry: DoubleEntryRecord = {
      id: crypto.randomUUID(),
      txGroupId: crypto.randomUUID(),
      gameId: params.gameId,
      debitAccount: params.debitAccount,
      creditAccount: params.creditAccount,
      currency: params.currency,
      amountMinor: params.amountMinor,
      reason: params.reason,
      idempotencyKey: params.idempotencyKey,
      actorId: params.actorId,
      createdAt: new Date().toISOString(),
    };
    this.ledgerIdempotency.set(idemKey, entry);
    this.ledger.unshift(entry);
    if (this.ledger.length > 5000) this.ledger.pop();
    return { ok: true, entry, replay: false };
  }

  getSpinCountToday(gameId: string, userId: string, utcDate: string): number {
    return this.spinClaims.get(`${gameId}:${userId}:${utcDate}`) ?? 0;
  }

  incrementSpinCountToday(gameId: string, userId: string, utcDate: string): number {
    const key = `${gameId}:${userId}:${utcDate}`;
    const next = (this.spinClaims.get(key) ?? 0) + 1;
    this.spinClaims.set(key, next);
    return next;
  }

  getBucketStatus(gameId: string, userId: string): {
    fillPct: number;
    availableCoins: number;
    capacityCoins: number;
    secondsToFull: number;
    rewardedMultiplier: number;
    readyToCollect: boolean;
  } {
    const prof = this.ensureGameProfile(gameId, userId);
    const bible = this.getActiveBible(gameId)?.bible ?? defaultBibleForPortfolioApp("000");
    const cfg = bible.dailyHooks.coinBucket;
    const key = `${gameId}:${userId}`;
    const lastMs = this.bucketLastCollected.get(key) ?? Date.now() - cfg.refillMinutes * 60_000;
    const elapsedSec = Math.max(0, (Date.now() - lastMs) / 1000);
    const refillSec = cfg.refillMinutes * 60;
    const fillPct = Math.min(1, elapsedSec / refillSec);
    const capacityCoins = cfg.baseCoins + Math.max(0, prof.level - 1) * cfg.levelBonusPerLevel;
    const availableCoins = Math.floor(capacityCoins * fillPct);
    const secondsToFull = Math.max(0, Math.ceil(refillSec - elapsedSec));
    return {
      fillPct: Number(fillPct.toFixed(4)),
      availableCoins,
      capacityCoins,
      secondsToFull,
      rewardedMultiplier: cfg.rewardedMultiplier,
      readyToCollect: availableCoins >= Math.floor(capacityCoins * 0.15),
    };
  }

  markBucketCollected(gameId: string, userId: string): void {
    this.bucketLastCollected.set(`${gameId}:${userId}`, Date.now());
  }

  awardXpAndLevel(gameId: string, userId: string, deltaXp: number): { level: number; xp: number; leveledUp: boolean } {
    const prof = this.ensureGameProfile(gameId, userId);
    const bible = this.getActiveBible(gameId)?.bible;
    const baseXp = bible?.progression.baseXp ?? 100;
    const exp = bible?.progression.exponent ?? 1.45;
    const prevLevel = prof.level;
    prof.xp += Math.max(0, Math.floor(deltaXp));
    const computed = computeLevelFromTotalXp(prof.xp, baseXp, exp);
    prof.level = computed.level;
    return { level: prof.level, xp: prof.xp, leveledUp: prof.level > prevLevel };
  }

  getActiveBan(userId: string, deviceKey: string, ipHash: string): GlobalBanRecord | null {
    for (const ban of this.globalBans.values()) {
      if (!ban.active) continue;
      if (ban.targetType === "USER" && userId && ban.targetValue === userId) return ban;
      if (ban.targetType === "DEVICE" && deviceKey && ban.targetValue === deviceKey) return ban;
      if (ban.targetType === "IP_HASH" && ipHash && ban.targetValue === ipHash) return ban;
    }
    return null;
  }

  isTargetBanned(userId: string, deviceKey: string, ipHash: string): boolean {
    return this.getActiveBan(userId, deviceKey, ipHash) !== null;
  }

  createGlobalBan(ban: GlobalBanRecord): GlobalBanRecord {
    this.globalBans.set(ban.id, ban);
    if (ban.targetType === "USER" && this.players.has(ban.targetValue)) {
      this.players.get(ban.targetValue)!.status = "BANNED";
    }
    return ban;
  }

  recordChatReport(rep: ChatReportRecord): ChatReportRecord {
    this.chatReports.set(rep.id, rep);
    return rep;
  }

  eraseUser(userId: string): boolean {
    const player = this.players.get(userId);
    if (player) {
      player.status = "DELETED";
      player.displayName = "Deleted Player";
      this.deviceToUserId.delete(player.deviceKey);
    }
    for (const rec of this.refreshTokens.values()) {
      if (rec.userId === userId) rec.revoked = true;
    }
    return Boolean(player);
  }

  async initializeFromDb(): Promise<void> {
    // No-op for in-memory store
  }

  revokeGlobalBan(banId: string): GlobalBanRecord | null {
    const ban = this.globalBans.get(banId);
    if (!ban) return null;
    ban.active = false;
    if (ban.targetType === "USER" && this.players.has(ban.targetValue)) {
      const stillBanned = this.isTargetBanned(ban.targetValue, "", "");
      if (!stillBanned) {
        this.players.get(ban.targetValue)!.status = "ACTIVE";
      }
    }
    return ban;
  }

  recordAdminAudit(params: Omit<AdminAuditRecord, "id" | "createdAt">): AdminAuditRecord {
    const rec: AdminAuditRecord = {
      id: crypto.randomUUID(),
      ...params,
      createdAt: new Date().toISOString(),
    };
    this.auditLogs.unshift(rec);
    if (this.auditLogs.length > 5000) this.auditLogs.pop();
    return rec;
  }

  async close(): Promise<void> {
    // No external connections to tear down in in-memory mode
  }
}
