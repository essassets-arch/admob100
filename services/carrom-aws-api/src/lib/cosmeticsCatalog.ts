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
 * Canonical Carrom Clash Cosmetic-Only Kit Bag Catalog.
 * MUST stay 1:1 identical with `unity/games/game_021_carrom_clash/Assets/Resources/carrom_cosmetics.json`.
 */
export const COSMETICS_CATALOG: ReadonlyArray<CosmeticItem> = [
  // Strikers (all share identical STRIKER_RADIUS=31_000 & STRIKER_INV_MASS=370_370)
  {
    id: "striker_cobalt_comet",
    category: "striker",
    name: "Classic Ivory Club",
    subtitle: "Tournament acrylic & crimson ring · Equal Weight",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#F5EEDB",
    accentHex: "#C81E3A",
    cosmeticOnly: true,
  },
  {
    id: "striker_kyoto_jade",
    category: "striker",
    name: "Emerald Baize Pro",
    subtitle: "Club emerald acrylic & brass · Equal Weight",
    rarity: "classic",
    requiredLevel: 2,
    coinCost: 350,
    primaryHex: "#0F5132",
    accentHex: "#D97706",
    cosmeticOnly: true,
  },
  {
    id: "striker_crimson_lotus",
    category: "striker",
    name: "Ruby Queen Special",
    subtitle: "Glossy burgundy lacquer & rose gold · Equal Weight",
    rarity: "classic",
    requiredLevel: 3,
    coinCost: 600,
    primaryHex: "#BE123C",
    accentHex: "#F59E0B",
    cosmeticOnly: true,
  },
  {
    id: "striker_hinoki_brass",
    category: "striker",
    name: "Maharaja Teak & Brass",
    subtitle: "Hand-turned Burma teak & brass · Equal Weight",
    rarity: "artisan",
    requiredLevel: 4,
    coinCost: 900,
    primaryHex: "#B45309",
    accentHex: "#FDE68A",
    cosmeticOnly: true,
  },
  {
    id: "striker_kintsugi_sovereign",
    category: "striker",
    name: "Mother-of-Pearl",
    subtitle: "Teakwood & iridescent shell inlay · Equal Weight",
    rarity: "signature",
    requiredLevel: 5,
    coinCost: 1200,
    primaryHex: "#FAF3E0",
    accentHex: "#D97706",
    cosmeticOnly: true,
  },
  {
    id: "striker_obsidian_crown",
    category: "striker",
    name: "Onyx Grandmaster",
    subtitle: "Heavy matte onyx & copper trim · Equal Weight",
    rarity: "signature",
    requiredLevel: 8,
    coinCost: 2500,
    primaryHex: "#1C1917",
    accentHex: "#D97706",
    cosmeticOnly: true,
  },

  // 6 Heritage City Club Boards
  {
    id: "board_hinoki_maple",
    category: "board",
    name: "Mumbai Gymkhana",
    subtitle: "Tournament English birch & dark rosewood frame",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#F2D9AE",
    accentHex: "#4A2511",
    cosmeticOnly: true,
  },
  {
    id: "board_kyoto_bamboo",
    category: "board",
    name: "Jaipur Haveli",
    subtitle: "Warm honey sandalwood & emerald marquetry",
    rarity: "classic",
    requiredLevel: 2,
    coinCost: 600,
    primaryHex: "#E9C98B",
    accentHex: "#0F5132",
    cosmeticOnly: true,
  },
  {
    id: "board_kolkata_parlour",
    category: "board",
    name: "Kolkata Parlour",
    subtitle: "Burma teak frame with antique-brass corner collars",
    rarity: "classic",
    requiredLevel: 3,
    coinCost: 900,
    primaryHex: "#E8B979",
    accentHex: "#7A3619",
    cosmeticOnly: true,
  },
  {
    id: "board_delhi_durbar",
    category: "board",
    name: "Delhi Durbar",
    subtitle: "Carved sheesham wood & gold Mughal corner filigree",
    rarity: "artisan",
    requiredLevel: 5,
    coinCost: 1400,
    primaryHex: "#EFE2C8",
    accentHex: "#9F1D35",
    cosmeticOnly: true,
  },
  {
    id: "board_porcelain_studio",
    category: "board",
    name: "London Club",
    subtitle: "Smoked club mahogany & brushed antique brass plates",
    rarity: "artisan",
    requiredLevel: 6,
    coinCost: 1800,
    primaryHex: "#2A1A14",
    accentHex: "#D97706",
    cosmeticOnly: true,
  },
  {
    id: "board_dubai_majlis",
    category: "board",
    name: "Dubai Majlis",
    subtitle: "Ebonized black-walnut & 24k champagne-gold star",
    rarity: "signature",
    requiredLevel: 8,
    coinCost: 2600,
    primaryHex: "#1E1612",
    accentHex: "#F5C75B",
    cosmeticOnly: true,
  },

  // Coin Sets
  {
    id: "puck_ivory_obsidian",
    category: "puck",
    name: "Boxwood & Ebony",
    subtitle: "Lathe-turned classic wooden Carrom coins",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#F6EEDB",
    accentHex: "#231B16",
    cosmeticOnly: true,
  },
  {
    id: "puck_jade_mahogany",
    category: "puck",
    name: "Rosewood & Ivory",
    subtitle: "Hand-rubbed tournament hardwood set",
    rarity: "artisan",
    requiredLevel: 4,
    coinCost: 950,
    primaryHex: "#D9B98A",
    accentHex: "#5C2415",
    cosmeticOnly: true,
  },

  // Flick Powder Trails
  {
    id: "trail_cobalt_spark",
    category: "trail",
    name: "Boric Powder Puff",
    subtitle: "Crisp white chalk dust trail on flick",
    rarity: "starter",
    requiredLevel: 1,
    coinCost: 0,
    primaryHex: "#FAF6F0",
    accentHex: "#D6C7B2",
    cosmeticOnly: true,
  },
  {
    id: "trail_kintsugi_ribbon",
    category: "trail",
    name: "Brass Dust Trail",
    subtitle: "Warm golden club-lamp shimmer trail",
    rarity: "signature",
    requiredLevel: 5,
    coinCost: 1100,
    primaryHex: "#D97706",
    accentHex: "#FDE68A",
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
