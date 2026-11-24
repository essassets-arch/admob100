import React, { useEffect, useState } from "react";
import type { AppRecord } from "../types";

interface Props {
  app: AppRecord;
  initialTab?: "overview" | "admob" | "store" | "metrics";
  onClose: () => void;
  onSaved: (updated: AppRecord, msg: string) => void;
}

const STATUSES = [
  "planned",
  "spec",
  "building",
  "qa",
  "review_android",
  "live_android",
  "review_ios",
  "live_both",
  "iterating",
  "archived"
];

export const AppInspectorDrawer: React.FC<Props> = ({ app, initialTab = "overview", onClose, onSaved }) => {
  const [tab, setTab] = useState<"overview" | "admob" | "store" | "metrics">(initialTab);
  const [saving, setSaving] = useState(false);

  const [status, setStatus] = useState(app.status);
  const [wave, setWave] = useState(app.wave);
  const [androidIds, setAndroidIds] = useState(app.admob.android);
  const [iosIds, setIosIds] = useState(app.admob.ios);
  const [mediationEnabled, setMediationEnabled] = useState(app.admob.mediationEnabled);

  const [playTitle, setPlayTitle] = useState(app.storeListing.playTitle);
  const [playShortDescription, setPlayShortDescription] = useState(app.storeListing.playShortDescription);
  const [appStoreSubtitle, setAppStoreSubtitle] = useState(app.storeListing.appStoreSubtitle);
  const [fullDescription, setFullDescription] = useState(app.storeListing.fullDescription);

  const [assets, setAssets] = useState(app.assets);
  const [compliance, setCompliance] = useState(app.compliance);

  const [month, setMonth] = useState(new Date().toISOString().slice(0, 7));
  const [dau, setDau] = useState(app.metrics.dau);
  const [mau, setMau] = useState(app.metrics.mau);
  const [installsTotal, setInstallsTotal] = useState(app.metrics.installsTotal);
  const [avgEcpmUsd, setAvgEcpmUsd] = useState(app.metrics.avgEcpmUsd);
  const [androidRev, setAndroidRev] = useState(app.metrics.androidRevenue30dUsd);
  const [iosRev, setIosRev] = useState(app.metrics.iosRevenue30dUsd);
  const [storeRating, setStoreRating] = useState(app.metrics.storeRating);
  const [crashFreePct, setCrashFreePct] = useState(app.metrics.crashFreePct);

  useEffect(() => {
    setTab(initialTab);
  }, [initialTab, app.id]);

  async function saveManifest() {
    setSaving(true);
    try {
      const res = await fetch(`/api/apps/${app.id}`, {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          status,
          wave,
          admob: { android: androidIds, ios: iosIds, mediationEnabled },
          storeListing: { playTitle, playShortDescription, appStoreSubtitle, fullDescription },
          assets,
          compliance
        })
      });
      const updated = (await res.json()) as AppRecord;
      onSaved(updated, `Saved #${app.id} ${app.shortName} to registry/apps/`);
    } finally {
      setSaving(false);
    }
  }

  async function saveMetrics() {
    setSaving(true);
    try {
      const res = await fetch(`/api/apps/${app.id}/metrics`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          month,
          dau,
          mau,
          installsTotal,
          avgEcpmUsd,
          androidRevenue30dUsd: androidRev,
          iosRevenue30dUsd: iosRev,
          storeRating,
          crashFreePct
        })
      });
      const updated = (await res.json()) as AppRecord;
      onSaved(updated, `Logged ${month} earnings ($${(androidRev + iosRev).toFixed(2)}) for #${app.id} ${app.shortName}`);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer" onClick={(e) => e.stopPropagation()}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "flex-start", gap: 16, marginBottom: 18 }}>
          <div style={{ display: "flex", gap: 16, alignItems: "center" }}>
            <img className="app-icon-lg" src={`/${app.assets.iconPngPath}`} alt={app.name} />
            <div>
              <div style={{ display: "flex", gap: 6, flexWrap: "wrap", marginBottom: 4 }}>
                <span className={`pill pill-${app.wave.toLowerCase()}`}>{app.wave}</span>
                <span className="pill">#{app.id}</span>
                <span className="pill">{app.category}</span>
                <span className="pill pill-drive">
                  {app.backupStrategy.directDriveAppData ? "OS + Export + Drive/iCloud" : "OS + Encrypted Export"}
                </span>
              </div>
              <h2 style={{ margin: "2px 0" }}>{app.name}</h2>
              <div style={{ color: "var(--muted)", fontSize: 12.5 }}>{app.tagline}</div>
            </div>
          </div>
          <button className="btn btn-sm" onClick={onClose}>Close ✕</button>
        </div>

        <div className="tabs" style={{ marginBottom: 16 }}>
          <button className={`tab-btn ${tab === "overview" ? "active" : ""}`} onClick={() => setTab("overview")}>
            Use Cases &amp; Readiness ({app.readiness.pct}%)
          </button>
          <button className={`tab-btn ${tab === "admob" ? "active" : ""}`} onClick={() => setTab("admob")}>
            AdMob &amp; Compliance
          </button>
          <button className={`tab-btn ${tab === "store" ? "active" : ""}`} onClick={() => setTab("store")}>
            Store Listing &amp; Assets
          </button>
          <button className={`tab-btn ${tab === "metrics" ? "active" : ""}`} onClick={() => setTab("metrics")}>
            Log Earnings ($)
          </button>
        </div>

        {tab === "overview" && (
          <div>
            <div className="panel">
              <div className="form-grid" style={{ marginBottom: 12 }}>
                <div className="field">
                  <label>Lifecycle Status</label>
                  <select className="select" value={status} onChange={(e) => setStatus(e.target.value)}>
                    {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
                  </select>
                </div>
                <div className="field">
                  <label>Launch Wave</label>
                  <select className="select" value={wave} onChange={(e) => setWave(e.target.value as any)}>
                    {["W1", "W2", "W3", "W4", "W5"].map((w) => <option key={w} value={w}>{w}</option>)}
                  </select>
                </div>
              </div>
              <button className="btn btn-primary btn-sm" disabled={saving} onClick={saveManifest}>
                Save Status / Wave
              </button>
            </div>

            <div className="panel">
              <h3 style={{ marginTop: 0 }}>Real-World Use Cases (Why People Keep It Installed)</h3>
              <ul style={{ margin: "6px 0 14px", paddingLeft: 20 }}>
                {app.realUseCases.map((u) => <li key={u} style={{ marginBottom: 6 }}>{u}</li>)}
              </ul>
              <h4>Core Offline Features ($0 Server Cost)</h4>
              <ul style={{ margin: "6px 0 14px", paddingLeft: 20 }}>
                {app.coreFeatures.map((f) => <li key={f} style={{ marginBottom: 4 }}>{f}</li>)}
              </ul>
              <div style={{ fontSize: 13, color: "var(--muted)" }}>
                <strong>Retention Hook:</strong> {app.retentionHook}<br />
                <strong>Design Archetype (Anti-Clone):</strong> {app.designIdentity.archetype} — {app.designIdentity.navigationPattern}<br />
                <strong>Android Package:</strong> <code>{app.androidPackage}</code> · <strong>iOS Bundle:</strong> <code>{app.iosBundleId}</code>
              </div>
              <div style={{ display: "flex", gap: 10, marginTop: 14, flexWrap: "wrap" }}>
                <a className="btn btn-sm" href={`/site-preview/apps/${app.slug}/index.html`} target="_blank" rel="noreferrer">
                  Preview Landing Page ↗
                </a>
                <a className="btn btn-sm" href={`/site-preview/privacy/${app.slug}/index.html`} target="_blank" rel="noreferrer">
                  Preview Privacy Policy ↗
                </a>
              </div>
            </div>

            <div className="panel">
              <h3 style={{ marginTop: 0 }}>16-Point Store Readiness Gate ({app.readiness.passed}/{app.readiness.total})</h3>
              <div className="check-grid">
                {app.readiness.checks.map((c) => (
                  <div key={c.key} className="check-item" style={{ cursor: "default" }}>
                    <span style={{ color: c.ok ? "var(--green)" : "var(--amber)", fontWeight: 800 }}>
                      {c.ok ? "✓" : "○"}
                    </span>
                    <span style={{ fontSize: 12.5 }}>{c.label}</span>
                  </div>
                ))}
              </div>
            </div>
          </div>
        )}

        {tab === "admob" && (
          <div>
            <div className="panel">
              <h3 style={{ marginTop: 0 }}>Monetization Strategy</h3>
              <p style={{ margin: "4px 0" }}><strong>Formats:</strong> {app.admob.formats.join(", ")}</p>
              <p style={{ margin: "4px 0" }}><strong>Rewarded Video Hook:</strong> {app.admob.rewardedHook}</p>
              <p style={{ margin: "4px 0" }}><strong>Interstitial Trigger:</strong> {app.admob.interstitialTrigger} ({app.admob.interstitialCooldownSec}s cooldown)</p>
              {app.optionalAiAddon.enabled && (
                <p style={{ margin: "6px 0", color: "var(--accent)" }}>
                  <strong>Optional Rewarded-Ad AI:</strong> {app.optionalAiAddon.description}
                </p>
              )}
            </div>

            <div className="panel">
              <h3 style={{ marginTop: 0 }}>Android AdMob Unit IDs</h3>
              <div className="form-grid">
                {(["appId", "bannerUnitId", "interstitialUnitId", "rewardedUnitId", "appOpenUnitId"] as const).map((k) => (
                  <div key={k} className="field">
                    <label>{k}</label>
                    <input
                      className="input"
                      value={androidIds[k]}
                      onChange={(e) => setAndroidIds({ ...androidIds, [k]: e.target.value })}
                    />
                  </div>
                ))}
              </div>
              <h3 style={{ marginTop: 18 }}>iOS AdMob Unit IDs</h3>
              <div className="form-grid">
                {(["appId", "bannerUnitId", "interstitialUnitId", "rewardedUnitId", "appOpenUnitId"] as const).map((k) => (
                  <div key={k} className="field">
                    <label>{k}</label>
                    <input
                      className="input"
                      value={iosIds[k]}
                      onChange={(e) => setIosIds({ ...iosIds, [k]: e.target.value })}
                    />
                  </div>
                ))}
              </div>
            </div>

            <div className="panel">
              <h3 style={{ marginTop: 0 }}>Compliance Checklist</h3>
              <div className="check-grid" style={{ marginBottom: 14 }}>
                {(
                  [
                    ["offlineCoreVerified", "Offline Airplane QA Passed"],
                    ["umpConsentWired", "Google UMP Consent Wired"],
                    ["iosAttWired", "iOS ATT Prompt Wired"],
                    ["appAdsTxtVerified", "app-ads.txt Verified"],
                    ["playDataSafetyDone", "Play Data Safety Submitted"],
                    ["iosPrivacyNutritionDone", "iOS Privacy Nutrition Done"],
                    ["keystoreBackedUp", "Keystore Backed Up Offsite"]
                  ] as const
                ).map(([key, label]) => (
                  <label key={key} className="check-item">
                    <input
                      type="checkbox"
                      checked={Boolean(compliance[key])}
                      onChange={(e) => setCompliance({ ...compliance, [key]: e.target.checked })}
                    />
                    <span style={{ fontSize: 12.5 }}>{label}</span>
                  </label>
                ))}
                <label className="check-item">
                  <input
                    type="checkbox"
                    checked={mediationEnabled}
                    onChange={(e) => setMediationEnabled(e.target.checked)}
                  />
                  <span style={{ fontSize: 12.5 }}>AdMob Open Bidding Active</span>
                </label>
              </div>
              <button className="btn btn-primary" disabled={saving} onClick={saveManifest}>
                {saving ? "Saving..." : "Save AdMob & Compliance"}
              </button>
            </div>
          </div>
        )}

        {tab === "store" && (
          <div className="panel">
            <h3 style={{ marginTop: 0 }}>Play Store &amp; App Store Listing</h3>
            <div className="form-grid" style={{ marginBottom: 12 }}>
              <div className="field">
                <label>Play Store Title ({playTitle.length}/30)</label>
                <input className="input" maxLength={30} value={playTitle} onChange={(e) => setPlayTitle(e.target.value)} />
              </div>
              <div className="field">
                <label>iOS Subtitle ({appStoreSubtitle.length}/30)</label>
                <input className="input" maxLength={30} value={appStoreSubtitle} onChange={(e) => setAppStoreSubtitle(e.target.value)} />
              </div>
            </div>
            <div className="field" style={{ marginBottom: 12 }}>
              <label>Play Short Description ({playShortDescription.length}/80)</label>
              <input className="input" maxLength={80} value={playShortDescription} onChange={(e) => setPlayShortDescription(e.target.value)} />
            </div>
            <div className="field" style={{ marginBottom: 14 }}>
              <label>Full Store Description ({fullDescription.length}/4000)</label>
              <textarea
                className="textarea"
                rows={10}
                value={fullDescription}
                onChange={(e) => setFullDescription(e.target.value)}
              />
            </div>

            <h4>Visual Store Assets Progress</h4>
            <div className="form-grid" style={{ marginBottom: 14 }}>
              <label className="check-item">
                <input
                  type="checkbox"
                  checked={assets.featureGraphicReady}
                  onChange={(e) => setAssets({ ...assets, featureGraphicReady: e.target.checked })}
                />
                <span>Feature Graphic (1024×500) Ready</span>
              </label>
              <div className="field">
                <label>Android Screenshots (target 6+)</label>
                <input
                  className="input"
                  type="number"
                  min={0}
                  value={assets.androidScreenshotsCount}
                  onChange={(e) => setAssets({ ...assets, androidScreenshotsCount: Number(e.target.value) })}
                />
              </div>
              <div className="field">
                <label>iOS Screenshots (target 6+)</label>
                <input
                  className="input"
                  type="number"
                  min={0}
                  value={assets.iosScreenshotsCount}
                  onChange={(e) => setAssets({ ...assets, iosScreenshotsCount: Number(e.target.value) })}
                />
              </div>
            </div>
            <button className="btn btn-primary" disabled={saving} onClick={saveManifest}>
              {saving ? "Saving..." : "Save Listing & Assets"}
            </button>
          </div>
        )}

        {tab === "metrics" && (
          <div className="panel">
            <h3 style={{ marginTop: 0 }}>Log Monthly AdMob Earnings &amp; DAU</h3>
            <div className="form-grid" style={{ marginBottom: 16 }}>
              <div className="field">
                <label>Month (YYYY-MM)</label>
                <input className="input" value={month} onChange={(e) => setMonth(e.target.value)} />
              </div>
              <div className="field">
                <label>Daily Active Users (DAU)</label>
                <input className="input" type="number" min={0} value={dau} onChange={(e) => setDau(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>Monthly Active Users (MAU)</label>
                <input className="input" type="number" min={0} value={mau} onChange={(e) => setMau(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>Total Lifetime Installs</label>
                <input className="input" type="number" min={0} value={installsTotal} onChange={(e) => setInstallsTotal(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>Android 30d Revenue (USD)</label>
                <input className="input" type="number" step="0.01" min={0} value={androidRev} onChange={(e) => setAndroidRev(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>iOS 30d Revenue (USD)</label>
                <input className="input" type="number" step="0.01" min={0} value={iosRev} onChange={(e) => setIosRev(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>Blended eCPM (USD)</label>
                <input className="input" type="number" step="0.01" min={0} value={avgEcpmUsd} onChange={(e) => setAvgEcpmUsd(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>Store Rating (0–5)</label>
                <input className="input" type="number" step="0.1" min={0} max={5} value={storeRating} onChange={(e) => setStoreRating(Number(e.target.value))} />
              </div>
              <div className="field">
                <label>Crash-Free Rate (%)</label>
                <input className="input" type="number" step="0.1" min={0} max={100} value={crashFreePct} onChange={(e) => setCrashFreePct(Number(e.target.value))} />
              </div>
            </div>
            <div style={{ marginBottom: 14, fontSize: 13, color: "var(--muted)" }}>
              Computed Total 30d: <strong style={{ color: "var(--green)" }}>${(androidRev + iosRev).toFixed(2)}</strong> · Computed ARPDAU:{" "}
              <strong>${dau > 0 ? ((androidRev + iosRev) / (dau * 30)).toFixed(4) : "0.0000"}/DAU/day</strong>
            </div>
            <button className="btn btn-primary" disabled={saving} onClick={saveMetrics}>
              {saving ? "Saving..." : "Save Earnings Snapshot"}
            </button>

            {app.metrics.history.length > 0 && (
              <div style={{ marginTop: 20 }}>
                <h4>Monthly History</h4>
                <table>
                  <thead>
                    <tr>
                      <th>Month</th>
                      <th>DAU</th>
                      <th>eCPM</th>
                      <th>Android</th>
                      <th>iOS</th>
                      <th>Total</th>
                    </tr>
                  </thead>
                  <tbody>
                    {app.metrics.history.map((h) => (
                      <tr key={h.month}>
                        <td>{h.month}</td>
                        <td>{h.dau.toLocaleString()}</td>
                        <td>${h.ecpmUsd.toFixed(2)}</td>
                        <td>${h.androidRevenueUsd.toFixed(2)}</td>
                        <td>${h.iosRevenueUsd.toFixed(2)}</td>
                        <td style={{ fontWeight: 700, color: "var(--green)" }}>${h.totalRevenueUsd.toFixed(2)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
};
