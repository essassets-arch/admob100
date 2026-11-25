export interface CharacterMeta {
  readonly id: string;
  readonly index: number;
  readonly name: string;
  readonly title: string;
  readonly rarity: "common" | "rare" | "epic" | "legendary";
  readonly coinCost: number;
  readonly inkColorHex: string;
  readonly accentHex: string;
  readonly victoryLine: string;
}

export const INK_MASTERS: readonly CharacterMeta[] = [
  { id: "char_01_kitsune_hiro", index: 1, name: "Kitsune Hiro", title: "Paper-Fold Fox", rarity: "common", coinCost: 0, inkColorHex: "#2563EB", accentHex: "#F97316", victoryLine: "Folded to perfection!" },
  { id: "char_02_mochi_tanuki", index: 2, name: "Mochi Tanuki", title: "Matcha Tea Spirit", rarity: "common", coinCost: 180, inkColorHex: "#059669", accentHex: "#10B981", victoryLine: "Warm tea, clean grid!" },
  { id: "char_03_sora_crane", index: 3, name: "Sora Crane", title: "Origami Sky Wing", rarity: "common", coinCost: 220, inkColorHex: "#0284C7", accentHex: "#38BDF8", victoryLine: "Swift as paper wings!" },
  { id: "char_04_bento_shiba", index: 4, name: "Bento Shiba", title: "Kyoto Artisan Pup", rarity: "common", coinCost: 260, inkColorHex: "#B45309", accentHex: "#F59E0B", victoryLine: "Zero guesses, all craft!" },
  { id: "char_05_pebble_kappa", index: 5, name: "Pebble Kappa", title: "River Jade Sprite", rarity: "common", coinCost: 300, inkColorHex: "#0D9488", accentHex: "#14B8A6", victoryLine: "Smooth like river stone!" },
  { id: "char_06_nori_cat", index: 6, name: "Nori Cat", title: "Lucky Studio Neko", rarity: "common", coinCost: 340, inkColorHex: "#334155", accentHex: "#F59E0B", victoryLine: "Pure logic, pure luck!" },
  { id: "char_07_koi_ren", index: 7, name: "Koi Ren", title: "Golden Pond Spirit", rarity: "rare", coinCost: 480, inkColorHex: "#D97706", accentHex: "#FB923C", victoryLine: "Upstream every duel!" },
  { id: "char_08_sakura_yuki", index: 8, name: "Sakura Yuki", title: "Blossom Porcelain", rarity: "rare", coinCost: 520, inkColorHex: "#BE185D", accentHex: "#F472B6", victoryLine: "Every stroke in bloom." },
  { id: "char_09_daruma_ken", index: 9, name: "Daruma Ken", title: "Lacquer Champion", rarity: "rare", coinCost: 560, inkColorHex: "#DC2626", accentHex: "#F43F5E", victoryLine: "Fall seven, win eight!" },
  { id: "char_10_panda_bao", index: 10, name: "Bamboo Bao", title: "Zen Brush Monk", rarity: "rare", coinCost: 600, inkColorHex: "#15803D", accentHex: "#22C55E", victoryLine: "Calm mind beats haste." },
  { id: "char_11_lantern_owl", index: 11, name: "Lantern Hoot", title: "Twilight Scholar", rarity: "rare", coinCost: 640, inkColorHex: "#4338CA", accentHex: "#FBBF24", victoryLine: "I saw every clue early." },
  { id: "char_12_frog_kero", index: 12, name: "Origami Kero", title: "Ceramic Ninja Frog", rarity: "rare", coinCost: 680, inkColorHex: "#047857", accentHex: "#34D399", victoryLine: "Leaped past your clues!" },
  { id: "char_13_tengu_raijin", index: 13, name: "Tengu Raijin", title: "Thunder Brush", rarity: "epic", coinCost: 950, inkColorHex: "#0891B2", accentHex: "#22D3EE", victoryLine: "Struck before the buzzer!" },
  { id: "char_14_kintsugi_fox", index: 14, name: "Kintsugi Fox", title: "24K Porcelain Spirit", rarity: "epic", coinCost: 1100, inkColorHex: "#B45309", accentHex: "#FCD34D", victoryLine: "Perfected in pure gold." },
  { id: "char_15_shogun_beetle", index: 15, name: "Shogun Kabuto", title: "Brass Origami Knight", rarity: "epic", coinCost: 1200, inkColorHex: "#1D4ED8", accentHex: "#F59E0B", victoryLine: "Unbreakable formation!" },
  { id: "char_16_moon_usagi", index: 16, name: "Moon Usagi", title: "Celestial Jade Rabbit", rarity: "epic", coinCost: 1300, inkColorHex: "#6D28D9", accentHex: "#A78BFA", victoryLine: "Written in the stars." },
  { id: "char_17_obsidian_kuro", index: 17, name: "Obsidian Kuro", title: "Sapphire Dragon-Koi", rarity: "epic", coinCost: 1450, inkColorHex: "#1E3A8A", accentHex: "#38BDF8", victoryLine: "Depth conquers speed." },
  { id: "char_18_emperor_ryu", index: 18, name: "Emperor Ryu", title: "Imperial Jade Dragon", rarity: "legendary", coinCost: 2400, inkColorHex: "#047857", accentHex: "#F59E0B", victoryLine: "Bow to the Grand Grid!" },
  { id: "char_19_wave_spirit", index: 19, name: "Wave Spirit", title: "Great Wave Guardian", rarity: "legendary", coinCost: 2600, inkColorHex: "#1E40AF", accentHex: "#60A5FA", victoryLine: "Swept cleanly off the board!" },
  { id: "char_20_grandmaster_sumi", index: 20, name: "Grandmaster Sumi", title: "Living Inkstone", rarity: "legendary", coinCost: 3000, inkColorHex: "#0F172A", accentHex: "#FCD34D", victoryLine: "Master of every square." },
];

export const INK_MASTER_MAP = new Map<string, CharacterMeta>(INK_MASTERS.map((c) => [c.id, c]));

export interface TileSkinMeta {
  readonly id: string;
  readonly displayName: string;
  readonly coinCost: number;
}

export const TILE_SKINS: readonly TileSkinMeta[] = [
  { id: "tile_cobalt_ceramic", displayName: "Royal Cobalt Glaze", coinCost: 0 },
  { id: "tile_kyoto_jade", displayName: "Kyoto Emerald Jade", coinCost: 320 },
  { id: "tile_gold_kintsugi", displayName: "24K Gold Kintsugi", coinCost: 540 },
  { id: "tile_hinoki_wood", displayName: "Hinoki Cedar Wood", coinCost: 420 },
];

/**
 * Generates an 8-entry reel sequence ending on the true target character so the both-way
 * counter-scrolling VS matchmaking reel animates cleanly across diverse Ink Masters before locking!
 */
export function buildDuelReelSequence(targetCharacterId: string, seedText: string): string[] {
  let h = 2166136261;
  for (let i = 0; i < seedText.length; i++) {
    h ^= seedText.charCodeAt(i);
    h = Math.imul(h, 16777619);
  }
  const pool = INK_MASTERS.map((c) => c.id).filter((id) => id !== targetCharacterId);
  const seq: string[] = [];
  for (let i = 0; i < 7; i++) {
    h = (Math.imul(h, 1664525) + 1013904223) >>> 0;
    const pick = pool[h % pool.length];
    seq.push(pick);
  }
  seq.push(INK_MASTER_MAP.has(targetCharacterId) ? targetCharacterId : "char_01_kitsune_hiro");
  return seq;
}

export function pickChestBonusCharacter(ownedIds: Set<string>, chestRarity: "bronze" | "silver" | "gold" | "emperor"): CharacterMeta | null {
  const allowedRarities =
    chestRarity === "emperor"
      ? new Set(["legendary", "epic", "rare"])
      : chestRarity === "gold"
        ? new Set(["epic", "rare", "common"])
        : chestRarity === "silver"
          ? new Set(["rare", "common"])
          : new Set(["common"]);
  const unowned = INK_MASTERS.filter((c) => !ownedIds.has(c.id) && allowedRarities.has(c.rarity));
  if (unowned.length === 0) return null;
  const rng = new Uint32Array(1);
  crypto.getRandomValues(rng);
  return unowned[rng[0] % unowned.length];
}
