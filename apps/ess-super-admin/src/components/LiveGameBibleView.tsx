import React, { useEffect, useState } from "react";
import { apiFetch } from "../api";
import type { ExecutableBible, GameRecord } from "../types";

interface Props {
  gameId: string;
  section: "bible" | "admob" | "hooks";
  onNotify: (msg: string) => void;
}

interface BibleResponse {
  game: GameRecord;
  active: { version: number; bible: ExecutableBible; publishedBy: string; publishedAt: string };
  history: Array<{ version: number; status: string; publishedBy: string; publishedAt: string }>;
}

function xpAtLevel(lvl: number, base: number, exp: number): number {
  return Math.floor(base * Math.pow(Math.max(1, lvl), exp));
}

export const LiveGameBibleView: React.FC<Props> = ({ gameId, section, onNotify }) => {
  const [data, setData] = useState<BibleResponse | null>(null);
  const [draft, setDraft] = useState<ExecutableBible | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    setError(null);
    try {
      const res = await apiFetch<BibleResponse>(`/v1/admin/games/${gameId}/bible`);
      setData(res);
      setDraft(structuredClone(res.active.bible));
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed to load Live Game Bible.");
    }
  }

  useEffect(() => {
    void load();
  }, [gameId]);

  if (error) {
    return (
      <div className="card">
        <div className="card-title">Live Game Bible Unavailable</div>
        <p className="card-sub" style={{ color: "var(--crimson)", marginTop: 6 }}>{error}</p>
        <button type="button" className="btn btn-outline btn-sm" style={{ marginTop: 12 }} onClick={load}>Retry</button>
      </div>
    );
  }
  if (!data || !draft) return <div className="card">Loading Executable Live Game Bible for {gameId}...</div>;

  const weightSum = draft.dailyHooks.spinner.slices.reduce((s, x) => s + Number(x.weight || 0), 0);

  async function saveBible() {
    if (!draft) return;
    setSaving(true);
    try {
      if (section === "admob") {
        const res = await apiFetch<{ active: BibleResponse["active"] }>(`/v1/admin/games/${gameId}/admob`, {
          method: "PUT",
          body: JSON.stringify(draft.admob),
        });
        onNotify(`Policy-Safe AdMob pushed live (v${res.active.version}) to /v1/public/games/${gameId}/bootstrap`);
      } else {
        const res = await apiFetch<{ active: BibleResponse["active"] }>(`/v1/admin/games/${gameId}/bible`, {
          method: "PUT",
          body: JSON.stringify({ bible: draft, reason: `Updated ${section} via ESS Master Super Admin` }),
        });
        onNotify(`Executable Live Game Bible v${res.active.version} published live!`);
      }
      await load();
    } catch (e) {
      onNotify(`Save failed: ${e instanceof Error ? e.message : "Error"}`);
    } finally {
      setSaving(false);
    }
  }

  async function rollback(version: number) {
    setSaving(true);
    try {
      await apiFetch(`/v1/admin/games/${gameId}/bible/rollback`, {
        method: "POST",
        body: JSON.stringify({ targetVersion: version }),
      });
      onNotify(`Rolled back ${data?.game.displayName} to v${version}`);
      await load();
    } catch (e) {
      onNotify(`Rollback failed: ${e instanceof Error ? e.message : "Error"}`);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div>
      <div className="card-head">
        <div>
          <h2 style={{ fontSize: 22, fontWeight: 900 }}>
            {section === "admob"
              ? `Policy-Safe AdMob & Future IAP — ${data.game.displayName}`
              : section === "hooks"
                ? `Retention & Daily Hooks — ${data.game.displayName}`
                : `Executable Live Game Bible — ${data.game.displayName}`}
          </h2>
          <div className="card-sub">
            Active <span className="font-mono">v{data.active.version}</span> · Served via CloudFront-cached{" "}
            <span className="font-mono">/v1/public/games/{gameId}/bootstrap</span>
          </div>
        </div>
        <button type="button" className="btn btn-primary" disabled={saving || (section === "hooks" && weightSum !== 100)} onClick={saveBible}>
          {saving ? "Publishing..." : "Publish Live (Zero App Rebuild)"}
        </button>
      </div>

      {section === "bible" && (
        <div className="grid-2">
          <div className="card">
            <div className="card-title">First-Screen Play Modes (Online &amp; Offline)</div>
            <div className="card-sub" style={{ marginBottom: 14 }}>
              Strict Offline vs. Online anti-cheat split: offline earns capped Practice XP only.
            </div>
            {(
              [
                ["online1v1", "Online Quick Match 1v1 (Separate Devices · Ranked ELO)"],
                ["online2v2", "Online Team Match 2v2 (4 Separate Devices · Team Score)"],
                ["onlinePrivateRoom", "Online Private Room Code (Friends Cross-Play)"],
                ["offlinePassAndPlay1v1", "Offline Pass & Play 1v1 (1 Shared Device · Zero Wi-Fi)"],
                ["offlinePassAndPlay2v2", "Offline Pass & Play 2v2 (4 Friends on 1 Shared Device)"],
                ["offlineVsBot", "Offline vs Smart AI Bot (Easy / Med / Pro)"],
              ] as const
            ).map(([key, label]) => (
              <label key={key} style={{ display: "flex", alignItems: "center", justifyContent: "space-between", padding: "9px 0", borderBottom: "1px solid var(--border)", fontSize: 13, fontWeight: 600 }}>
                <span>{label}</span>
                <input
                  type="checkbox"
                  checked={draft.playModes[key]}
                  onChange={(e) => setDraft({ ...draft, playModes: { ...draft.playModes, [key]: e.target.checked } })}
                />
              </label>
            ))}
          </div>

          <div className="card">
            <div className="card-title">Deterministic XP Curve &amp; Offline Anti-Cheat Caps</div>
            <div className="card-sub" style={{ marginBottom: 12 }}>Formula: <span className="font-mono">floor(baseXp * level^exponent)</span></div>
            <div className="grid-2" style={{ marginBottom: 12 }}>
              <div>
                <label className="field-label">Base XP</label>
                <input
                  className="input font-mono"
                  type="number"
                  value={draft.progression.baseXp}
                  onChange={(e) => setDraft({ ...draft, progression: { ...draft.progression, baseXp: Number(e.target.value) } })}
                />
              </div>
              <div>
                <label className="field-label">Exponent</label>
                <input
                  className="input font-mono"
                  type="number"
                  step="0.05"
                  value={draft.progression.exponent}
                  onChange={(e) => setDraft({ ...draft, progression: { ...draft.progression, exponent: Number(e.target.value) } })}
                />
              </div>
              <div>
                <label className="field-label">Offline Pass &amp; Play Daily XP Cap</label>
                <input
                  className="input font-mono"
                  type="number"
                  value={draft.progression.xpAwards.offlinePassPlayDailyXpCap}
                  onChange={(e) =>
                    setDraft({
                      ...draft,
                      progression: {
                        ...draft.progression,
                        xpAwards: { ...draft.progression.xpAwards, offlinePassPlayDailyXpCap: Number(e.target.value) },
                      },
                    })
                  }
                />
              </div>
              <div>
                <label className="field-label">Offline vs Bot Daily XP Cap</label>
                <input
                  className="input font-mono"
                  type="number"
                  value={draft.progression.xpAwards.offlineVsBotDailyXpCap}
                  onChange={(e) =>
                    setDraft({
                      ...draft,
                      progression: {
                        ...draft.progression,
                        xpAwards: { ...draft.progression.xpAwards, offlineVsBotDailyXpCap: Number(e.target.value) },
                      },
                    })
                  }
                />
              </div>
            </div>
            <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
              {[1, 5, 10, 25, 50].map((lv) => (
                <span key={lv} className="pill pill-blue">
                  Lv {lv}→{lv + 1}: {xpAtLevel(lv, draft.progression.baseXp, draft.progression.exponent).toLocaleString()} XP
                </span>
              ))}
            </div>
          </div>
        </div>
      )}

      {section === "admob" && (
        <div className="grid-2">
          <div className="card">
            <div className="card-head">
              <div>
                <div className="card-title">Policy-Safe AdMob Controls</div>
                <div className="card-sub">High-ARPDAU pacing (~65% opt-in Rewarded) with zero forced-ad bans</div>
              </div>
              <label style={{ display: "flex", alignItems: "center", gap: 8, fontSize: 12, fontWeight: 800 }}>
                <input
                  type="checkbox"
                  checked={draft.admob.enabled}
                  onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, enabled: e.target.checked } })}
                />
                <span className={`pill ${draft.admob.enabled ? "pill-green" : "pill-red"}`}>
                  {draft.admob.enabled ? "ADMOB LIVE" : "EMERGENCY OFF"}
                </span>
              </label>
            </div>

            <div style={{ padding: 12, borderRadius: 10, background: "var(--emerald-soft)", color: "#065F46", fontSize: 12, fontWeight: 700, marginBottom: 14, display: "flex", justifyContent: "space-between" }}>
              <span>Active Gameplay Banner Ads (Constitution Lock)</span>
              <span className="font-mono">HARD-LOCKED OFF (false)</span>
            </div>

            <div className="grid-2">
              <div>
                <label className="field-label">Ad-Free Honeymoon Games</label>
                <input className="input font-mono" type="number" min={0} max={20} value={draft.admob.adFreeFirstNGames} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, adFreeFirstNGames: Number(e.target.value) } })} />
              </div>
              <div>
                <label className="field-label">Interstitial Cooldown (sec &gt;= 90)</label>
                <input className="input font-mono" type="number" min={90} max={600} value={draft.admob.interstitialCooldownSec} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, interstitialCooldownSec: Number(e.target.value) } })} />
              </div>
              <div>
                <label className="field-label">Suppress Interstitial After Rewarded (sec)</label>
                <input className="input font-mono" type="number" min={60} max={600} value={draft.admob.suppressInterstitialAfterRewardedSec} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, suppressInterstitialAfterRewardedSec: Number(e.target.value) } })} />
              </div>
              <div>
                <label className="field-label">Rewarded Win Multiplier (x)</label>
                <input className="input font-mono" type="number" step="0.5" min={1} max={4} value={draft.admob.rewardedWinMultiplier} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, rewardedWinMultiplier: Number(e.target.value) } })} />
              </div>
            </div>
          </div>

          <div className="card">
            <div className="card-title">Remote AdMob Unit IDs &amp; Future IAP Harmony</div>
            <div className="card-sub" style={{ marginBottom: 12 }}>Swap Android/iOS Ad Unit IDs live without APK rebuilds</div>
            <label className="field-label">Android Rewarded Unit ID</label>
            <input className="input font-mono" value={draft.admob.androidUnitIds.rewarded} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, androidUnitIds: { ...draft.admob.androidUnitIds, rewarded: e.target.value } } })} />
            <label className="field-label">Android Interstitial Unit ID</label>
            <input className="input font-mono" value={draft.admob.androidUnitIds.interstitial} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, androidUnitIds: { ...draft.admob.androidUnitIds, interstitial: e.target.value } } })} />
            <label className="field-label">iOS Rewarded Unit ID</label>
            <input className="input font-mono" value={draft.admob.iosUnitIds.rewarded} onChange={(e) => setDraft({ ...draft, admob: { ...draft.admob, iosUnitIds: { ...draft.admob.iosUnitIds, rewarded: e.target.value } } })} />
            <div style={{ marginTop: 14 }}>
              <div style={{ fontSize: 12, fontWeight: 800, marginBottom: 6 }}>Future IAP SKUs (Keeps Opt-In Rewarded Active)</div>
              {draft.admob.futureIapSkus.length === 0 ? (
                <div className="card-sub">No IAP SKUs configured yet.</div>
              ) : (
                draft.admob.futureIapSkus.map((sku) => (
                  <div key={sku.sku} style={{ display: "flex", justifyContent: "space-between", padding: "6px 0", borderBottom: "1px solid var(--border)", fontSize: 12 }}>
                    <span className="font-mono">{sku.sku}</span>
                    <strong>{sku.title} (${sku.priceUsd})</strong>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      )}

      {section === "hooks" && (
        <div className="grid-2">
          <div className="card">
            <div className="card-head">
              <div>
                <div className="card-title">Daily Lucky Spinner (Server-Authoritative Odds)</div>
                <div className="card-sub">Weights must sum to exactly 100%</div>
              </div>
              <span className={`pill ${weightSum === 100 ? "pill-green" : "pill-red"}`}>SUM: {weightSum}%</span>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Label</th><th>Reward</th><th>Amount</th><th>Weight %</th></tr></thead>
                <tbody>
                  {draft.dailyHooks.spinner.slices.map((sl, idx) => (
                    <tr key={sl.id}>
                      <td><strong>{sl.label}</strong></td>
                      <td className="font-mono">{sl.rewardType}</td>
                      <td className="font-mono">{sl.amount}</td>
                      <td>
                        <input
                          className="input font-mono"
                          style={{ width: 78, padding: "4px 8px" }}
                          type="number"
                          min={1}
                          max={100}
                          value={sl.weight}
                          onChange={(e) => {
                            const nextSlices = draft.dailyHooks.spinner.slices.slice();
                            nextSlices[idx] = { ...sl, weight: Number(e.target.value) };
                            setDraft({ ...draft, dailyHooks: { ...draft.dailyHooks, spinner: { ...draft.dailyHooks.spinner, slices: nextSlices } } });
                          }}
                        />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card">
            <div className="card-title">Timed Coin Bucket &amp; 4-Slot Win Chests</div>
            <div className="card-sub" style={{ marginBottom: 12 }}>Server-timestamped continuous fill + Golden Key milestones</div>
            <label className="field-label">Bucket Refill Duration (Minutes: 180–240)</label>
            <input className="input font-mono" type="number" value={draft.dailyHooks.coinBucket.refillMinutes} onChange={(e) => setDraft({ ...draft, dailyHooks: { ...draft.dailyHooks, coinBucket: { ...draft.dailyHooks.coinBucket, refillMinutes: Number(e.target.value) } } })} />
            <label className="field-label">Bucket Base Coin Capacity</label>
            <input className="input font-mono" type="number" value={draft.dailyHooks.coinBucket.baseCoins} onChange={(e) => setDraft({ ...draft, dailyHooks: { ...draft.dailyHooks, coinBucket: { ...draft.dailyHooks.coinBucket, baseCoins: Number(e.target.value) } } })} />
            <label className="field-label">Opt-In Rewarded Bucket Boost Multiplier</label>
            <input className="input font-mono" type="number" min={1} max={3} value={draft.dailyHooks.coinBucket.rewardedMultiplier} onChange={(e) => setDraft({ ...draft, dailyHooks: { ...draft.dailyHooks, coinBucket: { ...draft.dailyHooks.coinBucket, rewardedMultiplier: Number(e.target.value) } } })} />
            <label className="field-label">Online Wins per Golden Key</label>
            <input className="input font-mono" type="number" min={1} max={10} value={draft.dailyHooks.winChests.winsPerGoldenKey} onChange={(e) => setDraft({ ...draft, dailyHooks: { ...draft.dailyHooks, winChests: { ...draft.dailyHooks.winChests, winsPerGoldenKey: Number(e.target.value) } } })} />
          </div>
        </div>
      )}

      <div className="card">
        <div className="card-title" style={{ marginBottom: 10 }}>Version History &amp; Instant Rollback</div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Version</th><th>Status</th><th>Published By</th><th>Timestamp</th><th>Action</th></tr></thead>
            <tbody>
              {data.history.map((h) => (
                <tr key={h.version}>
                  <td className="font-mono">v{h.version}</td>
                  <td><span className={`pill ${h.status === "PUBLISHED" ? "pill-green" : "pill-slate"}`}>{h.status}</span></td>
                  <td>{h.publishedBy}</td>
                  <td className="font-mono">{h.publishedAt.slice(0, 19).replace("T", " ")}</td>
                  <td>
                    {h.status !== "PUBLISHED" && (
                      <button type="button" className="btn btn-outline btn-sm" disabled={saving} onClick={() => rollback(h.version)}>
                        Rollback to v{h.version}
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
};
