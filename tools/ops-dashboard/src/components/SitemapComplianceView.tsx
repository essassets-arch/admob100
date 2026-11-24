import React, { useEffect, useMemo, useState } from "react";
import type { AppRecord, PortfolioPayload } from "../types";
import { Pagination } from "./Pagination";

interface Props {
  data: PortfolioPayload;
  onSelectApp: (app: AppRecord) => void;
  onRefresh: () => Promise<void>;
  onNotify: (msg: string) => void;
}

export const SitemapComplianceView: React.FC<Props> = ({ data, onSelectApp, onRefresh, onNotify }) => {
  const [typeFilter, setTypeFilter] = useState("ALL");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);

  const [domain, setDomain] = useState(data.config.domain);
  const [pubId, setPubId] = useState(data.config.admob.publisherId);
  const [supportEmail, setSupportEmail] = useState(data.config.supportEmail);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    setPage(1);
  }, [typeFilter, search]);

  const entries = useMemo(() => {
    const all = data.sitemap?.entries ?? [];
    const q = search.trim().toLowerCase();
    return all.filter((e) => {
      if (typeFilter !== "ALL" && e.type !== typeFilter) return false;
      if (!q) return true;
      return (
        e.loc.toLowerCase().includes(q) ||
        (e.appName ?? "").toLowerCase().includes(q) ||
        (e.appId ?? "").includes(q)
      );
    });
  }, [data.sitemap, typeFilter, search]);

  const pagedEntries = useMemo(() => {
    const start = (page - 1) * pageSize;
    return entries.slice(start, start + pageSize);
  }, [entries, page, pageSize]);

  async function saveGlobalConfigAndRegen() {
    setBusy(true);
    try {
      await fetch("/api/config", {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ domain, publisherId: pubId, supportEmail })
      });
      await fetch("/api/actions/regen-site", { method: "POST" });
      await onRefresh();
      onNotify(`Saved domain (${domain}), updated all 100 manifests, and regenerated 203 sitemap URLs + app-ads.txt!`);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div>
      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-label">Total Sitemap URLs</div>
          <div className="kpi-value">{data.sitemap?.totalUrls ?? 0}</div>
          <div className="kpi-hint">100 app landing pages + 100 privacy policies + 3 core pages</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Active Domain / Subdomain</div>
          <div className="kpi-value" style={{ fontSize: 18 }}>{data.config.domain}</div>
          <div className="kpi-hint">
            <a href="/site-preview/index.html" target="_blank" rel="noreferrer">Open Site Preview ↗</a> ·{" "}
            <a href="/site-preview/sitemap.xml" target="_blank" rel="noreferrer">sitemap.xml ↗</a>
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Cross-Promo Feed</div>
          <div className="kpi-value">{data.crossPromoFeed?.liveCount ?? 0} live</div>
          <div className="kpi-hint">
            <a href="/site-preview/portfolio/feed.json" target="_blank" rel="noreferrer">/portfolio/feed.json ↗</a>
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">AdMob Publisher ID</div>
          <div className="kpi-value" style={{ fontSize: 16, color: pubId.includes("XXXX") ? "var(--amber)" : "var(--green)" }}>
            {pubId}
          </div>
          <div className="kpi-hint">
            <a href="/site-preview/app-ads.txt" target="_blank" rel="noreferrer">Preview app-ads.txt ↗</a>
          </div>
        </div>
      </div>

      <div className="panel">
        <h3 style={{ marginTop: 0, marginBottom: 6 }}>Domain / Subdomain, Privacy Policies &amp; app-ads.txt Control</h3>
        <p style={{ color: "var(--muted)", marginTop: 0, marginBottom: 14, fontSize: 14 }}>
          Use your root domain (<code>emperorsmartsolutions.com</code>) or switch anytime to a dedicated subdomain like{" "}
          <code>apps.emperorsmartsolutions.com</code> — saving updates all 100 Privacy Policy URLs, App Landing URLs, <code>sitemap.xml</code>, and <code>app-ads.txt</code> in one click.
        </p>

        <div className="form-grid" style={{ marginBottom: 14 }}>
          <div className="field">
            <label>Domain or Subdomain (no https://)</label>
            <input
              className="input"
              value={domain}
              onChange={(e) => setDomain(e.target.value)}
              placeholder="emperorsmartsolutions.com or apps.emperorsmartsolutions.com"
            />
            <div style={{ display: "flex", gap: 6, marginTop: 4 }}>
              <button type="button" className="btn btn-sm" onClick={() => setDomain("emperorsmartsolutions.com")}>
                Use root domain
              </button>
              <button type="button" className="btn btn-sm" onClick={() => setDomain("apps.emperorsmartsolutions.com")}>
                Use apps. subdomain
              </button>
            </div>
          </div>
          <div className="field">
            <label>AdMob Publisher ID (fill whenever ready)</label>
            <input className="input" value={pubId} onChange={(e) => setPubId(e.target.value)} placeholder="pub-1234567890123456" />
          </div>
          <div className="field">
            <label>Support Email (embedded in all 100 Privacy Policies)</label>
            <input className="input" value={supportEmail} onChange={(e) => setSupportEmail(e.target.value)} />
          </div>
        </div>

        <div style={{ display: "flex", gap: 10, alignItems: "center", flexWrap: "wrap", marginBottom: 14 }}>
          <button className="btn btn-primary" disabled={busy} onClick={saveGlobalConfigAndRegen}>
            {busy ? "Regenerating 203 Pages..." : "Save Domain/Config & Regenerate All 203 Static Pages"}
          </button>
          <a className="btn" href="/site-preview/index.html" target="_blank" rel="noreferrer">
            Preview Portfolio Site ↗
          </a>
          <a className="btn" href="/site-preview/support/index.html" target="_blank" rel="noreferrer">
            Preview Support Page ↗
          </a>
          <a className="btn" href="/site-preview/delete-account/index.html" target="_blank" rel="noreferrer">
            Preview Deletion Guide ↗
          </a>
        </div>
        <div className="code-box">{data.appAdsTxt || "Run gen:site to generate app-ads.txt"}</div>
      </div>

      <div className="panel">
        <div className="filters-bar">
          <h3 style={{ margin: 0, marginRight: "auto" }}>Complete Sitemap Index ({entries.length} URLs)</h3>
          <input
            className="input input-search"
            style={{ maxWidth: 320 }}
            placeholder="Search URL, app ID, or app name..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select className="select" value={typeFilter} onChange={(e) => setTypeFilter(e.target.value)}>
            <option value="ALL">All Types ({data.sitemap?.totalUrls ?? 0})</option>
            <option value="app_landing">App Landing Pages (100)</option>
            <option value="privacy_policy">Privacy Policies (100)</option>
            <option value="home">Home</option>
            <option value="support">Support</option>
            <option value="deletion">Data Deletion</option>
          </select>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Type</th>
                <th>App</th>
                <th>Production URL ({data.config.domain})</th>
                <th>Priority</th>
                <th>Local Preview</th>
              </tr>
            </thead>
            <tbody>
              {pagedEntries.map((entry) => {
                const matchedApp = entry.appId ? data.apps.find((a) => a.id === entry.appId) : undefined;
                const previewHref = `/site-preview${entry.path === "/" ? "/index.html" : `${entry.path}index.html`}`;
                return (
                  <tr key={entry.loc}>
                    <td>
                      <span className={`pill ${entry.type === "privacy_policy" ? "pill-w3" : "pill-w1"}`}>
                        {entry.type}
                      </span>
                    </td>
                    <td>
                      {matchedApp ? (
                        <button className="btn btn-sm" onClick={() => onSelectApp(matchedApp)}>
                          #{matchedApp.id} {matchedApp.shortName}
                        </button>
                      ) : (
                        <span style={{ color: "var(--muted)", fontWeight: 600 }}>Core Site</span>
                      )}
                    </td>
                    <td style={{ fontFamily: "var(--font-mono)", fontSize: 12.5, color: "var(--text-secondary)" }}>{entry.loc}</td>
                    <td style={{ fontFamily: "var(--font-mono)" }}>{entry.priority}</td>
                    <td>
                      <a className="quick-link" href={previewHref} target="_blank" rel="noreferrer">
                        Open HTML ↗
                      </a>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        <Pagination
          totalItems={entries.length}
          page={page}
          pageSize={pageSize}
          onPageChange={setPage}
          onPageSizeChange={setPageSize}
          pageSizeOptions={[15, 25, 50, 100, 210]}
          itemLabel="sitemap URLs"
        />
      </div>
    </div>
  );
};
