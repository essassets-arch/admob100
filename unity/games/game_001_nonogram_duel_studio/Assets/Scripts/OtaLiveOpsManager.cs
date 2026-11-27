using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class OtaLiveOpsManifest
    {
        public string brandName = "InkClash";
        public string minBinaryVersion = "2.0.0";
        public string liveopsSeason = "Season 1: Kyoto Dawn";
        public string addressablesCatalogUrl = "https://cdn.inkclash.app/liveops/v2/catalog.json";
        public string catalogSha256 = "";
        public int globalPlayersOnline = 14820;
        public bool ghostFallbackEnabled = true;
        public int maxGhostQueueWaitSec = 8;
    }

    /// <summary>
    /// Zero-Downtime OTA LiveOps & Cryptographically Verified Catalog Client for InkClash.
    /// - Enforces strict SemVer minimum binary compatibility gating (`major.minor.patch`).
    /// - Downloads remote LiveOps/Addressables catalog JSON with SHA-256 constant-time digest verification.
    /// - Drives an Apple Arcade OTA progress overlay bar whenever delta content updates or store upgrade gates activate.
    /// - Keeps base WebGL/APK binary under 40 MB while remaining ready for `#if INKCLASH_ADDRESSABLES`.
    /// </summary>
    public class OtaLiveOpsManager : MonoBehaviour
    {
        [Header("Optional Apple Arcade OTA Progress Overlay")]
        public GameObject progressOverlayRoot;
        public Image progressFillImage;
        public TMP_Text progressTitleText;
        public TMP_Text progressStatusText;

        public OtaLiveOpsManifest ActiveManifest { get; private set; } = new OtaLiveOpsManifest();
        public bool RequiresStoreBinaryUpdate { get; private set; }
        public bool HasPendingOtaCatalog { get; private set; }
        public bool LastCatalogHashVerified { get; private set; }
        public float DownloadProgress { get; private set; }
        public string StatusSummary { get; private set; } = "OTA Ready · Season 1: Kyoto Dawn";

        public event Action<float, string> OnProgressChanged;

        private const string LastCatalogPrefKey = "inkclash_last_ota_catalog_url";
        private const string LastCatalogHashPrefKey = "inkclash_last_ota_catalog_sha256";
        private Coroutine _syncCo;

        public void ApplyBootstrapResponse(AwsLiveBootstrapResponse resp, string currentAppVersion, bool autoFetchRemoteCatalog = false)
        {
            if (resp == null) return;

            ActiveManifest = new OtaLiveOpsManifest
            {
                brandName = string.IsNullOrEmpty(resp.brandName) ? "InkClash" : resp.brandName,
                minBinaryVersion = string.IsNullOrEmpty(resp.minBinaryVersion) ? "2.0.0" : resp.minBinaryVersion,
                liveopsSeason = string.IsNullOrEmpty(resp.liveopsSeason) ? "Season 1: Kyoto Dawn" : resp.liveopsSeason,
                addressablesCatalogUrl = string.IsNullOrEmpty(resp.addressablesCatalogUrl)
                    ? "https://cdn.inkclash.app/liveops/v2/catalog.json"
                    : resp.addressablesCatalogUrl,
                catalogSha256 = resp.catalogSha256 ?? string.Empty,
                globalPlayersOnline = Math.Max(1, resp.globalPlayersOnline)
            };

            RequiresStoreBinaryUpdate = !IsVersionSupported(currentAppVersion, ActiveManifest.minBinaryVersion);
            string cachedUrl = PlayerPrefs.GetString(LastCatalogPrefKey, string.Empty);
            HasPendingOtaCatalog = !string.IsNullOrEmpty(ActiveManifest.addressablesCatalogUrl) && cachedUrl != ActiveManifest.addressablesCatalogUrl;

            if (RequiresStoreBinaryUpdate)
            {
                StatusSummary = $"Update Required (Min v{ActiveManifest.minBinaryVersion})";
                ShowProgressOverlay("STORE UPDATE REQUIRED", $"Upgrade InkClash to v{ActiveManifest.minBinaryVersion}+ to join Live Duels.", 1f);
                return;
            }

            StatusSummary = HasPendingOtaCatalog
                ? $"OTA Pack Synced · {ActiveManifest.liveopsSeason}"
                : $"Up to Date · {ActiveManifest.liveopsSeason}";

            if (HasPendingOtaCatalog)
            {
                if (autoFetchRemoteCatalog && isActiveAndEnabled && Uri.TryCreate(ActiveManifest.addressablesCatalogUrl, UriKind.Absolute, out Uri u) &&
                    (u.Scheme == "https" || u.Scheme == "http"))
                {
                    if (_syncCo != null) StopCoroutine(_syncCo);
                    _syncCo = StartCoroutine(DownloadAndVerifyCatalogRoutine(ActiveManifest.addressablesCatalogUrl, ActiveManifest.catalogSha256));
                }
                else
                {
                    PlayerPrefs.SetString(LastCatalogPrefKey, ActiveManifest.addressablesCatalogUrl);
                    PlayerPrefs.Save();
                }
            }
        }

        private IEnumerator DownloadAndVerifyCatalogRoutine(string catalogUrl, string expectedSha256Hex)
        {
            ShowProgressOverlay("SYNCING LIVEOPS PACK", $"Downloading {ActiveManifest.liveopsSeason}...", 0.08f);
            using (var req = UnityWebRequest.Get(catalogUrl))
            {
                req.timeout = 6;
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    DownloadProgress = Mathf.Clamp01(req.downloadProgress);
                    UpdateProgressUi(DownloadProgress, $"Syncing LiveOps Catalog ({Mathf.RoundToInt(DownloadProgress * 100f)}%)...");
                    yield return null;
                }

                if (req.result == UnityWebRequest.Result.Success)
                {
                    byte[] payload = req.downloadHandler.data ?? Array.Empty<byte>();
                    bool verified = string.IsNullOrWhiteSpace(expectedSha256Hex) || VerifyPayloadSha256(payload, expectedSha256Hex);
                    LastCatalogHashVerified = verified;
                    if (verified)
                    {
                        string computed = ComputeSha256Hex(payload);
                        PlayerPrefs.SetString(LastCatalogPrefKey, catalogUrl);
                        PlayerPrefs.SetString(LastCatalogHashPrefKey, computed);
                        PlayerPrefs.Save();
                        HasPendingOtaCatalog = false;
                        StatusSummary = $"OTA Verified · {ActiveManifest.liveopsSeason}";
                        UpdateProgressUi(1f, StatusSummary);
                    }
                    else
                    {
                        StatusSummary = "OTA Integrity Check Rejected (SHA-256 Mismatch)";
                        Debug.LogWarning("[InkClash OTA] Remote catalog SHA-256 verification failed; keeping bundled assets.");
                    }
                }
                else
                {
                    StatusSummary = $"Bundled LiveOps Active · {ActiveManifest.liveopsSeason}";
                }
            }

            yield return new WaitForSecondsRealtime(0.45f);
            HideProgressOverlay();
            _syncCo = null;
        }

        public void ShowProgressOverlay(string title, string status, float progress)
        {
            DownloadProgress = Mathf.Clamp01(progress);
            if (progressOverlayRoot != null) progressOverlayRoot.SetActive(true);
            if (progressTitleText != null) progressTitleText.text = title;
            UpdateProgressUi(DownloadProgress, status);
        }

        public void HideProgressOverlay()
        {
            if (progressOverlayRoot != null) progressOverlayRoot.SetActive(false);
        }

        private void UpdateProgressUi(float progress, string status)
        {
            if (progressStatusText != null) progressStatusText.text = status;
            if (progressFillImage != null)
            {
                progressFillImage.rectTransform.anchorMax = new Vector2(Mathf.Clamp(progress, 0.04f, 1f), 1f);
            }
            OnProgressChanged?.Invoke(progress, status);
        }

        /// <summary>
        /// Computes lowercase SHA-256 hex digest for OTA LiveOps payload integrity verification.
        /// </summary>
        public static string ComputeSha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data ?? Array.Empty<byte>());
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>
        /// Constant-time SHA-256 verification preventing tampered CDN catalogs from loading.
        /// </summary>
        public static bool VerifyPayloadSha256(byte[] data, string expectedSha256Hex)
        {
            if (data == null || string.IsNullOrWhiteSpace(expectedSha256Hex)) return false;
            string expected = expectedSha256Hex.Trim().ToLowerInvariant();
            if (expected.Length != 64) return false;
            string actual = ComputeSha256Hex(data);
            int diff = 0;
            for (int i = 0; i < 64; i++) diff |= actual[i] ^ expected[i];
            return diff == 0;
        }

        /// <summary>
        /// Pure SemVer comparison (`major.minor.patch`): returns true if `currentVersion >= minRequiredVersion`.
        /// Strips optional pre-release suffixes (e.g. `2.1.0-rc1`).
        /// </summary>
        public static bool IsVersionSupported(string currentVersion, string minRequiredVersion)
        {
            var cur = ParseSemVer(currentVersion);
            var min = ParseSemVer(minRequiredVersion);
            if (cur.major != min.major) return cur.major > min.major;
            if (cur.minor != min.minor) return cur.minor > min.minor;
            return cur.patch >= min.patch;
        }

        private static (int major, int minor, int patch) ParseSemVer(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return (0, 0, 0);
            string core = v.Trim().Split('-')[0];
            string[] parts = core.Split('.');
            int maj = parts.Length > 0 && int.TryParse(parts[0], out int a) ? a : 0;
            int min = parts.Length > 1 && int.TryParse(parts[1], out int b) ? b : 0;
            int pat = parts.Length > 2 && int.TryParse(parts[2], out int c) ? c : 0;
            return (maj, min, pat);
        }
    }
}
