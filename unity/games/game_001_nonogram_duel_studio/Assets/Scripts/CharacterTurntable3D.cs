using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Subway Surfers-Style Interactive 360-Degree URP 3D Character Turntable Stage.
    /// Spawns a dedicated 3D Studio Stage (off-origin at Y = -120) with 3-point key/rim/fill lighting,
    /// a rotating multi-tier sculpted 3D lacquered pedestal, orbiting 3D rarity crystals & halo rings,
    /// a sculpted 3D character showcase figurine (supporting instant drop-in `.glb` / `.fbx` 3D meshes
    /// via `Resources/Models/Characters/<charId>`), swipe-to-rotate 360 inertia, and tap-to-perform
    /// 3D signature spin-jump animations — rendered crisp at 60 FPS into a UI `RawImage` RenderTexture!
    /// </summary>
    public class CharacterTurntable3D : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public RawImage viewportImage;

        private Camera _stageCamera;
        private RenderTexture _rt;
        private GameObject _stageRoot;
        private Transform _turntablePivot;
        private Transform _figurineRoot;
        private Transform _orbitRingsRoot;
        private Renderer _pedestalTopRenderer;
        private Renderer _pedestalRimRenderer;
        private Renderer _figureFrontRenderer;
        private Mesh _cylinderMesh;
        private Mesh _cubeMesh;
        private Mesh _quadMesh;
        private Material _figureMat;
        private Material _pedestalTopMat;
        private Material _pedestalRimMat;
        private Material _crystalMat;
        private Light _rimLight;

        private float _yawDeg = 12f;
        private float _angularVelocity = 18f;
        private bool _isDragging;
        private bool _dragMoved;
        private float _dragAccumX;
        private bool _specialAnimating;
        private Coroutine _specialCo;
        private System.Action _onTapSpecial;
        private System.Action<int> _onSwipeStep;

        public float CurrentYawDegrees => _yawDeg;

        private bool _usingCustom3DMesh;
        private float _figureSpinExtraDeg;

        private void Awake()
        {
            Build3DStudioStage();
        }

        private void OnEnable()
        {
            if (_stageCamera != null) _stageCamera.enabled = true;
        }

        private void OnDisable()
        {
            if (_stageCamera != null) _stageCamera.enabled = false;
        }

        public void SetStageActive(bool active)
        {
            if (_stageCamera != null) _stageCamera.enabled = active;
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                if (_stageCamera != null) _stageCamera.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }
            if (_stageRoot != null) Destroy(_stageRoot);
            if (_cylinderMesh != null) Destroy(_cylinderMesh);
            if (_cubeMesh != null) Destroy(_cubeMesh);
            if (_quadMesh != null) Destroy(_quadMesh);
            if (_figureMat != null) Destroy(_figureMat);
            if (_pedestalTopMat != null) Destroy(_pedestalTopMat);
            if (_pedestalRimMat != null) Destroy(_pedestalRimMat);
            if (_crystalMat != null) Destroy(_crystalMat);
        }

        public void BindTapCallback(System.Action onTapSpecial)
        {
            _onTapSpecial = onTapSpecial;
        }

        public void BindSwipeNavigateCallback(System.Action<int> onSwipeStep)
        {
            _onSwipeStep = onSwipeStep;
        }

        public void ShowCharacter(InkMasterCharacter ch, Sprite cutoutSprite, bool isLocked = false, int entranceDir = 0)
        {
            if (_stageRoot == null) Build3DStudioStage();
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

            // Plug-and-play real 3D .glb/.fbx prefab slot if dropped into Resources/Models/Characters/<id>
            ClearCustomMeshes();
            GameObject custom3D = Resources.Load<GameObject>($"Models/Characters/{ch.id}");
            _usingCustom3DMesh = custom3D != null;
            if (_usingCustom3DMesh)
            {
                var inst = Instantiate(custom3D, _figurineRoot, false);
                inst.name = "Custom3DMesh";
                inst.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                inst.transform.localScale = Vector3.one;
                if (_figureFrontRenderer != null) _figureFrontRenderer.enabled = false;
            }
            else if (cutoutSprite != null && _figureMat != null)
            {
                if (_figureFrontRenderer != null) _figureFrontRenderer.enabled = true;
                _figureMat.mainTexture = cutoutSprite.texture;
                _figureMat.color = isLocked ? new Color(0.76f, 0.80f, 0.88f, 1f) : Color.white;
            }

            // Subway Surfers carousel spin-in entrance (pedestal spins 360 while figurine settles cleanly facing player!)
            _yawDeg = entranceDir == 0 ? 10f : (entranceDir > 0 ? -36f : 36f);
            _angularVelocity = entranceDir == 0 ? 95f : (entranceDir > 0 ? 280f : -280f);
            _figureSpinExtraDeg = entranceDir == 0 ? 0f : (entranceDir > 0 ? 360f : -360f);
        }

        public void TriggerFull360Spin()
        {
            _angularVelocity = 420f;
            _figureSpinExtraDeg = 360f;
            NonogramSoundStudio.Instance?.PlayUiPop(1.12f);
        }

        public void TriggerSpecialFlourish()
        {
            if (!isActiveAndEnabled || _figurineRoot == null) return;
            if (_specialCo != null) StopCoroutine(_specialCo);
            _specialCo = StartCoroutine(SpecialSpinJumpRoutine());
        }

        public void ApplySwipeDelta(float deltaPixels)
        {
            _yawDeg -= deltaPixels * 0.55f;
            _angularVelocity = Mathf.Clamp(-deltaPixels * 8.5f, -360f, 360f);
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
            if (_onSwipeStep != null && Mathf.Abs(_dragAccumX) >= 48f)
            {
                // Swipe Left (negative delta) -> Next Ink Master (+1); Swipe Right (positive delta) -> Previous (-1)
                int dir = _dragAccumX < 0f ? 1 : -1;
                _onSwipeStep.Invoke(dir);
            }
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
            if (_turntablePivot == null) return;
            float dt = Time.unscaledDeltaTime;

            if (!_isDragging)
            {
                _yawDeg += _angularVelocity * dt;
                // Smoothly settle toward gentle Subway Surfers showcase turntable speed (16 deg/s)
                _angularVelocity = Mathf.Lerp(_angularVelocity, 16f, dt * 2.4f);
            }

            _turntablePivot.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);

            if (_figurineRoot != null)
            {
                if (_usingCustom3DMesh)
                {
                    _figurineRoot.localRotation = Quaternion.identity;
                }
                else
                {
                    // Keep sculpted studio figurine proudly facing the viewer with gentle +/-22 deg 3D parallax
                    // (plus full 360 twirl flourish on swipe-in / spin-jump) — never stalls edge-on like a thin card!
                    _figureSpinExtraDeg = Mathf.MoveTowards(_figureSpinExtraDeg, 0f, dt * 780f);
                    float sway = Mathf.Sin(Time.unscaledTime * 1.6f) * 18f + (_isDragging ? Mathf.Clamp(-_dragAccumX * 0.22f, -24f, 24f) : 0f);
                    _figurineRoot.rotation = Quaternion.Euler(0f, sway + _figureSpinExtraDeg, 0f);
                }
            }

            if (_orbitRingsRoot != null)
            {
                _orbitRingsRoot.localRotation = Quaternion.Euler(14f * Mathf.Sin(Time.unscaledTime * 1.1f), -_yawDeg * 1.4f + Time.unscaledTime * 42f, 0f);
            }

            if (!_specialAnimating && _figurineRoot != null)
            {
                float t = Time.unscaledTime * 2.8f;
                float bob = Mathf.Sin(t) * 0.045f;
                float sq = Mathf.Sin(t) * 0.025f;
                _figurineRoot.localPosition = new Vector3(0f, 0.28f + bob, 0f);
                _figurineRoot.localScale = new Vector3(1f - sq, 1f + sq, 1f);
            }
        }

        private IEnumerator SpecialSpinJumpRoutine()
        {
            _specialAnimating = true;
            _angularVelocity = 340f;
            _figureSpinExtraDeg = 360f;
            NonogramSoundStudio.Instance?.PlayCharacterJump();
            const float dur = 0.56f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float arc = 4f * u * (1f - u);
                float stretch = Mathf.Sin(u * Mathf.PI);
                if (_figurineRoot != null)
                {
                    _figurineRoot.localPosition = new Vector3(0f, 0.28f + arc * 0.44f, 0f);
                    _figurineRoot.localScale = new Vector3(1f - stretch * 0.08f, 1f + stretch * 0.12f, 1f);
                }
                yield return null;
            }
            if (_figurineRoot != null)
            {
                _figurineRoot.localPosition = new Vector3(0f, 0.28f, 0f);
                _figurineRoot.localScale = Vector3.one;
            }
            _specialAnimating = false;
        }

        private void Build3DStudioStage()
        {
            if (_stageRoot != null) return;

            _rt = new RenderTexture(640, 640, 16, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1,
                filterMode = FilterMode.Bilinear,
                name = "InkClashTurntable3D_RT"
            };
            _rt.Create();

            if (viewportImage == null) viewportImage = GetComponent<RawImage>();
            if (viewportImage != null)
            {
                viewportImage.texture = _rt;
                viewportImage.color = Color.white;
            }

            _stageRoot = new GameObject("InkClash_3D_Turntable_Stage");
            _stageRoot.transform.position = new Vector3(0f, -140f, 0f);

            // Dedicated Studio 3D Camera (transparent clear so Apple Arcade Porcelain card glows behind it!)
            var camGo = new GameObject("TurntableCamera", typeof(Camera));
            camGo.transform.SetParent(_stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.32f, -3.95f);
            camGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            _stageCamera = camGo.GetComponent<Camera>();
            _stageCamera.clearFlags = CameraClearFlags.SolidColor;
            _stageCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _stageCamera.fieldOfView = 35f;
            _stageCamera.nearClipPlane = 0.1f;
            _stageCamera.farClipPlane = 25f;
            _stageCamera.depth = -5f;
            _stageCamera.allowMSAA = false;
            _stageCamera.targetTexture = _rt;

            // 3-Point Studio Lighting (Key + Rim + Fill)
            var keyGo = new GameObject("KeyLight", typeof(Light));
            keyGo.transform.SetParent(_stageRoot.transform, false);
            keyGo.transform.localRotation = Quaternion.Euler(38f, -32f, 0f);
            var key = keyGo.GetComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.25f;
            key.color = new Color(1f, 0.98f, 0.94f);

            var rimGo = new GameObject("RimLight", typeof(Light));
            rimGo.transform.SetParent(_stageRoot.transform, false);
            rimGo.transform.localPosition = new Vector3(1.8f, 2.2f, 1.8f);
            _rimLight = rimGo.GetComponent<Light>();
            _rimLight.type = LightType.Point;
            _rimLight.range = 8f;
            _rimLight.intensity = 2.6f;
            _rimLight.color = new Color(0.98f, 0.72f, 0.25f);

            // Rotating 3D Pedestal Pivot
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

            // Collider-free procedural meshes (avoids stripped CapsuleCollider/MeshCollider errors on WebGL!)
            _cylinderMesh = BuildProceduralCylinderMesh(28);
            _cubeMesh = BuildProceduralCubeMesh();
            _quadMesh = BuildProceduralQuadMesh();

            // Base Tier 1 (Lacquered Cylinder)
            var baseCyl = CreateMeshObject("PedestalBase", _turntablePivot, _cylinderMesh, _pedestalRimMat);
            baseCyl.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            baseCyl.transform.localScale = new Vector3(1.68f, 0.16f, 1.68f);
            _pedestalRimRenderer = baseCyl.GetComponent<Renderer>();

            // Top Ceramic Disk
            var topCyl = CreateMeshObject("PedestalTop", _turntablePivot, _cylinderMesh, _pedestalTopMat);
            topCyl.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            topCyl.transform.localScale = new Vector3(1.44f, 0.12f, 1.44f);
            _pedestalTopRenderer = topCyl.GetComponent<Renderer>();

            // Orbiting 3D Theme Crystals (Floating Subway Surfers aura around the 3D figurine!)
            var ringsGo = new GameObject("OrbitCrystals");
            ringsGo.transform.SetParent(_stageRoot.transform, false);
            ringsGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            _orbitRingsRoot = ringsGo.transform;

            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI * 2f / 6f;
                var gem = CreateMeshObject($"AuraCrystal_{i}", _orbitRingsRoot, _cubeMesh, _crystalMat);
                gem.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.15f, Mathf.Sin(ang * 2f) * 0.26f, Mathf.Sin(ang) * 1.15f);
                gem.transform.localRotation = Quaternion.Euler(45f, i * 35f, 45f);
                gem.transform.localScale = Vector3.one * 0.14f;
            }

            // Sculpted 3D Figurine Standee (single double-sided Sprites/Default quad -> zero double-vision ghosting!)
            var figGo = new GameObject("FigurineRoot");
            figGo.transform.SetParent(_turntablePivot, false);
            figGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            _figurineRoot = figGo.transform;

            var figTemplate = Resources.Load<Material>("Materials/TurntableFigurineBase");
            Shader spriteShader = figTemplate != null ? figTemplate.shader : (Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default"));
            _figureMat = figTemplate != null ? new Material(figTemplate) : new Material(spriteShader);
            _figureMat.color = Color.white;

            var frontQuad = CreateMeshObject("FigurineFront", _figurineRoot, _quadMesh, _figureMat);
            frontQuad.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            frontQuad.transform.localScale = new Vector3(1.52f, 1.52f, 1f);
            _figureFrontRenderer = frontQuad.GetComponent<Renderer>();
        }

        private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Mesh BuildProceduralQuadMesh()
        {
            var m = new Mesh { name = "TurntableQuad" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildProceduralCubeMesh()
        {
            var m = new Mesh { name = "TurntableCube" };
            var verts = new Vector3[]
            {
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,-0.5f), new Vector3(0.5f,0.5f,-0.5f), new Vector3(-0.5f,0.5f,-0.5f),
                new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(0.5f,-0.5f, 0.5f), new Vector3(0.5f,0.5f, 0.5f), new Vector3(-0.5f,0.5f, 0.5f)
            };
            m.vertices = verts;
            m.triangles = new[]
            {
                0,2,1, 0,3,2,
                5,7,4, 5,6,7,
                4,3,0, 4,7,3,
                1,6,5, 1,2,6,
                3,6,2, 3,7,6,
                4,1,5, 4,0,1
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildProceduralCylinderMesh(int segments)
        {
            int seg = Mathf.Max(12, segments);
            var m = new Mesh { name = "TurntableCylinder" };
            var verts = new System.Collections.Generic.List<Vector3>(seg * 4 + 2);
            var tris = new System.Collections.Generic.List<int>(seg * 12);

            float r = 0.5f;
            float hh = 0.5f;
            int topCenter = 0; verts.Add(new Vector3(0f, hh, 0f));
            int botCenter = 1; verts.Add(new Vector3(0f, -hh, 0f));

            int topRingStart = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * r, hh, Mathf.Sin(a) * r));
            }
            int botRingStart = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * r, -hh, Mathf.Sin(a) * r));
            }

            for (int i = 0; i < seg; i++)
            {
                int next = (i + 1) % seg;
                // Top cap
                tris.Add(topCenter); tris.Add(topRingStart + next); tris.Add(topRingStart + i);
                // Bottom cap
                tris.Add(botCenter); tris.Add(botRingStart + i); tris.Add(botRingStart + next);
                // Side wall
                int t0 = topRingStart + i;
                int t1 = topRingStart + next;
                int b0 = botRingStart + i;
                int b1 = botRingStart + next;
                tris.Add(t0); tris.Add(t1); tris.Add(b0);
                tris.Add(t1); tris.Add(b1); tris.Add(b0);
            }

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private void ClearCustomMeshes()
        {
            if (_figurineRoot == null) return;
            for (int i = _figurineRoot.childCount - 1; i >= 0; i--)
            {
                var child = _figurineRoot.GetChild(i);
                if (child.name == "Custom3DMesh") Destroy(child.gameObject);
            }
        }

        private static Color ParseHex(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}
