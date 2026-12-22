using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace Emperor.CarromClash
{
    [Serializable]
    public class CarromWsEnvelopePeek
    {
        public string type;
        public long clientTsMs;
    }

    /// <summary>
    /// Priority WebSocket outbox: critical gameplay frames (SUBMIT_SHOT, JOIN_QUEUE, SYNC_ROOM_STATE, PING, etc.)
    /// are strictly FIFO-ordered and ALWAYS sent ahead of cosmetic AIM_PREVIEW updates, which are coalesced to
    /// strictly the single latest frame so rapid aiming never piles up or collides with SUBMIT_SHOT.
    /// </summary>
    public sealed class CarromWsOutbox
    {
        private readonly ConcurrentQueue<string> _critical = new ConcurrentQueue<string>();
        private readonly object _previewLock = new object();
        private string _latestPreview;

        public void Enqueue(string json, bool isCoalescedPreview = false)
        {
            if (string.IsNullOrEmpty(json)) return;
            if (isCoalescedPreview)
            {
                lock (_previewLock)
                {
                    _latestPreview = json;
                }
                return;
            }
            _critical.Enqueue(json);
        }

        public bool TryDequeue(out string json)
        {
            if (_critical.TryDequeue(out json)) return true;
            lock (_previewLock)
            {
                if (!string.IsNullOrEmpty(_latestPreview))
                {
                    json = _latestPreview;
                    _latestPreview = null;
                    return true;
                }
            }
            json = null;
            return false;
        }

        public void Clear()
        {
            while (_critical.TryDequeue(out _)) { }
            lock (_previewLock)
            {
                _latestPreview = null;
            }
        }
    }

    /// <summary>
    /// Cross-Platform Authoritative Live PvP WebSocket Transport for Carrom Clash (Unity 6.3 LTS).
    /// - Serialized single-consumer SendLoopAsync with priority critical outbox + coalesced AIM_PREVIEW slot
    ///   (prevents .NET/IL2CPP ClientWebSocket concurrent SendAsync drops on mobile networks).
    /// - 5s PING keepalive (with RTT tracking) + 11s dead-socket watchdog + exponential auto-reconnect (1s -> 2s -> 4s -> 8s -> 15s).
    /// - Native browser WebSocket via `CarromWebBridge.jslib` on WebGL/iPhone Safari,
    ///   and zero-dependency `ClientWebSocket` on Android IL2CPP / iOS / Editor.
    /// </summary>
    public class CarromDuelSocket : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromWsConnect(string goName, string url);
        [DllImport("__Internal")] private static extern void CarromWsSend(string json);
        [DllImport("__Internal")] private static extern void CarromWsClose();
        private bool _jsConnected;
#else
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly CarromWsOutbox _outbox = new CarromWsOutbox();
        private readonly SemaphoreSlim _sendSignal = new SemaphoreSlim(0, int.MaxValue);
        private int _activeSessionId = 0;
        private int _signaledDropSessionId = 0;
#endif

        private readonly ConcurrentQueue<string> _incoming = new ConcurrentQueue<string>();
        private static readonly float[] ReconnectBackoffSec = { 1f, 2f, 4f, 8f, 15f, 15f, 30f };
        private const int MaxAutoReconnectAttempts = 16;
        private const float PingIntervalSec = 5f;
        private const float KeepaliveTimeoutSec = 11f;
        private const int ConnectTimeoutMs = 10000;
        private const int CloseTimeoutMs = 1500;

        private Func<string> _urlProvider;
        private string _lastUrl = string.Empty;
        private bool _manualDisconnect = false;
        private bool _reconnectPending = false;
        private bool _connectingInProgress = false;
        private float _reconnectAtUnscaledTime = 0f;
        private int _reconnectAttempt = 0;
        private bool _sessionEstablished = false;
        private float _lastRxUnscaledTime = 0f;
        private float _lastPingSentUnscaledTime = 0f;
        private long _pendingPingClientTsMs = 0L;

        public bool AutoReconnectEnabled { get; set; } = true;
        public bool IsConnecting => _connectingInProgress;
        public bool IsReconnecting => _reconnectPending && !_manualDisconnect && AutoReconnectEnabled;
        public int LastRttMs { get; private set; }
        public int AvgRttMs { get; private set; }

        public bool IsConnected
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return _jsConnected;
#else
                return _ws != null && _ws.State == WebSocketState.Open;
#endif
            }
        }

        public event Action OnConnected;
        public event Action<string, string> OnMessage;
        public event Action<string> OnDisconnected;
        public event Action<int> OnReconnecting;
        public event Action<string> OnAuthExpired;

        public void SetUrlProvider(Func<string> urlProvider)
        {
            _urlProvider = urlProvider;
        }

        public void Connect(string wsUrl)
        {
            ConnectInternal(wsUrl, resetAttemptCounter: true);
        }

        private void ConnectInternal(string wsUrl, bool resetAttemptCounter)
        {
            if (string.IsNullOrEmpty(wsUrl)) return;
            _manualDisconnect = false;
            _reconnectPending = false;
            _sessionEstablished = false;
            if (resetAttemptCounter)
            {
                _reconnectAttempt = 0;
            }
            _lastUrl = wsUrl;
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
            CarromWsConnect(gameObject.name, wsUrl);
#else
            ConnectNativeAsync(wsUrl);
#endif
        }

        public bool SendJson(string json, bool isCoalescedPreview = false)
        {
            if (string.IsNullOrEmpty(json) || !IsConnected) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
            CarromWsSend(json);
            return true;
#else
            _outbox.Enqueue(json, isCoalescedPreview);
            if (_sendSignal.CurrentCount < 2)
            {
                try { _sendSignal.Release(); } catch { }
            }
            return true;
#endif
        }

        public void SendRejoinRoom(string roomId = null)
        {
            if (string.IsNullOrEmpty(roomId))
                SendJson("{\"type\":\"REJOIN_ROOM\"}");
            else
                SendJson($"{{\"type\":\"REJOIN_ROOM\",\"roomId\":\"{roomId}\"}}");
        }

        public void Disconnect()
        {
            _manualDisconnect = true;
            _reconnectPending = false;
            _sessionEstablished = false;
            _reconnectAttempt = 0;
            _pendingPingClientTsMs = 0L;
            LastRttMs = 0;
            AvgRttMs = 0;
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
            CarromWsClose();
#else
            _outbox.Clear();
            DisconnectNativeAsync();
#endif
        }

        public void OnJsWsOpen(string _)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = true;
#endif
            _sessionEstablished = true;
            _lastRxUnscaledTime = Time.unscaledTime;
            _lastPingSentUnscaledTime = Time.unscaledTime;
            _reconnectAttempt = 0;
            _reconnectPending = false;
            OnConnected?.Invoke();
        }

        public void OnJsWsMessage(string rawJson)
        {
            DispatchRawMessage(rawJson);
        }

        public void OnJsWsError(string error)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
#endif
            _sessionEstablished = false;
            HandleDrop(error, fatalClose: false);
        }

        public void OnJsWsClose(string reason)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
#endif
            _sessionEstablished = false;
            HandleDrop(reason, fatalClose: IsFatalCloseReason(reason));
        }

        private static bool IsAuthExpiredCloseReason(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return false;
            return reason.Contains("4001", StringComparison.Ordinal)
                || reason.Contains("expired", StringComparison.OrdinalIgnoreCase)
                || reason.Contains("Missing access token", StringComparison.OrdinalIgnoreCase)
                || reason.Contains("Invalid or expired token", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFatalCloseReason(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return false;
            return reason.Contains("4002", StringComparison.Ordinal)
                || reason.Contains("4003", StringComparison.Ordinal)
                || reason.Contains("erased", StringComparison.OrdinalIgnoreCase)
                || reason.Contains("banned", StringComparison.OrdinalIgnoreCase)
                || reason.Contains("suspended", StringComparison.OrdinalIgnoreCase);
        }

        public static void ClassifyCloseReason(string reason, out bool fatalClose, out bool authExpired)
        {
            fatalClose = IsFatalCloseReason(reason);
            authExpired = !fatalClose && IsAuthExpiredCloseReason(reason);
        }

        private void HandleDrop(string reason, bool fatalClose)
        {
            _sessionEstablished = false;
            _connectingInProgress = false;
            ClassifyCloseReason(reason, out bool computedFatal, out bool authExpired);
            bool effectiveFatal = fatalClose || computedFatal;
            OnDisconnected?.Invoke(reason);
            if (_manualDisconnect || !AutoReconnectEnabled || effectiveFatal) return;
            if (authExpired && OnAuthExpired != null)
            {
                _reconnectPending = false;
                OnAuthExpired.Invoke(reason);
                return;
            }
            if (_reconnectPending) return;
            if (_reconnectAttempt >= MaxAutoReconnectAttempts) return;

            int idx = Math.Min(_reconnectAttempt, ReconnectBackoffSec.Length - 1);
            float delay = ReconnectBackoffSec[idx];
            _reconnectAttempt++;
            _reconnectPending = true;
            _reconnectAtUnscaledTime = Time.unscaledTime + delay;
            OnReconnecting?.Invoke(_reconnectAttempt);
        }

        private void Update()
        {
            while (_incoming.TryDequeue(out string raw))
            {
                if (raw == "__CONNECTED__")
                {
                    _connectingInProgress = false;
                    _sessionEstablished = true;
                    _lastRxUnscaledTime = Time.unscaledTime;
                    _lastPingSentUnscaledTime = Time.unscaledTime;
                    _reconnectAttempt = 0;
                    _reconnectPending = false;
                    OnConnected?.Invoke();
                    continue;
                }
                if (raw.StartsWith("__DISCONNECTED_FATAL__:", StringComparison.Ordinal))
                {
                    HandleDrop(raw.Substring("__DISCONNECTED_FATAL__:".Length), fatalClose: true);
                    continue;
                }
                if (raw.StartsWith("__DISCONNECTED__:", StringComparison.Ordinal))
                {
                    string r = raw.Substring("__DISCONNECTED__:".Length);
                    HandleDrop(r, fatalClose: IsFatalCloseReason(r));
                    continue;
                }
                DispatchRawMessage(raw);
            }

            // Periodic keepalive PING & silent half-open mobile TCP drop watchdog
            if (_sessionEstablished && IsConnected && !_manualDisconnect)
            {
                float now = Time.unscaledTime;
                if (now - _lastRxUnscaledTime >= KeepaliveTimeoutSec)
                {
                    _sessionEstablished = false;
#if UNITY_WEBGL && !UNITY_EDITOR
                    _jsConnected = false;
                    CarromWsClose();
                    HandleDrop("Keepalive timeout", fatalClose: false);
#else
                    ForceKeepaliveDropAsync();
#endif
                }
                else if (now - _lastPingSentUnscaledTime >= PingIntervalSec)
                {
                    _lastPingSentUnscaledTime = now;
                    long clientTsMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    _pendingPingClientTsMs = clientTsMs;
                    SendJson($"{{\"type\":\"PING\",\"clientTsMs\":{clientTsMs}}}", isCoalescedPreview: false);
                }
            }

            if (_reconnectPending && !_manualDisconnect && !IsConnected && !_connectingInProgress && Time.unscaledTime >= _reconnectAtUnscaledTime)
            {
                string targetUrl = _urlProvider != null ? _urlProvider() : _lastUrl;
                if (!string.IsNullOrEmpty(targetUrl))
                {
                    _reconnectPending = false;
                    ConnectInternal(targetUrl, resetAttemptCounter: false);
                }
                else if (_reconnectAttempt < MaxAutoReconnectAttempts)
                {
                    _reconnectAtUnscaledTime = Time.unscaledTime + 2f;
                }
                else
                {
                    _reconnectPending = false;
                }
            }
        }

        private void DispatchRawMessage(string rawJson)
        {
            _lastRxUnscaledTime = Time.unscaledTime;
            string msgType = "UNKNOWN";
            try
            {
                var peek = JsonUtility.FromJson<CarromWsEnvelopePeek>(rawJson);
                if (peek != null && !string.IsNullOrEmpty(peek.type))
                {
                    msgType = peek.type;
                    if (msgType == "PONG")
                    {
                        long sentTs = peek.clientTsMs > 0 ? peek.clientTsMs : _pendingPingClientTsMs;
                        if (sentTs > 0)
                        {
                            long diff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - sentTs;
                            int rtt = (int)Math.Max(1L, Math.Min(15000L, diff));
                            LastRttMs = rtt;
                            AvgRttMs = AvgRttMs <= 0 ? rtt : Mathf.RoundToInt(AvgRttMs * 0.7f + rtt * 0.3f);
                            _pendingPingClientTsMs = 0L;
                        }
                    }
                }
            }
            catch
            {
                // fallback
            }
            OnMessage?.Invoke(msgType, rawJson);
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private void EnqueueDropOnce(int sessionId, string reason, bool fatal)
        {
            if (Interlocked.Exchange(ref _signaledDropSessionId, sessionId) == sessionId) return;
            string prefix = fatal ? "__DISCONNECTED_FATAL__:" : "__DISCONNECTED__:";
            _incoming.Enqueue(prefix + reason);
        }

        private async void ConnectNativeAsync(string wsUrl)
        {
            _connectingInProgress = true;
            int sessionId = Interlocked.Increment(ref _activeSessionId);
            await DisconnectInternalAsync();
            if (sessionId != Volatile.Read(ref _activeSessionId) || _manualDisconnect)
            {
                _connectingInProgress = false;
                return;
            }

            _outbox.Clear();
            while (_sendSignal.Wait(0)) { }

            var cts = new CancellationTokenSource();
            var ws = new ClientWebSocket();
            _cts = cts;
            _ws = ws;
            try
            {
                using (var connectTimeoutCts = new CancellationTokenSource(ConnectTimeoutMs))
                using (var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, connectTimeoutCts.Token))
                {
                    await ws.ConnectAsync(new Uri(wsUrl), linkedCts.Token);
                }
                if (sessionId != Volatile.Read(ref _activeSessionId) || cts.IsCancellationRequested)
                {
                    try { ws.Dispose(); } catch { }
                    return;
                }
                _incoming.Enqueue("__CONNECTED__");
                _ = Task.Run(() => ReceiveLoopAsync(ws, sessionId, cts.Token));
                _ = Task.Run(() => SendLoopAsync(ws, sessionId, cts.Token));
            }
            catch (Exception ex)
            {
                _connectingInProgress = false;
                if (sessionId == Volatile.Read(ref _activeSessionId) && !cts.IsCancellationRequested)
                {
                    EnqueueDropOnce(sessionId, ex.Message, fatal: false);
                }
            }
        }

        private async Task SendLoopAsync(ClientWebSocket socket, int sessionId, CancellationToken token)
        {
            try
            {
                while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    await _sendSignal.WaitAsync(token);
                    while (socket.State == WebSocketState.Open && !token.IsCancellationRequested && _outbox.TryDequeue(out string payload))
                    {
                        byte[] bytes = Encoding.UTF8.GetBytes(payload);
                        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    Debug.LogWarning($"[CarromWS] Send warning: {ex.Message}");
                    EnqueueDropOnce(sessionId, ex.Message, fatal: false);
                }
            }
        }

        private async void ForceKeepaliveDropAsync()
        {
            int sessionId = Volatile.Read(ref _activeSessionId);
            EnqueueDropOnce(sessionId, "Keepalive timeout", fatal: false);
            await DisconnectInternalAsync();
        }

        private async void DisconnectNativeAsync()
        {
            Interlocked.Increment(ref _activeSessionId);
            _connectingInProgress = false;
            await DisconnectInternalAsync();
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, int sessionId, CancellationToken token)
        {
            var buf = new byte[16 * 1024];
            var sb = new StringBuilder();
            try
            {
                while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    sb.Clear();
                    WebSocketReceiveResult res;
                    do
                    {
                        res = await socket.ReceiveAsync(new ArraySegment<byte>(buf), token);
                        if (res.MessageType == WebSocketMessageType.Close)
                        {
                            int code = (int)(res.CloseStatus ?? WebSocketCloseStatus.NormalClosure);
                            string closeReason = $"Closed ({code}) {res.CloseStatusDescription}";
                            ClassifyCloseReason(closeReason, out bool fatal, out _);
                            EnqueueDropOnce(sessionId, closeReason, fatal);
                            return;
                        }
                        sb.Append(Encoding.UTF8.GetString(buf, 0, res.Count));
                    } while (!res.EndOfMessage);
                    _incoming.Enqueue(sb.ToString());
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    EnqueueDropOnce(sessionId, ex.Message, fatal: false);
                }
            }
        }

        private async Task DisconnectInternalAsync()
        {
            _outbox.Clear();
            var oldCts = _cts;
            var oldWs = _ws;
            _cts = null;
            _ws = null;
            try
            {
                oldCts?.Cancel();
                if (oldWs != null && oldWs.State == WebSocketState.Open)
                {
                    using (var closeCts = new CancellationTokenSource(CloseTimeoutMs))
                    {
                        await oldWs.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closed", closeCts.Token);
                    }
                }
            }
            catch
            {
                try { oldWs?.Abort(); } catch { }
            }
            finally
            {
                try { oldWs?.Dispose(); } catch { }
                try { oldCts?.Dispose(); } catch { }
            }
        }
#endif

        private void OnDestroy()
        {
            Disconnect();
        }
    }
}
