import React from "react";
import { StyleSheet, View } from "react-native";
import Svg, { Circle, Defs, Line, Path, Pattern, Rect } from "react-native-svg";
import type { KyotoPalette } from "../theme";

interface Props {
  palette: KyotoPalette;
}

/**
 * Procedural tactile Kyoto paper-fiber / lacquer grain & subtle Seigaiha wave watermark.
 * 100% vector SVG — zero external images, crisp on Android, iOS, and Web.
 */
export const PaperBackdrop: React.FC<Props> = ({ palette }) => {
  return (
    <View pointerEvents="none" style={[StyleSheet.absoluteFill, { overflow: "hidden" }]}>
      <Svg width="100%" height="100%" style={StyleSheet.absoluteFill}>
        <Defs>
          {/* Fine Washi paper / brushed lacquer micro-fiber pattern */}
          <Pattern id="kyotoGrain" width="44" height="44" patternUnits="userSpaceOnUse">
            <Line x1="0" y1="11" x2="44" y2="11" stroke={palette.canvasGrain} strokeWidth="0.6" />
            <Line x1="0" y1="33" x2="44" y2="33" stroke={palette.canvasGrain} strokeWidth="0.45" />
            <Line x1="15" y1="0" x2="15" y2="44" stroke={palette.canvasGrain} strokeWidth="0.4" />
            <Line x1="37" y1="0" x2="37" y2="44" stroke={palette.canvasGrain} strokeWidth="0.35" />
            <Path
              d="M4 7 Q12 5 20 8 M26 24 Q33 22 41 25 M8 38 Q16 36 23 39"
              stroke={palette.canvasGrain}
              strokeWidth="0.8"
              fill="none"
            />
            <Circle cx="9" cy="18" r="0.8" fill={palette.canvasGrain} />
            <Circle cx="31" cy="6" r="0.7" fill={palette.canvasGrain} />
            <Circle cx="24" cy="34" r="0.85" fill={palette.canvasGrain} />
            <Circle cx="40" cy="19" r="0.65" fill={palette.canvasGrain} />
          </Pattern>

          {/* Traditional Japanese Seigaiha subtle wave pattern for corner accents */}
          <Pattern id="seigaiha" width="60" height="30" patternUnits="userSpaceOnUse">
            <Circle cx="30" cy="30" r="28" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
            <Circle cx="30" cy="30" r="20" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
            <Circle cx="30" cy="30" r="12" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
            <Circle cx="0" cy="30" r="28" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
            <Circle cx="0" cy="30" r="20" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
            <Circle cx="60" cy="30" r="28" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
            <Circle cx="60" cy="30" r="20" stroke={palette.watermarkColor} strokeWidth="1" fill="none" />
          </Pattern>
        </Defs>

        {/* Full-bleed paper grain weave */}
        <Rect x="0" y="0" width="100%" height="100%" fill="url(#kyotoGrain)" />
        {/* Delicate Seigaiha printmaker texture overlay */}
        <Rect x="0" y="0" width="100%" height="100%" fill="url(#seigaiha)" opacity={0.65} />
      </Svg>
    </View>
  );
};
