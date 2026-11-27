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

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class DuelWsEnvelopePeek
    {
        public string type;
    }

    /// <summary>
    /// Cross-Platform Authoritative Live PvP WebSocket Transport for InkClash (Unity 6.3 LTS).
    /// Uses native browser WebSocket via `InkClashWebBridge.jslib` on WebGL/iPhone Safari
    /// and zero-dependency `ClientWebSocket` on Android IL2CPP / iOS / Editor.
    /// </summary>
    public class InkClashDuelSocket : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void InkClashWsConnect(string goName, string url);
        [DllImport("__Internal")] private static extern void InkClashWsSend(string json);
        [DllImport("__Internal")] private static extern void InkClashWsClose();
        private bool _jsConnected;
#else
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
#endif

        private readonly ConcurrentQueue<string> _incoming = new ConcurrentQueue<string>();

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

        public void Connect(string wsUrl)
        {
            if (string.IsNullOrEmpty(wsUrl)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
            InkClashWsConnect(gameObject.name, wsUrl);
#else
            ConnectNativeAsync(wsUrl);
#endif
        }

        public void SendJson(string json)
        {
            if (string.IsNullOrEmpty(json) || !IsConnected) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            InkClashWsSend(json);
#else
            SendNativeAsync(json);
#endif
        }

        public void Disconnect()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
            InkClashWsClose();
#else
            DisconnectNativeAsync();
#endif
        }

        // Called from InkClashWebBridge.jslib via SendMessage on WebGL
        public void OnJsWsOpen(string _)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = true;
#endif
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
            OnDisconnected?.Invoke(error);
        }

        public void OnJsWsClose(string reason)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _jsConnected = false;
#endif
            OnDisconnected?.Invoke(reason);
        }

        private void Update()
        {
            while (_incoming.TryDequeue(out string raw))
            {
                if (raw == "__CONNECTED__")
                {
                    OnConnected?.Invoke();
                    continue;
                }
                if (raw.StartsWith("__DISCONNECTED__:", StringComparison.Ordinal))
                {
                    OnDisconnected?.Invoke(raw.Substring("__DISCONNECTED__:".Length));
                    continue;
                }
                DispatchRawMessage(raw);
            }
        }

        private void DispatchRawMessage(string rawJson)
        {
            string msgType = "UNKNOWN";
            try
            {
                var peek = JsonUtility.FromJson<DuelWsEnvelopePeek>(rawJson);
                if (peek != null && !string.IsNullOrEmpty(peek.type)) msgType = peek.type;
            }
            catch
            {
                // Keep UNKNOWN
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
                Debug.LogWarning($"[InkClashWS] Send warning: {ex.Message}");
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
                            _incoming.Enqueue("__DISCONNECTED__:Closed by server");
                            return;
                        }
                        sb.Append(Encoding.UTF8.GetString(buf, 0, res.Count));
                    } while (!res.EndOfMessage);
                    _incoming.Enqueue(sb.ToString());
                }
            }
            catch (OperationCanceledException)
            {
                // Clean disconnect
            }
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
            catch
            {
                // Ignore close race
            }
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
