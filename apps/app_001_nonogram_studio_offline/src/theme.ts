export type ThemeId = "washi" | "obsidian" | "cedar";

export interface KyotoPalette {
  id: ThemeId;
  name: string;
  description: string;
  statusBarStyle: "dark" | "light";
  canvas: string;
  surface: string;
  surfaceMuted: string;
  ink: string;
  inkMuted: string;
  border: string;
  borderStrong: string;
  fillCell: string;
  fillCellHighlight: string;
  crossMark: string;
  success: string;
  successBg: string;
  warning: string;
  warningBg: string;
  clueDone: string;
  adBg: string;
}

export const KYOTO_THEMES: Record<ThemeId, KyotoPalette> = {
  washi: {
    id: "washi",
    name: "Kyoto Washi",
    description: "Unbleached paper & Prussian Sumi ink",
    statusBarStyle: "dark",
    canvas: "#F7F3EA",
    surface: "#FFFDF9",
    surfaceMuted: "#EFE9DC",
    ink: "#161614",
    inkMuted: "#6B6559",
    border: "#D8D0C0",
    borderStrong: "#161614",
    fillCell: "#1D4E89",
    fillCellHighlight: "#2B6BB8",
    crossMark: "#D9482B",
    success: "#15803D",
    successBg: "#DCFCE7",
    warning: "#B45309",
    warningBg: "#FEF3C7",
    clueDone: "#ABA394",
    adBg: "#EFE9DC"
  },
  obsidian: {
    id: "obsidian",
    name: "Sumi Night (OLED)",
    description: "Deep ink obsidian for bedtime sessions",
    statusBarStyle: "light",
    canvas: "#0E1015",
    surface: "#171B24",
    surfaceMuted: "#212734",
    ink: "#F4F1EA",
    inkMuted: "#9BA3B4",
    border: "#2E3648",
    borderStrong: "#94A3B8",
    fillCell: "#38BDF8",
    fillCellHighlight: "#7DD3FC",
    crossMark: "#FB7185",
    success: "#4ADE80",
    successBg: "#14532D",
    warning: "#FBBF24",
    warningBg: "#451A03",
    clueDone: "#525D73",
    adBg: "#131720"
  },
  cedar: {
    id: "cedar",
    name: "Warm Cedar Sepia",
    description: "Low-glare vintage Nikoli book paper",
    statusBarStyle: "dark",
    canvas: "#EFE5D4",
    surface: "#F9F3E7",
    surfaceMuted: "#E3D4BC",
    ink: "#2C1E12",
    inkMuted: "#77604A",
    border: "#CCB89A",
    borderStrong: "#3A2616",
    fillCell: "#7C2D12",
    fillCellHighlight: "#9A3412",
    crossMark: "#B91C1C",
    success: "#166534",
    successBg: "#DCFCE7",
    warning: "#B45309",
    warningBg: "#FEF3C7",
    clueDone: "#A9947A",
    adBg: "#E3D4BC"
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
