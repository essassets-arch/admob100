import React, { useCallback, useEffect, useMemo, useState } from "react";
import { AppInspectorDrawer } from "./components/AppInspectorDrawer";
import { EarningsView } from "./components/EarningsView";
import { LogoGalleryView } from "./components/LogoGalleryView";
import { Pagination } from "./components/Pagination";
import { SitemapComplianceView } from "./components/SitemapComplianceView";
import { MasterDesignStudioView } from "./design-studio/MasterDesignStudioView";
import type { AppRecord, PortfolioPayload } from "./types";

type MainTab = "studio" | "matrix" | "earnings" | "logos" | "sitemap";

function readInitialTab(): MainTab {
  const hash = window.location.hash.replace("#", "").toLowerCase();
  if (hash === "design-studio" || hash === "studio") return "studio";
  if (hash === "earnings") return "earnings";
  if (hash === "logos") return "logos";
  if (hash === "sitemap") return "sitemap";
  if (hash === "matrix") return "matrix";
  return "studio";
}

export const App: React.FC = () => {
  const [data, setData] = useState<PortfolioPayload | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<MainTab>(readInitialTab);

  const [search, setSearch] = useState("");
  const [waveFilter, setWaveFilter] = useState("ALL");
  const [catFilter, setCatFilter] = useState("ALL");
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [backupFilter, setBackupFilter] = useState("ALL");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const [selected, setSelected] = useState<{
    app: AppRecord;
    tab: "overview" | "admob" | "store" | "metrics";
  } | null>(null);
  const [toast, setToast] = useState<string | null>(null);

  const notify = useCallback((msg: string) => {
    setToast(msg);
    setTimeout(() => setToast((cur) => (cur === msg ? null : cur)), 3400);
  }, []);

  const loadPortfolio = useCallback(async () => {
    try {
      const res = await fetch("/api/portfolio");
      if (!res.ok) throw new Error(`API HTTP ${res.status}`);
      const json = (await res.json()) as PortfolioPayload;
      setData(json);
      setError(null);
    } catch (e: any) {
      setError(e?.message ?? "Failed to connect to local Ops API");
    }
  }, []);

  useEffect(() => {
    loadPortfolio();
  }, [loadPortfolio]);

  useEffect(() => {
    setPage(1);
  }, [search, waveFilter, catFilter, statusFilter, backupFilter]);

  const categories = useMemo(
    () => (data ? Array.from(new Set(data.apps.map((a) => a.category))) : []),
    [data]
  );

  const filteredApps = useMemo(() => {
    if (!data) return [];
    const q = search.trim().toLowerCase();
    return data.apps.filter((app) => {
      if (waveFilter !== "ALL" && app.wave !== waveFilter) return false;
      if (catFilter !== "ALL" && app.category !== catFilter) return false;
      if (statusFilter !== "ALL" && app.status !== statusFilter) return false;
      if (backupFilter !== "ALL" && app.backupStrategy.tier !== backupFilter) return false;
      if (!q) return true;
      return (
        app.id.includes(q) ||
        app.name.toLowerCase().includes(q) ||
        app.tagline.toLowerCase().includes(q) ||
        app.category.toLowerCase().includes(q) ||
        app.realUseCases.some((u) => u.toLowerCase().includes(q)) ||
        app.storeListing.keywords.some((k) => k.toLowerCase().includes(q))
      );
    });
  }, [data, search, waveFilter, catFilter, statusFilter, backupFilter]);

  const pagedApps = useMemo(() => {
    const start = (page - 1) * pageSize;
    return filteredApps.slice(start, start + pageSize);
  }, [filteredApps, page, pageSize]);

  const kpis = useMemo(() => {
    const apps = data?.apps ?? [];
    const iconsReady = apps.filter((a) => a.assets.iconReady).length;
    const liveCount = apps.filter((a) => a.status === "live_android" || a.status === "live_both" || a.status === "iterating").length;
    const rev30d = apps.reduce((s, a) => s + a.metrics.totalRevenue30dUsd, 0);
    const totalDau = apps.reduce((s, a) => s + a.metrics.dau, 0);
    const avgReadiness = apps.length > 0 ? Math.round(apps.reduce((s, a) => s + a.readiness.pct, 0) / apps.length) : 0;
    const driveApps = apps.filter((a) => a.backupStrategy.directDriveAppData).length;
    return { total: apps.length, iconsReady, liveCount, rev30d, totalDau, avgReadiness, driveApps };
  }, [data]);

  function handleSaved(updated: AppRecord, msg: string) {
    setData((prev) =>
      prev
        ? {
            ...prev,
            apps: prev.apps.map((a) => (a.id === updated.id ? updated : a))
          }
        : prev
    );
    setSelected((prev) => (prev && prev.app.id === updated.id ? { ...prev, app: updated } : prev));
    notify(msg);
  }

  if (error) {
    return (
      <div className="container">
        <div className="panel">
          <h2>Ops Dashboard Error</h2>
          <p>{error}</p>
          <button className="btn btn-primary" onClick={loadPortfolio}>Retry</button>
        </div>
      </div>
    );
  }

  if (!data) {
    return <div className="container" style={{ fontSize: 16, fontWeight: 600 }}>Loading Emperor Smart Solutions AdMob 100 Command Center…</div>;
  }

  return (
    <div>
      <header className="topbar">
        <div className="brand-block">
          <div className="brand-mark">E100</div>
          <div>
            <div className="brand-title">{data.config.studioName} — AdMob 100 Command Center</div>
            <div className="brand-sub">
              {data.config.domain} · Expo Android + iOS Monorepo · Organization Play &amp; Apple Accounts
            </div>
          </div>
        </div>
        <nav className="tabs">
          <button className={`tab-btn ${activeTab === "studio" ? "active" : ""}`} onClick={() => setActiveTab("studio")}>
            Master UI Studio (Top 10)
          </button>
          <button className={`tab-btn ${activeTab === "matrix" ? "active" : ""}`} onClick={() => setActiveTab("matrix")}>
            All 100 Apps &amp; Use Cases
          </button>
          <button className={`tab-btn ${activeTab === "earnings" ? "active" : ""}`} onClick={() => setActiveTab("earnings")}>
            Who Is Earning How Much ($)
          </button>
          <button className={`tab-btn ${activeTab === "logos" ? "active" : ""}`} onClick={() => setActiveTab("logos")}>
            100 Logos Gallery ({kpis.iconsReady})
          </button>
          <button className={`tab-btn ${activeTab === "sitemap" ? "active" : ""}`} onClick={() => setActiveTab("sitemap")}>
            Sitemap &amp; Policies ({data.sitemap?.totalUrls ?? 0})
          </button>
        </nav>
      </header>

      <main className="container">
        {activeTab === "studio" && <MasterDesignStudioView onNotify={notify} />}

        {activeTab === "matrix" && (
          <>
            <div className="kpi-grid">
              <div className="kpi-card">
                <div className="kpi-label">Portfolio Catalog</div>
                <div className="kpi-value">{kpis.total} Apps</div>
                <div className="kpi-hint">10 Categories · 100% Offline-First ($0 Server)</div>
              </div>
              <div className="kpi-card">
                <div className="kpi-label">Logos &amp; Sitemap Ready</div>
                <div className="kpi-value" style={{ color: "var(--primary)" }}>
                  {kpis.iconsReady}/100 · {data.sitemap?.totalUrls ?? 0} URLs
                </div>
                <div className="kpi-hint">1024×1024 PNG icons + 100 Privacy Policies + app-ads.txt</div>
              </div>
              <div className="kpi-card">
                <div className="kpi-label">30-Day Live Revenue</div>
                <div className="kpi-value" style={{ color: "var(--green)" }}>${kpis.rev30d.toFixed(2)}</div>
                <div className="kpi-hint">{kpis.liveCount} live apps · {kpis.totalDau.toLocaleString()} total DAU</div>
              </div>
              <div className="kpi-card">
                <div className="kpi-label">User-Owned Cloud Backup</div>
                <div className="kpi-value">{kpis.driveApps} Drive+iCloud</div>
                <div className="kpi-hint">All 100 have OS Auto Backup + Encrypted .essbackup</div>
              </div>
              <div className="kpi-card">
                <div className="kpi-label">Avg Launch Readiness</div>
                <div className="kpi-value">{kpis.avgReadiness}%</div>
                <div className="kpi-hint">16-point automated Play + App Store gate</div>
              </div>
            </div>

            <div className="panel">
              <div className="filters-bar">
                <input
                  className="input input-search"
                  placeholder="Search 100 apps by name, ID, keyword, or real use case..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
                <select className="select" value={waveFilter} onChange={(e) => setWaveFilter(e.target.value)}>
                  <option value="ALL">All Waves</option>
                  <option value="W1">Wave 1 — Pilot (10)</option>
                  <option value="W2">Wave 2 — Core (20)</option>
                  <option value="W3">Wave 3 — Expansion (25)</option>
                  <option value="W4">Wave 4 — Power Tools (27)</option>
                  <option value="W5">Wave 5 — Completion (18)</option>
                </select>
                <select className="select" value={catFilter} onChange={(e) => setCatFilter(e.target.value)}>
                  <option value="ALL">All 10 Categories</option>
                  {categories.map((c) => <option key={c} value={c}>{c}</option>)}
                </select>
                <select className="select" value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
                  <option value="ALL">All Statuses</option>
                  <option value="planned">planned</option>
                  <option value="spec">spec</option>
                  <option value="building">building</option>
                  <option value="qa">qa</option>
                  <option value="live_android">live_android</option>
                  <option value="live_both">live_both</option>
                </select>
                <select className="select" value={backupFilter} onChange={(e) => setBackupFilter(e.target.value)}>
                  <option value="ALL">All Backup Tiers</option>
                  <option value="os_plus_export_plus_drive">OS + Export + Direct Drive/iCloud</option>
                  <option value="os_plus_export">OS + Encrypted Export</option>
                </select>
              </div>

              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>App &amp; Logo</th>
                      <th>Real Use Case</th>
                      <th>Wave &amp; Status</th>
                      <th>Pages &amp; Privacy</th>
                      <th>Readiness</th>
                      <th>30d Rev</th>
                    </tr>
                  </thead>
                  <tbody>
                    {pagedApps.map((app) => (
                      <tr key={app.id} className="clickable" onClick={() => setSelected({ app, tab: "overview" })}>
                        <td style={{ minWidth: 260 }}>
                          <div className="app-cell">
                            <img className="app-icon-sm" src={`/${app.assets.iconPngPath}`} alt={app.name} loading="lazy" />
                            <div>
                              <div style={{ fontWeight: 700, fontSize: 15, color: "var(--text)" }}>#{app.id} {app.name}</div>
                              <div style={{ fontSize: 13, color: "var(--muted)" }}>{app.category}</div>
                            </div>
                          </div>
                        </td>
                        <td style={{ maxWidth: 360 }}>
                          <div style={{ fontSize: 14, color: "var(--text-secondary)" }}>{app.realUseCases[0]}</div>
                          <div style={{ fontSize: 12.5, color: "var(--muted)", marginTop: 3 }}>
                            +{app.realUseCases.length - 1} more use cases · {app.coreFeatures.length} offline features ·{" "}
                            {app.backupStrategy.directDriveAppData ? "OS + Export + Drive" : "OS + Export"}
                          </div>
                        </td>
                        <td>
                          <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                            <span className={`pill pill-${app.wave.toLowerCase()}`}>{app.wave}</span>
                            <span className={`pill ${app.status.startsWith("live") ? "pill-live" : ""}`}>{app.status}</span>
                          </div>
                          <div style={{ fontSize: 12, color: "var(--muted)", marginTop: 4 }}>{app.admob.formats.join(", ")}</div>
                        </td>
                        <td onClick={(e) => e.stopPropagation()}>
                          <div className="quick-links">
                            <a className="quick-link" href={`/site-preview/apps/${app.slug}/index.html`} target="_blank" rel="noreferrer">
                              App Page ↗
                            </a>
                            <a className="quick-link" href={`/site-preview/privacy/${app.slug}/index.html`} target="_blank" rel="noreferrer">
                              Privacy ↗
                            </a>
                          </div>
                        </td>
                        <td>
                          <div style={{ fontSize: 13, fontWeight: 700, marginBottom: 4, color: "var(--text)" }}>
                            {app.readiness.passed}/{app.readiness.total} ({app.readiness.pct}%)
                          </div>
                          <div className="progress-track">
                            <div className="progress-fill" style={{ width: `${app.readiness.pct}%` }} />
                          </div>
                        </td>
                        <td style={{ fontWeight: 800, fontFamily: "var(--font-mono)", color: app.metrics.totalRevenue30dUsd > 0 ? "var(--green)" : "var(--muted)" }}>
                          ${app.metrics.totalRevenue30dUsd.toFixed(2)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <Pagination
                totalItems={filteredApps.length}
                page={page}
                pageSize={pageSize}
                onPageChange={setPage}
                onPageSizeChange={setPageSize}
                itemLabel="apps"
              />
            </div>
          </>
        )}

        {activeTab === "earnings" && (
          <EarningsView apps={data.apps} onSelectApp={(app, tab) => setSelected({ app, tab: tab ?? "metrics" })} />
        )}

        {activeTab === "logos" && (
          <LogoGalleryView apps={data.apps} onSelectApp={(app) => setSelected({ app, tab: "overview" })} />
        )}

        {activeTab === "sitemap" && (
          <SitemapComplianceView
            data={data}
            onSelectApp={(app) => setSelected({ app, tab: "overview" })}
            onRefresh={loadPortfolio}
            onNotify={notify}
          />
        )}
      </main>

      {selected && (
        <AppInspectorDrawer
          app={selected.app}
          initialTab={selected.tab}
          onClose={() => setSelected(null)}
          onSaved={handleSaved}
        />
      )}

      {toast && <div className="toast">{toast}</div>}
    </div>
  );
};
