export interface ServerCharacterSpec {
  id: string;
  index: number;
  name: string;
  title: string;
  rarity: "common" | "rare" | "epic" | "legendary";
  requiredPlayerLevel: number;
  coinCost: number;
  chapterName: string;
  themeWorld: string;
  specialtyName: string;
  specialtyCode: string;
  specialtyValue: number;
  specialtyDescription: string;
}

export interface DailyCalendarSpec {
  day: number;
  coins: number;
  hints: number;
  freezes: number;
  rareChest: boolean;
}

export interface OfflineCoinDecayConfig {
  tier1MaxSec: number;
  tier1Coins: number;
  tier2MaxSec: number;
  tier2Coins: number;
  tier3MaxSec: number;
  tier3Coins: number;
  tier4MaxSec: number;
  tier4Coins: number;
  floorCoins: number;
}

export const DEFAULT_OFFLINE_COIN_DECAY: OfflineCoinDecayConfig = {
  tier1MaxSec: 180,
  tier1Coins: 500,
  tier2MaxSec: 240,
  tier2Coins: 400,
  tier3MaxSec: 300,
  tier3Coins: 300,
  tier4MaxSec: 420,
  tier4Coins: 200,
  floorCoins: 100,
};

export const DAILY_CALENDAR: readonly DailyCalendarSpec[] = [
  { day: 1, coins: 120, hints: 0, freezes: 0, rareChest: false },
  { day: 2, coins: 60, hints: 2, freezes: 0, rareChest: false },
  { day: 3, coins: 220, hints: 0, freezes: 0, rareChest: false },
  { day: 4, coins: 100, hints: 0, freezes: 1, rareChest: false },
  { day: 5, coins: 380, hints: 0, freezes: 0, rareChest: false },
  { day: 6, coins: 450, hints: 2, freezes: 0, rareChest: true },
  { day: 7, coins: 750, hints: 3, freezes: 1, rareChest: true },
];

/**
 * Authoritative 20 Ink Masters Merit-Only Catalog (1:1 parity with Unity `characters_catalog.json` v3).
 * Characters are unlocked STRICTLY by reaching `requiredPlayerLevel` + spending earned in-game coins.
 */
export const INK_MASTERS_CATALOG: readonly ServerCharacterSpec[] = [
  { id: "char_01_kitsune_hiro", index: 1, name: "Kitsune Hiro", title: "Paper-Fold Fox", rarity: "common", requiredPlayerLevel: 1, coinCost: 0, chapterName: "Kyoto Bamboo Village", themeWorld: "Kyoto Bamboo Village", specialtyName: "Origami Foresight", specialtyCode: "vault_grace_sec", specialtyValue: 15, specialtyDescription: "+15s grace on Tier-1 500-Coin Vault in Offline Saga" },
  { id: "char_02_mochi_tanuki", index: 2, name: "Mochi Tanuki", title: "Matcha Tea Spirit", rarity: "common", requiredPlayerLevel: 3, coinCost: 180, chapterName: "Kyoto Bamboo Village", themeWorld: "Kyoto Bamboo Village", specialtyName: "Matcha Calm", specialtyCode: "mistake_shield", specialtyValue: 1, specialtyDescription: "Forgives your first mistake each Offline Saga stage" },
  { id: "char_03_sora_crane", index: 3, name: "Sora Crane", title: "Origami Sky Wing", rarity: "common", requiredPlayerLevel: 5, coinCost: 220, chapterName: "Kyoto Bamboo Village", themeWorld: "Kyoto Bamboo Village", specialtyName: "Sky Glimpse", specialtyCode: "auto_zero_lines", specialtyValue: 1, specialtyDescription: "Auto-marks 0-clue lines & reveals 1 starter anchor in Saga" },
  { id: "char_04_bento_shiba", index: 4, name: "Bento Shiba", title: "Kyoto Artisan Pup", rarity: "common", requiredPlayerLevel: 8, coinCost: 260, chapterName: "Sakura River Crossing", themeWorld: "Sakura River Crossing", specialtyName: "Artisan Focus", specialtyCode: "xp_bonus_pct", specialtyValue: 10, specialtyDescription: "+10% Master Account XP on every 3-Star Saga clear" },
  { id: "char_05_pebble_kappa", index: 5, name: "Pebble Kappa", title: "River Jade Sprite", rarity: "common", requiredPlayerLevel: 11, coinCost: 300, chapterName: "Sakura River Crossing", themeWorld: "Sakura River Crossing", specialtyName: "River Flow", specialtyCode: "cross_bonus_coins", specialtyValue: 15, specialtyDescription: "+15 bonus coins on every Cross-Clear combo in Saga" },
  { id: "char_06_nori_cat", index: 6, name: "Nori Cat", title: "Lucky Studio Neko", rarity: "common", requiredPlayerLevel: 14, coinCost: 340, chapterName: "Sakura River Crossing", themeWorld: "Sakura River Crossing", specialtyName: "Lucky Bell", specialtyCode: "hint_drop_pct", specialtyValue: 20, specialtyDescription: "20% chance for a free +1 Hint Crystal drop on Saga clear" },
  { id: "char_07_koi_ren", index: 7, name: "Koi Ren", title: "Golden Pond Spirit", rarity: "rare", requiredPlayerLevel: 18, coinCost: 480, chapterName: "Golden Temple Terrace", themeWorld: "Golden Temple Terrace", specialtyName: "Golden Upstream", specialtyCode: "coin_bonus_pct", specialtyValue: 8, specialtyDescription: "+8% Saga Coin Vault payout across all speed tiers" },
  { id: "char_08_sakura_yuki", index: 8, name: "Sakura Yuki", title: "Blossom Porcelain", rarity: "rare", requiredPlayerLevel: 22, coinCost: 520, chapterName: "Golden Temple Terrace", themeWorld: "Golden Temple Terrace", specialtyName: "Blossom Drift", specialtyCode: "decay_slow_pct", specialtyValue: 15, specialtyDescription: "Slows Offline Coin Vault decay by 15% after 3 minutes" },
  { id: "char_09_daruma_ken", index: 9, name: "Daruma Ken", title: "Lacquer Champion", rarity: "rare", requiredPlayerLevel: 26, coinCost: 560, chapterName: "Golden Temple Terrace", themeWorld: "Golden Temple Terrace", specialtyName: "Unbreakable Will", specialtyCode: "mistake_shield", specialtyValue: 2, specialtyDescription: "Shields your first 2 mistakes on Saga Boss Stages" },
  { id: "char_10_panda_bao", index: 10, name: "Bamboo Bao", title: "Zen Brush Monk", rarity: "rare", requiredPlayerLevel: 32, coinCost: 600, chapterName: "Jade Observatory", themeWorld: "Jade Observatory", specialtyName: "Zen Clarity", specialtyCode: "free_temp_hint", specialtyValue: 1, specialtyDescription: "+1 free Zen Hint highlight every Offline Saga stage" },
  { id: "char_11_lantern_owl", index: 11, name: "Lantern Hoot", title: "Twilight Scholar", rarity: "rare", requiredPlayerLevel: 38, coinCost: 640, chapterName: "Jade Observatory", themeWorld: "Jade Observatory", specialtyName: "Twilight Insight", specialtyCode: "starter_anchors", specialtyValue: 2, specialtyDescription: "Reveals 2 logical anchor cells at start of 10x10+ Saga" },
  { id: "char_12_frog_kero", index: 12, name: "Origami Kero", title: "Ceramic Ninja Frog", rarity: "rare", requiredPlayerLevel: 45, coinCost: 680, chapterName: "Jade Observatory", themeWorld: "Jade Observatory", specialtyName: "Ninja Leap", specialtyCode: "vault_grace_sec", specialtyValue: 25, specialtyDescription: "+25s extra grace on Tier-1 500-Coin speed window" },
  { id: "char_13_tengu_raijin", index: 13, name: "Tengu Raijin", title: "Thunder Brush", rarity: "epic", requiredPlayerLevel: 55, coinCost: 950, chapterName: "Thunder Shrine Spire", themeWorld: "Thunder Shrine Spire", specialtyName: "Thunder Sweep", specialtyCode: "starter_row_clear", specialtyValue: 1, specialtyDescription: "Auto-completes 1 starter row on 10x10+ Saga boards" },
  { id: "char_14_kintsugi_fox", index: 14, name: "Kintsugi Fox", title: "24K Porcelain Spirit", rarity: "epic", requiredPlayerLevel: 65, coinCost: 1100, chapterName: "Thunder Shrine Spire", themeWorld: "Thunder Shrine Spire", specialtyName: "24K Repair", specialtyCode: "mistake_shield", specialtyValue: 1, specialtyDescription: "Turns your 1st Saga mistake into a golden logical reveal" },
  { id: "char_15_shogun_beetle", index: 15, name: "Shogun Kabuto", title: "Brass Origami Knight", rarity: "epic", requiredPlayerLevel: 75, coinCost: 1200, chapterName: "Imperial Cloud Citadel", themeWorld: "Imperial Cloud Citadel", specialtyName: "Iron Formation", specialtyCode: "coin_bonus_pct", specialtyValue: 15, specialtyDescription: "+15% Boss Stage Coins & Master XP bonus" },
  { id: "char_16_moon_usagi", index: 16, name: "Moon Usagi", title: "Celestial Jade Rabbit", rarity: "epic", requiredPlayerLevel: 85, coinCost: 1300, chapterName: "Imperial Cloud Citadel", themeWorld: "Imperial Cloud Citadel", specialtyName: "Starlight Hint", specialtyCode: "free_temp_hint", specialtyValue: 1, specialtyDescription: "Starts every Offline Saga stage with 1 free Starlight Hint" },
  { id: "char_17_obsidian_kuro", index: 17, name: "Obsidian Kuro", title: "Sapphire Dragon-Koi", rarity: "epic", requiredPlayerLevel: 92, coinCost: 1450, chapterName: "Imperial Cloud Citadel", themeWorld: "Imperial Cloud Citadel", specialtyName: "Abyssal Precision", specialtyCode: "coin_bonus_pct", specialtyValue: 20, specialtyDescription: "+20% Flawless zero-mistake Coin Vault bonus in Saga" },
  { id: "char_18_emperor_ryu", index: 18, name: "Emperor Ryu", title: "Imperial Jade Dragon", rarity: "legendary", requiredPlayerLevel: 100, coinCost: 2400, chapterName: "Emperor Crown Peak", themeWorld: "Emperor Crown Peak", specialtyName: "Imperial Mint", specialtyCode: "imperial_mint", specialtyValue: 15, specialtyDescription: "+15% Saga Coins & +20s Tier-1 500-Coin Vault grace" },
  { id: "char_19_wave_spirit", index: 19, name: "Wave Spirit", title: "Great Wave Guardian", rarity: "legendary", requiredPlayerLevel: 110, coinCost: 2600, chapterName: "Emperor Crown Peak", themeWorld: "Emperor Crown Peak", specialtyName: "Tidal Reveal", specialtyCode: "starter_row_clear", specialtyValue: 2, specialtyDescription: "Auto-clears 1 row & 1 column on 15x15 Saga stages" },
  { id: "char_20_grandmaster_sumi", index: 20, name: "Grandmaster Sumi", title: "Living Inkstone", rarity: "legendary", requiredPlayerLevel: 120, coinCost: 3000, chapterName: "Emperor Crown Peak", themeWorld: "Emperor Crown Peak", specialtyName: "Living Inkstone", specialtyCode: "grandmaster_trinity", specialtyValue: 20, specialtyDescription: "+20% Saga Coins, 1 Mistake Shield & +30s Tier-1 grace" },
];

export function findInkMaster(id: string): ServerCharacterSpec | undefined {
  return INK_MASTERS_CATALOG.find((c) => c.id === id);
}

export const getCharacterById = findInkMaster;

/**
 * Authoritative 1:1 parity calculator for Offline Saga's Zero-Time-Limit Decaying Golden Coin Vault.
 */
export function computeOfflineVaultReward(
  solveTimeMs: number,
  levelNumber: number,
  mistakes: number,
  cfg: OfflineCoinDecayConfig = DEFAULT_OFFLINE_COIN_DECAY,
  equippedCharId?: string,
): { coins: number; stars: number } {
  const boardSize = levelNumber <= 60 ? 5 : levelNumber <= 450 ? 10 : 15;
  const sizeScale = boardSize <= 5 ? 1.0 : boardSize <= 10 ? 1.6 : 2.5;
  const ch = equippedCharId ? findInkMaster(equippedCharId) : undefined;

  let graceSec = 0;
  let decaySlow = 0;
  let coinBonusPct = 0;
  if (ch?.specialtyCode === "vault_grace_sec") graceSec = ch.specialtyValue;
  else if (ch?.specialtyCode === "decay_slow_pct") decaySlow = ch.specialtyValue / 100;
  else if (ch?.specialtyCode === "coin_bonus_pct") coinBonusPct = ch.specialtyValue / 100;
  else if (ch?.specialtyCode === "imperial_mint") { coinBonusPct = 0.15; graceSec = 20; }
  else if (ch?.specialtyCode === "grandmaster_trinity") { coinBonusPct = 0.20; graceSec = 30; }

  const elapsedSec = Math.max(1.5, solveTimeMs / 1000);
  const t1 = cfg.tier1MaxSec * sizeScale + graceSec;
  const rawOver = Math.max(0, elapsedSec - t1);
  const effSec = elapsedSec <= t1 ? elapsedSec : t1 + rawOver * Math.max(0.5, 1 - decaySlow);
  const t2 = t1 + (cfg.tier2MaxSec - cfg.tier1MaxSec) * sizeScale;
  const t3 = t2 + (cfg.tier3MaxSec - cfg.tier2MaxSec) * sizeScale;
  const t4 = t3 + (cfg.tier4MaxSec - cfg.tier3MaxSec) * sizeScale;

  let baseCoins = cfg.floorCoins;
  let stars = 1;
  if (effSec <= t1) {
    baseCoins = cfg.tier1Coins;
    stars = mistakes <= 1 ? 3 : 2;
  } else if (effSec <= t2) {
    baseCoins = cfg.tier2Coins;
    stars = 2;
  } else if (effSec <= t3) {
    baseCoins = cfg.tier3Coins;
    stars = 2;
  } else if (effSec <= t4) {
    baseCoins = cfg.tier4Coins;
    stars = 1;
  }

  const isBoss = levelNumber % 5 === 0;
  const mult = 1 + coinBonusPct + (isBoss ? 0.25 : 0);
  return {
    coins: Math.max(cfg.floorCoins, Math.round(baseCoins * mult)),
    stars,
  };
}
