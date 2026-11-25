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
    /// Marshals every received server JSON frame cleanly onto Unity's Main Thread via ConcurrentQueue.
    /// </summary>
    public class LiveDuelWebSocketClient : MonoBehaviour
    {
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<string> _incoming = new ConcurrentQueue<string>();

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;

        public event Action OnConnected;
        public event Action<string, string> OnMessageReceived; // (messageType, rawJson)
        public event Action<string> OnDisconnected;

        public async void ConnectAsync(string wsUrl)
        {
            await DisconnectInternalAsync();
            _cts = new CancellationTokenSource();
            _ws = new ClientWebSocket();

            try
            {
                await _ws.ConnectAsync(new Uri(wsUrl), _cts.Token);
                OnConnected?.Invoke();
                _ = Task.Run(() => ReceiveLoopAsync(_ws, _cts.Token));
            }
            catch (Exception ex)
            {
                OnDisconnected?.Invoke($"Connect error: {ex.Message}");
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

        public async void SendRawJson(string json)
        {
            if (!IsConnected || _cts == null) return;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _cts.Token);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LiveDuelWS] Send warning: {ex.Message}");
            }
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken token)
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
                            _incoming.Enqueue("__DISCONNECTED__:Closed by server");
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
                _incoming.Enqueue("__DISCONNECTED__:" + ex.Message);
            }
        }

        private void Update()
        {
            while (_incoming.TryDequeue(out string raw))
            {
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
            await DisconnectInternalAsync();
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
                // ignore
            }
            finally
            {
                _ws?.Dispose();
                _ws = null;
                _cts?.Dispose();
                _cts = null;
            }
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _ws?.Dispose();
        }
    }
}
