Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"
$ArtifactDir = "C:\Users\SYSTEM3\.gemini\antigravity\brain\a45512b8-290c-42a1-a76d-f284929aa758"
$StoreRoot   = "d:\projects\admob100\assets_store\021_carrom_clash"
$IconsDir    = Join-Path $StoreRoot "icons_3d"
$BoardsDir   = Join-Path $StoreRoot "boards_and_tiles_3d"
$PiecesDir   = Join-Path $StoreRoot "pieces_3d"
$CharsDir    = Join-Path $StoreRoot "characters"
$LoungeDir   = Join-Path $StoreRoot "lounge_3d"

$UnityArtRoot   = "d:\projects\admob100\unity\games\game_021_carrom_clash\Assets\Resources\Art"
$UnityIconsDir  = Join-Path $UnityArtRoot "Icons3D"
$UnityBoardsDir = Join-Path $UnityArtRoot "Boards3D"
$UnityPiecesDir = Join-Path $UnityArtRoot "Pieces3D"
$UnityCharsDir  = Join-Path $UnityArtRoot "Characters"
$UnityLoungeDir = Join-Path $UnityArtRoot "Lounge3D"

New-Item -ItemType Directory -Force -Path $IconsDir, $BoardsDir, $PiecesDir, $CharsDir, $LoungeDir, $UnityIconsDir, $UnityBoardsDir, $UnityPiecesDir, $UnityCharsDir, $UnityLoungeDir | Out-Null

function Get-LatestArtifact([string]$prefix) {
  $matches = Get-ChildItem -Path $ArtifactDir -File | Where-Object {
    $_.Name -match "^$([regex]::Escape($prefix))(_v\d+)?_\d+\.(jpg|png)$"
  } | Sort-Object Name -Descending
  if ($matches.Count -eq 0) { throw "Missing artifact for prefix: $prefix" }
  return $matches[0].FullName
}

$csharp = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class CarromClubAssetProcessor {
    public static void ProcessIconToTransparentPng(string srcPath, string dstPath, int outSize, double padRatio) {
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
                if (maxDiff <= 30 && chroma <= 18) {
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

            int minX = w, minY = h, maxX = 0, maxY = 0;
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    int idx = y * w + x;
                    int off = y * stride + x * 4;
                    if (isBg[idx]) {
                        buf[off + 3] = 0;
                    } else {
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
                            if (lum > 208 && chroma < 36) {
                                double alphaF = Math.Max(0.0, Math.Min(1.0, (246.0 - lum) / 42.0));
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
            int pad = (int)Math.Round(outSize * padRatio);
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

    public static void ProcessBoardFlushCropPng(string srcPath, string dstPath, int outSize) {
        using (var srcRaw = new Bitmap(srcPath))
        using (var bmp = new Bitmap(srcRaw.Width, srcRaw.Height, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(srcRaw, 0, 0, srcRaw.Width, srcRaw.Height);
            int w = bmp.Width, h = bmp.Height;
            var c0 = bmp.GetPixel(4, 4);
            var c1 = bmp.GetPixel(w - 5, 4);
            var c2 = bmp.GetPixel(4, h - 5);
            int cornerSpread = Math.Abs(c0.R - c1.R) + Math.Abs(c0.G - c1.G) + Math.Abs(c0.B - c1.B)
                             + Math.Abs(c0.R - c2.R) + Math.Abs(c0.G - c2.G) + Math.Abs(c0.B - c2.B);
            bool isLightBorder = c0.R > 225 && c0.G > 225 && c0.B > 225;
            bool isDarkBorder  = c0.R < 45 && c0.G < 45 && c0.B < 45;
            bool hasUniformBorder = cornerSpread < 60 && (isLightBorder || isDarkBorder);
            int minX = 0, minY = 0, maxX = w - 1, maxY = h - 1;
            if (hasUniformBorder) {
                int midY = h / 2, midX = w / 2;
                while (minX < w / 4) {
                    var p = bmp.GetPixel(minX, midY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    minX++;
                }
                while (maxX > (3 * w) / 4) {
                    var p = bmp.GetPixel(maxX, midY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    maxX--;
                }
                while (minY < h / 4) {
                    var p = bmp.GetPixel(midX, minY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    minY++;
                }
                while (maxY > (3 * h) / 4) {
                    var p = bmp.GetPixel(midX, maxY);
                    if (Math.Abs(p.R - c0.R) + Math.Abs(p.G - c0.G) + Math.Abs(p.B - c0.B) > 42) break;
                    maxY--;
                }
                if (minX > 6 || minY > 6) {
                    minX = Math.Min(minX + 2, w / 5);
                    minY = Math.Min(minY + 2, h / 5);
                    maxX = Math.Max(maxX - 2, (4 * w) / 5);
                    maxY = Math.Max(maxY - 2, (4 * h) / 5);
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

    public static void ProcessCharacterToCutoutPng(string srcPath, string dstPath, int outSize) {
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

            long sumR = 0, sumG = 0, sumB = 0; int samples = 0;
            for (int x = 4; x < w - 4; x += 8) {
                int off = 4 * stride + x * 4;
                sumB += buf[off]; sumG += buf[off + 1]; sumR += buf[off + 2]; samples++;
            }
            for (int y = 4; y < (int)(h * 0.65); y += 8) {
                int offL = y * stride + 4 * 4;
                int offR = y * stride + (w - 5) * 4;
                sumB += buf[offL] + buf[offR]; sumG += buf[offL + 1] + buf[offR + 1]; sumR += buf[offL + 2] + buf[offR + 2]; samples += 2;
            }
            double meanR = (double)sumR / Math.Max(1, samples);
            double meanG = (double)sumG / Math.Max(1, samples);
            double meanB = (double)sumB / Math.Max(1, samples);

            double[] grad = new double[w * h];
            for (int y = 1; y < h - 1; y++) {
                for (int x = 1; x < w - 1; x++) {
                    Func<int, int, double> lum = (px, py) => {
                        int o = py * stride + px * 4;
                        return 0.11 * buf[o] + 0.59 * buf[o + 1] + 0.30 * buf[o + 2];
                    };
                    double gx = -lum(x - 1, y - 1) - 2 * lum(x - 1, y) - lum(x - 1, y + 1)
                              +  lum(x + 1, y - 1) + 2 * lum(x + 1, y) + lum(x + 1, y + 1);
                    double gy = -lum(x - 1, y - 1) - 2 * lum(x, y - 1) - lum(x + 1, y - 1)
                              +  lum(x - 1, y + 1) + 2 * lum(x, y + 1) + lum(x + 1, y + 1);
                    grad[y * w + x] = Math.Sqrt(gx * gx + gy * gy) * 0.25;
                }
            }

            double[] rowRefR = new double[h];
            double[] rowRefG = new double[h];
            double[] rowRefB = new double[h];
            for (int y = 0; y < h; y++) {
                int offL = y * stride + 3 * 4;
                int offR = y * stride + (w - 4) * 4;
                rowRefB[y] = (buf[offL] + buf[offR]) * 0.5;
                rowRefG[y] = (buf[offL + 1] + buf[offR + 1]) * 0.5;
                rowRefR[y] = (buf[offL + 2] + buf[offR + 2]) * 0.5;
            }

            bool[] visited = new bool[w * h];
            bool[] isBg = new bool[w * h];
            var queue = new Queue<int>();

            Func<int, int, double> bgDist = (x, y) => {
                int off = y * stride + x * 4;
                double b = buf[off], g = buf[off + 1], r = buf[off + 2];
                double dRow = Math.Sqrt(0.30 * (r - rowRefR[y]) * (r - rowRefR[y]) + 0.59 * (g - rowRefG[y]) * (g - rowRefG[y]) + 0.11 * (b - rowRefB[y]) * (b - rowRefB[y]));
                double dMean = Math.Sqrt(0.30 * (r - meanR) * (r - meanR) + 0.59 * (g - meanG) * (g - meanG) + 0.11 * (b - meanB) * (b - meanB));
                return Math.Min(dRow, dMean);
            };

            double cx0 = w * 0.5, cy0 = h * 0.52;
            Action<int, int, int, int> tryFlood = (nx, ny, px, py) => {
                int idx = ny * w + nx;
                if (visited[idx]) return;
                if (grad[idx] > 14.0) return;
                double distFromBg = bgDist(nx, ny);
                int offN = ny * stride + nx * 4;
                int offP = py * stride + px * 4;
                double stepDiff = Math.Abs(buf[offN] - buf[offP]) + Math.Abs(buf[offN + 1] - buf[offP + 1]) + Math.Abs(buf[offN + 2] - buf[offP + 2]);
                // Protect warm ivory/cream fabrics (R noticeably above B) from cool studio backdrop flood-fill
                int warmTint = buf[offN + 2] - buf[offN];
                if (warmTint > 7 && meanB >= meanR - 2) return;

                double normR = Math.Sqrt(Math.Pow((nx - cx0) / (w * 0.36), 2) + Math.Pow((ny - cy0) / (h * 0.44), 2));
                double maxBgDist = normR > 0.96 ? 38.0 : 16.0;
                double maxStep = normR > 0.96 ? 24.0 : 12.0;

                if (distFromBg <= maxBgDist && stepDiff <= maxStep) {
                    visited[idx] = true;
                    isBg[idx] = true;
                    queue.Enqueue(idx);
                }
            };

            for (int x = 0; x < w; x++) {
                int idxT = x; visited[idxT] = true; isBg[idxT] = true; queue.Enqueue(idxT);
                int idxB = (h - 1) * w + x; visited[idxB] = true; isBg[idxB] = true; queue.Enqueue(idxB);
            }
            for (int y = 0; y < h; y++) {
                int idxL = y * w; if (!visited[idxL]) { visited[idxL] = true; isBg[idxL] = true; queue.Enqueue(idxL); }
                int idxR = y * w + (w - 1); if (!visited[idxR]) { visited[idxR] = true; isBg[idxR] = true; queue.Enqueue(idxR); }
            }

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
                        tryFlood(nx, ny, cx, cy);
                    }
                }
            }

            byte[] alphaMap = new byte[w * h];
            int minX = w, minY = h, maxX = 0, maxY = 0;
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    int idx = y * w + x;
                    if (isBg[idx]) {
                        alphaMap[idx] = 0;
                    } else {
                        int bgNeighbors = 0;
                        for (int oy = -2; oy <= 2; oy++) {
                            for (int ox = -2; ox <= 2; ox++) {
                                int nx = x + ox, ny = y + oy;
                                if (nx < 0 || nx >= w || ny < 0 || ny >= h || isBg[ny * w + nx]) bgNeighbors++;
                            }
                        }
                        if (bgNeighbors > 0) {
                            double dBg = bgDist(x, y);
                            double edgeSoft = Math.Max(0.0, Math.Min(1.0, (dBg - 18.0) / 28.0));
                            double geoSoft = Math.Max(0.0, Math.Min(1.0, 1.0 - (bgNeighbors / 18.0)));
                            double a = Math.Max(edgeSoft * 0.85, geoSoft);
                            alphaMap[idx] = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, a)) * 255.0);
                        } else {
                            alphaMap[idx] = 255;
                        }
                        if (alphaMap[idx] > 40) {
                            if (x < minX) minX = x;
                            if (y < minY) minY = y;
                            if (x > maxX) maxX = x;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
            }

            for (int y = 1; y < h - 1; y++) {
                for (int x = 1; x < w - 1; x++) {
                    int idx = y * w + x;
                    int off = y * stride + x * 4;
                    if (isBg[idx]) {
                        buf[off + 3] = 0;
                    } else if (alphaMap[idx] < 255) {
                        int sumA = alphaMap[idx] * 4 + alphaMap[idx - 1] + alphaMap[idx + 1] + alphaMap[idx - w] + alphaMap[idx + w];
                        buf[off + 3] = (byte)(sumA / 8);
                    } else {
                        buf[off + 3] = 255;
                    }
                }
            }

            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);

            if (maxX - minX < w / 4 || maxY - minY < h / 4) {
                minX = w / 10; minY = h / 10; maxX = (9 * w) / 10; maxY = (9 * h) / 10;
            }
            int cw = maxX - minX + 1;
            int ch = maxY - minY + 1;
            int side = Math.Max(cw, ch);
            int pad = (int)(outSize * 0.04);
            int drawArea = outSize - pad * 2;
            float scale = (float)drawArea / side;
            int dw = (int)Math.Round(cw * scale);
            int dh = (int)Math.Round(ch * scale);
            int oxDraw = (outSize - dw) / 2;
            int oyDraw = outSize - pad - dh;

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
    public static void ProcessBackdropPng(string srcPath, string dstPath, int outW, int outH) {
        using (var srcRaw = new Bitmap(srcPath))
        using (var output = new Bitmap(outW, outH, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(output)) {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            double srcAspect = (double)srcRaw.Width / srcRaw.Height;
            double dstAspect = (double)outW / outH;
            int sx = 0, sy = 0, sw = srcRaw.Width, sh = srcRaw.Height;
            if (srcAspect > dstAspect) {
                sw = (int)Math.Round(srcRaw.Height * dstAspect);
                sx = (srcRaw.Width - sw) / 2;
            } else {
                sh = (int)Math.Round(srcRaw.Width / dstAspect);
                sy = (srcRaw.Height - sh) / 2;
            }
            g.DrawImage(srcRaw, new Rectangle(0, 0, outW, outH), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
            output.Save(dstPath, ImageFormat.Png);
        }
    }
}
"@

Add-Type -TypeDefinition $csharp -ReferencedAssemblies System.Drawing

# 100% Authentic 6 City Club Heritage Carrom Boards
$boards = @(
  @{ prefix = "carrom_board_hinoki_classic"; out = "board_hinoki_maple.png" },
  @{ prefix = "carrom_v2_board_jaipur";      out = "board_kyoto_bamboo.png" },
  @{ prefix = "carrom_v2_board_mahogany";    out = "board_porcelain_studio.png" },
  @{ prefix = "carrom_v3_board_kolkata";     out = "board_kolkata_parlour.png" },
  @{ prefix = "carrom_v3_board_delhi";       out = "board_delhi_durbar.png" },
  @{ prefix = "carrom_v3_board_dubai";       out = "board_dubai_majlis.png" }
)

# Dark Heritage Club Lounge Backdrops & Angled 3D Hero Showcase
$lounge = @(
  @{ prefix = "carrom_v3_bg_club_walnut";       out = "bg_club_walnut_lounge.png"; w = 720; h = 1280 },
  @{ prefix = "carrom_v3_bg_royal_lounge";      out = "bg_royal_jaipur_lounge.png"; w = 720; h = 1280 },
  @{ prefix = "carrom_v3_hero_3d_angled_table"; out = "hero_carrom_club_angled.png"; w = 1024; h = 640 }
)

# 100% Authentic Carrom Pieces & Tournament Strikers
$pieces = @(
  @{ prefix = "carrom_piece_puck_white";        out = "piece_puck_white.png" },
  @{ prefix = "carrom_piece_puck_black";        out = "piece_puck_black.png" },
  @{ prefix = "carrom_piece_queen_crimson";     out = "piece_queen_crimson.png" },
  @{ prefix = "carrom_v2_striker_ivory_club";   out = "striker_cobalt_comet.png" },
  @{ prefix = "carrom_striker_jade";            out = "striker_kyoto_jade.png" },
  @{ prefix = "carrom_striker_crimson";         out = "striker_crimson_lotus.png" },
  @{ prefix = "carrom_striker_hinoki_brass";    out = "striker_hinoki_brass.png" },
  @{ prefix = "carrom_v2_striker_pearl_teak";   out = "striker_kintsugi_sovereign.png" },
  @{ prefix = "carrom_striker_obsidian";        out = "striker_obsidian_crown.png" }
)

# 100% Authentic Carrom Club Icons, Kit Boxes & Reaction Badges (ZERO Nonogram overlap!)
$icons = @(
  @{ prefix = "carrom_v2_icon_coin_club";       out = "icon_coin_gold.png" },
  @{ prefix = "carrom_v2_case_wood";            out = "icon_chest_bronze.png" },
  @{ prefix = "carrom_v2_case_brass";           out = "icon_chest_silver.png" },
  @{ prefix = "carrom_v2_case_maharaja";        out = "icon_chest_gold.png" },
  @{ prefix = "carrom_v2_case_grandmaster";     out = "icon_chest_emperor.png" },
  @{ prefix = "carrom_v2_icon_trophy_club";     out = "icon_trophy_arena.png" },
  @{ prefix = "carrom_v2_icon_streak_striker";  out = "icon_flame_streak.png" },
  @{ prefix = "carrom_v2_icon_queen_coin";      out = "icon_crown_queen.png" },
  @{ prefix = "carrom_v2_react_cut";            out = "icon_emote_nice.png" },
  @{ prefix = "carrom_v2_react_rebound";        out = "icon_emote_clutch.png" },
  @{ prefix = "carrom_v2_react_cover";          out = "icon_emote_queen.png" },
  @{ prefix = "carrom_v2_react_gg";             out = "icon_emote_gg.png" },
  @{ prefix = "carrom_v3_icon_club_crest";      out = "icon_club_crest.png" },
  @{ prefix = "carrom_v3_icon_pairs_2v2";       out = "icon_pairs_2v2.png" }
)

# 100% Authentic Carrom Club Champions (Rohan, Ananya, Kabir Ustad, Tara)
$chars = @(
  @{ prefix = "carrom_char_01_arjun_striker";   out = "char_01_arjun_striker.png" },
  @{ prefix = "carrom_char_02_meera_queen";     out = "char_02_meera_queen.png" },
  @{ prefix = "carrom_v2_char_kabir_ustad";     out = "char_03_kenji_master.png" },
  @{ prefix = "carrom_char_04_zara_blitz";      out = "char_04_zara_blitz.png" }
)

foreach ($b in $boards) {
  $src = Get-LatestArtifact $b.prefix
  $dst = Join-Path $BoardsDir $b.out
  [CarromClubAssetProcessor]::ProcessBoardFlushCropPng($src, $dst, 1024)
  Copy-Item -Force $dst (Join-Path $UnityBoardsDir $b.out)
  Write-Host "BOARD OK: $($b.out) <- $(Split-Path -Leaf $src)"
}

foreach ($p in $pieces) {
  $src = Get-LatestArtifact $p.prefix
  $dst = Join-Path $PiecesDir $p.out
  [CarromClubAssetProcessor]::ProcessIconToTransparentPng($src, $dst, 512, 0.02)
  Copy-Item -Force $dst (Join-Path $UnityPiecesDir $p.out)
  Write-Host "PIECE OK: $($p.out) <- $(Split-Path -Leaf $src)"
}

foreach ($ic in $icons) {
  $src = Get-LatestArtifact $ic.prefix
  $dst = Join-Path $IconsDir $ic.out
  [CarromClubAssetProcessor]::ProcessIconToTransparentPng($src, $dst, 512, 0.05)
  Copy-Item -Force $dst (Join-Path $UnityIconsDir $ic.out)
  Write-Host "ICON OK: $($ic.out) <- $(Split-Path -Leaf $src)"
}

foreach ($ch in $chars) {
  $src = Get-LatestArtifact $ch.prefix
  $dst = Join-Path $CharsDir $ch.out
  [CarromClubAssetProcessor]::ProcessCharacterToCutoutPng($src, $dst, 512)
  Copy-Item -Force $dst (Join-Path $UnityCharsDir $ch.out)
  Write-Host "CHAR OK: $($ch.out) <- $(Split-Path -Leaf $src)"
}

foreach ($lg in $lounge) {
  $src = Get-LatestArtifact $lg.prefix
  $dst = Join-Path $LoungeDir $lg.out
  [CarromClubAssetProcessor]::ProcessBackdropPng($src, $dst, $lg.w, $lg.h)
  Copy-Item -Force $dst (Join-Path $UnityLoungeDir $lg.out)
  Write-Host "LOUNGE OK: $($lg.out) <- $(Split-Path -Leaf $src)"
}

Write-Host "ALL 36 100% CARROM-NATIVE DARK HERITAGE CLUB 3D ASSETS PROCESSED & MIRRORED TO UNITY!"
