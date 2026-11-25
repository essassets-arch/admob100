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
  bronze: { rarity: "bronze", durationSec: 15 * 60, coinsMin: 60, coinsMax: 95, xpReward: 40 },
  silver: { rarity: "silver", durationSec: 60 * 60, coinsMin: 120, coinsMax: 180, xpReward: 85 },
  gold: { rarity: "gold", durationSec: 3 * 60 * 60, coinsMin: 200, coinsMax: 290, xpReward: 150 },
  emperor: { rarity: "emperor", durationSec: 6 * 60 * 60, coinsMin: 380, coinsMax: 540, xpReward: 280 },
};

export function selectWinChestRarity(totalWins: number): ChestRarity {
  const pos = totalWins % 12;
  if (pos === 0 && totalWins > 0) return "emperor";
  if (pos === 4 || pos === 9) return "gold";
  if (pos === 2 || pos === 6 || pos === 10) return "silver";
  return "bronze";
}

export interface DailyTier {
  readonly day: number;
  readonly coins: number;
  readonly xp: number;
  readonly streakFreezes: number;
}

export const DAILY_CALENDAR: readonly DailyTier[] = [
  { day: 1, coins: 45, xp: 30, streakFreezes: 0 },
  { day: 2, coins: 70, xp: 40, streakFreezes: 0 },
  { day: 3, coins: 100, xp: 55, streakFreezes: 0 },
  { day: 4, coins: 130, xp: 70, streakFreezes: 0 },
  { day: 5, coins: 165, xp: 90, streakFreezes: 1 },
  { day: 6, coins: 220, xp: 120, streakFreezes: 0 },
  { day: 7, coins: 380, xp: 200, streakFreezes: 1 },
];

export interface SeasonTierReward {
  readonly tier: number;
  readonly requiredXp: number;
  readonly coins: number;
  readonly streakFreezes: number;
  readonly characterId?: string;
  readonly skinId?: string;
}

export function getSeasonTierReward(tier: number): SeasonTierReward {
  const clamped = Math.max(1, Math.min(30, tier));
  const requiredXp = clamped * 120;
  if (clamped === 8) return { tier: clamped, requiredXp, coins: 120, streakFreezes: 0, characterId: "char_10_panda_bao" };
  if (clamped === 13) return { tier: clamped, requiredXp, coins: 150, streakFreezes: 0, skinId: "tile_gold_kintsugi" };
  if (clamped === 18) return { tier: clamped, requiredXp, coins: 220, streakFreezes: 1, characterId: "char_14_kintsugi_fox" };
  if (clamped === 30) return { tier: clamped, requiredXp, coins: 650, streakFreezes: 2, characterId: "char_20_grandmaster_sumi" };
  if (clamped % 5 === 0) return { tier: clamped, requiredXp, coins: 350, streakFreezes: 1 };
  return { tier: clamped, requiredXp, coins: 100 + clamped * 15, streakFreezes: 0 };
}
