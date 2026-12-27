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
    public class CarromDailyMissionDto
    {
        public string id;
        public string title;
        public int target;
        public int progress;
        public int rewardCoins;
        public bool claimed;
    }

    [Serializable]
    public class CarromCoinBucketDto
    {
        public int accumulatedCoins;
        public int maxCapacityCoins;
        public float fillRatio;
        public bool isFull;
        public int secondsUntilFull;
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
        public int goldenKeys;
        public bool socialLinkBonusClaimed;
        public string[] linkedProviders;
        public CarromDailyMissionDto[] dailyMissions;
        public int freeSpinsRemainingToday;
        public int rewardedSpinsRemainingToday;
        public CarromCoinBucketDto coinBucket;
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
    public class CarromOAuthTicketDto
    {
        public string ticket;
        public string sessionId;
        public string pollSecret;
        public string mode;
        public string provider;
        public string startUrl;
        public int expiresInSec;
    }

    [Serializable]
    public class CarromCompleteOAuthDto
    {
        public string status;
        public string provider;
        public string message;
        public string accessToken;
        public string refreshToken;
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
    public class CarromDailyClaimResponseDto
    {
        public int coinsAwarded;
        public int freezesAwarded;
        public int streakDay;
        public bool freezeShieldUsed;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromSpinResponseDto
    {
        public int segmentIndex;
        public string segmentLabel;
        public int coinsAwarded;
        public int keysAwarded;
        public bool usedRewardedAd;
        public int freeSpinsRemaining;
        public int rewardedSpinsRemaining;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromBucketClaimResponseDto
    {
        public int coinsAwarded;
        public bool doubled;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromVaultOpenResponseDto
    {
        public int coinsAwarded;
        public int xpAwarded;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromMissionClaimResponseDto
    {
        public string missionId;
        public int coinsAwarded;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromDoubleMatchResponseDto
    {
        public int coinsAwarded;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromRewardedBonusResponseDto
    {
        public string bonusType;
        public int coinsAwarded;
        public int keysAwarded;
        public int dailyRemaining;
        public bool replay;
        public bool verifiedViaSsv;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class CarromClubLiveCountDto
    {
        public string id;
        public string name;
        public int entryCoins;
        public int prizeCoins;
        public int unlockLevel;
        public int activePlayers;
        public int activeTables;
    }

    [Serializable]
    public class CarromClubLiveCountsResponseDto
    {
        public CarromClubLiveCountDto[] clubs;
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
    /// Isolated HTTP REST Client for Carrom Clash AWS API (Port 4201 / Production HTTPS).
    /// - Transparent 401 JWT auto-refresh & single retry using persisted RefreshToken.
    /// - Single-use 60s OAuth launch tickets (zero JWT in browser URLs).
    /// - Full server-authoritative Spin, Coin Bucket, Golden Vault, Daily Streak, Daily Missions,
    ///   2X Match Bonus, Armory Buy/Equip/Trial, Club Live Counts, Social Reports & DPDP Erasure.
    /// </summary>
    public class CarromAwsClient : MonoBehaviour
    {
        [SerializeField] private CarromBuildConfig buildConfig;

        public string BaseApiUrl { get; private set; } = "http://127.0.0.1:4201";
        public string AccessToken { get; private set; } = string.Empty;
        public string RefreshToken { get; private set; } = string.Empty;
        public bool IsOnlineAuthenticated => !string.IsNullOrEmpty(AccessToken);

        public event Action<string, string, CarromPlayerDto> OnTokensRefreshed;

        private bool _isRefreshing = false;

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

        public void SetStoredSessionTokens(string accessToken, string refreshToken)
        {
            if (!string.IsNullOrEmpty(accessToken)) AccessToken = accessToken;
            if (!string.IsNullOrEmpty(refreshToken)) RefreshToken = refreshToken;
        }

        public void ClearSessionTokens()
        {
            AccessToken = string.Empty;
            RefreshToken = string.Empty;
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
                    if (!string.IsNullOrEmpty(dto.refreshToken)) RefreshToken = dto.refreshToken;
                    onSuccess?.Invoke(dto);
                }
                else
                {
                    onError?.Invoke("Malformed auth response");
                }
            }, onError));
        }

        private bool _lastRefreshSucceeded = false;
        private string _lastRefreshError = "";

        public void RefreshSession(
            string refreshToken,
            Action<CarromAuthResponseDto> onSuccess,
            Action<string> onError)
        {
            string tok = !string.IsNullOrEmpty(refreshToken) ? refreshToken : RefreshToken;
            if (string.IsNullOrEmpty(tok))
            {
                onError?.Invoke("No refresh token stored.");
                return;
            }
            StartCoroutine(RefreshSessionRoutine(tok, onSuccess, onError));
        }

        private IEnumerator RefreshSessionRoutine(
            string tok,
            Action<CarromAuthResponseDto> onSuccess,
            Action<string> onError)
        {
            if (_isRefreshing)
            {
                float wait = 0f;
                while (_isRefreshing && wait < 10.5f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (_lastRefreshSucceeded && !string.IsNullOrEmpty(AccessToken))
                {
                    onSuccess?.Invoke(new CarromAuthResponseDto { accessToken = AccessToken, refreshToken = RefreshToken });
                }
                else
                {
                    onError?.Invoke(string.IsNullOrEmpty(_lastRefreshError) ? "Refresh session failed" : _lastRefreshError);
                }
                yield break;
            }

            _isRefreshing = true;
            _lastRefreshSucceeded = false;
            _lastRefreshError = "";
            try
            {
                string body = $"{{\"refreshToken\":\"{Escape(tok)}\"}}";
                string respRaw = null;
                string respErr = null;
                yield return SendJsonRequest("POST", "/v1/auth/refresh", body, false, r => respRaw = r, e => respErr = e, allowRefreshRetry: false);

                if (respErr == null && !string.IsNullOrEmpty(respRaw))
                {
                    var dto = JsonUtility.FromJson<CarromAuthResponseDto>(respRaw);
                    if (dto != null && !string.IsNullOrEmpty(dto.accessToken))
                    {
                        AccessToken = dto.accessToken;
                        if (!string.IsNullOrEmpty(dto.refreshToken)) RefreshToken = dto.refreshToken;
                        _lastRefreshSucceeded = true;
                        OnTokensRefreshed?.Invoke(AccessToken, RefreshToken, dto.player);
                        onSuccess?.Invoke(dto);
                        yield break;
                    }
                    respErr = "Malformed refresh response";
                }
                _lastRefreshError = respErr ?? "Refresh failed";
                if (_lastRefreshError.StartsWith("HTTP 401:", StringComparison.Ordinal) ||
                    _lastRefreshError.StartsWith("HTTP 403:", StringComparison.Ordinal))
                {
                    AccessToken = string.Empty;
                }
                onError?.Invoke(_lastRefreshError);
            }
            finally
            {
                _isRefreshing = false;
            }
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
                    if (!string.IsNullOrEmpty(dto.refreshToken)) RefreshToken = dto.refreshToken;
                    OnTokensRefreshed?.Invoke(AccessToken, RefreshToken, dto.player);
                    onSuccess?.Invoke(dto);
                }
                else
                {
                    onError?.Invoke("Malformed OAuth link response");
                }
            }, onError));
        }

        public void SignInWithSocialProvider(
            string provider,
            string idToken,
            string countryCode,
            Action<CarromAuthResponseDto> onSuccess,
            Action<string> onError)
        {
            string cleanCountry = string.IsNullOrWhiteSpace(countryCode) ? "IN" : countryCode.Trim().ToUpperInvariant();
            if (cleanCountry.Length > 2) cleanCountry = cleanCountry.Substring(0, 2);
            string body = $"{{\"provider\":\"{Escape(provider)}\",\"idToken\":\"{Escape(idToken)}\",\"countryCode\":\"{Escape(cleanCountry)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/auth/oauth/signin", body, false, raw =>
            {
                var dto = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                if (dto != null && !string.IsNullOrEmpty(dto.accessToken))
                {
                    AccessToken = dto.accessToken;
                    if (!string.IsNullOrEmpty(dto.refreshToken)) RefreshToken = dto.refreshToken;
                    OnTokensRefreshed?.Invoke(AccessToken, RefreshToken, dto.player);
                    onSuccess?.Invoke(dto);
                }
                else
                {
                    onError?.Invoke("Malformed OAuth sign-in response");
                }
            }, onError, allowRefreshRetry: false));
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

        public void RequestOAuthTicket(
            string provider,
            Action<CarromOAuthTicketDto> onSuccess,
            Action<string> onError = null)
        {
            string cleanProv = string.IsNullOrEmpty(provider) ? "google" : provider.Trim().ToLowerInvariant();
            string body = $"{{\"provider\":\"{Escape(cleanProv)}\"}}";
            bool hasAuth = IsOnlineAuthenticated;
            StartCoroutine(SendJsonRequest("POST", "/v1/auth/oauth/ticket", body, hasAuth, raw =>
            {
                var dto = JsonUtility.FromJson<CarromOAuthTicketDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError, allowRefreshRetry: hasAuth));
        }

        public string BuildOAuthStartUrl(string provider, string sessionId)
        {
            string cleanProv = string.IsNullOrEmpty(provider) ? "google" : provider.Trim().ToLowerInvariant();
            return $"{BaseApiUrl}/v1/auth/oauth/start/{Uri.EscapeDataString(cleanProv)}?sessionId={Uri.EscapeDataString(sessionId ?? string.Empty)}&token={Uri.EscapeDataString(AccessToken ?? string.Empty)}";
        }

        public void CompleteOAuthSession(
            string sessionId,
            Action<CarromCompleteOAuthDto> onSuccess,
            Action<string> onError = null,
            string pollSecret = null)
        {
            string body = !string.IsNullOrEmpty(pollSecret)
                ? $"{{\"sessionId\":\"{Escape(sessionId)}\",\"pollSecret\":\"{Escape(pollSecret)}\"}}"
                : $"{{\"sessionId\":\"{Escape(sessionId)}\"}}";
            bool hasAuth = IsOnlineAuthenticated;
            StartCoroutine(SendJsonRequest("POST", "/v1/auth/oauth/complete-session", body, hasAuth, raw =>
            {
                var dto = JsonUtility.FromJson<CarromCompleteOAuthDto>(raw);
                if (dto != null && dto.status == "COMPLETED" && !string.IsNullOrEmpty(dto.accessToken))
                {
                    AccessToken = dto.accessToken;
                    if (!string.IsNullOrEmpty(dto.refreshToken)) RefreshToken = dto.refreshToken;
                    OnTokensRefreshed?.Invoke(AccessToken, RefreshToken, dto.player);
                }
                onSuccess?.Invoke(dto);
            }, onError, allowRefreshRetry: hasAuth));
        }

        public void FetchCurrentPlayer(Action<CarromPlayerDto> onSuccess, Action<string> onError = null)
        {
            StartCoroutine(SendJsonRequest("GET", "/v1/auth/me", null, true, raw =>
            {
                var wrap = JsonUtility.FromJson<CarromAuthResponseDto>(raw);
                onSuccess?.Invoke(wrap?.player);
            }, onError));
        }

        public void EraseAccount(Action<bool> onComplete, Action<string> onError = null)
        {
            StartCoroutine(SendJsonRequest("DELETE", "/v1/auth/account", null, true, _ =>
            {
                ClearSessionTokens();
                onComplete?.Invoke(true);
            }, err =>
            {
                onError?.Invoke(err);
                onComplete?.Invoke(false);
            }));
        }

        public void ClaimDailyReward(
            bool doubled,
            Action<CarromDailyClaimResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"doubled\":{(doubled ? "true" : "false")}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/daily/claim", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromDailyClaimResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void SpinLuckyWheel(
            bool usedRewardedAd,
            Action<CarromSpinResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"usedRewardedAd\":{(usedRewardedAd ? "true" : "false")}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/hooks/spin", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromSpinResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void ClaimCoinBucket(
            bool doubled,
            Action<CarromBucketClaimResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"doubled\":{(doubled ? "true" : "false")}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/hooks/bucket/claim", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromBucketClaimResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void OpenGoldenKeyVault(
            Action<CarromVaultOpenResponseDto> onSuccess,
            Action<string> onError)
        {
            StartCoroutine(SendJsonRequest("POST", "/v1/hooks/vault/open", "{}", true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromVaultOpenResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void ClaimDailyMission(
            string missionId,
            Action<CarromMissionClaimResponseDto> onSuccess,
            Action<string> onError)
        {
            string body = $"{{\"missionId\":\"{Escape(missionId)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/missions/claim", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromMissionClaimResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void DoubleMatchReward(
            string matchId,
            Action<CarromDoubleMatchResponseDto> onSuccess,
            Action<string> onError)
        {
            StartCoroutine(SendJsonRequest("POST", $"/v1/matches/{Uri.EscapeDataString(matchId)}/double", "{}", true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromDoubleMatchResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        [Serializable]
        private class RewardedBonusRequest
        {
            public string bonusType;
            public string idempotencyKey;
        }

        public void ClaimRewardedBonus(
            string bonusType,
            string idempotencyKey,
            Action<CarromRewardedBonusResponseDto> onSuccess,
            Action<string> onError)
        {
            var body = JsonUtility.ToJson(new RewardedBonusRequest
            {
                bonusType = bonusType,
                idempotencyKey = idempotencyKey
            });
            StartCoroutine(SendJsonRequest("POST", "/v1/hooks/rewarded-bonus", body, true, raw =>
            {
                var dto = JsonUtility.FromJson<CarromRewardedBonusResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void FetchClubLiveCounts(
            Action<CarromClubLiveCountsResponseDto> onSuccess,
            Action<string> onError = null)
        {
            StartCoroutine(SendJsonRequest("GET", "/v1/clubs/live-counts", null, false, raw =>
            {
                var dto = JsonUtility.FromJson<CarromClubLiveCountsResponseDto>(raw);
                onSuccess?.Invoke(dto);
            }, onError));
        }

        public void SubmitSocialReport(
            string reportedUserId,
            string reason,
            string roomId,
            string transcriptJsonArray,
            Action<bool> onComplete = null)
        {
            string safeTranscript = string.IsNullOrEmpty(transcriptJsonArray) ? "[]" : transcriptJsonArray;
            string body = $"{{\"reportedUserId\":\"{Escape(reportedUserId)}\",\"reason\":\"{Escape(reason)}\",\"roomId\":\"{Escape(roomId)}\",\"transcript\":{safeTranscript}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/social/report", body, true,
                _ => onComplete?.Invoke(true),
                _ => onComplete?.Invoke(false)));
        }

        public void SyncOfflinePracticeXp(string subMode, int matchesCompleted = 1)
        {
            string cleanMode = subMode == "pass_and_play" ? "pass_and_play" : "vs_bot";
            string body = $"{{\"subMode\":\"{cleanMode}\",\"matchesCompleted\":{Mathf.Clamp(matchesCompleted, 1, 20)}}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/offline/sync-xp", body, true, _ => { }, _ => { }));
        }

        public void RegisterPushToken(string token, string countryCode, string appVersion)
        {
            if (!IsOnlineAuthenticated || string.IsNullOrWhiteSpace(token) || token.Trim().Length < 16) return;
#if UNITY_IOS
            const string platform = "ios";
#else
            const string platform = "android";
#endif
            string cc = string.IsNullOrWhiteSpace(countryCode) ? "IN" : countryCode.Trim().ToUpperInvariant();
            if (cc.Length > 2) cc = cc.Substring(0, 2);
            string ver = string.IsNullOrWhiteSpace(appVersion) ? Application.version : appVersion.Trim();
            string body = $"{{\"token\":\"{Escape(token.Trim())}\",\"platform\":\"{platform}\",\"countryCode\":\"{Escape(cc)}\",\"appVersion\":\"{Escape(ver)}\"}}";
            StartCoroutine(SendJsonRequest("POST", "/v1/push/register", body, true, _ => { }, _ => { }));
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
            Action<string> onError,
            bool allowRefreshRetry = true)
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
                yield break;
            }

            // Transparent 401 JWT refresh + single retry!
            if (req.responseCode == 401 && requireAuth && allowRefreshRetry && !string.IsNullOrEmpty(RefreshToken))
            {
                bool refreshed = false;
                yield return TryRefreshTokenInline(ok => refreshed = ok);
                if (refreshed)
                {
                    yield return SendJsonRequest(method, path, jsonBody, true, onSuccess, onError, allowRefreshRetry: false);
                    yield break;
                }
            }

            string detail = string.IsNullOrEmpty(req.downloadHandler?.text) ? req.error : req.downloadHandler.text;
            onError?.Invoke($"HTTP {req.responseCode}: {detail}");
        }

        private IEnumerator TryRefreshTokenInline(Action<bool> onDone)
        {
            if (_isRefreshing)
            {
                float wait = 0f;
                while (_isRefreshing && wait < 10.5f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
                onDone?.Invoke(!_isRefreshing && _lastRefreshSucceeded && !string.IsNullOrEmpty(AccessToken));
                yield break;
            }

            _isRefreshing = true;
            _lastRefreshSucceeded = false;
            _lastRefreshError = "";
            try
            {
                string body = $"{{\"refreshToken\":\"{Escape(RefreshToken)}\"}}";
                using var req = new UnityWebRequest(BaseApiUrl + "/v1/auth/refresh", "POST");
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.SetRequestHeader("Content-Type", "application/json");
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 10;

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    var dto = JsonUtility.FromJson<CarromAuthResponseDto>(req.downloadHandler.text);
                    if (dto != null && !string.IsNullOrEmpty(dto.accessToken))
                    {
                        AccessToken = dto.accessToken;
                        if (!string.IsNullOrEmpty(dto.refreshToken)) RefreshToken = dto.refreshToken;
                        _lastRefreshSucceeded = true;
                        OnTokensRefreshed?.Invoke(AccessToken, RefreshToken, dto.player);
                        onDone?.Invoke(true);
                        yield break;
                    }
                }
                else if (req.responseCode == 401 || req.responseCode == 403)
                {
                    AccessToken = string.Empty;
                }
                _lastRefreshError = req.error ?? "Refresh failed";
                onDone?.Invoke(false);
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\r", "\\r")
                    .Replace("\n", "\\n")
                    .Replace("\t", "\\t");
        }
    }
}
