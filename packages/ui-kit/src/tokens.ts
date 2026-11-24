import { Platform, type ViewStyle } from "react-native";

export interface EditorialPalette {
  canvas: string;
  surface: string;
  surfaceSoft: string;
  ink: string;
  inkSecondary: string;
  inkMuted: string;
  accent: string;
  accentSoft: string;
  accentOn: string;
  success: string;
  successSoft: string;
  gold: string;
  goldSoft: string;
  danger: string;
  dangerSoft: string;
  hairline: string;
}

export const DEFAULT_EDITORIAL_PALETTE: EditorialPalette = {
  canvas: "#F5F5F2",
  surface: "#FFFFFF",
  surfaceSoft: "#F1F5F9",
  ink: "#0F172A",
  inkSecondary: "#334155",
  inkMuted: "#64748B",
  accent: "#1D4ED8",
  accentSoft: "#EFF6FF",
  accentOn: "#FFFFFF",
  success: "#059669",
  successSoft: "#ECFDF5",
  gold: "#B45309",
  goldSoft: "#FEF3C7",
  danger: "#DC2626",
  dangerSoft: "#FEF2F2",
  hairline: "#E5E7EB"
};

export const EDITORIAL_SHADOW: ViewStyle = Platform.select({
  ios: {
    shadowColor: "#0F172A",
    shadowOpacity: 0.06,
    shadowRadius: 14,
    shadowOffset: { width: 0, height: 6 }
  },
  android: {
    elevation: 2
  },
  default: {
    shadowColor: "#0F172A",
    shadowOpacity: 0.06,
    shadowRadius: 14,
    shadowOffset: { width: 0, height: 6 }
  }
}) as ViewStyle;

export const AVATAR_GLYPHS: Record<string, { symbol: string; bg: string; fg: string }> = {
  lotus: { symbol: "✿", bg: "#FCE7F3", fg: "#BE185D" },
  camera: { symbol: "◉", bg: "#E0E7FF", fg: "#3730A3" },
  crown: { symbol: "♛", bg: "#FEF3C7", fg: "#B45309" },
  compass: { symbol: "✦", bg: "#DBEAFE", fg: "#1D4ED8" },
  bolt: { symbol: "⚡", bg: "#FEF9C3", fg: "#A16207" },
  spark: { symbol: "✧", bg: "#EDE9FE", fg: "#6D28D9" },
  owl: { symbol: "◈", bg: "#DCFCE7", fg: "#047857" },
  flame: { symbol: "▲", bg: "#FFEDD5", fg: "#C2410C" }
};
