using System;
using System.Collections.Generic;
using Emperor.CarromClash.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emperor.CarromClash
{
    /// <summary>
    /// True 3D Beveled Heritage Carrom Tabletop Renderer & Carrom-Pool Tactile Aim Controller.
    /// Uses a dedicated narrow-FOV (22 deg) overhead 3D club camera — zero uGUI Canvas rebuilds during play!
    /// Features:
    /// - Thick beveled 3D rosewood rails, antique-brass corner brackets, recessed dark corner pocket wells,
    ///   and 6 hot-swappable City Club board surfaces over a dark walnut & emerald baize club lounge backdrop.
    /// - Procedural 3D beveled cylinder meshes for all 20 coins, crimson Queen, and tournament strikers with
    ///   directional contact shadows and vertical pocket-drop sink animations.
    /// - Analytical circle-cast Ghost-Ball contact preview + short golden target-coin cut arrow + 1-bounce
    ///   cushion bank guide + drag-back-to-center clean shot cancel.
    /// - O(1) sub-frame 240Hz -> 60/120Hz interpolation, exact-millisecond multi-velocity wood clacks/cushions/
    ///   pockets, 3D boric-powder dust bursts, and damped break-shot camera punch.
    /// </summary>
    public class CarromTabletop3D : MonoBehaviour
    {
        private enum CueKind { Clack, Cushion, Pocket, Queen, Foul }

        private struct ScheduledAudioCue
        {
            public float Substep;
            public CueKind Kind;
            public float Intensity;
            public Vector3 WorldPos;
        }

        private struct PocketDropAnim3D
        {
            public int PieceId;
            public float Elapsed;
            public Vector3 StartPos;
            public Vector3 PocketPos;
        }

        private struct PieceVisual3D
        {
            public GameObject Root;
            public MeshRenderer TopRenderer;
            public MeshRenderer SideRenderer;
            public Transform ShadowTransform;
            public PieceKind Kind;
            public float BaseHeight;
        }

        private const float BoardOuterSpan = 10.0f;
        private const float PlayfieldSpan = 8.44f; // Matches 8% outer wood frame inset on all 6 City Club boards
        private const float HalfWallNorm = 0.468f;

        private Camera _cam;
        private CarromSoundStudio _sound;
        private GameObject _worldRoot;
        private MeshRenderer _loungeBgRenderer;
        private MeshRenderer _boardBedRenderer;
        private ParticleSystem _powderParticles;

        private Material _unlitTexMatBase;
        private Material _unlitAlphaMatBase;
        private Material _litMatBase;
        private Mesh _quadMesh;
        private Mesh _boxMesh;
        private Mesh _beveledCoinMesh;
        private Mesh _flatCapMesh;

        private readonly Dictionary<string, Texture2D> _boardTextures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Texture2D> _strikerTextures = new Dictionary<string, Texture2D>();
        private Texture2D _whitePuckTex;
        private Texture2D _blackPuckTex;
        private Texture2D _queenTex;
        private Texture2D _loungeWalnutTex;
        private Texture2D _loungeRoyalTex;
        private Texture2D _softCircleTex;

        private readonly Dictionary<int, PieceVisual3D> _pieceVisuals = new Dictionary<int, PieceVisual3D>();

        // 3D Aiming Overlays (Power ring, crimson pull line, emerald sightline dots, ghost-ball ring, gold cut arrow)
        private GameObject _aimRoot;
        private LineRenderer _powerRingLr;
        private LineRenderer _innerCancelRingLr;
        private LineRenderer _pullLineLr;
        private LineRenderer _ghostBallLr;
        private LineRenderer _cutArrowLr;
        private Transform _cutArrowHead;
        private readonly List<Transform> _sightDots = new List<Transform>(18);
        private Transform _pullHandleKnob;

        private CarromMatchState _boundState;
        private int _localSeat = 0;
        private bool _canShoot = false;
        private long _currentSlideMicro = 0L;
        private string _equippedBoardId = "board_hinoki_maple";
        private string _equippedStrikerId = "striker_cobalt_comet";
        private bool _isVisible = false;

        // Touch / Pointer Drag State
        private bool _isDraggingAim = false;
        private int _activePointerId = -99;
        private Vector2 _dragAimDir = Vector2.up;
        private float _dragPower01 = 0f;
        private float _lastAimEmitTime = -10f;

        // Playback State
        private List<TrajectoryFrame> _activeTrajectory;
        private ShotOutcome _pendingOutcome;
        private float _playbackTimer = 0f;
        private int _playbackCursor = 0;
        private bool _isAnimating = false;
        private readonly List<ScheduledAudioCue> _scheduledCues = new List<ScheduledAudioCue>(40);
        private int _nextCueIdx = 0;
        private readonly List<PocketDropAnim3D> _pocketDrops = new List<PocketDropAnim3D>(8);
        private readonly HashSet<int> _pocketedDuringPlayback = new HashSet<int>();

        // Camera Framing & Break Punch
        private Vector3 _camBasePos = new Vector3(0f, 17.5f, -2.1f);
        private Quaternion _camBaseRot = Quaternion.identity;
        private float _shakeIntensity = 0f;
        private int _lastCamW = -1;
        private int _lastCamH = -1;

        public bool IsAnimating => _isAnimating;

        public event Action<ShotCommand> OnLocalShotCommitted;
        public event Action<long, long, long, long> OnAimPreviewChanged;
        public event Action<ShotOutcome> OnShotAnimationCompleted;
        public event Action<bool> OnStrikerClearanceChanged;

        public void Initialize(Camera mainCam, CarromSoundStudio sound)
        {
            _cam = mainCam != null ? mainCam : Camera.main;
            _sound = sound;

            PrepareShadersAndMeshes();
            LoadStudioTextures();
            Build3DTabletopWorld();
            ConfigureClubCamera(force: true);
            SetTableVisible(false);
        }

        public void SetTableVisible(bool visible)
        {
            _isVisible = visible;
            if (_worldRoot != null) _worldRoot.SetActive(visible);
            if (!visible)
            {
                _isDraggingAim = false;
                HideAimOverlay();
            }
            else
            {
                ConfigureClubCamera(force: true);
            }
        }

        private void PrepareShadersAndMeshes()
        {
            _litMatBase = Resources.Load<Material>("Materials/CarromTableLit");
            if (_litMatBase == null)
            {
                Shader litShader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
                _litMatBase = new Material(litShader);
            }

            _unlitTexMatBase = Resources.Load<Material>("Materials/CarromTableUnlitTex");
            if (_unlitTexMatBase == null)
            {
                Shader unlitTexShader = Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
                _unlitTexMatBase = new Material(unlitTexShader);
            }

            _unlitAlphaMatBase = Resources.Load<Material>("Materials/CarromTableUnlitAlpha");
            if (_unlitAlphaMatBase == null)
            {
                Shader unlitAlphaShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent");
                _unlitAlphaMatBase = new Material(unlitAlphaShader);
            }

            _quadMesh = BuildQuadMesh();
            _boxMesh = BuildBoxMesh();
            _beveledCoinMesh = BuildBeveledCoinSideMesh(32);
            _flatCapMesh = BuildTopDiskMesh(32);
            _softCircleTex = BuildSoftCircleTexture(64);
        }

        private void LoadStudioTextures()
        {
            _whitePuckTex = Resources.Load<Texture2D>("Art/Pieces3D/piece_puck_white");
            _blackPuckTex = Resources.Load<Texture2D>("Art/Pieces3D/piece_puck_black");
            _queenTex = Resources.Load<Texture2D>("Art/Pieces3D/piece_queen_crimson");
            _loungeWalnutTex = Resources.Load<Texture2D>("Art/Lounge3D/bg_club_walnut_lounge");
            _loungeRoyalTex = Resources.Load<Texture2D>("Art/Lounge3D/bg_royal_jaipur_lounge");

            string[] boardIds =
            {
                "board_hinoki_maple",
                "board_kyoto_bamboo",
                "board_kolkata_parlour",
                "board_delhi_durbar",
                "board_porcelain_studio",
                "board_dubai_majlis"
            };
            foreach (string id in boardIds)
            {
                Texture2D tex = Resources.Load<Texture2D>($"Art/Boards3D/{id}");
                if (tex != null) _boardTextures[id] = tex;
            }

            string[] strikerIds =
            {
                "striker_cobalt_comet",
                "striker_kyoto_jade",
                "striker_crimson_lotus",
                "striker_hinoki_brass",
                "striker_kintsugi_sovereign",
                "striker_obsidian_crown"
            };
            foreach (string id in strikerIds)
            {
                Texture2D tex = Resources.Load<Texture2D>($"Art/Pieces3D/{id}");
                if (tex != null) _strikerTextures[id] = tex;
            }
        }

        private void Build3DTabletopWorld()
        {
            _worldRoot = new GameObject("Carrom3DTabletopWorld");
            _worldRoot.transform.SetParent(transform, false);

            // Warm Overhead Heritage Club Lighting (moody, sculptural highlights without flat washout)
            var keyLightGo = new GameObject("ClubLampKeyLight", typeof(Light));
            keyLightGo.transform.SetParent(_worldRoot.transform, false);
            keyLightGo.transform.position = new Vector3(-2.5f, 11f, 2.2f);
            keyLightGo.transform.rotation = Quaternion.Euler(68f, 24f, 0f);
            var keyLight = keyLightGo.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.92f, 0.80f, 1f);
            keyLight.intensity = 0.85f;
            keyLight.shadows = LightShadows.None;

            RenderSettings.ambientLight = new Color(0.32f, 0.25f, 0.19f, 1f);

            // 1. Dark Walnut & Emerald Baize Club Surround Plane underneath the board (oversized for 21:9 phones)
            var bgMat = new Material(_unlitTexMatBase);
            bgMat.mainTexture = _loungeWalnutTex;
            bgMat.color = new Color(0.84f, 0.80f, 0.76f, 1f);
            var bgGo = CreateMeshObject("DarkLoungeTableSurround", _quadMesh, bgMat, _worldRoot.transform);
            bgGo.transform.position = new Vector3(0f, -0.44f, -0.4f);
            bgGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            bgGo.transform.localScale = new Vector3(36f, 64f, 1f);
            _loungeBgRenderer = bgGo.GetComponent<MeshRenderer>();

            // 2. Grounded Soft Drop Shadow directly beneath the 3D Carrom Board
            var bsMat = new Material(_unlitAlphaMatBase);
            bsMat.color = new Color(0.02f, 0.01f, 0.005f, 0.76f);
            var boardShadowGo = CreateMeshObject("BoardTableShadow", _quadMesh, bsMat, _worldRoot.transform);
            boardShadowGo.transform.position = new Vector3(0.08f, -0.41f, -0.20f);
            boardShadowGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            boardShadowGo.transform.localScale = new Vector3(10.85f, 10.85f, 1f);

            // 3. Solid Thick Dark Smoked-Rosewood 3D Under-Plinth (genuine 3D edge thickness under 6.5 deg tilt!)
            var woodDarkMat = MakeLitMat(new Color(0.11f, 0.055f, 0.030f, 1f), 0.28f);
            var plinthGo = CreateMeshObject("RosewoodBoardPlinth", _boxMesh, woodDarkMat, _worldRoot.transform);
            plinthGo.transform.position = new Vector3(0f, -0.21f, 0f);
            plinthGo.transform.localScale = new Vector3(10.16f, 0.40f, 10.16f);

            // 3b. Slim Burnished Antique-Brass Hairline Rim Bezel recessed just beneath the board surface
            var brassTrimMat = MakeLitMat(new Color(0.46f, 0.34f, 0.14f, 1f), 0.50f);
            var brassTrimGo = CreateMeshObject("BrassHairlineBezel", _boxMesh, brassTrimMat, _worldRoot.transform);
            brassTrimGo.transform.position = new Vector3(0f, -0.025f, 0f);
            brassTrimGo.transform.localScale = new Vector3(10.24f, 0.045f, 10.24f);

            // 4. High-Res Orthographic City Club Board Playing Surface (Y = 0)
            var bedMat = new Material(_unlitTexMatBase);
            bedMat.color = Color.white;
            var bedGo = CreateMeshObject("CarromPlayingBed", _quadMesh, bedMat, _worldRoot.transform);
            bedGo.transform.position = new Vector3(0f, 0.0f, 0f);
            bedGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            bedGo.transform.localScale = new Vector3(BoardOuterSpan, BoardOuterSpan, 1f);
            _boardBedRenderer = bedGo.GetComponent<MeshRenderer>();

            // 6. Boric-Powder 3D Particle System
            BuildBoricPowderParticles();

            // 7. 3D Aiming & Ghost-Ball Cut Overlay Layer
            Build3DAimOverlay();

            ApplyBoardVisual();
        }

        private static GameObject CreateMeshObject(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void BuildBoricPowderParticles()
        {
            var pGo = new GameObject("BoricPowderParticles", typeof(ParticleSystem));
            pGo.transform.SetParent(_worldRoot.transform, false);
            pGo.transform.position = new Vector3(0f, 0.12f, 0f);
            _powderParticles = pGo.GetComponent<ParticleSystem>();

            var main = _powderParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(0.99f, 0.96f, 0.88f, 0.72f);
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;

            var emission = _powderParticles.emission;
            emission.enabled = false;

            var shape = _powderParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var colOverLife = _powderParticles.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.97f, 0.90f), 0f), new GradientColorKey(new Color(0.96f, 0.84f, 0.56f), 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var pr = pGo.GetComponent<ParticleSystemRenderer>();
            var pMat = new Material(_unlitAlphaMatBase);
            pMat.mainTexture = _softCircleTex;
            pr.sharedMaterial = pMat;
        }

        private void EmitPowderBurst(Vector3 worldPos, int count)
        {
            if (_powderParticles == null || !_isVisible) return;
            _powderParticles.transform.position = new Vector3(worldPos.x, 0.10f, worldPos.z);
            _powderParticles.Emit(Mathf.Clamp(count, 4, 24));
        }

        private void Build3DAimOverlay()
        {
            _aimRoot = new GameObject("AimOverlay3D");
            _aimRoot.transform.SetParent(_worldRoot.transform, false);

            _powerRingLr = CreateWorldLine("PowerRing3D", new Color(0.961f, 0.780f, 0.357f, 0.82f), 0.055f, true, 48);
            _innerCancelRingLr = CreateWorldLine("CancelRing3D", new Color(0.961f, 0.780f, 0.357f, 0.35f), 0.028f, true, 32);
            _pullLineLr = CreateWorldLine("PullLine3D", new Color(0.839f, 0.157f, 0.263f, 0.96f), 0.085f, false, 2);
            _ghostBallLr = CreateWorldLine("GhostBallRing3D", new Color(0.09f, 0.62f, 0.36f, 0.92f), 0.048f, true, 36);
            _cutArrowLr = CreateWorldLine("CutDeflectionArrow3D", new Color(0.92f, 0.58f, 0.10f, 0.95f), 0.072f, false, 2);

            // Crimson pull handle knob
            var kMat = new Material(_unlitAlphaMatBase);
            kMat.mainTexture = _softCircleTex;
            kMat.color = new Color(0.839f, 0.157f, 0.263f, 1f);
            var knobGo = CreateMeshObject("PullKnob", _quadMesh, kMat, _aimRoot.transform);
            knobGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            knobGo.transform.localScale = Vector3.one * 0.28f;
            _pullHandleKnob = knobGo.transform;

            // Golden cut arrow tip diamond
            var tipMat = new Material(_unlitAlphaMatBase);
            tipMat.color = new Color(0.96f, 0.66f, 0.14f, 0.98f);
            var tipGo = CreateMeshObject("CutArrowTip", _quadMesh, tipMat, _aimRoot.transform);
            tipGo.transform.rotation = Quaternion.Euler(90f, 45f, 0f);
            tipGo.transform.localScale = Vector3.one * 0.22f;
            _cutArrowHead = tipGo.transform;

            // 18 Emerald Chalk Sightline Dots
            var dotMat = new Material(_unlitAlphaMatBase);
            dotMat.mainTexture = _softCircleTex;
            dotMat.color = new Color(0.08f, 0.62f, 0.36f, 0.92f);
            for (int i = 0; i < 18; i++)
            {
                var dGo = CreateMeshObject($"SightDot_{i}", _quadMesh, dotMat, _aimRoot.transform);
                dGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                dGo.transform.localScale = Vector3.one * 0.15f;
                dGo.SetActive(false);
                _sightDots.Add(dGo.transform);
            }

            HideAimOverlay();
        }

        private LineRenderer CreateWorldLine(string name, Color color, float width, bool loop, int count)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(_aimRoot.transform, false);
            var lr = go.GetComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = count;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.alignment = LineAlignment.TransformZ;
            lr.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mat = new Material(_unlitAlphaMatBase);
            mat.color = color;
            lr.sharedMaterial = mat;
            lr.startColor = color;
            lr.endColor = color;
            go.SetActive(false);
            return lr;
        }

        private void ConfigureClubCamera(bool force)
        {
            if (_cam == null) return;
            int w = Screen.width;
            int h = Screen.height;
            if (!force && w == _lastCamW && h == _lastCamH) return;
            _lastCamW = w;
            _lastCamH = h;

            _cam.orthographic = false;
            _cam.fieldOfView = 22f;
            _cam.nearClipPlane = 1.0f;
            _cam.farClipPlane = 200f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.071f, 0.039f, 0.024f, 1f); // #120A06 Espresso Walnut

            float aspect = Mathf.Clamp((float)Mathf.Max(1, w) / Mathf.Max(1, h), 0.38f, 1.4f);
            float halfVFov = _cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float halfHFov = Mathf.Atan(Mathf.Tan(halfVFov) * aspect);

            // Fit 10.5-unit beveled board cleanly into horizontal frame AND strictly between top HUD (82%) & bottom slider (27%)!
            float distWidth = (5.32f / 0.94f) / Mathf.Tan(halfHFov);
            float distHeight = (5.32f / 0.50f) / Mathf.Tan(halfVFov);
            float dist = Mathf.Max(distWidth, distHeight);

            float tiltRad = 6.5f * Mathf.Deg2Rad;
            float lookZ = -0.36f; // Centers board visually above bottom baseline slider + emote row
            _camBasePos = new Vector3(0f, dist * Mathf.Cos(tiltRad), lookZ - dist * Mathf.Sin(tiltRad));
            _camBaseRot = Quaternion.LookRotation(new Vector3(0f, 0f, lookZ) - _camBasePos, Vector3.up);
            _cam.transform.SetPositionAndRotation(_camBasePos, _camBaseRot);
        }

        public void ApplyBoardTheme(string boardCosmeticId, string strikerCosmeticId)
        {
            if (!string.IsNullOrEmpty(boardCosmeticId)) _equippedBoardId = boardCosmeticId;
            if (!string.IsNullOrEmpty(strikerCosmeticId)) _equippedStrikerId = strikerCosmeticId;

            ApplyBoardVisual();

            if (_pieceVisuals.TryGetValue(99, out PieceVisual3D sv) && sv.TopRenderer != null)
            {
                Texture2D sTex = GetStrikerTexture(_equippedStrikerId);
                if (sTex != null) sv.TopRenderer.material.mainTexture = sTex;
            }
        }

        private void ApplyBoardVisual()
        {
            if (_boardBedRenderer != null)
            {
                if (_boardTextures.TryGetValue(_equippedBoardId, out Texture2D tex) ||
                    _boardTextures.TryGetValue("board_hinoki_maple", out tex))
                {
                    _boardBedRenderer.material.mainTexture = tex;
                }
            }
            if (_loungeBgRenderer != null)
            {
                bool useRoyal = _equippedBoardId == "board_kyoto_bamboo" || _equippedBoardId == "board_delhi_durbar";
                Texture2D bg = useRoyal && _loungeRoyalTex != null ? _loungeRoyalTex : _loungeWalnutTex;
                if (bg != null) _loungeBgRenderer.material.mainTexture = bg;
            }
        }

        public void BindMatchState(CarromMatchState state, int localSeat, bool canShoot, string strikerCosmeticId = "striker_cobalt_comet")
        {
            _boundState = state;
            _localSeat = localSeat;
            _canShoot = canShoot;
            _equippedStrikerId = string.IsNullOrEmpty(strikerCosmeticId) ? "striker_cobalt_comet" : strikerCosmeticId;
            _isAnimating = false;
            _activeTrajectory = null;
            _pocketDrops.Clear();
            _pocketedDuringPlayback.Clear();
            _scheduledCues.Clear();
            _currentSlideMicro = CarromEngine.FindNearestValidStrikerSlide(state, state.ActiveSeat, 0L);

            foreach (var kv in _pieceVisuals)
            {
                if (kv.Value.Root != null) Destroy(kv.Value.Root);
            }
            _pieceVisuals.Clear();

            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                float worldRadius = ((float)p.Radius / 1_000_000f) * PlayfieldSpan;
                float height = p.Kind == PieceKind.Striker ? 0.165f : 0.135f;

                var root = new GameObject($"Coin3D_{p.Id}_{p.Kind}");
                root.transform.SetParent(_worldRoot.transform, false);

                // Grounded soft directional contact shadow
                var shMat = new Material(_unlitAlphaMatBase);
                shMat.mainTexture = _softCircleTex;
                shMat.color = new Color(0.04f, 0.02f, 0.01f, p.Kind == PieceKind.Striker ? 0.48f : 0.40f);
                var shadowGo = CreateMeshObject("Shadow", _quadMesh, shMat, root.transform);
                shadowGo.transform.localPosition = new Vector3(0.055f, 0.006f, -0.065f);
                shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shadowGo.transform.localScale = Vector3.one * (worldRadius * 2.28f);

                // 3D Beveled Cylinder Side Wall (gives tangible wooden coin edge thickness!)
                var sideGo = new GameObject("BevelBody", typeof(MeshFilter), typeof(MeshRenderer));
                sideGo.transform.SetParent(root.transform, false);
                sideGo.transform.localPosition = Vector3.zero;
                sideGo.transform.localScale = new Vector3(worldRadius, height, worldRadius);
                sideGo.GetComponent<MeshFilter>().sharedMesh = _beveledCoinMesh;
                Color sideCol = p.Kind switch
                {
                    PieceKind.White => new Color(0.86f, 0.77f, 0.62f, 1f),
                    PieceKind.Black => new Color(0.14f, 0.11f, 0.09f, 1f),
                    PieceKind.Queen => new Color(0.68f, 0.09f, 0.17f, 1f),
                    _ => new Color(0.88f, 0.81f, 0.68f, 1f)
                };
                var sideMr = sideGo.GetComponent<MeshRenderer>();
                sideMr.sharedMaterial = MakeLitMat(sideCol, p.Kind == PieceKind.Striker ? 0.65f : 0.45f);

                // Photorealistic Top Face Cap UV-mapped with our studio 3D coin/striker PNG
                var topGo = new GameObject("TopArtCap", typeof(MeshFilter), typeof(MeshRenderer));
                topGo.transform.SetParent(root.transform, false);
                topGo.transform.localPosition = new Vector3(0f, height + 0.002f, 0f);
                topGo.transform.localScale = new Vector3(worldRadius * 0.985f, 1f, worldRadius * 0.985f);
                topGo.GetComponent<MeshFilter>().sharedMesh = _flatCapMesh;
                var topMr = topGo.GetComponent<MeshRenderer>();
                var topMat = new Material(_unlitAlphaMatBase);
                Texture2D artTex = p.Kind switch
                {
                    PieceKind.White => _whitePuckTex,
                    PieceKind.Black => _blackPuckTex,
                    PieceKind.Queen => _queenTex,
                    _ => GetStrikerTexture(_equippedStrikerId)
                };
                topMat.mainTexture = artTex != null ? artTex : _softCircleTex;
                topMat.color = Color.white;
                topMr.sharedMaterial = topMat;

                _pieceVisuals[p.Id] = new PieceVisual3D
                {
                    Root = root,
                    TopRenderer = topMr,
                    SideRenderer = sideMr,
                    ShadowTransform = shadowGo.transform,
                    Kind = p.Kind,
                    BaseHeight = height
                };
            }

            SyncVisualPositionsFromState();
            OnStrikerClearanceChanged?.Invoke(true);
        }

        public void SetCanShoot(bool canShoot)
        {
            _canShoot = canShoot;
            if (!canShoot)
            {
                _isDraggingAim = false;
                HideAimOverlay();
            }
        }

        public void SetStrikerSlideNormalized(float slideMinus1ToPlus1)
        {
            if (_boundState == null || _isAnimating || !_canShoot) return;
            _sound?.UnlockAudio();
            long desired = CarromFixedMath.ToMicro(Mathf.Clamp(slideMinus1ToPlus1, -1f, 1f));
            long nextSlide = CarromEngine.FindNearestValidStrikerSlide(_boundState, _boundState.ActiveSeat, desired);
            bool exactClear = Math.Abs(nextSlide - desired) < 4000L;
            OnStrikerClearanceChanged?.Invoke(exactClear);

            if (Math.Abs(nextSlide - _currentSlideMicro) > 14_000L)
            {
                _sound?.PlaySlidePowder();
            }
            _currentSlideMicro = nextSlide;
            Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(_boundState.ActiveSeat, _boundState.PlayerCount, _currentSlideMicro);
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            striker.X = pos.X;
            striker.Y = pos.Y;
            SyncVisualPositionsFromState();
        }

        public void PlayTrajectory(ShotOutcome outcome)
        {
            HideAimOverlay();
            if (outcome == null || outcome.Trajectory == null || outcome.Trajectory.Count == 0)
            {
                SyncVisualPositionsFromState();
                OnShotAnimationCompleted?.Invoke(outcome);
                return;
            }

            _pendingOutcome = outcome;
            _activeTrajectory = outcome.Trajectory;
            _playbackTimer = 0f;
            _playbackCursor = 0;
            _pocketDrops.Clear();
            _pocketedDuringPlayback.Clear();
            BuildExactSubstepAudioTimeline(outcome);
            _isAnimating = true;
        }

        private void BuildExactSubstepAudioTimeline(ShotOutcome outcome)
        {
            _scheduledCues.Clear();
            _nextCueIdx = 0;

            if (outcome.PocketEvents != null)
            {
                for (int i = 0; i < outcome.PocketEvents.Count; i++)
                {
                    PocketEvent pe = outcome.PocketEvents[i];
                    CueKind k = pe.Kind == PieceKind.Striker
                        ? CueKind.Foul
                        : pe.Kind == PieceKind.Queen
                            ? CueKind.Queen
                            : CueKind.Pocket;
                    _scheduledCues.Add(new ScheduledAudioCue
                    {
                        Substep = pe.Substep,
                        Kind = k,
                        Intensity = 0.96f,
                        WorldPos = Vector3.zero
                    });
                }
            }

            List<TrajectoryFrame> traj = outcome.Trajectory;
            if (traj != null && traj.Count >= 3)
            {
                int lastClackStep = -8;
                int lastWallStep = -10;

                for (int f = 1; f < traj.Count - 1; f++)
                {
                    TrajectoryFrame prev = traj[f - 1];
                    TrajectoryFrame curr = traj[f];
                    TrajectoryFrame next = traj[f + 1];
                    int dt1 = Math.Max(1, curr.Substep - prev.Substep);
                    int dt2 = Math.Max(1, next.Substep - curr.Substep);

                    int count = Math.Min(curr.Positions.Length, Math.Min(prev.Positions.Length, next.Positions.Length));
                    float maxCoinImp = 0f;
                    float maxWallImp = 0f;
                    Vector3 coinPos = Vector3.zero;
                    Vector3 wallPos = Vector3.zero;

                    for (int p = 0; p < count; p++)
                    {
                        var a = prev.Positions[p];
                        var b = curr.Positions[p];
                        var c = next.Positions[p];
                        if (a.Pocketed || b.Pocketed || c.Pocketed) continue;

                        float v1x = (float)(b.X - a.X) / dt1;
                        float v1y = (float)(b.Y - a.Y) / dt1;
                        float v2x = (float)(c.X - b.X) / dt2;
                        float v2y = (float)(c.Y - b.Y) / dt2;

                        float dvx = v2x - v1x;
                        float dvy = v2y - v1y;
                        float dvMag = Mathf.Sqrt(dvx * dvx + dvy * dvy);
                        if (dvMag < 1450f) continue;

                        bool nearRail = Math.Abs(b.X) > 410_000L || Math.Abs(b.Y) > 410_000L;
                        bool bouncedWall = nearRail && ((v1x * v2x < -50000f) || (v1y * v2y < -50000f));
                        if (bouncedWall)
                        {
                            if (dvMag > maxWallImp) { maxWallImp = dvMag; wallPos = MicroToWorld(b.X, b.Y); }
                        }
                        else
                        {
                            if (dvMag > maxCoinImp) { maxCoinImp = dvMag; coinPos = MicroToWorld(b.X, b.Y); }
                        }
                    }

                    if (maxCoinImp >= 1450f && curr.Substep - lastClackStep >= 8)
                    {
                        lastClackStep = curr.Substep;
                        _scheduledCues.Add(new ScheduledAudioCue
                        {
                            Substep = curr.Substep,
                            Kind = CueKind.Clack,
                            Intensity = Mathf.Clamp01(maxCoinImp / 7500f),
                            WorldPos = coinPos
                        });
                    }
                    else if (maxWallImp >= 1450f && curr.Substep - lastWallStep >= 10)
                    {
                        lastWallStep = curr.Substep;
                        _scheduledCues.Add(new ScheduledAudioCue
                        {
                            Substep = curr.Substep,
                            Kind = CueKind.Cushion,
                            Intensity = Mathf.Clamp01(maxWallImp / 7500f),
                            WorldPos = wallPos
                        });
                    }
                }
            }

            _scheduledCues.Sort((a, b) => a.Substep.CompareTo(b.Substep));
        }

        private void Update()
        {
            if (!_isVisible) return;

            ConfigureClubCamera(force: false);
            UpdateCameraPunch();
            UpdatePointerAimInput();
            UpdatePocketDrops3D();

            if (!_isAnimating || _activeTrajectory == null) return;

            _playbackTimer += Time.deltaTime;
            float currentSubstep = _playbackTimer * CarromEngine.SUBSTEPS_PER_SEC;

            while (_nextCueIdx < _scheduledCues.Count && currentSubstep >= _scheduledCues[_nextCueIdx].Substep)
            {
                ScheduledAudioCue cue = _scheduledCues[_nextCueIdx++];
                switch (cue.Kind)
                {
                    case CueKind.Clack:
                        _sound?.PlayClack(cue.Intensity);
                        EmitPowderBurst(cue.WorldPos, Mathf.RoundToInt(Mathf.Lerp(5f, 18f, cue.Intensity)));
                        if (cue.Intensity > 0.62f) _shakeIntensity = Mathf.Max(_shakeIntensity, 0.085f * cue.Intensity);
                        break;
                    case CueKind.Cushion:
                        _sound?.PlayCushion(cue.Intensity);
                        EmitPowderBurst(cue.WorldPos, 6);
                        break;
                    case CueKind.Pocket:
                        _sound?.PlayPocket();
                        break;
                    case CueKind.Queen:
                        _sound?.PlayQueenChime();
                        break;
                    case CueKind.Foul:
                        _sound?.PlayFoul();
                        _shakeIntensity = Mathf.Max(_shakeIntensity, 0.07f);
                        break;
                }
            }

            int lastIdx = _activeTrajectory.Count - 1;
            int finalSubstep = _activeTrajectory[lastIdx].Substep;

            if (currentSubstep >= finalSubstep)
            {
                _isAnimating = false;
                _pocketDrops.Clear();
                SyncVisualPositionsFromState();

                if (_pendingOutcome != null && _pendingOutcome.QueenCoveredThisShot)
                {
                    _sound?.PlayQueenChime();
                }

                var done = _pendingOutcome;
                _pendingOutcome = null;
                _activeTrajectory = null;
                OnShotAnimationCompleted?.Invoke(done);
                return;
            }

            while (_playbackCursor < lastIdx - 1 && _activeTrajectory[_playbackCursor + 1].Substep <= currentSubstep)
            {
                _playbackCursor++;
            }

            TrajectoryFrame frameA = _activeTrajectory[_playbackCursor];
            TrajectoryFrame frameB = _activeTrajectory[Math.Min(_playbackCursor + 1, lastIdx)];
            float span = Math.Max(1, frameB.Substep - frameA.Substep);
            float t = Mathf.Clamp01((currentSubstep - frameA.Substep) / span);
            ApplyInterpolatedPositions3D(frameA, frameB, t);
        }

        private void UpdateCameraPunch()
        {
            if (_cam == null) return;
            if (_shakeIntensity > 0.001f)
            {
                Vector3 jitter = new Vector3(
                    UnityEngine.Random.Range(-_shakeIntensity, _shakeIntensity),
                    0f,
                    UnityEngine.Random.Range(-_shakeIntensity, _shakeIntensity));
                _cam.transform.SetPositionAndRotation(_camBasePos + jitter, _camBaseRot);
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, Time.deltaTime * 0.65f);
            }
            else if ((_cam.transform.position - _camBasePos).sqrMagnitude > 0.00001f)
            {
                _cam.transform.SetPositionAndRotation(_camBasePos, _camBaseRot);
            }
        }

        private void UpdatePointerAimInput()
        {
            if (!_canShoot || _isAnimating || _boundState == null || _boundState.IsFinished || _cam == null)
            {
                if (_isDraggingAim) { _isDraggingAim = false; HideAimOverlay(); }
                return;
            }

            // Support BOTH Touch (Android/iOS/Mobile WebGL) and Mouse (Desktop)
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && !_isDraggingAim)
                    {
                        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                            continue;
                        TryBeginBoardAim(touch.position, touch.fingerId);
                    }
                    else if (_isDraggingAim && touch.fingerId == _activePointerId)
                    {
                        if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                        {
                            UpdateBoardAimFromScreen(touch.position);
                        }
                        else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        {
                            ReleaseBoardAim();
                        }
                    }
                }
                return;
            }

            if (Input.GetMouseButtonDown(0) && !_isDraggingAim)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                {
                    TryBeginBoardAim(Input.mousePosition, -1);
                }
            }
            else if (_isDraggingAim && _activePointerId == -1)
            {
                if (Input.GetMouseButton(0))
                {
                    UpdateBoardAimFromScreen(Input.mousePosition);
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    ReleaseBoardAim();
                }
            }
        }

        private bool TryScreenToBoardWorld(Vector2 screenPos, out Vector3 worldPt)
        {
            worldPt = Vector3.zero;
            if (_cam == null) return false;
            Ray ray = _cam.ScreenPointToRay(screenPos);
            var boardPlane = new Plane(Vector3.up, Vector3.zero);
            if (boardPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                worldPt = ray.GetPoint(enter);
                return true;
            }
            return false;
        }

        private void TryBeginBoardAim(Vector2 screenPos, int pointerId)
        {
            if (!TryScreenToBoardWorld(screenPos, out Vector3 hit)) return;
            // Accept grab anywhere on the Carrom board or near the striker!
            if (Mathf.Abs(hit.x) > 5.4f || Mathf.Abs(hit.z) > 5.4f) return;

            _sound?.UnlockAudio();
            _isDraggingAim = true;
            _activePointerId = pointerId;
            UpdateBoardAimFromScreen(screenPos);
        }

        private void UpdateBoardAimFromScreen(Vector2 screenPos)
        {
            if (!TryScreenToBoardWorld(screenPos, out Vector3 hit)) return;
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            Vector3 strikerWorld = MicroToWorld(striker.X, striker.Y);

            Vector2 pull = new Vector2(strikerWorld.x - hit.x, strikerWorld.z - hit.z);
            float maxPull = 2.65f;
            float mag = pull.magnitude;

            if (mag < 0.22f)
            {
                // Dragging back inside center ring cleanly cancels the shot!
                _dragPower01 = 0f;
                HideAimOverlay();
                return;
            }

            _dragAimDir = pull / mag;
            float nextPower = Mathf.Clamp01(mag / maxPull);
            if (Mathf.Abs(nextPower - _dragPower01) > 0.06f)
            {
                _sound?.PlayAimTension(nextPower);
            }
            _dragPower01 = nextPower;
            RenderGhostBallAim3D(strikerWorld, _dragAimDir, _dragPower01);

            if (Time.unscaledTime - _lastAimEmitTime >= 0.066f)
            {
                _lastAimEmitTime = Time.unscaledTime;
                OnAimPreviewChanged?.Invoke(
                    _currentSlideMicro,
                    CarromFixedMath.ToMicro(_dragAimDir.x),
                    CarromFixedMath.ToMicro(_dragAimDir.y),
                    CarromFixedMath.ToMicro(_dragPower01));
            }
        }

        private void ReleaseBoardAim()
        {
            _isDraggingAim = false;
            _activePointerId = -99;
            HideAimOverlay();

            if (_dragPower01 < 0.08f || _boundState == null) return;

            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            EmitPowderBurst(MicroToWorld(striker.X, striker.Y), Mathf.RoundToInt(Mathf.Lerp(6f, 16f, _dragPower01)));
            _sound?.PlayStrikerFlick(_dragPower01);

            var cmd = new ShotCommand
            {
                Seat = _boundState.ActiveSeat,
                StrikerSlideMicro = _currentSlideMicro,
                AimDirXMicro = CarromFixedMath.ToMicro(_dragAimDir.x),
                AimDirYMicro = CarromFixedMath.ToMicro(_dragAimDir.y),
                PowerMicro = CarromFixedMath.ToMicro(_dragPower01)
            };
            OnLocalShotCommitted?.Invoke(cmd);
        }

        private void RenderGhostBallAim3D(Vector3 strikerWorld, Vector2 dir, float power01)
        {
            // Render aim overlay strictly above the 0.165f striker & 0.135f coins so ghost-ball & cut arrow are never occluded!
            const float yOverlay = 0.21f;
            Vector3 center = new Vector3(strikerWorld.x, yOverlay, strikerWorld.z);

            // 1. Expanding Antique-Brass Power Ring & Inner Cancel Ring
            float ringR = Mathf.Lerp(0.55f, 1.55f, power01);
            Color ringCol = Color.Lerp(new Color(0.961f, 0.780f, 0.357f, 0.85f), new Color(0.92f, 0.24f, 0.32f, 0.92f), power01);
            SetCircleLine(_powerRingLr, center, ringR, ringCol);
            SetCircleLine(_innerCancelRingLr, center, 0.38f, new Color(0.961f, 0.780f, 0.357f, 0.38f));

            // 2. Crimson Pull Vector behind striker
            float pullLen = power01 * 2.05f;
            Vector3 tail = center - new Vector3(dir.x, 0f, dir.y) * pullLen;
            _pullLineLr.gameObject.SetActive(true);
            _pullLineLr.SetPosition(0, center);
            _pullLineLr.SetPosition(1, tail);
            _pullHandleKnob.gameObject.SetActive(true);
            _pullHandleKnob.position = tail + new Vector3(0f, 0.01f, 0f);

            // 3. Analytical Circle-Cast Ghost-Ball Contact Detection
            float halfBoard = HalfWallNorm * PlayfieldSpan;
            float wallDist = ComputeWallRayDistance(new Vector2(strikerWorld.x, strikerWorld.z), dir, halfBoard - 0.26f);
            bool hitPiece = TryFindFirstPieceImpact(new Vector2(strikerWorld.x, strikerWorld.z), dir, wallDist, out float hitDist, out Vector2 targetPos);

            float maxGuideDist = hitPiece ? hitDist : Mathf.Min(wallDist, 6.2f);
            float dotSpacing = 0.36f;
            int dotCount = Mathf.Min(_sightDots.Count, Mathf.FloorToInt(maxGuideDist / dotSpacing));

            for (int i = 0; i < _sightDots.Count; i++)
            {
                if (i < dotCount)
                {
                    float d = (i + 1) * dotSpacing;
                    Vector3 p = center + new Vector3(dir.x * d, 0f, dir.y * d);
                    _sightDots[i].gameObject.SetActive(true);
                    _sightDots[i].position = p;
                }
                else
                {
                    _sightDots[i].gameObject.SetActive(false);
                }
            }

            if (hitPiece)
            {
                Vector2 ghost2 = new Vector2(strikerWorld.x, strikerWorld.z) + dir * hitDist;
                Vector3 ghost3 = new Vector3(ghost2.x, yOverlay, ghost2.y);
                float strikerR = ((float)_boundState.Pieces[_boundState.Pieces.Count - 1].Radius / 1_000_000f) * PlayfieldSpan;
                SetCircleLine(_ghostBallLr, ghost3, strikerR, new Color(0.10f, 0.68f, 0.38f, 0.92f));

                // Short Golden Target-Coin Cut Deflection Arrow (Carrom Pool gold standard, floating cleanly above coins)
                Vector2 cutDir = (targetPos - ghost2).normalized;
                float cutWall = ComputeWallRayDistance(targetPos, cutDir, halfBoard - 0.12f);
                float cutLen = Mathf.Min(cutWall, 1.55f);
                Vector3 cutStart = new Vector3(targetPos.x + cutDir.x * 0.12f, yOverlay + 0.01f, targetPos.y + cutDir.y * 0.12f);
                Vector3 cutEnd = cutStart + new Vector3(cutDir.x * cutLen, 0f, cutDir.y * cutLen);

                _cutArrowLr.gameObject.SetActive(true);
                _cutArrowLr.SetPosition(0, cutStart);
                _cutArrowLr.SetPosition(1, cutEnd);
                _cutArrowHead.gameObject.SetActive(true);
                _cutArrowHead.position = cutEnd + new Vector3(0f, 0.01f, 0f);
            }
            else
            {
                _ghostBallLr.gameObject.SetActive(false);
                // Show short 1-bounce cushion bank preview when aiming directly at a rail!
                if (wallDist < 6.2f)
                {
                    Vector2 hitPt = new Vector2(strikerWorld.x, strikerWorld.z) + dir * wallDist;
                    Vector2 refl = dir;
                    if (Mathf.Abs(hitPt.x) >= halfBoard - 0.30f) refl.x = -refl.x;
                    else refl.y = -refl.y;

                    Vector3 bStart = new Vector3(hitPt.x, yOverlay, hitPt.y);
                    Vector3 bEnd = bStart + new Vector3(refl.x * 1.45f, 0f, refl.y * 1.45f);
                    _cutArrowLr.gameObject.SetActive(true);
                    _cutArrowLr.SetPosition(0, bStart);
                    _cutArrowLr.SetPosition(1, bEnd);
                    _cutArrowHead.gameObject.SetActive(true);
                    _cutArrowHead.position = bEnd + new Vector3(0f, 0.01f, 0f);
                }
                else
                {
                    _cutArrowLr.gameObject.SetActive(false);
                    _cutArrowHead.gameObject.SetActive(false);
                }
            }
        }

        private bool TryFindFirstPieceImpact(Vector2 origin, Vector2 dir, float maxDist, out float bestT, out Vector2 hitTargetPos)
        {
            bestT = maxDist;
            hitTargetPos = Vector2.zero;
            bool found = false;
            if (_boundState == null) return false;

            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            float sR = ((float)striker.Radius / 1_000_000f) * PlayfieldSpan;

            for (int i = 0; i < _boundState.Pieces.Count - 1; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (p.Pocketed) continue;
                Vector3 wp = MicroToWorld(p.X, p.Y);
                Vector2 p2 = new Vector2(wp.x, wp.z);
                float pR = ((float)p.Radius / 1_000_000f) * PlayfieldSpan;
                float sumR = sR + pR;

                Vector2 toP = p2 - origin;
                float proj = Vector2.Dot(toP, dir);
                if (proj <= 0f) continue;

                float perpSq = toP.sqrMagnitude - proj * proj;
                float sumRSq = sumR * sumR;
                if (perpSq >= sumRSq) continue;

                float hitT = proj - Mathf.Sqrt(sumRSq - perpSq);
                if (hitT > 0.02f && hitT < bestT)
                {
                    bestT = hitT;
                    hitTargetPos = p2;
                    found = true;
                }
            }
            return found;
        }

        private static float ComputeWallRayDistance(Vector2 origin, Vector2 dir, float bound)
        {
            float tx = float.MaxValue;
            float ty = float.MaxValue;
            if (dir.x > 0.0001f) tx = (bound - origin.x) / dir.x;
            else if (dir.x < -0.0001f) tx = (-bound - origin.x) / dir.x;
            if (dir.y > 0.0001f) ty = (bound - origin.y) / dir.y;
            else if (dir.y < -0.0001f) ty = (-bound - origin.y) / dir.y;
            return Mathf.Max(0.1f, Mathf.Min(tx, ty));
        }

        private static void SetCircleLine(LineRenderer lr, Vector3 center, float radius, Color col)
        {
            lr.gameObject.SetActive(true);
            lr.startColor = col;
            lr.endColor = col;
            if (lr.sharedMaterial != null) lr.sharedMaterial.color = col;
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float ang = (i / (float)n) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(ang) * radius, center.y, center.z + Mathf.Sin(ang) * radius));
            }
        }

        private void HideAimOverlay()
        {
            if (_powerRingLr != null) _powerRingLr.gameObject.SetActive(false);
            if (_innerCancelRingLr != null) _innerCancelRingLr.gameObject.SetActive(false);
            if (_pullLineLr != null) _pullLineLr.gameObject.SetActive(false);
            if (_ghostBallLr != null) _ghostBallLr.gameObject.SetActive(false);
            if (_cutArrowLr != null) _cutArrowLr.gameObject.SetActive(false);
            if (_pullHandleKnob != null) _pullHandleKnob.gameObject.SetActive(false);
            if (_cutArrowHead != null) _cutArrowHead.gameObject.SetActive(false);
            for (int i = 0; i < _sightDots.Count; i++)
            {
                if (_sightDots[i] != null) _sightDots[i].gameObject.SetActive(false);
            }
        }

        public void SyncVisualPositionsFromState()
        {
            if (_boundState == null) return;
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D vis) || vis.Root == null) continue;
                vis.Root.SetActive(!p.Pocketed);
                if (!p.Pocketed)
                {
                    vis.Root.transform.localScale = Vector3.one;
                    vis.Root.transform.position = MicroToWorld(p.X, p.Y);
                }
            }
        }

        private void ApplyInterpolatedPositions3D(TrajectoryFrame frameA, TrajectoryFrame frameB, float t)
        {
            int count = Math.Min(frameA.Positions.Length, frameB.Positions.Length);
            for (int i = 0; i < count; i++)
            {
                var a = frameA.Positions[i];
                var b = frameB.Positions[i];
                if (!_pieceVisuals.TryGetValue(a.Id, out PieceVisual3D vis) || vis.Root == null) continue;

                if (b.Pocketed && !a.Pocketed && !_pocketedDuringPlayback.Contains(a.Id))
                {
                    _pocketedDuringPlayback.Add(a.Id);
                    _pocketDrops.Add(new PocketDropAnim3D
                    {
                        PieceId = a.Id,
                        Elapsed = 0f,
                        StartPos = MicroToWorld(a.X, a.Y),
                        PocketPos = MicroToWorld(b.X, b.Y)
                    });
                    continue;
                }

                if (_pocketedDuringPlayback.Contains(a.Id)) continue;

                if (a.Pocketed)
                {
                    if (vis.Root.activeSelf) vis.Root.SetActive(false);
                    continue;
                }

                if (!vis.Root.activeSelf) vis.Root.SetActive(true);
                Vector3 posA = MicroToWorld(a.X, a.Y);
                Vector3 posB = MicroToWorld(b.X, b.Y);
                vis.Root.transform.position = Vector3.LerpUnclamped(posA, posB, t);
            }
        }

        private void UpdatePocketDrops3D()
        {
            if (_pocketDrops.Count == 0) return;
            const float dur = 0.16f;
            for (int i = _pocketDrops.Count - 1; i >= 0; i--)
            {
                var anim = _pocketDrops[i];
                anim.Elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(anim.Elapsed / dur);
                if (_pieceVisuals.TryGetValue(anim.PieceId, out PieceVisual3D vis) && vis.Root != null)
                {
                    Vector3 p = Vector3.Lerp(anim.StartPos, anim.PocketPos, u);
                    p.y = Mathf.Lerp(0f, -0.22f, u * u); // Physically sinks down into the dark recessed corner pocket!
                    vis.Root.transform.position = p;
                    float sc = Mathf.Lerp(1f, 0.52f, u * u);
                    vis.Root.transform.localScale = new Vector3(sc, sc, sc);
                    if (u >= 1f)
                    {
                        vis.Root.SetActive(false);
                        vis.Root.transform.localScale = Vector3.one;
                    }
                }
                if (u >= 1f) _pocketDrops.RemoveAt(i);
                else _pocketDrops[i] = anim;
            }
        }

        private static Vector3 MicroToWorld(long xMicro, long yMicro)
        {
            return new Vector3((float)xMicro / 1_000_000f * PlayfieldSpan, 0f, (float)yMicro / 1_000_000f * PlayfieldSpan);
        }

        private Texture2D GetStrikerTexture(string strikerId)
        {
            if (!string.IsNullOrEmpty(strikerId) && _strikerTextures.TryGetValue(strikerId, out Texture2D tex))
                return tex;
            return _strikerTextures.TryGetValue("striker_cobalt_comet", out Texture2D fb) ? fb : null;
        }

        private Material MakeLitMat(Color c, float smoothness)
        {
            var m = new Material(_litMatBase);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        private static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "CarromQuadNoCollider" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            mesh.normals = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildBoxMesh()
        {
            var mesh = new Mesh { name = "CarromBoxNoCollider" };
            Vector3[] p =
            {
                new Vector3(-0.5f, -0.5f,  0.5f), new Vector3( 0.5f, -0.5f,  0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f), new Vector3(-0.5f,  0.5f,  0.5f),
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3( 0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f, -0.5f), new Vector3(-0.5f,  0.5f, -0.5f)
            };
            mesh.vertices = new[]
            {
                p[4], p[5], p[6], p[7], // Front (-Z)
                p[1], p[0], p[3], p[2], // Back (+Z)
                p[0], p[4], p[7], p[3], // Left (-X)
                p[5], p[1], p[2], p[6], // Right (+X)
                p[7], p[6], p[2], p[3], // Top (+Y)
                p[0], p[1], p[5], p[4]  // Bottom (-Y)
            };
            mesh.normals = new[]
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.up, Vector3.up, Vector3.up, Vector3.up,
                Vector3.down, Vector3.down, Vector3.down, Vector3.down
            };
            var tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int v = f * 4;
                int t = f * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildBeveledCoinSideMesh(int segments)
        {
            var mesh = new Mesh { name = "BeveledCarromCoinSide" };
            int ringVerts = segments + 1;
            var verts = new Vector3[ringVerts * 3];
            var norms = new Vector3[ringVerts * 3];
            var uvs = new Vector2[ringVerts * 3];
            var tris = new int[segments * 12];

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float ang = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang);
                float sz = Mathf.Sin(ang);

                // Ring 0: bottom edge (y=0, r=1.0)
                verts[i] = new Vector3(cx, 0f, sz);
                norms[i] = new Vector3(cx, 0f, sz);
                uvs[i] = new Vector2(u, 0f);

                // Ring 1: upper shoulder (y=0.78, r=1.0)
                verts[ringVerts + i] = new Vector3(cx, 0.78f, sz);
                norms[ringVerts + i] = new Vector3(cx, 0.25f, sz).normalized;
                uvs[ringVerts + i] = new Vector2(u, 0.78f);

                // Ring 2: beveled top rim (y=1.0, r=0.90)
                verts[ringVerts * 2 + i] = new Vector3(cx * 0.90f, 1.0f, sz * 0.90f);
                norms[ringVerts * 2 + i] = new Vector3(cx * 0.45f, 0.89f, sz * 0.45f).normalized;
                uvs[ringVerts * 2 + i] = new Vector2(u, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                // Lower cylindrical wall
                int a = i, b = i + 1, c = ringVerts + i, d = ringVerts + i + 1;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;

                // Upper bevel chamfer
                int e = ringVerts + i, f = ringVerts + i + 1, g = ringVerts * 2 + i, h = ringVerts * 2 + i + 1;
                tris[ti++] = e; tris[ti++] = g; tris[ti++] = f;
                tris[ti++] = f; tris[ti++] = g; tris[ti++] = h;
            }

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildTopDiskMesh(int segments)
        {
            var mesh = new Mesh { name = "CarromCoinTopCap" };
            var verts = new Vector3[segments + 1];
            var norms = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var tris = new int[segments * 3];

            verts[0] = Vector3.zero;
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float ang = ((float)i / segments) * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang);
                float sz = Mathf.Sin(ang);
                verts[i + 1] = new Vector3(cx, 0f, sz);
                norms[i + 1] = Vector3.up;
                uvs[i + 1] = new Vector2(0.5f + cx * 0.485f, 0.5f + sz * 0.485f);

                int next = (i + 1) % segments + 1;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next;
                tris[i * 3 + 2] = i + 1;
            }

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D BuildSoftCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - r) * 2.2f);
                    a = a * a * (3f - 2f * a);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return tex;
        }
    }
}
