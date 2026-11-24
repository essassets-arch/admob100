import React from "react";
import { StyleSheet, View } from "react-native";

interface Props {
  solution: number[][];
  color: string;
  emptyColor: string;
  sizePx?: number;
}

export const PixelArtworkPreview: React.FC<Props> = ({
  solution,
  color,
  emptyColor,
  sizePx = 72
}) => {
  const n = solution.length;
  const cell = Math.floor(sizePx / n);
  const actual = cell * n;

  return (
    <View style={[styles.wrap, { width: actual, height: actual, backgroundColor: emptyColor }]}>
      {solution.map((row, r) => (
        <View key={r} style={{ flexDirection: "row" }}>
          {row.map((val, c) => (
            <View
              key={c}
              style={{
                width: cell,
                height: cell,
                backgroundColor: val === 1 ? color : "transparent"
              }}
            />
          ))}
        </View>
      ))}
    </View>
  );
};

const styles = StyleSheet.create({
  wrap: {
    borderRadius: 6,
    overflow: "hidden"
  }
});
