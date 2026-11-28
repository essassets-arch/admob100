using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
#if INKCLASH_GLTFAST
using GLTFast;
#endif

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Smart-Streaming Runtime `.glb` 3D Character Loader (Official Unity `glTFast` + Persistent Disk Cache).
    /// - Heroes #1-#3 (Starter Trio) load instantaneously from bundled `StreamingAssets/Models/Characters/<id>.glb`
    ///   keeping the base store APK/IPA lean (~50 MB) for optimal $1M global UA install conversion.
    /// - Heroes #4-#20 stream asynchronously on demand from CDN / local preview proxy (`/models/characters/<id>.glb`)
    ///   and persist cleanly into `Application.persistentDataPath/hero_models_3d/` for zero-network repeat loads.
    /// - Automatically triggers skeletal animation playback (Idle / Jump / Victory / Walk) on rigged .glb models
    ///   while allowing `VolumetricHeroBuilder3D` to render immediately with zero blank frame!
    /// </summary>
    public sealed class HeroModel3DLoader : MonoBehaviour
    {
        private static readonly string[] StarterBundledIds =
        {
            "char_01_kitsune_hiro",
            "char_02_mochi_tanuki",
            "char_03_sora_crane"
        };

        private string _streamBaseUrl = "";
        private Coroutine _activeLoadCo;

        public void ConfigureStreamBaseUrl(string baseUrl)
        {
            _streamBaseUrl = string.IsNullOrWhiteSpace(baseUrl) ? "" : baseUrl.TrimEnd('/');
        }

        public static bool IsStarterBundledHero(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return false;
            for (int i = 0; i < StarterBundledIds.Length; i++)
                if (StarterBundledIds[i] == characterId) return true;
            return false;
        }

        public static string GetLocalCachePath(string characterId)
        {
            string dir = Path.Combine(Application.persistentDataPath, "hero_models_3d");
            return Path.Combine(dir, $"{characterId}.glb");
        }

        public static string GetBundledStreamingPath(string characterId)
        {
            return Path.Combine(Application.streamingAssetsPath, "Models", "Characters", $"{characterId}.glb");
        }

        public static string GetStreamingModelUrl(string streamBaseUrl, string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return "";
            if (string.IsNullOrWhiteSpace(streamBaseUrl)) return $"/models/characters/{characterId}.glb";
            return $"{streamBaseUrl.TrimEnd('/')}/models/characters/{characterId}.glb";
        }

        /// <summary>
        /// Attempts to load a real rigged `.glb` model asynchronously (bundled -> disk cache -> CDN stream).
        /// Invokes `onLoaded(rootGameObject)` when a real `.glb` is instantiated; invokes `onLoaded(null)` if not yet uploaded.
        /// </summary>
        public void TryLoadHeroGlb(string characterId, Transform parent, int layer, Action<GameObject> onLoaded)
        {
            if (_activeLoadCo != null) StopCoroutine(_activeLoadCo);
            if (string.IsNullOrWhiteSpace(characterId) || !isActiveAndEnabled)
            {
                onLoaded?.Invoke(null);
                return;
            }
            _activeLoadCo = StartCoroutine(LoadGlbRoutine(characterId, parent, layer, onLoaded));
        }

        private IEnumerator LoadGlbRoutine(string characterId, Transform parent, int layer, Action<GameObject> onLoaded)
        {
            byte[] glbBytes = null;

            // 1. Check bundled StreamingAssets (Starter Heroes #1-#3 on native platforms)
            string bundledPath = GetBundledStreamingPath(characterId);
#if !UNITY_WEBGL || UNITY_EDITOR
            if (File.Exists(bundledPath))
            {
                try { glbBytes = File.ReadAllBytes(bundledPath); } catch { glbBytes = null; }
            }
#endif

            // 2. Check persistent local disk cache (Streamed Heroes #4-#20 on native platforms)
#if !UNITY_WEBGL || UNITY_EDITOR
            string cachePath = GetLocalCachePath(characterId);
            if (glbBytes == null && File.Exists(cachePath))
            {
                try { glbBytes = File.ReadAllBytes(cachePath); } catch { glbBytes = null; }
            }
#endif

            // 3. Stream asynchronously via HTTP/HTTPS (WebGL same-origin StreamingAssets OR CDN / local :4175/models/)
            if (glbBytes == null)
            {
                string remoteUrl = IsStarterBundledHero(characterId) && Application.platform == RuntimePlatform.WebGLPlayer
                    ? $"{Application.streamingAssetsPath.TrimEnd('/')}/Models/Characters/{characterId}.glb"
                    : GetStreamingModelUrl(_streamBaseUrl, characterId);

                if (!string.IsNullOrEmpty(remoteUrl))
                {
                    using (var req = UnityWebRequest.Get(remoteUrl))
                    {
                        req.timeout = 8;
                        yield return req.SendWebRequest();
                        if (req.result == UnityWebRequest.Result.Success && req.downloadHandler != null)
                        {
                            byte[] data = req.downloadHandler.data;
                            // Validate binary glTF magic header ("glTF" = 0x46546C67)
                            if (data != null && data.Length > 64 &&
                                data[0] == (byte)'g' && data[1] == (byte)'l' && data[2] == (byte)'T' && data[3] == (byte)'F')
                            {
                                glbBytes = data;
#if !UNITY_WEBGL || UNITY_EDITOR
                                try
                                {
                                    string cacheDir = Path.GetDirectoryName(cachePath);
                                    if (!string.IsNullOrEmpty(cacheDir)) Directory.CreateDirectory(cacheDir);
                                    File.WriteAllBytes(cachePath, glbBytes);
                                }
                                catch { }
#endif
                            }
                        }
                    }
                }
            }

            if (glbBytes == null || parent == null)
            {
                _activeLoadCo = null;
                onLoaded?.Invoke(null);
                yield break;
            }

#if INKCLASH_GLTFAST
            var gltf = new GltfImport();
            var loadTask = gltf.LoadGltfBinary(glbBytes);
            while (!loadTask.IsCompleted) yield return null;

            if (loadTask.IsFaulted || !loadTask.Result || parent == null)
            {
                gltf.Dispose();
                _activeLoadCo = null;
                onLoaded?.Invoke(null);
                yield break;
            }

            var holder = new GameObject($"GlbHero_{characterId}");
            holder.transform.SetParent(parent, false);
            var instTask = gltf.InstantiateMainSceneAsync(holder.transform);
            while (!instTask.IsCompleted) yield return null;

            if (instTask.IsFaulted || !instTask.Result)
            {
                Destroy(holder);
                gltf.Dispose();
                _activeLoadCo = null;
                onLoaded?.Invoke(null);
                yield break;
            }

            NormalizeAndGroundModel(holder, targetHeight: 1.48f, layer: layer);
            PlayBestAnimationClip(holder, "idle");
            Debug.Log($"[InkClash 3D] Loaded real rigged .glb model via glTFast: {characterId} ({glbBytes.Length / 1024} KB)");
            _activeLoadCo = null;
            onLoaded?.Invoke(holder);
#else
            _activeLoadCo = null;
            onLoaded?.Invoke(null);
#endif
        }

        public static void PlayBestAnimationClip(GameObject modelRoot, string keyword)
        {
            if (modelRoot == null) return;
            var legacyAnim = modelRoot.GetComponentInChildren<Animation>();
            if (legacyAnim != null)
            {
                string picked = null;
                string first = null;
                foreach (AnimationState st in legacyAnim)
                {
                    if (first == null) first = st.name;
                    if (!string.IsNullOrEmpty(keyword) && st.name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        picked = st.name;
                        break;
                    }
                }
                string clipName = picked ?? first;
                if (!string.IsNullOrEmpty(clipName))
                {
                    legacyAnim.wrapMode = keyword == "idle" || keyword == "walk" ? WrapMode.Loop : WrapMode.Once;
                    legacyAnim.CrossFade(clipName, 0.18f);
                }
            }
        }

        private static void NormalizeAndGroundModel(GameObject root, float targetHeight, int layer)
        {
            SetLayerRecursive(root, layer);
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            float h = Mathf.Max(0.05f, b.size.y);
            float scale = targetHeight / h;
            root.transform.localScale = Vector3.one * scale;

            // Recompute after scaling and seat cleanly on Y = 0.0
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            Vector3 localOffset = root.transform.parent != null
                ? root.transform.parent.InverseTransformPoint(b.center)
                : b.center;
            float bottomY = root.transform.parent != null
                ? root.transform.parent.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y
                : b.min.y;
            root.transform.localPosition -= new Vector3(localOffset.x, bottomY, localOffset.z);
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }
    }
}
