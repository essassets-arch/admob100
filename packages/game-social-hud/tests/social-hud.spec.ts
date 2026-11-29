import { describe, expect, it } from "vitest";
import { CARROM_SOCIAL_PRESETS, EssGameSocialHudController, NONOGRAM_SOCIAL_PRESETS } from "../src/index.js";

describe("@ess/game-social-hud Universal In-Match Controller", () => {
  it("enforces 4 msgs/10s chat rate limit, duplicate drop, Under-13 quick-only, and multi-lang moderation", () => {
    const hud = new EssGameSocialHudController({
      gameId: "carrom_clash_021",
      localUserId: "u1",
      localDisplayName: "Aarav",
      isUnder13SafeChat: false,
    });

    expect(hud.tryComposeChat("Nice shot 1", 1000).ok).toBe(true);
    expect(hud.tryComposeChat("Nice shot 1", 1100).error).toBe("DUPLICATE_SPAM_DROPPED");
    expect(hud.tryComposeChat("Nice shot 2", 1200).ok).toBe(true);
    expect(hud.tryComposeChat("Nice shot 3", 1300).ok).toBe(true);
    expect(hud.tryComposeChat("Nice shot 4", 1400).ok).toBe(true);
    expect(hud.tryComposeChat("Nice shot 5", 1500).error).toBe("CHAT_RATE_LIMITED");
    expect(hud.tryComposeChat("pay@okicici", 12_000).error).toBe("UPI_SCAM_BLOCKED");

    const safeHud = new EssGameSocialHudController({
      gameId: "inkclash_001",
      localUserId: "u2",
      localDisplayName: "Kid",
      isUnder13SafeChat: true,
    });
    expect(safeHud.tryComposeChat("hello freeform", 1000, false).error).toBe("SAFE_CHAT_QUICK_ONLY");
    expect(safeHud.tryComposeChat("Good luck!", 1000, true).ok).toBe(true);
  });

  it("enforces APPROVED-only soundboard + 4s cooldown, 3 gifts/15s, mute filtering & 15-msg report snapshot", () => {
    const hud = new EssGameSocialHudController({
      gameId: "carrom_clash_021",
      localUserId: "u1",
      localDisplayName: "Aarav",
      isUnder13SafeChat: false,
    });

    hud.setApprovedSoundboard([
      {
        clipId: "clip_guj_rani",
        title: "Rani To Pappa Ni!",
        captionText: "Rani to pappa ni!",
        language: "gu-IN",
        audioUrl: "/audio/rani.wav",
        status: "APPROVED",
      },
      {
        clipId: "clip_unapproved",
        title: "Pending",
        captionText: "Pending",
        language: "hi-IN",
        audioUrl: "/audio/p.wav",
        status: "PENDING_APPROVAL",
      },
    ]);

    expect(hud.getSoundboard()).toHaveLength(1);
    expect(hud.tryTriggerAudioClip("clip_unapproved", 5000).error).toBe("CLIP_NOT_APPROVED");
    expect(hud.tryTriggerAudioClip("clip_guj_rani", 5000).ok).toBe(true);
    expect(hud.tryTriggerAudioClip("clip_guj_rani", 7000).error).toBe("AUDIO_COOLDOWN_ACTIVE");
    expect(hud.tryTriggerAudioClip("clip_guj_rani", 9500).ok).toBe(true);

    expect(hud.tryThrowGift("gift_cutting_chai", 1000).ok).toBe(true);
    expect(hud.tryThrowGift("gift_cutting_chai", 2000).ok).toBe(true);
    expect(hud.tryThrowGift("gift_cutting_chai", 3000).ok).toBe(true);
    expect(hud.tryThrowGift("gift_cutting_chai", 4000).error).toBe("GIFT_RATE_LIMITED");

    for (let i = 0; i < 20; i++) {
      hud.ingestMessage({
        id: `m${i}`,
        senderId: "u9",
        senderName: "Rival",
        kind: "text",
        body: `Msg ${i}`,
        timestampMs: 1000 + i,
      });
    }
    const report = hud.buildReportPayload("u9", "Spam");
    expect(report.transcript).toHaveLength(15);

    expect(hud.toggleMuteUser("u9")).toBe(true);
    expect(
      hud.ingestMessage({
        id: "m21",
        senderId: "u9",
        senderName: "Rival",
        kind: "text",
        body: "Ignored",
        timestampMs: 9999,
      }),
    ).toBe(false);
  });

  it("propagates instant Admin Global Mute kill-switch, Mute-All mode, and game-specific 3D social presets", () => {
    const hud = new EssGameSocialHudController({
      gameId: "inkclash_001",
      localUserId: "me",
      localDisplayName: "Kaito",
      isUnder13SafeChat: false,
    });

    hud.setApprovedSoundboard([
      {
        clipId: "clip_kyoto_clear",
        title: "Speed Clear!",
        captionText: "Lightning clear!",
        language: "en-IN",
        audioUrl: "/v1/public/audio/clip_kyoto_clear",
        status: "APPROVED",
      },
    ]);
    expect(hud.tryTriggerAudioClip("clip_kyoto_clear", 10_000).ok).toBe(true);

    // Admin hits 1-click Global Mute kill-switch -> clip immediately purged!
    hud.setApprovedSoundboard([
      {
        clipId: "clip_kyoto_clear",
        title: "Speed Clear!",
        captionText: "Lightning clear!",
        language: "en-IN",
        audioUrl: "/v1/public/audio/clip_kyoto_clear",
        status: "MUTED",
      },
    ]);
    expect(hud.getSoundboard()).toHaveLength(0);
    expect(hud.tryTriggerAudioClip("clip_kyoto_clear", 20_000).error).toBe("CLIP_NOT_APPROVED");

    // Mute-All blocks rivals but preserves local user's own echo
    hud.setMuteAll(true);
    expect(hud.isMutedAll()).toBe(true);
    expect(
      hud.ingestMessage({ id: "r1", senderId: "rival", senderName: "Rival", kind: "text", body: "Hi", timestampMs: 1 }),
    ).toBe(false);
    expect(
      hud.ingestMessage({ id: "s1", senderId: "me", senderName: "Kaito", kind: "quick", body: "GG!", timestampMs: 2 }),
    ).toBe(true);

    expect(CARROM_SOCIAL_PRESETS.gifts[0].label).toBe("Cutting Chai");
    expect(NONOGRAM_SOCIAL_PRESETS.gifts[0].label).toBe("Matcha Cup");
  });
});
