import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatNum } from "../api";
import { ErrorCard, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import type { AdminRole, ClubConfig, LiveTelemetrySnapshot, PlayModesConfig, XpRulesConfig } from "../types";

interface ClubsRulesPayload {
  clubs: ClubConfig[];
  playModes: PlayModesConfig;
  xpRules: XpRulesConfig;
  liveCounts: Record<string, { players: number; tables: number }>;
  updatedAt: string;
}

export const ClubsRulesPage: React.FC<{
  role: AdminRole;
  refreshSignal: number;
  liveTelemetry?: LiveTelemetrySnapshot | null;
  onToast: (kind: "success" | "error", msg: string) => void;
}> = ({ role, refreshSignal, liveTelemetry, onToast }) => {
  const [clubs, setClubs] = useState<ClubConfig[]>([]);
  const [playModes, setPlayModes] = useState<PlayModesConfig | null>(null);
  const [xpRules, setXpRules] = useState<XpRulesConfig | null>(null);
  const [liveCounts, setLiveCounts] = useState<Record<string, { players: number; tables: number }>>({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [dirty, setDirty] = useState(false);

  const canEdit = role === "OWNER" || role === "LIVE_OPS";

  const load = useCallback(async (force = false) => {
    if (!force && dirty) return;
    setLoading(true);
    setError("");
    try {
      const res = await adminRequest<ClubsRulesPayload>("/v1/admin/clubs-rules");
      setClubs(res.clubs);
      setPlayModes(res.playModes);
      setXpRules(res.xpRules);
      setLiveCounts(res.liveCounts);
      setDirty(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load Clubs & Rules.");
    } finally {
      setLoading(false);
    }
  }, [dirty]);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  const activeLiveCounts = liveTelemetry?.clubCounts ?? liveCounts;

  async function handleSave() {
    if (!playModes || !xpRules) return;
    setSaving(true);
    try {
      await adminRequest("/v1/admin/clubs-rules", {
        method: "PUT",
        body: { clubs, playModes, xpRules },
      });
      setDirty(false);
      onToast("success", "Clubs, play modes & XP rules saved live.");
      await load(true);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not save clubs & rules.");
    } finally {
      setSaving(false);
    }
  }

  if (error) return <ErrorCard message={error} onRetry={() => void load(true)} />;
  if (loading && !playModes) return <div className="cc-card"><SkeletonRows rows={6} cols={5} /></div>;
  if (!playModes || !xpRules) return <div className="cc-card"><SkeletonRows rows={6} cols={5} /></div>;

  const hasLowPrize = clubs.some((c) => c.enabled && c.entryCoins > 0 && c.prizeCoins < c.entryCoins);

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Clubs, Modes & Rules</h2>
          <p className="cc-page-sub">Live City Club entry fees, prize pots, unlock levels, turn timers, bot skill, play modes & XP rules.</p>
        </div>
        <div className="cc-actions-row">
          {dirty ? <StatusBadge tone="warning" label="Unsaved changes" /> : <StatusBadge tone="success" label="Synced live" />}
          <button type="button" className="cc-btn cc-btn-primary" disabled={!canEdit || saving} onClick={handleSave}>
            {saving ? "Saving..." : "Save All Changes"}
          </button>
        </div>
      </div>

      {hasLowPrize ? (
        <div className="cc-card" style={{ borderColor: "var(--amber, #f59e0b)", background: "rgba(245, 158, 11, 0.08)", padding: "10px 14px" }}>
          <strong style={{ fontSize: 13 }}>Heads up:</strong>{" "}
          <span style={{ fontSize: 13 }}>One or more active clubs have a Prize Pot smaller than their Entry Coins.</span>
        </div>
      ) : null}

      <div className="cc-card">
        <div className="cc-card-head">
          <div>
            <h3 className="cc-card-title">City Club Arenas</h3>
            <p className="cc-card-sub">Changes apply immediately to new matches, turn timers, and entry/prize payouts.</p>
          </div>
        </div>
        <div className="cc-table-wrap">
          <table className="cc-table">
            <thead>
              <tr>
                <th>Club</th>
                <th>Live (Real)</th>
                <th>Entry Coins</th>
                <th>Prize Pot</th>
                <th>Unlock Lv</th>
                <th>Turn (s)</th>
                <th>Bot Skill</th>
                <th>Mode</th>
                <th>Active</th>
              </tr>
            </thead>
            <tbody>
              {clubs.map((c, idx) => {
                const live = activeLiveCounts[c.id] ?? { players: 0, tables: 0 };
                return (
                  <tr key={c.id}>
                    <td>
                      <div className="cc-cell-primary">{c.name}</div>
                      <div className="cc-cell-sub mono">{c.boardId}</div>
                    </td>
                    <td>
                      <StatusBadge tone={live.players > 0 ? "success" : "neutral"} label={`${live.players}P / ${live.tables}T`} />
                    </td>
                    <td>
                      <input
                        type="number"
                        className="cc-input mono"
                        style={{ width: 95 }}
                        disabled={!canEdit}
                        value={c.entryCoins}
                        onChange={(e) => {
                          const next = [...clubs];
                          next[idx] = { ...c, entryCoins: Math.max(0, Number(e.target.value)) };
                          setClubs(next);
                          setDirty(true);
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        className="cc-input mono"
                        style={{ width: 105 }}
                        disabled={!canEdit}
                        value={c.prizeCoins}
                        onChange={(e) => {
                          const next = [...clubs];
                          next[idx] = { ...c, prizeCoins: Math.max(0, Number(e.target.value)) };
                          setClubs(next);
                          setDirty(true);
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={1}
                        max={100}
                        className="cc-input mono"
                        style={{ width: 68 }}
                        disabled={!canEdit}
                        value={c.unlockLevel}
                        onChange={(e) => {
                          const next = [...clubs];
                          next[idx] = { ...c, unlockLevel: Math.max(1, Number(e.target.value)) };
                          setClubs(next);
                          setDirty(true);
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={10}
                        max={90}
                        className="cc-input mono"
                        style={{ width: 68 }}
                        disabled={!canEdit}
                        value={c.turnTimerSec}
                        onChange={(e) => {
                          const next = [...clubs];
                          next[idx] = { ...c, turnTimerSec: Math.max(10, Number(e.target.value)) };
                          setClubs(next);
                          setDirty(true);
                        }}
                      />
                    </td>
                    <td>
                      <select
                        className="cc-select"
                        style={{ width: 105 }}
                        disabled={!canEdit}
                        value={c.botDifficulty}
                        onChange={(e) => {
                          const next = [...clubs];
                          next[idx] = { ...c, botDifficulty: e.target.value as ClubConfig["botDifficulty"] };
                          setClubs(next);
                          setDirty(true);
                        }}
                      >
                        <option value="casual">Casual</option>
                        <option value="club">Club</option>
                        <option value="pro">Pro</option>
                        <option value="master">Master</option>
                      </select>
                    </td>
                    <td>
                      <select
                        className="cc-select"
                        style={{ width: 135 }}
                        disabled={!canEdit}
                        value={c.mode}
                        onChange={(e) => {
                          const next = [...clubs];
                          next[idx] = { ...c, mode: e.target.value as ClubConfig["mode"] };
                          setClubs(next);
                          setDirty(true);
                        }}
                      >
                        <option value="classic_queen">Classic Queen</option>
                        <option value="disc_pool">Disc Pool</option>
                        <option value="freestyle">Freestyle</option>
                      </select>
                    </td>
                    <td>
                      <label className="cc-switch">
                        <input
                          type="checkbox"
                          checked={c.enabled}
                          disabled={!canEdit}
                          onChange={(e) => {
                            const next = [...clubs];
                            next[idx] = { ...c, enabled: e.target.checked };
                            setClubs(next);
                            setDirty(true);
                          }}
                        />
                        <span className="cc-switch-track" />
                      </label>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      <div className="cc-split-50-50">
        <div className="cc-card">
          <div className="cc-card-head">
            <div>
              <h3 className="cc-card-title">Play Modes Availability</h3>
              <p className="cc-card-sub">Turn individual Carrom Clash game modes ON or OFF live</p>
            </div>
          </div>
          <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
            {(
              [
                ["online1v1", "Online 1v1 Ranked"],
                ["online2v2", "Online 2v2 Team Matches"],
                ["onlinePrivateRoom", "Private Friend Rooms (CAR-XXXX)"],
                ["offlineVsBot", "Offline Play vs Computer"],
                ["offlinePassAndPlay", "Offline Pass & Play"],
                ["trickShots", "Trick Shots Saga"],
              ] as const
            ).map(([key, label]) => (
              <label key={key} className="cc-switch" style={{ justifyContent: "space-between", padding: "6px 0", borderBottom: "1px solid var(--border-subtle)" }}>
                <span style={{ fontWeight: 500 }}>{label}</span>
                <input
                  type="checkbox"
                  checked={playModes[key]}
                  disabled={!canEdit}
                  onChange={(e) => { setPlayModes({ ...playModes, [key]: e.target.checked }); setDirty(true); }}
                />
                <span className="cc-switch-track" />
              </label>
            ))}
          </div>
        </div>

        <div className="cc-card">
          <div className="cc-card-head">
            <div>
              <h3 className="cc-card-title">XP & Level Progression Rules</h3>
              <p className="cc-card-sub">Keep offline XP capped so ranked online play drives progression</p>
            </div>
          </div>
          <div className="cc-card-body">
            <div className="cc-form-grid-2">
              {(
                [
                  ["online1v1Win", "Online 1v1 Win XP"],
                  ["online2v2Win", "Online 2v2 Win XP"],
                  ["onlineLoss", "Online Match Loss XP"],
                  ["offlineVsBot", "Offline vs Computer XP"],
                  ["offlinePassAndPlay", "Pass & Play XP"],
                  ["offlineDailyXpCap", "Daily Offline XP Cap"],
                  ["xpPerLevel", "XP Required Per Level"],
                ] as const
              ).map(([field, label]) => (
                <div key={field} className="cc-field">
                  <label className="cc-label">{label}</label>
                  <input
                    type="number"
                    min={0}
                    className="cc-input mono"
                    disabled={!canEdit}
                    value={xpRules[field]}
                    onChange={(e) => { setXpRules({ ...xpRules, [field]: Math.max(0, Number(e.target.value)) }); setDirty(true); }}
                  />
                </div>
              ))}
            </div>
            <div style={{ marginTop: 14 }}>
              <div className="cc-label" style={{ marginBottom: 6 }}>Level Milestones</div>
              <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                {xpRules.milestones.map((m) => (
                  <StatusBadge key={m.level} tone="info" label={`Lv.${m.level}: +${formatNum(m.rewardCoins)} coins · ${m.unlockLabel}`} />
                ))}
              </div>
            </div>
          </div>
        </div>
      </div>
    </>
  );
};
