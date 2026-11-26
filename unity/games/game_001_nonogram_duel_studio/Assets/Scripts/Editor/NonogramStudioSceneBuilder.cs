using System.IO;
using Emperor.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Flagship One-Click & CLI Scene + TMP SDF + Custom URP Shader Material Builder for InkClash (Unity 6.3 LTS).
    /// Bakes genuine Outfit-Black, PlusJakartaSans-Bold, and JetBrainsMono-Bold TMP SDF font assets,
    /// builds serialized Emperor/UI/StudioGradientCard & RadialAuraRays materials, imports all 20 neural-cutout
    /// transparent 3D Ink Masters + 10 3D icons + 4 3D tiles + 30 mastered WAV cues, and constructs all 10
    /// Apple Arcade screens in `Assets/Scenes/NonogramDuelStudio.unity` with StandaloneInputModule + serialized Buttons.
    /// </summary>
    public static class NonogramStudioSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";
        private const string RoundedSpritePath = "Assets/Resources/Art/UI/RoundedCard.png";
        private const string SoftShadowPath = "Assets/Resources/Art/UI/SoftOvalShadow.png";

        private static Sprite _roundedSprite;
        private static Sprite _softShadowSprite;
        private static Material _auraGoldMat;
        private static Material _auraBlueMat;
        private static TMP_FontAsset _fontDisplay;
        private static TMP_FontAsset _fontBody;
        private static TMP_FontAsset _fontMono;

        [MenuItem("Emperor/Build InkClash 10-Screen Flagship Scene")]
        public static void BuildFullGameScene()
        {
            SyncArtAndAudioIntoResources();
            GenerateUiHelperSprites();
            ConfigureSpriteAndAudioImporters();
            BuildCustomUiMaterials();
            BakeStudioTmpFonts();
            ConfigureAndroidPlayerSettings();

            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
            _softShadowSprite = Resources.Load<Sprite>("Art/UI/SoftOvalShadow");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera (Porcelain Alabaster #F6F7FA) + AudioListener
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.965f, 0.969f, 0.980f, 1f);
            cam.orthographic = true;
            camGo.tag = "MainCamera";

            // 2. EventSystem with StandaloneInputModule (bulletproof WebGL iPhone Safari touch + Desktop + Android)
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            esGo.GetComponent<EventSystem>().sendNavigationEvents = false;

            // 3. Systems (30-Cue Brand Sound Studio, AWS LiveOps Client, Viral Share Card, WebSocket, Zero-Banner AdMob)
            new GameObject("EmperorSystems",
                typeof(NonogramSoundStudio),
                typeof(AwsLiveClient),
                typeof(ViralShareCardRenderer),
                typeof(LiveDuelWebSocketClient),
                typeof(AdMobManager));

            // 4. Portrait 1080x1920 Studio Canvas
            var canvasGo = new GameObject("InkClashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var app = canvasGo.AddComponent<NonogramStudioApp>();

            // Build all 10 flagship Apple Arcade screens
            BuildLobbyScreen(canvasGo.transform, app);
            BuildGameplayScreen(canvasGo.transform, app);
            BuildSagaMapScreen(canvasGo.transform, app);
            BuildRosterScreen(canvasGo.transform, app);
            BuildLeaderboardScreen(canvasGo.transform, app);
            BuildFriendRoomScreen(canvasGo.transform, app);
            BuildClashOverlay(canvasGo.transform, app);
            BuildVictoryOverlay(canvasGo.transform, app);
            BuildDailyRewardsModal(canvasGo.transform, app);
            BuildProfileAuthModal(canvasGo.transform, app);

            // Pooled VFX Overlay on top of all screens
            var vfxGo = new GameObject("VfxParticleOverlay", typeof(RectTransform), typeof(PooledUiParticleSystem));
            vfxGo.transform.SetParent(canvasGo.transform, false);
            Stretch(vfxGo.GetComponent<RectTransform>());

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[InkClash] Built 10-Screen Apple Arcade Unity 6.3 Scene at {ScenePath} with TMP SDF fonts, URP shaders, 20 neural 3D cutouts & 30 brand SFX!");
        }

        private static void BuildCustomUiMaterials()
        {
            Directory.CreateDirectory("Assets/Resources/Materials");

            Shader cardShader = Shader.Find("Emperor/UI/StudioGradientCard");
            if (cardShader != null)
            {
                const string matPath = "Assets/Resources/Materials/EmperorStudioCardBase.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath) ?? new Material(cardShader);
                mat.shader = cardShader;
                if (AssetDatabase.LoadAssetAtPath<Material>(matPath) == null) AssetDatabase.CreateAsset(mat, matPath);
                EditorUtility.SetDirty(mat);
            }

            Shader auraShader = Shader.Find("Emperor/UI/RadialAuraRays");
            if (auraShader != null)
            {
                const string goldPath = "Assets/Resources/Materials/EmperorAuraGold.mat";
                _auraGoldMat = AssetDatabase.LoadAssetAtPath<Material>(goldPath) ?? new Material(auraShader);
                _auraGoldMat.shader = auraShader;
                _auraGoldMat.SetColor("_Color", new Color(0.98f, 0.78f, 0.24f, 0.65f));
                _auraGoldMat.SetFloat("_RayCount", 14f);
                _auraGoldMat.SetFloat("_SpinSpeed", 0.35f);
                if (AssetDatabase.LoadAssetAtPath<Material>(goldPath) == null) AssetDatabase.CreateAsset(_auraGoldMat, goldPath);
                EditorUtility.SetDirty(_auraGoldMat);

                const string bluePath = "Assets/Resources/Materials/EmperorAuraBlue.mat";
                _auraBlueMat = AssetDatabase.LoadAssetAtPath<Material>(bluePath) ?? new Material(auraShader);
                _auraBlueMat.shader = auraShader;
                _auraBlueMat.SetColor("_Color", new Color(0.28f, 0.56f, 1.0f, 0.55f));
                _auraBlueMat.SetFloat("_RayCount", 12f);
                _auraBlueMat.SetFloat("_SpinSpeed", 0.28f);
                if (AssetDatabase.LoadAssetAtPath<Material>(bluePath) == null) AssetDatabase.CreateAsset(_auraBlueMat, bluePath);
                EditorUtility.SetDirty(_auraBlueMat);
            }
            AssetDatabase.SaveAssets();
        }

        private static void BakeStudioTmpFonts()
        {
            Directory.CreateDirectory("Assets/Resources/Fonts");
            _fontDisplay = BakeSingleTmpFont("Assets/Fonts/Outfit-Black.ttf", "Assets/Resources/Fonts/Outfit-Black SDF.asset");
            _fontBody = BakeSingleTmpFont("Assets/Fonts/PlusJakartaSans-Bold.ttf", "Assets/Resources/Fonts/PlusJakartaSans-Bold SDF.asset");
            _fontMono = BakeSingleTmpFont("Assets/Fonts/JetBrainsMono-Bold.ttf", "Assets/Resources/Fonts/JetBrainsMono-Bold SDF.asset");
        }

        private static TMP_FontAsset BakeSingleTmpFont(string ttfPath, string outAssetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null) return existing;

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning($"[InkClash] Source TTF not found at {ttfPath}, falling back.");
                return TMP_Settings.defaultFontAsset;
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(outAssetPath);
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            const string ascii = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !@#$%^&*()-_=+[]{}|;:'\",.<>?/\\~`—·×•";
            fontAsset.TryAddCharacters(ascii, out _);

            AssetDatabase.CreateAsset(fontAsset, outAssetPath);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = Path.GetFileNameWithoutExtension(outAssetPath) + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = Path.GetFileNameWithoutExtension(outAssetPath) + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath);
        }

        private static void GenerateUiHelperSprites()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RoundedSpritePath)!);

            // 1. 9-slice Rounded Card fallback sprite
            const int size = 128;
            const float radius = 28f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius)));
                    float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(RoundedSpritePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(RoundedSpritePath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.spriteBorder = new Vector4(30f, 30f, 30f, 30f);
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }

            // 2. Soft Elliptical Ground Shadow Sprite (placed under jumping characters!)
            var shTex = new Texture2D(128, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float nx = (x + 0.5f - 64f) / 60f;
                    float ny = (y + 0.5f - 32f) / 28f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 0.42f;
                    shTex.SetPixel(x, y, new Color(0.06f, 0.10f, 0.22f, a));
                }
            }
            shTex.Apply();
            File.WriteAllBytes(SoftShadowPath, shTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(shTex);
            AssetDatabase.ImportAsset(SoftShadowPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(SoftShadowPath) is TextureImporter sti)
            {
                sti.textureType = TextureImporterType.Sprite;
                sti.spriteImportMode = SpriteImportMode.Single;
                sti.mipmapEnabled = false;
                sti.alphaIsTransparency = true;
                sti.SaveAndReimport();
            }
        }

        private static void SyncArtAndAudioIntoResources()
        {
            CopyFolder("Assets/Art/Icons", "Assets/Resources/Art/Icons", "*.png");
            CopyFolder("Assets/Art/Tiles", "Assets/Resources/Art/Tiles", "*.png");
            CopyFolder("Assets/Art/Characters", "Assets/Resources/Art/Characters", "*.png");
            CopyFolder("Assets/Audio", "Assets/Resources/Audio", "*.wav");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CopyFolder(string srcRel, string dstRel, string pattern)
        {
            if (!Directory.Exists(srcRel)) return;
            Directory.CreateDirectory(dstRel);
            foreach (string file in Directory.GetFiles(srcRel, pattern))
            {
                File.Copy(file, Path.Combine(dstRel, Path.GetFileName(file)), overwrite: true);
            }
        }

        private static void ConfigureSpriteAndAudioImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("RoundedCard.png") || path.EndsWith("SoftOvalShadow.png")) continue;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.maxTextureSize = 512;
                    ti.SaveAndReimport();
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter ai)
                {
                    ai.forceToMono = true;
                    var s = ai.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                    ai.defaultSampleSettings = s;
                    ai.SaveAndReimport();
                }
            }
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "InkClash";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.emperorsmartsolutions.nonogramduelstudio");
            PlayerSettings.bundleVersion = "2.1.0";
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        }

        // =========================================================================
        // 01. HOME BATTLE HUB (LIVING JUMPING/SPEAKING 3D HERO + APPLE ARCADE UI)
        // =========================================================================
        private static void BuildLobbyScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "01_Home_Battle_Hub", new Color(0.953f, 0.965f, 0.988f));
            app.lobbyScreen = root;

            // Top Cluster 1: Profile + Level + ELO + Coins
            var topBar = CreateStudioCard(root.transform, "TopHud", new Vector2(0.04f, 0.905f), new Vector2(0.96f, 0.968f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.84f, 0.89f, 0.96f), 0.28f, 0f, Color.clear);

            app.profileAuthButton = CreateStudioButton(topBar.transform, "AuthPill", "SIGN IN",
                new Color(0.145f, 0.388f, 0.922f), new Color(0.11f, 0.30f, 0.78f), new Color(0.08f, 0.21f, 0.58f),
                Color.white, 20, _fontDisplay, new Vector2(0.02f, 0.14f), new Vector2(0.22f, 0.86f), 0.32f, 0.14f, 0f);
            app.lobbyAuthBadgeText = app.profileAuthButton.GetComponentInChildren<TMP_Text>();

            app.lobbyLevelText = CreateTmp(topBar.transform, "Lv", "LV 6", 24, _fontMono, new Color(0.02f, 0.59f, 0.41f), TextAlignmentOptions.Center, new Vector2(0.23f, 0f), new Vector2(0.35f, 1f));

            AddIcon(topBar.transform, "Trophy", "Art/Icons/icon_trophy_arena", new Vector2(0.35f, 0.15f), new Vector2(0.42f, 0.85f));
            app.lobbyEloText = CreateTmp(topBar.transform, "Elo", "1,240", 26, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.MidlineLeft, new Vector2(0.42f, 0f), new Vector2(0.57f, 1f));

            AddIcon(topBar.transform, "Flame", "Art/Icons/icon_flame_aura", new Vector2(0.57f, 0.15f), new Vector2(0.63f, 0.85f));
            app.lobbyStreakText = CreateTmp(topBar.transform, "Streak", "3", 26, _fontMono, new Color(0.94f, 0.25f, 0.37f), TextAlignmentOptions.MidlineLeft, new Vector2(0.63f, 0f), new Vector2(0.70f, 1f));

            AddIcon(topBar.transform, "Coin", "Art/Icons/icon_coin_gold", new Vector2(0.70f, 0.15f), new Vector2(0.77f, 0.85f));
            app.lobbyCoinsText = CreateTmp(topBar.transform, "Coins", "480", 26, _fontMono, new Color(0.76f, 0.42f, 0.02f), TextAlignmentOptions.MidlineLeft, new Vector2(0.77f, 0f), new Vector2(0.98f, 1f));

            // Hero Ceramic Showcase Pedestal Card
            var heroCard = CreateStudioCard(root.transform, "HeroDuelStage", new Vector2(0.04f, 0.435f), new Vector2(0.96f, 0.890f),
                Color.white, new Color(0.91f, 0.94f, 1f), new Color(0.80f, 0.86f, 0.95f), 0.08f, 0.025f, new Color(0.80f, 0.85f, 0.94f));

            // Brand Header + Daily Gift Pulse Button
            CreateTmp(heroCard.transform, "BrandLogo", "INKCLASH", 44, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.MidlineLeft, new Vector2(0.05f, 0.86f), new Vector2(0.62f, 0.97f));
            CreateTmp(heroCard.transform, "BrandSub", "GLOBAL LIVE LOGIC ARENA", 18, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.MidlineLeft, new Vector2(0.05f, 0.81f), new Vector2(0.65f, 0.88f));

            app.dailyGiftButton = CreateStudioButton(heroCard.transform, "DailyGiftBtn", "DAY 1!",
                new Color(0.99f, 0.78f, 0.18f), new Color(0.95f, 0.56f, 0.04f), new Color(0.72f, 0.34f, 0.02f),
                new Color(0.24f, 0.10f, 0.01f), 24, _fontDisplay, new Vector2(0.69f, 0.83f), new Vector2(0.95f, 0.96f), 0.24f, 0.14f, 1.1f);
            app.lobbyDailyBadgeText = app.dailyGiftButton.GetComponentInChildren<TMP_Text>();

            // Living 3D Jumping/Speaking Hero Stage Actor (Tappable!)
            app.lobbyHeroActor = CreateLivingCharacterStage(heroCard.transform, "LobbyHeroActor", new Vector2(0.14f, 0.34f), new Vector2(0.86f, 0.82f), _auraGoldMat, out Button heroTapBtn);
            app.lobbyHeroTapButton = heroTapBtn;

            app.lobbyHeroName = CreateTmp(heroCard.transform, "HeroName", "Kitsune Hiro", 40, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.35f));
            app.lobbyHeroTitle = CreateTmp(heroCard.transform, "HeroSub", "Paper-Fold Fox  ·  BSI 138 (TOP 3.1%)", 22, _fontBody, new Color(0.32f, 0.40f, 0.54f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.19f), new Vector2(0.95f, 0.26f));

            // Signature Royal Cobalt 3D Beveled Hero CTA with Animated Sheen Sweep!
            app.play5x5Button = CreateStudioButton(heroCard.transform, "Play1v1Btn", "PLAY LIVE 1v1 DUEL",
                new Color(0.26f, 0.55f, 0.99f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 34, _fontDisplay, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.175f), 0.24f, 0.16f, 1.0f, "Art/Icons/icon_duel_crest");

            // 2x2 Tactile Core Modes Grid (Saga World Map, Friend Room Code, Global Ranks, 20 Ink Masters)
            app.sagaMapButton = CreateStudioButton(root.transform, "SagaMapBtn", "SAGA WORLD MAP",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 26, _fontDisplay, new Vector2(0.04f, 0.325f), new Vector2(0.485f, 0.415f), 0.20f, 0.15f, 0f);

            app.friendRoomButton = CreateStudioButton(root.transform, "FriendRoomBtn", "ROOM CODE RACE",
                new Color(0.55f, 0.36f, 0.96f), new Color(0.42f, 0.19f, 0.85f), new Color(0.28f, 0.11f, 0.62f),
                Color.white, 26, _fontDisplay, new Vector2(0.515f, 0.325f), new Vector2(0.96f, 0.415f), 0.20f, 0.15f, 0f);

            app.leaderboardButton = CreateStudioButton(root.transform, "GlobalLbBtn", "GLOBAL RANKS",
                new Color(0.99f, 0.72f, 0.15f), new Color(0.92f, 0.52f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 26, _fontDisplay, new Vector2(0.04f, 0.215f), new Vector2(0.485f, 0.305f), 0.20f, 0.15f, 0f, "Art/Icons/icon_trophy_arena");

            app.rosterButton = CreateStudioButton(root.transform, "RosterBtn", "20 INK MASTERS",
                Color.white, new Color(0.93f, 0.95f, 0.99f), new Color(0.76f, 0.82f, 0.91f),
                new Color(0.06f, 0.09f, 0.16f), 25, _fontDisplay, new Vector2(0.515f, 0.215f), new Vector2(0.96f, 0.305f), 0.20f, 0.15f, 0f, "Art/Icons/icon_crown_kintsugi");

            // 4-Slot Win Chest Golden Dock
            app.winChestButton = CreateStudioButton(root.transform, "WinChestBtn", "EMPEROR CHEST READY — TAP TO OPEN!",
                new Color(1f, 0.96f, 0.82f), new Color(0.99f, 0.88f, 0.56f), new Color(0.84f, 0.56f, 0.14f),
                new Color(0.45f, 0.20f, 0.03f), 24, _fontDisplay, new Vector2(0.04f, 0.105f), new Vector2(0.96f, 0.195f), 0.22f, 0.15f, 0.8f, "Art/Icons/icon_chest_emperor");
            app.lobbyChestStatusText = app.winChestButton.GetComponentInChildren<TMP_Text>();

            // Toast notification banner at bottom
            var toastCard = CreateStudioCard(root.transform, "LobbyToast", new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.085f),
                new Color(0.08f, 0.12f, 0.22f), new Color(0.05f, 0.08f, 0.15f), new Color(0.24f, 0.52f, 0.98f), 0.34f, 0f, Color.clear);
            app.lobbyToastText = CreateTmp(toastCard.transform, "ToastTxt", "Tap Kitsune Hiro to hear him jump & speak!", 21, _fontBody, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
        }

        // =========================================================================
        // 02. FIXED FULL-BLEED CENTERED BOTH-WAY COUNTER-SCROLLING VS CLASH STAGE
        // =========================================================================
        private static void BuildClashOverlay(Transform parent, NonogramStudioApp app)
        {
            var root = CreateStudioCard(parent, "02_BothWay_VS_Clash_Stage", Vector2.zero, Vector2.one,
                new Color(0.11f, 0.20f, 0.44f), new Color(0.04f, 0.06f, 0.12f), Color.clear, 0f, 0f, Color.clear);
            app.duelClashOverlay = root;
            app.clashShakeRoot = root.GetComponent<RectTransform>();

            // Rotating Golden Esports Spotlight behind Center
            var auraGo = CreateRect(root.transform, "ClashAura", new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.80f), Color.white);
            var auraImg = auraGo.GetComponent<Image>();
            auraImg.material = _auraGoldMat;
            auraImg.raycastTarget = false;

            app.clashTitleText = CreateTmp(root.transform, "ClashTitle", "LOCKING INK MASTERS...", 44, _fontDisplay, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0.875f), new Vector2(0.96f, 0.955f));
            app.clashSubTitleText = CreateTmp(root.transform, "ClashSub", "FIRST TO SOLVE WINS · LIVE GLOBAL SKILL MATCH", 22, _fontMono, new Color(0.98f, 0.80f, 0.26f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.875f));

            // Full-Height Left & Right Frosted Esports Reels (Zero dead space!)
            var leftWin = CreateStudioCard(root.transform, "LeftReelWindow", new Vector2(0.035f, 0.12f), new Vector2(0.485f, 0.81f),
                new Color(0.09f, 0.17f, 0.36f, 0.90f), new Color(0.05f, 0.09f, 0.20f, 0.96f), new Color(0.24f, 0.52f, 0.98f, 0.85f), 0.06f, 0f, Color.clear);
            leftWin.AddComponent<RectMask2D>();
            var lTrack = new GameObject("LeftTrack", typeof(RectTransform));
            lTrack.transform.SetParent(leftWin.transform, false);
            var lrt = lTrack.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 0.5f); lrt.anchorMax = new Vector2(0.5f, 0.5f);
            app.leftReelTrack = lrt;

            var rightWin = CreateStudioCard(root.transform, "RightReelWindow", new Vector2(0.515f, 0.12f), new Vector2(0.965f, 0.81f),
                new Color(0.32f, 0.08f, 0.16f, 0.90f), new Color(0.14f, 0.04f, 0.09f, 0.96f), new Color(0.96f, 0.25f, 0.38f, 0.85f), 0.06f, 0f, Color.clear);
            rightWin.AddComponent<RectMask2D>();
            var rTrack = new GameObject("RightTrack", typeof(RectTransform));
            rTrack.transform.SetParent(rightWin.transform, false);
            var rrt = rTrack.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
            app.rightReelTrack = rrt;

            // Center Target Lock Highlight Bar
            var lockBar = CreateStudioCard(root.transform, "CenterLockFrame", new Vector2(0.02f, 0.38f), new Vector2(0.98f, 0.55f),
                new Color(1f, 1f, 1f, 0.04f), new Color(1f, 1f, 1f, 0.01f), new Color(0.98f, 0.80f, 0.24f, 0.85f), 0.14f, 0f, Color.clear);
            lockBar.GetComponent<Image>().raycastTarget = false;

            var vsGo = CreateRect(root.transform, "VSCrestBadge", new Vector2(0.35f, 0.37f), new Vector2(0.65f, 0.56f), Color.white);
            var vsImg = vsGo.GetComponent<Image>();
            vsImg.sprite = Resources.Load<Sprite>("Art/Icons/icon_duel_crest");
            vsImg.preserveAspect = true;
            vsImg.raycastTarget = false;
            app.vsCrestBadge = vsGo.GetComponent<RectTransform>();

            CreateTmp(root.transform, "FooterHint", "YOU (BLUE)  vs  LIVE CHALLENGER (CORAL)", 22, _fontMono, new Color(0.75f, 0.83f, 0.96f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.10f));
        }

        // =========================================================================
        // 03. LIVE 1v1 & CURATED PIXEL-ART BOARD (ZERO BANNER AD + EMOTES + SIDEKICK)
        // =========================================================================
        private static void BuildGameplayScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "03_Live_1v1_Nonogram_Board", new Color(0.953f, 0.965f, 0.988f));
            app.gameplayScreen = root;

            var hud = CreateStudioCard(root.transform, "DuelHud", new Vector2(0.04f, 0.845f), new Vector2(0.96f, 0.965f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.82f, 0.87f, 0.95f), 0.16f, 0.04f, new Color(0.84f, 0.88f, 0.94f));

            var pAv = CreateRect(hud.transform, "PlayerAv", new Vector2(0.02f, 0.26f), new Vector2(0.17f, 0.94f), Color.white);
            app.hudPlayerAvatar = pAv.GetComponent<Image>(); app.hudPlayerAvatar.preserveAspect = true; app.hudPlayerAvatar.raycastTarget = false;
            app.hudPlayerPctText = CreateTmp(hud.transform, "PlayerPct", "0%", 36, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.MidlineLeft, new Vector2(0.18f, 0.30f), new Vector2(0.36f, 0.92f));

            app.hudTimerText = CreateTmp(hud.transform, "Timer", "01:15", 42, _fontMono, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.36f, 0.38f), new Vector2(0.64f, 0.94f));
            app.hudDifficultyBadgeText = CreateTmp(hud.transform, "DiffBadge", "KYOTO LANTERN · NOVICE", 17, _fontMono, new Color(0.38f, 0.45f, 0.58f), TextAlignmentOptions.Center, new Vector2(0.26f, 0.22f), new Vector2(0.74f, 0.40f));

            var rAv = CreateRect(hud.transform, "RivalAv", new Vector2(0.83f, 0.26f), new Vector2(0.98f, 0.94f), Color.white);
            app.hudRivalAvatar = rAv.GetComponent<Image>(); app.hudRivalAvatar.preserveAspect = true; app.hudRivalAvatar.raycastTarget = false;
            app.rivalHudTarget = rAv.GetComponent<RectTransform>();
            app.hudRivalPctText = CreateTmp(hud.transform, "RivalPct", "0%", 36, _fontMono, new Color(0.94f, 0.25f, 0.37f), TextAlignmentOptions.MidlineRight, new Vector2(0.64f, 0.30f), new Vector2(0.82f, 0.92f));

            var tugTrack = CreateStudioCard(hud.transform, "TugTrack", new Vector2(0.03f, 0.07f), new Vector2(0.97f, 0.19f),
                new Color(0.96f, 0.25f, 0.37f), new Color(0.82f, 0.14f, 0.28f), Color.clear, 0.45f, 0f, Color.clear);
            tugTrack.AddComponent<RectMask2D>();
            var tugFill = CreateRect(tugTrack.transform, "TugPlayerFill", Vector2.zero, new Vector2(0.5f, 1f), new Color(0.145f, 0.388f, 0.922f));
            tugFill.GetComponent<Image>().raycastTarget = false;
            app.tugFillPlayer = tugFill.GetComponent<Image>();

            // Recessed Ceramic Board Tray
            var tray = CreateStudioCard(root.transform, "RecessedCeramicTray", new Vector2(0.04f, 0.295f), new Vector2(0.96f, 0.830f),
                new Color(0.86f, 0.90f, 0.95f), new Color(0.80f, 0.85f, 0.92f), new Color(0.74f, 0.80f, 0.89f), 0.05f, 0f, Color.clear);

            // Living Character Sidekick perched in the top-left corner of the tray!
            app.boardSidekickActor = CreateLivingCharacterStage(tray.transform, "SidekickActor", new Vector2(0.01f, 0.81f), new Vector2(0.20f, 0.99f), _auraBlueMat, out _);

            var colClues = CreateRect(tray.transform, "ColClues", new Vector2(0.20f, 0.82f), new Vector2(0.96f, 0.97f), Color.clear);
            colClues.GetComponent<Image>().raycastTarget = false;
            var hlg = colClues.AddComponent<HorizontalLayoutGroup>(); hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;
            app.colCluesContainer = colClues.GetComponent<RectTransform>();

            var rowClues = CreateRect(tray.transform, "RowClues", new Vector2(0.02f, 0.04f), new Vector2(0.18f, 0.80f), Color.clear);
            rowClues.GetComponent<Image>().raycastTarget = false;
            var vlg = rowClues.AddComponent<VerticalLayoutGroup>(); vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;
            app.rowCluesContainer = rowClues.GetComponent<RectTransform>();

            var cells = CreateStudioCard(tray.transform, "BoardCells", new Vector2(0.20f, 0.04f), new Vector2(0.96f, 0.80f),
                new Color(0.68f, 0.74f, 0.83f), new Color(0.62f, 0.69f, 0.79f), new Color(0.55f, 0.62f, 0.73f), 0.04f, 0f, Color.clear);
            cells.AddComponent<GridLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            app.boardCellsContainer = cells.GetComponent<RectTransform>();

            // Quick Live Battle Emote Bar
            app.emoteGgButton = CreateStudioButton(root.transform, "EmoteGG", "GG!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.06f, 0.09f, 0.16f), 22, _fontDisplay, new Vector2(0.04f, 0.220f), new Vector2(0.25f, 0.278f), 0.30f, 0.14f, 0f);
            app.emoteFastButton = CreateStudioButton(root.transform, "EmoteFast", "FAST!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.145f, 0.388f, 0.922f), 22, _fontDisplay, new Vector2(0.27f, 0.220f), new Vector2(0.49f, 0.278f), 0.30f, 0.14f, 0f);
            app.emoteWowButton = CreateStudioButton(root.transform, "EmoteWow", "WOW!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.02f, 0.59f, 0.41f), 22, _fontDisplay, new Vector2(0.51f, 0.220f), new Vector2(0.73f, 0.278f), 0.30f, 0.14f, 0f);
            app.emoteSplashButton = CreateStudioButton(root.transform, "EmoteSplash", "SPLASH!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.94f, 0.25f, 0.37f), 22, _fontDisplay, new Vector2(0.75f, 0.220f), new Vector2(0.96f, 0.278f), 0.30f, 0.14f, 0f);

            // Tactile Bottom Tool Dock (ZERO BANNER AD)
            app.toolToggleButton = CreateStudioButton(root.transform, "ToolToggle", "INK STAMP",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 24, _fontDisplay, new Vector2(0.04f, 0.125f), new Vector2(0.37f, 0.205f), 0.22f, 0.15f, 0f, "Art/Icons/icon_stamp_brush", out Image tIcon);
            app.modeIndicatorText = app.toolToggleButton.GetComponentInChildren<TMP_Text>();
            app.toolToggleIcon = tIcon;

            app.hintButton = CreateStudioButton(root.transform, "HintBtn", "HINT",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 24, _fontDisplay, new Vector2(0.39f, 0.125f), new Vector2(0.67f, 0.205f), 0.22f, 0.15f, 0f, "Art/Icons/icon_hint_crystal");

            app.skinButton = CreateStudioButton(root.transform, "SkinBtn", "3D SKIN",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 24, _fontDisplay, new Vector2(0.69f, 0.125f), new Vector2(0.96f, 0.205f), 0.22f, 0.15f, 0f);

            app.backLobbyButton = CreateStudioButton(root.transform, "BackLobby", "BACK TO BATTLE HUB",
                Color.white, new Color(0.93f, 0.95f, 0.99f), new Color(0.76f, 0.82f, 0.91f),
                new Color(0.06f, 0.09f, 0.16f), 24, _fontDisplay, new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.105f), 0.26f, 0.14f, 0f);
        }

        // =========================================================================
        // 04. VICTORY PODIUM + BRAIN SPEED + VIRAL SHARE CARD
        // =========================================================================
        private static void BuildVictoryOverlay(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "04_Victory_Podium", new Color(0.05f, 0.08f, 0.15f, 0.88f));
            app.victoryOverlay = root;

            var card = CreateStudioCard(root.transform, "VictoryCard", new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f),
                Color.white, new Color(0.93f, 0.96f, 1f), new Color(0.98f, 0.78f, 0.22f), 0.08f, 0.03f, new Color(0.80f, 0.85f, 0.94f));

            app.victoryHeadline = CreateTmp(card.transform, "Headline", "VICTORY!", 52, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.96f));
            app.victoryQuote = CreateTmp(card.transform, "Quote", "\"Folded to perfection!\"", 24, _fontBody, new Color(0.02f, 0.59f, 0.41f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.87f));

            app.victoryHeroActor = CreateLivingCharacterStage(card.transform, "VictoryActor", new Vector2(0.18f, 0.44f), new Vector2(0.82f, 0.80f), _auraGoldMat, out _);

            var bsiPill = CreateStudioCard(card.transform, "BsiPill", new Vector2(0.06f, 0.345f), new Vector2(0.94f, 0.430f),
                new Color(0.08f, 0.14f, 0.28f), new Color(0.05f, 0.09f, 0.19f), new Color(0.24f, 0.52f, 0.98f), 0.28f, 0f, Color.clear);
            app.victoryBsiHeadline = CreateTmp(bsiPill.transform, "Bsi", "BRAIN SPEED 146 · TOP 2.8% WORLDWIDE", 23, _fontMono, new Color(0.99f, 0.82f, 0.28f), TextAlignmentOptions.Center, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));

            app.victoryStats = CreateTmp(card.transform, "Stats", "+26 ELO | +140 COINS", 24, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.275f), new Vector2(0.95f, 0.340f));

            app.rematchButton = CreateStudioButton(card.transform, "RematchBtn", "1-TAP REMATCH",
                new Color(0.26f, 0.55f, 0.99f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 30, _fontDisplay, new Vector2(0.07f, 0.180f), new Vector2(0.93f, 0.265f), 0.24f, 0.16f, 1.0f, "Art/Icons/icon_duel_crest");

            app.shareRankButton = CreateStudioButton(card.transform, "ShareRankBtn", "SHARE GLOBAL BRAIN SPEED CARD",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 24, _fontDisplay, new Vector2(0.07f, 0.095f), new Vector2(0.93f, 0.168f), 0.24f, 0.15f, 0.6f);

            app.victoryShareFeedbackText = CreateTmp(card.transform, "ShareNote", "Challenge friends with Room INK-48K9", 18, _fontMono, new Color(0.38f, 0.45f, 0.58f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.062f), new Vector2(0.95f, 0.094f));

            app.victoryHomeButton = CreateStudioButton(card.transform, "HomeBtn", "BACK TO HUB",
                new Color(0.93f, 0.95f, 0.98f), new Color(0.86f, 0.90f, 0.95f), new Color(0.74f, 0.80f, 0.89f),
                new Color(0.06f, 0.09f, 0.16f), 22, _fontDisplay, new Vector2(0.24f, 0.012f), new Vector2(0.76f, 0.060f), 0.28f, 0.14f, 0f);
        }

        // =========================================================================
        // 05. CANDY CRUSH-STYLE OFFLINE SAGA WORLD MAP
        // =========================================================================
        private static void BuildSagaMapScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "05_CandyCrush_Saga_WorldMap", new Color(0.94f, 0.97f, 0.96f));
            app.sagaMapScreen = root;

            CreateTmp(root.transform, "Title", "SAGA WORLD ROADMAP", 40, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.915f), new Vector2(0.95f, 0.968f));
            app.sagaHeaderSubtitle = CreateTmp(root.transform, "Sub", "OFFLINE & CLOUD ROADMAP · STAGE 4 / 1,050", 20, _fontMono, new Color(0.02f, 0.59f, 0.41f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.915f));

            var scrollGo = CreateRect(root.transform, "SagaScroll", new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.87f), new Color(1f, 1f, 1f, 0.005f));
            scrollGo.AddComponent<RectMask2D>();
            var sr = scrollGo.AddComponent<ScrollRect>(); sr.horizontal = false; sr.scrollSensitivity = 40f;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f; vlg.padding = new RectOffset(14, 14, 14, 30); vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;
            app.sagaMapContent = crt;

            app.sagaBackButton = CreateStudioButton(root.transform, "SagaBack", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.11f), 0.24f, 0.15f, 0f);
        }

        // =========================================================================
        // 06. 7-DAY ESCALATING DAILY REWARDS MODAL
        // =========================================================================
        private static void BuildDailyRewardsModal(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "06_Daily_Rewards_Modal", new Color(0.05f, 0.08f, 0.15f, 0.85f));
            app.dailyModalOverlay = root;

            var card = CreateStudioCard(root.transform, "DailyCard", new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.84f),
                Color.white, new Color(0.99f, 0.97f, 0.92f), new Color(0.96f, 0.62f, 0.04f), 0.08f, 0.03f, new Color(0.84f, 0.72f, 0.42f));

            CreateTmp(card.transform, "Title", "7-DAY DAILY REWARDS", 40, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.95f));
            app.dailyStatusText = CreateTmp(card.transform, "Status", "DAY 1 GIFT READY!", 22, _fontBody, new Color(0.76f, 0.38f, 0.02f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.86f));

            var gridGo = CreateRect(card.transform, "DailyGrid", new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.76f), Color.clear);
            gridGo.GetComponent<Image>().raycastTarget = false;
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(205f, 168f); glg.spacing = new Vector2(14f, 14f); glg.childAlignment = TextAnchor.UpperCenter;
            app.dailyCardsContainer = gridGo.GetComponent<RectTransform>();

            app.dailyClaimButton = CreateStudioButton(card.transform, "ClaimBtn", "CLAIM DAILY REWARD",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.27f), 0.24f, 0.15f, 0.9f);

            app.dailyDoubleClaimButton = CreateStudioButton(card.transform, "DoubleBtn", "2x BONUS CLAIM (OPT-IN AD)",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 24, _fontDisplay, new Vector2(0.07f, 0.09f), new Vector2(0.93f, 0.165f), 0.24f, 0.15f, 0f);

            app.dailyCloseButton = CreateStudioButton(card.transform, "CloseBtn", "CLOSE",
                new Color(0.93f, 0.95f, 0.98f), new Color(0.86f, 0.90f, 0.95f), new Color(0.74f, 0.80f, 0.89f),
                new Color(0.06f, 0.09f, 0.16f), 22, _fontDisplay, new Vector2(0.30f, 0.02f), new Vector2(0.70f, 0.075f), 0.28f, 0.12f, 0f);
        }

        // =========================================================================
        // 07. LEVEL-GATED + EARNED COINS 20 INK MASTERS GALLERY
        // =========================================================================
        private static void BuildRosterScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "07_InkMasters_Gallery", new Color(0.953f, 0.965f, 0.988f));
            app.rosterScreen = root;

            CreateTmp(root.transform, "Title", "20 INK MASTERS (LEVEL-GATED)", 36, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.92f), new Vector2(0.96f, 0.97f));
            app.rosterHeaderSubtitle = CreateTmp(root.transform, "Sub", "EARN LEVELS & COINS — ZERO PAY-TO-WIN", 20, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.92f));

            var scrollGo = CreateRect(root.transform, "ScrollArea", new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.875f), new Color(1f, 1f, 1f, 0.005f));
            scrollGo.AddComponent<RectMask2D>();
            var scrollRect = scrollGo.AddComponent<ScrollRect>(); scrollRect.horizontal = false; scrollRect.scrollSensitivity = 40f;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var glg = contentGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(465f, 430f); // Spacious 2-column Apple Arcade showcase!
            glg.spacing = new Vector2(22f, 22f);
            glg.padding = new RectOffset(14, 14, 12, 30);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = crt;
            app.rosterGridContent = crt;

            app.rosterBackButton = CreateStudioButton(root.transform, "BackBtn", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.11f), 0.24f, 0.15f, 0f);
        }

        // =========================================================================
        // 08. GLOBAL LEADERBOARDS (WORLD ELO / BRAIN SPEED BSI / COUNTRY)
        // =========================================================================
        private static void BuildLeaderboardScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "08_Global_Leaderboards", new Color(0.953f, 0.965f, 0.988f));
            app.leaderboardScreen = root;

            CreateTmp(root.transform, "Title", "GLOBAL RANKINGS", 42, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.915f), new Vector2(0.95f, 0.968f));
            app.leaderboardTabTitle = CreateTmp(root.transform, "Sub", "GLOBAL COMPETITIVE ELO RANKINGS", 20, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.915f));

            app.lbTabEloButton = CreateStudioButton(root.transform, "TabElo", "WORLD ELO", new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f), Color.white, 22, _fontDisplay, new Vector2(0.04f, 0.805f), new Vector2(0.34f, 0.865f), 0.24f, 0.14f, 0f);
            app.lbTabBsiButton = CreateStudioButton(root.transform, "TabBsi", "BRAIN SPEED", new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f), Color.white, 22, _fontDisplay, new Vector2(0.355f, 0.805f), new Vector2(0.655f, 0.865f), 0.24f, 0.14f, 0f);
            app.lbTabCountryButton = CreateStudioButton(root.transform, "TabCountry", "COUNTRY", new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f), new Color(0.24f, 0.09f, 0.01f), 22, _fontDisplay, new Vector2(0.67f, 0.805f), new Vector2(0.96f, 0.865f), 0.24f, 0.14f, 0f);

            var scrollGo = CreateRect(root.transform, "LbScroll", new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.79f), new Color(1f, 1f, 1f, 0.005f));
            scrollGo.AddComponent<RectMask2D>();
            var sr = scrollGo.AddComponent<ScrollRect>(); sr.horizontal = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f; vlg.padding = new RectOffset(8, 8, 8, 20); vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;
            app.leaderboardListContent = crt;

            app.lbBackButton = CreateStudioButton(root.transform, "LbBack", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.11f), 0.24f, 0.15f, 0f);
        }

        // =========================================================================
        // 09. FRIEND ROOM CODE LOBBY (`INK-XXXX` "WHO SOLVES FIRST" RACE)
        // =========================================================================
        private static void BuildFriendRoomScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "09_Friend_Room_Lobby", new Color(0.953f, 0.965f, 0.988f));
            app.friendRoomScreen = root;

            CreateTmp(root.transform, "Title", "PRIVATE FRIEND ROOM", 42, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.96f));
            CreateTmp(root.transform, "Sub", "SAME PUZZLE SEED · FIRST TO SOLVE WINS LIVE!", 21, _fontMono, new Color(0.42f, 0.19f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.90f));

            var codeCard = CreateStudioCard(root.transform, "RoomCodeCard", new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.82f),
                new Color(0.10f, 0.16f, 0.32f), new Color(0.05f, 0.09f, 0.19f), new Color(0.55f, 0.36f, 0.96f), 0.10f, 0.03f, new Color(0.03f, 0.05f, 0.12f));
            CreateTmp(codeCard.transform, "CodeLbl", "SHARE ROOM CODE WITH FRIEND", 22, _fontMono, new Color(0.74f, 0.82f, 0.96f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.90f));
            app.friendRoomCodeText = CreateTmp(codeCard.transform, "CodeVal", "INK-48K9", 72, _fontMono, new Color(0.99f, 0.82f, 0.24f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.72f));
            app.friendRoomStatusText = CreateTmp(codeCard.transform, "RoomStatus", "Ready for live AWS WebSocket race!", 20, _fontBody, new Color(0.52f, 0.94f, 0.76f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.26f));

            app.roomNewCodeButton = CreateStudioButton(root.transform, "NewCodeBtn", "NEW CODE", Color.white, new Color(0.93f, 0.95f, 0.99f), new Color(0.76f, 0.82f, 0.91f), new Color(0.06f, 0.09f, 0.16f), 26, _fontDisplay, new Vector2(0.06f, 0.44f), new Vector2(0.48f, 0.53f), 0.24f, 0.15f, 0f);
            app.roomCopyInviteButton = CreateStudioButton(root.transform, "CopyLinkBtn", "COPY INVITE", new Color(0.55f, 0.36f, 0.96f), new Color(0.42f, 0.19f, 0.85f), new Color(0.28f, 0.11f, 0.62f), Color.white, 26, _fontDisplay, new Vector2(0.52f, 0.44f), new Vector2(0.94f, 0.53f), 0.24f, 0.15f, 0f);

            app.roomToggleSizeButton = CreateStudioButton(root.transform, "ToggleSizeBtn", "BOARD: 5x5  (TAP TO SWITCH)",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 26, _fontDisplay, new Vector2(0.06f, 0.32f), new Vector2(0.94f, 0.41f), 0.24f, 0.15f, 0f);
            app.friendRoomSizeText = app.roomToggleSizeButton.GetComponentInChildren<TMP_Text>();

            app.roomStartRaceButton = CreateStudioButton(root.transform, "StartRaceBtn", "START \"WHO SOLVES FIRST\" RACE!",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 28, _fontDisplay, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.29f), 0.22f, 0.16f, 1.0f, "Art/Icons/icon_duel_crest");

            app.roomBackButton = CreateStudioButton(root.transform, "RoomBack", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.12f), 0.24f, 0.15f, 0f);
        }

        // =========================================================================
        // 10. PROFILE, GOOGLE / APPLE SIGN-IN & SIGNATURE BRAND SOUND MODAL
        // =========================================================================
        private static void BuildProfileAuthModal(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "10_Profile_Auth_Modal", new Color(0.05f, 0.08f, 0.15f, 0.85f));
            app.profileAuthOverlay = root;

            var card = CreateStudioCard(root.transform, "AuthCard", new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f),
                Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.24f, 0.52f, 0.98f), 0.08f, 0.03f, new Color(0.78f, 0.84f, 0.94f));

            CreateTmp(card.transform, "Title", "GLOBAL ACCOUNT & CLOUD", 36, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.95f));
            app.profileBsiCardText = CreateTmp(card.transform, "BsiInfo", "Master Player (GUEST)\nLV 6 · 1,240 ELO · BRAIN SPEED BSI 138", 22, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.70f), new Vector2(0.95f, 0.85f));
            app.profileAwsSyncText = CreateTmp(card.transform, "AwsSync", "AWS Cloud Sync Ready · Season 1: Kyoto Dawn", 19, _fontBody, new Color(0.02f, 0.59f, 0.41f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.70f));

            app.authGoogleButton = CreateStudioButton(card.transform, "GoogleBtn", "SIGN IN WITH GOOGLE (GLOBAL RANK)",
                new Color(0.26f, 0.55f, 0.99f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 24, _fontDisplay, new Vector2(0.07f, 0.47f), new Vector2(0.93f, 0.58f), 0.24f, 0.15f, 0.8f);

            app.authAppleButton = CreateStudioButton(card.transform, "AppleBtn", "SIGN IN WITH APPLE",
                new Color(0.12f, 0.15f, 0.22f), new Color(0.05f, 0.07f, 0.12f), new Color(0.02f, 0.03f, 0.06f),
                Color.white, 24, _fontDisplay, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.44f), 0.24f, 0.15f, 0f);

            app.authTestChimeButton = CreateStudioButton(card.transform, "TestChimeBtn", "PLAY SIGNATURE INKCLASH SOUND",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 22, _fontDisplay, new Vector2(0.07f, 0.21f), new Vector2(0.93f, 0.31f), 0.24f, 0.15f, 0f);

            app.profileStatusText = CreateTmp(card.transform, "Status", "Link Google or Apple to save progress across devices!", 19, _fontBody, new Color(0.32f, 0.40f, 0.54f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.19f));

            app.authCloseButton = CreateStudioButton(card.transform, "CloseBtn", "DONE",
                new Color(0.93f, 0.95f, 0.98f), new Color(0.86f, 0.90f, 0.95f), new Color(0.74f, 0.80f, 0.89f),
                new Color(0.06f, 0.09f, 0.16f), 24, _fontDisplay, new Vector2(0.26f, 0.025f), new Vector2(0.74f, 0.095f), 0.28f, 0.14f, 0f);
        }

        // =========================================================================
        // SHARED APPLE ARCADE FACTORY HELPERS
        // =========================================================================
        private static CharacterStageActor CreateLivingCharacterStage(Transform parent, string name, Vector2 min, Vector2 max, Material auraMat, out Button tapButton)
        {
            var stageGo = new GameObject(name, typeof(RectTransform), typeof(CharacterStageActor));
            stageGo.transform.SetParent(parent, false);
            var srt = stageGo.GetComponent<RectTransform>();
            srt.anchorMin = min; srt.anchorMax = max; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;

            var actor = stageGo.GetComponent<CharacterStageActor>();

            // Rotating Golden/Cobalt Aura Rays behind character
            var auraGo = CreateRect(stageGo.transform, "AuraRays", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Color.white);
            var auraImg = auraGo.GetComponent<Image>();
            auraImg.material = auraMat;
            auraImg.raycastTarget = false;
            actor.auraImage = auraImg;

            // Soft Elliptical Ground Floor Shadow (shrinks dynamically when character jumps!)
            var shGo = CreateRect(stageGo.transform, "GroundShadow", new Vector2(0.22f, 0.02f), new Vector2(0.78f, 0.16f), Color.white);
            var shImg = shGo.GetComponent<Image>();
            shImg.sprite = _softShadowSprite;
            shImg.raycastTarget = false;
            actor.shadowRect = shGo.GetComponent<RectTransform>();

            // Transparent Neural 3D Cutout Character Image (clickable to trigger jump & speech!)
            var chGo = CreateRect(stageGo.transform, "CutoutCharacter", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f), Color.white);
            var chImg = chGo.GetComponent<Image>();
            chImg.sprite = Resources.Load<Sprite>("Art/Characters/char_01_kitsune_hiro");
            chImg.preserveAspect = true;
            chImg.raycastTarget = true;
            tapButton = chGo.AddComponent<Button>();
            tapButton.transition = Selectable.Transition.None;
            actor.characterImage = chImg;
            actor.characterRect = chGo.GetComponent<RectTransform>();

            // Animated Comic Speech Bubble popping cleanly above the hero's head!
            var bubGo = CreateStudioCard(stageGo.transform, "SpeechBubble", new Vector2(0.06f, 0.80f), new Vector2(0.94f, 1.04f),
                Color.white, new Color(0.96f, 0.98f, 1f), new Color(0.145f, 0.388f, 0.922f), 0.36f, 0f, Color.clear);
            bubGo.GetComponent<Image>().raycastTarget = false;
            var bubTxt = CreateTmp(bubGo.transform, "BubbleTxt", "Ready to test your brain speed?", 22, _fontBody, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f));
            actor.speechBubbleRoot = bubGo;
            actor.speechBubbleText = bubTxt;
            bubGo.SetActive(false);

            return actor;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return go;
        }

        private static GameObject CreateRect(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static GameObject CreateStudioCard(Transform parent, string name, Vector2 min, Vector2 max, Color top, Color bottom, Color border, float radius, float lipHeight, Color lipColor, float sheenSpeed = 0f)
        {
            var go = CreateRect(parent, name, min, max, Color.white);
            var surf = go.AddComponent<StudioCardSurface>();
            surf.topColor = top;
            surf.bottomColor = bottom;
            surf.borderColor = border;
            surf.cornerRadius = radius;
            surf.lipHeight = lipHeight;
            surf.lipColor = lipColor;
            surf.sheenSpeed = sheenSpeed;
            surf.borderWidth = border.a > 0.01f ? 0.012f : 0f;
            surf.ApplyMaterial();
            return go;
        }

        private static Image AddIcon(Transform parent, string name, string resourcePath, Vector2 min, Vector2 max)
        {
            var go = CreateRect(parent, name, min, max, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(resourcePath);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateTmp(Transform parent, string name, string content, float size, TMP_FontAsset font, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = content;
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableAutoSizing = false;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateStudioButton(Transform parent, string name, string label, Color top, Color bottom, Color lip, Color fg, float fontSize, TMP_FontAsset font, Vector2 min, Vector2 max, float radius, float lipHeight, float sheenSpeed, string iconResourcePath = null)
        {
            return CreateStudioButton(parent, name, label, top, bottom, lip, fg, fontSize, font, min, max, radius, lipHeight, sheenSpeed, iconResourcePath, out _);
        }

        private static Button CreateStudioButton(Transform parent, string name, string label, Color top, Color bottom, Color lip, Color fg, float fontSize, TMP_FontAsset font, Vector2 min, Vector2 max, float radius, float lipHeight, float sheenSpeed, string iconResourcePath, out Image createdIcon)
        {
            var go = CreateStudioCard(parent, name, min, max, top, bottom, new Color(1f, 1f, 1f, 0.25f), radius, lipHeight, lip, sheenSpeed);
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.98f, 1f, 1f);
            colors.pressedColor = new Color(0.86f, 0.89f, 0.95f, 1f);
            btn.colors = colors;

            go.AddComponent<TactileBevelButton>();

            createdIcon = null;
            if (!string.IsNullOrEmpty(iconResourcePath))
            {
                createdIcon = AddIcon(go.transform, "Icon3D", iconResourcePath, new Vector2(0.04f, 0.18f), new Vector2(0.18f, 0.88f));
                CreateTmp(go.transform, "Label", label, fontSize, font, fg, TextAlignmentOptions.Center, new Vector2(0.18f, 0.14f), new Vector2(0.95f, 0.94f));
            }
            else
            {
                CreateTmp(go.transform, "Label", label, fontSize, font, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.94f));
            }
            return btn;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
