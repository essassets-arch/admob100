import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatNum } from "../api";
import { ErrorCard, MiniAreaChart, StatusBadge } from "../components/UiPrimitives";
import type { DashboardPayload, LiveTelemetrySnapshot, NavPageId } from "../types";

interface DashboardPageProps {
  refreshSignal: number;
  liveTelemetry?: LiveTelemetrySnapshot | null;
  onNavigate: (page: NavPageId, query?: Record<string, string>) => void;
}

export const DashboardPage: React.FC<DashboardPageProps> = ({ refreshSignal, liveTelemetry, onNavigate }) => {
  const [range, setRange] = useState<"7d" | "30d" | "90d">("7d");
  const [data, setData] = useState<DashboardPayload | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    setError("");
    try {
      const res = await adminRequest<DashboardPayload>(`/v1/admin/dashboard?range=${range}`);
      setData(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load overview.");
    } finally {
      setLoading(false);
    }
  }, [range]);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  // Overlay live WebSocket telemetry immediately with zero latency
  const liveStats = liveTelemetry
    ? {
        connectedClients: liveTelemetry.stats.connectedClients,
        activeRooms: liveTelemetry.stats.activeRooms,
        queuedPlayers: liveTelemetry.stats.queuedPlayers,
        mode1v1Tables: liveTelemetry.breakdown.mode1v1Tables,
        mode2v2Tables: liveTelemetry.breakdown.mode2v2Tables,
        privateRooms: liveTelemetry.breakdown.privateRooms,
        humanVsHumanTables: liveTelemetry.breakdown.humanVsHumanTables ?? 0,
        humanVsBotTables: liveTelemetry.breakdown.humanVsBotTables ?? 0,
        activeHumanPlayers:
          liveTelemetry.breakdown.activeHumanPlayers ??
          liveTelemetry.rooms.reduce(
            (sum, r) => sum + r.seats.filter((s) => !s.isBot && s.connected).length,
            0
          ),
        activeBotPlayers:
          liveTelemetry.breakdown.activeBotPlayers ??
          liveTelemetry.rooms.reduce((sum, r) => sum + r.botCount, 0),
      }
    : data?.live;

  if (error) return <ErrorCard message={error} onRetry={load} />;

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Operations Overview</h2>
          <p className="cc-page-sub">Live snapshot of players, active matches, coin flow, and ad verifications.</p>
        </div>
        <div className="cc-actions-row">
          {(["7d", "30d", "90d"] as const).map((r) => (
            <button
              key={r}
              type="button"
              className={`cc-btn cc-btn-sm ${range === r ? "cc-btn-primary" : ""}`}
              onClick={() => setRange(r)}
            >
              Last {r}
            </button>
          ))}
        </div>
      </div>

      {data?.attention.maintenanceMode ? (
        <div className="cc-alert cc-alert-warning" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
          <span>
            <strong>Maintenance Mode is active.</strong> Players see the maintenance notice until you disable it.
          </span>
          <button
            type="button"
            className="cc-btn cc-btn-sm"
            onClick={() => onNavigate("system", { tab: "app-control" })}
          >
            Manage Status
          </button>
        </div>
      ) : null}

      <div className="cc-kpi-grid-3">
        {loading && !data ? (
          Array.from({ length: 6 }).map((_, i) => (
            <div key={i} className="cc-kpi-card">
              <div className="cc-skeleton" style={{ width: "50%" }} />
              <div className="cc-skeleton" style={{ height: 28, width: "65%" }} />
              <div className="cc-skeleton" style={{ width: "80%" }} />
            </div>
          ))
        ) : data ? (
          <>
            <button type="button" className="cc-kpi-card" onClick={() => onNavigate("live-tables")}>
              <div className="cc-kpi-top">
                <span>Live Players Online</span>
                <StatusBadge tone="success" label="Live" />
              </div>
              <div className="cc-kpi-val">{formatNum(liveStats?.connectedClients ?? data.live.connectedClients)}</div>
              <div className="cc-kpi-foot">
                <span>{formatNum(liveStats?.queuedPlayers ?? data.live.queuedPlayers)} searching queue</span>
                <span>Open →</span>
              </div>
            </button>

            <div
              role="link"
              tabIndex={0}
              className="cc-kpi-card"
              onClick={() => onNavigate("live-tables")}
              onKeyDown={(e) => {
                if (e.key === "Enter" || e.key === " ") {
                  e.preventDefault();
                  onNavigate("live-tables");
                }
              }}
            >
              <div className="cc-kpi-top">
                <span>Active Tables</span>
                <StatusBadge
                  tone="info"
                  label={`${liveStats?.mode1v1Tables ?? data.live.mode1v1Tables} 1v1 · ${liveStats?.mode2v2Tables ?? data.live.mode2v2Tables} 2v2`}
                />
              </div>
              <div className="cc-kpi-val">{formatNum(liveStats?.activeRooms ?? data.live.activeRooms)}</div>
              <div className="cc-kpi-split-row">
                <button
                  type="button"
                  className="cc-kpi-split-pill is-human"
                  onClick={(e) => {
                    e.stopPropagation();
                    onNavigate("live-tables", { opponent: "human" });
                  }}
                >
                  <strong>{formatNum(liveStats?.humanVsHumanTables ?? data.live.humanVsHumanTables ?? 0)}</strong>
                  <span>Human vs Human</span>
                </button>
                <button
                  type="button"
                  className="cc-kpi-split-pill is-bot"
                  onClick={(e) => {
                    e.stopPropagation();
                    onNavigate("live-tables", { opponent: "bot" });
                  }}
                >
                  <strong>{formatNum(liveStats?.humanVsBotTables ?? data.live.humanVsBotTables ?? 0)}</strong>
                  <span>vs Bot</span>
                </button>
              </div>
              <div className="cc-kpi-foot">
                <span>
                  {formatNum(liveStats?.activeHumanPlayers ?? data.live.activeHumanPlayers ?? 0)} Humans ·{" "}
                  {formatNum(liveStats?.activeBotPlayers ?? data.live.activeBotPlayers ?? 0)} Bots seated
                  {(liveStats?.privateRooms ?? data.live.privateRooms) > 0
                    ? ` · ${formatNum(liveStats?.privateRooms ?? data.live.privateRooms)} private`
                    : ""}
                </span>
                <span>Inspect →</span>
              </div>
            </div>

            <button type="button" className="cc-kpi-card" onClick={() => onNavigate("players")}>
              <div className="cc-kpi-top">
                <span>Total & New Players</span>
                <StatusBadge tone="neutral" label={`+${formatNum(data.kpis.newUsersToday)} today`} />
              </div>
              <div className="cc-kpi-val">{formatNum(data.kpis.totalPlayers)}</div>
              <div className="cc-kpi-foot">
                <span>
                  {formatNum(data.loginSplit.google + data.loginSplit.apple)} Google/Apple · {formatNum(data.loginSplit.guest)} Guest
                </span>
                <span>Players →</span>
              </div>
            </button>

            <button type="button" className="cc-kpi-card" onClick={() => onNavigate("matches")}>
              <div className="cc-kpi-top">
                <span>Matches Today</span>
                <StatusBadge tone="neutral" label={`${data.kpis.humanMatchPct}% real players`} />
              </div>
              <div className="cc-kpi-val">{formatNum(data.kpis.matchesToday)}</div>
              <div className="cc-kpi-foot">
                <span>{formatNum(data.kpis.totalMatches)} all-time settled</span>
                <span>History →</span>
              </div>
            </button>

            <button type="button" className="cc-kpi-card" onClick={() => onNavigate("ads", { tab: "ssv" })}>
              <div className="cc-kpi-top">
                <span>Verified Ad Rewards (24h)</span>
                <StatusBadge tone="success" label={`${formatNum(data.kpis.ssvConsumed24h)} claimed`} />
              </div>
              <div className="cc-kpi-val">{formatNum(data.kpis.ssvGrants24h)}</div>
              <div className="cc-kpi-foot">
                <span>Rewarded video callbacks</span>
                <span>Ad Log →</span>
              </div>
            </button>

            <button type="button" className="cc-kpi-card" onClick={() => onNavigate("wallet")}>
              <div className="cc-kpi-top">
                <span>24h Net Coin Flow</span>
                <StatusBadge
                  tone={data.kpis.netCoinFlow24h >= 0 ? "warning" : "success"}
                  label={data.kpis.netCoinFlow24h >= 0 ? "Net Inflow" : "Net Sink"}
                />
              </div>
              <div className="cc-kpi-val">
                {data.kpis.netCoinFlow24h >= 0 ? "+" : ""}
                {formatNum(data.kpis.netCoinFlow24h)}
              </div>
              <div className="cc-kpi-foot">
                <span>
                  +{formatNum(data.kpis.coinsMinted24h)} / {data.kpis.coinsSpent24h > 0 ? `-${formatNum(data.kpis.coinsSpent24h)}` : "0"}
                </span>
                <span>Ledger →</span>
              </div>
            </button>
          </>
        ) : null}
      </div>

      {data ? (
        <>
          <div className="cc-split-65-35">
            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Matches & New Players ({range})</h3>
                  <p className="cc-card-sub">Solid emerald: matches played · Dashed brass: new players joined</p>
                </div>
              </div>
              <div className="cc-card-body">
                <MiniAreaChart
                  data={data.timeseries.map((t) => ({
                    label: t.date.slice(5),
                    value: t.matches,
                    secondary: t.newUsers,
                  }))}
                />
              </div>
            </div>

            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Attention Needed</h3>
                  <p className="cc-card-sub">Items waiting for operator review</p>
                </div>
              </div>
              <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                {[
                  {
                    label: "Open Chat Reports",
                    count: data.attention.openChatReports,
                    tone: data.attention.openChatReports > 0 ? ("danger" as const) : ("success" as const),
                    onClick: () => onNavigate("moderation", { tab: "chat" }),
                  },
                  {
                    label: "Voice Clips Pending Approval",
                    count: data.attention.pendingVoiceClips,
                    tone: data.attention.pendingVoiceClips > 0 ? ("warning" as const) : ("success" as const),
                    onClick: () => onNavigate("moderation", { tab: "voice" }),
                  },
                  {
                    label: "Short / Flagged Matches (< 3 shots)",
                    count: data.attention.flaggedMatches,
                    tone: data.attention.flaggedMatches > 0 ? ("warning" as const) : ("neutral" as const),
                    onClick: () => onNavigate("matches", { flaggedOnly: "true" }),
                  },
                  {
                    label: "Suspended Player Accounts",
                    count: data.attention.suspendedPlayers,
                    tone: "neutral" as const,
                    onClick: () => onNavigate("players", { status: "SUSPENDED" }),
                  },
                  {
                    label: "Active Bans",
                    count: data.attention.activeBans,
                    tone: "neutral" as const,
                    onClick: () => onNavigate("moderation", { tab: "bans" }),
                  },
                ].map((item) => (
                  <button
                    key={item.label}
                    type="button"
                    onClick={item.onClick}
                    style={{
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "space-between",
                      padding: "10px 12px",
                      borderRadius: 8,
                      border: "1px solid var(--border-subtle)",
                      background: "var(--bg-surface-elevated)",
                      cursor: "pointer",
                      textAlign: "left",
                    }}
                  >
                    <span style={{ fontWeight: 500, fontSize: 13 }}>{item.label}</span>
                    <StatusBadge tone={item.tone} label={formatNum(item.count)} />
                  </button>
                ))}
              </div>
            </div>
          </div>

          <div className="cc-split-50-50">
            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Daily Coin Flow ({range})</h3>
                  <p className="cc-card-sub">Solid emerald: coins minted · Dashed brass: coins spent</p>
                </div>
              </div>
              <div className="cc-card-body">
                <MiniAreaChart
                  data={data.timeseries.map((t) => ({
                    label: t.date.slice(5),
                    value: t.coinsMinted,
                    secondary: t.coinsSpent,
                  }))}
                />
              </div>
            </div>

            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Account Types & Mode Breakdown</h3>
                  <p className="cc-card-sub">Live breakdown across all player accounts and settled matches</p>
                </div>
              </div>
              <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 14 }}>
                <div>
                  <div className="cc-label" style={{ marginBottom: 8 }}>
                    Sign-In Methods
                  </div>
                  <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                    <StatusBadge tone="success" label={`Google: ${formatNum(data.loginSplit.google)}`} />
                    <StatusBadge tone="info" label={`Apple: ${formatNum(data.loginSplit.apple)}`} />
                    <StatusBadge tone="neutral" label={`Guest: ${formatNum(data.loginSplit.guest)}`} />
                    {data.loginSplit.facebook > 0 ? (
                      <StatusBadge tone="info" label={`Facebook: ${formatNum(data.loginSplit.facebook)}`} />
                    ) : null}
                  </div>
                </div>
                <div style={{ borderTop: "1px solid var(--border-subtle)", paddingTop: 12 }}>
                  <div className="cc-label" style={{ marginBottom: 8 }}>
                    All-Time Matches by Mode
                  </div>
                  <div style={{ display: "grid", gridTemplateColumns: "repeat(3, 1fr)", gap: 10 }}>
                    {[
                      { name: "Classic Queen", val: data.matchesByMode.classic_queen },
                      { name: "Disc Pool", val: data.matchesByMode.disc_pool },
                      { name: "Freestyle", val: data.matchesByMode.freestyle },
                    ].map((m) => (
                      <div
                        key={m.name}
                        style={{
                          padding: "10px 12px",
                          borderRadius: 8,
                          background: "var(--bg-subtle)",
                          border: "1px solid var(--border-subtle)",
                        }}
                      >
                        <div style={{ fontSize: 11.5, color: "var(--text-secondary)" }}>{m.name}</div>
                        <div className="mono" style={{ fontSize: 18, fontWeight: 700, marginTop: 2 }}>
                          {formatNum(m.val)}
                        </div>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            </div>
          </div>
        </>
      ) : null}
    </>
  );
};
