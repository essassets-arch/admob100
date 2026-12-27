import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatDateTime, formatNum, formatRelativeTime } from "../api";
import { IconSearch } from "../components/Icons";
import { EmptyState, ErrorCard, Modal, PaginationBar, SkeletonRows, SlideDrawer, StatusBadge } from "../components/UiPrimitives";
import { useLiveClock } from "../hooks/useLiveClock";
import type { AdminRole, MatchRow, Paginated } from "../types";

interface MatchesPageProps {
  role: AdminRole;
  initialFlaggedOnly?: boolean;
  refreshSignal: number;
  onToast: (kind: "success" | "error", msg: string) => void;
  onOpenPlayer: (userId: string) => void;
}

export const MatchesPage: React.FC<MatchesPageProps> = ({
  role,
  initialFlaggedOnly = false,
  refreshSignal,
  onToast,
  onOpenPlayer,
}) => {
  const [search, setSearch] = useState("");
  const [debouncedQ, setDebouncedQ] = useState("");
  const [mode, setMode] = useState("ALL");
  const [format, setFormat] = useState("ALL");
  const [flaggedOnly, setFlaggedOnly] = useState(initialFlaggedOnly);
  const [sortBy, setSortBy] = useState("startedAt");
  const [page, setPage] = useState(1);

  const [data, setData] = useState<Paginated<MatchRow> | null>(null);
  const nowMs = useLiveClock(1000);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [selectedMatch, setSelectedMatch] = useState<MatchRow | null>(null);

  const [refundTarget, setRefundTarget] = useState<{ matchId: string; userId: string; displayName: string } | null>(null);
  const [refundCoins, setRefundCoins] = useState(100);
  const [refundReason, setRefundReason] = useState("");
  const [refunding, setRefunding] = useState(false);

  const canRefund = role === "OWNER" || role === "SUPPORT";

  useEffect(() => {
    setFlaggedOnly(initialFlaggedOnly);
  }, [initialFlaggedOnly]);

  useEffect(() => {
    const t = setTimeout(() => {
      setDebouncedQ(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(t);
  }, [search]);

  const load = useCallback(async (isCancelled?: () => boolean) => {
    setError("");
    try {
      const qs = new URLSearchParams({ page: String(page), limit: "20", sortBy, sortDir: "desc" });
      if (debouncedQ) qs.set("q", debouncedQ);
      if (mode !== "ALL") qs.set("mode", mode);
      if (format !== "ALL") qs.set("format", format);
      if (flaggedOnly) qs.set("flaggedOnly", "true");
      const res = await adminRequest<Paginated<MatchRow>>(`/v1/admin/matches?${qs.toString()}`);
      if (isCancelled?.()) return;
      setData(res);
    } catch (err) {
      if (isCancelled?.()) return;
      setError(err instanceof Error ? err.message : "Unable to load match history.");
    } finally {
      if (!isCancelled?.()) setLoading(false);
    }
  }, [debouncedQ, mode, format, flaggedOnly, sortBy, page]);

  useEffect(() => {
    let cancelled = false;
    void load(() => cancelled);
    return () => {
      cancelled = true;
    };
  }, [load, refreshSignal]);

  async function submitRefund() {
    if (!refundTarget || refundReason.trim().length < 4) return;
    setRefunding(true);
    try {
      await adminRequest(`/v1/admin/matches/${encodeURIComponent(refundTarget.matchId)}/refund`, {
        method: "POST",
        body: {
          userId: refundTarget.userId,
          amountCoins: Number(refundCoins),
          reason: refundReason.trim(),
        },
      });
      onToast("success", `Refunded ${formatNum(refundCoins)} coins to ${refundTarget.displayName}.`);
      setRefundTarget(null);
      setRefundReason("");
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Refund failed.");
    } finally {
      setRefunding(false);
    }
  }

  function resetFilters() {
    setSearch("");
    setDebouncedQ("");
    setMode("ALL");
    setFormat("ALL");
    setFlaggedOnly(false);
    setPage(1);
  }

  if (error) return <ErrorCard message={error} onRetry={() => void load()} />;

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Match History</h2>
          <p className="cc-page-sub">Search settled games, inspect shot counts & ELO shifts, and resolve match disputes.</p>
        </div>
      </div>

      <div className="cc-card">
        <div className="cc-toolbar">
          <div className="cc-search-box">
            <IconSearch size={15} />
            <input
              className="cc-input"
              placeholder="Search Match ID, Room Code, or player..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>
          <select className="cc-select" style={{ width: 155 }} value={mode} onChange={(e) => { setMode(e.target.value); setPage(1); }}>
            <option value="ALL">All Modes</option>
            <option value="classic_queen">Classic Queen</option>
            <option value="disc_pool">Disc Pool</option>
            <option value="freestyle">Freestyle</option>
          </select>
          <select className="cc-select" style={{ width: 125 }} value={format} onChange={(e) => { setFormat(e.target.value); setPage(1); }}>
            <option value="ALL">All Formats</option>
            <option value="1v1">1v1</option>
            <option value="2v2">2v2</option>
            <option value="3p">3-Player</option>
          </select>
          <select className="cc-select" style={{ width: 145 }} value={sortBy} onChange={(e) => setSortBy(e.target.value)}>
            <option value="startedAt">Newest First</option>
            <option value="totalShots">Most Shots</option>
          </select>
          <label style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 13, cursor: "pointer" }}>
            <input type="checkbox" checked={flaggedOnly} onChange={(e) => { setFlaggedOnly(e.target.checked); setPage(1); }} />
            <span>Flagged (&lt; 3 shots)</span>
          </label>
          {(debouncedQ || mode !== "ALL" || format !== "ALL" || flaggedOnly) ? (
            <button type="button" className="cc-btn cc-btn-sm cc-btn-ghost" onClick={resetFilters}>Clear filters</button>
          ) : null}
        </div>

        {loading && !data ? (
          <SkeletonRows rows={6} cols={6} />
        ) : !data || data.items.length === 0 ? (
          <EmptyState
            title="No matching games found"
            description={debouncedQ || mode !== "ALL" || flaggedOnly ? "Try clearing your search or filters." : "Settled online matches will appear here automatically."}
            actionLabel={debouncedQ || mode !== "ALL" || flaggedOnly ? "Clear filters" : undefined}
            onAction={debouncedQ || mode !== "ALL" || flaggedOnly ? resetFilters : undefined}
          />
        ) : (
          <>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Match / Room</th>
                    <th>Mode & Format</th>
                    <th>Players</th>
                    <th className="right">Shots</th>
                    <th>Status</th>
                    <th>Played</th>
                    <th className="right">Inspect</th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((m) => (
                    <tr key={m.matchId}>
                      <td>
                        <button type="button" className="cc-link-btn mono" onClick={() => setSelectedMatch(m)}>
                          {m.matchId.slice(0, 8)}
                        </button>
                        <div className="cc-cell-sub mono">{m.roomCode ?? "Ranked Club"}</div>
                      </td>
                      <td>
                        <div className="cc-cell-primary" style={{ textTransform: "capitalize" }}>{m.mode.replace("_", " ")}</div>
                        <div className="cc-cell-sub">{m.format.toUpperCase()}</div>
                      </td>
                      <td>
                        {m.participants.map((p) => p.displayName).join(" vs ") || "—"}
                      </td>
                      <td className="right mono">{m.totalShots}</td>
                      <td>
                        {m.flagged ? (
                          <StatusBadge tone="warning" label="Short / Flagged" />
                        ) : (
                          <StatusBadge tone="success" label="Settled" />
                        )}
                      </td>
                      <td style={{ whiteSpace: "nowrap" }}>
                        <div className="cc-cell-primary mono" style={{ fontSize: 12 }}>
                          {formatDateTime(m.startedAt)}
                        </div>
                        <div className="cc-cell-sub mono">{formatRelativeTime(m.startedAt, nowMs)}</div>
                      </td>
                      <td className="right">
                        <button type="button" className="cc-btn cc-btn-sm" onClick={() => setSelectedMatch(m)}>
                          Details
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <PaginationBar
              page={data.page}
              limit={data.limit}
              total={data.total}
              totalPages={data.totalPages}
              onPageChange={setPage}
            />
          </>
        )}
      </div>

      {selectedMatch ? (
        <SlideDrawer
          title={`Match ${selectedMatch.matchId.slice(0, 8)}`}
          subtitle={`${selectedMatch.mode.replace("_", " ")} · ${selectedMatch.format.toUpperCase()} · ${formatDateTime(selectedMatch.startedAt)}`}
          onClose={() => setSelectedMatch(null)}
        >
          <div className="cc-form-grid-3">
            <div className="cc-kpi-card">
              <span className="cc-label">Total Shots</span>
              <strong className="mono">{selectedMatch.totalShots}</strong>
            </div>
            <div className="cc-kpi-card">
              <span className="cc-label">Duration</span>
              <strong className="mono">{selectedMatch.durationSec}s</strong>
            </div>
            <div className="cc-kpi-card">
              <span className="cc-label">Winner</span>
              <strong className="mono">Team {selectedMatch.winnerTeam + 1}</strong>
            </div>
          </div>

          <div className="cc-card">
            <div className="cc-card-head"><h4 className="cc-card-title">Participants & Outcome</h4></div>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Player</th>
                    <th>Result</th>
                    <th className="right">Pockets</th>
                    <th className="right">ELO</th>
                    {canRefund ? <th className="right">Dispute</th> : null}
                  </tr>
                </thead>
                <tbody>
                  {selectedMatch.participants.map((p) => (
                    <tr key={p.userId}>
                      <td>
                        <button
                          type="button"
                          className="cc-link-btn"
                          onClick={() => {
                            setSelectedMatch(null);
                            onOpenPlayer(p.userId);
                          }}
                        >
                          {p.displayName}
                        </button>
                        <div className="cc-cell-sub">Seat {p.seat + 1} · Team {p.team + 1}</div>
                      </td>
                      <td>
                        <StatusBadge tone={p.won ? "success" : "neutral"} label={p.won ? "Winner" : "Lost"} />
                      </td>
                      <td className="right mono">
                        {p.pocketsCount}{p.queenCovered ? " + Queen" : ""}
                      </td>
                      <td className="right mono" style={{ color: p.eloDelta >= 0 ? "var(--brand)" : "var(--danger)" }}>
                        {p.eloDelta >= 0 ? `+${p.eloDelta}` : p.eloDelta}
                      </td>
                      {canRefund ? (
                        <td className="right">
                          <button
                            type="button"
                            className="cc-btn cc-btn-sm"
                            onClick={() =>
                              setRefundTarget({
                                matchId: selectedMatch.matchId,
                                userId: p.userId,
                                displayName: p.displayName,
                              })
                            }
                          >
                            Refund
                          </button>
                        </td>
                      ) : null}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="cc-card">
            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 6, fontSize: 12.5 }}>
              <div><strong>Match ID:</strong> <span className="mono">{selectedMatch.matchId}</span></div>
              <div><strong>Match Seed:</strong> <span className="mono">{selectedMatch.matchSeed}</span></div>
              <div><strong>Final Board Checksum:</strong> <span className="mono">{selectedMatch.finalStateHash}</span></div>
            </div>
          </div>
        </SlideDrawer>
      ) : null}

      {refundTarget ? (
        <Modal
          title="Refund Match Entry Coins"
          subtitle={`Credit coins to ${refundTarget.displayName} for match ${refundTarget.matchId.slice(0, 8)}`}
          onClose={() => setRefundTarget(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setRefundTarget(null)}>Cancel</button>
              <button
                type="button"
                className="cc-btn cc-btn-primary"
                disabled={refunding || refundReason.trim().length < 4}
                onClick={submitRefund}
              >
                {refunding ? "Refunding..." : "Confirm Refund"}
              </button>
            </>
          }
        >
          <div className="cc-field">
            <label className="cc-label" htmlFor="refund-amount">Coins to Refund</label>
            <input
              id="refund-amount"
              type="number"
              min={1}
              max={500000}
              className="cc-input mono"
              value={refundCoins}
              onChange={(e) => setRefundCoins(Number(e.target.value))}
            />
          </div>
          <div className="cc-field">
            <label className="cc-label" htmlFor="refund-reason">Reason (required)</label>
            <input
              id="refund-reason"
              className="cc-input"
              placeholder="e.g., Disconnect dispute verified"
              value={refundReason}
              onChange={(e) => setRefundReason(e.target.value)}
            />
          </div>
        </Modal>
      ) : null}
    </>
  );
};
