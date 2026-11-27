import http from "k6/http";
import ws from "k6/ws";
import { check, sleep } from "k6";
import { Trend } from "k6/metrics";

/**
 * InkClash AWS Staging Load Test (k6) — Validates $1M UA Launch Concurrency Targets
 * Run: k6 run -e API_BASE_URL=https://api-staging.inkclash.app load-tests/k6-duel-load.js
 */
const wsAckLatency = new Trend("ws_move_ack_ms", true);

const isSmoke = __ENV.SMOKE_MODE === "1";

export const options = {
  scenarios: {
    leaderboard_reads: {
      executor: "ramping-vus",
      startVUs: isSmoke ? 5 : 20,
      stages: isSmoke
        ? [
            { duration: "10s", target: 15 },
            { duration: "15s", target: 20 },
            { duration: "5s", target: 0 },
          ]
        : [
            { duration: "30s", target: 200 },
            { duration: "60s", target: 500 },
            { duration: "20s", target: 0 },
          ],
      exec: "leaderboardReadScenario",
    },
    live_duel_ws: {
      executor: "ramping-vus",
      startVUs: isSmoke ? 2 : 10,
      stages: isSmoke
        ? [
            { duration: "10s", target: 10 },
            { duration: "15s", target: 15 },
            { duration: "5s", target: 0 },
          ]
        : [
            { duration: "30s", target: 150 },
            { duration: "60s", target: 300 },
            { duration: "20s", target: 0 },
          ],
      exec: "liveDuelWsScenario",
    },
  },
  thresholds: {
    http_req_failed: ["rate<0.01"],
    http_req_duration: ["p(95)<120"],
    ws_move_ack_ms: ["p(95)<60"],
  },
};

const BASE = __ENV.API_BASE_URL || "http://127.0.0.1:4200";
const WS_BASE = BASE.replace(/^http/, "ws");

export function leaderboardReadScenario() {
  const res = http.get(`${BASE}/v1/leaderboards?tab=elo&limit=25`);
  check(res, {
    "lb status 200": (r) => r.status === 200,
  });
  sleep(0.2);
}

export function liveDuelWsScenario() {
  const authRes = http.post(
    `${BASE}/v1/auth/guest`,
    JSON.stringify({ deviceId: `k6-vu-${__VU}-${__ITER}`, displayName: `LoadPlayer${__VU}`, countryCode: "IN" }),
    { headers: { "Content-Type": "application/json" } },
  );
  if (authRes.status !== 200) return;
  const { accessToken } = authRes.json();

  const url = `${WS_BASE}/v1/ws/duel?token=${encodeURIComponent(accessToken)}`;
  ws.connect(url, {}, (socket) => {
    let moveSentAt = 0;
    let activeRoomId = "";

    socket.on("message", (raw) => {
      const msg = JSON.parse(raw);
      if (msg.type === "WS_READY") {
        socket.send(JSON.stringify({ type: "REQUEST_GHOST_FALLBACK", boardSize: 5 }));
      } else if (msg.type === "MATCH_FOUND") {
        activeRoomId = msg.roomId;
        moveSentAt = Date.now();
        socket.send(JSON.stringify({ type: "CELL_MOVE", roomId: activeRoomId, row: 0, col: 0, isFill: true }));
      } else if (msg.type === "MOVE_ACK" && moveSentAt > 0) {
        wsAckLatency.add(Date.now() - moveSentAt);
        socket.close();
      }
    });

    socket.setTimeout(() => socket.close(), 5000);
  });
  sleep(0.5);
}
