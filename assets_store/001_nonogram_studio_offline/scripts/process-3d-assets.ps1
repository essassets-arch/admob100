Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"
$ArtifactDir = "C:\Users\SYSTEM3\.gemini\antigravity\brain\2203f5bc-ec72-40c5-883b-216bace57047"
$StoreRoot   = "d:\projects\admob100\assets_store\001_nonogram_studio_offline"
$IconsDir    = Join-Path $StoreRoot "icons_3d"
$TilesDir    = Join-Path $StoreRoot "tiles_3d"
$CharsDir    = Join-Path $StoreRoot "characters"

New-Item -ItemType Directory -Force -Path $IconsDir, $TilesDir, $CharsDir | Out-Null

# Helper: find latest artifact matching prefix (highest numeric timestamp)
function Get-LatestArtifact([string]$prefix) {
  $matches = Get-ChildItem -Path $ArtifactDir -File | Where-Object {
    $_.Name -match "^$([regex]::Escape($prefix))(_v\d+)?_\d+\.(jpg|png)$"
  } | Sort-Object Name -Descending
  if ($matches.Count -eq 0) { throw "Missing artifact for prefix: $prefix" }
  return $matches[0].FullName
}

# Compile fast C# image processor using LockBits for transparent icon matting & tile auto-crop
$csharp = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class StudioAssetProcessor {
    public static void ProcessIconToTransparentPng(string srcPath, string dstPath, int outSize) {
        using (var srcRaw = new Bitmap(srcPath))
        using (var bmp = new Bitmap(srcRaw.Width, srcRaw.Height, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.DrawImage(srcRaw, 0, 0, srcRaw.Width, srcRaw.Height);
            }
            int w = bmp.Width;
            int h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            // Sample corner background average (should be near-white)
            int bgR = 255, bgG = 255, bgB = 255;
            bool[] visited = new bool[w * h];
            bool[] isBg = new bool[w * h];
            var queue = new Queue<int>();

            Action<int, int> enqueueIfBg = (x, y) => {
                int idx = y * w + x;
                if (visited[idx]) return;
                int off = y * stride + x * 4;
                int b = buf[off], g = buf[off + 1], r = buf[off + 2];
                int maxDiff = Math.Max(Math.Abs(r - bgR), Math.Max(Math.Abs(g - bgG), Math.Abs(b - bgB)));
                int chroma = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));
                if (maxDiff <= 28 && chroma <= 18) {
                    visited[idx] = true;
                    isBg[idx] = true;
                    queue.Enqueue(idx);
                }
            };

            for (int x = 0; x < w; x++) { enqueueIfBg(x, 0); enqueueIfBg(x, h - 1); }
            for (int y = 0; y < h; y++) { enqueueIfBg(0, y); enqueueIfBg(w - 1, y); }

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (queue.Count > 0) {
                int cur = queue.Dequeue();
                int cx = cur % w;
                int cy = cur / w;
                for (int d = 0; d < 4; d++) {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx >= 0 && nx < w && ny >= 0 && ny < h) {
                        enqueueIfBg(nx, ny);
                    }
                }
            }

            // Compute tight bounding box of non-bg pixels & feather 2px anti-aliased fringe
            int minX = w, minY = h, maxX = 0, maxY = 0;
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    int idx = y * w + x;
                    int off = y * stride + x * 4;
                    if (isBg[idx]) {
                        buf[off + 3] = 0;
                    } else {
                        // Check if touching background for smooth soft alpha edge
                        bool touchesBg = false;
                        for (int oy = -1; oy <= 1 && !touchesBg; oy++) {
                            for (int ox = -1; ox <= 1; ox++) {
                                int nx = x + ox, ny = y + oy;
                                if (nx >= 0 && nx < w && ny >= 0 && ny < h && isBg[ny * w + nx]) {
                                    touchesBg = true;
                                    break;
                                }
                            }
                        }
                        if (touchesBg) {
                            int b = buf[off], g = buf[off + 1], r = buf[off + 2];
                            int lum = (r + g + b) / 3;
                            int chroma = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));
                            if (lum > 210 && chroma < 35) {
                                double alphaF = Math.Max(0.0, Math.Min(1.0, (248.0 - lum) / 42.0));
                                buf[off + 3] = (byte)(alphaF * 255.0);
                            }
                        }
                        if (buf[off + 3] > 20) {
                            if (x < minX) minX = x;
                            if (y < minY) minY = y;
                            if (x > maxX) maxX = x;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
            }

            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);

            if (maxX <= minX || maxY <= minY) { minX = 0; minY = 0; maxX = w - 1; maxY = h - 1; }
            int cw = maxX - minX + 1;
            int ch = maxY - minY + 1;
            int side = Math.Max(cw, ch);
            int pad = (int)(outSize * 0.06);
            int drawArea = outSize - pad * 2;
            float scale = (float)drawArea / side;
            int dw = (int)Math.Round(cw * scale);
            int dh = (int)Math.Round(ch * scale);
            int oxDraw = (outSize - dw) / 2;
            int oyDraw = (outSize - dh) / 2;

            using (var output = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(output)) {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(bmp, new Rectangle(oxDraw, oyDraw, dw, dh), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
                output.Save(dstPath, ImageFormat.Png);
            }
        }
    }

    public static void ProcessTileFlushCropPng(string srcPath, string dstPath, int outSize) {
        using (var srcRaw = new Bitmap(srcPath))
        using (var bmp = new Bitmap(srcRaw.Width, srcRaw.Height, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(srcRaw, 0, 0, srcRaw.Width, srcRaw.Height);
            int w = bmp.Width, h = bmp.Height;
            var c0 = bmp.GetPixel(4, 4);
            var c1 = bmp.GetPixel(w - 5, 4);
            var c2 = bmp.GetPixel(4, h - 5);
            // Detect outer uniform studio backdrop border (light OR dark table surface)
            int cornerSpread = Math.Abs(c0.R - c1.R) + Math.Abs(c0.G - c1.G) + Math.Abs(c0.B - c1.B)
                             + Math.Abs(c0.R - c2.R) + Math.Abs(c0.G - c2.G) + Math.Abs(c0.B - c2.B);
            bool hasUniformBorder = cornerSpread < 60;
            int minX = 0, minY = 0, maxX = w - 1, maxY = h - 1;
            if (hasUniformBorder) {
                int midY = h / 2, midX = w / 2;
                while (minX < w / 3) {
                    var p = bmp.GetPixel(minX, midY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    minX++;
                }
                while (maxX > (2 * w) / 3) {
                    var p = bmp.GetPixel(maxX, midY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    maxX--;
                }
                while (minY < h / 3) {
                    var p = bmp.GetPixel(midX, minY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    minY++;
                }
                while (maxY > (2 * h) / 3) {
                    var p = bmp.GetPixel(midX, maxY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    maxY--;
                }
                if (minX > 10 || minY > 10) {
                    minX = Math.Min(minX + 3, w / 4);
                    minY = Math.Min(minY + 3, h / 4);
                    maxX = Math.Max(maxX - 3, (3 * w) / 4);
                    maxY = Math.Max(maxY - 3, (3 * h) / 4);
                } else {
                    minX = 0; minY = 0; maxX = w - 1; maxY = h - 1;
                }
            }

            using (var output = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(output)) {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(bmp, new Rectangle(0, 0, outSize, outSize), new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1), GraphicsUnit.Pixel);
                output.Save(dstPath, ImageFormat.Png);
            }
        }
    }

    public static void ResizePortraitToPng(string srcPath, string dstPath, int outSize) {
        using (var srcRaw = new Bitmap(srcPath))
        using (var output = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(output)) {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(srcRaw, 0, 0, outSize, outSize);
            output.Save(dstPath, ImageFormat.Png);
        }
    }
}
"@

Add-Type -TypeDefinition $csharp -ReferencedAssemblies System.Drawing

$icons = @(
  "icon_coin_gold",
  "icon_chest_emperor",
  "icon_chest_bronze",
  "icon_duel_crest",
  "icon_flame_aura",
  "icon_crown_kintsugi",
  "icon_stamp_brush",
  "icon_cross_mark",
  "icon_hint_crystal",
  "icon_trophy_arena"
)

$tiles = @(
  "tile_cobalt_ceramic",
  "tile_kyoto_jade",
  "tile_gold_kintsugi",
  "tile_hinoki_wood"
)

$chars = @(
  "char_01_kitsune_hiro",
  "char_02_mochi_tanuki",
  "char_03_sora_crane",
  "char_04_bento_shiba",
  "char_05_pebble_kappa",
  "char_06_nori_cat",
  "char_07_koi_ren",
  "char_08_sakura_yuki",
  "char_09_daruma_ken",
  "char_10_panda_bao",
  "char_11_lantern_owl",
  "char_12_frog_kero",
  "char_13_tengu_raijin",
  "char_14_kintsugi_fox",
  "char_15_shogun_beetle",
  "char_16_moon_usagi",
  "char_17_obsidian_kuro",
  "char_18_emperor_ryu",
  "char_19_wave_spirit",
  "char_20_grandmaster_sumi"
)

foreach ($ic in $icons) {
  $src = Get-LatestArtifact $ic
  $dst = Join-Path $IconsDir "$ic.png"
  [StudioAssetProcessor]::ProcessIconToTransparentPng($src, $dst, 512)
  Write-Host "ICON OK: $ic.png <- $(Split-Path -Leaf $src)"
}

foreach ($tl in $tiles) {
  $src = Get-LatestArtifact $tl
  $dst = Join-Path $TilesDir "$tl.png"
  [StudioAssetProcessor]::ProcessTileFlushCropPng($src, $dst, 256)
  Write-Host "TILE OK: $tl.png <- $(Split-Path -Leaf $src)"
}

foreach ($ch in $chars) {
  $src = Get-LatestArtifact $ch
  $dst = Join-Path $CharsDir "$ch.png"
  [StudioAssetProcessor]::ResizePortraitToPng($src, $dst, 512)
  Write-Host "CHAR OK: $ch.png <- $(Split-Path -Leaf $src)"
}

Write-Host "ALL 34 3D ASSETS PROCESSED SUCCESSFULLY!"
