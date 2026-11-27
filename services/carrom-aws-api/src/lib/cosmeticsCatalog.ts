export type CosmeticCategory = "striker" | "board" | "puck" | "trail";

export interface CosmeticItem {
  id: string;
  category: CosmeticCategory;
  name: string;
  subtitle: string;
  rarity: "starter" | "classic" | "artisan" | "signature";
  requiredLevel: number;
  coinCost: number;
  primaryHex: string;
  accentHex: string;
  cosmeticOnly: true; // Zero pay-to-win invariant enforced across server + Unity client
}

/**
 * Canonical Carrom Clash Cosmetic-Only Armory Catalog.
 * MUST stay 1:1 identical with `unity/games/game_021_carrom_clash/Assets/Resources/carrom_cosmetics.json`.
 */
export const COSMETICS_CATALOG: ReadonlyArray<CosmeticItem> = [
  // Strikers (all share identical STRIKER_RADIUS=31_000 & STRIKER_INV_MASS=370_370)
  {
    id: "striker_cobalt_comet",
    category: "striker",
    name: "Cobalt Comet",
    subtitle: "Royal enamel lacquer · Equal Physics",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#2563EB",
    accentHex: "#FCD34D",
    cosmeticOnly: true,
  },
  {
    id: "striker_kyoto_jade",
    category: "striker",
    name: "Kyoto Jade",
    subtitle: "Glazed emerald stone · Equal Physics",
    rarity: "classic",
    requiredLevel: 2,
    coinCost: 350,
    primaryHex: "#059669",
    accentHex: "#A7F3D0",
    cosmeticOnly: true,
  },
  {
    id: "striker_crimson_lotus",
    category: "striker",
    name: "Crimson Lotus",
    subtitle: "Lacquered vermilion crest · Equal Physics",
    rarity: "classic",
    requiredLevel: 3,
    coinCost: 600,
    primaryHex: "#E11D48",
    accentHex: "#FEF08A",
    cosmeticOnly: true,
  },
  {
    id: "striker_hinoki_brass",
    category: "striker",
    name: "Hinoki Brass",
    subtitle: "Turned cedar & inlay · Equal Physics",
    rarity: "artisan",
    requiredLevel: 4,
    coinCost: 900,
    primaryHex: "#D97706",
    accentHex: "#FEF3C7",
    cosmeticOnly: true,
  },
  {
    id: "striker_kintsugi_sovereign",
    category: "striker",
    name: "Kintsugi Sovereign",
    subtitle: "Porcelain & 24k gold vein · Equal Physics",
    rarity: "signature",
    requiredLevel: 5,
    coinCost: 1200,
    primaryHex: "#FFFDF7",
    accentHex: "#F59E0B",
    cosmeticOnly: true,
  },
  {
    id: "striker_obsidian_crown",
    category: "striker",
    name: "Obsidian Crown",
    subtitle: "Matte onyx & gold rim · Equal Physics",
    rarity: "signature",
    requiredLevel: 8,
    coinCost: 2500,
    primaryHex: "#0F172A",
    accentHex: "#F59E0B",
    cosmeticOnly: true,
  },

  // Boards
  {
    id: "board_hinoki_maple",
    category: "board",
    name: "Hinoki Maple Pavilion",
    subtitle: "Classic powdered maple & walnut rail",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#F2D9AE",
    accentHex: "#3B2319",
    cosmeticOnly: true,
  },
  {
    id: "board_porcelain_studio",
    category: "board",
    name: "Porcelain Alabaster",
    subtitle: "Minimal architectural studio surface",
    rarity: "artisan",
    requiredLevel: 3,
    coinCost: 800,
    primaryHex: "#F1F5F9",
    accentHex: "#1E3A8A",
    cosmeticOnly: true,
  },
  {
    id: "board_kyoto_bamboo",
    category: "board",
    name: "Kyoto Bamboo Terrace",
    subtitle: "Warm bamboo grain & emerald trim",
    rarity: "signature",
    requiredLevel: 6,
    coinCost: 1600,
    primaryHex: "#EFE5C8",
    accentHex: "#065F46",
    cosmeticOnly: true,
  },

  // Puck Sets
  {
    id: "puck_ivory_obsidian",
    category: "puck",
    name: "Ivory & Obsidian",
    subtitle: "Tournament contrast ceramic set",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#FFFDF7",
    accentHex: "#1E293B",
    cosmeticOnly: true,
  },
  {
    id: "puck_jade_mahogany",
    category: "puck",
    name: "Jade & Mahogany",
    subtitle: "Carved studio stone pucks",
    rarity: "artisan",
    requiredLevel: 4,
    coinCost: 950,
    primaryHex: "#D1FAE5",
    accentHex: "#7C2D12",
    cosmeticOnly: true,
  },

  // Pocket Trails
  {
    id: "trail_cobalt_spark",
    category: "trail",
    name: "Cobalt Spark",
    subtitle: "Crisp blue impact shimmer",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#3B82F6",
    accentHex: "#93C5FD",
    cosmeticOnly: true,
  },
  {
    id: "trail_kintsugi_ribbon",
    category: "trail",
    name: "Kintsugi Gold Ribbon",
    subtitle: "Luminous gold dust trajectory",
    rarity: "signature",
    requiredLevel: 5,
    coinCost: 1100,
    primaryHex: "#F59E0B",
    accentHex: "#FEF08A",
    cosmeticOnly: true,
  },
];

export const DEFAULT_OWNED_COSMETICS = [
  "striker_cobalt_comet",
  "board_hinoki_maple",
  "puck_ivory_obsidian",
  "trail_cobalt_spark",
] as const;

export function getCosmeticById(id: string): CosmeticItem | undefined {
  return COSMETICS_CATALOG.find((c) => c.id === id);
}
