using System;
using System.IO;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Flagship 1080x1920 Studio Story Poster PNG Composer & Cross-Platform Native Share Bridge for InkClash.
    /// - Runtime GPU Path: Composites a true 1080x1920 Instagram/TikTok/Snapchat Story Poster via an isolated
    ///   offscreen Unity Canvas + orthographic RenderTexture Camera showcasing the player's actual 3D character cutout,
    ///   revealed full-color pixel artwork, INKCLASH gold brand crest, BSI score/percentile, Global Rank & ELO,
    ///   Solve Time, and CHALLENGE CODE: INK-XXXX.
    /// - Headless CPU Fallback: Produces a valid 1080x1920 PNG automatically under `-nographics` EditMode tests
    ///   or null-GPU contexts.
    /// - Native Share: Android FileProvider (`image/png` + `FLAG_GRANT_READ_URI_PERMISSION`), iOS native
    ///   `UIActivityViewController` (`InkClashNativeShare.mm`), and WebGL Web Share / PNG download (`InkClashWebBridge.jslib`).
    /// </summary>
    public class ViralShareCardRenderer : MonoBehaviour
    {
        public const int PosterWidth = 1080;
        public const int PosterHeight = 1920;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void InkClashCopyText(string text);
        [DllImport("__Internal")] private static extern void InkClashSharePngCard(string fileName, string base64Png, string shareText, int width, int height);
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void InkClashIosShareImageAndText(string imagePath, string text);
#endif

        [Header("Optional Serialized Studio Fonts (Auto-Loaded from Resources if Null)")]
        [SerializeField] private TMP_FontAsset displayFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private TMP_FontAsset monoFont;

        public string LastShareMessage { get; private set; } = string.Empty;
        public byte[] LastGeneratedPngBytes { get; private set; }
        public string LastSavedPngPath { get; private set; } = string.Empty;
        public int LastRenderedWidth { get; private set; }
        public int LastRenderedHeight { get; private set; }
        public bool LastUsedGpuCanvasComposer { get; private set; }

        public string BuildAndTriggerShare(
            string playerName,
            string characterName,
            int elo,
            BrainSpeedReport bsi,
            float solveSec,
            string puzzleTitle,
            string challengeRoomCode,
            CellMark[] solvedBoard = null,
            int boardSize = 5,
            string accentHex = "#2563EB",
            string characterId = "char_01_kitsune_hiro")
        {
            NonogramSoundStudio.Instance?.PlayShareSnap();
            string cleanCode = string.IsNullOrWhiteSpace(challengeRoomCode) ? "INK-48K9" : challengeRoomCode.Trim().ToUpperInvariant();
            string cleanTitle = string.IsNullOrWhiteSpace(puzzleTitle) ? "Kyoto Lantern" : puzzleTitle.Trim();
            string cleanPlayer = string.IsNullOrWhiteSpace(playerName) ? "Ink Master" : playerName.Trim();
            string cleanChar = string.IsNullOrWhiteSpace(characterName) ? "Kitsune Hiro" : characterName.Trim();

            string msg =
                $"InkClash Global Brain Speed: BSI {bsi.BsiScore} (Top {bsi.GlobalTopPercent:F1}% Worldwide · #{bsi.EstimatedGlobalRank:N0})!\n" +
                $"Solved \"{cleanTitle}\" in {solveSec:F1}s with {cleanChar} ({elo:N0} ELO).\n" +
                $"Think you're faster? Beat my time in Live Room {cleanCode} -> {InkClashBuildConfig.ProductionApiHost}/r/{cleanCode}";

            LastShareMessage = msg;
            LastUsedGpuCanvasComposer = false;

            byte[] png = null;
            if (Application.isPlaying && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                png = TryRenderOffscreenCanvasPosterPng(
                    cleanPlayer,
                    cleanChar,
                    characterId,
                    elo,
                    bsi,
                    solveSec,
                    cleanTitle,
                    cleanCode,
                    solvedBoard,
                    boardSize,
                    accentHex);
                if (png != null && png.Length > 2048)
                {
                    LastUsedGpuCanvasComposer = true;
                }
            }

            if (png == null || png.Length == 0)
            {
                png = RenderPosterPng(bsi.BsiScore, solvedBoard, boardSize, accentHex);
            }

            LastGeneratedPngBytes = png;
            LastRenderedWidth = PosterWidth;
            LastRenderedHeight = PosterHeight;

            string fileName = $"inkclash-story-{bsi.BsiScore}-{cleanCode}.png";

#if UNITY_WEBGL && !UNITY_EDITOR
            InkClashCopyText(msg);
            if (LastGeneratedPngBytes != null && LastGeneratedPngBytes.Length > 0)
            {
                InkClashSharePngCard(fileName, Convert.ToBase64String(LastGeneratedPngBytes), msg, PosterWidth, PosterHeight);
            }
#else
            GUIUtility.systemCopyBuffer = msg;
            try
            {
                if (LastGeneratedPngBytes != null && LastGeneratedPngBytes.Length > 0)
                {
                    string path = Path.Combine(Application.persistentDataPath, fileName);
                    File.WriteAllBytes(path, LastGeneratedPngBytes);
                    LastSavedPngPath = path;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash ViralShare] Local PNG save warning: {ex.Message}");
            }
#endif

            Debug.Log(
                $"[InkClash ViralShare] Generated {PosterWidth}x{PosterHeight} Story Poster PNG " +
                $"({(LastGeneratedPngBytes != null ? LastGeneratedPngBytes.Length : 0)} bytes, gpuCanvas={LastUsedGpuCanvasComposer}) & copied share text:\n{msg}");

#if UNITY_ANDROID && !UNITY_EDITOR
            ShareNativeAndroidFileProvider(LastSavedPngPath, msg);
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                InkClashIosShareImageAndText(LastSavedPngPath ?? string.Empty, msg);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash ViralShare] Native iOS share warning: {ex.Message}");
            }
#endif
            return msg;
        }

        /// <summary>
        /// Renders a crisp 1080x1920 Studio Story Poster via an isolated WorldSpace Unity Canvas +
        /// orthographic RenderTexture Camera compositing the player's actual 3D character cutout,
        /// revealed full-color pixel artwork, INKCLASH gold crest, BSI percentile, Global Rank/ELO,
        /// Solve Time, and CHALLENGE CODE banner.
        /// </summary>
        private byte[] TryRenderOffscreenCanvasPosterPng(
            string playerName,
            string characterName,
            string characterId,
            int elo,
            BrainSpeedReport bsi,
            float solveSec,
            string puzzleTitle,
            string challengeRoomCode,
            CellMark[] solvedBoard,
            int boardSize,
            string accentHex)
        {
            GameObject rigRoot = null;
            RenderTexture rt = null;
            Texture2D tex = null;
            RenderTexture prevActive = RenderTexture.active;

            try
            {
                var fDisplay = displayFont != null ? displayFont : Resources.Load<TMP_FontAsset>("Fonts/Outfit-Black SDF");
                var fBody = bodyFont != null ? bodyFont : Resources.Load<TMP_FontAsset>("Fonts/PlusJakartaSans-Bold SDF");
                var fMono = monoFont != null ? monoFont : Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF");
                var roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
                var crestSprite = Resources.Load<Sprite>("Art/Icons/icon_duel_crest");
                var charSprite = Resources.Load<Sprite>($"Art/Characters/{(string.IsNullOrEmpty(characterId) ? "char_01_kitsune_hiro" : characterId)}");
                if (charSprite == null) charSprite = Resources.Load<Sprite>("Art/Characters/char_01_kitsune_hiro");

                Color accent = ColorUtility.TryParseHtmlString(accentHex, out Color parsed) ? parsed : new Color(0.145f, 0.388f, 0.922f, 1f);
                Color deepNavy = new Color(0.055f, 0.095f, 0.215f, 1f);
                Color gold = new Color(0.985f, 0.785f, 0.220f, 1f);

                rigRoot = new GameObject("InkClashOffscreenStoryRig");
                rigRoot.transform.position = new Vector3(-6000f, -6000f, 0f);

                // Dedicated offscreen orthographic camera capturing exact 1080x1920 unit plane
                var camGo = new GameObject("StoryPosterCamera", typeof(Camera));
                camGo.transform.SetParent(rigRoot.transform, false);
                camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
                var cam = camGo.GetComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.orthographicSize = PosterHeight * 0.5f;
                cam.aspect = (float)PosterWidth / PosterHeight;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = deepNavy;
                cam.cullingMask = 1 << 5; // UI Layer only

                rt = RenderTexture.GetTemporary(PosterWidth, PosterHeight, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 1;
                cam.targetTexture = rt;

                var canvasGo = new GameObject("StoryPosterCanvas", typeof(RectTransform), typeof(Canvas));
                canvasGo.layer = 5;
                canvasGo.transform.SetParent(rigRoot.transform, false);
                canvasGo.transform.localPosition = new Vector3(0f, 0f, 5f);
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = cam;
                var canvasRt = canvasGo.GetComponent<RectTransform>();
                canvasRt.sizeDelta = new Vector2(PosterWidth, PosterHeight);
                canvasRt.localScale = Vector3.one;

                // Backdrop Card & 24K Gold Imperial Frame
                AddPosterBox(canvasRt, "OuterGoldFrame", new Vector2(0.025f, 0.018f), new Vector2(0.975f, 0.982f), gold, roundedSprite);
                AddPosterBox(canvasRt, "InnerCobaltCanvas", new Vector2(0.036f, 0.025f), new Vector2(0.964f, 0.975f), deepNavy, roundedSprite);
                AddPosterBox(canvasRt, "TopGlowBand", new Vector2(0.045f, 0.72f), new Vector2(0.955f, 0.965f), new Color(0.11f, 0.21f, 0.46f, 0.85f), roundedSprite);

                // Brand Crest + INKCLASH Gold Header
                if (crestSprite != null)
                {
                    var crestGo = AddPosterImage(canvasRt, "BrandCrest", new Vector2(0.08f, 0.875f), new Vector2(0.24f, 0.955f), crestSprite, Color.white);
                    crestGo.preserveAspect = true;
                }
                AddPosterTmp(canvasRt, "BrandTitle", "INKCLASH", 74, fDisplay, gold, TextAlignmentOptions.MidlineLeft, new Vector2(0.25f, 0.902f), new Vector2(0.93f, 0.958f));
                AddPosterTmp(canvasRt, "BrandTag", "GLOBAL LIVE LOGIC DUEL · STUDIO STORY CARD", 24, fMono, new Color(0.76f, 0.86f, 0.99f), TextAlignmentOptions.MidlineLeft, new Vector2(0.25f, 0.870f), new Vector2(0.93f, 0.905f));

                // Hero Showcase Panel: Player's Actual 3D Character Cutout + Revealed Pixel Artwork side-by-side!
                AddPosterBox(canvasRt, "ShowcaseCard", new Vector2(0.06f, 0.435f), new Vector2(0.94f, 0.850f), new Color(0.965f, 0.975f, 0.995f, 1f), roundedSprite);
                AddPosterBox(canvasRt, "HeroPedestalGlow", new Vector2(0.08f, 0.460f), new Vector2(0.50f, 0.825f), Color.Lerp(Color.white, accent, 0.16f), roundedSprite);
                if (charSprite != null)
                {
                    var chImg = AddPosterImage(canvasRt, "Character3DCutout", new Vector2(0.085f, 0.505f), new Vector2(0.495f, 0.820f), charSprite, Color.white);
                    chImg.preserveAspect = true;
                }
                AddPosterTmp(canvasRt, "CharName", characterName.ToUpperInvariant(), 30, fDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.462f), new Vector2(0.50f, 0.508f));

                // Revealed Full-Color Pixel Artwork Mosaic on Ceramic Pedestal
                AddPosterBox(canvasRt, "ArtFrame", new Vector2(0.525f, 0.505f), new Vector2(0.915f, 0.820f), new Color(0.88f, 0.91f, 0.96f, 1f), roundedSprite);
                BuildPosterPixelArtwork(canvasRt, solvedBoard, Math.Max(5, boardSize), accent, roundedSprite);
                AddPosterTmp(canvasRt, "ArtTitle", $"REVEALED: {puzzleTitle.ToUpperInvariant()}", 23, fMono, accent, TextAlignmentOptions.Center, new Vector2(0.52f, 0.462f), new Vector2(0.92f, 0.508f));

                // BSI Score & Worldwide Percentile Highlight Card
                AddPosterBox(canvasRt, "BsiBanner", new Vector2(0.06f, 0.285f), new Vector2(0.94f, 0.415f), new Color(0.09f, 0.16f, 0.34f, 1f), roundedSprite);
                AddPosterTmp(canvasRt, "BsiValue", $"BSI {bsi.BsiScore}  ·  TOP {bsi.GlobalTopPercent:F1}% WORLDWIDE", 42, fDisplay, gold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.352f), new Vector2(0.92f, 0.408f));
                AddPosterTmp(canvasRt, "BsiPlayer", $"{playerName.ToUpperInvariant()}  ·  {(string.IsNullOrEmpty(bsi.SpeedBadge) ? "GRANDMASTER PACE" : bsi.SpeedBadge.ToUpperInvariant())}", 24, fBody, Color.white, TextAlignmentOptions.Center, new Vector2(0.08f, 0.296f), new Vector2(0.92f, 0.348f));

                // Telemetry Trio: Global Rank · ELO · Solve Time
                AddPosterBox(canvasRt, "StatRank", new Vector2(0.06f, 0.178f), new Vector2(0.34f, 0.268f), new Color(0.11f, 0.19f, 0.38f, 1f), roundedSprite);
                AddPosterTmp(canvasRt, "StatRankLbl", "GLOBAL RANK", 19, fMono, new Color(0.68f, 0.78f, 0.94f), TextAlignmentOptions.Center, new Vector2(0.07f, 0.232f), new Vector2(0.33f, 0.262f));
                AddPosterTmp(canvasRt, "StatRankVal", $"#{bsi.EstimatedGlobalRank:N0}", 36, fMono, Color.white, TextAlignmentOptions.Center, new Vector2(0.07f, 0.184f), new Vector2(0.33f, 0.234f));

                AddPosterBox(canvasRt, "StatElo", new Vector2(0.36f, 0.178f), new Vector2(0.64f, 0.268f), new Color(0.11f, 0.19f, 0.38f, 1f), roundedSprite);
                AddPosterTmp(canvasRt, "StatEloLbl", "COMPETITIVE ELO", 19, fMono, new Color(0.68f, 0.78f, 0.94f), TextAlignmentOptions.Center, new Vector2(0.37f, 0.232f), new Vector2(0.63f, 0.262f));
                AddPosterTmp(canvasRt, "StatEloVal", $"{elo:N0}", 36, fMono, new Color(0.30f, 0.92f, 0.68f), TextAlignmentOptions.Center, new Vector2(0.37f, 0.184f), new Vector2(0.63f, 0.234f));

                AddPosterBox(canvasRt, "StatTime", new Vector2(0.66f, 0.178f), new Vector2(0.94f, 0.268f), new Color(0.11f, 0.19f, 0.38f, 1f), roundedSprite);
                AddPosterTmp(canvasRt, "StatTimeLbl", "SOLVE TIME", 19, fMono, new Color(0.68f, 0.78f, 0.94f), TextAlignmentOptions.Center, new Vector2(0.67f, 0.232f), new Vector2(0.93f, 0.262f));
                AddPosterTmp(canvasRt, "StatTimeVal", $"{solveSec:F1}s", 36, fMono, gold, TextAlignmentOptions.Center, new Vector2(0.67f, 0.184f), new Vector2(0.93f, 0.234f));

                // Challenge Code Call-To-Action Strip
                AddPosterBox(canvasRt, "ChallengeStrip", new Vector2(0.06f, 0.048f), new Vector2(0.94f, 0.158f), gold, roundedSprite);
                AddPosterTmp(canvasRt, "ChallengeCode", $"CHALLENGE CODE: {challengeRoomCode}", 44, fMono, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.098f), new Vector2(0.92f, 0.150f));
                AddPosterTmp(canvasRt, "ChallengeUrl", $"BEAT MY TIME LIVE -> NONOGRAM.EMPERORSMARTSOLUTIONS.COM/R/{challengeRoomCode}", 20, fBody, new Color(0.18f, 0.12f, 0.02f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.054f), new Vector2(0.92f, 0.096f));

                SetLayerRecursive(canvasGo, 5);
                Canvas.ForceUpdateCanvases();
                cam.Render();

                RenderTexture.active = rt;
                tex = new Texture2D(PosterWidth, PosterHeight, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, PosterWidth, PosterHeight), 0, 0);
                tex.Apply();

                // Verify GPU render actually drew non-uniform content (guards headless/software GL edge cases)
                Color corner = tex.GetPixel(40, 40);
                Color mid = tex.GetPixel(PosterWidth / 2, PosterHeight / 2);
                if (Mathf.Abs(corner.r - mid.r) + Mathf.Abs(corner.g - mid.g) + Mathf.Abs(corner.b - mid.b) < 0.01f)
                {
                    return null;
                }

                return tex.EncodeToPNG();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash ViralShare] Offscreen Canvas composer fallback to CPU renderer: {ex.Message}");
                return null;
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (tex != null) Destroy(tex);
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (rigRoot != null) Destroy(rigRoot);
            }
        }

        private static void BuildPosterPixelArtwork(RectTransform canvasRt, CellMark[] solvedBoard, int n, Color accent, Sprite roundedSprite)
        {
            // Keep pixel-art grid cells strictly 1:1 square on the 1080x1920 portrait canvas!
            float left = 0.545f;
            float right = 0.895f;
            float gridWidthPx = (right - left) * PosterWidth;
            float gridHeightNorm = gridWidthPx / PosterHeight;
            float centerY = 0.6625f;
            float bottom = centerY - gridHeightNorm * 0.5f;
            float top = centerY + gridHeightNorm * 0.5f;
            float cellW = (right - left) / n;
            float cellH = (top - bottom) / n;
            float padX = cellW * 0.08f;
            float padY = cellH * 0.08f;
            Color emptyCol = new Color(0.94f, 0.96f, 0.99f, 1f);

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    bool filled = solvedBoard != null && (r * n + c) < solvedBoard.Length
                        ? solvedBoard[r * n + c] == CellMark.InkFill
                        : ((r + c) % 2 == 0);
                    float x0 = left + c * cellW + padX;
                    float x1 = left + (c + 1) * cellW - padX;
                    float y1 = top - r * cellH - padY;
                    float y0 = top - (r + 1) * cellH + padY;
                    AddPosterBox(canvasRt, $"Px_{r}_{c}", new Vector2(x0, y0), new Vector2(x1, y1), filled ? accent : emptyCol, roundedSprite);
                }
            }
        }

        private static Image AddPosterBox(RectTransform parent, string name, Vector2 min, Vector2 max, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.raycastTarget = false;
            return img;
        }

        private static Image AddPosterImage(RectTransform parent, string name, Vector2 min, Vector2 max, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text AddPosterTmp(RectTransform parent, string name, string text, float size, TMP_FontAsset font, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableAutoSizing = false;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void ShareNativeAndroidFileProvider(string pngFilePath, string shareText)
        {
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intentObj = new AndroidJavaObject("android.content.Intent"))
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    intentObj.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                    intentObj.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), shareText);

                    bool attachedImage = false;
                    if (!string.IsNullOrEmpty(pngFilePath) && File.Exists(pngFilePath))
                    {
                        try
                        {
                            string pkgName = currentActivity.Call<string>("getPackageName");
                            string authority = pkgName + ".inkclash.fileprovider";
                            using (var fileObj = new AndroidJavaObject("java.io.File", pngFilePath))
                            using (var fpClass = new AndroidJavaClass("androidx.core.content.FileProvider"))
                            using (var uriObj = fpClass.CallStatic<AndroidJavaObject>("getUriForFile", currentActivity, authority, fileObj))
                            using (var clipDataClass = new AndroidJavaClass("android.content.ClipData"))
                            using (var clip = clipDataClass.CallStatic<AndroidJavaObject>("newRawUri", "InkClash Story Card", uriObj))
                            {
                                int grantRead = intentClass.GetStatic<int>("FLAG_GRANT_READ_URI_PERMISSION");
                                intentObj.Call<AndroidJavaObject>("setType", "image/png");
                                intentObj.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_STREAM"), uriObj);
                                intentObj.Call<AndroidJavaObject>("addFlags", grantRead);
                                intentObj.Call("setClipData", clip);
                                attachedImage = true;
                            }
                        }
                        catch (Exception fpEx)
                        {
                            Debug.LogWarning($"[InkClash ViralShare] Android FileProvider fallback to text share: {fpEx.Message}");
                        }
                    }

                    if (!attachedImage)
                    {
                        intentObj.Call<AndroidJavaObject>("setType", "text/plain");
                    }

                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intentObj, "Share your InkClash Brain Speed Card!"))
                    {
                        if (attachedImage)
                        {
                            chooser.Call<AndroidJavaObject>("addFlags", intentClass.GetStatic<int>("FLAG_GRANT_READ_URI_PERMISSION"));
                        }
                        currentActivity.Call("startActivity", chooser);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash ViralShare] Native Android intent warning: {ex.Message}");
            }
        }
#endif

        /// <summary>
        /// Pure CPU 1080x1920 Studio Story Poster PNG fallback (works identically in headless EditMode tests,
        /// CI runners without a GPU, and null-graphics environments).
        /// </summary>
        public static byte[] RenderPosterPng(int bsiScore, CellMark[] solvedBoard, int boardSize, string accentHex)
        {
            const int w = PosterWidth;
            const int h = PosterHeight;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            Color topCol = new Color(0.09f, 0.17f, 0.42f, 1f);
            Color botCol = new Color(0.03f, 0.06f, 0.14f, 1f);
            Color gold = new Color(0.98f, 0.78f, 0.22f, 1f);
            Color cardBg = new Color(0.96f, 0.98f, 1f, 1f);
            Color accent = ColorUtility.TryParseHtmlString(accentHex, out Color parsed) ? parsed : new Color(0.15f, 0.39f, 0.92f, 1f);
            Color trackBg = new Color(0.15f, 0.22f, 0.38f, 1f);
            Color emptyCell = new Color(0.89f, 0.92f, 0.97f, 1f);

            float bsiRatio = Mathf.Clamp01((bsiScore - 50f) / 150f);
            int n = Math.Max(5, boardSize);
            int gridBox = 720;
            int gridLeft = (w - gridBox) / 2;
            int gridBottom = 640;
            int cellStep = gridBox / n;
            int gridRight = gridLeft + cellStep * n;
            int gridTop = gridBottom + cellStep * n;

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color bg = Color.Lerp(botCol, topCol, ny);
                int rowOffset = y * w;

                bool inGoldBorderY = y >= 32 && y < h - 32;
                bool isGoldBandY = inGoldBorderY && (y < 46 || y >= h - 46);
                bool inPedestalY = y >= gridBottom - 44 && y < gridTop + 44;
                bool inGridY = y >= gridBottom && y < gridTop;
                bool inBsiBarY = y >= 350 && y < 436;
                bool inChallengeBannerY = y >= 110 && y < 270;

                int rowIdx = inGridY ? n - 1 - ((y - gridBottom) / cellStep) : 0;
                int ly = inGridY ? (y - gridBottom) % cellStep : 0;
                bool inPadY = ly >= 6 && ly < cellStep - 6;

                for (int x = 0; x < w; x++)
                {
                    Color c = bg;

                    if (inGoldBorderY && x >= 32 && x < w - 32 && (isGoldBandY || x < 46 || x >= w - 46))
                    {
                        c = gold;
                    }
                    else if (inPedestalY && x >= gridLeft - 44 && x < gridRight + 44)
                    {
                        c = cardBg;
                        if (inGridY && inPadY && x >= gridLeft && x < gridRight)
                        {
                            int colIdx = (x - gridLeft) / cellStep;
                            int lx = (x - gridLeft) % cellStep;
                            if (lx >= 6 && lx < cellStep - 6)
                            {
                                bool filled = solvedBoard != null && (rowIdx * n + colIdx) < solvedBoard.Length
                                    ? solvedBoard[rowIdx * n + colIdx] == CellMark.InkFill
                                    : ((rowIdx + colIdx) % 2 == 0);
                                c = filled ? accent : emptyCell;
                            }
                        }
                    }
                    else if (inBsiBarY && x >= 110 && x < w - 110)
                    {
                        float barU = (float)(x - 110) / (w - 220);
                        c = barU <= bsiRatio ? Color.Lerp(new Color(0.08f, 0.74f, 0.53f, 1f), gold, barU) : trackBg;
                    }
                    else if (inChallengeBannerY && x >= 110 && x < w - 110)
                    {
                        c = gold;
                    }

                    pixels[rowOffset + x] = (Color32)c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            if (Application.isPlaying) Destroy(tex);
            else DestroyImmediate(tex);
            return png;
        }
    }
}
