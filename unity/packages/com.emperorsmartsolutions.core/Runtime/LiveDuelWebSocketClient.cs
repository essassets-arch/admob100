using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Emperor.Core
{
    [Serializable]
    public class WsEnvelopePeek
    {
        public string type;
    }

    [Serializable]
    public class WsMovePayload
    {
        public string type = "MOVE";
        public int trayIndex;
        public int pieceSlot;
        public int row;
        public int col;
        public int rotations;
    }

    [Serializable]
    public class WsEmotePayload
    {
        public string type = "EMOTE";
        public string emote;
    }

    /// <summary>
    /// Zero-dependency IL2CPP-safe C# WebSocket Client connecting Unity 6 directly to Cloudflare MatchRoomDO.
    /// - Serialized single-consumer SendLoopAsync preventing ClientWebSocket concurrent SendAsync crashes.
    /// - Bounded connect (10s) and close (1.5s + Abort) timeouts so half-open mobile drops never hang.
    /// - Marshals every received server JSON frame cleanly onto Unity's Main Thread via ConcurrentQueue.
    /// </summary>
    public class LiveDuelWebSocketClient : MonoBehaviour
    {
        private const int ConnectTimeoutMs = 10000;
        private const int CloseTimeoutMs = 1500;

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<string> _incoming = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _outgoing = new ConcurrentQueue<string>();
        private readonly SemaphoreSlim _sendSignal = new SemaphoreSlim(0, int.MaxValue);
        private int _sessionGen = 0;

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;

        public event Action OnConnected;
        public event Action<string, string> OnMessageReceived; // (messageType, rawJson)
        public event Action<string> OnDisconnected;

        public async void ConnectAsync(string wsUrl)
        {
            if (string.IsNullOrEmpty(wsUrl)) return;
            int myGen = Interlocked.Increment(ref _sessionGen);
            await DisconnectInternalAsync();
            if (myGen != Volatile.Read(ref _sessionGen)) return;

            while (_outgoing.TryDequeue(out _)) { }
            while (_sendSignal.Wait(0)) { }

            var cts = new CancellationTokenSource();
            var ws = new ClientWebSocket();
            _cts = cts;
            _ws = ws;

            try
            {
                using (var connectTimeoutCts = new CancellationTokenSource(ConnectTimeoutMs))
                using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, connectTimeoutCts.Token))
                {
                    await ws.ConnectAsync(new Uri(wsUrl), linked.Token);
                }
                if (myGen != Volatile.Read(ref _sessionGen) || cts.IsCancellationRequested)
                {
                    try { ws.Dispose(); } catch { }
                    return;
                }
                _incoming.Enqueue("__CONNECTED__");
                _ = Task.Run(() => ReceiveLoopAsync(ws, myGen, cts.Token));
                _ = Task.Run(() => SendLoopAsync(ws, myGen, cts.Token));
            }
            catch (Exception ex)
            {
                if (myGen == Volatile.Read(ref _sessionGen) && !cts.IsCancellationRequested)
                {
                    _incoming.Enqueue($"__DISCONNECTED__:Connect error: {ex.Message}");
                }
            }
        }

        public void SendMove(int trayIndex, int pieceSlot, int row, int col, int rotations = 0)
        {
            var payload = new WsMovePayload
            {
                trayIndex = trayIndex,
                pieceSlot = pieceSlot,
                row = row,
                col = col,
                rotations = rotations
            };
            SendRawJson(JsonUtility.ToJson(payload));
        }

        public void SendEmote(string emoteId)
        {
            SendRawJson(JsonUtility.ToJson(new WsEmotePayload { emote = emoteId }));
        }

        public void SendRequestRematch() => SendRawJson("{\"type\":\"REQUEST_REMATCH\"}");
        public void SendForfeit() => SendRawJson("{\"type\":\"FORFEIT\"}");

        public void SendRawJson(string json)
        {
            if (string.IsNullOrEmpty(json) || !IsConnected || _cts == null) return;
            _outgoing.Enqueue(json);
            if (_sendSignal.CurrentCount < 8)
            {
                try { _sendSignal.Release(); } catch { }
            }
        }

        private async Task SendLoopAsync(ClientWebSocket socket, int myGen, CancellationToken token)
        {
            try
            {
                while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    await _sendSignal.WaitAsync(token);
                    while (socket.State == WebSocketState.Open && !token.IsCancellationRequested && _outgoing.TryDequeue(out string payload))
                    {
                        byte[] bytes = Encoding.UTF8.GetBytes(payload);
                        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (myGen == Volatile.Read(ref _sessionGen) && !token.IsCancellationRequested)
                {
                    Debug.LogWarning($"[LiveDuelWS] Send warning: {ex.Message}");
                    _incoming.Enqueue("__DISCONNECTED__:" + ex.Message);
                }
            }
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, int myGen, CancellationToken token)
        {
            var buffer = new byte[16 * 1024];
            var sb = new StringBuilder();
            try
            {
                while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    sb.Clear();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            if (myGen == Volatile.Read(ref _sessionGen))
                            {
                                _incoming.Enqueue("__DISCONNECTED__:Closed by server");
                            }
                            return;
                        }
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    }
                    while (!result.EndOfMessage);

                    _incoming.Enqueue(sb.ToString());
                }
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
            }
            catch (Exception ex)
            {
                if (myGen == Volatile.Read(ref _sessionGen) && !token.IsCancellationRequested)
                {
                    _incoming.Enqueue("__DISCONNECTED__:" + ex.Message);
                }
            }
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

                string msgType = "UNKNOWN";
                try
                {
                    var env = JsonUtility.FromJson<WsEnvelopePeek>(raw);
                    if (env != null && !string.IsNullOrEmpty(env.type)) msgType = env.type;
                }
                catch
                {
                    // keep UNKNOWN
                }
                OnMessageReceived?.Invoke(msgType, raw);
            }
        }

        public async void Disconnect()
        {
            Interlocked.Increment(ref _sessionGen);
            await DisconnectInternalAsync();
        }

        private async Task DisconnectInternalAsync()
        {
            while (_outgoing.TryDequeue(out _)) { }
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

        private void OnDestroy()
        {
            Interlocked.Increment(ref _sessionGen);
            _cts?.Cancel();
            try { _ws?.Abort(); } catch { }
            try { _ws?.Dispose(); } catch { }
            _ws = null;
        }
    }
}
