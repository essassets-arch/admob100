import type { EditorialPalette } from "@emperor/ui-kit";
import type { ThemeId } from "./engine/types";

export type { ThemeId };

export interface KyotoPalette {
  id: ThemeId;
  name: string;
  shortName: string;
  description: string;
  statusBarStyle: "dark" | "light";
  canvas: string;
  canvasGrain: string;
  watermarkColor: string;
  surface: string;
  surfaceElevated: string;
  surfaceMuted: string;
  quadrantTint: string;
  ink: string;
  inkMuted: string;
  border: string;
  borderStrong: string;
  cardShadow: string;
  fillCell: string;
  fillCellHighlight: string;
  fillCellDeep: string;
  onPrimary: string;
  crossMark: string;
  onCross: string;
  sealBg: string;
  sealText: string;
  accentGold: string;
  secondaryBtnBg: string;
  secondaryBtnBorder: string;
  secondaryBtnText: string;
  success: string;
  successBg: string;
  warning: string;
  warningBg: string;
  clueDone: string;
  clueDoneBg: string;
  adBg: string;
}

export const KYOTO_THEMES: Record<ThemeId, KyotoPalette> = {
  washi: {
    id: "washi",
    name: "Kyoto Alabaster",
    shortName: "Alabaster",
    description: "Crisp gallery white canvas & Prussian cobalt ink",
    statusBarStyle: "dark",
    canvas: "#F5F5F2",
    canvasGrain: "rgba(15, 23, 42, 0.03)",
    watermarkColor: "rgba(15, 23, 42, 0.04)",
    surface: "#FFFFFF",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#F1F5F9",
    quadrantTint: "#F8FAFC",
    ink: "#0F172A",
    inkMuted: "#64748B",
    border: "#E2E8F0",
    borderStrong: "#1E293B",
    cardShadow: "#0F172A",
    fillCell: "#1D4ED8",
    fillCellHighlight: "#3B82F6",
    fillCellDeep: "#1E40AF",
    onPrimary: "#FFFFFF",
    crossMark: "#DC2626",
    onCross: "#FFFFFF",
    sealBg: "#DC2626",
    sealText: "#FFFFFF",
    accentGold: "#B45309",
    secondaryBtnBg: "#0F172A",
    secondaryBtnBorder: "#0F172A",
    secondaryBtnText: "#FFFFFF",
    success: "#059669",
    successBg: "#ECFDF5",
    warning: "#B45309",
    warningBg: "#FEF3C7",
    clueDone: "#94A3B8",
    clueDoneBg: "rgba(5, 150, 105, 0.08)",
    adBg: "#FFFFFF"
  },
  cedar: {
    id: "cedar",
    name: "Warm Cedar Paper",
    shortName: "Cedar",
    description: "Handmade Nikoli paper & burnt umber woodblock",
    statusBarStyle: "dark",
    canvas: "#F3EAE0",
    canvasGrain: "rgba(92, 58, 28, 0.07)",
    watermarkColor: "rgba(116, 68, 30, 0.07)",
    surface: "#FFFBF5",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#EFE3D3",
    quadrantTint: "#F7EFE3",
    ink: "#26180D",
    inkMuted: "#6D533D",
    border: "#DFCEB8",
    borderStrong: "#3F2815",
    cardShadow: "#2E1A0B",
    fillCell: "#9A3412",
    fillCellHighlight: "#C2410C",
    fillCellDeep: "#7C2D12",
    onPrimary: "#FFFFFF",
    crossMark: "#B91C1C",
    onCross: "#FFFFFF",
    sealBg: "#B91C1C",
    sealText: "#FFFFFF",
    accentGold: "#B45309",
    secondaryBtnBg: "#342012",
    secondaryBtnBorder: "#26180D",
    secondaryBtnText: "#FFFBF5",
    success: "#15803D",
    successBg: "#DCFCE7",
    warning: "#9A3412",
    warningBg: "#FEF3C7",
    clueDone: "#A18971",
    clueDoneBg: "rgba(21, 128, 61, 0.09)",
    adBg: "#FAF4EC"
  },
  matcha: {
    id: "matcha",
    name: "Arashiyama Matcha",
    shortName: "Matcha",
    description: "Botanical cream parchment & deep forest green ink",
    statusBarStyle: "dark",
    canvas: "#F2F6F2",
    canvasGrain: "rgba(22, 101, 52, 0.05)",
    watermarkColor: "rgba(22, 101, 52, 0.05)",
    surface: "#FFFFFF",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#E6EFE7",
    quadrantTint: "#F4F9F5",
    ink: "#0F2417",
    inkMuted: "#4B6B56",
    border: "#D3E3D6",
    borderStrong: "#14532D",
    cardShadow: "#0F2417",
    fillCell: "#047857",
    fillCellHighlight: "#10B981",
    fillCellDeep: "#065F46",
    onPrimary: "#FFFFFF",
    crossMark: "#BE123C",
    onCross: "#FFFFFF",
    sealBg: "#047857",
    sealText: "#FFFFFF",
    accentGold: "#B45309",
    secondaryBtnBg: "#14532D",
    secondaryBtnBorder: "#14532D",
    secondaryBtnText: "#FFFFFF",
    success: "#047857",
    successBg: "#D1FAE5",
    warning: "#B45309",
    warningBg: "#FEF3C7",
    clueDone: "#86A390",
    clueDoneBg: "rgba(4, 120, 87, 0.09)",
    adBg: "#FFFFFF"
  },
  obsidian: {
    id: "obsidian",
    name: "Sumi Night OLED",
    shortName: "Sumi",
    description: "Kyoto black lacquer, moonlit sky ink & gold trim",
    statusBarStyle: "light",
    canvas: "#0B0F17",
    canvasGrain: "rgba(148, 163, 184, 0.05)",
    watermarkColor: "rgba(212, 163, 89, 0.06)",
    surface: "#141B27",
    surfaceElevated: "#1A2333",
    surfaceMuted: "#1E293B",
    quadrantTint: "#182132",
    ink: "#F8FAFC",
    inkMuted: "#94A3B8",
    border: "#263348",
    borderStrong: "#64748B",
    cardShadow: "#000000",
    fillCell: "#38BDF8",
    fillCellHighlight: "#7DD3FC",
    fillCellDeep: "#0284C7",
    onPrimary: "#061524",
    crossMark: "#FB7185",
    onCross: "#1C060B",
    sealBg: "#E11D48",
    sealText: "#FFF5F7",
    accentGold: "#F59E0B",
    secondaryBtnBg: "#243146",
    secondaryBtnBorder: "#475569",
    secondaryBtnText: "#F8FAFC",
    success: "#4ADE80",
    successBg: "rgba(34, 197, 94, 0.16)",
    warning: "#FBBF24",
    warningBg: "rgba(245, 158, 11, 0.18)",
    clueDone: "#64748B",
    clueDoneBg: "rgba(74, 222, 128, 0.10)",
    adBg: "#111722"
  },
  sakura: {
    id: "sakura",
    name: "Imperial Sakura",
    shortName: "Sakura",
    description: "Porcelain rose mist & vermilion imperial ink",
    statusBarStyle: "dark",
    canvas: "#FDF6F8",
    canvasGrain: "rgba(190, 24, 93, 0.04)",
    watermarkColor: "rgba(190, 24, 93, 0.05)",
    surface: "#FFFFFF",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#FCE7F3",
    quadrantTint: "#FFF5F8",
    ink: "#1F1017",
    inkMuted: "#7A5263",
    border: "#F5D0E0",
    borderStrong: "#831843",
    cardShadow: "#4C0519",
    fillCell: "#BE185D",
    fillCellHighlight: "#EC4899",
    fillCellDeep: "#9D174D",
    onPrimary: "#FFFFFF",
    crossMark: "#1D4ED8",
    onCross: "#FFFFFF",
    sealBg: "#BE185D",
    sealText: "#FFFFFF",
    accentGold: "#B45309",
    secondaryBtnBg: "#831843",
    secondaryBtnBorder: "#831843",
    secondaryBtnText: "#FFFFFF",
    success: "#059669",
    successBg: "#ECFDF5",
    warning: "#B45309",
    warningBg: "#FEF3C7",
    clueDone: "#B68FA0",
    clueDoneBg: "rgba(5, 150, 105, 0.08)",
    adBg: "#FFFFFF"
  }
};

export function toEditorialPalette(p: KyotoPalette): EditorialPalette {
  const isDark = p.statusBarStyle === "light";
  return {
    canvas: p.canvas,
    surface: p.surface,
    surfaceSoft: p.surfaceMuted,
    ink: p.ink,
    inkSecondary: isDark ? "#CBD5E1" : "#334155",
    inkMuted: p.inkMuted,
    accent: p.fillCell,
    accentSoft: isDark ? "rgba(56, 189, 248, 0.16)" : `${p.fillCell}14`,
    accentOn: p.onPrimary,
    success: p.success,
    successSoft: p.successBg,
    gold: p.accentGold,
    goldSoft: p.warningBg,
    danger: p.crossMark,
    dangerSoft: isDark ? "rgba(251, 113, 133, 0.16)" : "#FEF2F2",
    hairline: p.border
  };
}

export const TYPOGRAPHY = {
  display: "Fraunces_700Bold",
  displaySemi: "Fraunces_600SemiBold",
  sans: "Inter_400Regular",
  sansMedium: "Inter_500Medium",
  sansSemi: "Inter_600SemiBold",
  sansBold: "Inter_700Bold",
  mono: "JetBrainsMono_600SemiBold",
  monoBold: "JetBrainsMono_700Bold"
} as const;
