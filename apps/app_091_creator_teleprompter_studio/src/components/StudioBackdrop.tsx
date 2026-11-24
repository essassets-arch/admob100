import React from "react";
import { StyleSheet, View } from "react-native";
import Svg, { Defs, Line, Path, Pattern, Rect } from "react-native-svg";
import type { MonitorPalette } from "../theme";

interface Props {
  palette: MonitorPalette;
  showViewfinder?: boolean;
}

/**
 * Brushed anodized cinema monitor chassis grain + optical viewfinder corner brackets.
 * 100% vector SVG — zero external assets, crisp across Android, iOS, and Web.
 */
export const StudioBackdrop: React.FC<Props> = ({ palette, showViewfinder = true }) => {
  return (
    <View pointerEvents="none" style={[StyleSheet.absoluteFill, { overflow: "hidden" }]}>
      <Svg width="100%" height="100%" style={StyleSheet.absoluteFill}>
        <Defs>
          {/* Fine brushed anodized aluminum / matte monitor micro-texture */}
          <Pattern id="anodizedGrain" width="48" height="24" patternUnits="userSpaceOnUse">
            <Line x1="0" y1="4" x2="48" y2="4" stroke={palette.canvasGrain} strokeWidth="0.6" />
            <Line x1="0" y1="12" x2="48" y2="12" stroke={palette.canvasGrain} strokeWidth="0.45" />
            <Line x1="0" y1="20" x2="48" y2="20" stroke={palette.canvasGrain} strokeWidth="0.55" />
            <Line x1="24" y1="0" x2="24" y2="24" stroke={palette.canvasGrain} strokeWidth="0.3" />
          </Pattern>

          {/* Subtle optical broadcast technical dot grid */}
          <Pattern id="opticsGrid" width="32" height="32" patternUnits="userSpaceOnUse">
            <Rect x="0" y="0" width="1.2" height="1.2" fill={palette.bracketColor} />
          </Pattern>
        </Defs>

        <Rect x="0" y="0" width="100%" height="100%" fill="url(#anodizedGrain)" />
        <Rect x="0" y="0" width="100%" height="100%" fill="url(#opticsGrid)" opacity={0.55} />

        {showViewfinder && (
          <>
            {/* Top-left & Top-right subtle cinema L-brackets */}
            <Path d="M12 30 V12 H30" stroke={palette.bracketColor} strokeWidth="1.5" fill="none" />
            <Path d="M12 96 V108 M12 120 V126" stroke={palette.bracketColor} strokeWidth="1" fill="none" />
          </>
        )}
      </Svg>
    </View>
  );
};
