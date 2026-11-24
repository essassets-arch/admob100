import type { MonitorThemeId } from "./engine/types";

export interface MonitorPalette {
  id: MonitorThemeId;
  name: string;
  shortName: string;
  description: string;
  statusBarStyle: "dark" | "light";
  canvas: string;
  canvasGrain: string;
  bracketColor: string;
  surface: string;
  surfaceElevated: string;
  surfaceMuted: string;
  prompterBg: string;
  prompterText: string;
  prompterHeading: string;
  ink: string;
  inkMuted: string;
  border: string;
  borderStrong: string;
  cardShadow: string;
  tungsten: string;
  tungstenDeep: string;
  onTungsten: string;
  tallyRed: string;
  tallyGlow: string;
  onTally: string;
  secondaryBtnBg: string;
  secondaryBtnBorder: string;
  secondaryBtnText: string;
  cueBg: string;
  cueText: string;
  cueBorder: string;
  success: string;
  successBg: string;
  adBg: string;
}

export const MONITOR_THEMES: Record<MonitorThemeId, MonitorPalette> = {
  cinema: {
    id: "cinema",
    name: "Cinema Black",
    shortName: "Cinema",
    description: "Zero-glare OLED director monitor & tungsten HUD",
    statusBarStyle: "light",
    canvas: "#090B0F",
    canvasGrain: "rgba(148, 163, 184, 0.06)",
    bracketColor: "rgba(245, 158, 11, 0.22)",
    surface: "#12161F",
    surfaceElevated: "#1A202D",
    surfaceMuted: "#21293A",
    prompterBg: "#050608",
    prompterText: "#F8FAFC",
    prompterHeading: "#FBBF24",
    ink: "#F8FAFC",
    inkMuted: "#B4C0D4",
    border: "#2B3447",
    borderStrong: "#5B6B86",
    cardShadow: "#000000",
    tungsten: "#F59E0B",
    tungstenDeep: "#B45309",
    onTungsten: "#0B0802",
    tallyRed: "#EF4444",
    tallyGlow: "rgba(239, 68, 68, 0.22)",
    onTally: "#FFFFFF",
    secondaryBtnBg: "#212A3B",
    secondaryBtnBorder: "#4A5A75",
    secondaryBtnText: "#F8FAFC",
    cueBg: "rgba(245, 158, 11, 0.16)",
    cueText: "#FDE68A",
    cueBorder: "rgba(245, 158, 11, 0.52)",
    success: "#4ADE80",
    successBg: "rgba(34, 197, 94, 0.16)",
    adBg: "#0F131B"
  },
  slate: {
    id: "slate",
    name: "Broadcast Slate",
    shortName: "Slate",
    description: "Brushed studio aluminum for bright script writing",
    statusBarStyle: "dark",
    canvas: "#E9EDF2",
    canvasGrain: "rgba(30, 41, 59, 0.065)",
    bracketColor: "rgba(15, 23, 42, 0.15)",
    surface: "#FFFFFF",
    surfaceElevated: "#F8FAFC",
    surfaceMuted: "#DCE3EC",
    prompterBg: "#090B0F",
    prompterText: "#FFFFFF",
    prompterHeading: "#FBBF24",
    ink: "#0F172A",
    inkMuted: "#475569",
    border: "#CBD5E1",
    borderStrong: "#334155",
    cardShadow: "#1E293B",
    tungsten: "#B45309",
    tungstenDeep: "#78350F",
    onTungsten: "#FFFFFF",
    tallyRed: "#DC2626",
    tallyGlow: "rgba(220, 38, 38, 0.14)",
    onTally: "#FFFFFF",
    secondaryBtnBg: "#1E293B",
    secondaryBtnBorder: "#0F172A",
    secondaryBtnText: "#F8FAFC",
    cueBg: "#FEF3C7",
    cueText: "#92400E",
    cueBorder: "#D97706",
    success: "#15803D",
    successBg: "#DCFCE7",
    adBg: "#DFE5EE"
  },
  amber: {
    id: "amber",
    name: "Rig Amber",
    shortName: "Rig Amber",
    description: "Ultra-high-contrast amber text for beam-splitter glass",
    statusBarStyle: "light",
    canvas: "#050506",
    canvasGrain: "rgba(250, 204, 21, 0.055)",
    bracketColor: "rgba(250, 204, 21, 0.25)",
    surface: "#101013",
    surfaceElevated: "#18181D",
    surfaceMuted: "#222128",
    prompterBg: "#000000",
    prompterText: "#FEF08A",
    prompterHeading: "#FACC15",
    ink: "#FEF9C3",
    inkMuted: "#D6C585",
    border: "#363120",
    borderStrong: "#7A6A34",
    cardShadow: "#000000",
    tungsten: "#FACC15",
    tungstenDeep: "#CA8A04",
    onTungsten: "#080600",
    tallyRed: "#F87171",
    tallyGlow: "rgba(248, 113, 113, 0.22)",
    onTally: "#1A0505",
    secondaryBtnBg: "#242116",
    secondaryBtnBorder: "#655829",
    secondaryBtnText: "#FEF9C3",
    cueBg: "rgba(250, 204, 21, 0.16)",
    cueText: "#FEF08A",
    cueBorder: "#EAB308",
    success: "#4ADE80",
    successBg: "rgba(34, 197, 94, 0.16)",
    adBg: "#0C0C0E"
  }
};

export const STUDIO_FONTS = {
  display: "SpaceGrotesk_700Bold",
  displaySemi: "SpaceGrotesk_600SemiBold",
  sans: "PlusJakartaSans_400Regular",
  sansMedium: "PlusJakartaSans_500Medium",
  sansSemi: "PlusJakartaSans_600SemiBold",
  sansBold: "PlusJakartaSans_700Bold",
  mono: "JetBrainsMono_600SemiBold",
  monoBold: "JetBrainsMono_700Bold"
} as const;
