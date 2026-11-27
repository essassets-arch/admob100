import { DEFAULT_OFFLINE_COIN_DECAY, type OfflineCoinDecayConfig } from "../../lib/charactersCatalog.js";

export interface AdMobRemotePolicy {
  adFreeFirstNGames: number;
  adFreeFirstHours: number;
  interstitialCooldownSec: number;
  maxInterstitialsPerSession: number;
  bannerInGameplay: false;
  rewardedCoinMultiplier: number;
}

export interface ChatRemotePolicy {
  enabled: boolean;
  rateLimitMs: number;
  maxMessageLength: number;
  profanityFilterStrict: boolean;
}

export interface PublishedOtaChapter {
  id: string;
  name: string;
  themeColorHex: string;
  startStage: number;
  stageCount: number;
  publishedAt: string;
  publishedBy: string;
}

export interface LiveOpsRuntimeConfig {
  minBinaryVersion: string;
  liveopsSeason: string;
  addressablesCatalogUrl: string;
  admob: AdMobRemotePolicy;
  offlineCoinVault: OfflineCoinDecayConfig;
  chat: ChatRemotePolicy;
  publishedChapters: PublishedOtaChapter[];
  updatedAt: string;
  updatedBy: string;
}

export class LiveOpsConfigService {
  private config: LiveOpsRuntimeConfig;

  constructor(initial: { minBinaryVersion: string; liveopsSeason: string; addressablesCatalogUrl: string }) {
    this.config = {
      minBinaryVersion: initial.minBinaryVersion,
      liveopsSeason: initial.liveopsSeason,
      addressablesCatalogUrl: initial.addressablesCatalogUrl,
      admob: {
        adFreeFirstNGames: 4, // New-user Honeymoon Shield: first 4 games completely ad-free!
        adFreeFirstHours: 12,
        interstitialCooldownSec: 150,
        maxInterstitialsPerSession: 6,
        bannerInGameplay: false,
        rewardedCoinMultiplier: 2.0,
      },
      offlineCoinVault: { ...DEFAULT_OFFLINE_COIN_DECAY },
      chat: {
        enabled: true,
        rateLimitMs: 2000,
        maxMessageLength: 140,
        profanityFilterStrict: true,
      },
      publishedChapters: [],
      updatedAt: new Date().toISOString(),
      updatedBy: "system_bootstrap",
    };
  }

  getConfig(): LiveOpsRuntimeConfig {
    return structuredClone(this.config);
  }

  updateConfig(
    patch: {
      liveopsSeason?: string;
      minBinaryVersion?: string;
      admob?: Partial<Omit<AdMobRemotePolicy, "bannerInGameplay">>;
      offlineCoinVault?: Partial<OfflineCoinDecayConfig>;
      chat?: Partial<ChatRemotePolicy>;
    },
    actorEmail: string,
  ): LiveOpsRuntimeConfig {
    if (patch.liveopsSeason) this.config.liveopsSeason = patch.liveopsSeason.trim();
    if (patch.minBinaryVersion) this.config.minBinaryVersion = patch.minBinaryVersion.trim();
    if (patch.admob) {
      this.config.admob = {
        ...this.config.admob,
        ...patch.admob,
        bannerInGameplay: false, // Hard-locked false per Emperor UI Director constitution
      };
    }
    if (patch.offlineCoinVault) {
      this.config.offlineCoinVault = {
        ...this.config.offlineCoinVault,
        ...patch.offlineCoinVault,
      };
    }
    if (patch.chat) {
      this.config.chat = {
        ...this.config.chat,
        ...patch.chat,
      };
    }
    this.config.updatedAt = new Date().toISOString();
    this.config.updatedBy = actorEmail;
    return this.getConfig();
  }

  publishChapter(chapter: Omit<PublishedOtaChapter, "publishedAt" | "publishedBy">, actorEmail: string): PublishedOtaChapter {
    const entry: PublishedOtaChapter = {
      ...chapter,
      publishedAt: new Date().toISOString(),
      publishedBy: actorEmail,
    };
    this.config.publishedChapters = [entry, ...this.config.publishedChapters.filter((c) => c.id !== entry.id)].slice(0, 50);
    this.config.updatedAt = entry.publishedAt;
    this.config.updatedBy = actorEmail;
    return entry;
  }
}
