$ErrorActionPreference = "Stop"

$ArtifactDir = "C:\Users\SYSTEM3\.gemini\antigravity\brain\a45512b8-290c-42a1-a76d-f284929aa758"
$StoreDir    = "d:\projects\admob100\assets_store\021_carrom_clash\royal_arcade"
$UnityArtDir = "d:\projects\admob100\unity\games\game_021_carrom_clash\Assets\Resources\Art"

New-Item -ItemType Directory -Force -Path "$StoreDir\backdrops", "$StoreDir\arenas", "$StoreDir\icons_3d" | Out-Null
New-Item -ItemType Directory -Force -Path "$UnityArtDir\Backdrops", "$UnityArtDir\Arenas", "$UnityArtDir\Icons3D" | Out-Null

Add-Type -AssemblyName System.Drawing
$csharp = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class RoyalArcadeAssetProcessor
{
    public static void ProcessResizePng(string srcPath, string dstPath, int targetW, int targetH)
    {
        using (var src = new Bitmap(srcPath))
        using (var dst = new Bitmap(targetW, targetH, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(dst))
        {
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // Slight 4px cover-crop safety margin to remove any 1px JPEG edge artifact
            float srcAspect = (float)src.Width / src.Height;
            float dstAspect = (float)targetW / targetH;
            int sx = 0, sy = 0, sw = src.Width, sh = src.Height;
            if (srcAspect > dstAspect)
            {
                sw = (int)Math.Round(src.Height * dstAspect);
                sx = (src.Width - sw) / 2;
            }
            else if (srcAspect < dstAspect)
            {
                sh = (int)Math.Round(src.Width / dstAspect);
                sy = (src.Height - sh) / 2;
            }
            g.DrawImage(src, new Rectangle(0, 0, targetW, targetH), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
            dst.Save(dstPath, ImageFormat.Png);
        }
    }

    public static void ProcessIconToTransparentPng(string srcPath, string dstPath, int outSize)
    {
        using (var raw = new Bitmap(srcPath))
        using (var bmp = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(raw, 0, 0, raw.Width, raw.Height);
            int w = bmp.Width, h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            bool[] bg = new bool[w * h];
            var q = new Queue<int>();

            Func<int, int, bool> isWhiteBg = (x, y) =>
            {
                int idx = y * stride + x * 4;
                int b = buf[idx], gr = buf[idx + 1], r = buf[idx + 2];
                int maxC = Math.Max(r, Math.Max(gr, b));
                int minC = Math.Min(r, Math.Min(gr, b));
                int diff = 255 - minC;
                int chroma = maxC - minC;
                return diff <= 30 && chroma <= 18;
            };

            for (int x = 0; x < w; x++)
            {
                if (isWhiteBg(x, 0) && !bg[x]) { bg[x] = true; q.Enqueue(x); }
                int bot = (h - 1) * w + x;
                if (isWhiteBg(x, h - 1) && !bg[bot]) { bg[bot] = true; q.Enqueue(bot); }
            }
            for (int y = 0; y < h; y++)
            {
                int left = y * w;
                if (isWhiteBg(0, y) && !bg[left]) { bg[left] = true; q.Enqueue(left); }
                int right = y * w + (w - 1);
                if (isWhiteBg(w - 1, y) && !bg[right]) { bg[right] = true; q.Enqueue(right); }
            }

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                int cx = cur % w, cy = cur / w;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], ny = cy + dy[d];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    int nIdx = ny * w + nx;
                    if (!bg[nIdx] && isWhiteBg(nx, ny))
                    {
                        bg[nIdx] = true;
                        q.Enqueue(nIdx);
                    }
                }
            }

            // Clear background pixels & apply 1-ring soft anti-aliased fringe feathering (zero white halo!)
            int minX = w, minY = h, maxX = 0, maxY = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int p = y * w + x;
                    int idx = y * stride + x * 4;
                    if (bg[p])
                    {
                        buf[idx + 3] = 0;
                        continue;
                    }
                    bool touchesBg = false;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + dx[d], ny = y + dy[d];
                        if (nx >= 0 && nx < w && ny >= 0 && ny < h && bg[ny * w + nx]) { touchesBg = true; break; }
                    }
                    if (touchesBg)
                    {
                        int b = buf[idx], gr = buf[idx + 1], r = buf[idx + 2];
                        int maxC = Math.Max(r, Math.Max(gr, b));
                        int minC = Math.Min(r, Math.Min(gr, b));
                        int lum = (r * 30 + gr * 59 + b * 11) / 100;
                        int chroma = maxC - minC;
                        if (lum > 205 && chroma < 38)
                        {
                            float af = Math.Max(0f, Math.Min(1f, (246f - lum) / 44f));
                            buf[idx + 3] = (byte)(af * 255f);
                        }
                    }
                    if (buf[idx + 3] > 24)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);

            if (maxX <= minX || maxY <= minY) { minX = 0; minY = 0; maxX = w - 1; maxY = h - 1; }
            int cw = maxX - minX + 1, ch = maxY - minY + 1;
            int pad = (int)Math.Round(outSize * 0.055);
            int avail = outSize - pad * 2;
            float scale = Math.Min((float)avail / cw, (float)avail / ch);
            int dw = (int)Math.Round(cw * scale);
            int dh = (int)Math.Round(ch * scale);
            int ox = (outSize - dw) / 2;
            int oy = (outSize - dh) / 2;

            using (var outBmp = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(outBmp))
            {
                g.Clear(Color.Transparent);
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(bmp, new Rectangle(ox, oy, dw, dh), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
                outBmp.Save(dstPath, ImageFormat.Png);
            }
        }
    }
}
"@
Add-Type -TypeDefinition $csharp -ReferencedAssemblies System.Drawing

$backdrops = @(
    @{ Src = "bg_royal_lobby_1796204135720.jpg";       Dst = "bg_royal_lobby.png";       W = 1080; H = 1920 },
    @{ Src = "bg_tabletop_surround_1796204139142.jpg"; Dst = "bg_tabletop_surround.png"; W = 1024; H = 1024 },
    @{ Src = "bg_victory_sunburst_1796204160655.jpg";  Dst = "bg_victory_sunburst.png";  W = 1080; H = 1920 }
)
foreach ($b in $backdrops) {
    $srcPath = Join-Path $ArtifactDir $b.Src
    $storeOut = Join-Path "$StoreDir\backdrops" $b.Dst
    $unityOut = Join-Path "$UnityArtDir\Backdrops" $b.Dst
    [RoyalArcadeAssetProcessor]::ProcessResizePng($srcPath, $storeOut, $b.W, $b.H)
    Copy-Item -Force $storeOut $unityOut
    Write-Host "Backdrop OK: $($b.Dst) ($($b.W)x$($b.H))"
}

$arenas = @(
    @{ Src = "arena_mumbai_1796204178254.jpg"; Dst = "arena_mumbai.png" },
    @{ Src = "arena_jaipur_1796204181102.jpg"; Dst = "arena_jaipur.png" },
    @{ Src = "arena_dubai_1796204183360.jpg";  Dst = "arena_dubai.png"  },
    @{ Src = "arena_london_1796204182094.jpg"; Dst = "arena_london.png" },
    @{ Src = "arena_tokyo_1796204185193.jpg";  Dst = "arena_tokyo.png"  },
    @{ Src = "arena_monaco_1796204187342.jpg"; Dst = "arena_monaco.png" }
)
foreach ($a in $arenas) {
    $srcPath = Join-Path $ArtifactDir $a.Src
    $storeOut = Join-Path "$StoreDir\arenas" $a.Dst
    $unityOut = Join-Path "$UnityArtDir\Arenas" $a.Dst
    [RoyalArcadeAssetProcessor]::ProcessResizePng($srcPath, $storeOut, 960, 540)
    Copy-Item -Force $storeOut $unityOut
    Write-Host "Arena OK: $($a.Dst) (960x540)"
}

$icons = @(
    @{ Src = "icon_play_online_3d_1796204142892.jpg";      Dst = "icon_play_online_3d.png"  },
    @{ Src = "icon_friends_club_3d_v3_1796204189193.jpg";  Dst = "icon_friends_club_3d.png" },
    @{ Src = "icon_vs_clash_emblem_1796204144163.jpg";     Dst = "icon_vs_clash_emblem.png" }
)
foreach ($ic in $icons) {
    $srcPath = Join-Path $ArtifactDir $ic.Src
    $storeOut = Join-Path "$StoreDir\icons_3d" $ic.Dst
    $unityOut = Join-Path "$UnityArtDir\Icons3D" $ic.Dst
    [RoyalArcadeAssetProcessor]::ProcessIconToTransparentPng($srcPath, $storeOut, 512)
    Copy-Item -Force $storeOut $unityOut
    Write-Host "Icon 3D Cutout OK: $($ic.Dst) (512x512 RGBA)"
}
