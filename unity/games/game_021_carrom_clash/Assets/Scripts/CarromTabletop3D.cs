using System;
using System.Collections.Generic;
using Emperor.CarromClash.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emperor.CarromClash
{
    public enum CarromAimSensitivity
    {
        Low = 0,
        Normal = 1,
        High = 2
    }

    public struct CarromAimTuning
    {
        public float MaxPullWorld;
        public float CancelDeadzoneWorld;
        public float PowerExponent;
        public float FineAngleResponsiveness;
        public float FastAngleResponsiveness;
        public float FineDeltaScale;
    }

    public struct AimStabilitySample
    {
        public float Timestamp;
        public Vector2 Dir;
        public float Power01;
        public bool Valid;
    }

    /// <summary>
    /// Carrom Clash v4.0 — True 3D Procedural Mathematical Carrom Tabletop & Zero-Lag Real-Time Engine.
    /// - 100% From-Scratch Procedural 6-City Carrom Boards (`ProceduralCarromBoardBuilder`) + Sculpted
    ///   Acrylic/Jewel Strikers & Lathe-Turned Coins (`ProceduralCarromPieces3D`) — ZERO AI PNGs, 0.000mm drift!
    /// - Real 3D Recessed Corner Pocket Wells seated directly beneath mathematical hole cutouts.
    /// - Zero-Alloc Real-Time Incremental Fixed-Point Simulation (`CarromEngine.BeginLiveShot` +
    ///   `StepLiveSubstep`) — 0ms release freeze, 0 GC per frame, locked 60/120 FPS, 100% bit-exact server parity.
    /// - Zero-Alloc Pre-Built GPU Frosted Compass Aim Dial & Tapered Amber Pull Handle (no per-frame LineRenderer rebuilds).
    /// </summary>
    public class CarromTabletop3D : MonoBehaviour
    {
        private struct PocketDropAnim3D
        {
            public int PieceId;
            public float Elapsed;
            public Vector3 StartPos;
            public Vector3 PocketPos;
        }

        private sealed class PieceVisual3D
        {
            public GameObject Root;
            public MeshRenderer TopRenderer;
            public MeshRenderer SideRenderer;
            public Transform ShadowTransform;
            public PieceKind Kind;
            public float BaseHeight;
            public float SpinYawDeg;
            public float SpinVelDeg;
            public float MotionShine;
            public float AppliedMotionShine = -1f;
            public Vector3 PrevWorldPos;
            public Vector3 CurrWorldPos;
            public Vector3 LastPos;
        }

        private const float BoardOuterSpan = CarromWorldGeometry.UnityBoardOuterSpan;
        private const float PlayfieldSpan = CarromWorldGeometry.UnityPlayfieldSpan;
        private const float HalfWallNorm = CarromWorldGeometry.HalfWallNorm;

        private GameObject _debugGeoRoot;
        private bool _debugGeometryEnabled = false;

        private Camera _cam;
        private CarromSoundStudio _sound;
        private GameObject _worldRoot;
        private MeshRenderer _loungeBgRenderer;
        private MeshRenderer _boardBedRenderer;
        private MeshRenderer _plinthRenderer;
        private ParticleSystem _powderParticles;

        private Material _unlitTexMatBase;
        private Material _unlitAlphaMatBase;
        private Material _litMatBase;
        private Material _ultraWoodMatBase;
        private Material _turnedPieceMatBase;
        private Mesh _quadMesh;
        private Mesh _boxMesh;
        private Mesh _beveledCoinMesh;
        private Mesh _flatCapMesh;

        private Texture2D _softCircleTex;
        private readonly Dictionary<int, PieceVisual3D> _pieceVisuals = new Dictionary<int, PieceVisual3D>();
        private readonly List<Material> _spawnedPieceMaterials = new List<Material>(64);
        private bool _anyPieceHasShine = false;

        // Pre-built GPU Aim & Turn Overlays (0 per-frame LineRenderer vertex uploads!)
        private GameObject _aimRoot;
        private Transform _frostedAimRingQuad;
        private MeshRenderer _frostedAimRingMr;
        private Transform _pullArrowQuad;
        private MeshRenderer _pullArrowMr;
        private Transform _ghostBallQuad;
        private MeshRenderer _ghostBallMr;
        private Transform _strikerHaloQuad;
        private MeshRenderer _strikerHaloMr;
        private Transform _activeBaselineQuad;
        private MeshRenderer _activeBaselineMr;
        private Transform _cutBeamQuad;
        private MeshRenderer _cutBeamMr;
        private readonly List<Transform> _sightDots = new List<Transform>(30);
        private MaterialPropertyBlock _mpb;
        private MaterialPropertyBlock _shineMpb;
        private int _lastBaselineHaloSeat = -1;
        private int _lastBaselineHaloPlayers = -1;
        private float _lastBaselineHaloAlpha = -1f;
        private static readonly int MotionShinePropId = Shader.PropertyToID("_MotionShine");
        private float _bottomBannerNormInset = 0f;
        private float _topBannerNormInset = 0f;

        // Tactical Match Boosters (Boric Powder / Thunder Power Shot / Pro Sight)
        private bool _armedBoricPowder = false;
        private bool _armedPowerShot = false;
        private bool _armedProSight = false;
        private float _powderVisualLevel = 0f;
        private float _powderVisualTarget = 0f;
        private bool _activeShotIsPower = false;

        private CarromMatchState _boundState;
        private int _localSeat = 0;
        private bool _canShoot = false;
        private long _currentSlideMicro = 0L;
        private readonly long[] _lastPreferredSlideMicro = new long[4];
        private string _equippedBoardId = "board_hinoki_maple";
        private string _equippedStrikerId = "striker_cobalt_comet";
        private string _equippedPuckId = "puck_ivory_obsidian";
        private string _equippedTrailId = "trail_cobalt_spark";
        private TrailRenderer _strikerTrail;
        private bool _isVisible = false;

        public event Action<float> OnStrikerSlideSynced;
        public float CurrentSlideNormalized => Mathf.Clamp((float)_currentSlideMicro / CarromFixedMath.SCALE, -1f, 1f);

        // Touch / Pointer Drag State (Calibrated Precision Filter + Dual-Path Cancel Shot)
        private CarromAimSensitivity _aimSensitivity = CarromAimSensitivity.Normal;
        private bool _isDraggingAim = false;
        private bool _isHoveringCancelZone = false;
        private bool _hasSmoothedAimAngle = false;
        private float _smoothedAimAngleDeg = 0f;
        private int _activePointerId = -99;
        private int _suppressedPointerId = -99;
        private Vector2 _dragAimDir = Vector2.up;
        private float _dragPower01 = 0f;
        private int _lastPowerBand = 0;
        private float _lastAimEmitTime = -10f;
        private long _lastEmittedSlideMicro = long.MinValue;
        private long _lastEmittedAimXMicro = long.MinValue;
        private long _lastEmittedAimYMicro = long.MinValue;
        private long _lastEmittedPowerMicro = long.MinValue;
        private readonly AimStabilitySample[] _aimStabilityRing = new AimStabilitySample[6];
        private int _aimStabilityHead = 0;
        private int _aimStabilityCount = 0;
        private RectTransform _cancelShotHitRect;
        private Camera _cancelShotUiCam;

        // Cross-Board Turn-Pass Striker Glide & Live Opponent Aim Preview State
        private int _lastVisualActiveSeat = -1;
        private bool _isStrikerTurnGliding = false;
        private float _strikerGlideElapsed = 0f;
        private const float StrikerGlideDuration = 0.42f;
        private Vector3 _strikerGlideFrom = Vector3.zero;
        private Vector3 _strikerGlideTo = Vector3.zero;
        private bool _hasOpponentPreview = false;
        private int _opponentPreviewSeat = -1;
        private Vector3 _opponentStrikerTargetPos = Vector3.zero;
        private Vector2 _opponentAimDir = Vector2.down;
        private float _opponentAimPower01 = 0f;
        private float _opponentPreviewExpiresAt = 0f;

        private struct ReturnedPiecePopAnim3D
        {
            public int PieceId;
            public float Elapsed;
        }

        // Zero-Alloc Real-Time Incremental Physics Runner (0ms release delay, locked 60/120 FPS!)
        private readonly CarromEngine.CarromLiveShotSim _liveSim = new CarromEngine.CarromLiveShotSim();
        private bool _isAnimating = false;
        private bool _awaitingShotFinalize = false;
        private float _postDropSettleTimer = 0f;
        private float _substepAccumulator = 0f;
        private float _clackCooldown = 0f;
        private float _wallCooldown = 0f;
        private float _powderWakeTimer = 0f;
        private readonly List<PocketDropAnim3D> _pocketDrops = new List<PocketDropAnim3D>(8);
        private readonly List<ReturnedPiecePopAnim3D> _returnedPiecePops = new List<ReturnedPiecePopAnim3D>(4);
        private readonly HashSet<int> _pocketedDuringShot = new HashSet<int>();
        private readonly HashSet<int> _preFinalizePocketedIds = new HashSet<int>();
        private float _tailSpeedMultiplier = 1f;

        public const float FoulPostDropSettleSec = 0.32f;
        public const float NormalPocketPostDropSettleSec = 0.06f;
        public const float ReturnedCoinPopDurationSec = 0.28f;

        public static bool ShouldWaitBeforeFinalizingShot(int activePocketDropCount, float postDropSettleRemainingSec)
        {
            return activePocketDropCount > 0 || postDropSettleRemainingSec > 0f;
        }

        // Camera Framing, Micro Recoil & Smooth Pass-and-Play Orbit (0° South, 180° North, 90°/270° 2v2)
        private Vector3 _camBasePos = new Vector3(0f, 17.5f, -2.1f);
        private Quaternion _camBaseRot = Quaternion.identity;
        private float _cameraYawDeg = 0f;
        private float _cameraTargetYawDeg = 0f;
        private float _cameraOrbitFromYaw = 0f;
        private float _cameraOrbitElapsed = 1f;
        private const float CameraOrbitDuration = 0.42f;
        private float _shakeIntensity = 0f;
        private int _lastCamW = -1;
        private int _lastCamH = -1;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        private bool _promoCinemaEnabled = false;
        private float _promoCinemaFov = 28f;
        private float _promoCinemaTiltDeg = 28f;
        private float _promoCinemaYawDeg = 0f;
        private float _promoCinemaDist = 14.5f;
        private Vector3 _promoCinemaTarget = Vector3.zero;
#endif

        public bool IsAnimating => _isAnimating;
        public float CurrentCameraYawDeg => _cameraYawDeg;

        public event Action<ShotCommand> OnLocalShotCommitted;
        public event Action<long, long, long, long> OnAimPreviewChanged;
        public event Action<ShotOutcome> OnShotAnimationCompleted;
        public event Action<bool> OnStrikerClearanceChanged;
        public event Action OnBeginAim;
        public event Action<bool, bool> OnAimInteractionChanged;
        public event Action OnAimCanceled;
        public event Action OnQueenPocketedLive;
        public event Action<PieceKind, Vector3> OnPiecePocketedLive;

        public CarromAimSensitivity CurrentAimSensitivity => _aimSensitivity;

        public static CarromAimSensitivity ParseAimSensitivity(string wire)
        {
            if (string.Equals(wire, "low", StringComparison.OrdinalIgnoreCase)) return CarromAimSensitivity.Low;
            if (string.Equals(wire, "high", StringComparison.OrdinalIgnoreCase)) return CarromAimSensitivity.High;
            return CarromAimSensitivity.Normal;
        }

        public static string AimSensitivityToWire(CarromAimSensitivity sensitivity) => sensitivity switch
        {
            CarromAimSensitivity.Low => "low",
            CarromAimSensitivity.High => "high",
            _ => "normal"
        };

        public static CarromAimTuning GetAimTuning(CarromAimSensitivity sensitivity) => sensitivity switch
        {
            CarromAimSensitivity.Low => new CarromAimTuning
            {
                MaxPullWorld = 4.40f,
                CancelDeadzoneWorld = 0.38f,
                PowerExponent = 1.35f,
                FineAngleResponsiveness = 5.5f,
                FastAngleResponsiveness = 16.0f,
                FineDeltaScale = 0.62f
            },
            CarromAimSensitivity.High => new CarromAimTuning
            {
                MaxPullWorld = 3.15f,
                CancelDeadzoneWorld = 0.28f,
                PowerExponent = 1.10f,
                FineAngleResponsiveness = 14.0f,
                FastAngleResponsiveness = 30.0f,
                FineDeltaScale = 1.00f
            },
            _ => new CarromAimTuning
            {
                MaxPullWorld = 3.80f,
                CancelDeadzoneWorld = 0.34f,
                PowerExponent = 1.25f,
                FineAngleResponsiveness = 8.5f,
                FastAngleResponsiveness = 22.0f,
                FineDeltaScale = 0.78f
            }
        };

        public static float EvaluateNormalizedPower(float pullMagnitude, CarromAimTuning tuning)
        {
            if (pullMagnitude <= tuning.CancelDeadzoneWorld) return 0f;
            float span = Mathf.Max(0.25f, tuning.MaxPullWorld - tuning.CancelDeadzoneWorld);
            float linear = Mathf.Clamp01((pullMagnitude - tuning.CancelDeadzoneWorld) / span);
            return Mathf.Pow(linear, Mathf.Max(0.5f, tuning.PowerExponent));
        }

        public static float StepSmoothedAimAngleDeg(float currentDeg, float targetDeg, float dt, CarromAimTuning tuning)
        {
            float delta = Mathf.DeltaAngle(currentDeg, targetDeg);
            float absDelta = Mathf.Abs(delta);
            if (absDelta < 0.001f) return currentDeg;

            // Calm micro-adjustments near pocket angles while tracking wide board sweeps briskly
            float sweepBlend = Mathf.Clamp01((absDelta - 4.0f) / 12.0f);
            float speed = Mathf.Lerp(tuning.FineAngleResponsiveness, tuning.FastAngleResponsiveness, sweepBlend);
            float scale = Mathf.Lerp(tuning.FineDeltaScale, 1.0f, sweepBlend);
            float stepFrac = 1f - Mathf.Exp(-speed * Mathf.Clamp(dt, 0.001f, 0.05f));
            return currentDeg + delta * scale * stepFrac;
        }

        public static bool TrySelectStabilizedReleaseSample(
            AimStabilitySample[] ring,
            int count,
            float nowTime,
            out Vector2 dir,
            out float power01)
        {
            dir = Vector2.up;
            power01 = 0f;
            if (ring == null || count <= 0) return false;

            int cap = Mathf.Min(count, ring.Length);
            int bestIdx = -1;
            float bestDiff = float.MaxValue;
            const float targetLookbackSec = 0.048f;

            for (int i = 0; i < cap; i++)
            {
                AimStabilitySample s = ring[i];
                if (!s.Valid || s.Power01 < 0.06f) continue;
                float age = nowTime - s.Timestamp;
                if (age < 0f || age > 0.14f) continue;
                float diff = Mathf.Abs(age - targetLookbackSec);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIdx = i;
                }
            }

            if (bestIdx >= 0)
            {
                dir = ring[bestIdx].Dir;
                power01 = ring[bestIdx].Power01;
                return true;
            }
            return false;
        }

        public void SetAimSensitivity(CarromAimSensitivity sensitivity)
        {
            _aimSensitivity = sensitivity;
        }

        public void SetCancelShotHitRect(RectTransform rect, Camera uiCam)
        {
            _cancelShotHitRect = rect;
            _cancelShotUiCam = uiCam;
        }

        public void CancelCurrentAim(bool silent = false)
        {
            if (!_isDraggingAim) return;
            _suppressedPointerId = _activePointerId;
            _isDraggingAim = false;
            _isHoveringCancelZone = false;
            _hasSmoothedAimAngle = false;
            _activePointerId = -99;
            _dragPower01 = 0f;
            _lastPowerBand = 0;
            _aimStabilityCount = 0;
            _aimStabilityHead = 0;
            ResetAimPreviewEmitCache();
            HideAimOverlay();
            OnAimInteractionChanged?.Invoke(false, false);
            if (!silent) OnAimCanceled?.Invoke();
        }

        public void Initialize(Camera mainCam, CarromSoundStudio sound)
        {
            _cam = mainCam != null ? mainCam : Camera.main;
            _sound = sound;
            _mpb = new MaterialPropertyBlock();
            _shineMpb = new MaterialPropertyBlock();

            PrepareShadersAndMeshes();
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
                _isAnimating = false;
                _liveSim.Active = false;
                _tailSpeedMultiplier = 1f;
                _substepAccumulator = 0f;
                _isStrikerTurnGliding = false;
                _hasOpponentPreview = false;
                _pocketDrops.Clear();
                _pocketedDuringShot.Clear();
                if (_strikerTrail != null) _strikerTrail.emitting = false;
                bool wasAiming = _isDraggingAim;
                _isDraggingAim = false;
                _isHoveringCancelZone = false;
                _hasSmoothedAimAngle = false;
                _activePointerId = -99;
                _suppressedPointerId = -99;
                _aimStabilityCount = 0;
                HideAimOverlay();
                if (wasAiming) OnAimInteractionChanged?.Invoke(false, false);
                if (_strikerHaloQuad != null) _strikerHaloQuad.gameObject.SetActive(false);
                if (_activeBaselineQuad != null) _activeBaselineQuad.gameObject.SetActive(false);
            }
            else
            {
                ConfigureClubCamera(force: true);
            }
        }

        private void OnDestroy()
        {
            DestroySpawnedPieceMaterials();
            if (_softCircleTex != null) { Destroy(_softCircleTex); _softCircleTex = null; }
            if (_quadMesh != null) { Destroy(_quadMesh); _quadMesh = null; }
            if (_boxMesh != null) { Destroy(_boxMesh); _boxMesh = null; }
            if (_beveledCoinMesh != null) { Destroy(_beveledCoinMesh); _beveledCoinMesh = null; }
            if (_flatCapMesh != null) { Destroy(_flatCapMesh); _flatCapMesh = null; }
        }

        private void DestroySpawnedPieceMaterials()
        {
            for (int i = 0; i < _spawnedPieceMaterials.Count; i++)
            {
                if (_spawnedPieceMaterials[i] != null)
                {
                    Destroy(_spawnedPieceMaterials[i]);
                }
            }
            _spawnedPieceMaterials.Clear();
        }

        private void PrepareShadersAndMeshes()
        {
            Material resUnlitTex = Resources.Load<Material>("Materials/CarromTableUnlitTex");
            Material resUnlitAlpha = Resources.Load<Material>("Materials/CarromTableUnlitAlpha");
            Material resLit = Resources.Load<Material>("Materials/CarromTableLit");
            Material resUltraWood = Resources.Load<Material>("Materials/CarromUltraWood");
            Material resTurnedPiece = Resources.Load<Material>("Materials/CarromTurnedPiece");

            Shader shUnlitTex = Resources.Load<Shader>("Shaders/EmperorCarromUnlitTex")
                ?? Shader.Find("Emperor/CarromUnlitTex")
                ?? Shader.Find("Unlit/Texture")
                ?? Shader.Find("Sprites/Default");
            Shader shUnlitAlpha = Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Transparent")
                ?? shUnlitTex;
            Shader shLit = Resources.Load<Shader>("Shaders/EmperorCarromBevelSideLit")
                ?? Shader.Find("Emperor/CarromBevelSideLit")
                ?? shUnlitTex;
            Shader shUltraWood = Resources.Load<Shader>("Shaders/EmperorCarromUltraWood")
                ?? Shader.Find("Emperor/CarromUltraWood")
                ?? shUnlitTex;
            Shader shTurnedPiece = Resources.Load<Shader>("Shaders/EmperorCarromTurnedPiece")
                ?? Shader.Find("Emperor/CarromTurnedPiece")
                ?? shUnlitAlpha;

            _unlitTexMatBase = resUnlitTex != null && resUnlitTex.shader != null && resUnlitTex.shader.isSupported
                ? new Material(resUnlitTex) : new Material(shUnlitTex);
            _unlitAlphaMatBase = resUnlitAlpha != null && resUnlitAlpha.shader != null && resUnlitAlpha.shader.isSupported
                ? new Material(resUnlitAlpha) : new Material(shUnlitAlpha);
            _litMatBase = resLit != null && resLit.shader != null && resLit.shader.isSupported
                ? new Material(resLit) : new Material(shLit);
            _ultraWoodMatBase = resUltraWood != null && resUltraWood.shader != null && resUltraWood.shader.isSupported
                ? new Material(resUltraWood) : new Material(shUltraWood);
            _turnedPieceMatBase = resTurnedPiece != null && resTurnedPiece.shader != null && resTurnedPiece.shader.isSupported
                ? new Material(resTurnedPiece) : new Material(shTurnedPiece);

            _quadMesh = BuildQuadMesh();
            _boxMesh = BuildBoxMesh();
            _beveledCoinMesh = BuildBeveledCoinSideMesh(28);
            _flatCapMesh = BuildTopDiskMesh(28);
            _softCircleTex = BuildSoftCircleTexture(64);
        }

        private void Build3DTabletopWorld()
        {
            _worldRoot = new GameObject("Carrom3DTabletopWorld");
            _worldRoot.transform.SetParent(transform, false);

            // Crisp Studio Key Light for 3D Lathe Bevels & Carved Frame Plinth
            var keyLightGo = new GameObject("StudioKeyLight", typeof(Light));
            keyLightGo.transform.SetParent(_worldRoot.transform, false);
            keyLightGo.transform.position = new Vector3(-2.6f, 11.5f, 2.4f);
            keyLightGo.transform.rotation = Quaternion.Euler(66f, 22f, 0f);
            var keyLight = keyLightGo.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.96f, 0.90f, 1f);
            keyLight.intensity = 1.05f;
            keyLight.shadows = LightShadows.None;

            RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.54f, 1f);

            // 1. Royal Arcade Illuminated Championship Tabletop Surround (Sapphire Baize + Warm Spotlight + Filigree)
            var bgMat = new Material(_unlitTexMatBase);
            Texture2D royalSurroundTex = Resources.Load<Texture2D>("Art/Backdrops/bg_tabletop_surround");
            bgMat.mainTexture = royalSurroundTex != null ? royalSurroundTex : ProceduralCarromPieces3D.GetRoyalSapphireBackdropTexture();
            bgMat.color = Color.white;
            if (bgMat.HasProperty("_BaseColor")) bgMat.SetColor("_BaseColor", Color.white);
            bgMat.renderQueue = 1990;
            var bgGo = CreateMeshObject("RoyalSapphireSurround", _quadMesh, bgMat, _worldRoot.transform);
            bgGo.transform.position = new Vector3(0f, -0.46f, 0f);
            bgGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            bgGo.transform.localScale = royalSurroundTex != null ? new Vector3(32f, 32f, 1f) : new Vector3(36f, 64f, 1f);
            _loungeBgRenderer = bgGo.GetComponent<MeshRenderer>();

            // 2. Soft Feathered Board Contact Shadow (Zero ugly harsh black rectangle!)
            var bsMat = new Material(_unlitAlphaMatBase);
            bsMat.mainTexture = _softCircleTex;
            bsMat.color = new Color(0.01f, 0.03f, 0.09f, 0.62f);
            bsMat.renderQueue = 2100;
            var boardShadowGo = CreateMeshObject("BoardSoftShadow", _quadMesh, bsMat, _worldRoot.transform);
            boardShadowGo.transform.position = new Vector3(0.05f, -0.43f, -0.18f);
            boardShadowGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            boardShadowGo.transform.localScale = new Vector3(12.6f, 12.6f, 1f);

            // 3. Solid Thick 3D Under-Plinth (visible 3D thickness under camera tilt)
            var plinthMat = MakeLitMat(new Color(0.24f, 0.09f, 0.04f, 1f), 0.32f);
            plinthMat.renderQueue = 2200;
            var plinthGo = CreateMeshObject("CarromBoardPlinth3D", _boxMesh, plinthMat, _worldRoot.transform);
            plinthGo.transform.position = new Vector3(0f, -0.22f, 0f);
            plinthGo.transform.localScale = new Vector3(9.88f, 0.36f, 9.88f);
            _plinthRenderer = plinthGo.GetComponent<MeshRenderer>();

            // 4. 100% Mathematical Procedural Playing Bed — OPAQUE Ultra-Wood URP Shader (ZWrite ON + Warm Lamp + Live Powder Coating!)
            // Guarantees ZERO white pocket artifacts and ZERO transparent depth-sorting issues on North/South coins!
            var bedMat = new Material(_ultraWoodMatBase);
            bedMat.color = Color.white;
            if (bedMat.HasProperty("_BaseColor")) bedMat.SetColor("_BaseColor", Color.white);
            if (bedMat.HasProperty("_PowderAmount")) bedMat.SetFloat("_PowderAmount", 0f);
            bedMat.renderQueue = 2000;
            var bedGo = CreateMeshObject("CarromPlayingBed", _quadMesh, bedMat, _worldRoot.transform);
            bedGo.transform.position = new Vector3(0f, 0.0f, 0f);
            bedGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            bedGo.transform.localScale = new Vector3(BoardOuterSpan, BoardOuterSpan, 1f);
            _boardBedRenderer = bedGo.GetComponent<MeshRenderer>();

            // 6. Boric-Powder 3D Particle System
            BuildBoricPowderParticles();

            // 7. Zero-Alloc Pre-Built GPU Frosted Compass Aim Dial & Overlays
            Build3DAimOverlay();

            // 8. Optional ?debugGeometry=1 Mathematical Alignment Wireframe (derived 100% from CarromWorldGeometry)
            BuildDebugGeometryWireframe();
            bool autoDebug = !string.IsNullOrEmpty(Application.absoluteURL) &&
                             Application.absoluteURL.IndexOf("debugGeometry=1", StringComparison.OrdinalIgnoreCase) >= 0;
            SetDebugGeometryEnabled(autoDebug);

            ApplyBoardVisual();
        }

        public void SetDebugGeometryEnabled(bool enabled)
        {
            _debugGeometryEnabled = enabled;
            if (_debugGeoRoot != null) _debugGeoRoot.SetActive(enabled);
        }

        private void BuildDebugGeometryWireframe()
        {
            _debugGeoRoot = new GameObject("DebugWorldGeometryWireframe");
            _debugGeoRoot.transform.SetParent(_worldRoot.transform, false);
            const float yDbg = 0.22f;

            var cx = CreateDebugLine("DbgCenterX", new Color(0.05f, 0.92f, 0.96f, 0.92f), 0.035f, false, 2);
            cx.SetPosition(0, new Vector3(-0.65f, yDbg, 0f));
            cx.SetPosition(1, new Vector3(0.65f, yDbg, 0f));
            var cz = CreateDebugLine("DbgCenterZ", new Color(0.05f, 0.92f, 0.96f, 0.92f), 0.035f, false, 2);
            cz.SetPosition(0, new Vector3(0f, yDbg, -0.65f));
            cz.SetPosition(1, new Vector3(0f, yDbg, 0.65f));

            for (int i = 0; i < CarromWorldGeometry.Pockets.Length; i++)
            {
                var p = CarromWorldGeometry.Pockets[i];
                Vector3 center = CarromWorldGeometry.MicroToUnityWorld(p.XMicro, p.YMicro, yDbg);
                var cap = CreateDebugLine($"DbgPocketCap_{i}", new Color(1f, 0.25f, 0.35f, 0.92f), 0.032f, true, 28);
                SetDebugCircleLine(cap, center, CarromWorldGeometry.MicroRadiusToUnityWorld(p.CaptureRadiusMicro));
            }

            for (int i = 0; i < CarromWorldGeometry.Baselines.Length; i++)
            {
                var b = CarromWorldGeometry.Baselines[i];
                var bl = CreateDebugLine($"DbgBaseline_{b.Name}", new Color(0.22f, 0.96f, 0.56f, 0.88f), 0.034f, false, 2);
                if (b.IsHorizontal)
                {
                    bl.SetPosition(0, CarromWorldGeometry.MicroToUnityWorld(b.MinMicro, b.FixedMicro, yDbg));
                    bl.SetPosition(1, CarromWorldGeometry.MicroToUnityWorld(b.MaxMicro, b.FixedMicro, yDbg));
                }
                else
                {
                    bl.SetPosition(0, CarromWorldGeometry.MicroToUnityWorld(b.FixedMicro, b.MinMicro, yDbg));
                    bl.SetPosition(1, CarromWorldGeometry.MicroToUnityWorld(b.FixedMicro, b.MaxMicro, yDbg));
                }
            }
            _debugGeoRoot.SetActive(false);
        }

        private LineRenderer CreateDebugLine(string name, Color color, float width, bool loop, int count)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(_debugGeoRoot.transform, false);
            var lr = go.GetComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = count;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.alignment = LineAlignment.TransformZ;
            lr.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mat = new Material(_unlitAlphaMatBase);
            mat.color = color;
            lr.sharedMaterial = mat;
            lr.startColor = color;
            lr.endColor = color;
            return lr;
        }

        private static void SetDebugCircleLine(LineRenderer lr, Vector3 center, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float ang = (i / (float)n) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(ang) * radius, center.y, center.z + Mathf.Sin(ang) * radius));
            }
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
            _powderParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _powderParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(1f, 0.98f, 0.92f, 0.68f);
            main.gravityModifier = 0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = _powderParticles.emission;
            emission.enabled = false;

            var shape = _powderParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var pr = pGo.GetComponent<ParticleSystemRenderer>();
            var pMat = new Material(_unlitAlphaMatBase);
            pMat.mainTexture = _softCircleTex;
            pr.sharedMaterial = pMat;
        }

        private void EmitPowderBurst(Vector3 worldPos, int count)
        {
            if (_powderParticles == null || !_isVisible) return;
            _powderParticles.transform.position = new Vector3(worldPos.x, 0.10f, worldPos.z);
            _powderParticles.Emit(Mathf.Clamp(count, 3, 16));
        }

        private void EmitPocketSparkBurst(Vector3 pocketCenter, PieceKind kind)
        {
            if (_powderParticles == null || !_isVisible) return;
            Color32 sparkCol = kind == PieceKind.Queen
                ? new Color32(255, 92, 128, 255)
                : new Color32(255, 222, 92, 255);
            int burst = kind == PieceKind.Queen ? 22 : 14;
            for (int i = 0; i < burst; i++)
            {
                float ang = (i / (float)burst) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float spd = UnityEngine.Random.Range(1.2f, kind == PieceKind.Queen ? 3.2f : 2.3f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = new Vector3(pocketCenter.x, 0.18f, pocketCenter.z),
                    velocity = new Vector3(Mathf.Cos(ang) * spd, UnityEngine.Random.Range(0.7f, 1.5f), Mathf.Sin(ang) * spd),
                    startColor = sparkCol,
                    startSize = UnityEngine.Random.Range(0.08f, 0.16f),
                    startLifetime = UnityEngine.Random.Range(0.28f, 0.52f)
                };
                _powderParticles.Emit(ep, 1);
            }
        }

        private void Build3DAimOverlay()
        {
            _aimRoot = new GameObject("AimOverlay3D");
            _aimRoot.transform.SetParent(_worldRoot.transform, false);

            // 1. Frosted White-Gold Compass Aiming Dial (renderQueue 3100 — cleanly over coins!)
            var aimMat = new Material(_unlitAlphaMatBase);
            aimMat.mainTexture = ProceduralCarromPieces3D.GetFrostedAimRingTexture();
            aimMat.color = Color.white;
            aimMat.renderQueue = 3100;
            var aimGo = CreateMeshObject("FrostedAimDial", _quadMesh, aimMat, _aimRoot.transform);
            aimGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _frostedAimRingQuad = aimGo.transform;
            _frostedAimRingMr = aimGo.GetComponent<MeshRenderer>();

            // 2. High-Contrast Dual-Layer Power Pull Arrow with Obsidian Outline
            var pullMat = new Material(_unlitAlphaMatBase);
            pullMat.mainTexture = ProceduralCarromPieces3D.GetTaperedPullArrowTexture();
            pullMat.color = Color.white;
            pullMat.renderQueue = 3110;
            var pullGo = CreateMeshObject("TaperedPullArrow", _quadMesh, pullMat, _aimRoot.transform);
            _pullArrowQuad = pullGo.transform;
            _pullArrowMr = pullGo.GetComponent<MeshRenderer>();

            // 3. Dual-Layer Dark-Outlined Ghost-Ball Contact Ring
            var ghostMat = new Material(_unlitAlphaMatBase);
            ghostMat.mainTexture = ProceduralCarromPieces3D.GetDashedGhostRingTexture();
            ghostMat.color = Color.white;
            ghostMat.renderQueue = 3105;
            var ghostGo = CreateMeshObject("GhostBallRing", _quadMesh, ghostMat, _aimRoot.transform);
            ghostGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _ghostBallQuad = ghostGo.transform;
            _ghostBallMr = ghostGo.GetComponent<MeshRenderer>();

            // 4. Subtle Pulsing Turn Halo around Active Striker (GPU quad, 0 LineRenderer thrash!)
            var haloMat = new Material(_unlitAlphaMatBase);
            haloMat.mainTexture = ProceduralCarromPieces3D.GetDashedGhostRingTexture();
            haloMat.color = new Color(0.99f, 0.85f, 0.35f, 0.86f);
            haloMat.renderQueue = 3090;
            var haloGo = CreateMeshObject("ActiveStrikerHalo", _quadMesh, haloMat, _aimRoot.transform);
            haloGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _strikerHaloQuad = haloGo.transform;
            _strikerHaloMr = haloGo.GetComponent<MeshRenderer>();

            // 5. Subtle Glowing Strip strictly inside Active Baseline Rails (renderQueue 2470 — above bed, below coins!)
            var baseMat = new Material(_unlitAlphaMatBase);
            baseMat.color = new Color(0.99f, 0.85f, 0.35f, 0.22f);
            baseMat.renderQueue = 2470;
            var baseGo = CreateMeshObject("ActiveBaselineTint", _quadMesh, baseMat, _aimRoot.transform);
            baseGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _activeBaselineQuad = baseGo.transform;
            _activeBaselineMr = baseGo.GetComponent<MeshRenderer>();

            // 6. High-Contrast Cut Deflection Beam (deep cobalt-obsidian / power tinted)
            var cutMat = new Material(_unlitAlphaMatBase);
            cutMat.color = new Color(0.06f, 0.14f, 0.28f, 0.94f);
            cutMat.renderQueue = 3105;
            var cutGo = CreateMeshObject("CutBeamQuad", _quadMesh, cutMat, _aimRoot.transform);
            _cutBeamQuad = cutGo.transform;
            _cutBeamMr = cutGo.GetComponent<MeshRenderer>();

            // 7. 30 Dual-Layer High-Contrast Sightline Beads (dark obsidian rim + crisp core)
            var dotMat = new Material(_unlitAlphaMatBase);
            dotMat.mainTexture = ProceduralCarromPieces3D.GetHighContrastSightDotTexture();
            dotMat.color = Color.white;
            dotMat.renderQueue = 3105;
            for (int i = 0; i < 30; i++)
            {
                var dGo = CreateMeshObject($"SightDot_{i}", _quadMesh, dotMat, _aimRoot.transform);
                dGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                dGo.transform.localScale = Vector3.one * 0.165f;
                dGo.SetActive(false);
                _sightDots.Add(dGo.transform);
            }

            HideAimOverlay();
        }

        public void SetBoardCameraYaw(float targetYawDeg, bool instant = false)
        {
            float normalized = Mathf.Repeat(targetYawDeg, 360f);
            if (instant)
            {
                _cameraYawDeg = normalized;
                _cameraTargetYawDeg = normalized;
                _cameraOrbitFromYaw = normalized;
                _cameraOrbitElapsed = CameraOrbitDuration;
                ConfigureClubCamera(force: true);
                return;
            }
            _cameraOrbitFromYaw = _cameraYawDeg;
            _cameraTargetYawDeg = normalized;
            _cameraOrbitElapsed = 0f;
        }

        public void SetBottomBannerNormInset(float normInset)
        {
            float clamped = Mathf.Clamp(normInset, 0f, 0.22f);
            if (Mathf.Approximately(clamped, _bottomBannerNormInset)) return;
            _bottomBannerNormInset = clamped;
            ConfigureClubCamera(force: true);
        }

        public void SetTopBannerNormInset(float normInset)
        {
            float clamped = Mathf.Clamp(normInset, 0f, 0.30f);
            if (Mathf.Approximately(clamped, _topBannerNormInset)) return;
            _topBannerNormInset = clamped;
            ConfigureClubCamera(force: true);
        }

        public static void ComputeBoardFraming(
            float aspect,
            float fovDeg,
            float topBannerNormInset,
            float bottomBannerNormInset,
            out float dist,
            out float upShiftWorld)
        {
            float safeAspect = Mathf.Clamp(aspect, 0.38f, 1.4f);
            float halfVFov = fovDeg * 0.5f * Mathf.Deg2Rad;
            float tanHalfV = Mathf.Tan(halfVFov);
            float tanHalfH = tanHalfV * safeAspect;
            float topIn = Mathf.Clamp(topBannerNormInset, 0f, 0.30f);
            float botIn = Mathf.Clamp(bottomBannerNormInset, 0f, 0.22f);

            float distWidth = (5.20f / 0.96f) / tanHalfH;
            if (topIn > 0.0001f)
            {
                // Center the 3D board strictly inside the open felt window between Row-2 HUD bottom (0.858)
                // and Bottom Striker Slider top (0.118) inside SafeAreaRoot, with clean breathing margins.
                float safeTopY = Mathf.Clamp(1f - topIn, 0.70f, 1f);
                float safeBotY = Mathf.Clamp(0.014f + botIn, 0f, 0.24f);
                float safeH = Mathf.Max(0.45f, safeTopY - safeBotY);
                float boardTopLimit = safeBotY + 0.858f * safeH - 0.018f;
                float boardBottomLimit = safeBotY + 0.118f * safeH + 0.022f;
                float availH = Mathf.Max(0.38f, boardTopLimit - boardBottomLimit);
                float targetCenterY = (boardTopLimit + boardBottomLimit) * 0.5f;

                float distHeight = (5.20f / availH) / tanHalfV;
                dist = Mathf.Max(distWidth, distHeight);
                float worldFullHeight = 2f * dist * tanHalfV;
                upShiftWorld = (0.50f - targetCenterY) * worldFullHeight;
            }
            else
            {
                float usableHeightFrac = Mathf.Max(0.46f, 0.58f - botIn * 0.65f);
                float distHeight = (5.20f / usableHeightFrac) / tanHalfV;
                dist = Mathf.Max(distWidth, distHeight);
                upShiftWorld = -0.04f - botIn * 3.8f;
            }
        }

        public void PreviewHighContrastAimForQa(float power01, Vector2 dir)
        {
            if (_boundState == null || _boundState.Pieces == null || _boundState.Pieces.Count == 0) return;
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            Vector3 sPos = MicroToWorld(striker.X, striker.Y);
            RenderProCompassAim3D(sPos, dir.normalized, Mathf.Clamp01(power01));
            OnAimInteractionChanged?.Invoke(true, false);
        }

        public void PreviewCancelHoverForQa()
        {
            if (_boundState == null || _boundState.Pieces == null || _boundState.Pieces.Count == 0) return;
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            Vector3 sPos = MicroToWorld(striker.X, striker.Y);
            RenderCancelZoneDial3D(sPos);
            OnAimInteractionChanged?.Invoke(true, true);
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        public void SetPromoCinemaCameraPose(bool enabled, float fovDeg = 28f, float tiltDeg = 28f, float yawDeg = 0f, float distance = 14.5f, Vector3? target = null)
        {
            _promoCinemaEnabled = enabled;
            _promoCinemaFov = Mathf.Clamp(fovDeg, 16f, 55f);
            _promoCinemaTiltDeg = Mathf.Clamp(tiltDeg, 2f, 80f);
            _promoCinemaYawDeg = yawDeg;
            _promoCinemaDist = Mathf.Max(4f, distance);
            _promoCinemaTarget = target ?? Vector3.zero;
            if (_loungeBgRenderer != null)
            {
                _loungeBgRenderer.transform.localScale = enabled ? new Vector3(44f, 44f, 1f) : new Vector3(26f, 26f, 1f);
            }
            ConfigureClubCamera(force: true);
        }
#endif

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
            _cam.backgroundColor = new Color(0.043f, 0.106f, 0.278f, 1f); // #0B1B47 Royal Arcade Deep Cobalt Surround

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if (_promoCinemaEnabled)
            {
                _cam.fieldOfView = _promoCinemaFov;
                float cTilt = _promoCinemaTiltDeg * Mathf.Deg2Rad;
                float cYaw = _promoCinemaYawDeg * Mathf.Deg2Rad;
                Vector3 cOffset = new Vector3(
                    -Mathf.Sin(cYaw) * _promoCinemaDist * Mathf.Sin(cTilt),
                    _promoCinemaDist * Mathf.Cos(cTilt),
                    -Mathf.Cos(cYaw) * _promoCinemaDist * Mathf.Sin(cTilt));
                Vector3 cUp = new Vector3(Mathf.Sin(cYaw), 0f, Mathf.Cos(cYaw));
                _camBasePos = _promoCinemaTarget + cOffset;
                _camBaseRot = Quaternion.LookRotation(_promoCinemaTarget - _camBasePos, cUp);
                _cam.transform.SetPositionAndRotation(_camBasePos, _camBaseRot);
                return;
            }
#endif

            float aspect = Mathf.Clamp((float)Mathf.Max(1, w) / Mathf.Max(1, h), 0.38f, 1.4f);
            ComputeBoardFraming(aspect, _cam.fieldOfView, _topBannerNormInset, _bottomBannerNormInset, out float dist, out float upShiftWorld);

            float tiltRad = 5.5f * Mathf.Deg2Rad;
            float yawRad = _cameraYawDeg * Mathf.Deg2Rad;
            Vector3 orbitOffset = new Vector3(
                -Mathf.Sin(yawRad) * dist * Mathf.Sin(tiltRad),
                dist * Mathf.Cos(tiltRad),
                -Mathf.Cos(yawRad) * dist * Mathf.Sin(tiltRad));
            Vector3 upDir = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            Vector3 lookTarget = upDir * upShiftWorld;
            _camBasePos = lookTarget + orbitOffset;
            _camBaseRot = Quaternion.LookRotation(lookTarget - _camBasePos, upDir);
            _cam.transform.SetPositionAndRotation(_camBasePos, _camBaseRot);
        }

        public void ApplyBoardTheme(string boardCosmeticId, string strikerCosmeticId)
        {
            ApplyEquippedCosmetics(boardCosmeticId, strikerCosmeticId, _equippedPuckId, _equippedTrailId);
        }

        public void ApplyEquippedCosmetics(string boardCosmeticId, string strikerCosmeticId, string puckCosmeticId, string trailCosmeticId)
        {
            if (!string.IsNullOrEmpty(boardCosmeticId)) _equippedBoardId = boardCosmeticId;
            if (!string.IsNullOrEmpty(strikerCosmeticId)) _equippedStrikerId = strikerCosmeticId;
            if (!string.IsNullOrEmpty(puckCosmeticId)) _equippedPuckId = puckCosmeticId;
            if (!string.IsNullOrEmpty(trailCosmeticId)) _equippedTrailId = trailCosmeticId;

            ApplyBoardVisual();

            if (_pieceVisuals.TryGetValue(99, out PieceVisual3D sv) && sv.TopRenderer != null && sv.TopRenderer.sharedMaterial != null)
            {
                Texture2D sTex = ProceduralCarromPieces3D.GetStrikerTexture(_equippedStrikerId);
                if (sTex != null) sv.TopRenderer.sharedMaterial.mainTexture = sTex;
            }
            ApplyPuckAndTrailVisuals();
        }

        private void ApplyPuckAndTrailVisuals()
        {
            Color whiteTint = Color.white;
            Color whiteSide = new Color(0.62f, 0.48f, 0.30f, 1f);
            Color blackTint = Color.white;
            Color blackSide = new Color(0.18f, 0.22f, 0.29f, 1f);

            switch (_equippedPuckId)
            {
                case "puck_jade_lotus":
                    whiteTint = new Color(0.86f, 0.96f, 0.90f, 1f);
                    whiteSide = new Color(0.32f, 0.56f, 0.44f, 1f);
                    blackTint = new Color(0.76f, 0.96f, 0.88f, 1f);
                    blackSide = new Color(0.10f, 0.26f, 0.21f, 1f);
                    break;
                case "puck_royal_amber":
                    whiteTint = new Color(1.00f, 0.91f, 0.72f, 1f);
                    whiteSide = new Color(0.74f, 0.53f, 0.20f, 1f);
                    blackTint = new Color(0.96f, 0.86f, 0.76f, 1f);
                    blackSide = new Color(0.28f, 0.16f, 0.09f, 1f);
                    break;
                case "puck_nebula_prism":
                    whiteTint = new Color(0.90f, 0.89f, 1.00f, 1f);
                    whiteSide = new Color(0.45f, 0.44f, 0.68f, 1f);
                    blackTint = new Color(0.84f, 0.86f, 1.00f, 1f);
                    blackSide = new Color(0.15f, 0.17f, 0.34f, 1f);
                    break;
            }

            foreach (var kv in _pieceVisuals)
            {
                var pv = kv.Value;
                if (pv.Kind == PieceKind.White)
                {
                    if (pv.TopRenderer != null && pv.TopRenderer.sharedMaterial != null) pv.TopRenderer.sharedMaterial.color = whiteTint;
                    if (pv.SideRenderer != null && pv.SideRenderer.sharedMaterial != null) pv.SideRenderer.sharedMaterial.color = whiteSide;
                }
                else if (pv.Kind == PieceKind.Black)
                {
                    if (pv.TopRenderer != null && pv.TopRenderer.sharedMaterial != null) pv.TopRenderer.sharedMaterial.color = blackTint;
                    if (pv.SideRenderer != null && pv.SideRenderer.sharedMaterial != null) pv.SideRenderer.sharedMaterial.color = blackSide;
                }
            }

            if (_strikerTrail != null)
            {
                Color cStart;
                Color cEnd;
                switch (_equippedTrailId)
                {
                    case "trail_jade_petal":
                        cStart = new Color(0.20f, 0.86f, 0.58f, 0.62f);
                        cEnd = new Color(0.10f, 0.52f, 0.35f, 0f);
                        break;
                    case "trail_gold_kintsugi":
                        cStart = new Color(0.95f, 0.78f, 0.34f, 0.68f);
                        cEnd = new Color(0.76f, 0.52f, 0.14f, 0f);
                        break;
                    case "trail_aurora_ribbon":
                        cStart = new Color(0.56f, 0.68f, 0.98f, 0.66f);
                        cEnd = new Color(0.76f, 0.36f, 0.92f, 0f);
                        break;
                    default:
                        cStart = new Color(0.35f, 0.68f, 0.98f, 0.56f);
                        cEnd = new Color(0.16f, 0.36f, 0.78f, 0f);
                        break;
                }
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(cStart, 0f), new GradientColorKey(cEnd, 1f) },
                    new[] { new GradientAlphaKey(cStart.a, 0f), new GradientAlphaKey(0f, 1f) }
                );
                _strikerTrail.colorGradient = grad;
            }
        }

        private void ApplyBoardVisual()
        {
            CarromBoardStyleDef style = ProceduralCarromBoardBuilder.GetStyle(_equippedBoardId);
            if (_boardBedRenderer != null && _boardBedRenderer.sharedMaterial != null)
            {
                Texture2D bTex = ProceduralCarromBoardBuilder.GetOrCreateTabletopTexture(_equippedBoardId, 512);
                _boardBedRenderer.sharedMaterial.mainTexture = bTex;
                if (_boardBedRenderer.sharedMaterial.HasProperty("_BaseMap"))
                    _boardBedRenderer.sharedMaterial.SetTexture("_BaseMap", bTex);
            }
            if (_plinthRenderer != null && _plinthRenderer.sharedMaterial != null)
            {
                _plinthRenderer.sharedMaterial.color = style.FrameDark;
                if (_plinthRenderer.sharedMaterial.HasProperty("_BaseColor"))
                    _plinthRenderer.sharedMaterial.SetColor("_BaseColor", style.FrameDark);
            }
        }

        public void BindMatchState(CarromMatchState state, int localSeat, bool canShoot, string strikerCosmeticId = "striker_cobalt_comet")
        {
            _boundState = state;
            _localSeat = localSeat;
            _canShoot = canShoot;
            _equippedStrikerId = string.IsNullOrEmpty(strikerCosmeticId) ? "striker_cobalt_comet" : strikerCosmeticId;
            _isAnimating = false;
            _awaitingShotFinalize = false;
            _postDropSettleTimer = 0f;
            _liveSim.Active = false;
            _substepAccumulator = 0f;
            _armedBoricPowder = false;
            _armedPowerShot = false;
            _armedProSight = false;
            _activeShotIsPower = false;
            _powderVisualLevel = 0f;
            _powderVisualTarget = 0f;
            if (_boardBedRenderer != null && _boardBedRenderer.sharedMaterial != null && _boardBedRenderer.sharedMaterial.HasProperty("_PowderAmount"))
            {
                _boardBedRenderer.sharedMaterial.SetFloat("_PowderAmount", 0f);
            }
            _pocketDrops.Clear();
            _returnedPiecePops.Clear();
            _pocketedDuringShot.Clear();
            bool wasAiming = _isDraggingAim;
            _isDraggingAim = false;
            _isHoveringCancelZone = false;
            _hasSmoothedAimAngle = false;
            _activePointerId = -99;
            _suppressedPointerId = -99;
            _aimStabilityCount = 0;
            _isStrikerTurnGliding = false;
            _hasOpponentPreview = false;
            _lastVisualActiveSeat = state.ActiveSeat;
            HideAimOverlay();
            if (wasAiming) OnAimInteractionChanged?.Invoke(false, false);
            Array.Clear(_lastPreferredSlideMicro, 0, _lastPreferredSlideMicro.Length);
            _currentSlideMicro = CarromEngine.FindNearestValidStrikerSlide(state, state.ActiveSeat, 0L);
            if (state.Pieces.Count > 0)
            {
                Vec2Micro initStrikerPos = CarromEngine.GetStrikerBaselinePosition(state.ActiveSeat, state.PlayerCount, _currentSlideMicro);
                PieceState initStriker = state.Pieces[state.Pieces.Count - 1];
                initStriker.X = initStrikerPos.X;
                initStriker.Y = initStrikerPos.Y;
            }

            foreach (var kv in _pieceVisuals)
            {
                if (kv.Value.Root != null) Destroy(kv.Value.Root);
            }
            _pieceVisuals.Clear();
            DestroySpawnedPieceMaterials();
            _anyPieceHasShine = false;

            Texture2D whiteTex = ProceduralCarromPieces3D.GetWhiteCoinTexture();
            Texture2D blackTex = ProceduralCarromPieces3D.GetBlackCoinTexture();
            Texture2D queenTex = ProceduralCarromPieces3D.GetQueenTexture();
            Texture2D strikerTex = ProceduralCarromPieces3D.GetStrikerTexture(_equippedStrikerId);

            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                float baseWorldRadius = CarromWorldGeometry.MicroRadiusToUnityWorld(p.Radius);
                float visualRadius = p.Kind == PieceKind.Striker ? baseWorldRadius * 1.045f : baseWorldRadius * 1.032f;
                float height = p.Kind == PieceKind.Striker ? 0.178f : 0.142f;

                var root = new GameObject($"Coin3D_{p.Id}_{p.Kind}");
                root.transform.SetParent(_worldRoot.transform, false);

                // Grounded 3D contact shadow (crisp contact depth for glossy coins & striker!)
                var shMat = new Material(_unlitAlphaMatBase);
                _spawnedPieceMaterials.Add(shMat);
                shMat.mainTexture = _softCircleTex;
                float shadowAlpha = p.Kind == PieceKind.White ? 0.58f : (p.Kind == PieceKind.Striker ? 0.56f : 0.52f);
                shMat.color = new Color(0.02f, 0.01f, 0.005f, shadowAlpha);
                shMat.renderQueue = 2500;
                var shadowGo = CreateMeshObject("Shadow", _quadMesh, shMat, root.transform);
                shadowGo.transform.localPosition = new Vector3(0.055f, 0.005f, -0.065f);
                shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shadowGo.transform.localScale = Vector3.one * (visualRadius * 2.34f);

                // 3D Lathe-Turned Beveled Side Wall
                var sideGo = new GameObject("BevelBody", typeof(MeshFilter), typeof(MeshRenderer));
                sideGo.transform.SetParent(root.transform, false);
                sideGo.transform.localPosition = Vector3.zero;
                sideGo.transform.localScale = new Vector3(visualRadius, height, visualRadius);
                sideGo.GetComponent<MeshFilter>().sharedMesh = _beveledCoinMesh;
                Color sideCol = p.Kind switch
                {
                    PieceKind.White => new Color(0.62f, 0.48f, 0.30f, 1f),
                    PieceKind.Black => new Color(0.18f, 0.22f, 0.29f, 1f),
                    PieceKind.Queen => new Color(0.82f, 0.11f, 0.25f, 1f),
                    _ => new Color(0.88f, 0.90f, 0.94f, 1f)
                };
                var sideMr = sideGo.GetComponent<MeshRenderer>();
                var sideMat = MakeLitMat(sideCol, p.Kind == PieceKind.Striker ? 0.85f : 0.68f);
                _spawnedPieceMaterials.Add(sideMat);
                sideMat.renderQueue = 2550;
                sideMr.sharedMaterial = sideMat;

                // Sculpted Procedural Top Face Cap with Dual-Lobe Lacquered Specular Dome (renderQueue 3000!)
                var topGo = new GameObject("TopArtCap", typeof(MeshFilter), typeof(MeshRenderer));
                topGo.transform.SetParent(root.transform, false);
                topGo.transform.localPosition = new Vector3(0f, height + 0.002f, 0f);
                topGo.transform.localScale = new Vector3(visualRadius * 0.988f, 1f, visualRadius * 0.988f);
                topGo.GetComponent<MeshFilter>().sharedMesh = _flatCapMesh;
                var topMr = topGo.GetComponent<MeshRenderer>();
                var topMat = new Material(_turnedPieceMatBase);
                _spawnedPieceMaterials.Add(topMat);
                topMat.renderQueue = 3000;
                topMat.mainTexture = p.Kind switch
                {
                    PieceKind.White => whiteTex,
                    PieceKind.Black => blackTex,
                    PieceKind.Queen => queenTex,
                    _ => strikerTex
                };
                topMat.color = Color.white;
                if (topMat.HasProperty("_SpecBoost"))
                    topMat.SetFloat("_SpecBoost", p.Kind == PieceKind.Striker ? 0.28f : p.Kind == PieceKind.Queen ? 0.26f : 0.22f);
                if (topMat.HasProperty("_MotionShine"))
                    topMat.SetFloat("_MotionShine", 0f);
                if (topMat.HasProperty("_PowerGlow"))
                    topMat.SetFloat("_PowerGlow", 0f);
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

                if (p.Kind == PieceKind.Striker)
                {
                    var trailGo = new GameObject("StrikerMotionTrail");
                    trailGo.transform.SetParent(root.transform, false);
                    trailGo.transform.localPosition = new Vector3(0f, height * 0.55f, 0f);
                    _strikerTrail = trailGo.AddComponent<TrailRenderer>();
                    _strikerTrail.time = 0.22f;
                    _strikerTrail.minVertexDistance = 0.05f;
                    _strikerTrail.startWidth = visualRadius * 1.15f;
                    _strikerTrail.endWidth = 0.03f;
                    _strikerTrail.numCapVertices = 4;
                    _strikerTrail.alignment = LineAlignment.TransformZ;
                    trailGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var trMat = new Material(_unlitAlphaMatBase);
                    _spawnedPieceMaterials.Add(trMat);
                    trMat.mainTexture = null;
                    trMat.color = Color.white;
                    trMat.renderQueue = 2650;
                    _strikerTrail.sharedMaterial = trMat;
                    _strikerTrail.emitting = false;
                }
            }

            ApplyPuckAndTrailVisuals();
            SyncVisualPositionsFromState();
            OnStrikerClearanceChanged?.Invoke(true);
        }

        public void SetCanShoot(bool canShoot)
        {
            bool wasCanShoot = _canShoot;
            _canShoot = canShoot;
            if (!canShoot)
            {
                bool wasAiming = _isDraggingAim;
                _isDraggingAim = false;
                _isHoveringCancelZone = false;
                _hasSmoothedAimAngle = false;
                _activePointerId = -99;
                _suppressedPointerId = -99;
                _aimStabilityCount = 0;
                HideAimOverlay();
                if (wasAiming) OnAimInteractionChanged?.Invoke(false, false);
            }
            else if (!wasCanShoot && _boundState != null && !_isAnimating && _boundState.ActiveSeat == _localSeat)
            {
                RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);
            }
        }

        public void CancelLiveAnimationForSync()
        {
            _isAnimating = false;
            _awaitingShotFinalize = false;
            _postDropSettleTimer = 0f;
            _liveSim.Active = false;
            _tailSpeedMultiplier = 1f;
            _substepAccumulator = 0f;
            _pocketedDuringShot.Clear();
            _returnedPiecePops.Clear();
            bool wasAiming = _isDraggingAim;
            _isDraggingAim = false;
            _isHoveringCancelZone = false;
            _hasSmoothedAimAngle = false;
            _activePointerId = -99;
            _suppressedPointerId = -99;
            _aimStabilityCount = 0;
            _isStrikerTurnGliding = false;
            _hasOpponentPreview = false;
            ResetAimPreviewEmitCache();
            PrunePocketDropsForActivePieces();
            if (_strikerTrail != null) _strikerTrail.emitting = false;
            HideAimOverlay();
            if (wasAiming) OnAimInteractionChanged?.Invoke(false, false);
        }

        /// <summary>
        /// True when a running pocket-drop animation belongs to a piece that is no longer pocketed in the
        /// authoritative state (fouled striker returned to baseline, penalty coin or uncovered Queen returned to center).
        /// Such animations must be cancelled, otherwise they drag the returned piece back into the pocket and hide it.
        /// </summary>
        public static bool IsPocketDropStale(CarromMatchState state, int pieceId)
        {
            if (state == null) return false;
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                if (state.Pieces[i].Id == pieceId) return !state.Pieces[i].Pocketed;
            }
            return true;
        }

        public bool HasActivePocketDrop(int pieceId)
        {
            for (int i = 0; i < _pocketDrops.Count; i++)
            {
                if (_pocketDrops[i].PieceId == pieceId) return true;
            }
            return false;
        }

        private void PrunePocketDropsForActivePieces()
        {
            if (_pocketDrops.Count == 0 || _boundState == null) return;
            for (int i = _pocketDrops.Count - 1; i >= 0; i--)
            {
                int pieceId = _pocketDrops[i].PieceId;
                if (!IsPocketDropStale(_boundState, pieceId)) continue;
                RestorePieceVisualAfterCancelledDrop(pieceId);
                _pocketDrops.RemoveAt(i);
            }
        }

        private void RestorePieceVisualAfterCancelledDrop(int pieceId)
        {
            if (!_pieceVisuals.TryGetValue(pieceId, out PieceVisual3D vis) || vis.Root == null) return;
            vis.Root.transform.localScale = Vector3.one;
            if (vis.TopRenderer != null && vis.TopRenderer.sharedMaterial != null)
            {
                Color c = vis.TopRenderer.sharedMaterial.color;
                c.a = 1f;
                vis.TopRenderer.sharedMaterial.color = c;
            }
            if (!vis.Root.activeSelf) vis.Root.SetActive(true);
        }

        /// <summary>
        /// Once the match result is already confirmed, plays the remaining exact 240Hz substeps at 3x visual speed
        /// so stray coins settle briskly instead of dragging the Victory transition out for several seconds.
        /// </summary>
        public void AccelerateTailForConfirmedFinish()
        {
            if (_isAnimating) _tailSpeedMultiplier = 3f;
        }

        private void ResetAimPreviewEmitCache()
        {
            _lastEmittedSlideMicro = long.MinValue;
            _lastEmittedAimXMicro = long.MinValue;
            _lastEmittedAimYMicro = long.MinValue;
            _lastEmittedPowerMicro = long.MinValue;
        }

        private void TryEmitAimPreview(long slideMicro, long aimXMicro, long aimYMicro, long powerMicro, float minIntervalSec)
        {
            float now = Time.unscaledTime;
            if (now - _lastAimEmitTime < minIntervalSec) return;

            if (_lastEmittedSlideMicro != long.MinValue)
            {
                long dSlide = Math.Abs(slideMicro - _lastEmittedSlideMicro);
                long dAimX = Math.Abs(aimXMicro - _lastEmittedAimXMicro);
                long dAimY = Math.Abs(aimYMicro - _lastEmittedAimYMicro);
                long dPow = Math.Abs(powerMicro - _lastEmittedPowerMicro);
                if (dSlide < 12_000L && dAimX < 18_000L && dAimY < 18_000L && dPow < 25_000L)
                {
                    return;
                }
            }

            _lastAimEmitTime = now;
            _lastEmittedSlideMicro = slideMicro;
            _lastEmittedAimXMicro = aimXMicro;
            _lastEmittedAimYMicro = aimYMicro;
            _lastEmittedPowerMicro = powerMicro;
            OnAimPreviewChanged?.Invoke(slideMicro, aimXMicro, aimYMicro, powerMicro);
        }

        public static long ComputeSlideMicroFromPosition(Vec2Micro pos, int seat, int playerCount)
        {
            long halfSpan = CarromEngine.BASELINE_HALF_SPAN;
            if (halfSpan <= 0L) return 0L;
            long offset;
            if (playerCount >= 3)
            {
                offset = (((seat % 4) + 4) % 4) switch
                {
                    0 => pos.X,
                    1 => pos.Y,
                    2 => -pos.X,
                    _ => -pos.Y
                };
            }
            else
            {
                offset = (seat % 2 == 0) ? pos.X : -pos.X;
            }
            long slide = (offset * CarromFixedMath.SCALE) / halfSpan;
            return CarromFixedMath.Clamp(slide, -CarromFixedMath.SCALE, CarromFixedMath.SCALE);
        }

        /// <summary>
        /// Places the active seat's striker at (or nearest clear spot to) that seat's remembered left/right corner
        /// and emits OnStrikerSlideSynced so the bottom slider knob ALWAYS matches the board striker 1:1.
        /// </summary>
        public void RestoreStrikerToPreferredBaseline(bool usePreferredSeatCorner = true)
        {
            if (_boundState == null || _boundState.Pieces.Count == 0) return;
            _isStrikerTurnGliding = false;
            PrunePocketDropsForActivePieces();
            int seat = _boundState.ActiveSeat;
            long desired = usePreferredSeatCorner ? _lastPreferredSlideMicro[seat & 3] : 0L;
            long safeSlide = CarromEngine.FindNearestValidStrikerSlide(_boundState, seat, desired);
            _currentSlideMicro = safeSlide;
            if (usePreferredSeatCorner)
            {
                _lastPreferredSlideMicro[seat & 3] = safeSlide;
            }
            Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(seat, _boundState.PlayerCount, safeSlide);
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            striker.X = pos.X;
            striker.Y = pos.Y;
            striker.Pocketed = false;
            SyncVisualPositionsFromState(animateStrikerGlide: false);
            OnStrikerClearanceChanged?.Invoke(true);
            OnStrikerSlideSynced?.Invoke(CurrentSlideNormalized);
        }

        public void SetLocalSeatForPassAndPlay(int localSeat, bool rotateCameraToSeat = false)
        {
            _localSeat = localSeat;
            _isDraggingAim = false;
            HideAimOverlay();
            if (_boundState == null) return;
            RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);

            if (rotateCameraToSeat)
            {
                SetBoardCameraYaw(ComputeCameraYawForSeat(_boundState.ActiveSeat, _boundState.PlayerCount), instant: false);
            }
            else
            {
                SetBoardCameraYaw(0f, instant: false);
            }
        }

        public static float ComputeCameraYawForSeat(int seat, int playerCount)
        {
            if (playerCount >= 3)
            {
                return (((seat % 4) + 4) % 4) switch
                {
                    0 => 0f,
                    1 => 270f,
                    2 => 180f,
                    _ => 90f
                };
            }
            return (seat % 2 == 0) ? 0f : 180f;
        }

        public void SetLocalSeat(int seat) => SetLocalSeatForPassAndPlay(seat, rotateCameraToSeat: false);

        public void SetStrikerSlideNormalized(float slideMinus1ToPlus1)
        {
            if (_boundState == null || _isAnimating || !_canShoot) return;
            _isStrikerTurnGliding = false;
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
            _lastPreferredSlideMicro[_boundState.ActiveSeat & 3] = nextSlide;
            Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(_boundState.ActiveSeat, _boundState.PlayerCount, _currentSlideMicro);
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            striker.X = pos.X;
            striker.Y = pos.Y;
            SyncVisualPositionsFromState(animateStrikerGlide: false);
            SetPieceMotionShine(99, 0.55f);
            OnStrikerSlideSynced?.Invoke(CurrentSlideNormalized);
            TryEmitAimPreview(_currentSlideMicro, 0L, 0L, 0L, 0.16f);
        }

        /// <summary>
        /// Smoothly glides the striker from its previous board location to the newly active player's baseline
        /// with a crisp subtle vertical lift arc so players visibly watch the striker pass side-to-side!
        /// </summary>
        public void TriggerStrikerTurnPassGlide(Vector3 fromWorld, Vector3 toWorld)
        {
            if ((toWorld - fromWorld).sqrMagnitude < 0.04f) return;
            _isStrikerTurnGliding = true;
            _strikerGlideElapsed = 0f;
            _strikerGlideFrom = fromWorld;
            _strikerGlideTo = toWorld;
            _sound?.PlayTurnPassGlide();
        }

        /// <summary>
        /// Renders real-time opponent striker baseline sliding and subtle aim pullback ring (Online AIM_PREVIEW & Offline Bot telegraph).
        /// </summary>
        public void ShowOpponentAimPreview(int seat, long strikerSlideMicro, long aimDirXMicro, long aimDirYMicro, long powerMicro)
        {
            if (_boundState == null || _isAnimating || _boundState.Pieces.Count == 0) return;
            if (seat == _localSeat && _canShoot) return;

            long clampedSlide = CarromFixedMath.Clamp(strikerSlideMicro, -CarromFixedMath.SCALE, CarromFixedMath.SCALE);
            Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(seat, _boundState.PlayerCount, clampedSlide);
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            striker.X = pos.X;
            striker.Y = pos.Y;
            striker.Pocketed = false;

            _hasOpponentPreview = true;
            _opponentPreviewSeat = seat;
            _opponentStrikerTargetPos = MicroToWorld(pos.X, pos.Y);
            _opponentAimPower01 = Mathf.Clamp01((float)powerMicro / CarromFixedMath.SCALE);
            Vector2 rawDir = new Vector2((float)aimDirXMicro / CarromFixedMath.SCALE, (float)aimDirYMicro / CarromFixedMath.SCALE);
            if (rawDir.sqrMagnitude > 0.0001f) _opponentAimDir = rawDir.normalized;
            _opponentPreviewExpiresAt = Time.unscaledTime + 2.4f;

            if (_pieceVisuals.TryGetValue(99, out PieceVisual3D vis) && vis.Root != null && !vis.Root.activeSelf)
            {
                vis.Root.SetActive(true);
            }
        }

        public void ClearOpponentAimPreview()
        {
            _hasOpponentPreview = false;
            _opponentAimPower01 = 0f;
            if (!_isDraggingAim) HideAimOverlay();
        }

        /// <summary>
        /// Zero-Lag Real-Time Incremental Shot Launcher: starts immediately on Frame 0 (0ms freeze, 0 GC!)
        /// and advances exact deterministic 240Hz fixed-point substeps smoothly across render frames.
        /// </summary>
        public void SetBoricPowderArmed(bool armed, bool triggerSprinkle = true)
        {
            _armedBoricPowder = armed;
            if (armed && triggerSprinkle)
            {
                TriggerBoricPowderVisual(playSfx: true);
            }
            UpdatePowderVisualTarget();
        }

        public void SetPowerShotArmed(bool armed)
        {
            _armedPowerShot = armed;
            UpdateStrikerPowerGlow();
            if (armed) _sound?.PlayAimTension(1.0f);
        }

        public void SetProSightArmed(bool armed)
        {
            _armedProSight = armed;
            if (armed) _sound?.PlayTap();
        }

        public void ClearArmedTactics()
        {
            _armedBoricPowder = false;
            _armedPowerShot = false;
            _armedProSight = false;
            UpdateStrikerPowerGlow();
            UpdatePowderVisualTarget();
        }

        public void TriggerBoricPowderVisual(bool playSfx = true)
        {
            _powderVisualTarget = 1.0f;
            if (playSfx) _sound?.PlayPowderSprinkle();
            if (_powderParticles == null || !_isVisible) return;
            // Realistic tournament powder dusting across the center & 4 quadrants of the board
            Vector3[] dustSpots =
            {
                Vector3.zero,
                new Vector3(-1.45f, 0f, -1.35f),
                new Vector3(1.45f, 0f, -1.35f),
                new Vector3(1.45f, 0f, 1.35f),
                new Vector3(-1.45f, 0f, 1.35f)
            };
            for (int i = 0; i < dustSpots.Length; i++)
            {
                EmitPowderBurst(dustSpots[i], 10);
            }
        }

        private void UpdatePowderVisualTarget()
        {
            bool hasActivePowder = _armedBoricPowder || (_boundState != null && _boundState.PowderTurnsRemaining > 0);
            _powderVisualTarget = hasActivePowder ? (_armedBoricPowder || (_boundState != null && _boundState.PowderTurnsRemaining >= 2) ? 1.0f : 0.62f) : 0f;
        }

        private void UpdateStrikerPowerGlow()
        {
            if (_pieceVisuals.TryGetValue(99, out PieceVisual3D sv) && sv.TopRenderer != null && sv.TopRenderer.sharedMaterial != null)
            {
                if (sv.TopRenderer.sharedMaterial.HasProperty("_PowerGlow"))
                {
                    sv.TopRenderer.sharedMaterial.SetFloat("_PowerGlow", _armedPowerShot || _activeShotIsPower ? 1.0f : 0f);
                }
            }
        }

        public ShotRejectReason StartLiveShot(CarromMatchState state, ShotCommand cmd)
        {
            _isStrikerTurnGliding = false;
            _hasOpponentPreview = false;
            HideAimOverlay();
            _boundState = state;
            ShotRejectReason reject = CarromEngine.BeginLiveShot(state, cmd, _liveSim);
            if (reject != ShotRejectReason.None) return reject;

            _activeShotIsPower = cmd.UsePowerShot;
            if (cmd.UseBoricPowder)
            {
                TriggerBoricPowderVisual(playSfx: !_armedBoricPowder);
            }
            if (cmd.UsePowerShot)
            {
                _shakeIntensity = Mathf.Max(_shakeIntensity, 0.085f);
                PieceState s = state.Pieces[state.Pieces.Count - 1];
                EmitPowderBurst(MicroToWorld(s.X, s.Y), 16);
            }
            _armedBoricPowder = false;
            _armedPowerShot = false;
            _armedProSight = false;
            UpdateStrikerPowerGlow();
            UpdatePowderVisualTarget();

            _isAnimating = true;
            _awaitingShotFinalize = false;
            _postDropSettleTimer = 0f;
            _anyPieceHasShine = true;
            _tailSpeedMultiplier = 1f;
            if (_strikerTrail != null)
            {
                _strikerTrail.Clear();
                _strikerTrail.emitting = true;
            }
            _substepAccumulator = 0f;
            _clackCooldown = 0f;
            _wallCooldown = 0f;
            _pocketDrops.Clear();
            _returnedPiecePops.Clear();
            _pocketedDuringShot.Clear();
            SyncVisualPositionsFromState();
            return ShotRejectReason.None;
        }

        private void Update()
        {
            if (!_isVisible) return;

            if (_cameraOrbitElapsed < CameraOrbitDuration)
            {
                _cameraOrbitElapsed = Mathf.Min(CameraOrbitDuration, _cameraOrbitElapsed + Time.unscaledDeltaTime);
                float u = _cameraOrbitElapsed / CameraOrbitDuration;
                float ease = u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) * 0.5f;
                _cameraYawDeg = Mathf.LerpAngle(_cameraOrbitFromYaw, _cameraTargetYawDeg, ease);
                ConfigureClubCamera(force: true);
            }
            else
            {
                ConfigureClubCamera(force: false);
            }

            UpdateCameraPunch();
            UpdatePointerAimInput();
            UpdateStrikerTurnGlideAndOpponentPreview();
            UpdateRestingPieceMotionShineFade();
            UpdateActiveStrikerAndBaselineHalo();
            UpdatePocketDrops3D();
            UpdateReturnedPiecePops3D();

            // Smoothly blend live Boric Powder coating on the ultra-wood shader
            if (_boardBedRenderer != null && _boardBedRenderer.sharedMaterial != null && _boardBedRenderer.sharedMaterial.HasProperty("_PowderAmount"))
            {
                if (Mathf.Abs(_powderVisualLevel - _powderVisualTarget) > 0.002f)
                {
                    _powderVisualLevel = Mathf.MoveTowards(_powderVisualLevel, _powderVisualTarget, Time.unscaledDeltaTime * 1.85f);
                    _boardBedRenderer.sharedMaterial.SetFloat("_PowderAmount", _powderVisualLevel);
                }
            }

            if (!_isAnimating || _boundState == null) return;

            // Wait for every 3-stage pocket drop (including last coin + fouled striker!) and foul settle beat
            // BEFORE returning penalty coins, resetting the striker, or declaring win/foul!
            if (_awaitingShotFinalize)
            {
                if (_pocketDrops.Count > 0) return;
                if (_postDropSettleTimer > 0f)
                {
                    _postDropSettleTimer -= Time.unscaledDeltaTime;
                }
                if (ShouldWaitBeforeFinalizingShot(_pocketDrops.Count, _postDropSettleTimer)) return;
                CompletePendingShotFinalize();
                return;
            }

            if (!_liveSim.Active) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, CarromShotSyncPolicy.PhysicsMaxFrameDeltaSec);
            _clackCooldown -= dt;
            _wallCooldown -= dt;
            _powderWakeTimer -= dt;

            int substepsToRun = CarromShotSyncPolicy.ComputePhysicsStepBudget(
                Time.unscaledDeltaTime,
                _substepAccumulator,
                _tailSpeedMultiplier,
                out _substepAccumulator);

            bool stillMoving = true;
            long strongestImpact = 0L;
            Vector3 strongestImpactPos = Vector3.zero;
            long strongestWall = 0L;
            Vector3 strongestWallPos = Vector3.zero;

            for (int s = 0; s < substepsToRun; s++)
            {
                // Capture previous-substep world positions right before the final substep for silky 60/90/120Hz interpolation!
                if (s == substepsToRun - 1)
                {
                    CapturePrevSubstepPositions();
                }
                stillMoving = CarromEngine.StepLiveSubstep(_boundState, _liveSim, out CarromEngine.LiveSubstepEvents ev);
                if (ev.HadPieceImpact && ev.MaxImpactSpeed > strongestImpact)
                {
                    strongestImpact = ev.MaxImpactSpeed;
                    strongestImpactPos = MicroToWorld(ev.ImpactX, ev.ImpactY);
                }
                if (ev.HadWallBounce && ev.WallImpactSpeed > strongestWall)
                {
                    strongestWall = ev.WallImpactSpeed;
                    strongestWallPos = MicroToWorld(ev.WallX, ev.WallY);
                }

                // Trigger 3-Stage Recessed Pocket Drop & Authentic Voice Memes LIVE on exact capture substep!
                for (int pi = ev.PocketStartIdx; pi < ev.PocketEndIdx; pi++)
                {
                    PocketEvent pe = _liveSim.PocketEvents[pi];
                    if (!_pocketedDuringShot.Add(pe.PieceId)) continue;
                    Vector3 pocketCenter = CarromWorldGeometry.GetPocketUnityCenter(pe.PocketIndex);
                    Vector3 startPos = pocketCenter;
                    if (_pieceVisuals.TryGetValue(pe.PieceId, out PieceVisual3D pVis) && pVis.Root != null)
                    {
                        startPos = pVis.Root.transform.position;
                    }
                    _pocketDrops.Add(new PocketDropAnim3D
                    {
                        PieceId = pe.PieceId,
                        Elapsed = 0f,
                        StartPos = startPos,
                        PocketPos = pocketCenter
                    });

                    if (pe.Kind == PieceKind.Striker)
                    {
                        _sound?.PlayFoul();
                        _shakeIntensity = Mathf.Max(_shakeIntensity, 0.055f);
                    }
                    else if (pe.Kind == PieceKind.Queen)
                    {
                        _sound?.PlayQueenChime();
                        _shakeIntensity = Mathf.Max(_shakeIntensity, 0.065f);
                        EmitPocketSparkBurst(pocketCenter, PieceKind.Queen);
                        OnQueenPocketedLive?.Invoke();
                        OnPiecePocketedLive?.Invoke(pe.Kind, pocketCenter);
                    }
                    else
                    {
                        _sound?.PlayPocket();
                        EmitPocketSparkBurst(pocketCenter, pe.Kind);
                        OnPiecePocketedLive?.Invoke(pe.Kind, pocketCenter);
                    }
                }

                if (!stillMoving) break;
            }

            // Fire non-blocking velocity-mapped audio & powder puffs (ZERO 28ms freeze hitstop!)
            if (strongestImpact > 140_000L && _clackCooldown <= 0f)
            {
                float intensity = Mathf.Clamp01((float)strongestImpact / 2_100_000f);
                _sound?.PlayClack(intensity);
                EmitPowderBurst(strongestImpactPos, Mathf.RoundToInt(Mathf.Lerp(4f, 14f, intensity)));
                if (intensity > 0.60f) _shakeIntensity = Mathf.Max(_shakeIntensity, 0.055f * intensity);
                _clackCooldown = 0.028f;
            }
            if (strongestWall > 120_000L && _wallCooldown <= 0f)
            {
                float intensity = Mathf.Clamp01((float)strongestWall / 1_800_000f);
                _sound?.PlayCushion(intensity);
                EmitPowderBurst(strongestWallPos, 5);
                _wallCooldown = 0.036f;
            }

            if (substepsToRun > 0)
            {
                CaptureCurrSubstepPositions();
            }

            float interpAlpha = stillMoving ? Mathf.Clamp01(_substepAccumulator) : 1f;
            SyncLivePieceVisuals(dt, interpAlpha);

            if (!stillMoving)
            {
                _liveSim.Active = false;
                _tailSpeedMultiplier = 1f;
                if (_strikerTrail != null) _strikerTrail.emitting = false;

                bool hadStrikerFoul = false;
                for (int pi = 0; pi < _liveSim.PocketEvents.Count; pi++)
                {
                    if (_liveSim.PocketEvents[pi].Kind == PieceKind.Striker)
                    {
                        hadStrikerFoul = true;
                        break;
                    }
                }

                // Wait for all active 280ms 3-stage pocket drops (last coin + striker) to finish before finalizing rules!
                if (_pocketDrops.Count > 0 || hadStrikerFoul)
                {
                    _awaitingShotFinalize = true;
                    _postDropSettleTimer = hadStrikerFoul ? FoulPostDropSettleSec : NormalPocketPostDropSettleSec;
                    return;
                }

                CompletePendingShotFinalize();
            }
        }

        private void CompletePendingShotFinalize()
        {
            _awaitingShotFinalize = false;
            _postDropSettleTimer = 0f;
            _isAnimating = false;
            _tailSpeedMultiplier = 1f;
            if (_strikerTrail != null) _strikerTrail.emitting = false;
            _activeShotIsPower = false;

            Vector3 strikerRestPos = Vector3.zero;
            bool hadStrikerVis = _pieceVisuals.TryGetValue(99, out PieceVisual3D preVis) && preVis.Root != null;
            if (hadStrikerVis) strikerRestPos = preVis.Root.transform.position;
            int prevSeat = _lastVisualActiveSeat;

            _preFinalizePocketedIds.Clear();
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (p.Kind != PieceKind.Striker && p.Pocketed)
                {
                    _preFinalizePocketedIds.Add(p.Id);
                }
            }

            ShotOutcome outcome = CarromEngine.FinalizeLiveShot(_boundState, _liveSim);
            _pocketedDuringShot.Clear();
            UpdateStrikerPowerGlow();
            UpdatePowderVisualTarget();
            if (!_boundState.IsFinished && _boundState.ActiveSeat == _localSeat)
            {
                RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);
            }
            else
            {
                SyncVisualPositionsFromState();
            }

            // Visually pop any returned foul penalty coin or uncovered Queen smoothly onto the center of the board!
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (p.Kind != PieceKind.Striker && !p.Pocketed && _preFinalizePocketedIds.Contains(p.Id))
                {
                    _returnedPiecePops.Add(new ReturnedPiecePopAnim3D { PieceId = p.Id, Elapsed = 0f });
                    if (_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D rVis) && rVis.Root != null)
                    {
                        rVis.Root.SetActive(true);
                        rVis.Root.transform.localScale = Vector3.one * 0.22f;
                    }
                }
            }
            _preFinalizePocketedIds.Clear();

            // Visibly glide the striker from where it rested to the next player's rail whenever turn changes or returns to baseline
            // (skip gliding out of a corner pocket on a striker foul — spawn cleanly on the next player's baseline immediately!).
            if (!_boundState.IsFinished && !outcome.StrikerFouled && hadStrikerVis && _pieceVisuals.TryGetValue(99, out PieceVisual3D postVis) && postVis.Root != null)
            {
                Vector3 targetPos = postVis.Root.transform.position;
                bool sideChanged = prevSeat >= 0 && prevSeat != _boundState.ActiveSeat;
                if (sideChanged || (targetPos - strikerRestPos).magnitude > 0.45f)
                {
                    postVis.Root.transform.position = strikerRestPos;
                    TriggerStrikerTurnPassGlide(strikerRestPos, targetPos);
                }
            }
            _lastVisualActiveSeat = _boundState.ActiveSeat;

            if (outcome.QueenCoveredThisShot)
            {
                _sound?.PlayQueenChime();
            }
            OnShotAnimationCompleted?.Invoke(outcome);
        }

        private void UpdateReturnedPiecePops3D()
        {
            if (_returnedPiecePops.Count == 0) return;
            for (int i = _returnedPiecePops.Count - 1; i >= 0; i--)
            {
                var pop = _returnedPiecePops[i];
                pop.Elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(pop.Elapsed / ReturnedCoinPopDurationSec);
                if (_pieceVisuals.TryGetValue(pop.PieceId, out PieceVisual3D vis) && vis.Root != null)
                {
                    // Spring pop-in: 0.22 -> 1.14 overshoot -> 1.00 settled on board center
                    float s = u < 0.65f
                        ? Mathf.Lerp(0.22f, 1.14f, 1f - Mathf.Pow(1f - (u / 0.65f), 2f))
                        : Mathf.Lerp(1.14f, 1.00f, (u - 0.65f) / 0.35f);
                    vis.Root.transform.localScale = Vector3.one * (u >= 1f ? 1f : s);
                }
                if (u >= 1f) _returnedPiecePops.RemoveAt(i);
                else _returnedPiecePops[i] = pop;
            }
        }

        private void CapturePrevSubstepPositions()
        {
            if (_boundState == null) return;
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D vis))
                {
                    vis.PrevWorldPos = MicroToWorld(p.X, p.Y);
                }
            }
        }

        private void CaptureCurrSubstepPositions()
        {
            if (_boundState == null) return;
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D vis))
                {
                    vis.CurrWorldPos = MicroToWorld(p.X, p.Y);
                }
            }
        }

        private void SyncLivePieceVisuals(float dt, float interpAlpha)
        {
            bool emitWake = _powderWakeTimer <= 0f;
            if (emitWake) _powderWakeTimer = _activeShotIsPower ? 0.025f : 0.052f;

            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D vis) || vis.Root == null) continue;
                if (_pocketedDuringShot.Contains(p.Id)) continue;

                if (p.Pocketed)
                {
                    if (vis.Root.activeSelf) vis.Root.SetActive(false);
                    continue;
                }
                if (!vis.Root.activeSelf) vis.Root.SetActive(true);

                Vector3 pos = Vector3.Lerp(vis.PrevWorldPos, vis.CurrWorldPos, interpAlpha);
                Vector3 delta = pos - vis.LastPos;
                float speed = dt > 0.0001f ? delta.magnitude / dt : 0f;
                vis.LastPos = pos;

                if (speed > 0.5f)
                {
                    vis.SpinVelDeg = Mathf.Lerp(vis.SpinVelDeg, Mathf.Clamp((delta.x - delta.z) * 1450f, -480f, 480f), dt * 2.8f);
                    if (emitWake && vis.Kind == PieceKind.Striker && speed > (_activeShotIsPower ? 3.2f : 5.2f))
                    {
                        EmitPowderBurst(pos, _activeShotIsPower ? 6 : 3);
                    }
                }
                else
                {
                    vis.SpinVelDeg = Mathf.MoveTowards(vis.SpinVelDeg, 0f, dt * 420f);
                }

                vis.SpinYawDeg += vis.SpinVelDeg * dt;
                vis.Root.transform.position = pos;
                if (vis.TopRenderer != null)
                {
                    vis.TopRenderer.transform.localRotation = Quaternion.Euler(0f, vis.SpinYawDeg, 0f);
                    // Activate glossy shine dynamically ONLY while this coin or striker is sliding/playing!
                    float targetShine = speed > 0.35f ? Mathf.Clamp01(speed / 5.2f) : 0f;
                    float rate = targetShine > vis.MotionShine ? 11f : 4.2f;
                    vis.MotionShine = Mathf.MoveTowards(vis.MotionShine, targetShine, dt * rate);
                    ApplyPieceMotionShineMpb(vis, vis.MotionShine);
                }
            }
        }

        private void UpdateStrikerTurnGlideAndOpponentPreview()
        {
            if (_isAnimating || _boundState == null || _boundState.IsFinished) return;

            if (_isStrikerTurnGliding && _pieceVisuals.TryGetValue(99, out PieceVisual3D gVis) && gVis.Root != null)
            {
                _strikerGlideElapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(_strikerGlideElapsed / StrikerGlideDuration);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                Vector3 pos = Vector3.Lerp(_strikerGlideFrom, _strikerGlideTo, ease);
                float arcLift = Mathf.Sin(u * Mathf.PI) * 0.24f;
                pos.y = arcLift;
                gVis.Root.SetActive(true);
                gVis.Root.transform.position = pos;
                SetPieceMotionShine(99, Mathf.Sin(u * Mathf.PI) * 0.85f);
                if (gVis.ShadowTransform != null)
                {
                    gVis.ShadowTransform.localPosition = new Vector3(0.055f + arcLift * 0.35f, 0.005f - arcLift, -0.065f - arcLift * 0.35f);
                }
                if (u >= 1f)
                {
                    _isStrikerTurnGliding = false;
                    gVis.Root.transform.position = _strikerGlideTo;
                    SetPieceMotionShine(99, 0f);
                    if (gVis.ShadowTransform != null) gVis.ShadowTransform.localPosition = new Vector3(0.055f, 0.005f, -0.065f);
                }
                return;
            }

            if (_hasOpponentPreview && !_canShoot)
            {
                if (Time.unscaledTime > _opponentPreviewExpiresAt)
                {
                    ClearOpponentAimPreview();
                    return;
                }
                if (_pieceVisuals.TryGetValue(99, out PieceVisual3D rVis) && rVis.Root != null)
                {
                    rVis.Root.SetActive(true);
                    Vector3 cur = rVis.Root.transform.position;
                    Vector3 next = Vector3.Lerp(cur, _opponentStrikerTargetPos, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
                    rVis.Root.transform.position = next;

                    if (_opponentAimPower01 > 0.08f)
                    {
                        RenderOpponentAimHint3D(next, _opponentAimDir, _opponentAimPower01);
                    }
                    else
                    {
                        HideAimOverlay();
                    }
                }
            }
        }

        private void RenderOpponentAimHint3D(Vector3 strikerWorld, Vector2 dir, float power01)
        {
            const float yOverlay = 0.20f;
            Vector3 center = new Vector3(strikerWorld.x, yOverlay, strikerWorld.z);
            Color rivalTint = new Color(0.86f, 0.69f, 0.36f, 0.72f); // Translucent Luxury Champagne Gold

            float dialDiam = Mathf.Lerp(1.10f, 2.55f, power01);
            if (_frostedAimRingQuad != null)
            {
                _frostedAimRingQuad.gameObject.SetActive(true);
                _frostedAimRingQuad.position = center;
                _frostedAimRingQuad.localScale = new Vector3(dialDiam, dialDiam, 1f);
                _mpb.SetColor("_Color", rivalTint);
                _frostedAimRingMr.SetPropertyBlock(_mpb);
            }
            if (_pullArrowQuad != null)
            {
                float pullLen = Mathf.Lerp(0.40f, 1.25f, power01);
                Vector2 backDir = -dir;
                float yawDeg = Mathf.Atan2(backDir.x, backDir.y) * Mathf.Rad2Deg;
                _pullArrowQuad.gameObject.SetActive(true);
                _pullArrowQuad.position = center + new Vector3(backDir.x * pullLen * 0.5f, 0.005f, backDir.y * pullLen * 0.5f);
                _pullArrowQuad.rotation = Quaternion.Euler(90f, yawDeg, 0f);
                _pullArrowQuad.localScale = new Vector3(0.38f, pullLen, 1f);
                if (_pullArrowMr != null)
                {
                    _mpb.SetColor("_Color", rivalTint);
                    _pullArrowMr.SetPropertyBlock(_mpb);
                }
            }
            // Show 5 crisp short preview dots so you see where rival is aiming without spoiling full pro sight
            const float dotSpacing = 0.36f;
            for (int i = 0; i < _sightDots.Count; i++)
            {
                if (i < 5)
                {
                    float d = (i + 1) * dotSpacing;
                    _sightDots[i].gameObject.SetActive(true);
                    _sightDots[i].position = center + new Vector3(dir.x * d, 0f, dir.y * d);
                }
                else if (_sightDots[i].gameObject.activeSelf)
                {
                    _sightDots[i].gameObject.SetActive(false);
                }
            }
            if (_ghostBallQuad != null) _ghostBallQuad.gameObject.SetActive(false);
            if (_cutBeamQuad != null) _cutBeamQuad.gameObject.SetActive(false);
        }

        private void ApplyPieceMotionShineMpb(PieceVisual3D vis, float shine01)
        {
            if (vis == null || vis.TopRenderer == null || _shineMpb == null) return;
            float clamped = Mathf.Clamp01(shine01);
            if (Mathf.Abs(clamped - vis.AppliedMotionShine) <= 0.004f) return;
            vis.AppliedMotionShine = clamped;
            _shineMpb.SetFloat(MotionShinePropId, clamped);
            vis.TopRenderer.SetPropertyBlock(_shineMpb);
        }

        private void SetPieceMotionShine(int pieceId, float shine01)
        {
            if (_pieceVisuals.TryGetValue(pieceId, out PieceVisual3D vis) && vis.TopRenderer != null)
            {
                vis.MotionShine = Mathf.Clamp01(shine01);
                if (vis.MotionShine > 0.004f) _anyPieceHasShine = true;
                ApplyPieceMotionShineMpb(vis, vis.MotionShine);
            }
        }

        private void UpdateRestingPieceMotionShineFade()
        {
            if (_isAnimating || _boundState == null) return;
            if (!_anyPieceHasShine && !_isDraggingAim && !_hasOpponentPreview && !_isStrikerTurnGliding) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool anyRemaining = _isDraggingAim || _hasOpponentPreview || _isStrikerTurnGliding;
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D vis) || vis.TopRenderer == null) continue;
                float target = 0f;
                if (p.Id == 99)
                {
                    if (_isDraggingAim && _dragPower01 > 0.05f) target = Mathf.Lerp(0.30f, 0.78f, _dragPower01);
                    else if (_hasOpponentPreview && _opponentAimPower01 > 0.08f) target = Mathf.Lerp(0.25f, 0.65f, _opponentAimPower01);
                    else if (_isStrikerTurnGliding) continue;
                }
                if (Mathf.Abs(vis.MotionShine - target) > 0.004f)
                {
                    vis.MotionShine = Mathf.MoveTowards(vis.MotionShine, target, dt * (target > vis.MotionShine ? 8f : 3.6f));
                    ApplyPieceMotionShineMpb(vis, vis.MotionShine);
                    if (vis.MotionShine > 0.004f) anyRemaining = true;
                }
                else if (vis.MotionShine > 0.004f)
                {
                    anyRemaining = true;
                }
            }
            _anyPieceHasShine = anyRemaining;
        }

        private void UpdateActiveStrikerAndBaselineHalo()
        {
            if (_strikerHaloQuad == null || _activeBaselineQuad == null) return;
            // Keep resting striker clean with ZERO floating dashed ring around it (aim compass appears strictly while pulling back!).
            if (_strikerHaloQuad.gameObject.activeSelf) _strikerHaloQuad.gameObject.SetActive(false);

            bool showBaseline = _canShoot && !_isAnimating && _boundState != null && !_boundState.IsFinished;
            if (!showBaseline)
            {
                if (_activeBaselineQuad.gameObject.activeSelf) _activeBaselineQuad.gameObject.SetActive(false);
                _lastBaselineHaloSeat = -1;
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);
            float alpha = Mathf.Lerp(0.11f, 0.20f, pulse);
            bool transformNeedsSync = !_activeBaselineQuad.gameObject.activeSelf
                || _lastBaselineHaloSeat != _boundState.ActiveSeat
                || _lastBaselineHaloPlayers != _boundState.PlayerCount;

            if (transformNeedsSync)
            {
                _lastBaselineHaloSeat = _boundState.ActiveSeat;
                _lastBaselineHaloPlayers = _boundState.PlayerCount;
                _lastBaselineHaloAlpha = -1f;
                CarromBaselineSpec b = CarromWorldGeometry.GetBaselineForSeat(_boundState.ActiveSeat, _boundState.PlayerCount);
                float spanW = CarromWorldGeometry.MicroRadiusToUnityWorld(b.MaxMicro - b.MinMicro);
                float railThick = CarromWorldGeometry.MicroRadiusToUnityWorld(b.EndCircleRadiusMicro * 2L);
                _activeBaselineQuad.gameObject.SetActive(true);
                if (b.IsHorizontal)
                {
                    Vector3 mid = MicroToWorld(0L, b.FixedMicro);
                    _activeBaselineQuad.position = new Vector3(mid.x, 0.008f, mid.z);
                    _activeBaselineQuad.localScale = new Vector3(spanW, railThick, 1f);
                }
                else
                {
                    Vector3 mid = MicroToWorld(b.FixedMicro, 0L);
                    _activeBaselineQuad.position = new Vector3(mid.x, 0.008f, mid.z);
                    _activeBaselineQuad.localScale = new Vector3(railThick, spanW, 1f);
                }
            }

            if (Mathf.Abs(alpha - _lastBaselineHaloAlpha) >= 0.012f)
            {
                _lastBaselineHaloAlpha = alpha;
                int activeTeam = CarromEngine.GetTeamForSeat(_boundState.ActiveSeat, _boundState.PlayerCount);
                Color seatCol = activeTeam == 0
                    ? new Color(1.0f, 0.92f, 0.52f, alpha)
                    : activeTeam == 2
                        ? new Color(0.45f, 0.88f, 1.0f, alpha)
                        : new Color(0.99f, 0.78f, 0.25f, alpha);
                _mpb.Clear();
                _mpb.SetColor("_Color", seatCol);
                _activeBaselineMr.SetPropertyBlock(_mpb);
            }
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
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, Time.unscaledDeltaTime * 0.55f);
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
                if (_isDraggingAim)
                {
                    _isDraggingAim = false;
                    _isHoveringCancelZone = false;
                    _hasSmoothedAimAngle = false;
                    _activePointerId = -99;
                    _suppressedPointerId = -99;
                    _aimStabilityCount = 0;
                    HideAimOverlay();
                    OnAimInteractionChanged?.Invoke(false, false);
                }
                return;
            }

            if (Input.touchCount > 0)
            {
                bool activeTouchPresent = false;
                bool suppressedTouchPresent = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.fingerId == _suppressedPointerId)
                    {
                        suppressedTouchPresent = true;
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        {
                            _suppressedPointerId = -99;
                        }
                        continue;
                    }
                    if (touch.phase == TouchPhase.Began && !_isDraggingAim)
                    {
                        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                            continue;
                        TryBeginBoardAim(touch.position, touch.fingerId);
                        if (_isDraggingAim && _activePointerId == touch.fingerId) activeTouchPresent = true;
                    }
                    else if (_isDraggingAim && touch.fingerId == _activePointerId)
                    {
                        activeTouchPresent = true;
                        if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                            UpdateBoardAimFromScreen(touch.position);
                        else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                            ReleaseBoardAim(touch.phase == TouchPhase.Canceled);
                    }
                }
                if (_isDraggingAim && _activePointerId >= 0 && !activeTouchPresent)
                {
                    CancelCurrentAim(silent: false);
                }
                if (_suppressedPointerId >= 0 && !suppressedTouchPresent)
                {
                    _suppressedPointerId = -99;
                }
                return;
            }

            // Guard against missed TouchPhase.Ended/Canceled on focus/notification pull
            if (_activePointerId >= 0)
            {
                CancelCurrentAim(silent: false);
            }
            if (_suppressedPointerId >= 0)
            {
                _suppressedPointerId = -99;
            }

            if (_suppressedPointerId == -1)
            {
                if (!Input.GetMouseButton(0)) _suppressedPointerId = -99;
                return;
            }

            if (Input.GetMouseButtonDown(0) && !_isDraggingAim)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    TryBeginBoardAim(Input.mousePosition, -1);
            }
            else if (_isDraggingAim && _activePointerId == -1)
            {
                if (Input.GetMouseButton(0)) UpdateBoardAimFromScreen(Input.mousePosition);
                else if (Input.GetMouseButtonUp(0)) ReleaseBoardAim(forceCancel: false);
            }
        }

        private bool IsScreenPointOverCancelButton(Vector2 screenPos)
        {
            if (_cancelShotHitRect == null || !_cancelShotHitRect.gameObject.activeInHierarchy) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_cancelShotHitRect, screenPos, _cancelShotUiCam, out Vector2 localPt))
                return false;
            Rect r = _cancelShotHitRect.rect;
            const float pad = 22f;
            return localPt.x >= r.xMin - pad && localPt.x <= r.xMax + pad &&
                   localPt.y >= r.yMin - pad && localPt.y <= r.yMax + pad;
        }

        private void RecordAimStabilitySample(Vector2 dir, float power01)
        {
            _aimStabilityRing[_aimStabilityHead] = new AimStabilitySample
            {
                Timestamp = Time.unscaledTime,
                Dir = dir,
                Power01 = power01,
                Valid = true
            };
            _aimStabilityHead = (_aimStabilityHead + 1) % _aimStabilityRing.Length;
            if (_aimStabilityCount < _aimStabilityRing.Length) _aimStabilityCount++;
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
            if (Mathf.Abs(hit.x) > 5.4f || Mathf.Abs(hit.z) > 5.4f) return;

            if (_isStrikerTurnGliding)
            {
                _isStrikerTurnGliding = false;
                SyncVisualPositionsFromState(animateStrikerGlide: false);
            }
            _sound?.UnlockAudio();
            _isDraggingAim = true;
            _isHoveringCancelZone = false;
            _hasSmoothedAimAngle = false;
            _dragPower01 = 0f;
            _lastPowerBand = 0;
            _aimStabilityCount = 0;
            _aimStabilityHead = 0;
            _activePointerId = pointerId;
            ResetAimPreviewEmitCache();
            OnBeginAim?.Invoke();
            OnAimInteractionChanged?.Invoke(true, false);
            UpdateBoardAimFromScreen(screenPos);
        }

        private void UpdateBoardAimFromScreen(Vector2 screenPos)
        {
            if (!TryScreenToBoardWorld(screenPos, out Vector3 hit)) return;
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            Vector3 strikerWorld = MicroToWorld(striker.X, striker.Y);

            CarromAimTuning tuning = GetAimTuning(_aimSensitivity);
            Vector2 pull = new Vector2(strikerWorld.x - hit.x, strikerWorld.z - hit.z);
            float mag = pull.magnitude;
            bool overCancelBtn = IsScreenPointOverCancelButton(screenPos);

            if (overCancelBtn || mag <= tuning.CancelDeadzoneWorld)
            {
                bool changedCancelState = !_isHoveringCancelZone;
                _isHoveringCancelZone = true;
                _dragPower01 = 0f;
                _lastPowerBand = 0;
                _aimStabilityCount = 0;
                RenderCancelZoneDial3D(strikerWorld);
                if (changedCancelState)
                {
                    OnAimInteractionChanged?.Invoke(true, true);
                }
                return;
            }

            if (_isHoveringCancelZone)
            {
                _isHoveringCancelZone = false;
                OnAimInteractionChanged?.Invoke(true, false);
            }

            float rawAngleDeg = Mathf.Atan2(pull.y, pull.x) * Mathf.Rad2Deg;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.004f, 0.05f);
            if (!_hasSmoothedAimAngle)
            {
                _smoothedAimAngleDeg = rawAngleDeg;
                _hasSmoothedAimAngle = true;
            }
            else
            {
                _smoothedAimAngleDeg = StepSmoothedAimAngleDeg(_smoothedAimAngleDeg, rawAngleDeg, dt, tuning);
            }

            float rad = _smoothedAimAngleDeg * Mathf.Deg2Rad;
            _dragAimDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float targetPower = EvaluateNormalizedPower(mag, tuning);
            float powBlend = 1f - Mathf.Exp(-18f * dt);
            float nextPower = _dragPower01 <= 0.001f ? targetPower : Mathf.Lerp(_dragPower01, targetPower, powBlend);

            int nextBand = Mathf.FloorToInt(nextPower * 4f);
            if (nextBand != _lastPowerBand && nextBand > 0)
            {
                _lastPowerBand = nextBand;
                _sound?.PlayAimTension(nextPower);
                _sound?.TriggerHaptic(nextBand >= 4 ? 2 : 1);
            }
            else if (Mathf.Abs(nextPower - _dragPower01) > 0.09f)
            {
                _sound?.PlayAimTension(nextPower);
            }

            _dragPower01 = nextPower;
            RecordAimStabilitySample(_dragAimDir, _dragPower01);
            RenderProCompassAim3D(strikerWorld, _dragAimDir, _dragPower01);

            TryEmitAimPreview(
                _currentSlideMicro,
                CarromFixedMath.ToMicro(_dragAimDir.x),
                CarromFixedMath.ToMicro(_dragAimDir.y),
                CarromFixedMath.ToMicro(_dragPower01),
                0.15f);
        }

        private void ReleaseBoardAim(bool forceCancel = false)
        {
            bool canceledByZone = forceCancel || _isHoveringCancelZone;
            Vector2 finalDir = _dragAimDir;
            float finalPower = _dragPower01;
            if (!canceledByZone && TrySelectStabilizedReleaseSample(_aimStabilityRing, _aimStabilityCount, Time.unscaledTime, out Vector2 stabDir, out float stabPow))
            {
                finalDir = stabDir;
                finalPower = stabPow;
            }

            _isDraggingAim = false;
            _isHoveringCancelZone = false;
            _hasSmoothedAimAngle = false;
            _activePointerId = -99;
            _aimStabilityCount = 0;
            _aimStabilityHead = 0;
            ResetAimPreviewEmitCache();
            HideAimOverlay();
            OnAimInteractionChanged?.Invoke(false, false);

            if (canceledByZone || finalPower < 0.07f || _boundState == null)
            {
                if (canceledByZone) OnAimCanceled?.Invoke();
                return;
            }

            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            // Re-validate slide against live piece coordinates right before commit so server NEVER rejects a valid pull!
            long safeSlide = CarromEngine.FindNearestValidStrikerSlide(_boundState, _boundState.ActiveSeat, _currentSlideMicro);
            _currentSlideMicro = safeSlide;
            Vec2Micro safePos = CarromEngine.GetStrikerBaselinePosition(_boundState.ActiveSeat, _boundState.PlayerCount, safeSlide);
            striker.X = safePos.X;
            striker.Y = safePos.Y;

            EmitPowderBurst(MicroToWorld(striker.X, striker.Y), _armedPowerShot ? 16 : Mathf.RoundToInt(Mathf.Lerp(5f, 12f, finalPower)));
            if (_armedPowerShot) _sound?.PlayPowerShotLaunch();
            else _sound?.PlayStrikerFlick(finalPower);

            var cmd = new ShotCommand
            {
                Seat = _boundState.ActiveSeat,
                StrikerSlideMicro = safeSlide,
                AimDirXMicro = CarromFixedMath.ToMicro(finalDir.x),
                AimDirYMicro = CarromFixedMath.ToMicro(finalDir.y),
                PowerMicro = CarromFixedMath.ToMicro(finalPower),
                UseBoricPowder = _armedBoricPowder,
                UsePowerShot = _armedPowerShot,
                UseProSight = _armedProSight
            };
            OnLocalShotCommitted?.Invoke(cmd);
        }

        private void RenderCancelZoneDial3D(Vector3 strikerWorld)
        {
            HideAimOverlay();
            const float yOverlay = 0.20f;
            Vector3 center = new Vector3(strikerWorld.x, yOverlay, strikerWorld.z);
            if (_frostedAimRingQuad != null && _frostedAimRingMr != null)
            {
                _frostedAimRingQuad.gameObject.SetActive(true);
                _frostedAimRingQuad.position = center;
                _frostedAimRingQuad.localScale = new Vector3(1.42f, 1.42f, 1f);
                _mpb.SetColor("_Color", new Color(0.95f, 0.16f, 0.28f, 0.90f));
                _frostedAimRingMr.SetPropertyBlock(_mpb);
            }
        }

        private void RenderProCompassAim3D(Vector3 strikerWorld, Vector2 dir, float power01)
        {
            const float yOverlay = 0.20f;
            Vector3 center = new Vector3(strikerWorld.x, yOverlay, strikerWorld.z);

            // 1. Dual-Layer High-Contrast Compass Aiming Dial (Emerald -> Amber Gold -> Blazing Crimson)
            Color colEmerald = new Color(0.00f, 0.90f, 0.46f, 1f);  // #00E676
            Color colAmber   = new Color(1.00f, 0.70f, 0.00f, 1f);  // #FFB300
            Color colCrimson = new Color(1.00f, 0.09f, 0.27f, 1f);  // #FF1744
            Color powerTint = _armedPowerShot
                ? Color.Lerp(colAmber, colCrimson, power01)
                : (power01 < 0.5f
                    ? Color.Lerp(colEmerald, colAmber, power01 * 2f)
                    : Color.Lerp(colAmber, colCrimson, (power01 - 0.5f) * 2f));

            float dialDiam = Mathf.Lerp(1.22f, _armedPowerShot ? 3.45f : 3.12f, power01);
            _frostedAimRingQuad.gameObject.SetActive(true);
            _frostedAimRingQuad.position = center;
            _frostedAimRingQuad.localScale = new Vector3(dialDiam, dialDiam, 1f);
            _mpb.SetColor("_Color", powerTint);
            _frostedAimRingMr.SetPropertyBlock(_mpb);

            // 2. Dual-Layer Dark-Outlined Power Pull Arrow behind striker
            float pullLen = Mathf.Lerp(0.48f, 1.54f, power01);
            Vector2 backDir = -dir;
            float yawDeg = Mathf.Atan2(backDir.x, backDir.y) * Mathf.Rad2Deg;
            _pullArrowQuad.gameObject.SetActive(true);
            _pullArrowQuad.position = center + new Vector3(backDir.x * pullLen * 0.5f, 0.005f, backDir.y * pullLen * 0.5f);
            _pullArrowQuad.rotation = Quaternion.Euler(90f, yawDeg, 0f);
            _pullArrowQuad.localScale = new Vector3(0.46f, pullLen, 1f);
            if (_pullArrowMr != null)
            {
                _mpb.SetColor("_Color", powerTint);
                _pullArrowMr.SetPropertyBlock(_mpb);
            }
            if (_ghostBallMr != null)
            {
                _mpb.SetColor("_Color", powerTint);
                _ghostBallMr.SetPropertyBlock(_mpb);
            }
            if (_cutBeamMr != null)
            {
                _mpb.SetColor("_Color", new Color(powerTint.r * 0.85f, powerTint.g * 0.85f, powerTint.b * 0.85f, 0.96f));
                _cutBeamMr.SetPropertyBlock(_mpb);
            }

            // 3. Analytical Circle-Cast Ghost-Ball Contact Sightline (Extended reach when Pro Sight is armed!)
            float halfBoard = HalfWallNorm * PlayfieldSpan;
            float wallDist = ComputeWallRayDistance(new Vector2(strikerWorld.x, strikerWorld.z), dir, halfBoard - 0.26f);
            bool hitPiece = TryFindFirstPieceImpact(new Vector2(strikerWorld.x, strikerWorld.z), dir, wallDist, out float hitDist, out Vector2 targetPos);

            float maxGuideCap = _armedProSight ? 9.6f : 6.2f;
            float maxGuideDist = hitPiece ? hitDist : Mathf.Min(wallDist, maxGuideCap);
            const float dotSpacing = 0.32f;
            int maxDots = _armedProSight ? _sightDots.Count : Mathf.Min(18, _sightDots.Count);
            int dotCount = Mathf.Min(maxDots, Mathf.FloorToInt(maxGuideDist / dotSpacing));

            for (int i = 0; i < _sightDots.Count; i++)
            {
                if (i < dotCount)
                {
                    float d = (i + 1) * dotSpacing;
                    _sightDots[i].gameObject.SetActive(true);
                    _sightDots[i].position = center + new Vector3(dir.x * d, 0f, dir.y * d);
                }
                else if (_sightDots[i].gameObject.activeSelf)
                {
                    _sightDots[i].gameObject.SetActive(false);
                }
            }

            if (hitPiece)
            {
                Vector2 ghost2 = new Vector2(strikerWorld.x, strikerWorld.z) + dir * hitDist;
                float strikerDiam = CarromWorldGeometry.MicroRadiusToUnityWorld(_boundState.Pieces[_boundState.Pieces.Count - 1].Radius) * 2.08f;
                _ghostBallQuad.gameObject.SetActive(true);
                _ghostBallQuad.position = new Vector3(ghost2.x, yOverlay, ghost2.y);
                _ghostBallQuad.localScale = new Vector3(strikerDiam, strikerDiam, 1f);

                // Clean Golden Target-Coin Cut Deflection Beam (Full-pocket reach with Pro Sight!)
                Vector2 cutDir = (targetPos - ghost2).normalized;
                float cutWall = ComputeWallRayDistance(targetPos, cutDir, halfBoard - 0.12f);
                float cutLen = Mathf.Min(cutWall, _armedProSight ? 4.4f : 1.65f);
                Vector2 cutMid = targetPos + cutDir * (0.12f + cutLen * 0.5f);
                float cutYaw = Mathf.Atan2(cutDir.x, cutDir.y) * Mathf.Rad2Deg;
                _cutBeamQuad.gameObject.SetActive(true);
                _cutBeamQuad.position = new Vector3(cutMid.x, yOverlay + 0.008f, cutMid.y);
                _cutBeamQuad.rotation = Quaternion.Euler(90f, cutYaw, 0f);
                _cutBeamQuad.localScale = new Vector3(_armedProSight ? 0.105f : 0.085f, cutLen, 1f);
            }
            else
            {
                _ghostBallQuad.gameObject.SetActive(false);
                if (wallDist < maxGuideCap)
                {
                    Vector2 hitPt = new Vector2(strikerWorld.x, strikerWorld.z) + dir * wallDist;
                    Vector2 refl = dir;
                    if (Mathf.Abs(hitPt.x) >= halfBoard - 0.30f) refl.x = -refl.x;
                    else refl.y = -refl.y;

                    float bankLen = _armedProSight ? 3.8f : 1.50f;
                    Vector2 bMid = hitPt + refl * (bankLen * 0.5f);
                    float bYaw = Mathf.Atan2(refl.x, refl.y) * Mathf.Rad2Deg;
                    _cutBeamQuad.gameObject.SetActive(true);
                    _cutBeamQuad.position = new Vector3(bMid.x, yOverlay, bMid.y);
                    _cutBeamQuad.rotation = Quaternion.Euler(90f, bYaw, 0f);
                    _cutBeamQuad.localScale = new Vector3(_armedProSight ? 0.095f : 0.075f, bankLen, 1f);
                }
                else
                {
                    _cutBeamQuad.gameObject.SetActive(false);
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
            float sR = CarromWorldGeometry.MicroRadiusToUnityWorld(striker.Radius);

            for (int i = 0; i < _boundState.Pieces.Count - 1; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (p.Pocketed) continue;
                Vector3 wp = MicroToWorld(p.X, p.Y);
                Vector2 p2 = new Vector2(wp.x, wp.z);
                float pR = CarromWorldGeometry.MicroRadiusToUnityWorld(p.Radius);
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

        public void HideAimOverlay()
        {
            if (_frostedAimRingQuad != null) _frostedAimRingQuad.gameObject.SetActive(false);
            if (_pullArrowQuad != null) _pullArrowQuad.gameObject.SetActive(false);
            if (_ghostBallQuad != null) _ghostBallQuad.gameObject.SetActive(false);
            if (_cutBeamQuad != null) _cutBeamQuad.gameObject.SetActive(false);
            for (int i = 0; i < _sightDots.Count; i++)
            {
                if (_sightDots[i] != null && _sightDots[i].gameObject.activeSelf)
                    _sightDots[i].gameObject.SetActive(false);
            }
        }

        public void SyncVisualPositionsFromState(bool animateStrikerGlide = false)
        {
            if (_boundState == null) return;
            PrunePocketDropsForActivePieces();
            if (!animateStrikerGlide)
            {
                _isStrikerTurnGliding = false;
            }
            Vector3 prevStrikerPos = Vector3.zero;
            bool hadPrevStriker = false;
            if (animateStrikerGlide && _pieceVisuals.TryGetValue(99, out PieceVisual3D prevSv) && prevSv.Root != null && prevSv.Root.activeSelf)
            {
                hadPrevStriker = true;
                prevStrikerPos = prevSv.Root.transform.position;
            }

            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceVisuals.TryGetValue(p.Id, out PieceVisual3D vis) || vis.Root == null) continue;
                vis.Root.SetActive(!p.Pocketed);
                if (!p.Pocketed)
                {
                    vis.Root.transform.localScale = Vector3.one;
                    Vector3 wp = MicroToWorld(p.X, p.Y);
                    vis.Root.transform.position = wp;
                    if (vis.ShadowTransform != null)
                    {
                        vis.ShadowTransform.localPosition = new Vector3(0.055f, 0.005f, -0.065f);
                    }
                    vis.PrevWorldPos = wp;
                    vis.CurrWorldPos = wp;
                    vis.LastPos = wp;
                    vis.SpinVelDeg = 0f;
                    vis.MotionShine = 0f;
                    if (vis.TopRenderer != null && vis.TopRenderer.sharedMaterial != null)
                    {
                        Color c = vis.TopRenderer.sharedMaterial.color;
                        c.a = 1f;
                        vis.TopRenderer.sharedMaterial.color = c;
                        ApplyPieceMotionShineMpb(vis, 0f);
                    }
                }
            }

            if (hadPrevStriker && !_boundState.IsFinished && _pieceVisuals.TryGetValue(99, out PieceVisual3D nextSv) && nextSv.Root != null && nextSv.Root.activeSelf)
            {
                Vector3 nextPos = nextSv.Root.transform.position;
                bool seatChanged = _lastVisualActiveSeat >= 0 && _lastVisualActiveSeat != _boundState.ActiveSeat;
                if (seatChanged || (nextPos - prevStrikerPos).magnitude > 0.45f)
                {
                    nextSv.Root.transform.position = prevStrikerPos;
                    TriggerStrikerTurnPassGlide(prevStrikerPos, nextPos);
                }
                _lastVisualActiveSeat = _boundState.ActiveSeat;
            }
        }

        private void UpdatePocketDrops3D()
        {
            if (_pocketDrops.Count == 0) return;
            float dur = CarromWorldGeometry.PocketDropDurationSec;
            for (int i = _pocketDrops.Count - 1; i >= 0; i--)
            {
                var anim = _pocketDrops[i];
                // Never let a finished drop drag a returned striker / penalty coin back into the pocket and hide it!
                if (IsPocketDropStale(_boundState, anim.PieceId))
                {
                    RestorePieceVisualAfterCancelledDrop(anim.PieceId);
                    _pocketDrops.RemoveAt(i);
                    continue;
                }
                anim.Elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(anim.Elapsed / dur);
                if (_pieceVisuals.TryGetValue(anim.PieceId, out PieceVisual3D vis) && vis.Root != null)
                {
                    CarromPocketDropSample sample = CarromWorldGeometry.EvaluatePocketDrop3Stage(anim.StartPos, anim.PocketPos, u);
                    Vector3 dropPos = sample.Position;
                    dropPos.y = Mathf.Lerp(0.015f, 0.002f, u);
                    vis.Root.transform.position = dropPos;
                    vis.Root.transform.localScale = new Vector3(sample.Scale, sample.Scale * Mathf.Lerp(1f, 0.25f, u), sample.Scale);
                    if (vis.TopRenderer != null && vis.TopRenderer.sharedMaterial != null)
                    {
                        Color c = vis.TopRenderer.sharedMaterial.color;
                        c.a = sample.Alpha;
                        vis.TopRenderer.sharedMaterial.color = c;
                    }
                    if (u >= 1f)
                    {
                        vis.Root.SetActive(false);
                        vis.Root.transform.localScale = Vector3.one;
                        if (vis.TopRenderer != null && vis.TopRenderer.sharedMaterial != null)
                        {
                            Color c = vis.TopRenderer.sharedMaterial.color;
                            c.a = 1f;
                            vis.TopRenderer.sharedMaterial.color = c;
                        }
                    }
                }
                if (u >= 1f) _pocketDrops.RemoveAt(i);
                else _pocketDrops[i] = anim;
            }
        }

        private static Vector3 MicroToWorld(long xMicro, long yMicro) => CarromWorldGeometry.MicroToUnityWorld(xMicro, yMicro, 0f);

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
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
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
                p[4], p[5], p[6], p[7], p[1], p[0], p[3], p[2], p[0], p[4], p[7], p[3],
                p[5], p[1], p[2], p[6], p[7], p[6], p[2], p[3], p[0], p[1], p[5], p[4]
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
                int v = f * 4, t = f * 6;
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

                verts[i] = new Vector3(cx, 0f, sz);
                norms[i] = new Vector3(cx, 0f, sz);
                uvs[i] = new Vector2(u, 0f);

                verts[ringVerts + i] = new Vector3(cx, 0.78f, sz);
                norms[ringVerts + i] = new Vector3(cx, 0.25f, sz).normalized;
                uvs[ringVerts + i] = new Vector2(u, 0.78f);

                verts[ringVerts * 2 + i] = new Vector3(cx * 0.90f, 1.0f, sz * 0.90f);
                norms[ringVerts * 2 + i] = new Vector3(cx * 0.45f, 0.89f, sz * 0.45f).normalized;
                uvs[ringVerts * 2 + i] = new Vector2(u, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i, b = i + 1, c = ringVerts + i, d = ringVerts + i + 1;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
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
            var cols = new Color32[size * size];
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
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return tex;
        }
    }
}
