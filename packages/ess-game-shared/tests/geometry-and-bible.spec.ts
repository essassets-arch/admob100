import { describe, expect, it } from "vitest";
import {
  CARROM_WORLD_GEOMETRY,
  carromWorldToScreen,
  computeLevelFromTotalXp,
  computeNonogramBoardLayout,
  ExecutableGameBibleSchema,
  generateCanonicalCarromRack,
  getCarromBaselineForSeat,
  getCarromStrikerPositionMicro,
  getNonogramCellRect,
  getNonogramColClueRect,
  getNonogramRowClueRect,
  microToIcfMm,
  moderateMultiLangChat,
  xpRequiredForLevel,
} from "../src/index.js";

describe("Carrom WorldGeometry Single-Source Mathematical Invariants", () => {
  it("spawns the Red Queen at exact BOARD_CENTER (0,0) / (370mm, 370mm) with zero overlap across all 19 coins", () => {
    const rack = generateCanonicalCarromRack();
    expect(rack).toHaveLength(19);
    expect(rack[0].kind).toBe("queen");
    expect(rack[0].xMicro).toBe(CARROM_WORLD_GEOMETRY.BOARD_CENTER_MICRO.x);
    expect(rack[0].yMicro).toBe(CARROM_WORLD_GEOMETRY.BOARD_CENTER_MICRO.y);

    const mm = microToIcfMm(rack[0].xMicro, rack[0].yMicro);
    expect(mm.x).toBe(370);
    expect(mm.y).toBe(370);

    for (let i = 0; i < rack.length; i++) {
      for (let j = i + 1; j < rack.length; j++) {
        const dx = rack[j].xMicro - rack[i].xMicro;
        const dy = rack[j].yMicro - rack[i].yMicro;
        const distSq = dx * dx + dy * dy;
        const minDist = rack[i].radiusMicro + rack[j].radiusMicro;
        expect(distSq).toBeGreaterThanOrEqual(minDist * minDist);
      }
    }
  });

  it("locks striker strictly onto activeBaseline across 1v1 and 2v2 seats and clamps within baseline span", () => {
    const s0 = getCarromStrikerPositionMicro(0, 2, 0.5);
    expect(s0.y).toBe(getCarromBaselineForSeat(0, 2).fixedMicro);
    expect(s0.x).toBe(142_500);

    const s1North = getCarromStrikerPositionMicro(1, 2, -2.5); // clamped to -1
    expect(s1North.y).toBe(345_000);
    expect(s1North.x).toBe(-285_000);

    const sEast2v2 = getCarromStrikerPositionMicro(1, 4, 0.25);
    expect(sEast2v2.x).toBe(345_000);
    expect(sEast2v2.y).toBe(71_250);
  });

  it("enforces pocket rim > capture invariant, realistic 280ms drop, and center-anchored screen bounds", () => {
    expect(CARROM_WORLD_GEOMETRY.POCKET_DROP_DURATION_MS).toBeGreaterThanOrEqual(240);
    for (const p of CARROM_WORLD_GEOMETRY.POCKETS) {
      expect(p.rimLipRadiusMicro).toBeGreaterThan(p.captureRadiusMicro);
      const pt = carromWorldToScreen(p.xMicro, p.yMicro, {
        width: 390,
        height: 664,
        dpr: 2,
        hudTopFraction: 0.17,
        hudBottomFraction: 0.26,
      });
      expect(pt.x).toBeGreaterThan(0);
      expect(pt.x).toBeLessThan(390);
      expect(pt.y).toBeGreaterThan(664 * 0.17);
      expect(pt.y).toBeLessThan(664 * 0.74);
    }
  });
});

describe("Nonogram WorldGeometry Single-Source Mathematical Invariants", () => {
  const viewports = [
    { name: "iPhone Short Safari", width: 390, height: 664 },
    { name: "iPhone 15 Pro", width: 393, height: 852 },
    { name: "Android Standard", width: 360, height: 800 },
    { name: "1080p Reference", width: 1080, height: 1920 },
  ];

  it("maintains exact 0.00px clue-to-cell center alignment and zero overlap for 5x5..20x20 on all viewports", () => {
    for (const vp of viewports) {
      for (const size of [5, 10, 15, 20] as const) {
        const layout = computeNonogramBoardLayout(size, {
          width: vp.width,
          height: vp.height,
          hudTopFraction: 0.18,
          hudBottomFraction: 0.24,
          horizontalMarginFraction: 0.04,
        });

        // Board stays strictly inside safe HUD window
        const topEdge = layout.boardFrame.cy - layout.boardFrame.height / 2;
        const botEdge = layout.boardFrame.cy + layout.boardFrame.height / 2;
        expect(topEdge).toBeGreaterThanOrEqual(vp.height * 0.18 - 0.01);
        expect(botEdge).toBeLessThanOrEqual(vp.height * 0.76 + 0.01);

        // Exact 0.00px row clue Y == cell center Y and col clue X == cell center X
        for (let r = 0; r < size; r++) {
          const rowClue = getNonogramRowClueRect(layout, r);
          const cell0 = getNonogramCellRect(layout, r, 0);
          expect(Math.abs(rowClue.cy - cell0.cy)).toBeLessThan(0.0001);
        }
        for (let c = 0; c < size; c++) {
          const colClue = getNonogramColClueRect(layout, c);
          const cell0 = getNonogramCellRect(layout, 0, c);
          expect(Math.abs(colClue.cx - cell0.cx)).toBeLessThan(0.0001);
        }

        // Zero cell overlap
        const a = getNonogramCellRect(layout, 0, 0);
        const b = getNonogramCellRect(layout, 0, 1);
        expect(b.cx - a.cx).toBeGreaterThan(a.width);

        // Generous tap target on 5x5 boards
        if (size === 5) {
          expect(layout.cellSizePx).toBeGreaterThanOrEqual(45);
        }
      }
    }
  });
});

describe("Executable Live Game Bible, XP Curve & Multi-Language Chat Filter", () => {
  it("computes deterministic ESS XP curve and rejects bannerInGameplay=true", () => {
    expect(xpRequiredForLevel(1, 100, 1.45)).toBe(100);
    expect(xpRequiredForLevel(5, 100, 1.45)).toBe(1031);
    const lvl = computeLevelFromTotalXp(380, 100, 1.45);
    expect(lvl.level).toBe(3);

    const invalidBible = ExecutableGameBibleSchema.safeParse({
      bibleVersion: 1,
      playModes: {
        offlinePassAndPlay1v1: true,
        offlinePassAndPlay2v2: true,
        offlineVsBot: true,
        online1v1: true,
        online2v2: true,
        onlinePrivateRoom: true,
      },
      currencies: ["coins"],
      progression: {
        baseXp: 100,
        exponent: 1.45,
        xpAwards: {
          online1v1Win: 100,
          online2v2Win: 120,
          onlineLoss: 35,
          bonusHighlight: 25,
          offlinePassPlay: 20,
          offlineVsBot: 15,
          offlinePassPlayDailyXpCap: 100,
          offlineVsBotDailyXpCap: 75,
        },
        levelMilestones: [],
      },
      dailyHooks: {
        spinner: {
          freePerDay: 1,
          maxRewardedSpinsPerDay: 2,
          slices: [
            { id: "a", label: "A", rewardType: "coins", amount: 100, weight: 50 },
            { id: "b", label: "B", rewardType: "coins", amount: 200, weight: 50 },
            { id: "c", label: "C", rewardType: "gems", amount: 5, weight: 10 }, // sums to 110 -> fail!
            { id: "d", label: "D", rewardType: "gems", amount: 5, weight: 10 },
          ],
        },
        coinBucket: { refillMinutes: 240, baseCoins: 1000, levelBonusPerLevel: 50, rewardedMultiplier: 2 },
        winChests: { slots: 4, winsPerGoldenKey: 3 },
      },
      admob: {
        enabled: true,
        adFreeFirstNGames: 4,
        adFreeFirstHours: 12,
        interstitialCooldownSec: 120,
        interstitialEveryNMatches: 2,
        maxInterstitialsPerSession: 6,
        suppressInterstitialAfterRewardedSec: 90,
        rewardedWinMultiplier: 2,
        bannerInGameplay: true, // MUST BE REJECTED!
        bannerAllowedScreens: [],
        appOpenCooldownHours: 4,
        skipAppOpenOnFirstLaunch: true,
        androidUnitIds: { rewarded: "", interstitial: "", banner: "", appOpen: "" },
        iosUnitIds: { rewarded: "", interstitial: "", banner: "", appOpen: "" },
        futureIapSkus: [],
      },
    });
    expect(invalidBible.success).toBe(false);
  });

  it("blocks UPI IDs, WhatsApp links, obfuscated Hinglish/Gujarati profanity, and allows clean banter", () => {
    expect(moderateMultiLangChat("Nice cut shot bhai! Rani to pappa ni!").allowed).toBe(true);
    expect(moderateMultiLangChat("Send money to fraudster@okaxis right now").allowed).toBe(false);
    expect(moderateMultiLangChat("Join https://wa.me/919876543210").allowed).toBe(false);
    expect(moderateMultiLangChat("b.h.e.n.c.h.o.d").allowed).toBe(false);
    expect(moderateMultiLangChat("chutiya player").sanitizedText).toContain("***");
    expect(moderateMultiLangChat("Call me on +91 98765 43210").sanitizedText).toContain("[private]");
  });
});
