import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatNum } from "../api";
import { ErrorCard, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import type { AdminRole, RewardsConfig, RewardsPayload } from "../types";

export const RewardsPage: React.FC<{
  role: AdminRole;
  refreshSignal: number;
  onToast: (kind: "success" | "error", msg: string) => void;
}> = ({ role, refreshSignal, onToast }) => {
  const [payload, setPayload] = useState<RewardsPayload | null>(null);
  const [draft, setDraft] = useState<RewardsConfig | null>(null);
  const [tab, setTab] = useState<"wheel" | "bucket" | "streak" | "chests" | "quests">("wheel");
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
      const res = await adminRequest<RewardsPayload>("/v1/admin/rewards");
      setPayload(res);
      setDraft(res.config);
      setDirty(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load daily rewards.");
    } finally {
      setLoading(false);
    }
  }, [dirty]);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  const wheelTotal = draft ? draft.luckyWheel.slices.reduce((sum, s) => sum + Number(s.weight || 0), 0) : 0;

  async function handleSave() {
    if (!draft) return;
    if (wheelTotal !== 100) {
      onToast("error", `Lucky Wheel drop chances must add up to 100% (currently ${wheelTotal}%).`);
      return;
    }
    setSaving(true);
    try {
      await adminRequest("/v1/admin/rewards", { method: "PUT", body: draft });
      setDirty(false);
      onToast("success", "Daily rewards & retention rules saved live.");
      await load(true);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Unable to save rewards.");
    } finally {
      setSaving(false);
    }
  }

  if (error) return <ErrorCard message={error} onRetry={() => void load(true)} />;
  if (loading && !draft) return <div className="cc-card"><SkeletonRows rows={6} cols={5} /></div>;
  if (!payload || !draft) return <div className="cc-card"><SkeletonRows rows={6} cols={5} /></div>;

  const patchDraft = (next: RewardsConfig) => {
    setDraft(next);
    setDirty(true);
  };

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Daily Rewards & Retention</h2>
          <p className="cc-page-sub">Tune Lucky Wheel odds, Coin Bucket refill, 7-Day Streak, Win Chests, and Daily Quests — enforced live on claim.</p>
        </div>
        <div className="cc-actions-row">
          {dirty ? <StatusBadge tone="warning" label="Unsaved changes" /> : <StatusBadge tone="success" label="Synced live" />}
          <button
            type="button"
            className="cc-btn cc-btn-primary"
            disabled={!canEdit || saving || wheelTotal !== 100}
            onClick={handleSave}
          >
            {saving ? "Saving..." : "Save Reward Settings"}
          </button>
        </div>
      </div>

      <div className="cc-kpi-grid">
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Total Wheel Spins</span></div>
          <div className="cc-kpi-val">{formatNum(payload.analytics.totalSpins)}</div>
          <div className="cc-kpi-foot"><span>{formatNum(payload.analytics.freeSpins)} free · {formatNum(payload.analytics.rewardedSpins)} ad spins</span></div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>7-Day Streak Claims</span></div>
          <div className="cc-kpi-val">{formatNum(payload.analytics.totalDailyClaims)}</div>
          <div className="cc-kpi-foot"><span>{formatNum(payload.analytics.doubledDailyClaims)} doubled via ad</span></div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Win Chests Dropped</span></div>
          <div className="cc-kpi-val">{formatNum(payload.analytics.chestCounts.opened + payload.analytics.chestCounts.unopened)}</div>
          <div className="cc-kpi-foot"><span>{formatNum(payload.analytics.chestCounts.opened)} opened · {formatNum(payload.analytics.chestCounts.unopened)} waiting</span></div>
        </div>
      </div>

      <div className="cc-tabs">
        {[
          ["wheel", "Lucky Wheel"],
          ["bucket", "Coin Bucket"],
          ["streak", "7-Day Streak"],
          ["chests", "Win Chests & Vault"],
          ["quests", "Daily Quests"],
        ].map(([id, label]) => (
          <button key={id} type="button" className={`cc-tab ${tab === id ? "active" : ""}`} onClick={() => setTab(id as typeof tab)}>
            {label}
          </button>
        ))}
      </div>

      {tab === "wheel" ? (
        <div className="cc-card">
          <div className="cc-card-head">
            <div>
              <h3 className="cc-card-title">Lucky Wheel (8 Segments)</h3>
              <p className="cc-card-sub">All 8 slice drop percentages must add up to exactly 100%.</p>
            </div>
            <StatusBadge tone={wheelTotal === 100 ? "success" : "danger"} label={`Total Chance: ${wheelTotal}%`} />
          </div>
          <div className="cc-card-body">
            <div className="cc-form-grid-2" style={{ marginBottom: 16 }}>
              <div className="cc-field">
                <label className="cc-label">Free Spins / Day</label>
                <input
                  type="number"
                  min={0}
                  max={5}
                  className="cc-input mono"
                  disabled={!canEdit}
                  value={draft.luckyWheel.freeSpinsPerDay}
                  onChange={(e) => patchDraft({ ...draft, luckyWheel: { ...draft.luckyWheel, freeSpinsPerDay: Number(e.target.value) } })}
                />
              </div>
              <div className="cc-field">
                <label className="cc-label">Extra Rewarded Ad Spins / Day</label>
                <input
                  type="number"
                  min={0}
                  max={10}
                  className="cc-input mono"
                  disabled={!canEdit}
                  value={draft.luckyWheel.maxRewardedSpinsPerDay}
                  onChange={(e) => patchDraft({ ...draft, luckyWheel: { ...draft.luckyWheel, maxRewardedSpinsPerDay: Number(e.target.value) } })}
                />
              </div>
            </div>
          </div>
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead>
                <tr>
                  <th>Slice</th>
                  <th>Label</th>
                  <th>Coins</th>
                  <th>Golden Keys</th>
                  <th>Chance (%)</th>
                  <th className="right">Real Spins Landed</th>
                </tr>
              </thead>
              <tbody>
                {draft.luckyWheel.slices.map((s, idx) => (
                  <tr key={s.id}>
                    <td className="mono">#{idx + 1}</td>
                    <td>
                      <input
                        className="cc-input"
                        disabled={!canEdit}
                        value={s.label}
                        onChange={(e) => {
                          const slices = [...draft.luckyWheel.slices];
                          slices[idx] = { ...s, label: e.target.value };
                          patchDraft({ ...draft, luckyWheel: { ...draft.luckyWheel, slices } });
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        className="cc-input mono"
                        style={{ width: 95 }}
                        disabled={!canEdit}
                        value={s.coins}
                        onChange={(e) => {
                          const slices = [...draft.luckyWheel.slices];
                          slices[idx] = { ...s, coins: Math.max(0, Number(e.target.value)) };
                          patchDraft({ ...draft, luckyWheel: { ...draft.luckyWheel, slices } });
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        className="cc-input mono"
                        style={{ width: 75 }}
                        disabled={!canEdit}
                        value={s.keys}
                        onChange={(e) => {
                          const slices = [...draft.luckyWheel.slices];
                          slices[idx] = { ...s, keys: Math.max(0, Number(e.target.value)) };
                          patchDraft({ ...draft, luckyWheel: { ...draft.luckyWheel, slices } });
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        max={100}
                        className="cc-input mono"
                        style={{ width: 75 }}
                        disabled={!canEdit}
                        value={s.weight}
                        onChange={(e) => {
                          const slices = [...draft.luckyWheel.slices];
                          slices[idx] = { ...s, weight: Math.max(0, Math.min(100, Number(e.target.value) || 0)) };
                          patchDraft({ ...draft, luckyWheel: { ...draft.luckyWheel, slices } });
                        }}
                      />
                    </td>
                    <td className="right mono">{formatNum(payload.analytics.spinBySegment[String(idx)] ?? 0)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ) : null}

      {tab === "bucket" ? (
        <div className="cc-card">
          <div className="cc-card-head"><h3 className="cc-card-title">Timed Coin Bucket</h3></div>
          <div className="cc-card-body">
            <div className="cc-form-grid-2">
              <div className="cc-field">
                <label className="cc-label">Full Refill Duration (Minutes)</label>
                <input type="number" min={15} max={1440} className="cc-input mono" disabled={!canEdit} value={draft.coinBucket.refillMinutes} onChange={(e) => patchDraft({ ...draft, coinBucket: { ...draft.coinBucket, refillMinutes: Number(e.target.value) } })} />
              </div>
              <div className="cc-field">
                <label className="cc-label">Base Coin Capacity</label>
                <input type="number" min={50} className="cc-input mono" disabled={!canEdit} value={draft.coinBucket.baseCoins} onChange={(e) => patchDraft({ ...draft, coinBucket: { ...draft.coinBucket, baseCoins: Number(e.target.value) } })} />
              </div>
              <div className="cc-field">
                <label className="cc-label">Bonus Coins per Player Level</label>
                <input type="number" min={0} className="cc-input mono" disabled={!canEdit} value={draft.coinBucket.levelBonusPerLevel} onChange={(e) => patchDraft({ ...draft, coinBucket: { ...draft.coinBucket, levelBonusPerLevel: Number(e.target.value) } })} />
              </div>
              <div className="cc-field">
                <label className="cc-label">Rewarded Video Boost Multiplier</label>
                <input type="number" min={1} max={5} className="cc-input mono" disabled={!canEdit} value={draft.coinBucket.rewardedMultiplier} onChange={(e) => patchDraft({ ...draft, coinBucket: { ...draft.coinBucket, rewardedMultiplier: Number(e.target.value) } })} />
              </div>
            </div>
          </div>
        </div>
      ) : null}

      {tab === "streak" ? (
        <div className="cc-card">
          <div className="cc-card-head">
            <h3 className="cc-card-title">7-Day Club Streak Rewards</h3>
            <label className="cc-switch">
              <input type="checkbox" checked={draft.dailyStreak.allow2xRewarded} disabled={!canEdit} onChange={(e) => patchDraft({ ...draft, dailyStreak: { ...draft.dailyStreak, allow2xRewarded: e.target.checked } })} />
              <span className="cc-switch-track" />
              <span style={{ fontSize: 13 }}>Allow 2X Rewarded Claim</span>
            </label>
          </div>
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead><tr><th>Day</th><th>Coins Reward</th><th>Streak Shields</th></tr></thead>
              <tbody>
                {draft.dailyStreak.days.map((d, idx) => (
                  <tr key={d.day}>
                    <td style={{ fontWeight: 600 }}>Day {d.day}</td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        className="cc-input mono"
                        style={{ width: 120 }}
                        disabled={!canEdit}
                        value={d.coins}
                        onChange={(e) => {
                          const days = [...draft.dailyStreak.days];
                          days[idx] = { ...d, coins: Math.max(0, Number(e.target.value)) };
                          patchDraft({ ...draft, dailyStreak: { ...draft.dailyStreak, days } });
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        max={10}
                        className="cc-input mono"
                        style={{ width: 90 }}
                        disabled={!canEdit}
                        value={d.freezes}
                        onChange={(e) => {
                          const days = [...draft.dailyStreak.days];
                          days[idx] = { ...d, freezes: Math.max(0, Number(e.target.value)) };
                          patchDraft({ ...draft, dailyStreak: { ...draft.dailyStreak, days } });
                        }}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ) : null}

      {tab === "chests" ? (
        <div className="cc-card">
          <div className="cc-card-head"><h3 className="cc-card-title">Win Chests & Golden Key Vault</h3></div>
          <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 16 }}>
            <div className="cc-form-grid-3">
              <div className="cc-field">
                <label className="cc-label">Online Wins per Golden Key</label>
                <input type="number" min={1} max={20} className="cc-input mono" disabled={!canEdit} value={draft.winChests.winsPerGoldenKey} onChange={(e) => patchDraft({ ...draft, winChests: { ...draft.winChests, winsPerGoldenKey: Number(e.target.value) } })} />
              </div>
              <div className="cc-field">
                <label className="cc-label">Golden Keys to Open Vault</label>
                <input type="number" min={1} max={50} className="cc-input mono" disabled={!canEdit} value={draft.winChests.vaultKeyCost} onChange={(e) => patchDraft({ ...draft, winChests: { ...draft.winChests, vaultKeyCost: Number(e.target.value) } })} />
              </div>
              <div className="cc-field">
                <label className="cc-label">Vault Coin Payout</label>
                <input type="number" min={50} className="cc-input mono" disabled={!canEdit} value={draft.winChests.vaultRewardCoins} onChange={(e) => patchDraft({ ...draft, winChests: { ...draft.winChests, vaultRewardCoins: Number(e.target.value) } })} />
              </div>
            </div>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead><tr><th>Chest Rarity</th><th>Unlock Minutes</th><th>Coins</th><th>XP</th><th className="right">Total Dropped</th></tr></thead>
                <tbody>
                  {(["bronze", "silver", "gold", "emperor"] as const).map((rar) => (
                    <tr key={rar}>
                      <td style={{ fontWeight: 600, textTransform: "capitalize" }}>{rar}</td>
                      <td>
                        <input
                          type="number"
                          min={1}
                          className="cc-input mono"
                          style={{ width: 95 }}
                          disabled={!canEdit}
                          value={draft.winChests.rarities[rar].unlockMinutes}
                          onChange={(e) => patchDraft({ ...draft, winChests: { ...draft.winChests, rarities: { ...draft.winChests.rarities, [rar]: { ...draft.winChests.rarities[rar], unlockMinutes: Number(e.target.value) } } } })}
                        />
                      </td>
                      <td>
                        <input
                          type="number"
                          min={0}
                          className="cc-input mono"
                          style={{ width: 95 }}
                          disabled={!canEdit}
                          value={draft.winChests.rarities[rar].coins}
                          onChange={(e) => patchDraft({ ...draft, winChests: { ...draft.winChests, rarities: { ...draft.winChests.rarities, [rar]: { ...draft.winChests.rarities[rar], coins: Number(e.target.value) } } } })}
                        />
                      </td>
                      <td>
                        <input
                          type="number"
                          min={0}
                          className="cc-input mono"
                          style={{ width: 85 }}
                          disabled={!canEdit}
                          value={draft.winChests.rarities[rar].xp}
                          onChange={(e) => patchDraft({ ...draft, winChests: { ...draft.winChests, rarities: { ...draft.winChests.rarities, [rar]: { ...draft.winChests.rarities[rar], xp: Number(e.target.value) } } } })}
                        />
                      </td>
                      <td className="right mono">{formatNum(payload.analytics.chestCounts[rar])}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      ) : null}

      {tab === "quests" ? (
        <div className="cc-card">
          <div className="cc-card-head"><h3 className="cc-card-title">Daily Missions</h3></div>
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead><tr><th>Quest Title</th><th>Target</th><th>Coin Reward</th><th>Active</th></tr></thead>
              <tbody>
                {draft.dailyQuests.map((q, idx) => (
                  <tr key={q.id}>
                    <td>
                      <input
                        className="cc-input"
                        disabled={!canEdit}
                        value={q.title}
                        onChange={(e) => {
                          const dailyQuests = [...draft.dailyQuests];
                          dailyQuests[idx] = { ...q, title: e.target.value };
                          setDraft({ ...draft, dailyQuests });
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={1}
                        className="cc-input mono"
                        style={{ width: 85 }}
                        disabled={!canEdit}
                        value={q.target}
                        onChange={(e) => {
                          const dailyQuests = [...draft.dailyQuests];
                          dailyQuests[idx] = { ...q, target: Math.max(1, Number(e.target.value)) };
                          setDraft({ ...draft, dailyQuests });
                        }}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        className="cc-input mono"
                        style={{ width: 105 }}
                        disabled={!canEdit}
                        value={q.rewardCoins}
                        onChange={(e) => {
                          const dailyQuests = [...draft.dailyQuests];
                          dailyQuests[idx] = { ...q, rewardCoins: Math.max(0, Number(e.target.value)) };
                          setDraft({ ...draft, dailyQuests });
                        }}
                      />
                    </td>
                    <td>
                      <label className="cc-switch">
                        <input
                          type="checkbox"
                          checked={q.enabled}
                          disabled={!canEdit}
                          onChange={(e) => {
                            const dailyQuests = [...draft.dailyQuests];
                            dailyQuests[idx] = { ...q, enabled: e.target.checked };
                            setDraft({ ...draft, dailyQuests });
                          }}
                        />
                        <span className="cc-switch-track" />
                      </label>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ) : null}
    </>
  );
};
