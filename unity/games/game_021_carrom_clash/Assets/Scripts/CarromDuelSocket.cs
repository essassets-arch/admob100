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
    }

    /// <summary>
    /// Cross-Platform Authoritative Live PvP WebSocket Transport for Carrom Clash (Unity 6.3 LTS).
    /// - Exponential auto-reconnect (1s -> 2s -> 4s -> 8s -> 15s) with fresh JWT URL provider & REJOIN_ROOM support.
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
#endif

        private readonly ConcurrentQueue<string> _incoming = new ConcurrentQueue<string>();
        private static readonly float[] ReconnectBackoffSec = { 1f, 2f, 4f, 8f, 15f, 15f };

        private Func<string> _urlProvider;
        private string _lastUrl = string.Empty;
        private bool _manualDisconnect = false;
        private bool _reconnectPending = false;
        private float _reconnectAtUnscaledTime = 0f;
        private int _reconnectAttempt = 0;

        public bool AutoReconnectEnabled { get; set; } = true;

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

        public void SetUrlProvider(Func<string> urlProvider)
        {
            _urlProvider = urlProvider;
        }

        public void Connect(string wsUrl)
        {
            if (string.IsNullOrEmpty(wsUrl)) return;
            _manualDisconnect = false;
            _reconnectPending = false;
            _lastUrl = wsUrl;
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
            CarromWsConnect(gameObject.name, wsUrl);
#else
            ConnectNativeAsync(wsUrl);
#endif
        }

        public void SendJson(string json)
        {
            if (string.IsNullOrEmpty(json) || !IsConnected) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            CarromWsSend(json);
#else
            SendNativeAsync(json);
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
            _reconnectAttempt = 0;
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
            CarromWsClose();
#else
            DisconnectNativeAsync();
#endif
        }

        public void OnJsWsOpen(string _)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = true;
#endif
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
            HandleDrop(error, fatalClose: false);
        }

        public void OnJsWsClose(string reason)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
#endif
            HandleDrop(reason, fatalClose: IsFatalCloseReason(reason));
        }

        private static bool IsFatalCloseReason(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return false;
            return reason.Contains("4001", StringComparison.Ordinal)
                || reason.Contains("4002", StringComparison.Ordinal)
                || reason.Contains("4003", StringComparison.Ordinal)
                || reason.Contains("erased", StringComparison.OrdinalIgnoreCase)
                || reason.Contains("banned", StringComparison.OrdinalIgnoreCase);
        }

        private void HandleDrop(string reason, bool fatalClose)
        {
            OnDisconnected?.Invoke(reason);
            if (_manualDisconnect || !AutoReconnectEnabled || fatalClose) return;
            if (_reconnectAttempt >= ReconnectBackoffSec.Length) return;

            float delay = ReconnectBackoffSec[_reconnectAttempt++];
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

            if (_reconnectPending && !_manualDisconnect && !IsConnected && Time.unscaledTime >= _reconnectAtUnscaledTime)
            {
                _reconnectPending = false;
                string targetUrl = _urlProvider != null ? _urlProvider() : _lastUrl;
                if (!string.IsNullOrEmpty(targetUrl))
                {
                    Connect(targetUrl);
                }
            }
        }

        private void DispatchRawMessage(string rawJson)
        {
            string msgType = "UNKNOWN";
            try
            {
                var peek = JsonUtility.FromJson<CarromWsEnvelopePeek>(rawJson);
                if (peek != null && !string.IsNullOrEmpty(peek.type)) msgType = peek.type;
            }
            catch
            {
                // fallback
            }
            OnMessage?.Invoke(msgType, rawJson);
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private async void ConnectNativeAsync(string wsUrl)
        {
            await DisconnectInternalAsync();
            _cts = new CancellationTokenSource();
            _ws = new ClientWebSocket();
            try
            {
                await _ws.ConnectAsync(new Uri(wsUrl), _cts.Token);
                _incoming.Enqueue("__CONNECTED__");
                _ = Task.Run(() => ReceiveLoopAsync(_ws, _cts.Token));
            }
            catch (Exception ex)
            {
                _incoming.Enqueue("__DISCONNECTED__:" + ex.Message);
            }
        }

        private async void SendNativeAsync(string json)
        {
            if (_ws == null || _ws.State != WebSocketState.Open || _cts == null) return;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _cts.Token);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CarromWS] Send warning: {ex.Message}");
            }
        }

        private async void DisconnectNativeAsync()
        {
            await DisconnectInternalAsync();
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken token)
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
                            bool fatal = code == 4001 || code == 4002 || code == 4003;
                            string prefix = fatal ? "__DISCONNECTED_FATAL__:" : "__DISCONNECTED__:";
                            _incoming.Enqueue($"{prefix}Closed ({code}) {res.CloseStatusDescription}");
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
                _incoming.Enqueue("__DISCONNECTED__:" + ex.Message);
            }
        }

        private async Task DisconnectInternalAsync()
        {
            try
            {
                _cts?.Cancel();
                if (_ws != null && _ws.State == WebSocketState.Open)
                {
                    await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closed", CancellationToken.None);
                }
            }
            catch { }
            finally
            {
                _ws?.Dispose();
                _ws = null;
                _cts?.Dispose();
                _cts = null;
            }
        }
#endif

        private void OnDestroy()
        {
            Disconnect();
        }
    }
}
