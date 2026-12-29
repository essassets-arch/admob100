import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatDateTime, formatNum } from "../api";
import { IconSearch } from "../components/Icons";
import { EmptyState, ErrorCard, PaginationBar, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import type { AdminRole, AdsConfig, Paginated, SsvGrantRow } from "../types";

interface SsvPayload extends Paginated<SsvGrantRow> {
  summary: { totalAll: number; total24h: number; consumedAll: number; pendingAll: number };
}

export const AdsControlPage: React.FC<{
  role: AdminRole;
  initialTab?: string;
  refreshSignal: number;
  onToast: (kind: "success" | "error", msg: string) => void;
  onOpenPlayer: (userId: string) => void;
}> = ({ role, initialTab, refreshSignal, onToast, onOpenPlayer }) => {
  const [tab, setTab] = useState<"placements" | "units" | "payouts">(
    initialTab === "ssv" || initialTab === "payouts" ? "payouts" : initialTab === "units" ? "units" : "placements"
  );
  const [draft, setDraft] = useState<AdsConfig | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [groupFilter, setGroupFilter] = useState("ALL");

  // Verified Payouts Log state
  const [payouts, setPayouts] = useState<SsvPayload | null>(null);
  const [pSearch, setPSearch] = useState("");
  const [pStatus, setPStatus] = useState("ALL");
  const [pPage, setPPage] = useState(1);

  const canEdit = role === "OWNER" || role === "LIVE_OPS";

  useEffect(() => {
    if (initialTab === "ssv" || initialTab === "payouts") setTab("payouts");
    else if (initialTab === "units") setTab("units");
  }, [initialTab]);

  const loadConfig = useCallback(async (force = false) => {
    if (!force && dirty) return;
    setLoading(true);
    setError("");
    try {
      const res = await adminRequest<{ ads: AdsConfig }>("/v1/admin/ads");
      setDraft(res.ads);
      setDirty(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load Ads Control.");
    } finally {
      setLoading(false);
    }
  }, [dirty]);

  const loadPayouts = useCallback(async () => {
    try {
      const qs = new URLSearchParams({ page: String(pPage), limit: "25" });
      if (pSearch.trim()) qs.set("q", pSearch.trim());
      if (pStatus !== "ALL") qs.set("status", pStatus);
      const res = await adminRequest<SsvPayload>(`/v1/admin/ads/ssv-grants?${qs.toString()}`);
      setPayouts(res);
    } catch {
      // non-fatal
    }
  }, [pPage, pSearch, pStatus]);

  useEffect(() => {
    void loadConfig();
  }, [loadConfig, refreshSignal]);

  useEffect(() => {
    if (tab === "payouts") void loadPayouts();
  }, [tab, loadPayouts, refreshSignal]);

  async function handleSave() {
    if (!draft) return;
    setSaving(true);
    try {
      await adminRequest("/v1/admin/ads", { method: "PUT", body: draft });
      setDirty(false);
      onToast("success", "Ad settings and placements published live.");
      await loadConfig(true);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not save ad settings.");
    } finally {
      setSaving(false);
    }
  }

  const updateDraft = (next: AdsConfig) => {
    setDraft(next);
    setDirty(true);
  };

  if (error) return <ErrorCard message={error} onRetry={() => void loadConfig(true)} />;
  if (loading && !draft) return <div className="cc-card"><SkeletonRows rows={7} cols={5} /></div>;
  if (!draft) return <div className="cc-card"><SkeletonRows rows={7} cols={5} /></div>;

  const visiblePlacements =
    groupFilter === "ALL" ? draft.placements : draft.placements.filter((p) => p.group === groupFilter);

  const groupLabel = (g: string) => {
    if (g === "banner") return "Banner";
    if (g === "interstitial") return "Interstitial";
    if (g === "native_321") return "Native 3-2-1";
    if (g === "rewarded") return "Rewarded Video";
    return "App Open";
  };

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Ads Control (AdMob + Meta Bidding)</h2>
          <p className="cc-page-sub">Manage master switches, pacing timers, every button placement, Ad Unit IDs, and verified rewarded payouts.</p>
        </div>
        {tab !== "payouts" ? (
          <div className="cc-actions-row">
            {dirty ? <StatusBadge tone="warning" label="Unsaved changes" /> : <StatusBadge tone="success" label="Synced live" />}
            <button type="button" className="cc-btn cc-btn-primary" disabled={!canEdit || saving} onClick={handleSave}>
              {saving ? "Saving..." : "Publish Ad Changes"}
            </button>
          </div>
        ) : null}
      </div>

      <div className="cc-tabs">
        <button type="button" className={`cc-tab ${tab === "placements" ? "active" : ""}`} onClick={() => setTab("placements")}>
          Placements & Pacing ({draft.placements.length})
        </button>
        <button type="button" className={`cc-tab ${tab === "units" ? "active" : ""}`} onClick={() => setTab("units")}>
          Android & iOS Ad Units
        </button>
        <button type="button" className={`cc-tab ${tab === "payouts" ? "active" : ""}`} onClick={() => setTab("payouts")}>
          Verified Rewarded Payouts
        </button>
      </div>

      {tab === "placements" ? (
        <>
          <div className="cc-card">
            <div className="cc-card-head">
              <div>
                <h3 className="cc-card-title">Master Switches & Global Pacing</h3>
                <p className="cc-card-sub">Pause Android or iOS ads instantly or tune global cooldowns</p>
              </div>
              <div className="cc-actions-row">
                <label className="cc-switch">
                  <input type="checkbox" checked={draft.masterAndroidEnabled} disabled={!canEdit} onChange={(e) => updateDraft({ ...draft, masterAndroidEnabled: e.target.checked })} />
                  <span className="cc-switch-track" />
                  <span style={{ fontWeight: 600 }}>Android Ads</span>
                </label>
                <label className="cc-switch">
                  <input type="checkbox" checked={draft.masterIosEnabled} disabled={!canEdit} onChange={(e) => updateDraft({ ...draft, masterIosEnabled: e.target.checked })} />
                  <span className="cc-switch-track" />
                  <span style={{ fontWeight: 600 }}>iOS Ads</span>
                </label>
                <label className="cc-switch">
                  <input type="checkbox" checked={draft.bannerTopInGameplayEnabled} disabled={!canEdit} onChange={(e) => updateDraft({ ...draft, bannerTopInGameplayEnabled: e.target.checked })} />
                  <span className="cc-switch-track" />
                  <span style={{ fontWeight: 600 }}>Top Gameplay Banner</span>
                </label>
              </div>
            </div>
            <div className="cc-card-body">
              <div className="cc-form-grid-3">
                <div className="cc-field">
                  <label className="cc-label">Banner Refresh Timer (sec)</label>
                  <input type="number" min={30} max={180} className="cc-input mono" disabled={!canEdit} value={draft.bannerRefreshSec} onChange={(e) => updateDraft({ ...draft, bannerRefreshSec: Number(e.target.value) })} />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Post-Match Cooldown (sec)</label>
                  <input type="number" min={15} max={600} className="cc-input mono" disabled={!canEdit} value={draft.interstitialCooldownSec} onChange={(e) => updateDraft({ ...draft, interstitialCooldownSec: Number(e.target.value) })} />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Ad-Free First Matches</label>
                  <input type="number" min={0} max={20} className="cc-input mono" disabled={!canEdit} value={draft.adFreeFirstNGames} onChange={(e) => updateDraft({ ...draft, adFreeFirstNGames: Number(e.target.value) })} />
                </div>
                <div className="cc-field">
                  <label className="cc-label">App Open Cooldown (hours)</label>
                  <input type="number" min={1} max={24} className="cc-input mono" disabled={!canEdit} value={draft.appOpenCooldownHours} onChange={(e) => updateDraft({ ...draft, appOpenCooldownHours: Number(e.target.value) })} />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Max Full-Screen Ads / Session</label>
                  <input type="number" min={0} max={100} className="cc-input mono" disabled={!canEdit} value={draft.maxAdsPerSession} onChange={(e) => updateDraft({ ...draft, maxAdsPerSession: Number(e.target.value) })} />
                </div>
              </div>
            </div>
          </div>

          <div className="cc-card">
            <div className="cc-toolbar">
              <strong style={{ fontSize: 13.5 }}>Per-Button Placement Matrix</strong>
              <select className="cc-select" style={{ width: 185, marginLeft: "auto" }} value={groupFilter} onChange={(e) => setGroupFilter(e.target.value)}>
                <option value="ALL">All Formats ({draft.placements.length})</option>
                <option value="banner">Banners</option>
                <option value="native_321">Native 3-2-1 Ads</option>
                <option value="rewarded">Rewarded Video</option>
                <option value="interstitial">Interstitial</option>
                <option value="app_open">App Open</option>
              </select>
            </div>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Placement / Button</th>
                    <th>Format</th>
                    <th>Daily Cap</th>
                    <th>Cooldown (s)</th>
                    <th className="right">Enabled</th>
                  </tr>
                </thead>
                <tbody>
                  {visiblePlacements.map((p) => {
                    const realIdx = draft.placements.findIndex((x) => x.id === p.id);
                    return (
                      <tr key={p.id}>
                        <td>
                          <div className="cc-cell-primary">{p.label}</div>
                          <div className="cc-cell-sub mono">{p.id}</div>
                        </td>
                        <td>
                          <StatusBadge
                            tone={p.group === "rewarded" ? "success" : p.group === "native_321" ? "warning" : "info"}
                            label={groupLabel(p.group)}
                          />
                        </td>
                        <td>
                          <input
                            type="number"
                            min={0}
                            max={100}
                            className="cc-input mono"
                            style={{ width: 80 }}
                            disabled={!canEdit}
                            value={p.dailyCap}
                            onChange={(e) => {
                              const next = [...draft.placements];
                              next[realIdx] = { ...p, dailyCap: Math.max(0, Number(e.target.value)) };
                              updateDraft({ ...draft, placements: next });
                            }}
                          />
                        </td>
                        <td>
                          <input
                            type="number"
                            min={0}
                            max={86400}
                            className="cc-input mono"
                            style={{ width: 90 }}
                            disabled={!canEdit}
                            value={p.cooldownSec}
                            onChange={(e) => {
                              const next = [...draft.placements];
                              next[realIdx] = { ...p, cooldownSec: Math.max(0, Number(e.target.value)) };
                              updateDraft({ ...draft, placements: next });
                            }}
                          />
                        </td>
                        <td className="right">
                          <label className="cc-switch">
                            <input
                              type="checkbox"
                              checked={p.enabled}
                              disabled={!canEdit}
                              onChange={(e) => {
                                const next = [...draft.placements];
                                next[realIdx] = { ...p, enabled: e.target.checked };
                                updateDraft({ ...draft, placements: next });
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
        </>
      ) : null}

      {tab === "units" ? (
        <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
        <div className="cc-split-50-50">
          <div className="cc-card">
            <div className="cc-card-head"><h3 className="cc-card-title">Android AdMob IDs</h3></div>
            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 11 }}>
              <div className="cc-field">
                <label className="cc-label">Android App ID</label>
                <input className="cc-input mono" disabled={!canEdit} value={draft.androidAppId} onChange={(e) => updateDraft({ ...draft, androidAppId: e.target.value })} />
              </div>
              {(["banner", "interstitial", "rewarded", "rewardedInterstitial", "nativeAdvanced", "appOpen"] as const).map((k) => (
                <div key={k} className="cc-field">
                  <label className="cc-label" style={{ textTransform: "capitalize" }}>{k.replace(/([A-Z])/g, " $1")}</label>
                  <input
                    className="cc-input mono"
                    disabled={!canEdit}
                    value={draft.androidUnitIds[k]}
                    onChange={(e) => updateDraft({ ...draft, androidUnitIds: { ...draft.androidUnitIds, [k]: e.target.value } })}
                  />
                </div>
              ))}
            </div>
          </div>

          <div className="cc-card">
            <div className="cc-card-head"><h3 className="cc-card-title">iOS AdMob IDs</h3></div>
            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 11 }}>
              <div className="cc-field">
                <label className="cc-label">iOS App ID</label>
                <input className="cc-input mono" disabled={!canEdit} value={draft.iosAppId} onChange={(e) => updateDraft({ ...draft, iosAppId: e.target.value })} />
              </div>
              {(["banner", "interstitial", "rewarded", "rewardedInterstitial", "nativeAdvanced", "appOpen"] as const).map((k) => (
                <div key={k} className="cc-field">
                  <label className="cc-label" style={{ textTransform: "capitalize" }}>{k.replace(/([A-Z])/g, " $1")}</label>
                  <input
                    className="cc-input mono"
                    disabled={!canEdit}
                    value={draft.iosUnitIds[k]}
                    onChange={(e) => updateDraft({ ...draft, iosUnitIds: { ...draft.iosUnitIds, [k]: e.target.value } })}
                  />
                </div>
              ))}
            </div>
          </div>
        </div>

        <div className="cc-card">
          <div className="cc-card-head">
            <div>
              <h3 className="cc-card-title">Meta Audience Network (AdMob Bidding Mediation)</h3>
              <p className="cc-card-sub">10 / 10 matching placements connected &amp; Ready in AdMob (Banner, Interstitial, Rewarded, Native, Rewarded Interstitial × Android &amp; iOS)</p>
            </div>
            <label className="cc-switch">
              <input type="checkbox" checked={draft.metaMediation.enabled} disabled={!canEdit} onChange={(e) => updateDraft({ ...draft, metaMediation: { ...draft.metaMediation, enabled: e.target.checked } })} />
              <span className="cc-switch-track" />
            </label>
          </div>
          <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 14 }}>
            <div className="cc-field" style={{ maxWidth: 320 }}>
              <label className="cc-label">Meta App ID</label>
              <input className="cc-input mono" disabled={!canEdit} value={draft.metaMediation.appId} onChange={(e) => updateDraft({ ...draft, metaMediation: { ...draft.metaMediation, appId: e.target.value } })} />
            </div>
            <div className="cc-split-50-50">
              <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                <strong style={{ fontSize: 13 }}>Android Placement IDs (Ad Space for android)</strong>
                {(["banner", "interstitial", "rewarded", "rewardedInterstitial", "native", "nativeBanner", "mediumRectangle"] as const).map((k) => (
                  <div key={k} className="cc-field">
                    <label className="cc-label" style={{ textTransform: "capitalize" }}>{k.replace(/([A-Z])/g, " $1")}</label>
                    <input
                      className="cc-input mono"
                      disabled={!canEdit}
                      value={draft.metaMediation.androidPlacementIds[k]}
                      onChange={(e) => updateDraft({ ...draft, metaMediation: { ...draft.metaMediation, androidPlacementIds: { ...draft.metaMediation.androidPlacementIds, [k]: e.target.value } } })}
                    />
                  </div>
                ))}
              </div>
              <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                <strong style={{ fontSize: 13 }}>iOS Placement IDs (Ad Space for ios)</strong>
                {(["banner", "interstitial", "rewarded", "rewardedInterstitial", "native", "nativeBanner", "mediumRectangle"] as const).map((k) => (
                  <div key={k} className="cc-field">
                    <label className="cc-label" style={{ textTransform: "capitalize" }}>{k.replace(/([A-Z])/g, " $1")}</label>
                    <input
                      className="cc-input mono"
                      disabled={!canEdit}
                      value={draft.metaMediation.iosPlacementIds[k]}
                      onChange={(e) => updateDraft({ ...draft, metaMediation: { ...draft.metaMediation, iosPlacementIds: { ...draft.metaMediation.iosPlacementIds, [k]: e.target.value } } })}
                    />
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>
        </div>
      ) : null}

      {tab === "payouts" ? (
        <>
          {payouts ? (
            <div className="cc-kpi-grid">
              <div className="cc-kpi-card"><div className="cc-kpi-top"><span>Last 24h Verified</span></div><div className="cc-kpi-val">{formatNum(payouts.summary.total24h)}</div></div>
              <div className="cc-kpi-card"><div className="cc-kpi-top"><span>All-Time Verified</span></div><div className="cc-kpi-val">{formatNum(payouts.summary.totalAll)}</div></div>
              <div className="cc-kpi-card"><div className="cc-kpi-top"><span>Claimed by Players</span></div><div className="cc-kpi-val">{formatNum(payouts.summary.consumedAll)}</div></div>
              <div className="cc-kpi-card"><div className="cc-kpi-top"><span>Pending Claim</span></div><div className="cc-kpi-val">{formatNum(payouts.summary.pendingAll)}</div></div>
            </div>
          ) : null}
          <div className="cc-card">
            <div className="cc-toolbar">
              <div className="cc-search-box">
                <IconSearch size={15} />
                <input className="cc-input" placeholder="Search transaction, player ID, or reward type..." value={pSearch} onChange={(e) => { setPSearch(e.target.value); setPPage(1); }} />
              </div>
              <select className="cc-select" style={{ width: 150 }} value={pStatus} onChange={(e) => { setPStatus(e.target.value); setPPage(1); }}>
                <option value="ALL">All Statuses</option>
                <option value="consumed">Claimed</option>
                <option value="pending">Pending</option>
              </select>
            </div>
            {!payouts || payouts.items.length === 0 ? (
              <EmptyState title="No verified ad payouts yet" description="Completed rewarded video verifications from AdMob appear here automatically." />
            ) : (
              <>
                <div className="cc-table-wrap">
                  <table className="cc-table">
                    <thead>
                      <tr>
                        <th>Verified Time</th>
                        <th>Player</th>
                        <th>Reward Slot</th>
                        <th className="right">Amount</th>
                        <th>Status</th>
                        <th>Transaction</th>
                      </tr>
                    </thead>
                    <tbody>
                      {payouts.items.map((g) => (
                        <tr key={g.transactionId}>
                          <td className="mono" style={{ fontSize: 12 }}>{formatDateTime(g.verifiedAt)}</td>
                          <td>
                            {g.displayName ? (
                              <button type="button" className="cc-link-btn" onClick={() => onOpenPlayer(g.userId)}>{g.displayName}</button>
                            ) : (
                              <span className="mono">{g.userId.slice(0, 10)}</span>
                            )}
                          </td>
                          <td><StatusBadge tone="info" label={g.rewardType} /></td>
                          <td className="right mono">{formatNum(g.rewardAmount)}</td>
                          <td><StatusBadge tone={g.consumedAt ? "success" : "warning"} label={g.consumedAt ? "Claimed" : "Pending"} /></td>
                          <td className="mono" style={{ fontSize: 11.5 }}>{g.transactionId.slice(0, 16)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <PaginationBar page={payouts.page} limit={payouts.limit} total={payouts.total} totalPages={payouts.totalPages} onPageChange={setPPage} />
              </>
            )}
          </div>
        </>
      ) : null}
    </>
  );
};
