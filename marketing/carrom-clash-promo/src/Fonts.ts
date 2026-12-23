import { useEffect, useState } from "react";
import { continueRender, delayRender, staticFile } from "remotion";

export const DISPLAY_FONT = "'CarromOutfitBlack', 'CarromOutfit', 'CarromDevanagariBold', sans-serif";
export const BODY_FONT = "'CarromJakartaBold', 'CarromJakartaSemi', 'CarromDevanagariBold', sans-serif";
export const MONO_FONT = "'CarromJetBrainsMono', 'CarromDevanagariBold', monospace";

interface FontDef {
  family: string;
  file: string;
  weight: string;
}

const CARROM_FONTS: FontDef[] = [
  { family: "CarromOutfitBlack", file: "fonts/Outfit-Black.ttf", weight: "900" },
  { family: "CarromOutfit", file: "fonts/Outfit-Bold.ttf", weight: "700" },
  { family: "CarromJakartaBold", file: "fonts/PlusJakartaSans-Bold.ttf", weight: "700" },
  { family: "CarromJakartaSemi", file: "fonts/PlusJakartaSans-SemiBold.ttf", weight: "600" },
  { family: "CarromJetBrainsMono", file: "fonts/JetBrainsMono-Bold.ttf", weight: "700" },
  { family: "CarromDevanagariBold", file: "fonts/NotoSansDevanagari-Bold.ttf", weight: "700" },
];

export function useCarromFontsLoaded(): boolean {
  const [ready, setReady] = useState(false);

  useEffect(() => {
    const handle = delayRender("Loading Carrom Clash Studio fonts");
    let cancelled = false;
    Promise.all(
      CARROM_FONTS.map(async (f) => {
        const face = new FontFace(f.family, `url(${staticFile(f.file)})`, {
          weight: f.weight,
          style: "normal",
        });
        await face.load();
        document.fonts.add(face);
      })
    )
      .then(() => {
        if (!cancelled) {
          setReady(true);
          continueRender(handle);
        }
      })
      .catch((err) => {
        console.error("Font load error:", err);
        if (!cancelled) {
          setReady(true);
          continueRender(handle);
        }
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return ready;
}
