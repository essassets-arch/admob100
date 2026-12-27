import React, { useCallback, useEffect, useMemo, useState } from "react";
import { adminRequest, formatDateTime, formatNum, formatRelativeTime } from "../api";
import { IconChevronLeft, IconSearch } from "../components/Icons";
import { EmptyState, ErrorCard, Modal, PaginationBar, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import { useLiveClock } from "../hooks/useLiveClock";
import type { AdminRole, ArmoryItem, NavPageId, Paginated, PlayerDetailPayload, PlayerRow, PlayersSummaryPayload } from "../types";

interface PlayersPageProps {
  role: AdminRole;
  selectedPlayerId: string | null;
  initialStatus?: string;
  refreshSignal: number;
  onlineUserIds?: string[];
  onSelectPlayer: (userId: string | null) => void;
  onNavigate?: (page: NavPageId, query?: Record<string, string>) => void;
  onToast: (kind: "success" | "error", msg: string) => void;
}

function escapeCsvCell(value: string | number | null | undefined): string {
  const raw = String(value ?? "");
  const safe = /^[=+\-@\t\r]/.test(raw) ? `'${raw}` : raw;
  return /[",\r\n]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe;
}

export const PlayersPage: React.FC<PlayersPageProps> = ({
  role,
  selectedPlayerId,
  initialStatus = "ALL",
  refreshSignal,
  onlineUserIds,
  onSelectPlayer,
  onNavigate,
  onToast,
}) => {
  const nowMs = useLiveClock(1000);
  const onlineSet = useMemo(() => new Set(onlineUserIds ?? []), [onlineUserIds]);
  const [search, setSearch] = useState("");
  const [debouncedQ, setDebouncedQ] = useState("");
  const [provider, setProvider] = useState("ALL");
  const [status, setStatus] = useState(initialStatus);
  const [activity, setActivity] = useState<"ALL" | "online" | "today" | "active24h">("ALL");
  const [country, setCountry] = useState("ALL");
  const [sortBy, setSortBy] = useState("createdAt");
  const [page, setPage] = useState(1);

  const [summary, setSummary] = useState<PlayersSummaryPayload | null>(null);
  const [list, setList] = useState<Paginated<PlayerRow> | null>(null);
  const [loadingList, setLoadingList] = useState(true);
  const [listErr, setListErr] = useState("");

  const [detail, setDetail] = useState<PlayerDetailPayload | null>(null);
  const [detailTab, setDetailTab] = useState<"overview" | "wallet" | "armory" | "progress" | "security">("overview");
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [detailErr, setDetailErr] = useState("");
  const [armoryCatalog, setArmoryCatalog] = useState<ArmoryItem[]>([]);

  // Modals
  const [walletModalOpen, setWalletModalOpen] = useState(false);
  const [wCurrency, setWCurrency] = useState<"coins" | "freezes" | "golden_keys">("coins");
  const [wDirection, setWDirection] = useState<"CREDIT" | "DEBIT">("CREDIT");
  const [wAmount, setWAmount] = useState(500);
  const [wReason, setWReason] = useState("");
  const [wSaving, setWSaving] = useState(false);

  const [cosmeticModalOpen, setCosmeticModalOpen] = useState(false);
  const [cosAction, setCosAction] = useState<"grant" | "trial_24h" | "revoke">("grant");
  const [cosId, setCosId] = useState("striker_obsidian_crown");
  const [cosReason, setCosReason] = useState("");
  const [cosSaving, setCosSaving] = useState(false);

  const [statusModalOpen, setStatusModalOpen] = useState(false);
  const [statusReason, setStatusReason] = useState("");
  const [statusSaving, setStatusSaving] = useState(false);

  const canWallet = role === "OWNER" || role === "SUPPORT";
  const canModerate = role === "OWNER" || role === "MODERATOR";
  const canForceLogout = role === "OWNER" || role === "SUPPORT" || role === "MODERATOR";

  useEffect(() => {
    setStatus(initialStatus);
  }, [initialStatus]);

  useEffect(() => {
    const t = setTimeout(() => {
      setDebouncedQ(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(t);
  }, [search]);

  const loadList = useCallback(async (isCancelled?: () => boolean) => {
    setListErr("");
    try {
      const qs = new URLSearchParams({ page: String(page), limit: "20", sortBy, sortDir: "desc" });
      if (debouncedQ) qs.set("q", debouncedQ);
      if (provider !== "ALL") qs.set("provider", provider);
      if (status !== "ALL") qs.set("status", status);
      if (activity !== "ALL") qs.set("activity", activity);
      if (country !== "ALL") qs.set("country", country);
      const [res, sumRes] = await Promise.all([
        adminRequest<Paginated<PlayerRow>>(`/v1/admin/players?${qs.toString()}`),
        adminRequest<PlayersSummaryPayload>("/v1/admin/players/summary").catch(() => null),
      ]);
      if (isCancelled?.()) return;
      setList(res);
      if (sumRes) setSummary(sumRes);
    } catch (err) {
      if (isCancelled?.()) return;
      setListErr(err instanceof Error ? err.message : "Unable to load players.");
    } finally {
      if (!isCancelled?.()) setLoadingList(false);
    }
  }, [debouncedQ, provider, status, activity, country, sortBy, page]);

  const loadDetail = useCallback(async () => {
    if (!selectedPlayerId) return;
    setLoadingDetail(true);
    setDetailErr("");
    try {
      const [det, arm] = await Promise.all([
        adminRequest<PlayerDetailPayload>(`/v1/admin/players/${encodeURIComponent(selectedPlayerId)}`),
        adminRequest<{ items: ArmoryItem[] }>("/v1/admin/armory").catch(() => ({ items: [] })),
      ]);
      setDetail(det);
      if (arm.items.length > 0) setArmoryCatalog(arm.items);
    } catch (err) {
      setDetailErr(err instanceof Error ? err.message : "Unable to load player profile.");
    } finally {
      setLoadingDetail(false);
    }
  }, [selectedPlayerId]);

  useEffect(() => {
    if (selectedPlayerId) {
      void loadDetail();
      return;
    }
    let cancelled = false;
    void loadList(() => cancelled);
    return () => {
      cancelled = true;
    };
  }, [selectedPlayerId, loadDetail, loadList, refreshSignal]);

  async function handleWalletAdjust() {
    if (!detail || wReason.trim().length < 4) return;
    setWSaving(true);
    try {
      await adminRequest(`/v1/admin/players/${encodeURIComponent(detail.player.userId)}/wallet`, {
        method: "POST",
        body: {
          currency: wCurrency,
          direction: wDirection,
          amount: Number(wAmount),
          reason: wReason.trim(),
        },
      });
      onToast("success", `${wDirection === "CREDIT" ? "Added" : "Deducted"} ${formatNum(wAmount)} ${wCurrency.replace("_", " ")}.`);
      setWalletModalOpen(false);
      setWReason("");
      await loadDetail();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Wallet update failed.");
    } finally {
      setWSaving(false);
    }
  }

  async function handleCosmeticAction() {
    if (!detail || cosReason.trim().length < 3) return;
    setCosSaving(true);
    try {
      await adminRequest(`/v1/admin/players/${encodeURIComponent(detail.player.userId)}/cosmetics`, {
        method: "POST",
        body: { action: cosAction, cosmeticId: cosId, reason: cosReason.trim() },
      });
      onToast("success", "Player Armory updated.");
      setCosmeticModalOpen(false);
      setCosReason("");
      await loadDetail();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update item.");
    } finally {
      setCosSaving(false);
    }
  }

  async function handleForceLogout() {
    if (!detail) return;
    try {
      await adminRequest(`/v1/admin/players/${encodeURIComponent(detail.player.userId)}/sessions/revoke`, {
        method: "POST",
        body: { reason: "Forced sign-out from player profile" },
      });
      onToast("success", `${detail.player.displayName} signed out from all devices.`);
      await loadDetail();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not force sign-out.");
    }
  }

  async function handleToggleStatus() {
    if (!detail || statusReason.trim().length < 4) return;
    setStatusSaving(true);
    const nextStatus = detail.player.status === "SUSPENDED" ? "ACTIVE" : "SUSPENDED";
    try {
      await adminRequest(`/v1/admin/players/${encodeURIComponent(detail.player.userId)}/status`, {
        method: "POST",
        body: { status: nextStatus, reason: statusReason.trim() },
      });
      onToast("success", nextStatus === "SUSPENDED" ? "Player suspended." : "Player account restored.");
      setStatusModalOpen(false);
      setStatusReason("");
      await loadDetail();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update player status.");
    } finally {
      setStatusSaving(false);
    }
  }

  // DETAIL VIEW (360 Player Profile)
  if (selectedPlayerId) {
    if (detailErr) return <ErrorCard message={detailErr} onRetry={loadDetail} />;
    if (loadingDetail || !detail) {
      return (
        <div className="cc-card">
          <div className="cc-card-body">
            <SkeletonRows rows={6} cols={4} />
          </div>
        </div>
      );
    }

    const p = detail.player;
    return (
      <>
        <div className="cc-page-head">
          <div>
            <button
              type="button"
              className="cc-btn cc-btn-sm cc-btn-ghost"
              style={{ paddingLeft: 0, marginBottom: 4 }}
              onClick={() => onSelectPlayer(null)}
            >
              <IconChevronLeft size={15} /> Back to Players
            </button>
            <div style={{ display: "flex", alignItems: "center", gap: 10, flexWrap: "wrap" }}>
              <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 23 }}>{p.displayName}</h2>
              <StatusBadge
                tone={p.status === "ACTIVE" ? "success" : p.status === "SUSPENDED" ? "danger" : "neutral"}
                label={p.status}
              />
              <StatusBadge
                tone={p.primaryProvider === "unregistered" ? "neutral" : "success"}
                label={p.primaryProvider === "unregistered" ? "UNREGISTERED" : "REGISTERED"}
              />
              <StatusBadge tone="info" label={p.primaryProvider.toUpperCase()} />
            </div>
            <p className="cc-page-sub mono" style={{ fontSize: 12 }}>
              ID: {p.userId} · {p.countryCode} · Joined {formatDateTime(p.createdAt)}
            </p>
          </div>
          <div className="cc-actions-row">
            {canWallet ? (
              <button type="button" className="cc-btn cc-btn-primary" onClick={() => setWalletModalOpen(true)}>
                Adjust Wallet
              </button>
            ) : null}
            {canModerate ? (
              <button
                type="button"
                className={`cc-btn ${p.status === "SUSPENDED" ? "" : "cc-btn-soft-danger"}`}
                onClick={() => setStatusModalOpen(true)}
              >
                {p.status === "SUSPENDED" ? "Restore Account" : "Suspend Player"}
              </button>
            ) : null}
          </div>
        </div>

        <div className="cc-kpi-grid">
          <div className="cc-kpi-card">
            <div className="cc-kpi-top"><span>Coins Balance</span></div>
            <div className="cc-kpi-val">{formatNum(p.coins)}</div>
            <div className="cc-kpi-foot"><span>{formatNum(p.goldenKeys)} Golden Keys · {p.freezes} Shields</span></div>
          </div>
          <div className="cc-kpi-card">
            <div className="cc-kpi-top"><span>Level & ELO</span></div>
            <div className="cc-kpi-val">Lv.{p.playerLevel} · {formatNum(p.eloRating)}</div>
            <div className="cc-kpi-foot"><span>{formatNum(p.playerXp)} XP total</span></div>
          </div>
          <div className="cc-kpi-card">
            <div className="cc-kpi-top"><span>Match Record</span></div>
            <div className="cc-kpi-val">{p.winRatePct}% Win</div>
            <div className="cc-kpi-foot"><span>{formatNum(p.totalWins)}W / {formatNum(p.totalMatches)} Matches</span></div>
          </div>
          <div className="cc-kpi-card">
            <div className="cc-kpi-top"><span>Streaks & Queens</span></div>
            <div className="cc-kpi-val">{p.winStreak} Streak</div>
            <div className="cc-kpi-foot"><span>Best {p.bestWinStreak} · {p.queensCovered} Queens Covered</span></div>
          </div>
        </div>

        <div className="cc-tabs">
          {[
            { id: "overview", label: "Overview" },
            { id: "wallet", label: "Wallet & Coins" },
            { id: "armory", label: "Armory & Trials" },
            { id: "progress", label: "Game Progress" },
            { id: "security", label: "Account & Security" },
          ].map((t) => (
            <button
              key={t.id}
              type="button"
              className={`cc-tab ${detailTab === t.id ? "active" : ""}`}
              onClick={() => setDetailTab(t.id as typeof detailTab)}
            >
              {t.label}
            </button>
          ))}
        </div>

        {detailTab === "overview" ? (
          <div className="cc-split-50-50">
            <div className="cc-card">
              <div className="cc-card-head"><h3 className="cc-card-title">Linked Sign-In Accounts</h3></div>
              <div className="cc-table-wrap">
                <table className="cc-table">
                  <thead>
                    <tr>
                      <th>Method</th>
                      <th>Email</th>
                      <th>Connected</th>
                    </tr>
                  </thead>
                  <tbody>
                    {detail.identities.map((id, i) => (
                      <tr key={i}>
                        <td style={{ fontWeight: 600, textTransform: "capitalize" }}>{id.provider}</td>
                        <td className="mono">{id.emailMasked ?? "—"}</td>
                        <td className="mono" style={{ fontSize: 12 }}>{formatDateTime(id.createdAt)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="cc-card">
              <div className="cc-card-head"><h3 className="cc-card-title">Recent Matches</h3></div>
              {detail.recentMatches.length === 0 ? (
                <EmptyState title="No online matches yet" description="Settled matches for this player will appear here." />
              ) : (
                <div className="cc-table-wrap">
                  <table className="cc-table">
                    <thead>
                      <tr>
                        <th>Mode</th>
                        <th>Result</th>
                        <th className="right">Pockets</th>
                        <th className="right">ELO</th>
                      </tr>
                    </thead>
                    <tbody>
                      {detail.recentMatches.map((m) => (
                        <tr key={m.matchId}>
                          <td>{m.mode.replace("_", " ")} ({m.format})</td>
                          <td><StatusBadge tone={m.won ? "success" : "neutral"} label={m.won ? "Win" : "Loss"} /></td>
                          <td className="right mono">{m.pocketsCount}{m.queenCovered ? " + Q" : ""}</td>
                          <td className="right mono" style={{ color: m.eloDelta >= 0 ? "var(--brand)" : "var(--danger)" }}>
                            {m.eloDelta >= 0 ? `+${m.eloDelta}` : m.eloDelta}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>
        ) : null}

        {detailTab === "wallet" ? (
          <div className="cc-card">
            <div className="cc-card-head">
              <div>
                <h3 className="cc-card-title">Recent Coin & Shield History</h3>
                <p className="cc-card-sub">Latest 50 transactions for {p.displayName}</p>
              </div>
              {canWallet ? (
                <button type="button" className="cc-btn cc-btn-primary cc-btn-sm" onClick={() => setWalletModalOpen(true)}>
                  Add / Deduct Coins
                </button>
              ) : null}
            </div>
            {detail.recentLedger.length === 0 ? (
              <EmptyState title="No transactions recorded" description="Coin earnings and match stakes appear here." />
            ) : (
              <div className="cc-table-wrap">
                <table className="cc-table">
                  <thead>
                    <tr>
                      <th>Time</th>
                      <th>Currency</th>
                      <th>Reason</th>
                      <th className="right">Change</th>
                    </tr>
                  </thead>
                  <tbody>
                    {detail.recentLedger.map((l) => (
                      <tr key={l.id}>
                        <td className="mono" style={{ fontSize: 12 }}>{formatDateTime(l.createdAt)}</td>
                        <td style={{ textTransform: "capitalize" }}>{l.currency}</td>
                        <td>{l.reason}</td>
                        <td className="right mono" style={{ fontWeight: 700, color: l.deltaAmount >= 0 ? "var(--brand)" : "var(--danger)" }}>
                          {l.deltaAmount >= 0 ? `+${formatNum(l.deltaAmount)}` : formatNum(l.deltaAmount)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ) : null}

        {detailTab === "armory" ? (
          <div className="cc-card">
            <div className="cc-card-head">
              <div>
                <h3 className="cc-card-title">Owned Armory & Active 24H Trials</h3>
                <p className="cc-card-sub">
                  Equipped: {p.equippedStrikerId} · {p.equippedBoardId} · {p.equippedPuckId}
                </p>
              </div>
              {canWallet ? (
                <button type="button" className="cc-btn cc-btn-primary cc-btn-sm" onClick={() => setCosmeticModalOpen(true)}>
                  Grant / Revoke Item
                </button>
              ) : null}
            </div>
            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 14 }}>
              <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                {detail.cosmetics.owned.map((c) => (
                  <StatusBadge key={c.cosmeticId} tone="success" label={`${c.cosmeticId} (${c.category})`} />
                ))}
              </div>
              {detail.cosmetics.trials.length > 0 ? (
                <div>
                  <div className="cc-label" style={{ marginBottom: 6 }}>Active 24H Trials</div>
                  <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                    {detail.cosmetics.trials.map((t) => (
                      <StatusBadge key={t.cosmeticId} tone="warning" label={`${t.cosmeticId} · ends ${formatDateTime(t.expiresAt)}`} />
                    ))}
                  </div>
                </div>
              ) : null}
            </div>
          </div>
        ) : null}

        {detailTab === "progress" ? (
          <div className="cc-split-50-50">
            <div className="cc-card">
              <div className="cc-card-head"><h3 className="cc-card-title">Trick Shots Cleared ({detail.progress.trickShots.length}/20)</h3></div>
              {detail.progress.trickShots.length === 0 ? (
                <EmptyState title="No Trick Shots completed yet" description="Completed Trick Shot levels and stars appear here." />
              ) : (
                <div className="cc-table-wrap">
                  <table className="cc-table">
                    <thead>
                      <tr><th>Level</th><th className="right">Stars</th><th className="right">Best Shots</th></tr>
                    </thead>
                    <tbody>
                      {detail.progress.trickShots.map((ts) => (
                        <tr key={ts.levelId}>
                          <td className="mono">Level #{ts.levelId}</td>
                          <td className="right mono">{ts.stars} / 3</td>
                          <td className="right mono">{ts.bestShots}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            <div className="cc-card">
              <div className="cc-card-head"><h3 className="cc-card-title">Daily Retention & Win Chests</h3></div>
              <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                <div>7-Day Streak Progress: <strong className="mono">Day {p.dailyStreakDay}</strong> (Last claim: {p.lastDailyClaimUtc ?? "Never"})</div>
                <div>Lucky Wheel Spins Today: <strong className="mono">{detail.progress.dailySpinsToday}</strong></div>
                <div>Win Chests Recorded: <strong className="mono">{detail.progress.winChests.length}</strong></div>
                {detail.progress.dailyMissions.length > 0 ? (
                  <div style={{ marginTop: 6 }}>
                    <div className="cc-label" style={{ marginBottom: 6 }}>Today&apos;s Quests</div>
                    {detail.progress.dailyMissions.map((m) => (
                      <div key={m.id} style={{ display: "flex", justifyContent: "space-between", padding: "6px 0", borderBottom: "1px solid var(--border-subtle)" }}>
                        <span>{m.title}</span>
                        <span className="mono">{m.progress}/{m.target} {m.claimed ? "(Claimed)" : ""}</span>
                      </div>
                    ))}
                  </div>
                ) : null}
              </div>
            </div>
          </div>
        ) : null}

        {detailTab === "security" ? (
          <div className="cc-card">
            <div className="cc-card-head"><h3 className="cc-card-title">Account & Session Controls</h3></div>
            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 14 }}>
              <div>Active Device Sessions: <strong className="mono">{p.activeRefreshTokenCount}</strong></div>
              <div>Account Status: <StatusBadge tone={p.status === "ACTIVE" ? "success" : "danger"} label={p.status} /></div>
              <div className="cc-actions-row">
                {canForceLogout ? (
                  <button type="button" className="cc-btn" onClick={handleForceLogout}>
                    Force Sign-Out All Devices
                  </button>
                ) : null}
                {canModerate ? (
                  <button
                    type="button"
                    className={`cc-btn ${p.status === "SUSPENDED" ? "cc-btn-primary" : "cc-btn-danger"}`}
                    onClick={() => setStatusModalOpen(true)}
                  >
                    {p.status === "SUSPENDED" ? "Restore Account" : "Suspend Account"}
                  </button>
                ) : null}
              </div>
            </div>
          </div>
        ) : null}

        {walletModalOpen ? (
          <Modal
            title="Adjust Player Wallet"
            subtitle={`Applies immediately to ${p.displayName} and writes a permanent audit log entry.`}
            onClose={() => setWalletModalOpen(false)}
            footer={
              <>
                <button type="button" className="cc-btn" onClick={() => setWalletModalOpen(false)}>Cancel</button>
                <button
                  type="button"
                  className="cc-btn cc-btn-primary"
                  disabled={wSaving || wReason.trim().length < 4}
                  onClick={handleWalletAdjust}
                >
                  {wSaving ? "Applying..." : "Apply Adjustment"}
                </button>
              </>
            }
          >
            <div className="cc-form-grid-2">
              <div className="cc-field">
                <label className="cc-label">Currency</label>
                <select className="cc-select" value={wCurrency} onChange={(e) => setWCurrency(e.target.value as typeof wCurrency)}>
                  <option value="coins">Club Coins</option>
                  <option value="golden_keys">Golden Keys</option>
                  <option value="freezes">Streak Shields</option>
                </select>
              </div>
              <div className="cc-field">
                <label className="cc-label">Action</label>
                <select className="cc-select" value={wDirection} onChange={(e) => setWDirection(e.target.value as typeof wDirection)}>
                  <option value="CREDIT">Add (+)</option>
                  <option value="DEBIT">Deduct (-)</option>
                </select>
              </div>
            </div>
            <div className="cc-field">
              <label className="cc-label">Amount</label>
              <input type="number" min={1} max={1000000} className="cc-input mono" value={wAmount} onChange={(e) => setWAmount(Number(e.target.value))} />
            </div>
            <div className="cc-field">
              <label className="cc-label">Reason (required)</label>
              <input className="cc-input" placeholder="e.g., Support compensation for match disconnect" value={wReason} onChange={(e) => setWReason(e.target.value)} />
            </div>
          </Modal>
        ) : null}

        {cosmeticModalOpen ? (
          <Modal
            title="Manage Player Armory Item"
            subtitle={`Grant, start a 24H trial, or revoke an item for ${p.displayName}`}
            onClose={() => setCosmeticModalOpen(false)}
            footer={
              <>
                <button type="button" className="cc-btn" onClick={() => setCosmeticModalOpen(false)}>Cancel</button>
                <button
                  type="button"
                  className="cc-btn cc-btn-primary"
                  disabled={cosSaving || cosReason.trim().length < 3}
                  onClick={handleCosmeticAction}
                >
                  {cosSaving ? "Saving..." : "Save Change"}
                </button>
              </>
            }
          >
            <div className="cc-form-grid-2">
              <div className="cc-field">
                <label className="cc-label">Action</label>
                <select className="cc-select" value={cosAction} onChange={(e) => setCosAction(e.target.value as typeof cosAction)}>
                  <option value="grant">Grant Permanently</option>
                  <option value="trial_24h">Start 24H Trial</option>
                  <option value="revoke">Revoke Item</option>
                </select>
              </div>
              <div className="cc-field">
                <label className="cc-label">Armory Item</label>
                <select className="cc-select" value={cosId} onChange={(e) => setCosId(e.target.value)}>
                  {armoryCatalog.map((item) => (
                    <option key={item.id} value={item.id}>{item.name} ({item.category})</option>
                  ))}
                </select>
              </div>
            </div>
            <div className="cc-field">
              <label className="cc-label">Reason (required)</label>
              <input className="cc-input" placeholder="e.g., Contest reward or support fix" value={cosReason} onChange={(e) => setCosReason(e.target.value)} />
            </div>
          </Modal>
        ) : null}

        {statusModalOpen ? (
          <Modal
            title={p.status === "SUSPENDED" ? `Restore ${p.displayName}?` : `Suspend ${p.displayName}?`}
            subtitle={p.status === "SUSPENDED" ? "The player will be allowed to sign in and join matches again." : "Active sessions will be disconnected immediately."}
            onClose={() => setStatusModalOpen(false)}
            footer={
              <>
                <button type="button" className="cc-btn" onClick={() => setStatusModalOpen(false)}>Cancel</button>
                <button
                  type="button"
                  className={`cc-btn ${p.status === "SUSPENDED" ? "cc-btn-primary" : "cc-btn-danger"}`}
                  disabled={statusSaving || statusReason.trim().length < 4}
                  onClick={handleToggleStatus}
                >
                  {statusSaving ? "Updating..." : p.status === "SUSPENDED" ? "Confirm Restore" : "Confirm Suspension"}
                </button>
              </>
            }
          >
            <div className="cc-field">
              <label className="cc-label">Reason (required)</label>
              <input className="cc-input" placeholder="Enter reason for audit trail..." value={statusReason} onChange={(e) => setStatusReason(e.target.value)} />
            </div>
          </Modal>
        ) : null}
      </>
    );
  }

  // DIRECTORY LIST VIEW
  if (listErr) return <ErrorCard message={listErr} onRetry={() => void loadList()} />;

  const liveOnlineCount = onlineUserIds ? onlineUserIds.length : (summary?.onlineNow ?? 0);
  const hasActiveFilters = Boolean(
    debouncedQ || provider !== "ALL" || status !== "ALL" || activity !== "ALL" || country !== "ALL"
  );

  function clearAllFilters() {
    setSearch("");
    setDebouncedQ("");
    setProvider("ALL");
    setStatus("ALL");
    setActivity("ALL");
    setCountry("ALL");
    setSortBy("createdAt");
    setPage(1);
  }

  function handleExportCsv() {
    if (!list || list.items.length === 0) {
      onToast("error", "No players in current view to export.");
      return;
    }
    const headers = [
      "Player ID",
      "Display Name",
      "Country",
      "Registration",
      "Sign-In Method",
      "Email",
      "Level",
      "ELO",
      "Coins",
      "Matches",
      "Win Rate %",
      "Status",
      "Joined",
      "Last Active",
    ];
    const rows = list.items.map((u) => [
      u.userId,
      u.displayName,
      u.countryCode,
      u.primaryProvider === "unregistered" ? "Unregistered" : "Registered",
      u.primaryProvider,
      u.emailMasked ?? "",
      u.playerLevel,
      u.eloRating,
      u.coins,
      u.totalMatches,
      u.winRatePct,
      u.status,
      u.createdAt,
      u.updatedAt,
    ]);
    const csv = [headers, ...rows].map((row) => row.map(escapeCsvCell).join(",")).join("\r\n");
    const blob = new Blob([csv], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `carrom-players-page-${list.page}.csv`;
    a.click();
    URL.revokeObjectURL(url);
    onToast("success", `Exported ${list.items.length} players from page ${list.page}.`);
  }

  const registeredPct =
    summary && summary.totalPlayers > 0
      ? Math.round((summary.registeredPlayers / summary.totalPlayers) * 100)
      : 0;
  const unregisteredCount = summary?.unregisteredPlayers ?? 0;
  const unregisteredPct =
    summary && summary.totalPlayers > 0
      ? Math.round((unregisteredCount / summary.totalPlayers) * 100)
      : 0;
  const socialCount = summary?.socialLinkedPlayers ?? (summary ? summary.providerSplit.google + summary.providerSplit.apple + summary.providerSplit.facebook + summary.providerSplit.snapchat : 0);
  const topRegionSummary = summary?.topCountries?.length
    ? summary.topCountries
        .slice(0, 3)
        .map((c) => `${c.countryCode} (${formatNum(c.count)})`)
        .join(" · ")
    : "All regions";

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Players Directory</h2>
          <p className="cc-page-sub">Search accounts, check sign-in methods, inspect coin balances, and open full 360° profiles.</p>
        </div>
        <div className="cc-actions-row">
          <button
            type="button"
            className="cc-btn cc-btn-sm"
            disabled={!list || list.items.length === 0}
            onClick={handleExportCsv}
          >
            Export Page CSV
          </button>
        </div>
      </div>

      {/* Top Clickable KPI Cards */}
      <div className="cc-kpi-grid-3">
        {loadingList && !summary ? (
          Array.from({ length: 6 }).map((_, i) => (
            <div key={i} className="cc-kpi-card">
              <div className="cc-skeleton" style={{ width: "52%" }} />
              <div className="cc-skeleton" style={{ height: 28, width: "60%" }} />
              <div className="cc-skeleton" style={{ width: "78%" }} />
            </div>
          ))
        ) : summary ? (
          <>
            <button
              type="button"
              className={`cc-kpi-card ${!hasActiveFilters ? "active" : ""}`}
              onClick={clearAllFilters}
            >
              <div className="cc-kpi-top">
                <span>Total Players</span>
                <StatusBadge
                  tone={summary.newToday > 0 ? "success" : "neutral"}
                  label={`+${formatNum(summary.newToday)} today`}
                />
              </div>
              <div className="cc-kpi-val">{formatNum(summary.totalPlayers)}</div>
              <div className="cc-kpi-foot">
                <span>{formatNum(summary.activePlayers)} active · +{formatNum(summary.newLast7d)} in 7d</span>
                <span>All →</span>
              </div>
            </button>

            <button
              type="button"
              className={`cc-kpi-card ${activity === "online" || activity === "active24h" ? "active" : ""}`}
              onClick={() => {
                setProvider("ALL");
                setStatus("ALL");
                setCountry("ALL");
                setActivity(liveOnlineCount > 0 ? "online" : "active24h");
                setSortBy("updatedAt");
                setPage(1);
              }}
            >
              <div className="cc-kpi-top">
                <span>Online Now</span>
                <StatusBadge tone="success" label="Live" />
              </div>
              <div className="cc-kpi-val">{formatNum(liveOnlineCount)}</div>
              <div className="cc-kpi-foot">
                <span>{formatNum(summary.activeLast24h)} active 24h · {formatNum(summary.activeLast7d)} in 7d</span>
                <span>{liveOnlineCount > 0 ? "Filter →" : "Recent →"}</span>
              </div>
            </button>

            <button
              type="button"
              className={`cc-kpi-card ${provider === "registered" ? "active" : ""}`}
              onClick={() => {
                setProvider("registered");
                setStatus("ALL");
                setActivity("ALL");
                setPage(1);
              }}
            >
              <div className="cc-kpi-top">
                <span>Registered Accounts</span>
                <StatusBadge tone="success" label={`${registeredPct}% registered`} />
              </div>
              <div className="cc-kpi-val">{formatNum(summary.registeredPlayers)}</div>
              <div className="cc-kpi-foot">
                <span>
                  {formatNum(socialCount)} Google/Apple · {formatNum(summary.guestPlayers)} Guest
                </span>
                <span>Filter →</span>
              </div>
            </button>

            <button
              type="button"
              className={`cc-kpi-card ${provider === "unregistered" ? "active" : ""}`}
              onClick={() => {
                setProvider("unregistered");
                setStatus("ALL");
                setActivity("ALL");
                setPage(1);
              }}
            >
              <div className="cc-kpi-top">
                <span>Unregistered Accounts</span>
                <StatusBadge tone="neutral" label={`${unregisteredPct}% unregistered`} />
              </div>
              <div className="cc-kpi-val">{formatNum(unregisteredCount)}</div>
              <div className="cc-kpi-foot">
                <span>Accounts not yet registered</span>
                <span>Filter →</span>
              </div>
            </button>

            <button
              type="button"
              className={`cc-kpi-card ${status === "SUSPENDED" ? "active" : ""}`}
              onClick={() => {
                setStatus("SUSPENDED");
                setProvider("ALL");
                setActivity("ALL");
                setPage(1);
              }}
            >
              <div className="cc-kpi-top">
                <span>Suspended Accounts</span>
                <StatusBadge
                  tone={summary.suspendedPlayers > 0 ? "danger" : "success"}
                  label={summary.suspendedPlayers > 0 ? "Needs review" : "All clear"}
                />
              </div>
              <div className="cc-kpi-val">{formatNum(summary.suspendedPlayers)}</div>
              <div className="cc-kpi-foot">
                <span>{formatNum(summary.deletedPlayers)} deleted accounts</span>
                <span>Filter →</span>
              </div>
            </button>

            <button
              type="button"
              className="cc-kpi-card"
              onClick={() => onNavigate?.("wallet")}
            >
              <div className="cc-kpi-top">
                <span>Coins in Player Wallets</span>
                <StatusBadge tone="warning" label={`Avg ${formatNum(summary.avgCoinsPerPlayer)}`} />
              </div>
              <div className="cc-kpi-val">{formatNum(summary.totalCoinsHeld)}</div>
              <div className="cc-kpi-foot">
                <span>Top: {topRegionSummary}</span>
                <span>Wallet →</span>
              </div>
            </button>
          </>
        ) : null}
      </div>

      {/* Quick Filter Chips & Top Country Filters */}
      {summary ? (
        <div className="cc-quick-filters">
          <div className="cc-chip-row">
            <button
              type="button"
              className={`cc-filter-chip ${!hasActiveFilters ? "active" : ""}`}
              onClick={clearAllFilters}
            >
              All <span className="cc-filter-chip-count">{formatNum(summary.totalPlayers)}</span>
            </button>
            <button
              type="button"
              className={`cc-filter-chip ${activity === "online" ? "active" : ""}`}
              onClick={() => {
                setActivity(activity === "online" ? "ALL" : "online");
                setSortBy("updatedAt");
                setPage(1);
              }}
            >
              Online Now <span className="cc-filter-chip-count">{formatNum(liveOnlineCount)}</span>
            </button>
            <button
              type="button"
              className={`cc-filter-chip ${activity === "today" ? "active" : ""}`}
              onClick={() => {
                setActivity(activity === "today" ? "ALL" : "today");
                setPage(1);
              }}
            >
              Joined Today <span className="cc-filter-chip-count">{formatNum(summary.newToday)}</span>
            </button>
            <button
              type="button"
              className={`cc-filter-chip ${activity === "active24h" ? "active" : ""}`}
              onClick={() => {
                setActivity(activity === "active24h" ? "ALL" : "active24h");
                setSortBy("updatedAt");
                setPage(1);
              }}
            >
              Active 24h <span className="cc-filter-chip-count">{formatNum(summary.activeLast24h)}</span>
            </button>
            <button
              type="button"
              className={`cc-filter-chip ${provider === "registered" ? "active" : ""}`}
              onClick={() => {
                setProvider(provider === "registered" ? "ALL" : "registered");
                setPage(1);
              }}
            >
              Registered <span className="cc-filter-chip-count">{formatNum(summary.registeredPlayers)}</span>
            </button>
            <button
              type="button"
              className={`cc-filter-chip ${provider === "unregistered" ? "active" : ""}`}
              onClick={() => {
                setProvider(provider === "unregistered" ? "ALL" : "unregistered");
                setPage(1);
              }}
            >
              Unregistered <span className="cc-filter-chip-count">{formatNum(unregisteredCount)}</span>
            </button>
            <button
              type="button"
              className={`cc-filter-chip ${provider === "social" ? "active" : ""}`}
              onClick={() => {
                setProvider(provider === "social" ? "ALL" : "social");
                setPage(1);
              }}
            >
              Google/Apple <span className="cc-filter-chip-count">{formatNum(socialCount)}</span>
            </button>
          </div>

          {summary.topCountries.length > 0 ? (
            <div className="cc-chip-row">
              {summary.topCountries.slice(0, 4).map((c) => (
                <button
                  key={c.countryCode}
                  type="button"
                  className={`cc-filter-chip ${country === c.countryCode ? "active" : ""}`}
                  onClick={() => {
                    setCountry(country === c.countryCode ? "ALL" : c.countryCode);
                    setPage(1);
                  }}
                  title={`Filter players in ${c.countryCode}`}
                >
                  {c.countryCode} <span className="cc-filter-chip-count">{formatNum(c.count)}</span>
                </button>
              ))}
            </div>
          ) : null}
        </div>
      ) : null}

      <div className="cc-card">
        <div className="cc-toolbar">
          <div className="cc-search-box">
            <IconSearch size={15} />
            <input
              className="cc-input"
              placeholder="Search name, Player ID, country, or email..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>
          <select className="cc-select" style={{ width: 155 }} value={provider} onChange={(e) => { setProvider(e.target.value); setPage(1); }}>
            <option value="ALL">All Accounts</option>
            <option value="registered">Registered</option>
            <option value="unregistered">Unregistered</option>
            <option value="social">Google / Apple</option>
            <option value="google">Google Only</option>
            <option value="apple">Apple Only</option>
            <option value="guest">Guest Registered</option>
            <option value="facebook">Facebook</option>
          </select>
          <select className="cc-select" style={{ width: 140 }} value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="ALL">All Statuses</option>
            <option value="ACTIVE">Active</option>
            <option value="SUSPENDED">Suspended</option>
            <option value="DELETED">Deleted</option>
          </select>
          <select className="cc-select" style={{ width: 155 }} value={sortBy} onChange={(e) => { setSortBy(e.target.value); setPage(1); }}>
            <option value="createdAt">Newest Joined</option>
            <option value="updatedAt">Recently Active</option>
            <option value="eloRating">Highest ELO</option>
            <option value="playerLevel">Highest Level</option>
            <option value="totalMatches">Most Matches</option>
          </select>
          {hasActiveFilters ? (
            <button
              type="button"
              className="cc-btn cc-btn-sm cc-btn-ghost"
              onClick={clearAllFilters}
            >
              Clear filters
            </button>
          ) : null}
        </div>

        {loadingList && !list ? (
          <SkeletonRows rows={7} cols={6} />
        ) : !list || list.items.length === 0 ? (
          <EmptyState
            title="No players found"
            description={hasActiveFilters ? "No accounts matched those filters." : "Players appear here automatically as soon as they open Carrom Clash."}
            actionLabel={hasActiveFilters ? "Clear filters" : undefined}
            onAction={hasActiveFilters ? clearAllFilters : undefined}
          />
        ) : (
          <>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Player</th>
                    <th>Account</th>
                    <th className="right">Level / ELO</th>
                    <th className="right">Coins</th>
                    <th className="right">Win Rate</th>
                    <th>Status</th>
                    <th>Last Active</th>
                  </tr>
                </thead>
                <tbody>
                  {list.items.map((u) => (
                    <tr key={u.userId}>
                      <td>
                        <button type="button" className="cc-link-btn" onClick={() => onSelectPlayer(u.userId)}>
                          {u.displayName}
                        </button>
                        <div className="cc-cell-sub mono">{u.userId.slice(0, 8)} · {u.countryCode}</div>
                      </td>
                      <td>
                        <StatusBadge
                          tone={u.primaryProvider === "unregistered" ? "neutral" : "success"}
                          label={u.primaryProvider === "unregistered" ? "UNREGISTERED" : "REGISTERED"}
                        />
                        <div className="cc-cell-sub mono">
                          {u.primaryProvider === "guest"
                            ? "Guest"
                            : u.primaryProvider.charAt(0).toUpperCase() + u.primaryProvider.slice(1)}
                          {u.emailMasked ? ` · ${u.emailMasked}` : ""}
                        </div>
                      </td>
                      <td className="right mono">Lv.{u.playerLevel} · {formatNum(u.eloRating)}</td>
                      <td className="right mono" style={{ fontWeight: 700 }}>{formatNum(u.coins)}</td>
                      <td className="right mono">{u.winRatePct}% ({u.totalMatches})</td>
                      <td>
                        <StatusBadge
                          tone={u.status === "ACTIVE" ? "success" : u.status === "SUSPENDED" ? "danger" : "neutral"}
                          label={u.status}
                        />
                      </td>
                      <td style={{ whiteSpace: "nowrap" }}>
                        {onlineSet.has(u.userId) ? (
                          <>
                            <StatusBadge tone="success" label="Online now" />
                            <div className="cc-cell-sub mono" style={{ marginTop: 2 }}>
                              {formatDateTime(u.updatedAt)}
                            </div>
                          </>
                        ) : (
                          <>
                            <div className="cc-cell-primary mono" style={{ fontSize: 12 }}>
                              {formatDateTime(u.updatedAt)}
                            </div>
                            <div className="cc-cell-sub mono">
                              {formatRelativeTime(u.updatedAt, nowMs)}
                            </div>
                          </>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <PaginationBar
              page={list.page}
              limit={list.limit}
              total={list.total}
              totalPages={list.totalPages}
              onPageChange={setPage}
            />
          </>
        )}
      </div>
    </>
  );
};
