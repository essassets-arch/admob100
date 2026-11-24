import { AVATAR_FRAMES, type CosmeticItem } from "@emperor/core-retention";

export const TELEPROMPTER_THEME_COSMETICS: readonly CosmeticItem[] = [
  {
    id: "studio",
    kind: "theme",
    name: "Daylight Studio",
    subtitle: "Crisp white editorial workspace",
    costCoins: 0,
    previewColors: ["#F5F5F2", "#FFFFFF", "#111318"]
  },
  {
    id: "editorial_sand",
    kind: "theme",
    name: "Editorial Sand",
    subtitle: "Warm newsroom parchment",
    costCoins: 180,
    previewColors: ["#F6F1E7", "#FFFDF9", "#B45309"],
    trialAllowed: true
  },
  {
    id: "cinema",
    kind: "theme",
    name: "Cinema Dark",
    subtitle: "Matte studio charcoal",
    costCoins: 240,
    previewColors: ["#000000", "#141519", "#F59E0B"],
    trialAllowed: true
  },
  {
    id: "amber",
    kind: "theme",
    name: "Rig Amber",
    subtitle: "High-contrast glass script gold",
    costCoins: 320,
    previewColors: ["#050506", "#121215", "#FACC15"],
    trialAllowed: true
  },
  {
    id: "broadcast_mint",
    kind: "theme",
    name: "Broadcast Mint",
    subtitle: "Clean emerald newsroom white",
    costCoins: 420,
    previewColors: ["#F2F7F5", "#FFFFFF", "#047857"],
    trialAllowed: true
  }
];

export const TELEPROMPTER_HUD_COSMETICS: readonly CosmeticItem[] = [
  {
    id: "standard_hud",
    kind: "hud",
    name: "Lens Classic Bar",
    subtitle: "Subtle amber eye-line marker",
    costCoins: 0,
    previewColors: ["#06070A", "#D97706", "#FFFFFF"]
  },
  {
    id: "broadcast_chevrons",
    kind: "hud",
    name: "Broadcast Chevrons",
    subtitle: "Dual studio focus arrows (▶ ◀)",
    costCoins: 180,
    previewColors: ["#06070A", "#38BDF8", "#FFFFFF"],
    trialAllowed: true
  },
  {
    id: "gold_director",
    kind: "hud",
    name: "Director Gold Rail",
    subtitle: "High-visibility golden focus band",
    costCoins: 300,
    previewColors: ["#06070A", "#FACC15", "#FEF08A"],
    trialAllowed: true
  }
];

export const TELEPROMPTER_FRAME_COSMETICS: readonly CosmeticItem[] = AVATAR_FRAMES.map((f) => ({
  id: f.id,
  kind: "frame" as const,
  name: f.name,
  subtitle: `${f.badgeText} Creator League ring`,
  costCoins: f.costCoins,
  previewColors: [f.borderColor, "#FFFFFF", "#111318"],
  trialAllowed: f.costCoins > 0
}));
