Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = "Stop"

$ArtifactDir = "C:\Users\SYSTEM3\.gemini\antigravity\brain\2203f5bc-ec72-40c5-883b-216bace57047"

$CarromStoreIcons = "d:\projects\admob100\assets_store\021_carrom_clash\icons_3d"
$CarromUnityIcons = "d:\projects\admob100\unity\games\game_021_carrom_clash\Assets\Resources\Art\Icons3D"

$NonoStoreIcons = "d:\projects\admob100\assets_store\001_nonogram_studio_offline\icons_3d"
$NonoUnityIcons = "d:\projects\admob100\unity\games\game_001_nonogram_duel_studio\Assets\Resources\Art\Icons"

New-Item -ItemType Directory -Force -Path $CarromStoreIcons, $CarromUnityIcons, $NonoStoreIcons, $NonoUnityIcons | Out-Null

$csharp = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class EssHookIconProcessor {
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
                if (maxDiff <= 30 && chroma <= 20) {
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
                            if (lum > 205 && chroma < 38) {
                                double alphaF = Math.Max(0.0, Math.Min(1.0, (246.0 - lum) / 44.0));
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
}
"@

Add-Type -TypeDefinition $csharp -ReferencedAssemblies System.Drawing

function Find-Artifact([string[]]$prefixes) {
  foreach ($p in $prefixes) {
    $m = Get-ChildItem -Path $ArtifactDir -File | Where-Object {
      $_.Name -match "^$([regex]::Escape($p))(_v\d+)?_\d+\.(jpg|png)$"
    } | Sort-Object Name -Descending
    if ($m.Count -gt 0) { return $m[0].FullName }
  }
  throw "Missing artifact for prefixes: $($prefixes -join ', ')"
}

$carromIcons = @(
  @{ prefixes = @("carrom_v4_icon_lucky_spinner_brass", "icon_lucky_spinner_brass"); out = "icon_lucky_spinner_brass.png" },
  @{ prefixes = @("carrom_v4_icon_coin_bucket_walnut",  "icon_coin_bucket_walnut");  out = "icon_coin_bucket_walnut.png" },
  @{ prefixes = @("carrom_v4_icon_golden_key_heritage", "icon_golden_key_heritage"); out = "icon_golden_key_heritage.png" },
  @{ prefixes = @("carrom_v4_icon_social_chat_brass",   "icon_social_chat_brass");   out = "icon_social_chat_brass.png" },
  @{ prefixes = @("carrom_v4_icon_offline_passplay",    "icon_offline_passplay");    out = "icon_offline_passplay.png" }
)

$nonoIcons = @(
  @{ prefixes = @("nonogram_v4_icon_lucky_spinner_kyoto", "icon_lucky_spinner_kyoto"); out = "icon_lucky_spinner_kyoto.png" },
  @{ prefixes = @("nonogram_v4_icon_coin_bucket_lacquer", "icon_coin_bucket_lacquer"); out = "icon_coin_bucket_lacquer.png" },
  @{ prefixes = @("nonogram_v4_icon_golden_key_kyoto",    "icon_golden_key_kyoto");    out = "icon_golden_key_kyoto.png" },
  @{ prefixes = @("nonogram_v4_icon_offline_dojo",        "icon_offline_dojo");        out = "icon_offline_dojo.png" }
)

foreach ($ic in $carromIcons) {
  $src = Find-Artifact $ic.prefixes
  $dst = Join-Path $CarromStoreIcons $ic.out
  [EssHookIconProcessor]::ProcessIconToTransparentPng($src, $dst, 512, 0.05)
  Copy-Item -Force $dst (Join-Path $CarromUnityIcons $ic.out)
  Write-Host "CARROM ICON OK: $($ic.out) <- $(Split-Path -Leaf $src)"
}

foreach ($ic in $nonoIcons) {
  $src = Find-Artifact $ic.prefixes
  $dst = Join-Path $NonoStoreIcons $ic.out
  [EssHookIconProcessor]::ProcessIconToTransparentPng($src, $dst, 512, 0.05)
  Copy-Item -Force $dst (Join-Path $NonoUnityIcons $ic.out)
  Write-Host "NONOGRAM ICON OK: $($ic.out) <- $(Split-Path -Leaf $src)"
}
Write-Host "ALL 9 NEW ESS HOOK & SOCIAL 3D PBR PNG ICONS PROCESSED & MIRRORED!"
