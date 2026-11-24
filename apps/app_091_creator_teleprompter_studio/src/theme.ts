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
