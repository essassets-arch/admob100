using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    public enum HeroStageCameraMode
    {
        HomeCourtyard = 0,
        Showcase360 = 1,
        VictoryPodium = 2
    }

    /// <summary>
    /// Unified Living 3D Kyoto Courtyard & True 360-Degree Volumetric Hero Stage (Subway Surfers / Brawl Stars style!).
    /// - ONE continuous live 3D URP studio world shared across Home Battle Hub, 3D Ink Masters 360° Showcase, and Victory Podium!
    /// - Renders real 3D sunlit Kyoto Courtyard architecture (inlaid jade & warm stone circular plaza, crimson Torii pillars,
    ///   glowing hanging lanterns, swaying bamboo stalks, blooming cherry blossom branches, distant sunlit clouds, and drifting 3D petals!).
    /// - Displays TRUE volumetric 360° articulated 3D Heroes (VolumetricHeroBuilder3D with full front, side, and back sculpted anatomy!)
    ///   AND seamlessly swaps in real rigged Tripo3D/Meshy `.glb` meshes via `HeroModel3DLoader` (glTFast + smart disk caching)!
    /// - Dragging horizontally rotates the hero a genuine 360° (0° front -> 90° side -> 180° back -> 360°) — ZERO flat 2D cardboard illusion!
    /// </summary>
    public class CharacterTurntable3D : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public RawImage viewportImage;
        public RawImage homeViewportImage;
        public RawImage victoryViewportImage;

        private Camera _stageCamera;
        private RenderTexture _rt;
        private GameObject _stageRoot;
        private Transform _turntablePivot;
        private Transform _figurineRoot;
        private Transform _orbitRingsRoot;
        private Transform _pedestalGroup;
        private Material _pedestalTopMat;
        private Material _pedestalRimMat;
        private Material _crystalMat;
        private Light _rimLight;
        private HeroModel3DLoader _glbLoader;

        private VolumetricHeroRig _activeVolumetricRig;
        private GameObject _activeGlbInstance;
        private readonly List<Material> _envMaterials = new List<Material>();
        private readonly List<CourtyardPetal> _petals = new List<CourtyardPetal>();

        private HeroStageCameraMode _cameraMode = HeroStageCameraMode.HomeCourtyard;
        private Vector3 _targetCamPos = new Vector3(0f, 1.85f, 5.25f);
        private Vector3 _targetCamLook = new Vector3(0f, 0.88f, 0f);
        private float _targetFov = 38f;
        private Color _targetSkyColor = new Color(0.42f, 0.77f, 0.99f);

        private float _yawDeg = 0f;
        private float _angularVelocity = 0f;
        private bool _isDragging;
        private bool _dragMoved;
        private float _dragAccumX;
        private bool _specialAnimating;
        private float _jumpEnergy;
        private Coroutine _specialCo;
        private Action _onTapSpecial;
        private Action<int> _onSwipeStep;
        private string _activeHeroId = "";

        public float CurrentYawDegrees => _yawDeg;
        public HeroStageCameraMode CurrentCameraMode => _cameraMode;
        public bool IsUsingGlbMesh => _activeGlbInstance != null;
        public string ActiveHeroId => _activeHeroId;

        private struct CourtyardPetal
        {
            public Transform Tf;
            public Vector3 BasePos;
            public float Phase;
            public float Speed;
        }

        private void Awake()
        {
            BuildUnified3DCourtyardStage();
        }

        private void OnEnable()
        {
            BuildUnified3DCourtyardStage();
            if (_stageCamera != null) _stageCamera.enabled = true;
            if (_stageRoot != null) _stageRoot.SetActive(true);
        }

        private void OnDisable()
        {
            if (_stageCamera != null) _stageCamera.enabled = false;
        }

        public void SetStageActive(bool active)
        {
            if (_stageCamera != null) _stageCamera.enabled = active;
            if (_stageRoot != null) _stageRoot.SetActive(active);
        }

        public void ConfigureGlbStreamBaseUrl(string baseUrl)
        {
            if (_glbLoader == null) _glbLoader = GetComponent<HeroModel3DLoader>() ?? gameObject.AddComponent<HeroModel3DLoader>();
            _glbLoader.ConfigureStreamBaseUrl(baseUrl);
        }

        public void BindViewportTargets(RawImage homeTarget, RawImage rosterTarget, RawImage victoryTarget = null)
        {
            homeViewportImage = homeTarget;
            viewportImage = rosterTarget != null ? rosterTarget : viewportImage;
            victoryViewportImage = victoryTarget;
            BuildUnified3DCourtyardStage();
            ApplyRenderTextureToViewports();
        }

        public void SetCameraMode(HeroStageCameraMode mode, bool instant = false)
        {
            _cameraMode = mode;
            BuildUnified3DCourtyardStage();

            switch (mode)
            {
                case HeroStageCameraMode.HomeCourtyard:
                    // Wide sunlit Kyoto Courtyard view — Crimson Torii, lanterns, bamboo & sakura frame Hero cleanly!
                    _targetCamPos = new Vector3(0f, 1.48f, 5.15f);
                    _targetCamLook = new Vector3(0f, 0.48f, 0f);
                    _targetFov = 39f;
                    _targetSkyColor = new Color(0.40f, 0.76f, 0.99f);
                    if (_pedestalGroup != null) _pedestalGroup.gameObject.SetActive(false);
                    if (_orbitRingsRoot != null) _orbitRingsRoot.gameObject.SetActive(false);
                    _angularVelocity = 0f;
                    break;

                case HeroStageCameraMode.Showcase360:
                    // Dramatic close-up 360° Turntable Showcase with sleek halo base & Kyoto Shrine backdrop!
                    _targetCamPos = new Vector3(0f, 1.42f, 4.75f);
                    _targetCamLook = new Vector3(0f, 0.56f, 0f);
                    _targetFov = 37f;
                    _targetSkyColor = new Color(0.32f, 0.68f, 0.98f);
                    if (_pedestalGroup != null) _pedestalGroup.gameObject.SetActive(true);
                    if (_orbitRingsRoot != null) _orbitRingsRoot.gameObject.SetActive(true);
                    break;

                case HeroStageCameraMode.VictoryPodium:
                    // Heroic low-angle Victory Dance celebration camera (aspect-matched to Victory Card crop window!)
                    _targetCamPos = new Vector3(0.35f, 1.56f, 5.45f);
                    _targetCamLook = new Vector3(0f, 0.92f, 0f);
                    _targetFov = 36f;
                    _targetSkyColor = new Color(0.24f, 0.56f, 0.96f);
                    if (_pedestalGroup != null) _pedestalGroup.gameObject.SetActive(true);
                    if (_orbitRingsRoot != null) _orbitRingsRoot.gameObject.SetActive(true);
                    _yawDeg = 6f;
                    _angularVelocity = 0f;
                    break;
            }

            if (instant && _stageCamera != null)
            {
                _stageCamera.transform.localPosition = _targetCamPos;
                _stageCamera.transform.LookAt(_stageRoot.transform.TransformPoint(_targetCamLook));
                _stageCamera.fieldOfView = _targetFov;
                _stageCamera.backgroundColor = _targetSkyColor;
            }
        }

        /// <summary>
        /// Sets an exact turntable yaw angle (e.g. 0 = Front, 90 = Right Profile, 180 = Full Back, 270 = Left Profile).
        /// </summary>
        public void SetYawDegrees(float yawDeg)
        {
            _yawDeg = yawDeg;
            _angularVelocity = 0f;
            if (_turntablePivot != null) _turntablePivot.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);
        }

        private void OnDestroy()
        {
            ClearCurrentHero();
            if (_rt != null)
            {
                if (_stageCamera != null) _stageCamera.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }
            if (_stageRoot != null) Destroy(_stageRoot);
            if (_pedestalTopMat != null) Destroy(_pedestalTopMat);
            if (_pedestalRimMat != null) Destroy(_pedestalRimMat);
            if (_crystalMat != null) Destroy(_crystalMat);
            for (int i = 0; i < _envMaterials.Count; i++)
                if (_envMaterials[i] != null) Destroy(_envMaterials[i]);
            _envMaterials.Clear();
        }

        public void BindTapCallback(Action onTapSpecial) => _onTapSpecial = onTapSpecial;
        public void BindSwipeNavigateCallback(Action<int> onSwipeStep) => _onSwipeStep = onSwipeStep;

        public void ShowCharacter(InkMasterCharacter ch, Sprite unusedCutoutSprite = null, bool isLocked = false, int entranceDir = 0)
        {
            BuildUnified3DCourtyardStage();
            if (ch == null) return;

            Color primary = ParseHex(ch.inkColorHex, new Color(0.145f, 0.388f, 0.922f));
            Color accent = ParseHex(ch.accentHex, new Color(0.961f, 0.620f, 0.043f));

            if (_pedestalTopMat != null)
            {
                _pedestalTopMat.color = Color.Lerp(primary, Color.white, 0.22f);
                if (_pedestalTopMat.HasProperty("_RimColor")) _pedestalTopMat.SetColor("_RimColor", accent);
            }
            if (_pedestalRimMat != null)
            {
                _pedestalRimMat.color = accent;
                if (_pedestalRimMat.HasProperty("_RimColor")) _pedestalRimMat.SetColor("_RimColor", Color.white);
            }
            if (_crystalMat != null)
            {
                _crystalMat.color = accent;
                if (_crystalMat.HasProperty("_RimColor")) _crystalMat.SetColor("_RimColor", Color.Lerp(accent, Color.white, 0.55f));
            }
            if (_rimLight != null) _rimLight.color = Color.Lerp(accent, Color.white, 0.35f);

            // Rebuild volumetric 3D articulated figurine immediately (zero blank frame!)
            ClearCurrentHero();
            _activeHeroId = ch.id;
            _activeVolumetricRig = VolumetricHeroBuilder3D.BuildHero(ch, _figurineRoot, layer: 0, isLocked: isLocked);

            // Check bundled prefab OR async glTFast `.glb` smart-streaming upgrade!
            GameObject bundledPrefab = Resources.Load<GameObject>($"Models/Characters/{ch.id}");
            if (bundledPrefab != null)
            {
                SwapToGlbHero(Instantiate(bundledPrefab, _figurineRoot, false));
            }
            else if (_glbLoader != null && isActiveAndEnabled)
            {
                string requestedId = ch.id;
                _glbLoader.TryLoadHeroGlb(requestedId, _figurineRoot, 0, loadedGo =>
                {
                    if (loadedGo == null) return;
                    if (_activeHeroId != requestedId)
                    {
                        Destroy(loadedGo);
                        return;
                    }
                    SwapToGlbHero(loadedGo);
                });
            }

            // Dynamic spin-in showcase entrance (settles proudly facing the player, or ready for free 360° drag!)
            if (_cameraMode == HeroStageCameraMode.Showcase360)
            {
                _yawDeg = entranceDir == 0 ? 12f : (entranceDir > 0 ? -160f : 160f);
                _angularVelocity = entranceDir == 0 ? 18f : (entranceDir > 0 ? 360f : -360f);
            }
            else
            {
                _yawDeg = 0f;
                _angularVelocity = 0f;
            }
        }

        private void SwapToGlbHero(GameObject glbRoot)
        {
            if (glbRoot == null) return;
            if (_activeVolumetricRig != null && _activeVolumetricRig.Root != null)
            {
                _activeVolumetricRig.Root.SetActive(false);
            }
            _activeGlbInstance = glbRoot;
            HeroModel3DLoader.PlayBestAnimationClip(_activeGlbInstance, _cameraMode == HeroStageCameraMode.VictoryPodium ? "victory" : "idle");
        }

        public void TriggerFull360Spin()
        {
            _angularVelocity = 420f;
            NonogramSoundStudio.Instance?.PlayUiPop(1.12f);
        }

        public void TriggerSpecialFlourish()
        {
            if (!isActiveAndEnabled || _figurineRoot == null) return;
            if (_activeGlbInstance != null) HeroModel3DLoader.PlayBestAnimationClip(_activeGlbInstance, "jump");
            if (_specialCo != null) StopCoroutine(_specialCo);
            _specialCo = StartCoroutine(SpecialSpinJumpRoutine());
        }

        public void ApplySwipeDelta(float deltaPixels)
        {
            // Genuine 1:1 360-degree volumetric orbit spin!
            _yawDeg -= deltaPixels * 0.72f;
            _angularVelocity = Mathf.Clamp(-deltaPixels * 9.5f, -420f, 420f);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging = true;
            _dragMoved = false;
            _dragAccumX = 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            _dragAccumX += eventData.delta.x;
            if (Mathf.Abs(_dragAccumX) > 6f) _dragMoved = true;
            ApplySwipeDelta(eventData.delta.x);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            // In Showcase360 mode, horizontal drag rotates the real 3D model freely 360° (just like Subway Surfers/Brawl Stars!),
            // while `<` / `>` arrows and the 20-hero avatar rail switch heroes cleanly without fighting 360° inspection!
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            bool wasDrag = _dragMoved;
            _isDragging = false;
            _dragMoved = false;
            if (wasDrag) return;
            TriggerSpecialFlourish();
            _onTapSpecial?.Invoke();
        }

        private void Update()
        {
            if (_turntablePivot == null || _stageCamera == null || !_stageCamera.enabled) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Time.unscaledTime;

            // Smooth unified camera interpolation between Home Courtyard <-> 360° Showcase <-> Victory Podium!
            _stageCamera.transform.localPosition = Vector3.Lerp(_stageCamera.transform.localPosition, _targetCamPos, dt * 6.5f);
            Vector3 worldLook = _stageRoot.transform.TransformPoint(_targetCamLook);
            Quaternion desiredRot = Quaternion.LookRotation(worldLook - _stageCamera.transform.position, Vector3.up);
            _stageCamera.transform.rotation = Quaternion.Slerp(_stageCamera.transform.rotation, desiredRot, dt * 7.0f);
            _stageCamera.fieldOfView = Mathf.Lerp(_stageCamera.fieldOfView, _targetFov, dt * 6.5f);
            _stageCamera.backgroundColor = Color.Lerp(_stageCamera.backgroundColor, _targetSkyColor, dt * 5.0f);

            // TRUE 360-degree turntable physics (zero flat billboard clamping!)
            if (!_isDragging)
            {
                if (_cameraMode == HeroStageCameraMode.Showcase360)
                {
                    _yawDeg += _angularVelocity * dt;
                    // Smooth inertial deceleration into a gentle 14 deg/s slow showcase drift (or hold user's dragged angle!)
                    _angularVelocity = Mathf.Lerp(_angularVelocity, 14f, dt * 2.8f);
                }
                else if (_cameraMode == HeroStageCameraMode.HomeCourtyard)
                {
                    // Gentle curious head/body turn facing player in courtyard
                    _yawDeg = Mathf.LerpAngle(_yawDeg, Mathf.Sin(t * 0.9f) * 10f, dt * 3.5f);
                }
            }
            _turntablePivot.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);

            // Elevate hero cleanly onto the low-profile Showcase disc vs directly on the Kyoto Courtyard jade plaza
            float baseHeroY = _cameraMode == HeroStageCameraMode.HomeCourtyard ? 0.02f : 0.09f;
            if (_figurineRoot != null)
            {
                _figurineRoot.localPosition = new Vector3(0f, baseHeroY, 0f);
            }

            // Animate real articulated 3D hero (breathing, blinking energy, waving, jump-flip, victory dance!)
            if (_activeVolumetricRig != null && _activeVolumetricRig.Root != null && _activeVolumetricRig.Root.activeSelf)
            {
                VolumetricHeroBuilder3D.AnimateRig(
                    _activeVolumetricRig,
                    t,
                    jumpEnergy: _jumpEnergy,
                    victoryDance: _cameraMode == HeroStageCameraMode.VictoryPodium,
                    mapHop: false);
            }

            if (_orbitRingsRoot != null && _orbitRingsRoot.gameObject.activeSelf)
            {
                _orbitRingsRoot.localRotation = Quaternion.Euler(14f * Mathf.Sin(t * 1.1f), -_yawDeg * 0.6f + t * 44f, 0f);
            }

            // Drift 3D cherry blossom petals gently across the sunlit Kyoto Courtyard!
            for (int i = 0; i < _petals.Count; i++)
            {
                var p = _petals[i];
                if (p.Tf == null) continue;
                float u = Mathf.Repeat(t * p.Speed + p.Phase, 1f);
                float py = Mathf.Lerp(4.2f, 0.1f, u);
                float px = p.BasePos.x + Mathf.Sin(t * 1.5f + p.Phase * 6.28f) * 0.65f;
                float pz = p.BasePos.z + Mathf.Cos(t * 1.1f + p.Phase * 5.0f) * 0.45f;
                p.Tf.localPosition = new Vector3(px, py, pz);
                p.Tf.localRotation = Quaternion.Euler(t * 65f + i * 20f, t * 48f, t * 36f);
            }
        }

        private IEnumerator SpecialSpinJumpRoutine()
        {
            _specialAnimating = true;
            float startYaw = _yawDeg;
            NonogramSoundStudio.Instance?.PlayCharacterJump();
            const float dur = 0.58f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                _jumpEnergy = 4f * u * (1f - u);
                if (_cameraMode != HeroStageCameraMode.HomeCourtyard)
                {
                    _yawDeg = startYaw + Mathf.SmoothStep(0f, 360f, u);
                }
                else
                {
                    _yawDeg = startYaw + Mathf.SmoothStep(0f, 360f, u);
                }
                yield return null;
            }
            _jumpEnergy = 0f;
            _specialAnimating = false;
        }

        private void BuildUnified3DCourtyardStage()
        {
            if (_stageRoot != null)
            {
                ApplyRenderTextureToViewports();
                return;
            }

            if (_glbLoader == null) _glbLoader = GetComponent<HeroModel3DLoader>() ?? gameObject.AddComponent<HeroModel3DLoader>();

            // Crisp mobile portrait RenderTexture (720x1280, MSAA off -> razor crisp & 60 FPS on iPhone Safari WebGL!)
            _rt = new RenderTexture(720, 1280, 16, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1,
                filterMode = FilterMode.Bilinear,
                name = "InkClash_Unified3DCourtyard_RT"
            };
            _rt.Create();
            ApplyRenderTextureToViewports();

            _stageRoot = new GameObject("InkClash_Unified3D_Courtyard_Stage");
            _stageRoot.transform.position = new Vector3(0f, -140f, 0f);

            // Dedicated Perspective Studio Camera looking from +Z toward origin (hero faces +Z!)
            var camGo = new GameObject("UnifiedCourtyardCamera", typeof(Camera));
            camGo.transform.SetParent(_stageRoot.transform, false);
            camGo.transform.localPosition = _targetCamPos;
            camGo.transform.LookAt(_stageRoot.transform.TransformPoint(_targetCamLook));
            _stageCamera = camGo.GetComponent<Camera>();
            _stageCamera.clearFlags = CameraClearFlags.SolidColor;
            _stageCamera.backgroundColor = _targetSkyColor;
            _stageCamera.fieldOfView = _targetFov;
            _stageCamera.nearClipPlane = 0.1f;
            _stageCamera.farClipPlane = 60f;
            _stageCamera.depth = -6f;
            _stageCamera.allowHDR = false;
            _stageCamera.allowMSAA = false;
            _stageCamera.targetTexture = _rt;

            // 3-Point Kyoto Daylight Lighting
            var keyGo = new GameObject("KeyLight", typeof(Light));
            keyGo.transform.SetParent(_stageRoot.transform, false);
            keyGo.transform.localRotation = Quaternion.Euler(36f, -28f, 0f);
            var key = keyGo.GetComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.25f;
            key.color = new Color(1f, 0.98f, 0.93f);

            var rimGo = new GameObject("RimLight", typeof(Light));
            rimGo.transform.SetParent(_stageRoot.transform, false);
            rimGo.transform.localPosition = new Vector3(2.2f, 2.6f, -2.0f);
            _rimLight = rimGo.GetComponent<Light>();
            _rimLight.type = LightType.Point;
            _rimLight.range = 10f;
            _rimLight.intensity = 2.4f;
            _rimLight.color = new Color(1.0f, 0.82f, 0.34f);

            // 1. REAL 3D SUNLIT KYOTO TEMPLE COURTYARD ENVIRONMENT!
            BuildKyotoCourtyardEnvironment(_stageRoot.transform);

            // 2. Rotating 3D Turntable Pivot & Showcase Pedestal
            var pivotGo = new GameObject("TurntablePivot");
            pivotGo.transform.SetParent(_stageRoot.transform, false);
            _turntablePivot = pivotGo.transform;

            var litTemplate = Resources.Load<Material>("Materials/TurntableLitBase");
            Shader litShader = litTemplate != null ? litTemplate.shader : (Shader.Find("Emperor/3D/StudioTurntableLit") ?? Shader.Find("Sprites/Default"));
            _pedestalTopMat = litTemplate != null ? new Material(litTemplate) : new Material(litShader);
            _pedestalTopMat.color = new Color(0.22f, 0.45f, 0.95f);
            _pedestalRimMat = litTemplate != null ? new Material(litTemplate) : new Material(litShader);
            _pedestalRimMat.color = new Color(0.96f, 0.68f, 0.12f);
            _crystalMat = litTemplate != null ? new Material(litTemplate) : new Material(litShader);
            _crystalMat.color = new Color(0.98f, 0.78f, 0.24f);

            var pedGroup = new GameObject("ShowcasePedestalGroup").transform;
            pedGroup.SetParent(_turntablePivot, false);
            _pedestalGroup = pedGroup;

            // Sleek low-profile lacquered Showcase Halo Disc cradling the Hinoki collectible base (zero awkward double stack!)
            var baseCyl = CreateMeshObject("PedestalBase", pedGroup, ProceduralMeshKit.Cylinder, _pedestalRimMat);
            baseCyl.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            baseCyl.transform.localScale = new Vector3(1.18f, 0.035f, 1.18f);

            var topCyl = CreateMeshObject("PedestalTop", pedGroup, ProceduralMeshKit.Cylinder, _pedestalTopMat);
            topCyl.transform.localPosition = new Vector3(0f, 0.065f, 0f);
            topCyl.transform.localScale = new Vector3(1.04f, 0.025f, 1.04f);

            // Tasteful small orbiting 3D Rarity Sparkles ringing cleanly AROUND the pedestal base (NEVER blocking hero's face!)
            var ringsGo = new GameObject("OrbitCrystals");
            ringsGo.transform.SetParent(_stageRoot.transform, false);
            ringsGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            _orbitRingsRoot = ringsGo.transform;
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI * 2f / 6f;
                var gem = CreateMeshObject($"AuraCrystal_{i}", _orbitRingsRoot, ProceduralMeshKit.Cube, _crystalMat);
                gem.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.18f, Mathf.Sin(ang * 2f) * 0.12f, Mathf.Sin(ang) * 1.18f);
                gem.transform.localRotation = Quaternion.Euler(45f, i * 35f, 45f);
                gem.transform.localScale = Vector3.one * 0.072f;
            }

            // Hero Figurine Anchor (rotates 100% freely 360° with _turntablePivot!)
            var figGo = new GameObject("FigurineRoot");
            figGo.transform.SetParent(_turntablePivot, false);
            figGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            _figurineRoot = figGo.transform;

            SetCameraMode(_cameraMode, instant: true);
        }

        private void BuildKyotoCourtyardEnvironment(Transform parent)
        {
            var env = new GameObject("KyotoCourtyardEnv3D").transform;
            env.SetParent(parent, false);

            Material worldTemplate = Resources.Load<Material>("Materials/WorldStylizedBase");
            Shader worldShader = worldTemplate != null && worldTemplate.shader != null
                ? worldTemplate.shader
                : (Shader.Find("Emperor/3D/WorldStylized") ?? Shader.Find("Emperor/3D/StudioTurntableLit") ?? Shader.Find("Sprites/Default"));

            Material EnvMat(Color col, Color rim, float gloss = 0.25f, float windAmp = 0f, float emissive = 0f)
            {
                var m = worldTemplate != null ? new Material(worldTemplate) : new Material(worldShader);
                m.color = col;
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", rim);
                if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", gloss);
                if (m.HasProperty("_WindAmp")) m.SetFloat("_WindAmp", windAmp);
                if (m.HasProperty("_Emissive")) m.SetFloat("_Emissive", emissive);
                _envMaterials.Add(m);
                return m;
            }

            var stoneLight = EnvMat(new Color(0.96f, 0.91f, 0.80f), new Color(1f, 0.96f, 0.85f), 0.22f);
            var stoneDark = EnvMat(new Color(0.46f, 0.42f, 0.44f), Color.white, 0.14f);
            var jadeInlay = EnvMat(new Color(0.16f, 0.72f, 0.56f), new Color(0.84f, 1f, 0.92f), 0.58f);
            var goldTrim = EnvMat(new Color(0.98f, 0.78f, 0.24f), Color.white, 0.82f);
            var toriiRed = EnvMat(new Color(0.86f, 0.20f, 0.16f), new Color(1f, 0.86f, 0.56f), 0.42f);
            var bambooMat = EnvMat(new Color(0.24f, 0.72f, 0.26f), new Color(0.86f, 1f, 0.70f), 0.28f, windAmp: 0.08f);
            var sakuraMat = EnvMat(new Color(1.0f, 0.66f, 0.80f), Color.white, 0.26f, windAmp: 0.11f);
            var lanternGlow = EnvMat(new Color(1.0f, 0.90f, 0.54f), Color.white, 0.50f, emissive: 0.65f);
            var mountainMat = EnvMat(new Color(0.38f, 0.72f, 0.52f), new Color(0.82f, 0.96f, 1f), 0.08f);
            var cloudMat = EnvMat(new Color(0.98f, 0.99f, 1f), Color.white, 0.10f, windAmp: 0.05f);
            var petalMat = EnvMat(new Color(1.0f, 0.76f, 0.88f), Color.white, 0.35f, emissive: 0.22f);

            // Circular Stepped Inlaid-Jade Kyoto Courtyard Stone Plaza!
            AddEnv(env, "PlazaOuterRim", ProceduralMeshKit.Cylinder, stoneDark, new Vector3(0f, -0.35f, 0f), Vector3.zero, new Vector3(6.8f, 0.22f, 6.8f));
            AddEnv(env, "PlazaStoneFloor", ProceduralMeshKit.Cylinder, stoneLight, new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(5.6f, 0.14f, 5.6f));
            AddEnv(env, "PlazaJadeRing", ProceduralMeshKit.Cylinder, jadeInlay, new Vector3(0f, -0.05f, 0f), Vector3.zero, new Vector3(3.4f, 0.06f, 3.4f));
            AddEnv(env, "PlazaGoldRing", ProceduralMeshKit.Cylinder, goldTrim, new Vector3(0f, -0.04f, 0f), Vector3.zero, new Vector3(3.56f, 0.05f, 3.56f));
            AddEnv(env, "PlazaInnerStone", ProceduralMeshKit.Cylinder, stoneLight, new Vector3(0f, -0.03f, 0f), Vector3.zero, new Vector3(2.55f, 0.055f, 2.55f));

            // Flanking 3D Crimson Kyoto Torii Gate + Warm Hanging Paper Lanterns framed RIGHT inside portrait 9:16 view!
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.18f;
                AddEnv(env, $"ToriiPillar_{side}", ProceduralMeshKit.Cylinder, toriiRed, new Vector3(x, 1.24f, -2.15f), Vector3.zero, new Vector3(0.20f, 1.28f, 0.20f));
                AddEnv(env, $"ToriiBase_{side}", ProceduralMeshKit.Cylinder, stoneDark, new Vector3(x, 0.10f, -2.15f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f));
                AddEnv(env, $"LanternCord_{side}", ProceduralMeshKit.Cylinder, stoneDark, new Vector3(x - side * 0.26f, 1.98f, -1.95f), Vector3.zero, new Vector3(0.03f, 0.22f, 0.03f));
                AddEnv(env, $"LanternBody_{side}", ProceduralMeshKit.Sphere, lanternGlow, new Vector3(x - side * 0.26f, 1.68f, -1.95f), Vector3.zero, new Vector3(0.28f, 0.34f, 0.28f));
                AddEnv(env, $"LanternCap_{side}", ProceduralMeshKit.Cone, toriiRed, new Vector3(x - side * 0.26f, 1.88f, -1.95f), Vector3.zero, new Vector3(0.34f, 0.12f, 0.34f));

                // Swaying Emerald Bamboo Stalks framing left/right shrine edges right inside portrait camera!
                for (int b = 0; b < 3; b++)
                {
                    float bx = side * (1.42f + b * 0.22f);
                    float bz = -2.55f - b * 0.35f;
                    AddEnv(env, $"Bamboo_{side}_{b}", ProceduralMeshKit.Cylinder, bambooMat, new Vector3(bx, 1.35f, bz), new Vector3(0f, 0f, side * (4f + b * 3f)), new Vector3(0.11f, 1.45f, 0.11f));
                    AddEnv(env, $"BambooLeaf_{side}_{b}", ProceduralMeshKit.Sphere, bambooMat, new Vector3(bx, 2.35f, bz), Vector3.zero, new Vector3(0.55f, 0.36f, 0.55f));
                }

                // Blooming Pink 3D Sakura Blossom Clusters framing upper corners!
                AddEnv(env, $"SakuraA_{side}", ProceduralMeshKit.Sphere, sakuraMat, new Vector3(side * 1.25f, 2.55f, -2.35f), Vector3.zero, new Vector3(1.15f, 0.72f, 0.95f));
                AddEnv(env, $"SakuraB_{side}", ProceduralMeshKit.Sphere, sakuraMat, new Vector3(side * 0.78f, 2.82f, -2.65f), Vector3.zero, new Vector3(0.82f, 0.58f, 0.76f));
            }
            // Grand Crimson Torii Crossbeam spanning gracefully behind the Hero!
            AddEnv(env, "ToriiCrossbeam", ProceduralMeshKit.Cube, toriiRed, new Vector3(0f, 2.34f, -2.15f), Vector3.zero, new Vector3(3.15f, 0.20f, 0.24f));
            AddEnv(env, "ToriiSubBeam", ProceduralMeshKit.Cube, toriiRed, new Vector3(0f, 1.98f, -2.15f), Vector3.zero, new Vector3(2.55f, 0.13f, 0.18f));
            AddEnv(env, "ToriiCrossGoldCap", ProceduralMeshKit.Cube, goldTrim, new Vector3(0f, 2.48f, -2.15f), Vector3.zero, new Vector3(3.38f, 0.09f, 0.28f));

            // Distant Sunlit Green Kyoto Mountains + Fluffy White Clouds!
            AddEnv(env, "HillL", ProceduralMeshKit.Sphere, mountainMat, new Vector3(-3.6f, -0.5f, -11.5f), Vector3.zero, new Vector3(8.5f, 5.2f, 6.0f));
            AddEnv(env, "HillR", ProceduralMeshKit.Sphere, mountainMat, new Vector3(3.8f, -0.4f, -12.0f), Vector3.zero, new Vector3(9.0f, 5.6f, 6.2f));
            AddEnv(env, "CloudL", ProceduralMeshKit.Sphere, cloudMat, new Vector3(-1.8f, 3.6f, -9.5f), Vector3.zero, new Vector3(2.8f, 1.0f, 1.4f));
            AddEnv(env, "CloudR", ProceduralMeshKit.Sphere, cloudMat, new Vector3(1.9f, 4.0f, -10.2f), Vector3.zero, new Vector3(3.1f, 1.1f, 1.4f));

            // 20 Live Drifting 3D Cherry Blossom Petals!
            for (int i = 0; i < 20; i++)
            {
                Vector3 bp = new Vector3(Mathf.Sin(i * 2.1f) * 2.6f, 2.2f, -0.8f + Mathf.Cos(i * 1.7f) * 1.4f);
                var pGo = AddEnv(env, $"CourtyardPetal_{i}", ProceduralMeshKit.Sphere, petalMat, bp, Vector3.zero, new Vector3(0.13f, 0.035f, 0.09f));
                _petals.Add(new CourtyardPetal
                {
                    Tf = pGo.transform,
                    BasePos = bp,
                    Phase = (i * 0.13f) % 1f,
                    Speed = 0.11f + (i % 4) * 0.03f
                });
            }
        }

        private void ApplyRenderTextureToViewports()
        {
            if (_rt == null) return;
            if (viewportImage == null) viewportImage = GetComponent<RawImage>();
            if (viewportImage != null) { viewportImage.texture = _rt; viewportImage.color = Color.white; }
            if (homeViewportImage != null) { homeViewportImage.texture = _rt; homeViewportImage.color = Color.white; }
            if (victoryViewportImage != null) { victoryViewportImage.texture = _rt; victoryViewportImage.color = Color.white; }
        }

        private void ClearCurrentHero()
        {
            if (_activeVolumetricRig != null)
            {
                _activeVolumetricRig.DisposeResources();
                if (_activeVolumetricRig.Root != null) Destroy(_activeVolumetricRig.Root);
                _activeVolumetricRig = null;
            }
            if (_activeGlbInstance != null)
            {
                Destroy(_activeGlbInstance);
                _activeGlbInstance = null;
            }
        }

        private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static GameObject AddEnv(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            var go = CreateMeshObject(name, parent, mesh, mat);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            return go;
        }

        private static Color ParseHex(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}
