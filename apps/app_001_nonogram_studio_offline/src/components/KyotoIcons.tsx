import React from "react";
import { Text, View } from "react-native";
import Svg, { Circle, Line, Path, Rect } from "react-native-svg";
import { TYPOGRAPHY, type KyotoPalette } from "../theme";

export const HankoSeal: React.FC<{ palette: KyotoPalette; size?: number; glyph?: string }> = ({
  palette,
  size = 34,
  glyph = "墨"
}) => (
  <View
    style={{
      width: size,
      height: size,
      borderRadius: 7,
      backgroundColor: palette.sealBg,
      borderWidth: 1.5,
      borderColor: palette.sealText,
      alignItems: "center",
      justifyContent: "center",
      shadowColor: palette.sealBg,
      shadowOffset: { width: 0, height: 2 },
      shadowOpacity: 0.28,
      shadowRadius: 4,
      elevation: 3
    }}
  >
    <View
      style={{
        width: size - 6,
        height: size - 6,
        borderRadius: 4,
        borderWidth: 1,
        borderColor: "rgba(255,255,255,0.45)",
        alignItems: "center",
        justifyContent: "center"
      }}
    >
      <Text
        style={{
          color: palette.sealText,
          fontFamily: TYPOGRAPHY.display,
          fontSize: Math.round(size * 0.48),
          lineHeight: Math.round(size * 0.56)
        }}
      >
        {glyph}
      </Text>
    </View>
  </View>
);

export const SoundIcon: React.FC<{ enabled: boolean; color: string; size?: number }> = ({
  enabled,
  color,
  size = 18
}) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Path
      d="M11 5L6 9H3V15H6L11 19V5Z"
      stroke={color}
      strokeWidth={2}
      strokeLinecap="round"
      strokeLinejoin="round"
      fill={enabled ? color : "none"}
      fillOpacity={enabled ? 0.18 : 0}
    />
    {enabled ? (
      <>
        <Path d="M15.5 8.5C16.8 9.8 16.8 14.2 15.5 15.5" stroke={color} strokeWidth={2} strokeLinecap="round" />
        <Path d="M18.5 5.8C21.2 8.8 21.2 15.2 18.5 18.2" stroke={color} strokeWidth={2} strokeLinecap="round" />
      </>
    ) : (
      <>
        <Line x1="16" y1="9" x2="21" y2="15" stroke={color} strokeWidth={2.2} strokeLinecap="round" />
        <Line x1="21" y1="9" x2="16" y2="15" stroke={color} strokeWidth={2.2} strokeLinecap="round" />
      </>
    )}
  </Svg>
);

export const SettingsIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Circle cx="12" cy="12" r="3.2" stroke={color} strokeWidth={2} />
    <Path
      d="M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3h.1a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8v.1a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1Z"
      stroke={color}
      strokeWidth={1.8}
      strokeLinecap="round"
      strokeLinejoin="round"
    />
  </Svg>
);

export const InkTileIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 16 }) => (
  <Svg width={size} height={size} viewBox="0 0 20 20" fill="none">
    <Rect x="2.5" y="2.5" width="15" height="15" rx="3.2" fill={color} />
    <Path d="M4.5 6.5V4.5H13.5" stroke="rgba(255,255,255,0.4)" strokeWidth={1.5} strokeLinecap="round" />
  </Svg>
);

export const CrossToolIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 16 }) => (
  <Svg width={size} height={size} viewBox="0 0 20 20" fill="none">
    <Line x1="4.5" y1="4.5" x2="15.5" y2="15.5" stroke={color} strokeWidth={2.6} strokeLinecap="round" />
    <Line x1="15.5" y1="4.5" x2="4.5" y2="15.5" stroke={color} strokeWidth={2.6} strokeLinecap="round" />
  </Svg>
);

export const UndoIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 17 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Path d="M9 14L4 9L9 4" stroke={color} strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round" />
    <Path
      d="M4 9H14.5C17.8 9 20.5 11.7 20.5 15C20.5 18.3 17.8 20.5 14.5 20.5H11"
      stroke={color}
      strokeWidth={2.2}
      strokeLinecap="round"
    />
  </Svg>
);

export const SparkleIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 15 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Path
      d="M12 2L14.6 9.4L22 12L14.6 14.6L12 22L9.4 14.6L2 12L9.4 9.4L12 2Z"
      fill={color}
    />
  </Svg>
);
