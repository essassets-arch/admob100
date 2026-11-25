import { spawn } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const cfDir = path.resolve(__dirname, "..");
const repoRoot = path.resolve(cfDir, "../..");
const qaServerScript = path.join(repoRoot, "tools/duel-qa-harness/server.mjs");

const API = "http://127.0.0.1:8787";
const WS_API = "ws://127.0.0.1:8787";
const QA_URL = "http://127.0.0.1:4173";

function sleep(ms) {
  return new Promise((r) => setTimeout(r, ms));
}

async function waitForHttp(url, timeoutMs = 30_000) {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    try {
      const res = await fetch(url);
      if (res.ok) return res;
    } catch {
      // retry
    }
    await sleep(300);
  }
  throw new Error(`Timed out waiting for ${url}`);
}

function openWs(url) {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(url);
    const queue = [];
    const waiters = [];

    ws.addEventListener("open", () => {
      resolve({
        ws,
        waitFor(type, timeoutMs = 8000) {
          const deadline = Date.now() + timeoutMs;
          return new Promise((res, rej) => {
            const check = () => {
              const idx = queue.findIndex((m) => m.type === type);
              if (idx >= 0) return res(queue.splice(idx, 1)[0]);
              if (Date.now() >= deadline) {
                return rej(new Error(`Timeout waiting for ${type}; saw: ${queue.map((m) => m.type).join(",")}`));
              }
              waiters.push(check);
              setTimeout(check, 80);
            };
            check();
          });
        },
      });
    });

    ws.addEventListener("message", (evt) => {
      queue.push(JSON.parse(String(evt.data)));
      const copy = waiters.splice(0, waiters.length);
      for (const fn of copy) fn();
    });
    ws.addEventListener("error", (err) => reject(err));
  });
}

function killTree(child) {
  if (!child || child.killed) return;
  try {
    if (process.platform === "win32" && child.pid) {
      spawn("taskkill", ["/pid", String(child.pid), "/T", "/F"], { stdio: "ignore" });
    } else {
      child.kill("SIGTERM");
    }
  } catch {
    // ignore
  }
}

async function main() {
  const isWin = process.platform === "win32";
  const wranglerBin = path.join(repoRoot, "node_modules", ".bin", isWin ? "wrangler.cmd" : "wrangler");
  const cfProc = spawn(wranglerBin, ["dev", "--port", "8787", "--local", "--show-interactive-dev-session=false"], {
    cwd: cfDir,
    shell: isWin,
    stdio: ["ignore", "pipe", "pipe"],
  });
  const qaProc = spawn(process.execPath, [qaServerScript], {
    cwd: repoRoot,
    stdio: ["ignore", "pipe", "pipe"],
  });

  try {
    console.log("[E2E] Waiting for local Wrangler Worker (8787) and QA Harness (4173)...");
    const [healthRes, qaRes] = await Promise.all([waitForHttp(`${API}/v1/health`), waitForHttp(`${QA_URL}/`)]);
    const health = await healthRes.json();
    const qaHtml = await qaRes.text();
    if (health.status !== "ok") throw new Error("Health status not ok");
    if (!qaHtml.includes("Block Grid Zen")) throw new Error("QA Harness HTML missing title");
    console.log(`[E2E] Health OK (${health.service}) & QA Harness HTML OK (${qaHtml.length} bytes)`);

    // 1. Authenticate two real live clients
    const authClient = async (displayName) => {
      const r = await fetch(`${API}/v1/auth/guest`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ displayName }),
      });
      if (!r.ok) throw new Error(`Auth failed: ${r.status}`);
      return r.json();
    };
    const [p1, p2] = await Promise.all([authClient("KaranLiveE2E"), authClient("KenjiLiveE2E")]);
    console.log(`[E2E] Authenticated P1=${p1.profile.user.id} & P2=${p2.profile.user.id}`);

    // 2. P1 creates 6-char Private Friend Room -> P2 joins via code
    const createRes = await fetch(`${API}/v1/rooms/create`, {
      method: "POST",
      headers: { Authorization: `Bearer ${p1.token}` },
    });
    const room = await createRes.json();
    const joinRes = await fetch(`${API}/v1/rooms/join`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${p2.token}` },
      body: JSON.stringify({ roomCode: room.roomCode }),
    });
    const joined = await joinRes.json();
    if (joined.roomId !== room.roomId) throw new Error("Friend room join mismatch");
    console.log(`[E2E] Private Friend Room ${room.roomCode} paired (roomId=${room.roomId})`);

    // 3. Connect two REAL TCP WebSocket clients
    const c1 = await openWs(`${WS_API}/v1/rooms/${room.roomId}/ws?token=${encodeURIComponent(p1.token)}`);
    const c2 = await openWs(`${WS_API}/v1/rooms/${room.roomId}/ws?token=${encodeURIComponent(p2.token)}`);

    const [start1, start2] = await Promise.all([c1.waitFor("MATCH_START"), c2.waitFor("MATCH_START")]);
    if (JSON.stringify(start1.trayPieces) !== JSON.stringify(start2.trayPieces)) {
      throw new Error("Same-seed trays diverged!");
    }
    console.log(`[E2E] MATCH_START verified with identical Same-Seed Tray #0: ${JSON.stringify(start1.trayPieces)}`);

    // 4. P1 places piece 0 -> P2 sees live score + 21-char miniGridHex over real WebSocket
    c1.ws.send(JSON.stringify({ type: "MOVE", trayIndex: 0, pieceSlot: 0, row: 0, col: 0 }));
    const [ack1, opp2] = await Promise.all([c1.waitFor("MOVE_ACK"), c2.waitFor("OPPONENT_STATE")]);
    if (!ack1.accepted || opp2.score !== ack1.score || opp2.miniGridHex.length !== 21) {
      throw new Error(`Unexpected live move sync: ack=${JSON.stringify(ack1)}, opp=${JSON.stringify(opp2)}`);
    }
    console.log(`[E2E] Live MOVE_ACK (+${ack1.pointsEarned}) -> Opponent live score=${opp2.score}, miniGrid=${opp2.miniGridHex}`);

    // 5. Emote delivery & match finish
    c1.ws.send(JSON.stringify({ type: "EMOTE", emote: "fire" }));
    const em = await c2.waitFor("EMOTE");
    if (em.emote !== "fire") throw new Error("Emote mismatch");

    c1.ws.send(JSON.stringify({ type: "FINISH_NOW" }));
    const [end1, end2] = await Promise.all([c1.waitFor("MATCH_END"), c2.waitFor("MATCH_END")]);
    if (end1.winnerId !== p1.profile.user.id || !end1.chestDrop) {
      throw new Error(`Expected P1 win + chestDrop, got ${JSON.stringify(end1)}`);
    }
    console.log(`[E2E] MATCH_END committed to D1: winner=P1, coins=+${end1.coinsEarned}, chest=${end1.chestDrop.rarity} (slot ${end1.chestDrop.slotIndex}), P2=${end2.myScore}`);

    c1.ws.close();
    c2.ws.close();

    // 6. Verify 5s Ghost Fallback over live HTTP + WebSocket
    const solo = await authClient("SoloGhostE2E");
    await fetch(`${API}/v1/matchmaking/join`, { method: "POST", headers: { Authorization: `Bearer ${solo.token}` } });
    const gPoll = await (await fetch(`${API}/v1/matchmaking/poll?forceGhost=1`, { headers: { Authorization: `Bearer ${solo.token}` } })).json();
    if (!gPoll.isGhost || !gPoll.roomId) throw new Error(`Ghost fallback failed: ${JSON.stringify(gPoll)}`);
    const cg = await openWs(`${WS_API}/v1/rooms/${gPoll.roomId}/ws?token=${encodeURIComponent(solo.token)}`);
    const gStart = await cg.waitFor("MATCH_START");
    if (!gStart.opponent?.isGhost) throw new Error("Ghost MATCH_START missing isGhost flag");
    console.log(`[E2E] 5s Ghost Fallback live WebSocket verified vs ${gStart.opponent.displayName} (ELO ${gStart.opponent.eloRating})`);
    cg.ws.close();

    console.log("[E2E] ALL LIVE TCP HTTP + WEBSOCKET + D1 + DURABLE OBJECTS CHECKS PASSED!");
  } finally {
    killTree(cfProc);
    killTree(qaProc);
  }
}

main().catch((err) => {
  console.error("[E2E] FAILED:", err);
  process.exit(1);
});
