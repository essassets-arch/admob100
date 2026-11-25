/**
 * ELO Rating Engine, 6 Competitive Arenas, Win Chest Drops, Daily Calendar & 30-Day Free Season Track.
 */

export interface DivisionInfo {
  readonly index: number;
  readonly name: string;
  readonly minElo: number;
  readonly maxElo: number;
}

export const DIVISIONS: readonly DivisionInfo[] = [
  { index: 0, name: "Bronze Arena", minElo: 0, maxElo: 999 },
  { index: 1, name: "Silver Arena", minElo: 1000, maxElo: 1199 },
  { index: 2, name: "Gold Arena II", minElo: 1200, maxElo: 1399 },
  { index: 3, name: "Emerald Arena", minElo: 1400, maxElo: 1649 },
  { index: 4, name: "Obsidian Arena", minElo: 1650, maxElo: 1899 },
  { index: 5, name: "Emperor Crown", minElo: 1900, maxElo: 99999 },
];

export function divisionForElo(elo: number): DivisionInfo {
  for (let i = DIVISIONS.length - 1; i >= 0; i--) {
    if (elo >= DIVISIONS[i].minElo) return DIVISIONS[i];
  }
  return DIVISIONS[0];
}

export function calculateEloDelta(playerElo: number, opponentElo: number, outcome: 1 | 0.5 | 0, kFactor = 32): number {
  const expected = 1 / (1 + Math.pow(10, (opponentElo - playerElo) / 400));
  const raw = Math.round(kFactor * (outcome - expected));
  if (outcome === 1) return Math.max(8, raw);
  if (outcome === 0) return Math.min(-6, raw);
  return raw;
}

export type ChestRarity = "bronze" | "silver" | "gold" | "emperor";

export interface ChestSpec {
  readonly rarity: ChestRarity;
  readonly durationSec: number;
  readonly coinsMin: number;
  readonly coinsMax: number;
  readonly xpReward: number;
}

export const CHEST_SPECS: Record<ChestRarity, ChestSpec> = {
  bronze: { rarity: "bronze", durationSec: 15 * 60, coinsMin: 55, coinsMax: 90, xpReward: 40 },
  silver: { rarity: "silver", durationSec: 60 * 60, coinsMin: 110, coinsMax: 165, xpReward: 85 },
  gold: { rarity: "gold", durationSec: 3 * 60 * 60, coinsMin: 180, coinsMax: 260, xpReward: 150 },
  emperor: { rarity: "emperor", durationSec: 6 * 60 * 60, coinsMin: 340, coinsMax: 480, xpReward: 280 },
};

/**
 * Deterministic Clash-Royale-style Win Chest rotation cycle (predictable high-delight pacing, never predatory RNG).
 */
export function selectWinChestRarity(totalWins: number): ChestRarity {
  const cyclePos = totalWins % 12;
  if (cyclePos === 0 && totalWins > 0) return "emperor";
  if (cyclePos === 4 || cyclePos === 9) return "gold";
  if (cyclePos === 2 || cyclePos === 6 || cyclePos === 10) return "silver";
  return "bronze";
}

export interface DailyTier {
  readonly day: number;
  readonly coins: number;
  readonly xp: number;
  readonly streakFreezes: number;
  readonly label: string;
}

export const DAILY_CALENDAR: readonly DailyTier[] = [
  { day: 1, coins: 40, xp: 25, streakFreezes: 0, label: "Day 1 Warmup" },
  { day: 2, coins: 65, xp: 35, streakFreezes: 0, label: "Day 2 Spark" },
  { day: 3, coins: 90, xp: 50, streakFreezes: 0, label: "Day 3 Momentum" },
  { day: 4, coins: 120, xp: 65, streakFreezes: 0, label: "Day 4 Craft" },
  { day: 5, coins: 150, xp: 85, streakFreezes: 1, label: "Day 5 + Freeze" },
  { day: 6, coins: 210, xp: 110, streakFreezes: 0, label: "Day 6 Surge" },
  { day: 7, coins: 350, xp: 180, streakFreezes: 1, label: "Day 7 Grand Chest" },
];

export interface CosmeticItem {
  readonly id: string;
  readonly type: "tile_skin" | "avatar_ring";
  readonly displayName: string;
  readonly costCoins: number;
}

export const COSMETIC_CATALOG: readonly CosmeticItem[] = [
  { id: "hinoki_alabaster", type: "tile_skin", displayName: "Hinoki Alabaster", costCoins: 0 },
  { id: "kyoto_jade", type: "tile_skin", displayName: "Kyoto Jade Ceramic", costCoins: 320 },
  { id: "gold_kintsugi", type: "tile_skin", displayName: "Gold Kintsugi Ivory", costCoins: 540 },
  { id: "obsidian_gem", type: "tile_skin", displayName: "Obsidian Sapphire Gem", costCoins: 720 },
  { id: "studio", type: "avatar_ring", displayName: "Studio Slate", costCoins: 0 },
  { id: "cobalt", type: "avatar_ring", displayName: "Cobalt Pulse", costCoins: 180 },
  { id: "jade", type: "avatar_ring", displayName: "Kyoto Emerald", costCoins: 280 },
  { id: "emperor", type: "avatar_ring", displayName: "Emperor Gold", costCoins: 450 },
];

export interface SeasonTierReward {
  readonly tier: number;
  readonly requiredXp: number;
  readonly coins: number;
  readonly streakFreezes: number;
  readonly cosmeticId?: string;
}

export function getSeasonTierReward(tier: number): SeasonTierReward {
  const clamped = Math.max(1, Math.min(30, tier));
  const requiredXp = clamped * 120;
  if (clamped === 13) return { tier: clamped, requiredXp, coins: 100, streakFreezes: 0, cosmeticId: "gold_kintsugi" };
  if (clamped === 30) return { tier: clamped, requiredXp, coins: 600, streakFreezes: 2, cosmeticId: "obsidian_gem" };
  if (clamped % 5 === 0) return { tier: clamped, requiredXp, coins: 350, streakFreezes: 1 };
  return { tier: clamped, requiredXp, coins: 100 + clamped * 15, streakFreezes: 0 };
}
