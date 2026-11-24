import type { EditorialPalette } from "@emperor/ui-kit";
import type { MonitorThemeId } from "./engine/types";

export interface MonitorPalette {
  id: MonitorThemeId;
  name: string;
  shortName: string;
  description: string;
  statusBarStyle: "dark" | "light";
  canvas: string;
  surface: string;
  surfaceElevated: string;
  surfaceMuted: string;
  prompterBg: string;
  prompterText: string;
  prompterHeading: string;
  ink: string;
  inkMuted: string;
  hairline: string;
  cardShadow: string;
  accent: string;
  accentSoft: string;
  onAccent: string;
  tungsten: string;
  onTungsten: string;
  tallyRed: string;
  onTally: string;
  secondaryBtnBg: string;
  secondaryBtnText: string;
  cueBg: string;
  cueText: string;
  success: string;
  successBg: string;
  adBg: string;
}

export const MONITOR_THEMES: Record<MonitorThemeId, MonitorPalette> = {
  studio: {
    id: "studio",
    name: "Daylight Studio",
    shortName: "Daylight",
    description: "Crisp white editorial workspace · zero-glare black prompter",
    statusBarStyle: "dark",
    canvas: "#F5F5F2",
    surface: "#FFFFFF",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#ECECE7",
    prompterBg: "#06070A",
    prompterText: "#FFFFFF",
    prompterHeading: "#FBBF24",
    ink: "#111318",
    inkMuted: "#616876",
    hairline: "#E7E7E1",
    cardShadow: "#0F172A",
    accent: "#111318",
    accentSoft: "#ECECE7",
    onAccent: "#FFFFFF",
    tungsten: "#D97706",
    onTungsten: "#FFFFFF",
    tallyRed: "#E11D48",
    onTally: "#FFFFFF",
    secondaryBtnBg: "#ECECE7",
    secondaryBtnText: "#111318",
    cueBg: "#FEF3C7",
    cueText: "#92400E",
    success: "#15803D",
    successBg: "#DCFCE7",
    adBg: "#F5F5F2"
  },
  editorial_sand: {
    id: "editorial_sand",
    name: "Editorial Sand",
    shortName: "Sand",
    description: "Warm newsroom parchment & espresso ink",
    statusBarStyle: "dark",
    canvas: "#F6F1E7",
    surface: "#FFFDF9",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#ECE3D3",
    prompterBg: "#06070A",
    prompterText: "#FFFBEB",
    prompterHeading: "#F59E0B",
    ink: "#1F1711",
    inkMuted: "#6E5D4E",
    hairline: "#E4D8C5",
    cardShadow: "#2A1B10",
    accent: "#B45309",
    accentSoft: "#FEF3C7",
    onAccent: "#FFFFFF",
    tungsten: "#B45309",
    onTungsten: "#FFFFFF",
    tallyRed: "#DC2626",
    onTally: "#FFFFFF",
    secondaryBtnBg: "#ECE3D3",
    secondaryBtnText: "#1F1711",
    cueBg: "#FEF3C7",
    cueText: "#92400E",
    success: "#15803D",
    successBg: "#DCFCE7",
    adBg: "#F6F1E7"
  },
  cinema: {
    id: "cinema",
    name: "Cinema Dark",
    shortName: "Dark",
    description: "Apple Pro matte charcoal for dimly lit studios",
    statusBarStyle: "light",
    canvas: "#000000",
    surface: "#141519",
    surfaceElevated: "#1C1E24",
    surfaceMuted: "#22242C",
    prompterBg: "#000000",
    prompterText: "#F8FAFC",
    prompterHeading: "#FBBF24",
    ink: "#F8FAFC",
    inkMuted: "#9CA3AF",
    hairline: "#24262F",
    cardShadow: "#000000",
    accent: "#F59E0B",
    accentSoft: "rgba(245, 158, 11, 0.16)",
    onAccent: "#090702",
    tungsten: "#F59E0B",
    onTungsten: "#090702",
    tallyRed: "#EF4444",
    onTally: "#FFFFFF",
    secondaryBtnBg: "#22242C",
    secondaryBtnText: "#F8FAFC",
    cueBg: "rgba(245, 158, 11, 0.16)",
    cueText: "#FDE68A",
    success: "#4ADE80",
    successBg: "rgba(34, 197, 94, 0.16)",
    adBg: "#0A0B0E"
  },
  amber: {
    id: "amber",
    name: "Rig Amber",
    shortName: "Amber",
    description: "High-contrast golden script for beam-splitter glass",
    statusBarStyle: "light",
    canvas: "#050506",
    surface: "#121215",
    surfaceElevated: "#1B1A1F",
    surfaceMuted: "#242228",
    prompterBg: "#000000",
    prompterText: "#FEF08A",
    prompterHeading: "#FACC15",
    ink: "#FEF9C3",
    inkMuted: "#C9BA82",
    hairline: "#2A2618",
    cardShadow: "#000000",
    accent: "#FACC15",
    accentSoft: "rgba(250, 204, 21, 0.16)",
    onAccent: "#080600",
    tungsten: "#FACC15",
    onTungsten: "#080600",
    tallyRed: "#F87171",
    onTally: "#1A0505",
    secondaryBtnBg: "#24221A",
    secondaryBtnText: "#FEF9C3",
    cueBg: "rgba(250, 204, 21, 0.16)",
    cueText: "#FEF08A",
    success: "#4ADE80",
    successBg: "rgba(34, 197, 94, 0.16)",
    adBg: "#0A0A0C"
  },
  broadcast_mint: {
    id: "broadcast_mint",
    name: "Broadcast Mint",
    shortName: "Mint",
    description: "Crisp studio white with emerald producer accents",
    statusBarStyle: "dark",
    canvas: "#F2F7F5",
    surface: "#FFFFFF",
    surfaceElevated: "#FFFFFF",
    surfaceMuted: "#E4EFEA",
    prompterBg: "#040807",
    prompterText: "#FFFFFF",
    prompterHeading: "#34D399",
    ink: "#0F1E18",
    inkMuted: "#516B60",
    hairline: "#DCE8E2",
    cardShadow: "#0F1E18",
    accent: "#047857",
    accentSoft: "#D1FAE5",
    onAccent: "#FFFFFF",
    tungsten: "#059669",
    onTungsten: "#FFFFFF",
    tallyRed: "#E11D48",
    onTally: "#FFFFFF",
    secondaryBtnBg: "#E4EFEA",
    secondaryBtnText: "#0F1E18",
    cueBg: "#D1FAE5",
    cueText: "#065F46",
    success: "#047857",
    successBg: "#D1FAE5",
    adBg: "#F2F7F5"
  }
};

export function toStudioEditorialPalette(p: MonitorPalette): EditorialPalette {
  const isDark = p.statusBarStyle === "light";
  return {
    canvas: p.canvas,
    surface: p.surface,
    surfaceSoft: p.surfaceMuted,
    ink: p.ink,
    inkSecondary: isDark ? "#D1D5DB" : "#374151",
    inkMuted: p.inkMuted,
    accent: p.accent,
    accentSoft: p.accentSoft,
    accentOn: p.onAccent,
    success: p.success,
    successSoft: p.successBg,
    gold: p.tungsten,
    goldSoft: p.cueBg,
    danger: p.tallyRed,
    dangerSoft: isDark ? "rgba(239, 68, 68, 0.16)" : "#FEF2F2",
    hairline: p.hairline
  };
}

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
