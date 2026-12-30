import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatDurationSec, formatNum } from "../api";
import { EmptyState, ErrorCard, Modal, SkeletonRows, SlideDrawer, StatusBadge } from "../components/UiPrimitives";
import { useLiveClock } from "../hooks/useLiveClock";
import type {
  AdminRole,
  LiveRoomItem,
  LiveTablesPayload,
  LiveTelemetrySnapshot,
  MatchmakingConfig,
} from "../types";

interface LiveTablesPageProps {
  role: AdminRole;
  initialOpponent?: "all" | "human" | "bot";
  onOpponentChange?: (opponent: "all" | "human" | "bot") => void;
  refreshSignal: number;
  liveTelemetry?: LiveTelemetrySnapshot | null;
  wsLive?: boolean;
  onToast: (kind: "success" | "error", msg: string) => void;
  onOpenPlayer: (userId: string) => void;
}

const renderSeatLabel = (
  seat: LiveRoomItem["seats"][number],
  onOpenPlayer: (userId: string) => void
) => {
  if (seat.isBot) {
    return (
      <span key={`${seat.seat}_${seat.userId}`} className="cc-matchup-player is-bot">
        {seat.displayName} <span className="cc-bot-tag">Bot</span>
      </span>
    );
  }
  return (
    <button
      key={`${seat.seat}_${seat.userId}`}
      type="button"
      className="cc-matchup-player is-human"
      onClick={() => onOpenPlayer(seat.userId)}
      title={seat.connected ? "Open player profile" : "Disconnected — open player profile"}
    >
      {seat.displayName}
      {!seat.connected ? <span className="cc-offline-tag"> (offline)</span> : null}
    </button>
  );
};

export const LiveTablesPage: React.FC<LiveTablesPageProps> = ({
  role,
  initialOpponent = "all",
  onOpponentChange,
  refreshSignal,
  liveTelemetry,
  wsLive = false,
  onToast,
  onOpenPlayer,
}) => {
  const [data, setData] = useState<LiveTablesPayload | null>(null);
  const nowMs = useLiveClock(1000);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [clubFilter, setClubFilter] = useState("ALL");
  const [formatFilter, setFormatFilter] = useState("ALL");
  const [opponentFilter, setOpponentFilter] = useState<"all" | "human" | "bot">(initialOpponent);
  const [autoRefresh, setAutoRefresh] = useState(true);

  useEffect(() => {
    setOpponentFilter(initialOpponent);
  }, [initialOpponent]);

  const setOpponent = (next: "all" | "human" | "bot") => {
    setOpponentFilter(next);
    onOpponentChange?.(next);
  };

  const [inspectRoom, setInspectRoom] = useState<LiveRoomItem | null>(null);
  const [closingRoom, setClosingRoom] = useState<LiveRoomItem | null>(null);
  const [closeReason, setCloseReason] = useState("");
  const [submittingClose, setSubmittingClose] = useState(false);

  const [mmDraft, setMmDraft] = useState<MatchmakingConfig | null>(null);
  const [savingMm, setSavingMm] = useState(false);

  const canClose = role === "OWNER" || role === "MODERATOR";
  const canEditMm = role === "OWNER" || role === "LIVE_OPS";

  const load = useCallback(async () => {
    setError("");
    try {
      const qs = new URLSearchParams();
      if (clubFilter !== "ALL") qs.set("clubId", clubFilter);
      if (formatFilter !== "ALL") qs.set("format", formatFilter);
      if (opponentFilter !== "all") qs.set("opponent", opponentFilter);
      const res = await adminRequest<LiveTablesPayload>(`/v1/admin/live-tables?${qs.toString()}`);
      setData(res);
      setMmDraft((prev) => prev ?? res.matchmaking);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load live tables.");
    } finally {
      setLoading(false);
    }
  }, [clubFilter, formatFilter, opponentFilter]);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  // Apply real-time WebSocket telemetry stream directly (< 0.4s latency, zero polling delay)
  useEffect(() => {
    if (!autoRefresh || !liveTelemetry) return;
    setData((prev) => {
      if (!prev) return prev;
      let nextRooms = liveTelemetry.rooms;
      if (clubFilter !== "ALL") nextRooms = nextRooms.filter((r) => r.clubId === clubFilter);
      if (formatFilter !== "ALL") nextRooms = nextRooms.filter((r) => r.format === formatFilter);
      if (opponentFilter === "human") nextRooms = nextRooms.filter((r) => !r.hasBot);
      if (opponentFilter === "bot") nextRooms = nextRooms.filter((r) => r.hasBot);
      return {
        ...prev,
        stats: liveTelemetry.stats,
        breakdown: liveTelemetry.breakdown,
        clubCounts: liveTelemetry.clubCounts,
        rooms: nextRooms,
      };
    });
    setInspectRoom((prev) => {
      if (!prev) return prev;
      return liveTelemetry.rooms.find((r) => r.roomId === prev.roomId) ?? prev;
    });
  }, [autoRefresh, liveTelemetry, clubFilter, formatFilter, opponentFilter]);

  // Fallback safety poll only if WebSocket is disconnected
  useEffect(() => {
    if (!autoRefresh || wsLive) return;
    const t = setInterval(() => void load(), 10_000);
    return () => clearInterval(t);
  }, [autoRefresh, wsLive, load]);

  async function handleForceClose() {
    if (!closingRoom || closeReason.trim().length < 3) return;
    setSubmittingClose(true);
    try {
      const res = await adminRequest<{ refundedPlayers: number; entryCoinsRefunded: number }>(
        `/v1/admin/live-tables/${encodeURIComponent(closingRoom.roomId)}/force-close`,
        { method: "POST", body: { reason: closeReason.trim() } }
      );
      onToast(
        "success",
        `Room closed safely (${res.refundedPlayers} players refunded ${formatNum(res.entryCoinsRefunded)} coins).`
      );
      setClosingRoom(null);
      setInspectRoom(null);
      setCloseReason("");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not close room.");
    } finally {
      setSubmittingClose(false);
    }
  }

  async function handleSaveMatchmaking(e: React.FormEvent) {
    e.preventDefault();
    if (!mmDraft) return;
    setSavingMm(true);
    try {
      await adminRequest("/v1/admin/matchmaking", {
        method: "PUT",
        body: {
          botFallbackDelayMs: Number(mmDraft.botFallbackDelayMs),
          turnTimeoutMs: Number(mmDraft.turnTimeoutMs),
          allowBotFallbackGlobal: mmDraft.allowBotFallbackGlobal,
          clubBotDifficulty: mmDraft.clubBotDifficulty,
        },
      });
      onToast("success", "Matchmaking & bot settings applied live.");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Unable to save matchmaking settings.");
    } finally {
      setSavingMm(false);
    }
  }

  if (error) return <ErrorCard message={error} onRetry={load} />;

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Live Tables & Matchmaking</h2>
          <p className="cc-page-sub">Inspect active rooms right now, force-close stuck tables, and tune bot matching.</p>
        </div>
        <label className="cc-switch">
          <input type="checkbox" checked={autoRefresh} onChange={(e) => setAutoRefresh(e.target.checked)} />
          <span className="cc-switch-track" />
          <span style={{ fontSize: 13, fontWeight: 500 }}>
            {wsLive ? "Real-time stream" : "Auto-refresh (10s)"}
          </span>
        </label>
      </div>

      <div className="cc-kpi-grid">
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Connected Players</span></div>
          <div className="cc-kpi-val">{formatNum(data?.stats.connectedClients ?? 0)}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top">
            <span>Active Tables</span>
            <StatusBadge
              tone="neutral"
              label={`${formatNum(data?.breakdown.activeHumanPlayers ?? 0)} Humans · ${formatNum(data?.breakdown.activeBotPlayers ?? 0)} Bots`}
            />
          </div>
          <div className="cc-kpi-val">{formatNum(data?.stats.activeRooms ?? 0)}</div>
          <div className="cc-kpi-split-row">
            <button
              type="button"
              className={`cc-kpi-split-pill is-human ${opponentFilter === "human" ? "is-active" : ""}`}
              onClick={() => setOpponent(opponentFilter === "human" ? "all" : "human")}
            >
              <strong>{formatNum(data?.breakdown.humanVsHumanTables ?? 0)}</strong>
              <span>Human vs Human</span>
            </button>
            <button
              type="button"
              className={`cc-kpi-split-pill is-bot ${opponentFilter === "bot" ? "is-active" : ""}`}
              onClick={() => setOpponent(opponentFilter === "bot" ? "all" : "bot")}
            >
              <strong>{formatNum(data?.breakdown.humanVsBotTables ?? 0)}</strong>
              <span>vs Bot</span>
            </button>
          </div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Players in Queue</span></div>
          <div className="cc-kpi-val">{formatNum(data?.stats.queuedPlayers ?? 0)}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Table Mix</span></div>
          <div className="cc-kpi-val" style={{ fontSize: 18 }}>
            {data ? `${data.breakdown.mode1v1Tables} 1v1 · ${data.breakdown.mode2v2Tables} 2v2 · ${data.breakdown.privateRooms} Priv` : "—"}
          </div>
        </div>
      </div>

      <div className="cc-card">
        <div className="cc-toolbar">
          <select className="cc-select" style={{ width: 170 }} value={clubFilter} onChange={(e) => setClubFilter(e.target.value)}>
            <option value="ALL">All City Clubs</option>
            <option value="mumbai">Mumbai Gymkhana</option>
            <option value="jaipur">Jaipur Haveli</option>
            <option value="kolkata">Kolkata Parlour</option>
            <option value="delhi">Delhi Durbar</option>
            <option value="london">London Club</option>
            <option value="dubai">Dubai Majlis</option>
            <option value="private">Private Tables</option>
          </select>
          <select className="cc-select" style={{ width: 140 }} value={formatFilter} onChange={(e) => setFormatFilter(e.target.value)}>
            <option value="ALL">All Formats</option>
            <option value="1v1">1v1</option>
            <option value="2v2">2v2</option>
            <option value="3p">3-Player</option>
          </select>
          <div className="cc-seg-group" role="group" aria-label="Filter tables by opponent type">
            {(
              [
                { id: "all", label: "All Tables" },
                { id: "human", label: `Human vs Human (${formatNum(data?.breakdown.humanVsHumanTables ?? 0)})` },
                { id: "bot", label: `vs Bot (${formatNum(data?.breakdown.humanVsBotTables ?? 0)})` },
              ] as const
            ).map((opt) => (
              <button
                key={opt.id}
                type="button"
                className={`cc-seg-btn ${opponentFilter === opt.id ? "is-active" : ""}`}
                onClick={() => setOpponent(opt.id)}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>

        {loading && !data ? (
          <SkeletonRows rows={5} cols={6} />
        ) : !data || data.rooms.length === 0 ? (
          <EmptyState
            title="No active tables right now"
            description="Ongoing 1v1, 2v2, and Private rooms appear here automatically as soon as players join a table."
          />
        ) : (
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead>
                <tr>
                  <th>Room / Club</th>
                  <th>Format & Mode</th>
                  <th>Players</th>
                  <th className="right">Stake / Pot</th>
                  <th className="right">Shots / Time</th>
                  <th className="right">Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.rooms.map((r) => (
                  <tr key={r.roomId}>
                    <td>
                      <div className="cc-cell-primary mono">{r.roomCode ?? r.roomId.slice(0, 8)}</div>
                      <div className="cc-cell-sub" style={{ textTransform: "capitalize" }}>{r.clubId}</div>
                    </td>
                    <td>
                      <div className="cc-cell-primary">{r.format.toUpperCase()}</div>
                      <div className="cc-cell-sub">{r.mode.replace("_", " ")}</div>
                    </td>
                    <td>
                      {(() => {
                        const teams = new Map<number, LiveRoomItem["seats"]>();
                        for (const s of r.seats) {
                          const list = teams.get(s.team) ?? [];
                          list.push(s);
                          teams.set(s.team, list);
                        }
                        const sortedTeams = [...teams.entries()].sort((a, b) => a[0] - b[0]).map(([, list]) => list);
                        if (sortedTeams.length === 1 && r.format !== "3p") {
                          sortedTeams.push([]);
                        }
                        return (
                          <div className="cc-matchup-cell">
                            <div className="cc-matchup-line">
                              {sortedTeams.map((side, tIdx) => (
                                <React.Fragment key={tIdx}>
                                  {tIdx > 0 ? <span className="cc-matchup-vs">vs</span> : null}
                                  {side.length > 0 ? (
                                    side.map((s, sIdx) => (
                                      <React.Fragment key={`${s.seat}_${s.userId}`}>
                                        {sIdx > 0 ? <span className="cc-matchup-sep"> &amp; </span> : null}
                                        {renderSeatLabel(s, onOpenPlayer)}
                                      </React.Fragment>
                                    ))
                                  ) : (
                                    <span className="cc-matchup-wait">Waiting...</span>
                                  )}
                                </React.Fragment>
                              ))}
                            </div>
                            <div style={{ marginTop: 4 }}>
                              <StatusBadge
                                tone={r.hasBot ? "warning" : "success"}
                                label={`${r.humanCount} Human${r.botCount > 0 ? ` · ${r.botCount} Bot` : ""}`}
                              />
                            </div>
                          </div>
                        );
                      })()}
                    </td>
                    <td className="right mono">
                      {formatNum(r.entryCoins)} / {formatNum(r.prizeCoins)}
                    </td>
                    <td className="right mono">
                      {r.shotCount} shots ·{" "}
                      {formatDurationSec(
                        Math.max(r.elapsedSec, Math.floor((nowMs - Date.parse(r.createdAt)) / 1000))
                      )}
                    </td>
                    <td className="right">
                      <div className="cc-actions-row" style={{ justifyContent: "flex-end" }}>
                        <button type="button" className="cc-btn cc-btn-sm" onClick={() => setInspectRoom(r)}>
                          Inspect
                        </button>
                        {canClose ? (
                          <button
                            type="button"
                            className="cc-btn cc-btn-sm cc-btn-soft-danger"
                            onClick={() => setClosingRoom(r)}
                          >
                            Close
                          </button>
                        ) : null}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {mmDraft ? (
        <form className="cc-card" onSubmit={handleSaveMatchmaking}>
          <div className="cc-card-head">
            <div>
              <h3 className="cc-card-title">Matchmaking & Bot Controls</h3>
              <p className="cc-card-sub">Changes apply immediately to new queues and rooms.</p>
            </div>
            <button type="submit" className="cc-btn cc-btn-primary" disabled={!canEditMm || savingMm}>
              {savingMm ? "Saving..." : "Save Matchmaking Rules"}
            </button>
          </div>
          <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 16 }}>
            <div className="cc-form-grid-3">
              <div className="cc-field">
                <label className="cc-label" htmlFor="mm-bot-delay">Bot Wait Delay (ms)</label>
                <input
                  id="mm-bot-delay"
                  type="number"
                  min={1000}
                  max={30000}
                  step={500}
                  className="cc-input mono"
                  value={mmDraft.botFallbackDelayMs}
                  disabled={!canEditMm}
                  onChange={(e) => setMmDraft({ ...mmDraft, botFallbackDelayMs: Number(e.target.value) })}
                />
                <span className="cc-help">Time before queue pairs player with an AI rival (1,000–30,000 ms).</span>
              </div>
              <div className="cc-field">
                <label className="cc-label" htmlFor="mm-turn-ms">Turn Timer (ms)</label>
                <input
                  id="mm-turn-ms"
                  type="number"
                  min={10000}
                  max={90000}
                  step={1000}
                  className="cc-input mono"
                  value={mmDraft.turnTimeoutMs}
                  disabled={!canEditMm}
                  onChange={(e) => setMmDraft({ ...mmDraft, turnTimeoutMs: Number(e.target.value) })}
                />
                <span className="cc-help">Per-turn shot timer before auto-pass (10,000–90,000 ms).</span>
              </div>
              <div className="cc-field" style={{ justifyContent: "center" }}>
                <label className="cc-switch">
                  <input
                    type="checkbox"
                    checked={mmDraft.allowBotFallbackGlobal}
                    disabled={!canEditMm}
                    onChange={(e) => setMmDraft({ ...mmDraft, allowBotFallbackGlobal: e.target.checked })}
                  />
                  <span className="cc-switch-track" />
                  <span style={{ fontWeight: 600, fontSize: 13 }}>Allow AI Bot Fallback</span>
                </label>
                <span className="cc-help">Keeps matchmaking instant during low-traffic hours.</span>
              </div>
            </div>

            <div>
              <div className="cc-label" style={{ marginBottom: 8 }}>AI Difficulty per City Club</div>
              <div className="cc-form-grid-3">
                {Object.entries(mmDraft.clubBotDifficulty).map(([clubId, diff]) => (
                  <div key={clubId} className="cc-field">
                    <label className="cc-label" style={{ textTransform: "capitalize" }}>{clubId}</label>
                    <select
                      className="cc-select"
                      value={diff}
                      disabled={!canEditMm}
                      onChange={(e) =>
                        setMmDraft({
                          ...mmDraft,
                          clubBotDifficulty: {
                            ...mmDraft.clubBotDifficulty,
                            [clubId]: e.target.value as "casual" | "club" | "pro" | "master",
                          },
                        })
                      }
                    >
                      <option value="casual">Casual</option>
                      <option value="club">Club</option>
                      <option value="pro">Pro</option>
                      <option value="master">Master</option>
                    </select>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </form>
      ) : null}

      {inspectRoom ? (
        <SlideDrawer
          title={`Room ${inspectRoom.roomCode ?? inspectRoom.roomId.slice(0, 8)}`}
          subtitle={`${inspectRoom.format.toUpperCase()} · ${inspectRoom.mode.replace("_", " ")} · Club: ${inspectRoom.clubId}`}
          onClose={() => setInspectRoom(null)}
          footer={
            canClose ? (
              <button
                type="button"
                className="cc-btn cc-btn-danger"
                onClick={() => setClosingRoom(inspectRoom)}
              >
                Force Close & Refund Stakes
              </button>
            ) : undefined
          }
        >
          <div className="cc-form-grid-2">
            <div className="cc-kpi-card">
              <span className="cc-label">Status</span>
              <strong className="mono">{inspectRoom.status}</strong>
            </div>
            <div className="cc-kpi-card">
              <span className="cc-label">Shots / Active Seat</span>
              <strong className="mono">{inspectRoom.shotCount} shots · Seat {inspectRoom.turnSeat + 1}</strong>
            </div>
          </div>
          <div className="cc-card">
            <div className="cc-card-head"><h4 className="cc-card-title">Seated Players</h4></div>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Player</th>
                    <th>Team</th>
                    <th className="right">Pockets</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody>
                  {inspectRoom.seats.map((s) => (
                    <tr key={s.seat}>
                      <td>
                        {s.isBot ? (
                          <span className="cc-cell-primary">{s.displayName} (Bot)</span>
                        ) : (
                          <button type="button" className="cc-link-btn" onClick={() => onOpenPlayer(s.userId)}>
                            {s.displayName}
                          </button>
                        )}
                        <div className="cc-cell-sub mono">ELO {s.eloRating}</div>
                      </td>
                      <td className="mono">Team {s.team + 1}</td>
                      <td className="right mono">{s.pocketsCount}{s.queenCovered ? " + Q" : ""}</td>
                      <td>
                        <StatusBadge tone={s.connected ? "success" : "danger"} label={s.connected ? "Online" : "Dropped"} />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </SlideDrawer>
      ) : null}

      {closingRoom ? (
        <Modal
          title="Force Close Live Room?"
          subtitle={`Room ${closingRoom.roomCode ?? closingRoom.roomId.slice(0, 8)} · Entry stakes (${formatNum(closingRoom.entryCoins)} coins) will be refunded to human players.`}
          onClose={() => setClosingRoom(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setClosingRoom(null)}>Cancel</button>
              <button
                type="button"
                className="cc-btn cc-btn-danger"
                disabled={submittingClose || closeReason.trim().length < 3}
                onClick={handleForceClose}
              >
                {submittingClose ? "Closing..." : "Confirm Force Close"}
              </button>
            </>
          }
        >
          <div className="cc-field">
            <label className="cc-label" htmlFor="close-room-reason">Reason (recorded in Audit Log)</label>
            <input
              id="close-room-reason"
              className="cc-input"
              placeholder="e.g., Stuck turn state reported by player"
              value={closeReason}
              onChange={(e) => setCloseReason(e.target.value)}
            />
          </div>
        </Modal>
      ) : null}
    </>
  );
};
