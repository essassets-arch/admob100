import React, { useCallback, useEffect, useState } from "react";
import { apiFetch } from "../api";
import type { GlobalBanItem, LiveTablesResponse } from "../types";

interface Props {
  mode: "live-tables" | "anti-cheat";
  activeGameId: string | null;
  onOpenGame: (gameId: string, route: "bible" | "admob" | "chat") => void;
  onNotify: (msg: string) => void;
  onMutated: () => void;
}

export const LiveTablesAndAntiCheatView: React.FC<Props> = ({
  mode,
  activeGameId,
  onOpenGame,
  onNotify,
  onMutated,
}) => {
  const [liveData, setLiveData] = useState<LiveTablesResponse | null>(null);
  const [bans, setBans] = useState<GlobalBanItem[]>([]);
  const [activeOnly, setActiveOnly] = useState(true);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Create Global Ban modal
  const [banModalOpen, setBanModalOpen] = useState(false);
  const [targetType, setTargetType] = useState<"USER" | "DEVICE" | "IP_HASH">("USER");
  const [targetValue, setTargetValue] = useState("");
  const [banReason, setBanReason] = useState("");
  const [submitting, setSubmitting] = useState(false);

  // Revoke confirmation modal
  const [revokingBan, setRevokingBan] = useState<GlobalBanItem | null>(null);
  const [revokeReason, setRevokeReason] = useState("Appeal reviewed and cleared by ESS Risk Operations");

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      if (mode === "live-tables") {
        const qs = activeGameId ? `?gameId=${encodeURIComponent(activeGameId)}` : "";
        const res = await apiFetch<LiveTablesResponse>(`/v1/admin/live-tables${qs}`);
        setLiveData(res);
      } else {
        const res = await apiFetch<{ items: GlobalBanItem[] }>(
          `/v1/admin/bans?activeOnly=${activeOnly ? "true" : "false"}&limit=50`,
        );
        setBans(res.items);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed to load telemetry");
    } finally {
      setLoading(false);
    }
  }, [mode, activeGameId, activeOnly]);

  useEffect(() => {
    void load();
  }, [load]);

  async function submitCreateBan(e: React.FormEvent) {
    e.preventDefault();
    if (!targetValue.trim() || banReason.trim().length < 4) return;
    setSubmitting(true);
    try {
      await apiFetch("/v1/admin/bans", {
        method: "POST",
        body: JSON.stringify({
          targetType,
          targetValue: targetValue.trim(),
          reason: banReason.trim(),
        }),
      });
      onNotify(`Global ${targetType} ban enforced across all 100 ESS games.`);
      setBanModalOpen(false);
      setTargetValue("");
      setBanReason("");
      await load();
      onMutated();
    } catch (err) {
      onNotify(err instanceof Error ? err.message : "Failed to create ban");
    } finally {
      setSubmitting(false);
    }
  }

  async function submitRevokeBan() {
    if (!revokingBan) return;
    setSubmitting(true);
    try {
      await apiFetch(`/v1/admin/bans/${revokingBan.id}/revoke`, {
        method: "POST",
        body: JSON.stringify({ reason: revokeReason.trim() || "Revoked by operator" }),
      });
      onNotify(`Revoked global ban for ${revokingBan.targetValue}`);
      setRevokingBan(null);
      await load();
      onMutated();
    } catch (err) {
      onNotify(err instanceof Error ? err.message : "Failed to revoke ban");
    } finally {
      setSubmitting(false);
    }
  }

  if (mode === "live-tables") {
    return (
      <div>
        <div className="card-head">
          <div>
            <h2 style={{ fontSize: 22, fontWeight: 900 }}>Live Tables &amp; Isolated Real-Time ECS Game Pods</h2>
            <div className="card-sub">
              Real-time 1v1, 2v2 Pairs, and Private Room telemetry reported via signed internal heartbeats (`X-ESS-Internal-Key`).
            </div>
          </div>
          <button type="button" className="btn btn-primary btn-sm" onClick={() => void load()}>
            Refresh Pods
          </button>
        </div>

        {error && (
          <div className="card" style={{ borderColor: "var(--crimson)", marginBottom: 16 }}>
            <div style={{ color: "var(--crimson)", fontWeight: 700, marginBottom: 8 }}>{error}</div>
            <button type="button" className="btn btn-outline btn-sm" onClick={() => void load()}>Retry</button>
          </div>
        )}

        {loading && !liveData ? (
          <div className="card">Loading real-time pod telemetry...</div>
        ) : liveData && (
          <>
            <div className="kpi-row" style={{ gridTemplateColumns: "repeat(auto-fit, minmax(170px, 1fr))" }}>
              <div className="kpi-card" style={{ cursor: "default" }}>
                <div className="kpi-label">Healthy Isolated Pods</div>
                <div className="kpi-val" style={{ color: "var(--emerald)" }}>
                  {liveData.summary.healthyPods}/{liveData.summary.totalPods}
                </div>
                <div className="kpi-hint">Zero shared runtime blast radius</div>
              </div>
              <div className="kpi-card" style={{ cursor: "default" }}>
                <div className="kpi-label">Total Live CCU</div>
                <div className="kpi-val" style={{ color: "var(--cobalt)" }}>{liveData.summary.totalCcu}</div>
                <div className="kpi-hint">Active WebSocket sessions</div>
              </div>
              <div className="kpi-card" style={{ cursor: "default" }}>
                <div className="kpi-label">Active Match Tables</div>
                <div className="kpi-val">{liveData.summary.totalActiveTables}</div>
                <div className="kpi-hint">1v1 + 2v2 + Private Rooms</div>
              </div>
              <div className="kpi-card" style={{ cursor: "default" }}>
                <div className="kpi-label">1v1 Ranked Tables</div>
                <div className="kpi-val" style={{ color: "var(--cobalt)" }}>{liveData.summary.total1v1Tables}</div>
                <div className="kpi-hint">Head-to-head real-time rooms</div>
              </div>
              <div className="kpi-card" style={{ cursor: "default" }}>
                <div className="kpi-label">2v2 Team Tables</div>
                <div className="kpi-val" style={{ color: "var(--emerald)" }}>{liveData.summary.total2v2Tables}</div>
                <div className="kpi-hint">4-player pairs &amp; relays</div>
              </div>
            </div>

            <div className="card">
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Game Pod</th>
                      <th>Status &amp; Heartbeat</th>
                      <th>Live CCU</th>
                      <th>1v1 / 2v2 / Private</th>
                      <th>Endpoints</th>
                      <th>Operator Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {liveData.pods.length === 0 ? (
                      <tr>
                        <td colSpan={6} style={{ textAlign: "center", padding: 28, color: "var(--ink-muted)" }}>
                          No real-time multiplayer pods match this game filter.
                        </td>
                      </tr>
                    ) : (
                      liveData.pods.map((pod) => (
                        <tr key={pod.gameId}>
                          <td>
                            <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
                              <span className="theme-swatch" style={{ background: pod.worldTheme.bgPrimary }} />
                              <div>
                                <strong>{pod.displayName}</strong>
                                <div className="card-sub font-mono">#{pod.registrySlot} · {pod.gameId}</div>
                              </div>
                            </div>
                          </td>
                          <td>
                            <span className={`pill ${pod.healthy ? "pill-green" : "pill-red"}`}>
                              {pod.healthy ? "HEALTHY" : "DEGRADED"}
                            </span>
                            <div className="card-sub font-mono">
                              {pod.heartbeatAgeSec !== null ? `${pod.heartbeatAgeSec}s ago` : "Awaiting heartbeat"}
                            </div>
                          </td>
                          <td className="font-mono" style={{ fontWeight: 800, fontSize: 15 }}>{pod.ccu}</td>
                          <td className="font-mono">
                            {pod.mode1v1Tables} · {pod.mode2v2Tables} · {pod.privateRooms}
                          </td>
                          <td className="font-mono" style={{ fontSize: 11 }}>
                            <div>Pod: {pod.podLocalUrl ?? "N/A"}</div>
                            {pod.webglLocalUrl && (
                              <a href={pod.webglLocalUrl} target="_blank" rel="noreferrer" style={{ color: "var(--cobalt)" }}>
                                Open WebGL Client →
                              </a>
                            )}
                          </td>
                          <td style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                            <button type="button" className="btn btn-primary btn-sm" onClick={() => onOpenGame(pod.gameId, "bible")}>
                              Bible
                            </button>
                            <button type="button" className="btn btn-outline btn-sm" onClick={() => onOpenGame(pod.gameId, "admob")}>
                              AdMob
                            </button>
                            <button type="button" className="btn btn-outline btn-sm" onClick={() => onOpenGame(pod.gameId, "chat")}>
                              Safety
                            </button>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          </>
        )}
      </div>
    );
  }

  return (
    <div>
      <div className="card-head">
        <div>
          <h2 style={{ fontSize: 22, fontWeight: 900 }}>Anti-Cheat &amp; Global Ban Enforcement (All 100 Games)</h2>
          <div className="card-sub">
            Enforced in &lt;5ms across every game pod via `/v1/internal/bans/check`. Every ban &amp; revoke writes an immutable audit trail.
          </div>
        </div>
        <div style={{ display: "flex", gap: 8 }}>
          <button
            type="button"
            className={`btn btn-sm ${activeOnly ? "btn-primary" : "btn-outline"}`}
            onClick={() => setActiveOnly((v) => !v)}
          >
            {activeOnly ? "Showing Active Bans" : "Showing All History"}
          </button>
          <button type="button" className="btn btn-danger btn-sm" onClick={() => setBanModalOpen(true)}>
            + Issue Global Ban
          </button>
        </div>
      </div>

      {error && (
        <div className="card" style={{ borderColor: "var(--crimson)", marginBottom: 16 }}>
          <div style={{ color: "var(--crimson)", fontWeight: 700, marginBottom: 8 }}>{error}</div>
          <button type="button" className="btn btn-outline btn-sm" onClick={() => void load()}>Retry</button>
        </div>
      )}

      <div className="card">
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Target Type</th>
                <th>Target Identifier</th>
                <th>Enforcement Reason</th>
                <th>Issued By</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={6} style={{ padding: 24 }}>Loading global ban ledger...</td></tr>
              ) : bans.length === 0 ? (
                <tr>
                  <td colSpan={6} style={{ textAlign: "center", padding: 32, color: "var(--ink-muted)" }}>
                    No {activeOnly ? "active" : "recorded"} global bans. Fair-play telemetry is clean.
                  </td>
                </tr>
              ) : (
                bans.map((b) => (
                  <tr key={b.id}>
                    <td><span className="pill pill-blue">{b.targetType}</span></td>
                    <td className="font-mono" style={{ fontWeight: 700 }}>{b.targetValue}</td>
                    <td>{b.reason}</td>
                    <td className="font-mono" style={{ fontSize: 12 }}>{b.bannedBy}</td>
                    <td>
                      <span className={`pill ${b.active ? "pill-red" : "pill-slate"}`}>
                        {b.active ? "ACTIVE BAN" : "REVOKED"}
                      </span>
                    </td>
                    <td>
                      {b.active ? (
                        <button
                          type="button"
                          className="btn btn-outline btn-sm"
                          onClick={() => {
                            setRevokingBan(b);
                            setRevokeReason("Appeal reviewed and cleared by ESS Risk Operations");
                          }}
                        >
                          Revoke Ban
                        </button>
                      ) : (
                        <span className="card-sub">Closed</span>
                      )}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {banModalOpen && (
        <div className="modal-backdrop" onClick={() => setBanModalOpen(false)}>
          <form className="modal" onSubmit={submitCreateBan} onClick={(e) => e.stopPropagation()}>
            <div className="card-head">
              <div>
                <div className="card-title">Issue Studio-Wide Global Ban</div>
                <div className="card-sub">Immediately blocks WebSocket &amp; Auth access across Carrom, Nonogram &amp; all 100 titles.</div>
              </div>
              <button type="button" className="btn btn-outline btn-sm" onClick={() => setBanModalOpen(false)}>Close</button>
            </div>

            <label className="field-label">Target Scope</label>
            <select
              className="input"
              value={targetType}
              onChange={(e) => setTargetType(e.target.value as "USER" | "DEVICE" | "IP_HASH")}
            >
              <option value="USER">USER (Player UUID)</option>
              <option value="DEVICE">DEVICE (Hardware / Install Key)</option>
              <option value="IP_HASH">IP_HASH (SHA-256 Edge IP)</option>
            </select>

            <label className="field-label" style={{ marginTop: 12 }}>Target Value</label>
            <input
              className="input font-mono"
              placeholder="e.g. player UUID or deviceKey"
              value={targetValue}
              onChange={(e) => setTargetValue(e.target.value)}
              required
            />

            <label className="field-label" style={{ marginTop: 12 }}>Mandatory Audit Reason</label>
            <input
              className="input"
              placeholder="e.g. Confirmed shot-velocity manipulation / repeated UPI scam"
              value={banReason}
              onChange={(e) => setBanReason(e.target.value)}
              minLength={4}
              required
            />

            <div style={{ display: "flex", gap: 10, justifyContent: "flex-end", marginTop: 18 }}>
              <button type="button" className="btn btn-outline" onClick={() => setBanModalOpen(false)}>Cancel</button>
              <button type="submit" className="btn btn-danger" disabled={submitting}>
                {submitting ? "Enforcing..." : "Confirm Global Ban"}
              </button>
            </div>
          </form>
        </div>
      )}

      {revokingBan && (
        <div className="modal-backdrop" onClick={() => setRevokingBan(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <div className="card-head">
              <div>
                <div className="card-title">Confirm Ban Revocation</div>
                <div className="card-sub font-mono">{revokingBan.targetType}: {revokingBan.targetValue}</div>
              </div>
              <button type="button" className="btn btn-outline btn-sm" onClick={() => setRevokingBan(null)}>Close</button>
            </div>
            <label className="field-label">Audit Reason for Revocation</label>
            <input className="input" value={revokeReason} onChange={(e) => setRevokeReason(e.target.value)} />
            <div style={{ display: "flex", gap: 10, justifyContent: "flex-end", marginTop: 18 }}>
              <button type="button" className="btn btn-outline" onClick={() => setRevokingBan(null)}>Cancel</button>
              <button type="button" className="btn btn-emerald" disabled={submitting} onClick={() => void submitRevokeBan()}>
                {submitting ? "Revoking..." : "Revoke Ban"}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
