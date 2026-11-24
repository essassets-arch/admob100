export type ThemeId = "washi" | "obsidian" | "cedar";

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
    name: "Kyoto Washi",
    shortName: "Washi",
    description: "Handmade unbleached paper & Prussian Sumi ink",
    statusBarStyle: "dark",
    canvas: "#F4EDE0",
    canvasGrain: "rgba(116, 94, 62, 0.10)",
    watermarkColor: "rgba(128, 102, 68, 0.08)",
    surface: "#FFFDF8",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#EAE1CF",
    quadrantTint: "#F3ECDD",
    ink: "#151412",
    inkMuted: "#554E43",
    border: "#D4C9B4",
    borderStrong: "#2B2620",
    cardShadow: "#2A2218",
    fillCell: "#1B4B82",
    fillCellHighlight: "#316EB3",
    fillCellDeep: "#103159",
    onPrimary: "#FFFFFF",
    crossMark: "#C93B28",
    onCross: "#FFFFFF",
    sealBg: "#C93B28",
    sealText: "#FFF8F2",
    accentGold: "#B07D32",
    secondaryBtnBg: "#1F1D19",
    secondaryBtnBorder: "#151412",
    secondaryBtnText: "#FFFDF8",
    success: "#166534",
    successBg: "#DCFCE7",
    warning: "#9A3412",
    warningBg: "#FEF3C7",
    clueDone: "#9E9484",
    clueDoneBg: "rgba(22, 101, 52, 0.08)",
    adBg: "#EBE2D1"
  },
  obsidian: {
    id: "obsidian",
    name: "Sumi Night",
    shortName: "Sumi",
    description: "Kyoto black lacquer, moonlit cyan & gold trim",
    statusBarStyle: "light",
    canvas: "#0B0E14",
    canvasGrain: "rgba(148, 163, 184, 0.07)",
    watermarkColor: "rgba(212, 163, 89, 0.07)",
    surface: "#141A24",
    surfaceElevated: "#1A2230",
    surfaceMuted: "#202A3B",
    quadrantTint: "#192130",
    ink: "#F6F3EC",
    inkMuted: "#B7C2D6",
    border: "#2E3A4F",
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
    accentGold: "#E2B25E",
    secondaryBtnBg: "#222C3E",
    secondaryBtnBorder: "#4B5D7A",
    secondaryBtnText: "#F6F3EC",
    success: "#4ADE80",
    successBg: "rgba(34, 197, 94, 0.16)",
    warning: "#FBBF24",
    warningBg: "rgba(245, 158, 11, 0.18)",
    clueDone: "#60708A",
    clueDoneBg: "rgba(74, 222, 128, 0.10)",
    adBg: "#111620"
  },
  cedar: {
    id: "cedar",
    name: "Warm Cedar",
    shortName: "Cedar",
    description: "Vintage Nikoli woodblock print & umber ink",
    statusBarStyle: "dark",
    canvas: "#EBDEC8",
    canvasGrain: "rgba(92, 58, 28, 0.11)",
    watermarkColor: "rgba(116, 68, 30, 0.09)",
    surface: "#FAF3E6",
    surfaceElevated: "#FFF9EE",
    surfaceMuted: "#DFCEB2",
    quadrantTint: "#EFE2CB",
    ink: "#26180D",
    inkMuted: "#604833",
    border: "#C7B190",
    borderStrong: "#3F2815",
    cardShadow: "#2E1A0B",
    fillCell: "#8A2C12",
    fillCellHighlight: "#B24020",
    fillCellDeep: "#5B1B0A",
    onPrimary: "#FFF9F2",
    crossMark: "#B91C1C",
    onCross: "#FFFFFF",
    sealBg: "#B91C1C",
    sealText: "#FFF7F0",
    accentGold: "#9E6B24",
    secondaryBtnBg: "#342012",
    secondaryBtnBorder: "#26180D",
    secondaryBtnText: "#FAF3E6",
    success: "#166534",
    successBg: "#DCFCE7",
    warning: "#9A3412",
    warningBg: "#FEF3C7",
    clueDone: "#9B846B",
    clueDoneBg: "rgba(22, 101, 52, 0.09)",
    adBg: "#E2D2B8"
  }
};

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
