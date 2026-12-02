import React, { useCallback, useEffect, useState } from "react";
import { apiFetch, getStoredToken, setStoredToken, type AdminUser } from "./api";
import { AnalyticsAndTrafficView } from "./components/AnalyticsAndTrafficView";
import { AudioVaultView } from "./components/AudioVaultView";
import { GameSwitcherModal } from "./components/GameSwitcherModal";
import { LiveGameBibleView } from "./components/LiveGameBibleView";
import { LiveTablesAndAntiCheatView } from "./components/LiveTablesAndAntiCheatView";
import { LoginView } from "./components/LoginView";
import { ModerationAndSystemView } from "./components/ModerationAndSystemView";
import { PlayersAndLedgerView } from "./components/PlayersAndLedgerView";
import { PushStudioView } from "./components/PushStudioView";
import { RemoteConfigAndGatesView } from "./components/RemoteConfigAndGatesView";
import { RevenueAndSubscriptionsView } from "./components/RevenueAndSubscriptionsView";
import type { GameRecord, PortfolioOverview } from "./types";

type RouteKey =
  | "dashboard"
  | "analytics"
  | "portfolio"
  | "live-tables"
  | "revenue"
  | "push-studio"
  | "remote-config"
  | "release-gates"
  | "bible"
  | "admob"
  | "hooks"
  | "audio-vault"
  | "players"
  | "ledger"
  | "anti-cheat"
  | "chat"
  | "team"
  | "audit";

const VALID_ROUTES: readonly RouteKey[] = [
  "dashboard",
  "analytics",
  "portfolio",
  "live-tables",
  "revenue",
  "push-studio",
  "remote-config",
  "release-gates",
  "bible",
  "admob",
  "hooks",
  "audio-vault",
  "players",
  "ledger",
  "anti-cheat",
  "chat",
  "team",
  "audit",
];

function readInitialUrlState(): { route: RouteKey; gameId: string | null } {
  const sp = new URLSearchParams(window.location.search);
  const r = sp.get("route") as RouteKey | null;
  const g = sp.get("game");
  return {
    route: r && VALID_ROUTES.includes(r) ? r : "dashboard",
    gameId: g && g.trim().length > 0 ? g.trim() : null,
  };
}

export const App: React.FC = () => {
  const initial = readInitialUrlState();
  const [admin, setAdmin] = useState<AdminUser | null>(null);
  const [checkingAuth, setCheckingAuth] = useState(true);
  const [route, setRoute] = useState<RouteKey>(initial.route);
  const [activeGameId, setActiveGameId] = useState<string | null>(initial.gameId);
  const [switcherOpen, setSwitcherOpen] = useState(false);
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [overview, setOverview] = useState<PortfolioOverview | null>(null);
  const [allGames, setAllGames] = useState<GameRecord[]>([]);
  const [gameSearch, setGameSearch] = useState("");
  const [toast, setToast] = useState<string | null>(null);

  const notify = useCallback((msg: string) => {
    setToast(msg);
    setTimeout(() => setToast((cur) => (cur === msg ? null : cur)), 3600);
  }, []);

  // Keep URL query params (?route=...&game=...) synced cleanly across navigation and refreshes
  useEffect(() => {
    const sp = new URLSearchParams();
    if (route !== "dashboard") sp.set("route", route);
    if (activeGameId) sp.set("game", activeGameId);
    const qs = sp.toString();
    const nextUrl = qs ? `${window.location.pathname}?${qs}` : window.location.pathname;
    window.history.replaceState(null, "", nextUrl);
  }, [route, activeGameId]);

  const loadData = useCallback(async () => {
    const [ov, g1, g2, g3] = await Promise.all([
      apiFetch<PortfolioOverview>("/v1/admin/portfolio/overview"),
      apiFetch<{ items: GameRecord[] }>("/v1/admin/games?page=1&limit=50"),
      apiFetch<{ items: GameRecord[] }>("/v1/admin/games?page=2&limit=50"),
      apiFetch<{ items: GameRecord[] }>("/v1/admin/games?page=3&limit=50"),
    ]);
    setOverview(ov);
    setAllGames([...g1.items, ...g2.items, ...g3.items]);
  }, []);

  useEffect(() => {
    const tok = getStoredToken();
    if (!tok) {
      setCheckingAuth(false);
      return;
    }
    apiFetch<{ admin: AdminUser }>("/v1/admin/me")
      .then((res) => {
        setAdmin(res.admin);
        return loadData();
      })
      .catch(() => setStoredToken(null))
      .finally(() => setCheckingAuth(false));
  }, [loadData]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        setSwitcherOpen((v) => !v);
      } else if (e.key === "Escape") {
        setSwitcherOpen(false);
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  if (checkingAuth) return <div style={{ padding: 40, fontWeight: 700 }}>Connecting to ESS Command OS...</div>;
  if (!admin) {
    return (
      <LoginView
        onSignedIn={(u) => {
          setAdmin(u);
          void loadData();
        }}
      />
    );
  }

  const activeGame = activeGameId ? allGames.find((g) => g.gameId === activeGameId) ?? null : null;
  const effectiveGameId = activeGameId ?? "carrom_clash_021";

  // Capability-driven sidebar gating when scoped to a single game (shows all modules in Global All-100 mode)
  const hasCap = (cap: string) => {
    if (!activeGame) return true;
    return activeGame.capabilities.includes(cap);
  };

  function openGame(gid: string, targetRoute: RouteKey = "bible") {
    setActiveGameId(gid);
    setRoute(targetRoute);
    setSidebarOpen(false);
  }

  const filteredPortfolio = allGames.filter((g) => {
    const q = gameSearch.trim().toLowerCase();
    if (!q) return true;
    return g.displayName.toLowerCase().includes(q) || g.gameId.toLowerCase().includes(q) || g.registrySlot.includes(q);
  });

  return (
    <div className="app-shell">
      <aside className={`sidebar ${sidebarOpen ? "open" : ""}`} aria-label="Master Super Admin Sidebar">
        <div className="sidebar-top">
          <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
            <div className="brand-mark" style={{ width: 34, height: 34, fontSize: 13 }}>ESS</div>
            <div>
              <div className="font-display" style={{ fontSize: 15, fontWeight: 800, color: "#FFF" }}>ESS Command OS</div>
              <div style={{ fontSize: 11, color: "#94A3B8" }}>AWS Master Super Admin</div>
            </div>
          </div>

          <button type="button" className="switcher-btn" onClick={() => setSwitcherOpen(true)}>
            <span style={{ overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap", fontSize: 12, fontWeight: 700 }}>
              {activeGame ? `#${activeGame.registrySlot} ${activeGame.shortName}` : `All ${allGames.length} Games`}
            </span>
            <span className="switcher-kbd">Ctrl K</span>
          </button>
          {activeGame && (
            <div style={{ marginTop: 6, display: "flex", alignItems: "center", justifyContent: "space-between", fontSize: 10, color: "#94A3B8" }}>
              <span>{activeGame.capabilities.length} active capabilities</span>
              <button
                type="button"
                style={{ background: "none", border: "none", color: "#60A5FA", cursor: "pointer", fontSize: 10, fontWeight: 700, padding: 0 }}
                onClick={() => setActiveGameId(null)}
              >
                All 100
              </button>
            </div>
          )}
        </div>

        <div className="nav-zone">
          <div className="nav-zone-title">Core</div>
          <button type="button" className={`nav-item ${route === "dashboard" ? "active" : ""}`} onClick={() => { setRoute("dashboard"); setSidebarOpen(false); }}>
            <span>Dashboard</span>
          </button>
          <button type="button" className={`nav-item ${route === "analytics" ? "active" : ""}`} onClick={() => { setRoute("analytics"); setSidebarOpen(false); }}>
            <span>Traffic &amp; Downloads</span>
          </button>
          <button type="button" className={`nav-item ${route === "portfolio" ? "active" : ""}`} onClick={() => { setRoute("portfolio"); setSidebarOpen(false); }}>
            <span>Games Portfolio ({allGames.length})</span>
          </button>
          {(hasCap("LIVE_TABLES") || hasCap("LIVE_TABLES_REALTIME")) && (
            <button type="button" className={`nav-item ${route === "live-tables" ? "active" : ""}`} onClick={() => { setRoute("live-tables"); setSidebarOpen(false); }}>
              <span>Live Tables &amp; Pods</span>
            </button>
          )}
        </div>

        <div className="nav-zone">
          <div className="nav-zone-title">Monetization &amp; Growth</div>
          <button type="button" className={`nav-item ${route === "revenue" ? "active" : ""}`} onClick={() => { setRoute("revenue"); setSidebarOpen(false); }}>
            <span>Revenue &amp; Recurring MRR</span>
          </button>
          <button type="button" className={`nav-item ${route === "push-studio" ? "active" : ""}`} onClick={() => { setRoute("push-studio"); setSidebarOpen(false); }}>
            <span>Push Studio (FCM)</span>
          </button>
        </div>

        <div className="nav-zone">
          <div className="nav-zone-title">Players &amp; Economy</div>
          <button type="button" className={`nav-item ${route === "players" ? "active" : ""}`} onClick={() => { setRoute("players"); setSidebarOpen(false); }}>
            <span>Players 360°</span>
          </button>
          <button type="button" className={`nav-item ${route === "ledger" ? "active" : ""}`} onClick={() => { setRoute("ledger"); setSidebarOpen(false); }}>
            <span>Wallet &amp; Ledger</span>
          </button>
          <button type="button" className={`nav-item ${route === "anti-cheat" ? "active" : ""}`} onClick={() => { setRoute("anti-cheat"); setSidebarOpen(false); }}>
            <span>Anti-Cheat &amp; Bans</span>
            {(overview?.kpis.activeGlobalBans ?? 0) > 0 && <span className="nav-badge red">{overview!.kpis.activeGlobalBans}</span>}
          </button>
        </div>

        <div className="nav-zone">
          <div className="nav-zone-title">Live-Ops</div>
          <button type="button" className={`nav-item ${route === "remote-config" ? "active" : ""}`} onClick={() => { setRoute("remote-config"); setSidebarOpen(false); }}>
            <span>Zero-Upload Remote Config</span>
          </button>
          {hasCap("LIVE_GAME_BIBLE") && (
            <button type="button" className={`nav-item ${route === "bible" ? "active" : ""}`} onClick={() => { setRoute("bible"); setSidebarOpen(false); }}>
              <span>Live Game Bible</span>
            </button>
          )}
          {hasCap("ADMOB_POLICY") && (
            <button type="button" className={`nav-item ${route === "admob" ? "active" : ""}`} onClick={() => { setRoute("admob"); setSidebarOpen(false); }}>
              <span>Policy-Safe AdMob</span>
            </button>
          )}
          {hasCap("RETENTION_HOOKS") && (
            <button type="button" className={`nav-item ${route === "hooks" ? "active" : ""}`} onClick={() => { setRoute("hooks"); setSidebarOpen(false); }}>
              <span>Spinner · Bucket · Chests</span>
            </button>
          )}
          {(hasCap("AUDIO_MEME_STUDIO") || hasCap("AUDIO_MEME_VAULT")) && (
            <button type="button" className={`nav-item ${route === "audio-vault" ? "active" : ""}`} onClick={() => { setRoute("audio-vault"); setSidebarOpen(false); }}>
              <span>Audio &amp; Meme Vault</span>
              {(overview?.kpis.pendingAudioCount ?? 0) > 0 && <span className="nav-badge">{overview!.kpis.pendingAudioCount}</span>}
            </button>
          )}
          {(hasCap("LIVE_CHAT") || hasCap("SOCIAL_CHAT_HUD")) && (
            <button type="button" className={`nav-item ${route === "chat" ? "active" : ""}`} onClick={() => { setRoute("chat"); setSidebarOpen(false); }}>
              <span>Chat Moderation</span>
              {(overview?.kpis.openChatReports ?? 0) > 0 && <span className="nav-badge red">{overview!.kpis.openChatReports}</span>}
            </button>
          )}
        </div>

        <div className="sidebar-system">
          <div className="nav-zone-title">System</div>
          <button type="button" className={`nav-item ${route === "release-gates" ? "active" : ""}`} onClick={() => { setRoute("release-gates"); setSidebarOpen(false); }}>
            <span>Pre-AAB Release Gates</span>
          </button>
          {admin.role === "SUPER_ADMIN" && (
            <button type="button" className={`nav-item ${route === "team" ? "active" : ""}`} onClick={() => { setRoute("team"); setSidebarOpen(false); }}>
              <span>Team &amp; Scoped RBAC</span>
            </button>
          )}
          <button type="button" className={`nav-item ${route === "audit" ? "active" : ""}`} onClick={() => { setRoute("audit"); setSidebarOpen(false); }}>
            <span>Immutable Audit Logs</span>
          </button>
        </div>

        <div className="account-foot">
          <div style={{ minWidth: 0 }}>
            <div style={{ fontSize: 12, fontWeight: 700, color: "#FFF", overflow: "hidden", textOverflow: "ellipsis" }}>{admin.displayName}</div>
            <div className="font-mono" style={{ fontSize: 10, color: "#60A5FA" }}>{admin.role}</div>
          </div>
          <button
            type="button"
            className="btn btn-outline btn-sm"
            onClick={() => {
              setStoredToken(null);
              setAdmin(null);
            }}
          >
            Sign Out
          </button>
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
            <button type="button" className="mobile-menu-btn" onClick={() => setSidebarOpen((s) => !s)}>Menu</button>
            <div>
              <div style={{ fontSize: 11, fontWeight: 700, color: "var(--ink-muted)" }}>
                {activeGame ? `SINGLE-GAME TENANT · ${activeGame.gameId}` : "GLOBAL STUDIO CONTROL PLANE"}
              </div>
              <div className="font-display" style={{ fontSize: 16, fontWeight: 800 }}>
                {activeGame ? `${activeGame.displayName} (${activeGame.worldTheme.name})` : "All 100 Games Portfolio Overview"}
              </div>
            </div>
          </div>
          <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
            <button type="button" className="btn btn-outline btn-sm" onClick={() => setSwitcherOpen(true)}>Switch Game (Ctrl+K)</button>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => void loadData()}>Refresh Live</button>
          </div>
        </header>

        <main className="content">
          {route === "dashboard" && overview && (
            <>
              <div className="kpi-row">
                <button type="button" className="kpi-card" onClick={() => setRoute("portfolio")}>
                  <div className="kpi-label">Portfolio Games</div>
                  <div className="kpi-val">{overview.kpis.totalPortfolioApps}</div>
                  <div className="kpi-hint">Open 100-Game Matrix →</div>
                </button>
                <button type="button" className="kpi-card" onClick={() => setRoute("live-tables")}>
                  <div className="kpi-label">Live CCU Online</div>
                  <div className="kpi-val" style={{ color: "var(--cobalt)" }}>{overview.kpis.totalCcu}</div>
                  <div className="kpi-hint">{overview.kpis.activeTables} active tables →</div>
                </button>
                <button type="button" className="kpi-card" onClick={() => setRoute("ledger")}>
                  <div className="kpi-label">24h Ledger Volume</div>
                  <div className="kpi-val" style={{ color: "var(--emerald)" }}>{overview.kpis.economyVolume24h.toLocaleString()}</div>
                  <div className="kpi-hint">Inspect Double-Entry →</div>
                </button>
                <button type="button" className="kpi-card" onClick={() => setRoute("audio-vault")}>
                  <div className="kpi-label">Pending Audio Clips</div>
                  <div className="kpi-val" style={{ color: "var(--amber)" }}>{overview.kpis.pendingAudioCount}</div>
                  <div className="kpi-hint">Review Meme Vault →</div>
                </button>
                <button type="button" className="kpi-card" onClick={() => setRoute("chat")}>
                  <div className="kpi-label">Open Chat Reports</div>
                  <div className="kpi-val" style={{ color: "var(--crimson)" }}>{overview.kpis.openChatReports}</div>
                  <div className="kpi-hint">Moderate Queue →</div>
                </button>
              </div>

              <div className="grid-split">
                <div className="card">
                  <div className="card-head">
                    <div>
                      <div className="card-title">Flagship Isolated Real-Time Unity 6.3 Game Pods</div>
                      <div className="card-sub">Each live game runs in an isolated AWS ECS pod — zero cross-game blast radius</div>
                    </div>
                    <button type="button" className="btn btn-outline btn-sm" onClick={() => setRoute("live-tables")}>
                      Live Tables →
                    </button>
                  </div>
                  <div className="table-wrap">
                    <table>
                      <thead><tr><th>Flagship Game</th><th>Distinct World Theme</th><th>Live CCU / Rooms</th><th>Quick Launch</th></tr></thead>
                      <tbody>
                        {overview.pinnedFlagships.map((g) => (
                          <tr key={g.gameId}>
                            <td>
                              <strong>{g.displayName}</strong>
                              <div className="card-sub font-mono">{g.gameId}</div>
                            </td>
                            <td>
                              <span className="theme-swatch" style={{ background: g.worldTheme.bgPrimary }} />
                              <span>{g.worldTheme.name}</span>
                            </td>
                            <td className="font-mono">{g.livePodTelemetry.ccu} CCU · {g.livePodTelemetry.activeTables} tables</td>
                            <td style={{ display: "flex", gap: 6 }}>
                              <button type="button" className="btn btn-primary btn-sm" onClick={() => openGame(g.gameId, "analytics")}>Analytics</button>
                              <button type="button" className="btn btn-outline btn-sm" onClick={() => openGame(g.gameId, "bible")}>Bible</button>
                              <button type="button" className="btn btn-outline btn-sm" onClick={() => openGame(g.gameId, "admob")}>AdMob</button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>

                <div className="card">
                  <div className="card-title" style={{ marginBottom: 12 }}>Urgent Operator Queue</div>
                  {overview.urgentQueue.length === 0 ? (
                    <div className="pill pill-green">ALL CLEAR — ZERO PENDING ACTIONS</div>
                  ) : (
                    overview.urgentQueue.map((u, idx) => (
                      <button
                        key={idx}
                        type="button"
                        className="btn btn-outline"
                        style={{ width: "100%", justifyContent: "space-between", marginBottom: 10 }}
                        onClick={() => setRoute(u.route.startsWith("/audio") ? "audio-vault" : "chat")}
                      >
                        <span>{u.label}</span>
                        <span className={`pill ${u.severity === "red" ? "pill-red" : "pill-amber"}`}>Review →</span>
                      </button>
                    ))
                  )}
                </div>
              </div>

              <div className="card">
                <div className="card-head">
                  <div className="card-title">Recent Studio Audit Activity</div>
                  <button type="button" className="btn btn-outline btn-sm" onClick={() => setRoute("audit")}>View All →</button>
                </div>
                <div className="table-wrap">
                  <table>
                    <thead><tr><th>Time</th><th>Actor</th><th>Action</th><th>Scope</th><th>Reason</th></tr></thead>
                    <tbody>
                      {overview.recentAudit.slice(0, 6).map((a) => (
                        <tr key={a.id}>
                          <td className="font-mono">{a.createdAt.slice(11, 19)}</td>
                          <td>{a.actorId}</td>
                          <td className="font-mono"><strong>{a.action}</strong></td>
                          <td className="font-mono">{a.gameId ?? "GLOBAL"}</td>
                          <td>{a.reason}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {route === "analytics" && (
            <AnalyticsAndTrafficView activeGameId={activeGameId} onNotify={notify} />
          )}

          {route === "portfolio" && (
            <div className="card">
              <div className="card-head">
                <div>
                  <div className="card-title">All {allGames.length} Studio Games &amp; Apps Registry</div>
                  <div className="card-sub">Search, inspect distinct world palettes, and open any game's Live Bible or AdMob controls in 1 click</div>
                </div>
                <input className="input" style={{ width: 260 }} placeholder="Search 100 games..." value={gameSearch} onChange={(e) => setGameSearch(e.target.value)} />
              </div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>Slot</th><th>Game / App</th><th>Engine</th><th>World Palette</th><th>Status</th><th>Manage</th></tr></thead>
                  <tbody>
                    {filteredPortfolio.slice(0, 40).map((g) => (
                      <tr key={g.gameId}>
                        <td className="font-mono">#{g.registrySlot}</td>
                        <td><strong>{g.displayName}</strong><div className="card-sub font-mono">{g.gameId}</div></td>
                        <td><span className={`pill ${g.isFlagshipUnity ? "pill-blue" : "pill-slate"}`}>{g.engine}</span></td>
                        <td><span className="theme-swatch" style={{ background: g.worldTheme.bgPrimary }} />{g.worldTheme.name}</td>
                        <td><span className={`pill ${g.status === "ACTIVE" ? "pill-green" : "pill-slate"}`}>{g.status}</span></td>
                        <td>
                          <button type="button" className="btn btn-outline btn-sm" onClick={() => openGame(g.gameId, "bible")}>Open Admin →</button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {(route === "live-tables" || route === "anti-cheat") && (
            <LiveTablesAndAntiCheatView
              mode={route}
              activeGameId={activeGameId}
              onOpenGame={(gid, target) => openGame(gid, target)}
              onNotify={notify}
              onMutated={() => void loadData()}
            />
          )}

          {(route === "bible" || route === "admob" || route === "hooks") && (
            <LiveGameBibleView gameId={effectiveGameId} section={route} onNotify={notify} />
          )}

          {route === "audio-vault" && (
            <AudioVaultView activeGameId={activeGameId} games={allGames} onNotify={notify} onMutated={() => void loadData()} />
          )}

          {(route === "players" || route === "ledger") && (
            <PlayersAndLedgerView mode={route} activeGameId={activeGameId} onNotify={notify} />
          )}

          {(route === "chat" || route === "team" || route === "audit") && (
            <ModerationAndSystemView mode={route} onNotify={notify} onMutated={() => void loadData()} />
          )}

          {route === "revenue" && (
            <RevenueAndSubscriptionsView activeGameId={activeGameId} onNotify={notify} />
          )}

          {route === "push-studio" && (
            <PushStudioView activeGameId={activeGameId} onNotify={notify} />
          )}

          {(route === "remote-config" || route === "release-gates") && (
            <RemoteConfigAndGatesView gameId={effectiveGameId} mode={route} onNotify={notify} />
          )}
        </main>
      </div>

      {switcherOpen && (
        <GameSwitcherModal
          games={allGames}
          activeGameId={activeGameId}
          onSelect={(gid) => {
            setActiveGameId(gid);
            if (gid && route === "portfolio") setRoute("bible");
          }}
          onClose={() => setSwitcherOpen(false)}
        />
      )}

      {toast && <div className="toast">{toast}</div>}
    </div>
  );
};
