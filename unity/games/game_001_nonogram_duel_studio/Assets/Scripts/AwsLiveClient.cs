using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class AwsChatPolicyDto
    {
        public bool enabled = true;
        public int rateLimitMs = 2000;
        public int maxMessageLength = 140;
        public bool profanityFilterStrict = true;
    }

    [Serializable]
    public class AwsLiveBootstrapResponse
    {
        public string brandName;
        public string minBinaryVersion;
        public string liveopsSeason;
        public string addressablesCatalogUrl;
        public string catalogSha256;
        public int globalPlayersOnline;
        public RemoteAdMobPolicy admobPolicy;
        public OfflineCoinDecayConfig offlineCoinVault;
        public AwsChatPolicyDto chatPolicy;
    }

    [Serializable]
    public class AwsChatMessageDto
    {
        public string id;
        public string channel;
        public string userId;
        public string displayName;
        public string countryCode;
        public string equippedCharId;
        public string kind;
        public string text;
        public string roomCode;
        public int boardSize;
        public string createdAt;
    }

    [Serializable]
    public class AwsChatListResponseDto
    {
        public bool enabled;
        public string channel;
        public AwsChatMessageDto[] items;
    }

    [Serializable]
    public class AwsChatPostTextDto
    {
        public string channel;
        public string kind;
        public string text;
        public bool isUnder13SafeChat;
    }

    [Serializable]
    public class AwsChatPostRoomInviteDto
    {
        public string channel;
        public string kind;
        public string roomCode;
        public bool isUnder13SafeChat;
    }

    [Serializable]
    public class AwsChatPostResponseDto
    {
        public AwsChatMessageDto message;
    }

    [Serializable]
    public class AwsChatReportRequestDto
    {
        public string messageId;
        public string reason;
    }

    [Serializable]
    public class AwsChatReportResponseDto
    {
        public bool reported;
        public string reportId;
    }

    [Serializable]
    public class AwsChatBlockRequestDto
    {
        public string targetUserId;
    }

    [Serializable]
    public class AwsChatBlockResponseDto
    {
        public bool blocked;
        public string targetUserId;
    }

    [Serializable]
    public class AwsGuestAuthRequestDto
    {
        public string deviceId;
        public string displayName;
        public string countryCode;
    }

    [Serializable]
    public class AwsAuthRequestDto
    {
        public string idToken;
        public string displayName;
    }

    [Serializable]
    public class AwsAuthResponseDto
    {
        public string accessToken;
        public string refreshToken;
        public string userId;
        public string provider;
        public string displayName;
    }

    [Serializable]
    public class AwsBalancesDto
    {
        public int coins;
        public int hints;
        public int freezes;
    }

    [Serializable]
    public class AwsDailyStatusDto
    {
        public int currentStreakDay;
        public bool canClaimToday;
        public string lastClaimedUtcDate;
    }

    [Serializable]
    public class AwsSagaNodeDto
    {
        public int levelNumber;
        public int stars;
        public int bestTimeMs;
        public int mistakes;
    }

    [Serializable]
    public class AwsProfileMeDto
    {
        public string userId;
        public string displayName;
        public string countryCode;
        public int playerLevel;
        public int playerXp;
        public int eloRating;
        public int brainSpeedIndex;
        public int winStreak;
        public int totalWins;
        public string equippedCharId;
        public bool welcomeChestClaimed;
        public AwsBalancesDto balances;
        public string[] unlockedCharacters;
        public AwsDailyStatusDto dailyStatus;
        public AwsSagaNodeDto[] sagaNodes;
    }

    [Serializable]
    public class AwsChestClaimRequestDto
    {
        public string chestType;
        public int winNumber;
    }

    [Serializable]
    public class AwsChestClaimResponseDto
    {
        public bool ok;
        public string rarity;
        public int coinsAwarded;
        public int xpAwarded;
        public int coinsBalance;
        public int playerLevel;
        public int playerXp;
    }

    [Serializable]
    public class AwsHintConsumeKeyOnlyDto
    {
        public string idempotencyKey;
    }

    [Serializable]
    public class AwsHintConsumeRequestDto
    {
        public string idempotencyKey;
        public string matchId;
    }

    [Serializable]
    public class AwsHintConsumeResponseDto
    {
        public bool ok;
        public bool applied;
        public int hintsRemaining;
        public string code;
        public string message;
    }

    [Serializable]
    public class AwsDailyClaimRequestDto
    {
        public bool doubledViaRewardedAd;
    }

    [Serializable]
    public class AwsDailyClaimResponseDto
    {
        public bool ok;
        public int dayClaimed;
        public int coinsAwarded;
        public int hintsAwarded;
        public int freezesAwarded;
        public int coinsBalance;
        public int hintsBalance;
        public string message;
    }

    [Serializable]
    public class AwsCharacterActionDto
    {
        public string characterId;
    }

    [Serializable]
    public class AwsCharacterUnlockResponseDto
    {
        public bool unlocked;
        public string characterId;
        public int coinsRemaining;
        public string message;
    }

    [Serializable]
    public class AwsSagaSyncRequestDto
    {
        public List<PendingSagaRunDto> runs;
    }

    [Serializable]
    public class AwsSagaSyncResponseDto
    {
        public int syncedCount;
        public int xpAwarded;
        public int coinsAwarded;
        public int playerLevel;
        public int coinsBalance;
    }

    [Serializable]
    public class AwsLeaderboardItemDto
    {
        public int rank;
        public string userId;
        public string displayName;
        public string countryCode;
        public int playerLevel;
        public int eloRating;
        public int brainSpeedIndex;
        public string equippedCharId;
    }

    [Serializable]
    public class AwsLeaderboardResponseDto
    {
        public string tab;
        public int total;
        public AwsLeaderboardItemDto[] items;
    }

    [Serializable]
    public class AwsErrorDto
    {
        public int statusCode;
        public string code;
        public string message;
    }

    /// <summary>
    /// Production AWS API & LiveOps Bridge for InkClash (`services/nonogram-aws-api/`).
    /// Handles automatic LAN/WebGL endpoint resolution, silent Guest JWT sessions, Google/Apple OAuth merge,
    /// UTC Daily Claims, Level-Gated Character Unlocks/Equips, Offline Saga Sync, Global Leaderboards,
    /// and Live WebSocket URL generation.
    /// </summary>
    public class AwsLiveClient : MonoBehaviour
    {
        [Header("AWS Production / Local Endpoint")]
        [SerializeField] private string apiBaseUrl = InkClashBuildConfig.ProductionApiHost;
        [SerializeField] private InkClashBuildConfig buildConfig;
        public bool IsOnlineConnected { get; private set; }
        public string AuthProvider { get; private set; } = "guest";
        public string PlayerDisplayName { get; private set; } = "Master Player";
        public string UserId { get; private set; } = string.Empty;
        public string AccessToken { get; private set; } = string.Empty;
        public string RefreshToken { get; private set; } = string.Empty;
        public string ApiBaseUrl => apiBaseUrl;

        private void Awake()
        {
            ResolveConfiguredEndpoint();
        }

        private void ResolveConfiguredEndpoint()
        {
            var cfg = buildConfig != null ? buildConfig : InkClashBuildConfig.LoadFromResourcesOrDefault();
            bool isReleaseBuild = !Application.isEditor && !Debug.isDebugBuild;
#if UNITY_WEBGL && !UNITY_EDITOR
            SetEndpoint(cfg.ResolveEffectiveApiUrl(isReleaseBuild, isWebGl: true, pageUrl: Application.absoluteURL));
#else
            SetEndpoint(cfg.ResolveEffectiveApiUrl(isReleaseBuild, isWebGl: false, pageUrl: string.Empty));
#endif
        }

        /// <summary>
        /// Resolves the WebGL API base URL deterministically from the browser page URL.
        /// Supports `?api=...` override and uses same-origin on port 4175 so LAN devices (iPhone Safari)
        /// reverse-proxy `/v1/*` and `/v1/ws/*` through port 4175 without opening port 4200 on the firewall.
        /// </summary>
        public static string ResolveEndpointFromPageUrl(string pageUrl, string fallbackEndpoint)
        {
            return InkClashBuildConfig.ResolveWebGlEndpoint(pageUrl, fallbackEndpoint, allowPort4175SameOrigin: true);
        }

        public void SetEndpoint(string url)
        {
            if (!string.IsNullOrEmpty(url)) apiBaseUrl = url.TrimEnd('/');
        }

        public void SetPlayerDisplayName(string displayName)
        {
            if (!string.IsNullOrEmpty(displayName)) PlayerDisplayName = displayName;
        }

        public void RestoreSession(string provider, string displayName, string accessToken, string refreshToken)
        {
            if (!string.IsNullOrEmpty(provider)) AuthProvider = provider;
            if (!string.IsNullOrEmpty(displayName)) PlayerDisplayName = displayName;
            if (!string.IsNullOrEmpty(accessToken)) AccessToken = accessToken;
            if (!string.IsNullOrEmpty(refreshToken)) RefreshToken = refreshToken;
        }

        public string GetDuelWebSocketUrl()
        {
            if (string.IsNullOrEmpty(AccessToken)) return string.Empty;
            string wsBase = apiBaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + apiBaseUrl.Substring("https://".Length)
                : apiBaseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    ? "ws://" + apiBaseUrl.Substring("http://".Length)
                    : apiBaseUrl;
            return $"{wsBase.TrimEnd('/')}/v1/ws/duel?token={Uri.EscapeDataString(AccessToken)}";
        }

        public static string GenerateRoomCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var sb = new StringBuilder("INK-");
            for (int i = 0; i < 4; i++) sb.Append(alphabet[UnityEngine.Random.Range(0, alphabet.Length)]);
            return sb.ToString();
        }

        public void RequestLiveOpsBootstrap(Action<AwsLiveBootstrapResponse> onDone)
        {
            StartCoroutine(GetBootstrapCoroutine(onDone));
        }

        public void EnsureGuestSession(string deviceId, string displayName, string countryCode, Action<bool, AwsAuthResponseDto> onDone)
        {
            StartCoroutine(PostGuestAuthCoroutine(deviceId, displayName, countryCode, onDone));
        }

        public void SignInWithGoogleMockOrToken(string googleIdToken, string displayName, Action<bool, string> onDone)
        {
            StartCoroutine(PostAuthCoroutine("google", googleIdToken, displayName, onDone));
        }

        public void SignInWithAppleMockOrToken(string appleIdToken, string displayName, Action<bool, string> onDone)
        {
            StartCoroutine(PostAuthCoroutine("apple", appleIdToken, displayName, onDone));
        }

        public void SignInWithFacebookToken(string facebookIdToken, string displayName, Action<bool, string> onDone)
        {
            StartCoroutine(PostAuthCoroutine("facebook", facebookIdToken, displayName, onDone));
        }

        public void SignInWithSnapchatToken(string snapchatToken, string displayName, Action<bool, string> onDone)
        {
            StartCoroutine(PostAuthCoroutine("snapchat", snapchatToken, displayName, onDone));
        }

        public void FetchChatMessages(string channel, int limit, Action<bool, AwsChatListResponseDto> onDone)
        {
            string q = $"/v1/chat/messages?channel={Uri.EscapeDataString(string.IsNullOrEmpty(channel) ? "global" : channel)}&limit={Mathf.Clamp(limit, 1, 50)}";
            if (!string.IsNullOrEmpty(AccessToken))
                StartCoroutine(GetAuthedCoroutine(q, onDone));
            else
                StartCoroutine(GetPublicCoroutine(q, onDone));
        }

        public void PostChatMessage(string channel, string kind, string text, bool isUnder13SafeChat, Action<bool, AwsChatPostResponseDto, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsChatPostTextDto
            {
                channel = string.IsNullOrEmpty(channel) ? "global" : channel,
                kind = string.IsNullOrEmpty(kind) ? "text" : kind,
                text = text ?? "",
                isUnder13SafeChat = isUnder13SafeChat
            });
            StartCoroutine(PostAuthedCoroutine<AwsChatPostResponseDto>("/v1/chat/messages", body, onDone));
        }

        public void PostChatRoomInvite(string channel, string roomCode, bool isUnder13SafeChat, Action<bool, AwsChatPostResponseDto, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsChatPostRoomInviteDto
            {
                channel = string.IsNullOrEmpty(channel) ? "global" : channel,
                kind = "room_invite",
                roomCode = roomCode ?? "",
                isUnder13SafeChat = isUnder13SafeChat
            });
            StartCoroutine(PostAuthedCoroutine<AwsChatPostResponseDto>("/v1/chat/messages", body, onDone));
        }

        public void ReportChatMessage(string messageId, string reason, Action<bool, AwsChatReportResponseDto, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsChatReportRequestDto { messageId = messageId, reason = reason });
            StartCoroutine(PostAuthedCoroutine<AwsChatReportResponseDto>("/v1/chat/report", body, onDone));
        }

        public void BlockChatUser(string targetUserId, Action<bool, AwsChatBlockResponseDto, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsChatBlockRequestDto { targetUserId = targetUserId });
            StartCoroutine(PostAuthedCoroutine<AwsChatBlockResponseDto>("/v1/chat/block", body, onDone));
        }

        public void FetchProfile(Action<bool, AwsProfileMeDto> onDone)
        {
            StartCoroutine(GetAuthedCoroutine("/v1/profile/me", onDone));
        }

        public void ClaimDailyReward(bool doubled, Action<bool, AwsDailyClaimResponseDto, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsDailyClaimRequestDto { doubledViaRewardedAd = doubled });
            StartCoroutine(PostAuthedCoroutine<AwsDailyClaimResponseDto>("/v1/daily/claim", body, onDone));
        }

        public void ClaimWinChest(string chestType, int winNumber, Action<bool, AwsChestClaimResponseDto, string> onDone)
        {
            string body = chestType == "win"
                ? JsonUtility.ToJson(new AwsChestClaimRequestDto { chestType = "win", winNumber = Math.Max(1, winNumber) })
                : "{\"chestType\":\"welcome\"}";
            StartCoroutine(PostAuthedCoroutine<AwsChestClaimResponseDto>("/v1/chests/claim", body, onDone));
        }

        public void ConsumeHint(string idempotencyKey, string matchId, Action<bool, AwsHintConsumeResponseDto, string> onDone)
        {
            string key = string.IsNullOrWhiteSpace(idempotencyKey) ? $"hint-{Guid.NewGuid():N}" : idempotencyKey.Trim();
            string body = string.IsNullOrWhiteSpace(matchId)
                ? JsonUtility.ToJson(new AwsHintConsumeKeyOnlyDto { idempotencyKey = key })
                : JsonUtility.ToJson(new AwsHintConsumeRequestDto { idempotencyKey = key, matchId = matchId.Trim() });
            StartCoroutine(PostAuthedCoroutine<AwsHintConsumeResponseDto>("/v1/hints/consume", body, onDone));
        }

        public void UnlockCharacter(string characterId, Action<bool, AwsCharacterUnlockResponseDto, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsCharacterActionDto { characterId = characterId });
            StartCoroutine(PostAuthedCoroutine<AwsCharacterUnlockResponseDto>("/v1/characters/unlock", body, onDone));
        }

        public void EquipCharacter(string characterId, Action<bool, string> onDone)
        {
            string body = JsonUtility.ToJson(new AwsCharacterActionDto { characterId = characterId });
            StartCoroutine(PostAuthedCoroutine<AwsCharacterUnlockResponseDto>("/v1/characters/equip", body, (ok, _, msg) => onDone?.Invoke(ok, msg)));
        }

        public void SyncSagaRuns(List<PendingSagaRunDto> runs, Action<bool, AwsSagaSyncResponseDto, string> onDone)
        {
            if (runs == null || runs.Count == 0) { onDone?.Invoke(false, null, "No runs to sync."); return; }
            string body = JsonUtility.ToJson(new AwsSagaSyncRequestDto { runs = runs });
            StartCoroutine(PostAuthedCoroutine<AwsSagaSyncResponseDto>("/v1/saga/sync", body, onDone));
        }

        public void FetchLeaderboard(string tab, string country, int limit, Action<bool, AwsLeaderboardResponseDto> onDone)
        {
            string q = $"/v1/leaderboards?tab={Uri.EscapeDataString(tab)}&limit={Mathf.Clamp(limit, 1, 50)}";
            if (tab == "country" && !string.IsNullOrEmpty(country)) q += $"&country={Uri.EscapeDataString(country)}";
            StartCoroutine(GetPublicCoroutine(q, onDone));
        }

        /// <summary>
        /// Google Play in-app account deletion: permanently erases the server-side account (DELETE /v1/auth/account),
        /// revokes refresh tokens, and clears the local session on success.
        /// </summary>
        public void DeleteAccount(Action<bool, string> onDone)
        {
            StartCoroutine(DeleteAccountCoroutine(onDone));
        }

        public void ClearLocalSession()
        {
            AccessToken = string.Empty;
            RefreshToken = string.Empty;
            UserId = string.Empty;
            AuthProvider = "guest";
            PlayerDisplayName = "Master Player";
        }

        private IEnumerator DeleteAccountCoroutine(Action<bool, string> onDone)
        {
            if (string.IsNullOrEmpty(AccessToken))
            {
                // No cloud account exists for this device: only local data needs wiping.
                onDone?.Invoke(true, "Local data erased.");
                yield break;
            }
            using (var req = new UnityWebRequest($"{apiBaseUrl}/v1/auth/account", "DELETE"))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Authorization", $"Bearer {AccessToken}");
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success || req.responseCode == 404)
                {
                    ClearLocalSession();
                    onDone?.Invoke(true, "Your account and data were permanently deleted.");
                }
                else
                {
                    string err = ExtractServerError(req.downloadHandler?.text, "Could not reach the server. Check your connection and try again.");
                    onDone?.Invoke(false, err);
                }
            }
        }

        private IEnumerator PostGuestAuthCoroutine(string deviceId, string displayName, string countryCode, Action<bool, AwsAuthResponseDto> onDone)
        {
            string payload = JsonUtility.ToJson(new AwsGuestAuthRequestDto
            {
                deviceId = deviceId,
                displayName = string.IsNullOrEmpty(displayName) ? "Master Player" : displayName,
                countryCode = string.IsNullOrEmpty(countryCode) ? "IN" : countryCode
            });
            using (var req = BuildJsonPost($"{apiBaseUrl}/v1/auth/guest", payload, includeAuth: false))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    IsOnlineConnected = true;
                    var parsed = JsonUtility.FromJson<AwsAuthResponseDto>(req.downloadHandler.text);
                    if (parsed != null && !string.IsNullOrEmpty(parsed.accessToken))
                    {
                        AccessToken = parsed.accessToken;
                        RefreshToken = parsed.refreshToken ?? "";
                        UserId = parsed.userId ?? "";
                        AuthProvider = string.IsNullOrEmpty(parsed.provider) ? "guest" : parsed.provider;
                        PlayerDisplayName = !string.IsNullOrEmpty(parsed.displayName) ? parsed.displayName : PlayerDisplayName;
                        onDone?.Invoke(true, parsed);
                        yield break;
                    }
                }
                onDone?.Invoke(false, null);
            }
        }

        private IEnumerator PostAuthCoroutine(string provider, string idToken, string displayName, Action<bool, string> onDone)
        {
            string payload = JsonUtility.ToJson(new AwsAuthRequestDto
            {
                idToken = idToken ?? string.Empty,
                displayName = displayName ?? "Master Player"
            });
            using (var req = BuildJsonPost($"{apiBaseUrl}/v1/auth/{provider}", payload, includeAuth: true))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    IsOnlineConnected = true;
                    var parsed = JsonUtility.FromJson<AwsAuthResponseDto>(req.downloadHandler.text);
                    if (parsed != null && !string.IsNullOrEmpty(parsed.accessToken))
                    {
                        AccessToken = parsed.accessToken;
                        RefreshToken = parsed.refreshToken ?? "";
                        UserId = parsed.userId ?? "";
                    }
                    AuthProvider = provider;
                    PlayerDisplayName = !string.IsNullOrEmpty(parsed?.displayName) ? parsed.displayName : displayName;
                    onDone?.Invoke(true, $"Linked {provider.ToUpper()} account live on AWS!");
                }
                else if (req.responseCode >= 400 && req.responseCode < 500)
                {
                    // NEVER silently fake auth success on HTTP 401/403 verification rejection!
                    string serverMsg = ExtractServerError(req.downloadHandler?.text, $"Server rejected {provider.ToUpper()} sign-in ({req.responseCode}).");
                    onDone?.Invoke(false, serverMsg);
                }
                else
                {
                    IsOnlineConnected = false;
                    onDone?.Invoke(false, "Offline — reconnect to AWS Cloud to verify and link your account.");
                }
            }
        }

        private IEnumerator GetBootstrapCoroutine(Action<AwsLiveBootstrapResponse> onDone)
        {
            using (var req = UnityWebRequest.Get($"{apiBaseUrl}/v1/liveops/bootstrap"))
            {
                req.timeout = 4;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    IsOnlineConnected = true;
                    var parsed = JsonUtility.FromJson<AwsLiveBootstrapResponse>(req.downloadHandler.text);
                    onDone?.Invoke(parsed);
                }
                else
                {
                    IsOnlineConnected = false;
                    onDone?.Invoke(new AwsLiveBootstrapResponse
                    {
                        brandName = "InkClash",
                        minBinaryVersion = "2.0.0",
                        liveopsSeason = "Season 1: Kyoto Dawn",
                        globalPlayersOnline = 14820
                    });
                }
            }
        }

        private IEnumerator GetPublicCoroutine<T>(string path, Action<bool, T> onDone) where T : class
        {
            using (var req = UnityWebRequest.Get($"{apiBaseUrl}{path}"))
            {
                req.timeout = 4;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    IsOnlineConnected = true;
                    onDone?.Invoke(true, JsonUtility.FromJson<T>(req.downloadHandler.text));
                }
                else
                {
                    onDone?.Invoke(false, null);
                }
            }
        }

        private IEnumerator GetAuthedCoroutine<T>(string path, Action<bool, T> onDone) where T : class
        {
            if (string.IsNullOrEmpty(AccessToken)) { onDone?.Invoke(false, null); yield break; }
            using (var req = UnityWebRequest.Get($"{apiBaseUrl}{path}"))
            {
                req.SetRequestHeader("Authorization", $"Bearer {AccessToken}");
                req.timeout = 4;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    IsOnlineConnected = true;
                    onDone?.Invoke(true, JsonUtility.FromJson<T>(req.downloadHandler.text));
                }
                else
                {
                    onDone?.Invoke(false, null);
                }
            }
        }

        private IEnumerator PostAuthedCoroutine<T>(string path, string jsonBody, Action<bool, T, string> onDone) where T : class
        {
            if (string.IsNullOrEmpty(AccessToken)) { onDone?.Invoke(false, null, "Not signed in to AWS session."); yield break; }
            using (var req = BuildJsonPost($"{apiBaseUrl}{path}", jsonBody, includeAuth: true))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    IsOnlineConnected = true;
                    var parsed = JsonUtility.FromJson<T>(req.downloadHandler.text);
                    onDone?.Invoke(true, parsed, "Synced with AWS Cloud.");
                }
                else
                {
                    string err = ExtractServerError(req.downloadHandler?.text, $"AWS request failed ({req.responseCode}).");
                    onDone?.Invoke(false, null, err);
                }
            }
        }

        private UnityWebRequest BuildJsonPost(string url, string jsonBody, bool includeAuth)
        {
            var req = new UnityWebRequest(url, "POST");
            byte[] body = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (includeAuth && !string.IsNullOrEmpty(AccessToken))
            {
                req.SetRequestHeader("Authorization", $"Bearer {AccessToken}");
            }
            req.timeout = 5;
            return req;
        }

        private static string ExtractServerError(string rawJson, string fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(rawJson))
                {
                    var dto = JsonUtility.FromJson<AwsErrorDto>(rawJson);
                    if (dto != null && !string.IsNullOrEmpty(dto.message)) return dto.message;
                }
            }
            catch { }
            return fallback;
        }
    }
}
