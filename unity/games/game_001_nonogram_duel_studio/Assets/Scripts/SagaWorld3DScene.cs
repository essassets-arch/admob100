using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Real Interactive 3D Saga World Map Engine (Zero Static JPG Backdrops!).
    /// Builds a living 3D Kyoto Valley scene with:
    /// - Sculpted vertex-colored 3D rolling hill terrain + carved winding riverbed
    /// - Flowing animated 3D water shader (`Emperor/3D/AnimatedWater`)
    /// - Curved 3D cobblestone stepping-stone path + red arched 3D Kyoto bridges
    /// - Swaying 3D bamboo groves, sakura blossom trees, crimson Torii gates, glowing lanterns, golden pagodas & drifting petals
    /// - Raised beveled 3D circular stage pedestals + spinning 3D mastery crowns + bobbing 3D boss treasure chests
    /// - Your real articulated 3D Hero physically standing & hopping on the active 3D stage
    /// - Smooth inertial 3D camera drag/wheel scroll + direct 3D raycast stage clicking + razor-sharp world-projected labels!
    /// </summary>
    public sealed class SagaWorld3DScene : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler
    {
        public RawImage viewportImage;
        public RectTransform projectedOverlayRoot;

        private const int WorldLayer = 0;
        private const int StagesPerChapter = 5;
        private const int VisibleChapters = 6; // Sliding 30-stage window spanning all 1,050 levels!
        private const int MaxChapters = 210;
        private const float StageSpacingZ = 4.6f;

        private Camera _worldCamera;
        private RenderTexture _rt;
        private GameObject _worldRoot;
        private GameObject _dynamicWorldContainer;
        private VolumetricHeroRig _mapHeroRig;

        private Mesh _sphereMesh;
        private Mesh _cylinderMesh;
        private Mesh _cubeMesh;
        private Mesh _coneMesh;

        private readonly List<Material> _ownedMaterials = new List<Material>();
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>();
        private readonly List<StageNode3D> _stageNodes = new List<StageNode3D>();
        private readonly List<ChapterBanner3D> _chapterBanners = new List<ChapterBanner3D>();
        private readonly List<Transform> _spinningProps = new List<Transform>();
        private readonly List<Transform> _bobbingProps = new List<Transform>();
        private readonly List<PetalSpeck> _petals = new List<PetalSpeck>();

        private Action<int> _onStageSelected;
        private TMP_FontAsset _fontDisplay;

        private float _scrollZ;
        private float _scrollVelZ;
        private float _minScrollZ;
        private float _maxScrollZ = 60f;
        private bool _isDragging;
        private bool _dragMoved;
        private float _dragTotalPx;
        private int _highestUnlockedStage = 1;
        private int _startChapterIdx;

        private struct StageNode3D
        {
            public int LevelNumber;
            public Vector3 WorldPos;
            public bool Unlocked;
            public bool IsCurrent;
            public bool IsBoss;
            public int Stars;
            public RectTransform BadgeRect;
            public RectTransform PlayTagRect;
        }

        private struct ChapterBanner3D
        {
            public Vector3 WorldPos;
            public RectTransform BannerRect;
        }

        private struct PetalSpeck
        {
            public Transform Tf;
            public Vector3 Anchor;
            public float Phase;
            public float Speed;
            public float Radius;
        }

        public void Initialize(TMP_FontAsset fontDisplay, Action<int> onStageSelected)
        {
            _fontDisplay = fontDisplay;
            _onStageSelected = onStageSelected;
            EnsureWorldCameraAndRt();
        }

        public float CurrentScrollZ => _scrollZ;

        public void ScrollByDelta(float deltaZ)
        {
            _scrollZ = Mathf.Clamp(_scrollZ + deltaZ, _minScrollZ, _maxScrollZ);
            _scrollVelZ = 0f;
            UpdateCameraTransform();
            UpdateProjectedOverlayPositions();
        }

        public void SetWorldActive(bool active)
        {
            if (_worldCamera != null) _worldCamera.enabled = active;
            if (_worldRoot != null) _worldRoot.SetActive(active);
        }

        private void OnEnable()
        {
            EnsureWorldCameraAndRt();
            if (_worldCamera != null) _worldCamera.enabled = true;
            if (_worldRoot != null) _worldRoot.SetActive(true);
        }

        private void OnDisable()
        {
            if (_worldCamera != null) _worldCamera.enabled = false;
            if (_worldRoot != null) _worldRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            ClearWorldGeometry();
            if (_rt != null)
            {
                if (_worldCamera != null) _worldCamera.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }
            if (_worldRoot != null) Destroy(_worldRoot);
        }

        public void RebuildWorld(int highestSagaLevel, Dictionary<int, int> starsByLevel, InkMasterCharacter equippedHero)
        {
            EnsureWorldCameraAndRt();
            ClearWorldGeometry();

            _highestUnlockedStage = Math.Clamp(highestSagaLevel, 1, 1050);
            int curChap = Math.Clamp((_highestUnlockedStage - 1) / StagesPerChapter, 0, MaxChapters - 1);
            _startChapterIdx = Math.Clamp(curChap >= 4 ? curChap - 1 : 0, 0, MaxChapters - VisibleChapters);

            _dynamicWorldContainer = new GameObject("LiveKyotoWorld3D");
            _dynamicWorldContainer.transform.SetParent(_worldRoot.transform, false);

            int totalStages = VisibleChapters * StagesPerChapter;
            float totalLengthZ = (totalStages + 1) * StageSpacingZ;

            // Compute exact 3D spline positions for every stage medallion (cleanly on sunlit banks — NEVER inside river!)
            var stagePositions = new Vector3[totalStages];
            for (int i = 0; i < totalStages; i++)
            {
                int lv = _startChapterIdx * StagesPerChapter + i + 1;
                float z = (i + 1) * StageSpacingZ;
                float riverX = SampleRiverCenterX(z);
                float preferredSide = ((lv - 1) % 2 == 0) ? 1f : -1f;
                float x = riverX + preferredSide * (2.35f + Mathf.Abs(Mathf.Sin(lv * 0.7f)) * 0.55f);
                x = Mathf.Clamp(x, -3.55f, 3.55f);
                // Hard safety guarantee: keep stage pedestal >= 2.05m from river centerline so bridges & pedestals NEVER overlap!
                if (Mathf.Abs(x - riverX) < 2.05f)
                {
                    float pushDir = riverX <= 0f ? 1f : -1f;
                    x = riverX + pushDir * 2.25f;
                }
                float y = SampleTerrainHeight(x, z, riverCarve: true) + 0.16f;
                stagePositions[i] = new Vector3(x, Mathf.Max(0.28f, y), z);
            }

            // 1. Build Sculpted 3D Vertex-Colored Valley Terrain Mesh spanning all visible chapters
            BuildValleyTerrainMesh(_dynamicWorldContainer.transform, totalLengthZ, _startChapterIdx);

            // 2. Build Flowing Animated 3D River Ribbon winding down the valley!
            var leadBiome = ChapterBiomeCatalog.GetBiomeForChapterIndex(_startChapterIdx);
            BuildAnimatedRiverMesh(_dynamicWorldContainer.transform, totalLengthZ, leadBiome);

            // 3. Build Curved 3D Stepping-Stone Spline Path + 3D Arched Red Bridges where path crosses river!
            BuildCurvedPathAndBridges(_dynamicWorldContainer.transform, stagePositions, _startChapterIdx);

            // 4. Populate Lush Modular 3D Biome Architecture & Foliage (Bamboo, Sakura, Torii Gates, Pagodas, Lanterns, Clouds!)
            BuildChapterSceneryProps(_dynamicWorldContainer.transform, totalLengthZ, _startChapterIdx);

            // 5. Build Interactive Raised 3D Circular Stage Pedestals + Mastery Crowns + Boss Chests + Living 3D Hero!
            BuildStagePedestalsAndHero(_dynamicWorldContainer.transform, stagePositions, starsByLevel, equippedHero);

            // 6. Spawn Live Drifting 3D Cherry Blossom / Golden Sparkle Petals!
            BuildDriftingPetals(_dynamicWorldContainer.transform, totalLengthZ, leadBiome);

            // Focus camera smoothly right onto the player's current unlocked stage!
            int activeLocalIdx = Math.Clamp(_highestUnlockedStage - (_startChapterIdx * StagesPerChapter + 1), 0, totalStages - 1);
            _minScrollZ = stagePositions[0].z - 1.2f;
            _maxScrollZ = stagePositions[totalStages - 1].z - 2.4f;
            _scrollZ = Mathf.Clamp(stagePositions[activeLocalIdx].z - 0.8f, _minScrollZ, _maxScrollZ);
            _scrollVelZ = 0f;

            UpdateCameraTransform();
            UpdateProjectedOverlayPositions();
        }

        private void Update()
        {
            if (_worldCamera == null || !_worldCamera.enabled) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Time.unscaledTime;

            if (!_isDragging && Mathf.Abs(_scrollVelZ) > 0.01f)
            {
                _scrollZ = Mathf.Clamp(_scrollZ + _scrollVelZ * dt, _minScrollZ, _maxScrollZ);
                _scrollVelZ = Mathf.Lerp(_scrollVelZ, 0f, dt * 6.5f);
            }

            UpdateCameraTransform();

            // Animate real 3D Hero standing & gently hopping on the current stage medallion!
            if (_mapHeroRig != null)
            {
                VolumetricHeroBuilder3D.AnimateRig(_mapHeroRig, t, jumpEnergy: 0f, victoryDance: false, mapHop: true);
            }

            // Spin 3D mastery crowns & bob 3D boss treasure chests
            for (int i = 0; i < _spinningProps.Count; i++)
            {
                if (_spinningProps[i] != null) _spinningProps[i].Rotate(0f, 52f * dt, 0f, Space.Self);
            }
            for (int i = 0; i < _bobbingProps.Count; i++)
            {
                if (_bobbingProps[i] != null)
                {
                    var p = _bobbingProps[i].localPosition;
                    p.y = 0.62f + Mathf.Sin(t * 2.8f + i) * 0.14f;
                    _bobbingProps[i].localPosition = p;
                    _bobbingProps[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.4f + i) * 14f, 0f);
                }
            }

            // Drift 3D cherry blossom petals gently in the breeze
            for (int i = 0; i < _petals.Count; i++)
            {
                var p = _petals[i];
                if (p.Tf == null) continue;
                float cycle = Mathf.Repeat(t * p.Speed + p.Phase, 1f);
                float py = Mathf.Lerp(5.8f, 0.4f, cycle);
                float px = p.Anchor.x + Mathf.Sin(t * 1.6f + p.Phase * 6.28f) * p.Radius;
                float pz = p.Anchor.z + Mathf.Cos(t * 1.2f + p.Phase * 4.2f) * 0.65f;
                p.Tf.localPosition = new Vector3(px, py, pz);
                p.Tf.localRotation = Quaternion.Euler(t * 70f + i * 25f, t * 50f, t * 40f);
            }

            UpdateProjectedOverlayPositions();
        }

        private void UpdateCameraTransform()
        {
            if (_worldCamera == null) return;
            // Panoramic Candy-Crush / Royal-Match 3D Kyoto Valley camera showing lush banks, bamboo, sakura, pagodas & winding stages!
            float swayX = Mathf.Sin(_scrollZ * 0.06f) * 0.30f;
            _worldCamera.transform.localPosition = new Vector3(swayX, 16.4f, _scrollZ - 11.4f);
            _worldCamera.transform.localRotation = Quaternion.Euler(47f, -swayX * 0.9f, 0f);
            _worldCamera.fieldOfView = 45f;

            // Smoothly transition sky backdrop color across biomes as camera travels forward!
            float chapF = Mathf.Max(0f, (_scrollZ / (StagesPerChapter * StageSpacingZ)));
            int c0 = _startChapterIdx + Mathf.FloorToInt(chapF);
            int c1 = c0 + 1;
            float frac = chapF - Mathf.Floor(chapF);
            Color sky0 = ChapterBiomeCatalog.GetBiomeForChapterIndex(c0).SkyColor;
            Color sky1 = ChapterBiomeCatalog.GetBiomeForChapterIndex(c1).SkyColor;
            _worldCamera.backgroundColor = Color.Lerp(sky0, sky1, Mathf.SmoothStep(0f, 1f, frac));
        }

        private void UpdateProjectedOverlayPositions()
        {
            if (_worldCamera == null || _worldRoot == null || projectedOverlayRoot == null) return;
            Vector2 rootSize = projectedOverlayRoot.rect.size;
            if (rootSize.x < 10f || rootSize.y < 10f) return;

            Transform worldTf = _worldRoot.transform;
            for (int i = 0; i < _stageNodes.Count; i++)
            {
                var sn = _stageNodes[i];
                if (sn.BadgeRect == null) continue;
                Vector3 localNumPos = sn.IsCurrent
                    ? sn.WorldPos + new Vector3(0f, 0.26f, -0.82f)
                    : sn.WorldPos + new Vector3(0f, 0.42f, 0f);
                Vector3 vp = _worldCamera.WorldToViewportPoint(worldTf.TransformPoint(localNumPos));
                bool visible = vp.z > 0.5f && vp.y > -0.05f && vp.y < 0.96f && vp.x > -0.08f && vp.x < 1.08f;
                sn.BadgeRect.gameObject.SetActive(visible);
                if (visible)
                {
                    sn.BadgeRect.anchoredPosition = new Vector2((vp.x - 0.5f) * rootSize.x, (vp.y - 0.5f) * rootSize.y);
                }
                if (sn.PlayTagRect != null)
                {
                    Vector3 playVp = _worldCamera.WorldToViewportPoint(worldTf.TransformPoint(sn.WorldPos + new Vector3(0f, 0.08f, -1.78f)));
                    bool pVis = visible && playVp.z > 0.5f && playVp.y > 0.02f && playVp.y < 0.90f;
                    sn.PlayTagRect.gameObject.SetActive(pVis);
                    if (pVis)
                    {
                        sn.PlayTagRect.anchoredPosition = new Vector2((playVp.x - 0.5f) * rootSize.x, (playVp.y - 0.5f) * rootSize.y);
                    }
                }
            }

            for (int i = 0; i < _chapterBanners.Count; i++)
            {
                var cb = _chapterBanners[i];
                if (cb.BannerRect == null) continue;
                Vector3 vp = _worldCamera.WorldToViewportPoint(worldTf.TransformPoint(cb.WorldPos));
                bool visible = vp.z > 0.5f && vp.y > 0.04f && vp.y < 0.88f;
                cb.BannerRect.gameObject.SetActive(visible);
                if (visible)
                {
                    cb.BannerRect.anchoredPosition = new Vector2(0f, (vp.y - 0.5f) * rootSize.y);
                }
            }
        }

        // =========================================================================
        // INPUT: DRAG SCROLL, MOUSE WHEEL, AND DIRECT 3D RAYCAST STAGE TAPPING!
        // =========================================================================
        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging = true;
            _dragMoved = false;
            _dragTotalPx = 0f;
            _scrollVelZ = 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            _dragTotalPx += Mathf.Abs(eventData.delta.y) + Mathf.Abs(eventData.delta.x);
            if (_dragTotalPx > 14f) _dragMoved = true;

            // Dragging finger DOWN scrolls forward up the mountain (classic Candy Crush feel!)
            float dz = -eventData.delta.y * 0.022f;
            _scrollZ = Mathf.Clamp(_scrollZ + dz, _minScrollZ, _maxScrollZ);
            _scrollVelZ = dz / Mathf.Max(0.012f, Time.unscaledDeltaTime);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            _scrollVelZ = Mathf.Clamp(_scrollVelZ, -32f, 32f);
        }

        public void OnScroll(PointerEventData eventData)
        {
            float dz = eventData.scrollDelta.y * 2.2f;
            _scrollZ = Mathf.Clamp(_scrollZ + dz, _minScrollZ, _maxScrollZ);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_dragMoved || _worldCamera == null || viewportImage == null) return;
            var rt = viewportImage.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;

            Rect r = rt.rect;
            Vector2 vp = new Vector2((local.x - r.x) / Mathf.Max(1f, r.width), (local.y - r.y) / Mathf.Max(1f, r.height));
            Ray ray = _worldCamera.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));

            // Ray-sphere intersection against all 3D stage pedestals in world space (generous 1.65m hit radius!)
            Transform worldTf = _worldRoot != null ? _worldRoot.transform : null;
            int bestLevel = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _stageNodes.Count; i++)
            {
                var sn = _stageNodes[i];
                Vector3 centerWorld = worldTf != null ? worldTf.TransformPoint(sn.WorldPos) : sn.WorldPos;
                Vector3 toCenter = centerWorld - ray.origin;
                float proj = Vector3.Dot(toCenter, ray.direction);
                if (proj <= 0f) continue;
                Vector3 closest = ray.origin + ray.direction * proj;
                float distToPedestal = Vector3.Distance(closest, centerWorld);
                if (distToPedestal <= 1.65f && proj < bestDist)
                {
                    bestDist = proj;
                    bestLevel = sn.LevelNumber;
                }
            }

            if (bestLevel > 0)
            {
                _onStageSelected?.Invoke(bestLevel);
            }
        }

        // =========================================================================
        // 3D PROCEDURAL WORLD GEOMETRY GENERATORS
        // =========================================================================
        private static float SampleRiverCenterX(float z)
        {
            return Mathf.Sin(z * 0.11f + 0.4f) * 1.15f;
        }

        private static float SampleTerrainHeight(float x, float z, bool riverCarve)
        {
            float bankRise = Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - 2.6f) / 6.0f), 1.6f) * 3.6f;
            float rollingHills = Mathf.Sin(x * 0.45f + z * 0.22f) * 0.34f + Mathf.Cos(z * 0.31f - x * 0.28f) * 0.24f;
            float h = bankRise + rollingHills * (0.4f + Mathf.Clamp01(Mathf.Abs(x) / 4.5f));
            if (riverCarve)
            {
                float distRiver = Mathf.Abs(x - SampleRiverCenterX(z));
                float carve = Mathf.Exp(-distRiver * distRiver * 0.42f) * 1.45f;
                h -= carve;
            }
            return h;
        }

        private void BuildValleyTerrainMesh(Transform parent, float totalLengthZ, int startChap)
        {
            int segX = 28;
            int segZ = 120;
            float halfW = 9.2f;
            float zStart = -8f;
            float zEnd = totalLengthZ + 18f;

            var verts = new Vector3[(segX + 1) * (segZ + 1)];
            var colors = new Color[verts.Length];
            var tris = new int[segX * segZ * 6];

            for (int iz = 0; iz <= segZ; iz++)
            {
                float vz = iz / (float)segZ;
                float z = Mathf.Lerp(zStart, zEnd, vz);
                float chapF = Mathf.Max(0f, z / (StagesPerChapter * StageSpacingZ));
                int c0 = startChap + Mathf.FloorToInt(chapF);
                int c1 = c0 + 1;
                float frac = Mathf.SmoothStep(0f, 1f, chapF - Mathf.Floor(chapF));

                var b0 = ChapterBiomeCatalog.GetBiomeForChapterIndex(c0);
                var b1 = ChapterBiomeCatalog.GetBiomeForChapterIndex(c1);
                Color gLight = Color.Lerp(b0.GroundLight, b1.GroundLight, frac);
                Color gDark = Color.Lerp(b0.GroundDark, b1.GroundDark, frac);
                Color cliff = Color.Lerp(b0.CliffColor, b1.CliffColor, frac);

                for (int ix = 0; ix <= segX; ix++)
                {
                    float vx = ix / (float)segX;
                    float x = Mathf.Lerp(-halfW, halfW, vx);
                    float y = SampleTerrainHeight(x, z, riverCarve: true);
                    int idx = iz * (segX + 1) + ix;
                    verts[idx] = new Vector3(x, y, z);

                    float distRiver = Mathf.Abs(x - SampleRiverCenterX(z));
                    Color c;
                    if (y < -0.35f)
                    {
                        c = Color.Lerp(cliff, new Color(0.86f, 0.78f, 0.60f), 0.55f); // Warm sandy riverbed
                    }
                    else if (y > 1.85f)
                    {
                        c = Color.Lerp(gDark, cliff, Mathf.Clamp01((y - 1.85f) / 1.8f));
                    }
                    else
                    {
                        float meadowNoise = 0.5f + 0.5f * Mathf.Sin(x * 0.7f + z * 0.4f);
                        c = Color.Lerp(gDark, gLight, Mathf.Clamp01(0.35f + meadowNoise * 0.65f));
                        if (distRiver < 2.2f) c = Color.Lerp(new Color(0.92f, 0.86f, 0.68f), c, Mathf.Clamp01((distRiver - 1.1f) / 1.1f));
                    }
                    colors[idx] = c;
                }
            }

            int ti = 0;
            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int a = iz * (segX + 1) + ix;
                    int b = a + segX + 1;
                    int c = a + 1;
                    int d = b + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = c; tris[ti++] = b; tris[ti++] = d;
                }
            }

            var mesh = new Mesh { name = "KyotoValleyTerrain3D" };
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _ownedMeshes.Add(mesh);

            var mat = CreateWorldMaterial(Color.white, new Color(1f, 0.96f, 0.84f), gloss: 0.14f, windAmp: 0f);
            var go = new GameObject("ValleyTerrainMesh");
            go.layer = WorldLayer;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void BuildAnimatedRiverMesh(Transform parent, float totalLengthZ, ChapterBiomeConfig biome)
        {
            int segZ = 110;
            float zStart = -8f;
            float zEnd = totalLengthZ + 18f;
            float riverHalfW = 1.28f;

            var verts = new Vector3[(segZ + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segZ * 6];

            for (int i = 0; i <= segZ; i++)
            {
                float t = i / (float)segZ;
                float z = Mathf.Lerp(zStart, zEnd, t);
                float cx = SampleRiverCenterX(z);
                verts[i * 2] = new Vector3(cx - riverHalfW, -0.32f, z);
                verts[i * 2 + 1] = new Vector3(cx + riverHalfW, -0.32f, z);
                uvs[i * 2] = new Vector2(0f, t * 18f);
                uvs[i * 2 + 1] = new Vector2(1f, t * 18f);
            }

            int ti = 0;
            for (int i = 0; i < segZ; i++)
            {
                int a = i * 2, b = a + 2, c = a + 1, d = b + 1;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                tris[ti++] = c; tris[ti++] = b; tris[ti++] = d;
            }

            var mesh = new Mesh { name = "AnimatedKyotoRiver3D" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _ownedMeshes.Add(mesh);

            var waterTemplate = Resources.Load<Material>("Materials/AnimatedWaterBase");
            Shader waterShader = waterTemplate != null && waterTemplate.shader != null
                ? waterTemplate.shader
                : (Shader.Find("Emperor/3D/AnimatedWater") ?? Shader.Find("Emperor/3D/WorldStylized") ?? Shader.Find("Sprites/Default"));
            var waterMat = waterTemplate != null ? new Material(waterTemplate) : new Material(waterShader);
            if (waterMat.HasProperty("_ShallowColor")) waterMat.SetColor("_ShallowColor", biome.WaterShallow);
            if (waterMat.HasProperty("_DeepColor")) waterMat.SetColor("_DeepColor", biome.WaterDeep);
            if (waterMat.HasProperty("_FlowSpeed")) waterMat.SetFloat("_FlowSpeed", 1.15f);
            _ownedMaterials.Add(waterMat);

            var go = new GameObject("AnimatedRiverMesh");
            go.layer = WorldLayer;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = waterMat;
        }

        private void BuildCurvedPathAndBridges(Transform parent, Vector3[] stagePositions, int startChap)
        {
            var stoneMat = CreateWorldMaterial(new Color(0.98f, 0.94f, 0.84f), Color.white, gloss: 0.25f, windAmp: 0f);
            var goldStoneMat = CreateWorldMaterial(new Color(1.0f, 0.84f, 0.24f), Color.white, gloss: 0.72f, windAmp: 0f);
            var bridgeRedMat = CreateWorldMaterial(new Color(0.86f, 0.20f, 0.16f), new Color(1f, 0.86f, 0.56f), gloss: 0.42f, windAmp: 0f);
            var bridgeWoodMat = CreateWorldMaterial(new Color(0.74f, 0.52f, 0.32f), Color.white, gloss: 0.22f, windAmp: 0f);

            for (int i = 0; i < stagePositions.Length - 1; i++)
            {
                int lv = startChap * StagesPerChapter + i + 1;
                bool cleared = lv < _highestUnlockedStage;
                Vector3 p0 = stagePositions[i];
                Vector3 p3 = stagePositions[i + 1];
                float dz = (p3.z - p0.z) * 0.48f;
                Vector3 c1 = new Vector3(p0.x, p0.y, p0.z + dz);
                Vector3 c2 = new Vector3(p3.x, p3.y, p3.z - dz);

                bool bridgePlacedOnSegment = false;
                const int steps = 8;
                for (int s = 1; s < steps; s++)
                {
                    float u = s / (float)steps;
                    float omu = 1f - u;
                    Vector3 pt = omu * omu * omu * p0 + 3f * omu * omu * u * c1 + 3f * omu * u * u * c2 + u * u * u * p3;
                    float riverDist = Mathf.Abs(pt.x - SampleRiverCenterX(pt.z));

                    if (riverDist < 1.35f)
                    {
                        if (!bridgePlacedOnSegment)
                        {
                            bridgePlacedOnSegment = true;
                            Vector3 nextPt = (1f - (u + 0.05f)) * (1f - (u + 0.05f)) * (1f - (u + 0.05f)) * p0 +
                                             3f * (1f - (u + 0.05f)) * (1f - (u + 0.05f)) * (u + 0.05f) * c1 +
                                             3f * (1f - (u + 0.05f)) * (u + 0.05f) * (u + 0.05f) * c2 +
                                             (u + 0.05f) * (u + 0.05f) * (u + 0.05f) * p3;
                            float yaw = Mathf.Atan2(nextPt.x - pt.x, nextPt.z - pt.z) * Mathf.Rad2Deg;
                            SpawnKyotoBridge(parent, new Vector3(SampleRiverCenterX(pt.z), 0.14f, pt.z), yaw, bridgeRedMat, bridgeWoodMat);
                        }
                        continue;
                    }

                    float gy = SampleTerrainHeight(pt.x, pt.z, riverCarve: true) + 0.08f;
                    AddProp(parent, $"SteppingStone_{lv}_{s}", _cylinderMesh, cleared ? goldStoneMat : stoneMat,
                        new Vector3(pt.x, Mathf.Max(0.05f, gy), pt.z), Vector3.zero, new Vector3(0.42f, 0.09f, 0.42f));
                }
            }
        }

        private void SpawnKyotoBridge(Transform parent, Vector3 pos, float yawDeg, Material redMat, Material woodMat)
        {
            var bridge = new GameObject("KyotoRedBridge3D").transform;
            bridge.SetParent(parent, false);
            bridge.localPosition = pos;
            bridge.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Arched wooden bridge deck
            AddProp(bridge, "DeckCenter", _cubeMesh, woodMat, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(1.55f, 0.16f, 2.2f));
            AddProp(bridge, "DeckRampA", _cubeMesh, woodMat, new Vector3(0f, 0.08f, -1.45f), new Vector3(-16f, 0f, 0f), new Vector3(1.52f, 0.14f, 1.15f));
            AddProp(bridge, "DeckRampB", _cubeMesh, woodMat, new Vector3(0f, 0.08f, 1.45f), new Vector3(16f, 0f, 0f), new Vector3(1.52f, 0.14f, 1.15f));

            // Iconic crimson Kyoto bridge handrails + corner posts
            AddProp(bridge, "RailL", _cubeMesh, redMat, new Vector3(-0.74f, 0.62f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 3.6f));
            AddProp(bridge, "RailR", _cubeMesh, redMat, new Vector3(0.74f, 0.62f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 3.6f));
            for (int p = -1; p <= 1; p++)
            {
                AddProp(bridge, $"PostL_{p}", _cylinderMesh, redMat, new Vector3(-0.74f, 0.42f, p * 1.45f), Vector3.zero, new Vector3(0.14f, 0.34f, 0.14f));
                AddProp(bridge, $"PostR_{p}", _cylinderMesh, redMat, new Vector3(0.74f, 0.42f, p * 1.45f), Vector3.zero, new Vector3(0.14f, 0.34f, 0.14f));
            }
        }

        private void BuildChapterSceneryProps(Transform parent, float totalLengthZ, int startChap)
        {
            var trunkMat = CreateWorldMaterial(new Color(0.44f, 0.28f, 0.18f), Color.white, gloss: 0.15f, windAmp: 0f);
            var lanternGlowMat = CreateWorldMaterial(new Color(1.0f, 0.88f, 0.48f), Color.white, gloss: 0.6f, windAmp: 0f, emissive: 0.55f);
            var cloudMat = CreateWorldMaterial(new Color(0.98f, 0.99f, 1.0f), Color.white, gloss: 0.12f, windAmp: 0.06f);

            for (int c = 0; c < VisibleChapters; c++)
            {
                int chapIdx = startChap + c;
                var biome = ChapterBiomeCatalog.GetBiomeForChapterIndex(chapIdx);
                float zBase = c * StagesPerChapter * StageSpacingZ + 1.4f;

                var foliageA = CreateWorldMaterial(biome.FoliagePrimary, biome.RimLightColor, gloss: 0.24f, windAmp: 0.11f);
                var foliageB = CreateWorldMaterial(biome.FoliageSecondary, Color.white, gloss: 0.28f, windAmp: 0.14f);
                var archMat = CreateWorldMaterial(biome.ArchitecturePrimary, biome.ArchitectureTrim, gloss: 0.38f, windAmp: 0f);
                var trimMat = CreateWorldMaterial(biome.ArchitectureTrim, Color.white, gloss: 0.72f, windAmp: 0f);

                // Spawn Iconic 3D Crimson Torii Gate framing the chapter entrance cleanly inside view!
                float gateZ = zBase + 1.4f;
                float gateX = SampleRiverCenterX(gateZ) + (c % 2 == 0 ? -3.1f : 3.1f);
                SpawnToriiGate(parent, new Vector3(gateX, SampleTerrainHeight(gateX, gateZ, true), gateZ), archMat, trimMat);

                // Spawn Multi-Tiered 3D Kyoto Pagoda Shrine perched cleanly between stages (zero pedestal overlap!)
                float pagZ = zBase + StagesPerChapter * StageSpacingZ * 0.60f;
                float pagX = (c % 2 == 0 ? 4.95f : -4.95f);
                SpawnKyotoPagoda(parent, new Vector3(pagX, SampleTerrainHeight(pagX, pagZ, true) - 0.1f, pagZ), archMat, trimMat, lanternGlowMat);

                // Populate dense sunlit swaying 3D bamboo groves & blooming sakura trees framing BOTH banks in camera view!
                for (int k = 0; k < 18; k++)
                {
                    float side = (k % 2 == 0) ? -1f : 1f;
                    float tz = zBase + (k / 18f) * (StagesPerChapter * StageSpacingZ);
                    float tx = side * (3.75f + ((k * 37) % 100) / 100f * 2.9f);
                    float ty = SampleTerrainHeight(tx, tz, true);

                    if ((k + chapIdx) % 3 == 0)
                    {
                        SpawnBambooCluster(parent, new Vector3(tx, ty - 0.1f, tz), foliageA);
                    }
                    else
                    {
                        SpawnBlossomTree(parent, new Vector3(tx, ty - 0.1f, tz), trunkMat, k % 2 == 0 ? foliageB : foliageA, 0.92f + (k % 3) * 0.20f);
                    }
                }

                // Glowing Stone Lanterns along the valley edges
                for (int l = 0; l < 3; l++)
                {
                    float lz = zBase + (l + 0.5f) * (StagesPerChapter * StageSpacingZ / 3f);
                    float lx = (l % 2 == 0 ? -3.2f : 3.2f);
                    float ly = SampleTerrainHeight(lx, lz, true);
                    AddProp(parent, $"LanternBase_{chapIdx}_{l}", _cylinderMesh, trunkMat, new Vector3(lx, ly + 0.35f, lz), Vector3.zero, new Vector3(0.22f, 0.38f, 0.22f));
                    AddProp(parent, $"LanternGlow_{chapIdx}_{l}", _sphereMesh, lanternGlowMat, new Vector3(lx, ly + 0.82f, lz), Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f));
                    AddProp(parent, $"LanternCap_{chapIdx}_{l}", _coneMesh, archMat, new Vector3(lx, ly + 1.15f, lz), Vector3.zero, new Vector3(0.54f, 0.24f, 0.54f));
                }

                // Soft fluffy 3D clouds drifting high beside distant hills
                for (int cl = 0; cl < 2; cl++)
                {
                    float cz = zBase + cl * 11f + 4f;
                    float cx = cl == 0 ? -7.2f : 7.2f;
                    AddProp(parent, $"CloudA_{chapIdx}_{cl}", _sphereMesh, cloudMat, new Vector3(cx, 4.4f, cz), Vector3.zero, new Vector3(2.4f, 1.0f, 1.5f));
                    AddProp(parent, $"CloudB_{chapIdx}_{cl}", _sphereMesh, cloudMat, new Vector3(cx + 1.0f, 4.7f, cz + 0.3f), Vector3.zero, new Vector3(1.6f, 0.85f, 1.2f));
                }

                // Projected crisp chapter ribbon floating above chapter start!
                if (projectedOverlayRoot != null)
                {
                    var banGo = new GameObject($"ChapBanner3D_{chapIdx}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface));
                    banGo.transform.SetParent(projectedOverlayRoot, false);
                    var brt = banGo.GetComponent<RectTransform>();
                    brt.anchorMin = new Vector2(0.5f, 0.5f);
                    brt.anchorMax = new Vector2(0.5f, 0.5f);
                    brt.sizeDelta = new Vector2(680f, 66f);
                    var surf = banGo.GetComponent<StudioCardSurface>();
                    Color bCol = ParseHex(biome.AccentHex, new Color(0.02f, 0.59f, 0.41f));
                    surf.topColor = Color.Lerp(bCol, Color.white, 0.18f);
                    surf.bottomColor = Color.Lerp(bCol, Color.black, 0.22f);
                    surf.borderColor = new Color(1f, 0.85f, 0.30f);
                    surf.lipColor = Color.Lerp(bCol, Color.black, 0.42f);
                    surf.lipHeight = 0.16f;
                    surf.borderWidth = 0.020f;
                    surf.cornerRadius = 0.44f;
                    surf.ApplyMaterial();
                    banGo.GetComponent<Image>().raycastTarget = false;

                    var txt = CreateTmp(brt, "Title", ChapterBiomeCatalog.GetChapterBannerTitle(chapIdx), 24, Color.white);
                    txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
                    txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;

                    _chapterBanners.Add(new ChapterBanner3D
                    {
                        WorldPos = new Vector3(0f, 3.0f, c == 0 ? (zBase + 10.2f) : (zBase - 0.4f)),
                        BannerRect = brt
                    });
                }
            }
        }

        private void SpawnToriiGate(Transform parent, Vector3 pos, Material redMat, Material goldMat)
        {
            var g = new GameObject("ToriiGate3D").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            AddProp(g, "PillarL", _cylinderMesh, redMat, new Vector3(-0.95f, 1.3f, 0f), Vector3.zero, new Vector3(0.26f, 1.35f, 0.26f));
            AddProp(g, "PillarR", _cylinderMesh, redMat, new Vector3(0.95f, 1.3f, 0f), Vector3.zero, new Vector3(0.26f, 1.35f, 0.26f));
            AddProp(g, "TopBeam", _cubeMesh, redMat, new Vector3(0f, 2.65f, 0f), Vector3.zero, new Vector3(2.9f, 0.24f, 0.34f));
            AddProp(g, "TopCap", _cubeMesh, goldMat, new Vector3(0f, 2.82f, 0f), Vector3.zero, new Vector3(3.15f, 0.12f, 0.40f));
            AddProp(g, "SubBeam", _cubeMesh, redMat, new Vector3(0f, 2.18f, 0f), Vector3.zero, new Vector3(2.25f, 0.16f, 0.22f));
        }

        private void SpawnKyotoPagoda(Transform parent, Vector3 pos, Material bodyMat, Material trimMat, Material glowMat)
        {
            var g = new GameObject("KyotoPagoda3D").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            for (int tier = 0; tier < 3; tier++)
            {
                float s = 1.0f - tier * 0.22f;
                float y = tier * 1.15f;
                AddProp(g, $"Body_{tier}", _cubeMesh, bodyMat, new Vector3(0f, y + 0.55f, 0f), Vector3.zero, new Vector3(1.6f * s, 0.9f, 1.6f * s));
                AddProp(g, $"Window_{tier}", _cubeMesh, glowMat, new Vector3(0f, y + 0.55f, -0.82f * s), Vector3.zero, new Vector3(0.55f * s, 0.45f, 0.08f));
                AddProp(g, $"Roof_{tier}", _coneMesh, trimMat, new Vector3(0f, y + 1.18f, 0f), new Vector3(0f, 45f, 0f), new Vector3(2.65f * s, 0.55f, 2.65f * s));
            }
            AddProp(g, "Spire", _cylinderMesh, trimMat, new Vector3(0f, 3.95f, 0f), Vector3.zero, new Vector3(0.10f, 0.60f, 0.10f));
        }

        private void SpawnBambooCluster(Transform parent, Vector3 pos, Material bambooMat)
        {
            for (int b = 0; b < 3; b++)
            {
                float ox = (b - 1) * 0.34f;
                float oz = (b == 1 ? 0.28f : -0.14f);
                float h = 1.6f + (b % 2) * 0.55f;
                AddProp(parent, $"BambooStalk_{b}", _cylinderMesh, bambooMat, pos + new Vector3(ox, h * 0.5f, oz),
                    new Vector3(0f, 0f, (b - 1) * 5f), new Vector3(0.16f, h * 0.5f, 0.16f));
                AddProp(parent, $"BambooTuft_{b}", _sphereMesh, bambooMat, pos + new Vector3(ox, h + 0.15f, oz),
                    Vector3.zero, new Vector3(0.62f, 0.46f, 0.62f));
            }
        }

        private void SpawnBlossomTree(Transform parent, Vector3 pos, Material trunkMat, Material canopyMat, float scale)
        {
            AddProp(parent, "Trunk", _cylinderMesh, trunkMat, pos + new Vector3(0f, 0.72f * scale, 0f), Vector3.zero, new Vector3(0.28f * scale, 0.75f * scale, 0.28f * scale));
            AddProp(parent, "CrownMain", _sphereMesh, canopyMat, pos + new Vector3(0f, 1.75f * scale, 0f), Vector3.zero, new Vector3(1.55f * scale, 1.15f * scale, 1.55f * scale));
            AddProp(parent, "CrownL", _sphereMesh, canopyMat, pos + new Vector3(-0.62f * scale, 1.48f * scale, 0.25f * scale), Vector3.zero, new Vector3(0.95f * scale, 0.80f * scale, 0.95f * scale));
            AddProp(parent, "CrownR", _sphereMesh, canopyMat, pos + new Vector3(0.60f * scale, 1.55f * scale, -0.22f * scale), Vector3.zero, new Vector3(1.02f * scale, 0.84f * scale, 1.02f * scale));
        }

        private void BuildStagePedestalsAndHero(Transform parent, Vector3[] stagePositions, Dictionary<int, int> starsByLevel, InkMasterCharacter equippedHero)
        {
            var goldMat = CreateWorldMaterial(new Color(1.0f, 0.80f, 0.18f), Color.white, gloss: 0.86f, windAmp: 0f);
            var cobaltMat = CreateWorldMaterial(new Color(0.16f, 0.50f, 1.0f), new Color(0.76f, 0.92f, 1f), gloss: 0.78f, windAmp: 0f);
            var emeraldMat = CreateWorldMaterial(new Color(0.10f, 0.78f, 0.50f), Color.white, gloss: 0.62f, windAmp: 0f);
            var bossPurpleMat = CreateWorldMaterial(new Color(0.56f, 0.26f, 0.96f), new Color(1f, 0.84f, 0.30f), gloss: 0.72f, windAmp: 0f);
            var lockedMarbleMat = CreateWorldMaterial(new Color(0.86f, 0.90f, 0.96f), Color.white, gloss: 0.36f, windAmp: 0f);
            var whiteRimMat = CreateWorldMaterial(Color.white, new Color(1f, 0.94f, 0.78f), gloss: 0.55f, windAmp: 0f);
            var chestBlueMat = CreateWorldMaterial(new Color(0.12f, 0.28f, 0.78f), new Color(1f, 0.84f, 0.28f), gloss: 0.75f, windAmp: 0f);

            for (int i = 0; i < stagePositions.Length; i++)
            {
                int lv = _startChapterIdx * StagesPerChapter + i + 1;
                bool unlocked = lv <= _highestUnlockedStage;
                bool isCurrent = lv == _highestUnlockedStage;
                bool isBoss = lv % 5 == 0;
                int stars = starsByLevel != null && starsByLevel.TryGetValue(lv, out int st) ? st : 0;
                bool mastered = stars >= 3;

                Vector3 pos = stagePositions[i];
                float rad = isBoss ? 1.72f : isCurrent ? 1.56f : 1.32f;

                Material topMat = isCurrent ? cobaltMat : mastered ? goldMat : unlocked ? emeraldMat : isBoss ? bossPurpleMat : lockedMarbleMat;
                Material rimMat = (isCurrent || isBoss) ? goldMat : whiteRimMat;

                // Raised 3D beveled circular stage pedestal sitting right in the 3D world!
                AddProp(parent, $"PedRim_{lv}", _cylinderMesh, rimMat, pos + new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(rad * 1.12f, 0.14f, rad * 1.12f));
                AddProp(parent, $"PedTop_{lv}", _cylinderMesh, topMat, pos + new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(rad, 0.12f, rad));

                // Active Stage: Spawn YOUR REAL VOLUMETRIC 3D ARTICULATED HERO standing right on the 3D medallion!
                if (isCurrent)
                {
                    var heroAnchor = new GameObject("MapHero3DAnchor").transform;
                    heroAnchor.SetParent(parent, false);
                    heroAnchor.localPosition = pos + new Vector3(0f, 0.34f, 0f);
                    heroAnchor.localRotation = Quaternion.Euler(0f, 180f, 0f); // Face toward the player camera!
                    heroAnchor.localScale = Vector3.one * 1.48f;
                    _mapHeroRig = VolumetricHeroBuilder3D.BuildHero(equippedHero, heroAnchor, WorldLayer, isLocked: false);
                }
                else if (isBoss)
                {
                    // Bobbing 3D Emperor Treasure Chest beside every Boss Shrine!
                    float sideDir = pos.x >= 0f ? -1f : 1f;
                    var chestRoot = new GameObject($"BossChest3D_{lv}").transform;
                    chestRoot.SetParent(parent, false);
                    chestRoot.localPosition = pos + new Vector3(sideDir * 1.75f, 0.62f, 0f);
                    AddProp(chestRoot, "ChestBox", _cubeMesh, chestBlueMat, Vector3.zero, Vector3.zero, new Vector3(0.92f, 0.62f, 0.68f));
                    AddProp(chestRoot, "ChestLid", _cylinderMesh, chestBlueMat, new Vector3(0f, 0.32f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.66f, 0.46f, 0.66f));
                    AddProp(chestRoot, "ChestBand", _cubeMesh, goldMat, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.98f, 0.14f, 0.74f));
                    AddProp(chestRoot, "ChestLock", _sphereMesh, goldMat, new Vector3(0f, 0.10f, -0.38f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.14f));
                    _bobbingProps.Add(chestRoot);
                }
                else if (stars > 0)
                {
                    // Spinning 3D Golden Mastery Crowns floating above cleared stages!
                    var crownPivot = new GameObject($"MasteryCrowns3D_{lv}").transform;
                    crownPivot.SetParent(parent, false);
                    crownPivot.localPosition = pos + new Vector3(0f, 0.92f, 0f);
                    for (int s = 0; s < stars; s++)
                    {
                        float a = s * (360f / stars) * Mathf.Deg2Rad;
                        Vector3 cp = stars == 1 ? Vector3.zero : new Vector3(Mathf.Cos(a) * 0.46f, 0f, Mathf.Sin(a) * 0.46f);
                        AddProp(crownPivot, $"Crown_{s}", _coneMesh, goldMat, cp, Vector3.zero, new Vector3(0.32f, 0.34f, 0.32f));
                    }
                    _spinningProps.Add(crownPivot);
                }

                // Crisp world-projected stage number badge (clickable directly too!)
                RectTransform badgeRt = null;
                RectTransform playRt = null;
                if (projectedOverlayRoot != null)
                {
                    var badgeGo = new GameObject($"StageNum_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                    badgeGo.transform.SetParent(projectedOverlayRoot, false);
                    badgeRt = badgeGo.GetComponent<RectTransform>();
                    badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
                    badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
                    badgeRt.sizeDelta = new Vector2(118f, 76f);
                    var bImg = badgeGo.GetComponent<Image>();
                    bImg.color = new Color(1f, 1f, 1f, 0.005f); // invisible tap target right over the 3D medallion!
                    int targetLv = lv;
                    badgeGo.GetComponent<Button>().onClick.AddListener(() => _onStageSelected?.Invoke(targetLv));

                    Color numCol = (isCurrent || unlocked || isBoss) ? Color.white : new Color(0.16f, 0.22f, 0.36f);
                    var numTxt = CreateTmp(badgeRt, "Num", lv.ToString(), isBoss ? 44 : 38, numCol);
                    numTxt.rectTransform.anchorMin = Vector2.zero; numTxt.rectTransform.anchorMax = Vector2.one;
                    numTxt.rectTransform.offsetMin = Vector2.zero; numTxt.rectTransform.offsetMax = Vector2.zero;
                    var sh = numTxt.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(0.02f, 0.06f, 0.16f, 0.78f);
                    sh.effectDistance = new Vector2(0f, -3f);

                    if (isCurrent)
                    {
                        var playGo = new GameObject("Play3DPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button));
                        playGo.transform.SetParent(projectedOverlayRoot, false);
                        playRt = playGo.GetComponent<RectTransform>();
                        playRt.anchorMin = new Vector2(0.5f, 0.5f);
                        playRt.anchorMax = new Vector2(0.5f, 0.5f);
                        playRt.sizeDelta = new Vector2(154f, 52f);
                        var ps = playGo.GetComponent<StudioCardSurface>();
                        ps.topColor = new Color(1f, 0.86f, 0.24f);
                        ps.bottomColor = new Color(0.95f, 0.54f, 0.04f);
                        ps.borderColor = Color.white;
                        ps.lipColor = new Color(0.68f, 0.30f, 0.02f);
                        ps.lipHeight = 0.16f;
                        ps.cornerRadius = 0.46f;
                        ps.sheenSpeed = 1.1f;
                        ps.ApplyMaterial();
                        playGo.GetComponent<Button>().onClick.AddListener(() => _onStageSelected?.Invoke(targetLv));
                        var pt = CreateTmp(playRt, "PlayTxt", "PLAY!", 26, new Color(0.24f, 0.09f, 0.01f));
                        pt.rectTransform.anchorMin = Vector2.zero; pt.rectTransform.anchorMax = Vector2.one;
                        pt.rectTransform.offsetMin = Vector2.zero; pt.rectTransform.offsetMax = Vector2.zero;
                    }
                }

                _stageNodes.Add(new StageNode3D
                {
                    LevelNumber = lv,
                    WorldPos = pos,
                    Unlocked = unlocked,
                    IsCurrent = isCurrent,
                    IsBoss = isBoss,
                    Stars = stars,
                    BadgeRect = badgeRt,
                    PlayTagRect = playRt
                });
            }
        }

        private void BuildDriftingPetals(Transform parent, float totalLengthZ, ChapterBiomeConfig biome)
        {
            var petalMat = CreateWorldMaterial(biome.PetalParticleColor, Color.white, gloss: 0.45f, windAmp: 0f, emissive: 0.25f);
            for (int i = 0; i < 36; i++)
            {
                float z = (i / 36f) * totalLengthZ;
                float x = Mathf.Sin(i * 1.9f) * 4.6f;
                var go = AddProp(parent, $"Petal3D_{i}", _sphereMesh, petalMat, new Vector3(x, 3.2f, z), Vector3.zero, new Vector3(0.22f, 0.06f, 0.14f));
                _petals.Add(new PetalSpeck
                {
                    Tf = go.transform,
                    Anchor = new Vector3(x, 3.2f, z),
                    Phase = (i * 0.17f) % 1f,
                    Speed = 0.09f + (i % 4) * 0.025f,
                    Radius = 0.65f + (i % 3) * 0.35f
                });
            }
        }

        // =========================================================================
        // INFRASTRUCTURE HELPERS
        // =========================================================================
        private void EnsureWorldCameraAndRt()
        {
            EnsurePrimitives();
            if (_rt == null)
            {
                _rt = new RenderTexture(720, 1280, 16, RenderTextureFormat.ARGB32)
                {
                    name = "SagaWorld3DRT",
                    antiAliasing = 1,
                    filterMode = FilterMode.Bilinear
                };
                _rt.Create();
            }
            if (viewportImage != null)
            {
                viewportImage.texture = _rt;
                viewportImage.color = Color.white;
            }
            if (_worldRoot == null)
            {
                _worldRoot = new GameObject("InkClash_SagaWorld3D_OffOrigin");
                _worldRoot.transform.position = new Vector3(0f, -280f, 0f);

                var camGo = new GameObject("SagaWorld3DCamera");
                camGo.transform.SetParent(_worldRoot.transform, false);
                _worldCamera = camGo.AddComponent<Camera>();
                _worldCamera.clearFlags = CameraClearFlags.SolidColor;
                _worldCamera.backgroundColor = new Color(0.45f, 0.78f, 0.99f);
                _worldCamera.fieldOfView = 38f;
                _worldCamera.nearClipPlane = 0.5f;
                _worldCamera.farClipPlane = 95f;
                _worldCamera.targetTexture = _rt;
                _worldCamera.allowHDR = false;
                _worldCamera.allowMSAA = false;
                _worldCamera.depth = -12;
            }
        }

        private void ClearWorldGeometry()
        {
            if (_mapHeroRig != null)
            {
                _mapHeroRig.DisposeResources();
                _mapHeroRig = null;
            }
            if (_dynamicWorldContainer != null)
            {
                Destroy(_dynamicWorldContainer);
                _dynamicWorldContainer = null;
            }
            if (projectedOverlayRoot != null)
            {
                for (int i = projectedOverlayRoot.childCount - 1; i >= 0; i--)
                    Destroy(projectedOverlayRoot.GetChild(i).gameObject);
            }
            for (int i = 0; i < _ownedMaterials.Count; i++)
                if (_ownedMaterials[i] != null) Destroy(_ownedMaterials[i]);
            for (int i = 0; i < _ownedMeshes.Count; i++)
                if (_ownedMeshes[i] != null) Destroy(_ownedMeshes[i]);
            _ownedMaterials.Clear();
            _ownedMeshes.Clear();
            _stageNodes.Clear();
            _chapterBanners.Clear();
            _spinningProps.Clear();
            _bobbingProps.Clear();
            _petals.Clear();
        }

        private Material CreateWorldMaterial(Color col, Color rim, float gloss, float windAmp, float emissive = 0f)
        {
            var worldTemplate = Resources.Load<Material>("Materials/WorldStylizedBase");
            Shader s = worldTemplate != null && worldTemplate.shader != null
                ? worldTemplate.shader
                : (Shader.Find("Emperor/3D/WorldStylized") ?? Shader.Find("Emperor/3D/StudioTurntableLit") ?? Shader.Find("Sprites/Default"));
            var m = worldTemplate != null ? new Material(worldTemplate) : new Material(s);
            m.color = col;
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", rim);
            if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", gloss);
            if (m.HasProperty("_WindAmp")) m.SetFloat("_WindAmp", windAmp);
            if (m.HasProperty("_Emissive")) m.SetFloat("_Emissive", emissive);
            _ownedMaterials.Add(m);
            return m;
        }

        private GameObject AddProp(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 euler, Vector3 scale)
        {
            var go = new GameObject(name);
            go.layer = WorldLayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private TMP_Text CreateTmp(RectTransform parent, string name, string text, float size, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text;
            if (_fontDisplay != null) t.font = _fontDisplay;
            t.fontSize = size;
            t.color = col;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private void EnsurePrimitives()
        {
            _sphereMesh = ProceduralMeshKit.Sphere;
            _cylinderMesh = ProceduralMeshKit.Cylinder;
            _cubeMesh = ProceduralMeshKit.Cube;
            _coneMesh = ProceduralMeshKit.Cone;
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
        }
    }
}
