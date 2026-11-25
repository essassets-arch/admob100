using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Emperor.Core
{
    [Serializable]
    public class GuestAuthRequest
    {
        public string installId;
        public string installSecret;
        public string displayName;
    }

    [Serializable]
    public class GuestAuthResponse
    {
        public string token;
        public bool isNewUser;
        public string installId;
        public string installSecret;
    }

    [Serializable]
    public class SoloSyncBatchRequest
    {
        public string eventId;
        public int coinsEarned;
        public int xpEarned;
        public int seasonXpEarned;
        public int highestSagaLevel;
        public int infiniteBestScore;
        public string[] completedDailyDates;
    }

    [Serializable]
    public class MatchQueueResponseDto
    {
        public string status;
        public string roomId;
        public string matchSeed;
        public bool isGhost;
        public int waitMs;
        public int fallbackAfterMs;
    }

    [Serializable]
    public class FriendRoomResponseDto
    {
        public string roomCode;
        public string roomId;
        public string matchSeed;
        public string status;
    }

    [Serializable]
    public class JoinFriendRoomRequest
    {
        public string roomCode;
    }

    /// <summary>
    /// Native Unity 6 HTTP Client for Cloudflare Workers + D1 (`services/game-server-cf`).
    /// Handles zero-friction Silent Guest Auth, Account Upgrade (Google/Apple),
    /// Offline-to-Online Solo Saga batch reconciliation, Matchmaking, and 6-Char Friend Rooms.
    /// </summary>
    public class CloudSyncClient : MonoBehaviour
    {
        private const string PrefInstallId = "emperor_cf_install_id";
        private const string PrefInstallSecret = "emperor_cf_install_secret";
        private const string PrefJwt = "emperor_cf_jwt";

        [Header("Cloudflare Edge API")]
        [SerializeField] private string apiBaseUrl = "http://127.0.0.1:8787";

        public string ApiBaseUrl => apiBaseUrl.TrimEnd('/');
        public string AuthToken { get; private set; }
        public bool IsAuthenticated => !string.IsNullOrEmpty(AuthToken);

        public void SetApiBaseUrl(string url)
        {
            if (!string.IsNullOrWhiteSpace(url)) apiBaseUrl = url.TrimEnd('/');
        }

        public string BuildRoomWebSocketUrl(string roomId)
        {
            string wsBase = ApiBaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + ApiBaseUrl.Substring("https://".Length)
                : ApiBaseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    ? "ws://" + ApiBaseUrl.Substring("http://".Length)
                    : ApiBaseUrl;
            return $"{wsBase}/v1/rooms/{roomId}/ws?token={UnityWebRequest.EscapeURL(AuthToken ?? "")}";
        }

        public void AuthenticateGuestSilent(string preferredName, Action<bool, string> onComplete)
        {
            StartCoroutine(AuthenticateGuestCoroutine(preferredName, onComplete));
        }

        public void SyncOfflineSoloBatch(SoloSyncBatchRequest payload, Action<bool, string> onComplete)
        {
            StartCoroutine(PostJsonCoroutine("/v1/sync/batch", JsonUtility.ToJson(payload), onComplete));
        }

        public void JoinMatchmakingQueue(Action<MatchQueueResponseDto, string> onComplete)
        {
            StartCoroutine(PostJsonCoroutine("/v1/matchmaking/join", "{}", (ok, body) =>
            {
                if (!ok) { onComplete?.Invoke(null, body); return; }
                onComplete?.Invoke(JsonUtility.FromJson<MatchQueueResponseDto>(body), null);
            }));
        }

        public void PollMatchmakingQueue(Action<MatchQueueResponseDto, string> onComplete)
        {
            StartCoroutine(GetJsonCoroutine("/v1/matchmaking/poll", (ok, body) =>
            {
                if (!ok) { onComplete?.Invoke(null, body); return; }
                onComplete?.Invoke(JsonUtility.FromJson<MatchQueueResponseDto>(body), null);
            }));
        }

        public void CreateFriendRoom(Action<FriendRoomResponseDto, string> onComplete)
        {
            StartCoroutine(PostJsonCoroutine("/v1/rooms/create", "{}", (ok, body) =>
            {
                if (!ok) { onComplete?.Invoke(null, body); return; }
                onComplete?.Invoke(JsonUtility.FromJson<FriendRoomResponseDto>(body), null);
            }));
        }

        public void JoinFriendRoom(string roomCode, Action<FriendRoomResponseDto, string> onComplete)
        {
            string json = JsonUtility.ToJson(new JoinFriendRoomRequest { roomCode = roomCode });
            StartCoroutine(PostJsonCoroutine("/v1/rooms/join", json, (ok, body) =>
            {
                if (!ok) { onComplete?.Invoke(null, body); return; }
                onComplete?.Invoke(JsonUtility.FromJson<FriendRoomResponseDto>(body), null);
            }));
        }

        private IEnumerator AuthenticateGuestCoroutine(string preferredName, Action<bool, string> onComplete)
        {
            var reqObj = new GuestAuthRequest
            {
                installId = PlayerPrefs.GetString(PrefInstallId, ""),
                installSecret = PlayerPrefs.GetString(PrefInstallSecret, ""),
                displayName = preferredName ?? ""
            };

            yield return PostJsonCoroutine("/v1/auth/guest", JsonUtility.ToJson(reqObj), (ok, body) =>
            {
                if (!ok)
                {
                    onComplete?.Invoke(false, body);
                    return;
                }
                var parsed = JsonUtility.FromJson<GuestAuthResponse>(body);
                if (parsed == null || string.IsNullOrEmpty(parsed.token))
                {
                    onComplete?.Invoke(false, "Malformed guest auth response");
                    return;
                }

                AuthToken = parsed.token;
                PlayerPrefs.SetString(PrefJwt, AuthToken);
                if (!string.IsNullOrEmpty(parsed.installId))
                    PlayerPrefs.SetString(PrefInstallId, parsed.installId);
                if (!string.IsNullOrEmpty(parsed.installSecret))
                    PlayerPrefs.SetString(PrefInstallSecret, parsed.installSecret);
                PlayerPrefs.Save();
                onComplete?.Invoke(true, body);
            }, attachAuth: false);
        }

        private IEnumerator GetJsonCoroutine(string path, Action<bool, string> onComplete)
        {
            using var req = UnityWebRequest.Get(ApiBaseUrl + path);
            req.timeout = 10;
            if (!string.IsNullOrEmpty(AuthToken))
                req.SetRequestHeader("Authorization", "Bearer " + AuthToken);

            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onComplete?.Invoke(true, req.downloadHandler.text);
            else
                onComplete?.Invoke(false, req.error + " " + req.downloadHandler?.text);
        }

        private IEnumerator PostJsonCoroutine(string path, string jsonBody, Action<bool, string> onComplete, bool attachAuth = true)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(jsonBody) ? "{}" : jsonBody);
            using var req = new UnityWebRequest(ApiBaseUrl + path, "POST");
            req.uploadHandler = new UploadHandlerRaw(bytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 10;
            req.SetRequestHeader("Content-Type", "application/json");
            if (attachAuth && !string.IsNullOrEmpty(AuthToken))
                req.SetRequestHeader("Authorization", "Bearer " + AuthToken);

            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onComplete?.Invoke(true, req.downloadHandler.text);
            else
                onComplete?.Invoke(false, req.error + " " + req.downloadHandler?.text);
        }
    }
}
