import { describe, it, expect } from "vitest";
import { buildCarromApp } from "../app.js";
import { InMemoryCarromStore } from "../store/dataStore.js";
import {
  BOT_FEMALE_ROSTER_100,
  pickFemaleBotsForMatch,
} from "../modules/carrom/botRoster100.js";
import {
  CarromMode,
  ShotRejectReason,
  createStandardMatch,
  executeShot,
  validateShot,
} from "../engine/carromEngine.js";
import { SCALE } from "../engine/fixedMath.js";

describe("Carrom Clash Play Store Launch Features (100-Girl Bots, Powder/Power Shot, Bitmoji OAuth, Compliance)", () => {
  it("provides exactly 100 unique female club bot personas with zero duplicates in 2v2 selection", () => {
    expect(BOT_FEMALE_ROSTER_100.length).toBe(100);
    const names = new Set(BOT_FEMALE_ROSTER_100.map((b) => b.displayName));
    const ids = new Set(BOT_FEMALE_ROSTER_100.map((b) => b.id));
    expect(names.size).toBe(100);
    expect(ids.size).toBe(100);

    const picked3 = pickFemaleBotsForMatch(3, 1250);
    expect(picked3.length).toBe(3);
    expect(new Set(picked3.map((b) => b.displayName)).size).toBe(3);
  });

  it("applies Boric Powder (-32% friction glide) & One-Time Power Shot (+35% speed) and rejects duplicate uses", () => {
    const baseState = createStandardMatch(CarromMode.ClassicQueen, 2);
    const powderState = createStandardMatch(CarromMode.ClassicQueen, 2);
    const powerState = createStandardMatch(CarromMode.ClassicQueen, 2);

    const baseOut = executeShot(baseState, {
      seat: 0,
      strikerSlideMicro: 0n,
      aimDirXMicro: 0n,
      aimDirYMicro: SCALE,
      powerMicro: 850_000n,
    });
    const powderOut = executeShot(powderState, {
      seat: 0,
      strikerSlideMicro: 0n,
      aimDirXMicro: 0n,
      aimDirYMicro: SCALE,
      powerMicro: 850_000n,
      useBoricPowder: true,
    });
    const powerOut = executeShot(powerState, {
      seat: 0,
      strikerSlideMicro: 0n,
      aimDirXMicro: 0n,
      aimDirYMicro: SCALE,
      powerMicro: 850_000n,
      usePowerShot: true,
    });

    expect(baseOut.accepted).toBe(true);
    expect(powderOut.accepted).toBe(true);
    expect(powerOut.accepted).toBe(true);

    // Powder stays active for 1 remaining turn after first shot & pieces glide longer
    expect(powderState.powderTurnsRemaining).toBe(1);
    expect(powderOut.substepsSimulated).toBeGreaterThan(baseOut.substepsSimulated);
    // Power Shot generates noticeably higher max impact speed than standard shot
    expect(powerOut.maxImpactSpeed).toBeGreaterThan(baseOut.maxImpactSpeed);

    // Anti-cheat: seat 0 cannot use Boric Powder or Power Shot a second time in the same match!
    powderState.activeSeat = 0;
    expect(
      validateShot(powderState, {
        seat: 0,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: SCALE,
        powerMicro: 500_000n,
        useBoricPowder: true,
      })
    ).toBe(ShotRejectReason.BoostAlreadyUsed);

    powerState.activeSeat = 0;
    expect(
      validateShot(powerState, {
        seat: 0,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: SCALE,
        powerMicro: 500_000n,
        usePowerShot: true,
      })
    ).toBe(ShotRejectReason.BoostAlreadyUsed);
  });

  it("links Snapchat Bitmoji avatar URL safely, blocks untrusted SSRF avatar hosts, and serves AdMob/Play Store compliance routes", async () => {
    const server = await buildCarromApp(
      { NODE_ENV: "test", ALLOW_DEV_OAUTH_TOKENS: "true" },
      new InMemoryCarromStore()
    );
    try {
      const guest = await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-bitmoji-qa-001", displayName: "Striker_QA" },
      });
      expect(guest.statusCode).toBe(200);
      const { accessToken } = guest.json();

      // 1. Trusted Bitmoji CDN URL is accepted and stored
      const snapLink = await server.app.inject({
        method: "POST",
        url: "/v1/auth/oauth/link",
        headers: { authorization: `Bearer ${accessToken}` },
        payload: {
          provider: "snapchat",
          idToken:
            "dev:snap_user_77:player@snap.com:RiyaSnap:https://sdk.bitmoji.com/render/panel/avatar_77.png",
        },
      });
      expect(snapLink.statusCode).toBe(200);
      expect(snapLink.json().player.provider).toBe("snapchat");
      expect(snapLink.json().player.avatarProvider).toBe("snapchat_bitmoji");
      expect(snapLink.json().player.avatarUrl).toBe(
        "https://sdk.bitmoji.com/render/panel/avatar_77.png"
      );

      // 2. Untrusted internal SSRF avatar URL is stripped safely
      const badAvatar = await server.app.inject({
        method: "POST",
        url: "/v1/auth/oauth/link",
        headers: { authorization: `Bearer ${accessToken}` },
        payload: {
          provider: "google",
          idToken: "dev:goog_88:a@b.com:Tester:http://169.254.169.254/latest/meta-data",
        },
      });
      expect(badAvatar.statusCode).toBe(200);
      expect(badAvatar.json().player.avatarUrl).not.toContain("169.254.169.254");

      // 3. AdMob app-ads.txt + Play Store Privacy & Account Deletion routes return 200
      const adsTxt = await server.app.inject({ method: "GET", url: "/app-ads.txt" });
      expect(adsTxt.statusCode).toBe(200);
      expect(adsTxt.body).toContain("pub-9661048212416719");

      const privacy = await server.app.inject({ method: "GET", url: "/privacy" });
      expect(privacy.statusCode).toBe(200);
      expect(privacy.body).toContain("Emperor Smart Solutions");

      const deletion = await server.app.inject({ method: "GET", url: "/account-deletion" });
      expect(deletion.statusCode).toBe(200);
      expect(deletion.body).toContain("DELETE /v1/auth/account");
    } finally {
      await server.app.close();
    }
  });
});
