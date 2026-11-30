using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Emperor.CarromClash
{
    [Serializable]
    public class CarromChestDto
    {
        public string id;
        public int slotIndex;
        public string rarity;
        public string unlocksAt;
        public string openedAt;
    }

    [Serializable]
    public class CarromPlayerDto
    {
        public string userId;
        public string provider;
        public string displayName;
        public string avatarUrl;
        public string avatarProvider;
        public string countryCode;
        public int playerLevel;
        public int playerXp;
        public int eloRating;
        public int winStreak;
        public int bestWinStreak;
        public int totalMatches;
        public int totalWins;
        public int queensCovered;
        public int coins;
        public int freezes;
        public string equippedStrikerId;
        public string equippedBoardId;
        public string equippedPuckId;
        public string equippedTrailId;
        public string[] ownedCosmetics;
        public CarromChestDto[] winChests;
        public int dailyStreakDay;
        public string lastDailyClaimUtc;
    }

    [Serializable]
    public class CarromAuthResponseDto
    {
        public string accessToken;
        public string refreshToken;
        public int expiresInSec;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromOAuthConfigDto
    {
        public string googleWebClientId;
        public bool googleConfigured;
        public bool snapchatConfigured;
        public bool facebookConfigured;
    }

    [Serializable]
    public class CarromCompleteOAuthDto
    {
        public string status;
        public string provider;
        public string message;
        public string accessToken;
        public int expiresInSec;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromChestClaimResponseDto
    {
        public int coinsAwarded;
        public int xpAwarded;
        public string rarity;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromLeaderboardRowDto
    {
        public int rank;
        public string userId;
        public string displayName;
        public string countryCode;
        public int eloRating;
        public int playerLevel;
        public int winStreak;
        public int totalWins;
        public string equippedStrikerId;
    }

    [Serializable]
    public class CarromLeaderboardResponseDto
    {
        public string scope;
        public int total;
        public CarromLeaderboardRowDto[] entries;
    }

    /// <summary>
    /// Isolated HTTP REST Client for Carrom Clash AWS API (Port 4201 / Same-Origin 4176 WebGL Proxy).
    /// Handles silent zero-wall Guest Auth, Chest claims, Armory unlock/equip/24h trial,
    /// Trick-Shot Saga sync, and paginated Global/Country Leaderboards.
    /// </summary>
    public class CarromAwsClient : MonoBehaviour
    {
        [SerializeField] private CarromBuildConfig buildConfig;

        public string BaseApiUrl { get; private set; } = "http://127.0.0.1:4201";
        public string AccessToken { get; private set; } = string.Empty;
        public bool IsOnlineAuthenticated => !string.IsNullOrEmpty(AccessToken);

        private void Awake()
        {
            if (buildConfig == null)
            {
                buildConfig = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            }
            string webUrl = null;
#if UNITY_WEBGL && !UNITY_EDITOR
            webUrl = Application.absoluteURL;
#endif
            if (buildConfig != null)
            {
                BaseApiUrl = buildConfig.ResolveBaseApiUrl(webUrl);
            }
        }

        public string GetWebSocketUrl()
        {
            return CarromBuildConfig.BuildWebSocketUrl(BaseApiUrl, AccessToken);
        }

        public void AuthenticateGuest(
            string deviceKey,
            string displayName,
            string countryCode,
            Action<CarromAuthResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"deviceKey\":\"{Escape(deviceKey)}\",\"displayName\":\"{Escape(displayName)}\",\"countryCode\":\"{Escape(countryCode)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/auth/guest", body, false, raw =>
            {
                var dto = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                if (dto != null && !string.IsNullOrEmpty(dto.accessToken))
                {
                    AccessToken = dto.accessToken;
                    onSuccess?.Invoke(dto);
                }
                else
                {
                    onError?.Invoke("Malformed auth response");
                }
            }, onError));
        }

        public void LinkSocialProvider(
            string provider,
            string idToken,
            Action<CarromAuthResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"provider\":\"{Escape(provider)}\",\"idToken\":\"{Escape(idToken)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/auth/oauth/link", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                if (dto != null && !string.IsNullOrEmpty(dto.accessToken))
                {
                    AccessToken = dto.accessToken;
                    onSuccess?.Invoke(dto);
                }
                else
                {
                    onError?.Invoke("Malformed OAuth link response");
                }
            }, onError));
        }

        public void FetchOAuthConfig(
            Action<CarromOAuthConfigDto> onSuccess,
            Action<string> onError = null)
        {
            StartCoroutine(SendJsonRequest("GET", "/v1/auth/oauth/config", null, false, raw =>
            {
                var dto = JsonUtility.FromJson<CarromOAuthConfigDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public string BuildOAuthStartUrl(string provider, string sessionId)
        {
            string cleanProv = string.IsNullOrEmpty(provider) ? "google" : provider.Trim().ToLowerInvariant();
            return $"{BaseApiUrl}/v1/auth/oauth/start/{Uri.EscapeDataString(cleanProv)}?sessionId={Uri.EscapeDataString(sessionId ?? string.Empty)}&token={Uri.EscapeDataString(AccessToken ?? string.Empty)}";
        }

        public void CompleteOAuthSession(
            string sessionId,
            Action<CarromCompleteOAuthDto> onSuccess,
            Action<string> onError = null)
        {
            string body = $"{{\"sessionId\":\"{Escape(sessionId)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/auth/oauth/complete-session", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromCompleteOAuthDto>(raw);
                if (dto != null && dto.status == "COMPLETED" && !string.IsNullOrEmpty(dto.accessToken))
                {
                    AccessToken = dto.accessToken;
                }
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void ClaimChest(
            string chestId,
            bool instantViaRewardedAd,
            Action<CarromChestClaimResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"chestId\":\"{Escape(chestId)}\",\"instantViaRewardedAd\":{(instantViaRewardedAd ? "true" : "false")}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/chests/claim", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromChestClaimResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void UnlockCosmetic(string cosmeticId, Action<CarromPlayerDto> onSuccess, Action<string> onError)
        {
            string body = $"{{\"cosmeticId\":\"{Escape(cosmeticId)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/armory/unlock", body, true, raw =>
            {
                var wrap = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                onSuccess?.Invoke(wrap?.player);
            }, onError));
        }

        public void EquipCosmetic(string cosmeticId, Action<CarromPlayerDto> onSuccess, Action<string> onError)
        {
            string body = $"{{\"cosmeticId\":\"{Escape(cosmeticId)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/armory/equip", body, true, raw =>
            {
                var wrap = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                onSuccess?.Invoke(wrap?.player);
            }, onError));
        }

        public void StartCosmeticTrial(string cosmeticId, Action<CarromPlayerDto> onSuccess, Action<string> onError)
        {
            string body = $"{{\"cosmeticId\":\"{Escape(cosmeticId)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/armory/trial", body, true, raw =>
            {
                var wrap = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                onSuccess?.Invoke(wrap?.player);
            }, onError));
        }

        public void SyncTrickShotCompletion(int levelId, int stars, int shotsUsed, Action<CarromPlayerDto> onSuccess, Action<string> onError)
        {
            string body = $"{{\"levelId\":{levelId},\"stars\":{stars},\"shotsUsed\":{shotsUsed}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/saga/complete", body, true, raw =>
            {
                var wrap = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                onSuccess?.Invoke(wrap?.player);
            }, onError));
        }

        public void FetchGlobalLeaderboard(int limit, Action<CarromLeaderboardResponseDto> onSuccess, Action<string> onError)
        {
            int safeLimit = Mathf.Clamp(limit, 1, 50);
            StartCoroutine(SendJsonRequest("GET", $"/v1/leaderboards/global?limit={safeLimit}&offset=0", null, false, raw =>
            {
                var dto = JsonUtility.FromJson<CarromLeaderboardResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        private IEnumerator SendJsonRequest(
            string method,
            string path,
            string jsonBody,
            bool requireAuth,
            Action<string> onSuccess,
            Action<string> onError)
        {
            string url = BaseApiUrl + path;
            using var req = new UnityWebRequest(url, method);
            if (!string.IsNullOrEmpty(jsonBody))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 10;

            if (requireAuth && !string.IsNullOrEmpty(AccessToken))
            {
                req.SetRequestHeader("Authorization", "Bearer " + AccessToken);
            }

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                onSuccess?.Invoke(req.downloadHandler.text);
            }
            else
            {
                string detail = string.IsNullOrEmpty(req.downloadHandler?.text) ? req.error : req.downloadHandler.text;
                onError?.Invoke($"HTTP {req.responseCode}: {detail}");
            }
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
