import { moderateMultiLangChat } from "@emperor/ess-game-shared";

export type SocialHudTab = "chat" | "reactions" | "soundboard" | "gifts";

export interface SocialReactionItem {
  id: string;
  label: string;
  artKey: string;
}

export interface SocialGiftItem {
  id: string;
  label: string;
  coinCost: number;
  artKey: string;
}

export interface SocialAudioSlot {
  clipId: string;
  title: string;
  captionText: string;
  language: string;
  audioUrl: string;
  status: "APPROVED" | "MUTED" | "PENDING_APPROVAL" | "REJECTED";
}

export interface SocialHudMessage {
  id: string;
  senderId: string;
  senderName: string;
  kind: "text" | "quick" | "reaction" | "audio" | "gift";
  body: string;
  metaId?: string;
  timestampMs: number;
}

export interface SocialHudConfig {
  gameId: string;
  localUserId: string;
  localDisplayName: string;
  isUnder13SafeChat: boolean;
  chatMaxPer10Sec?: number;
  audioCooldownMs?: number;
  giftMaxPer15Sec?: number;
}

export const CARROM_SOCIAL_PRESETS = {
  quickChats: [
    "Nice cut!",
    "Clean rebound!",
    "Cover the Queen!",
    "Well played!",
    "Rematch?",
    "Great break!",
  ],
  reactions: [
    { id: "nice_cut", label: "Nice Cut", artKey: "Icons3D/icon_emote_nice" },
    { id: "rebound", label: "Rebound", artKey: "Icons3D/icon_emote_clutch" },
    { id: "cover_it", label: "Cover It", artKey: "Icons3D/icon_emote_queen" },
    { id: "well_played", label: "Well Played", artKey: "Icons3D/icon_emote_gg" },
  ] as readonly SocialReactionItem[],
  gifts: [
    { id: "gift_cutting_chai", label: "Cutting Chai", coinCost: 50, artKey: "Icons3D/icon_gift_chai" },
    { id: "gift_red_rose", label: "Red Rose", coinCost: 100, artKey: "Icons3D/icon_gift_rose" },
    { id: "gift_brass_crown", label: "Brass Crown", coinCost: 250, artKey: "Icons3D/icon_crown_queen" },
    { id: "gift_club_trophy", label: "Club Crest", coinCost: 500, artKey: "Icons3D/icon_club_crest" },
  ] as readonly SocialGiftItem[],
} as const;

export const NONOGRAM_SOCIAL_PRESETS = {
  quickChats: [
    "Good luck!",
    "Lightning clear!",
    "Cross-clear!",
    "Close race!",
    "Well solved!",
    "Rematch?",
  ],
  reactions: [
    { id: "sharp_logic", label: "Sharp Logic", artKey: "Icons3D/icon_emote_gg" },
    { id: "cross_clear", label: "Cross Clear", artKey: "Icons3D/icon_emote_clutch" },
    { id: "speed_solve", label: "Fast Solve", artKey: "Icons3D/icon_emote_nice" },
    { id: "respect", label: "Respect", artKey: "Icons3D/icon_emote_queen" },
  ] as readonly SocialReactionItem[],
  gifts: [
    { id: "gift_matcha", label: "Matcha Cup", coinCost: 50, artKey: "Icons3D/icon_gift_chai" },
    { id: "gift_sakura", label: "Sakura Bloom", coinCost: 100, artKey: "Icons3D/icon_gift_rose" },
    { id: "gift_gold_brush", label: "Gold Brush", coinCost: 250, artKey: "Icons3D/icon_crown_queen" },
    { id: "gift_scroll", label: "Atelier Seal", coinCost: 500, artKey: "Icons3D/icon_club_crest" },
  ] as readonly SocialGiftItem[],
} as const;

/**
 * Reusable engine-agnostic state & safety controller for @ess/game-social-hud.
 * Mirrors 1:1 with Unity C# `Emperor.Core.EssGameSocialHud`.
 */
export class EssGameSocialHudController {
  private readonly cfg: Required<SocialHudConfig>;
  private readonly mutedUserIds = new Set<string>();
  private muteAll = false;
  private readonly messages: SocialHudMessage[] = [];
  private readonly chatTimestamps: number[] = [];
  private readonly giftTimestamps: number[] = [];
  private lastAudioSentMs = -999_999;
  private lastMessageBody = "";
  private soundboard: SocialAudioSlot[] = [];

  constructor(config: SocialHudConfig) {
    this.cfg = {
      ...config,
      chatMaxPer10Sec: config.chatMaxPer10Sec ?? 4,
      audioCooldownMs: config.audioCooldownMs ?? 4000,
      giftMaxPer15Sec: config.giftMaxPer15Sec ?? 3,
    };
  }

  setApprovedSoundboard(clips: SocialAudioSlot[]): void {
    this.soundboard = clips.filter((c) => c.status === "APPROVED").slice(0, 6);
  }

  getSoundboard(): readonly SocialAudioSlot[] {
    return this.soundboard;
  }

  setMuteAll(muted: boolean): void {
    this.muteAll = muted;
  }

  isMutedAll(): boolean {
    return this.muteAll;
  }

  toggleMuteUser(userId: string): boolean {
    if (this.mutedUserIds.has(userId)) {
      this.mutedUserIds.delete(userId);
      return false;
    }
    this.mutedUserIds.add(userId);
    return true;
  }

  tryComposeChat(rawText: string, nowMs = Date.now(), isQuickPreset = false): {
    ok: boolean;
    error?: string;
    sanitized?: string;
  } {
    if (this.cfg.isUnder13SafeChat && !isQuickPreset) {
      return { ok: false, error: "SAFE_CHAT_QUICK_ONLY" };
    }
    const cutoff = nowMs - 10_000;
    while (this.chatTimestamps.length > 0 && this.chatTimestamps[0] < cutoff) {
      this.chatTimestamps.shift();
    }
    if (this.chatTimestamps.length >= this.cfg.chatMaxPer10Sec) {
      return { ok: false, error: "CHAT_RATE_LIMITED" };
    }

    const mod = moderateMultiLangChat(rawText, true);
    if (!mod.allowed) {
      return { ok: false, error: mod.flaggedReasons[0] ?? "MESSAGE_BLOCKED" };
    }
    if (!isQuickPreset && mod.sanitizedText === this.lastMessageBody) {
      return { ok: false, error: "DUPLICATE_SPAM_DROPPED" };
    }

    this.chatTimestamps.push(nowMs);
    this.lastMessageBody = mod.sanitizedText;
    return { ok: true, sanitized: mod.sanitizedText };
  }

  tryTriggerAudioClip(clipId: string, nowMs = Date.now()): {
    ok: boolean;
    error?: string;
    clip?: SocialAudioSlot;
  } {
    if (nowMs - this.lastAudioSentMs < this.cfg.audioCooldownMs) {
      return { ok: false, error: "AUDIO_COOLDOWN_ACTIVE" };
    }
    const clip = this.soundboard.find((c) => c.clipId === clipId && c.status === "APPROVED");
    if (!clip) {
      return { ok: false, error: "CLIP_NOT_APPROVED" };
    }
    this.lastAudioSentMs = nowMs;
    return { ok: true, clip };
  }

  tryThrowGift(giftId: string, nowMs = Date.now()): { ok: boolean; error?: string; giftId?: string } {
    const cutoff = nowMs - 15_000;
    while (this.giftTimestamps.length > 0 && this.giftTimestamps[0] < cutoff) {
      this.giftTimestamps.shift();
    }
    if (this.giftTimestamps.length >= this.cfg.giftMaxPer15Sec) {
      return { ok: false, error: "GIFT_RATE_LIMITED" };
    }
    this.giftTimestamps.push(nowMs);
    return { ok: true, giftId };
  }

  ingestMessage(msg: SocialHudMessage): boolean {
    if (msg.senderId !== this.cfg.localUserId && (this.muteAll || this.mutedUserIds.has(msg.senderId))) {
      return false;
    }
    this.messages.push(msg);
    if (this.messages.length > 60) this.messages.shift();
    return true;
  }

  getVisibleMessages(): readonly SocialHudMessage[] {
    return this.messages;
  }

  /**
   * Atomically snapshots the last 15 room messages for 1-tap Admin Chat Moderation reports.
   */
  buildReportPayload(reportedUserId: string, reason: string): {
    gameId: string;
    reporterUserId: string;
    reportedUserId: string;
    reason: string;
    transcript: SocialHudMessage[];
  } {
    return {
      gameId: this.cfg.gameId,
      reporterUserId: this.cfg.localUserId,
      reportedUserId,
      reason: reason.trim().slice(0, 120) || "Inappropriate chat",
      transcript: this.messages.slice(-15),
    };
  }
}
