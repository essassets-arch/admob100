import fs from "node:fs";
import path from "node:path";
import zlib from "node:zlib";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../../..");
const tilesDir = path.join(repoRoot, "unity/games/game_011_block_grid_zen_offline/Assets/Art/Tiles");
const iconsDir = path.join(repoRoot, "unity/games/game_011_block_grid_zen_offline/Assets/Art/Icons");

fs.mkdirSync(tilesDir, { recursive: true });
fs.mkdirSync(iconsDir, { recursive: true });

// Minimal pure-Node RGBA PNG encoder (zero external deps, crisp true alpha channel)
function crc32(buf) {
  let c = 0xffffffff;
  for (let i = 0; i < buf.length; i++) {
    c ^= buf[i];
    for (let k = 0; k < 8; k++) c = (c >>> 1) ^ (0xedb88320 & -(c & 1));
  }
  return (c ^ 0xffffffff) >>> 0;
}

function pngChunk(type, data) {
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length, 0);
  const typeBuf = Buffer.from(type, "ascii");
  const crcBuf = Buffer.alloc(4);
  crcBuf.writeUInt32BE(crc32(Buffer.concat([typeBuf, data])), 0);
  return Buffer.concat([len, typeBuf, data, crcBuf]);
}

function encodePngRgba(width, height, rgba) {
  const sig = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8; // bit depth
  ihdr[9] = 6; // RGBA
  ihdr[10] = 0;
  ihdr[11] = 0;
  ihdr[12] = 0;

  const stride = width * 4;
  const raw = Buffer.alloc((stride + 1) * height);
  for (let y = 0; y < height; y++) {
    raw[y * (stride + 1)] = 0;
    rgba.copy(raw, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
  }
  const compressed = zlib.deflateSync(raw, { level: 9 });
  return Buffer.concat([sig, pngChunk("IHDR", ihdr), pngChunk("IDAT", compressed), pngChunk("IEND", Buffer.alloc(0))]);
}

function hexRgb(h) {
  const c = h.replace("#", "");
  return [parseInt(c.slice(0, 2), 16), parseInt(c.slice(2, 4), 16), parseInt(c.slice(4, 6), 16)];
}

function lerp(a, b, t) {
  return a + (b - a) * t;
}

function roundedRectSdf(x, y, cx, cy, hw, hh, r) {
  const dx = Math.abs(x - cx) - hw + r;
  const dy = Math.abs(y - cy) - hh + r;
  const out = Math.hypot(Math.max(dx, 0), Math.max(dy, 0));
  const inside = Math.min(Math.max(dx, dy), 0);
  return out + inside - r;
}

function render3DTilePng(fileName, spec) {
  const S = 256;
  const buf = Buffer.alloc(S * S * 4);
  const top = hexRgb(spec.top);
  const bot = hexRgb(spec.bot);
  const lip = hexRgb(spec.lip);
  const accent = spec.accent ? hexRgb(spec.accent) : null;

  const pad = 12;
  const radius = 44;
  const lipHeight = 26;
  const hw = S / 2 - pad;
  const hh = S / 2 - pad;

  for (let y = 0; y < S; y++) {
    for (let x = 0; x < S; x++) {
      const outerD = roundedRectSdf(x + 0.5, y + 0.5, S / 2, S / 2, hw, hh, radius);
      if (outerD > 1.0) continue;

      const alpha = Math.max(0, Math.min(1, 0.5 - outerD));
      const faceD = roundedRectSdf(x + 0.5, y + 0.5, S / 2, S / 2 - lipHeight * 0.5, hw, hh - lipHeight * 0.5, radius);

      let r, g, b;
      if (faceD <= 0.5) {
        const ny = Math.max(0, Math.min(1, (y - pad) / (S - pad * 2 - lipHeight)));
        r = lerp(top[0], bot[0], ny);
        g = lerp(top[1], bot[1], ny);
        b = lerp(top[2], bot[2], ny);

        // Subtle warm wood grain for Hinoki
        if (spec.style === "wood") {
          const wave = Math.sin(y * 0.14 + Math.sin(x * 0.03) * 2.2) * 5.5;
          r += wave;
          g += wave * 0.78;
          b += wave * 0.5;
        }

        // 24k Gold Kintsugi diagonal seam
        if (spec.style === "kintsugi" && accent) {
          const seam = Math.abs((y - 122) - (x - 128) * 0.48 - Math.sin(x * 0.06) * 5);
          if (seam < 5.5) {
            const blend = Math.max(0, 1 - seam / 5.5);
            r = lerp(r, accent[0], blend);
            g = lerp(g, accent[1], blend);
            b = lerp(b, accent[2], blend);
          }
        }

        // Cracked stone fracture lines
        if (spec.style === "cracked") {
          const d1 = Math.abs((x - 118) - (y - 68) * 0.35);
          const d2 = Math.abs((x - 128) + (y - 115) * 0.75);
          const inY1 = y > 56 && y < 180;
          const inY2 = y > 88 && y < 148 && x > 110 && x < 192;
          if ((inY1 && d1 < 4.5) || (inY2 && d2 < 4.2)) {
            r = 22;
            g = 30;
            b = 46;
          }
        }

        // Crisp Apple Arcade top-edge specular sheen pill
        const specD = roundedRectSdf(x + 0.5, y + 0.5, S / 2, pad + 26, hw - 26, 12, 12);
        if (specD <= 0.5) {
          const sAmt = Math.max(0, Math.min(1, 0.5 - specD)) * 0.34;
          r = lerp(r, 255, sAmt);
          g = lerp(g, 255, sAmt);
          b = lerp(b, 255, sAmt);
        }
      } else {
        // Physical bottom 3D bevel lip
        r = lip[0];
        g = lip[1];
        b = lip[2];
      }

      const idx = (y * S + x) * 4;
      buf[idx] = Math.max(0, Math.min(255, Math.round(r)));
      buf[idx + 1] = Math.max(0, Math.min(255, Math.round(g)));
      buf[idx + 2] = Math.max(0, Math.min(255, Math.round(b)));
      buf[idx + 3] = Math.round(alpha * 255);
    }
  }

  fs.writeFileSync(path.join(tilesDir, fileName), encodePngRgba(S, S, buf));
}

const TILE_SPECS = [
  ["Tile_Hinoki.png", { top: "#F0CFA0", bot: "#D6A15C", lip: "#A87433", style: "wood" }],
  ["Tile_KyotoJade.png", { top: "#34D399", bot: "#059669", lip: "#065F46", style: "ceramic" }],
  ["Tile_GoldKintsugi.png", { top: "#FFFBEB", bot: "#EFE2C6", lip: "#B45309", accent: "#F59E0B", style: "kintsugi" }],
  ["Tile_ObsidianGem.png", { top: "#60A5FA", bot: "#1E3A8A", lip: "#0F172A", style: "gem" }],
  ["Tile_RoyalCobalt.png", { top: "#60A5FA", bot: "#2563EB", lip: "#1E40AF", style: "ceramic" }],
  ["Tile_CrackedStone.png", { top: "#94A3B8", bot: "#475569", lip: "#1E293B", style: "cracked" }],
];

for (const [name, spec] of TILE_SPECS) render3DTilePng(name, spec);

// Export matching bespoke zero-emoji SVG icons for Unity UI Toolkit / SVG Importer
const SVG_ICONS = {
  "Icon_Swords.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="#2563EB" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M14.5 17.5L3 6V3h3l11.5 11.5"/><path d="M13 19l6-6"/><path d="M16 16l4 4"/><path d="M9.5 17.5L21 6V3h-3L6.5 14.5"/><path d="M11 19l-6-6"/><path d="M8 16l-4 4"/></svg>`,
  "Icon_Crown.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="#F59E0B" stroke="#B45309" stroke-width="1.6" stroke-linejoin="round"><path d="M3 18h18l-1.5-10-4.5 4-3-6-3 6-4.5-4L3 18z"/></svg>`,
  "Icon_Coin.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="none"><circle cx="12" cy="12" r="10" fill="#F59E0B" stroke="#B45309" stroke-width="1.8"/><circle cx="12" cy="12" r="6.8" fill="#FCD34D"/><path d="M12 7.5L13.3 10.7L16.5 12L13.3 13.3L12 16.5L10.7 13.3L7.5 12L10.7 10.7L12 7.5Z" fill="#B45309"/></svg>`,
  "Icon_Flame.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="none"><path d="M12 2.5C12 2.5 18 7.6 18 13.2C18 17.2 15.3 20.5 12 20.5C8.7 20.5 6 17.2 6 13.2C6 10.4 7.7 8.1 9.2 6.8C9.1 8.8 10.4 9.8 11.3 9.5C10.8 7 11.2 4.5 12 2.5Z" fill="#F97316"/><path d="M12 11.5C12 11.5 14.8 13.7 14.8 16.1C14.8 17.9 13.5 19.3 12 19.3C10.5 19.3 9.2 17.9 9.2 16.1C9.2 14.7 10.3 13 12 11.5Z" fill="#FDE047"/></svg>`,
  "Icon_Chest.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="none"><rect x="3" y="6" width="18" height="14" rx="3" fill="#D97706" stroke="#92400E" stroke-width="1.6"/><path d="M3 11.5H21" stroke="#FEF3C7" stroke-width="2.2"/><rect x="9.5" y="9.5" width="5" height="4.5" rx="1.2" fill="#FEF3C7" stroke="#92400E" stroke-width="1.3"/></svg>`,
  "Icon_Trophy.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="#D97706" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M6 9H4.5a2.5 2.5 0 0 1 0-5H6"/><path d="M18 9h1.5a2.5 2.5 0 0 0 0-5H18"/><path d="M4 22h16"/><path d="M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22"/><path d="M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22"/><path d="M18 2H6v7a6 6 0 0 0 12 0V2Z" fill="#F59E0B" fill-opacity="0.22"/></svg>`,
  "Icon_Sparkle.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="#059669"><path d="M12 2L14.4 9.6L22 12L14.4 14.4L12 22L9.6 14.4L2 12L9.6 9.6L12 2Z"/></svg>`,
  "Icon_Friends.svg": `<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="#2563EB" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round"><path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>`,
};

for (const [name, svg] of Object.entries(SVG_ICONS)) {
  fs.writeFileSync(path.join(iconsDir, name), svg, "utf8");
}

console.log(`Generated ${TILE_SPECS.length} sculpted 256x256 RGBA 3D tile PNGs and ${Object.keys(SVG_ICONS).length} bespoke SVG icons for Unity 6.`);
