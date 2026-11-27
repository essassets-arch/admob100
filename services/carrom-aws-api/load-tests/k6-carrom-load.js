import http from "k6/http";
import { check, sleep } from "k6";

export const options = {
  stages: [
    { duration: "30s", target: 25 },
    { duration: "1m", target: 100 },
    { duration: "30s", target: 0 },
  ],
  thresholds: {
    http_req_failed: ["rate<0.01"],
    http_req_duration: ["p(95)<250"],
  },
};

const BASE_URL = __ENV.CARROM_API_URL || "http://127.0.0.1:4201";

export default function () {
  const health = http.get(`${BASE_URL}/health`);
  check(health, { "health 200": (r) => r.status === 200 });

  const cfg = http.get(`${BASE_URL}/v1/liveops/config`);
  check(cfg, { "config 200": (r) => r.status === 200 });

  const guest = http.post(
    `${BASE_URL}/v1/auth/guest`,
    JSON.stringify({
      deviceKey: `k6-vu-${__VU}-${__ITER}`,
      displayName: `K6_Striker_${__VU}`,
      countryCode: "IN",
    }),
    { headers: { "Content-Type": "application/json" } }
  );
  check(guest, { "guest 200": (r) => r.status === 200 });

  const lb = http.get(`${BASE_URL}/v1/leaderboards/global?limit=25&offset=0`);
  check(lb, { "leaderboard 200": (r) => r.status === 200 });

  sleep(0.5);
}
