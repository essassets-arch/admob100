import React, { useEffect, useMemo, useState } from "react";
import type { AppRecord } from "../types";
import { Pagination } from "./Pagination";

interface Props {
  apps: AppRecord[];
  onSelectApp: (app: AppRecord, tab?: "overview" | "admob" | "store" | "metrics") => void;
}

type SimMode = "live" | "solid_m18" | "strong_m18";

function simulateRow(app: AppRecord, mode: SimMode) {
  if (mode === "live") {
    return {
      dau: app.metrics.dau,
      androidRev: app.metrics.androidRevenue30dUsd,
      iosRev: app.metrics.iosRevenue30dUsd,
      totalRev: app.metrics.totalRevenue30dUsd,
      ecpm: app.metrics.avgEcpmUsd,
      arpdau: app.metrics.arpdauUsd
    };
  }

  const n = parseInt(app.id, 10);
  const rankSeed = ((n * 37) % 100) + 1;
  const isWinner = rankSeed <= (mode === "strong_m18" ? 15 : 10);
  const isSteady = !isWinner && rankSeed <= (mode === "strong_m18" ? 50 : 35);

  const tierBoost = app.tier1Potential === "High" ? 1.25 : 0.85;
  const catBoost = app.categoryIndex === 4 || app.categoryIndex === 3 || app.categoryIndex === 9 ? 1.2 : 1.0;

  let dau = isWinner
    ? mode === "strong_m18"
      ? 1100 + (n % 9) * 140
      : 420 + (n % 7) * 55
    : isSteady
      ? mode === "strong_m18"
        ? 180 + (n % 11) * 18
        : 95 + (n % 9) * 12
      : mode === "strong_m18"
        ? 22 + (n % 15) * 2
        : 10 + (n % 12);

  dau = Math.round(dau * (app.wave === "W1" ? 1.25 : 1));
  const baseArpdau = mode === "strong_m18" ? 0.022 : 0.014;
  const arpdau = Number((baseArpdau * tierBoost * catBoost).toFixed(4));
  const totalRev = Number((dau * arpdau * 30).toFixed(2));
  const iosShare = mode === "strong_m18" ? 0.44 : 0.3;
  const iosRev = Number((totalRev * iosShare).toFixed(2));
  const androidRev = Number((totalRev - iosRev).toFixed(2));
  const ecpm = Number((mode === "strong_m18" ? 6.8 * tierBoost : 3.9 * tierBoost).toFixed(2));
  return { dau, androidRev, iosRev, totalRev, ecpm, arpdau };
}

export const EarningsView: React.FC<Props> = ({ apps, onSelectApp }) => {
  const [mode, setMode] = useState<SimMode>("live");
  const [catFilter, setCatFilter] = useState("ALL");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const categories = useMemo(() => Array.from(new Set(apps.map((a) => a.category))), [apps]);

  useEffect(() => {
    setPage(1);
  }, [mode, catFilter]);

  const rows = useMemo(() => {
    return apps
      .map((app) => ({ app, sim: simulateRow(app, mode) }))
      .filter((r) => catFilter === "ALL" || r.app.category === catFilter)
      .sort((a, b) => b.sim.totalRev - a.sim.totalRev || b.sim.dau - a.sim.dau);
  }, [apps, mode, catFilter]);

  const pagedRows = useMemo(() => {
    const start = (page - 1) * pageSize;
    return rows.slice(start, start + pageSize);
  }, [rows, page, pageSize]);

  const totals = useMemo(() => {
    const totalRev = rows.reduce((s, r) => s + r.sim.totalRev, 0);
    const androidRev = rows.reduce((s, r) => s + r.sim.androidRev, 0);
    const iosRev = rows.reduce((s, r) => s + r.sim.iosRev, 0);
    const totalDau = rows.reduce((s, r) => s + r.sim.dau, 0);
    const payingApps = rows.filter((r) => r.sim.totalRev > 0).length;
    const blendedArpdau = totalDau > 0 ? totalRev / (totalDau * 30) : 0;
    return { totalRev, androidRev, iosRev, totalDau, payingApps, blendedArpdau };
  }, [rows]);

  const byCategory = useMemo(() => {
    const map = new Map<string, { category: string; rev: number; dau: number; count: number }>();
    for (const r of rows) {
      const cur = map.get(r.app.category) ?? { category: r.app.category, rev: 0, dau: 0, count: 0 };
      cur.rev += r.sim.totalRev;
      cur.dau += r.sim.dau;
      cur.count += 1;
      map.set(r.app.category, cur);
    }
    return Array.from(map.values()).sort((a, b) => b.rev - a.rev);
  }, [rows]);

  const maxCatRev = Math.max(1, ...byCategory.map((c) => c.rev));

  return (
    <div>
      <div className="panel" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", flexWrap: "wrap", gap: 14 }}>
        <div>
          <h2 style={{ margin: "0 0 4px" }}>Who Is Earning How Much — AdMob Revenue Leaderboard</h2>
          <div style={{ color: "var(--muted)", fontSize: 14 }}>
            {mode === "live"
              ? "Live AdMob revenue stored inside registry/apps/*.json. Click any app to log monthly earnings."
              : mode === "solid_m18"
                ? "SIMULATION: Realistic Month-18 Solid Indie Power-Law Distribution (65 small / 25 steady / 10 winners — not live revenue)."
                : "SIMULATION: Strong Execution Month-18 Power-Law (Android + iOS + Rewarded + Mediation — not live revenue)."}
          </div>
        </div>
        <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
          <button className={`btn btn-sm ${mode === "live" ? "btn-primary" : ""}`} onClick={() => setMode("live")}>
            Live Registry Data
          </button>
          <button className={`btn btn-sm ${mode === "solid_m18" ? "btn-primary" : ""}`} onClick={() => setMode("solid_m18")}>
            Sim: Realistic M18
          </button>
          <button className={`btn btn-sm ${mode === "strong_m18" ? "btn-primary" : ""}`} onClick={() => setMode("strong_m18")}>
            Sim: Strong M18
          </button>
          <a className="btn btn-sm" href="/api/export/earnings.csv" download>
            Export CSV
          </a>
        </div>
      </div>

      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-label">30-Day AdMob Revenue</div>
          <div className="kpi-value" style={{ color: "var(--green)" }}>
            ${totals.totalRev.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
          </div>
          <div className="kpi-hint">
            Annualized run-rate: ${(totals.totalRev * 12).toLocaleString(undefined, { maximumFractionDigits: 0 })}/yr
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Android vs. iOS Split</div>
          <div className="kpi-value" style={{ fontSize: 22 }}>
            ${totals.androidRev.toFixed(0)} <span style={{ color: "var(--muted)" }}>/</span> ${totals.iosRev.toFixed(0)}
          </div>
          <div className="kpi-hint">
            Android {totals.totalRev > 0 ? Math.round((totals.androidRev / totals.totalRev) * 100) : 0}% · iOS{" "}
            {totals.totalRev > 0 ? Math.round((totals.iosRev / totals.totalRev) * 100) : 0}%
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Total Portfolio DAU</div>
          <div className="kpi-value">{totals.totalDau.toLocaleString()}</div>
          <div className="kpi-hint">Blended ARPDAU: ${totals.blendedArpdau.toFixed(4)}/day</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Earning Apps</div>
          <div className="kpi-value">
            {totals.payingApps} <span style={{ color: "var(--muted)", fontSize: 18 }}>/ {rows.length}</span>
          </div>
          <div className="kpi-hint">Top 10 apps typically drive 60–80% of portfolio income</div>
        </div>
      </div>

      <div className="panel">
        <h3 style={{ marginTop: 0, marginBottom: 14 }}>Earnings by Category (10 Categories)</h3>
        {byCategory.map((c) => (
          <div key={c.category} className="bar-row">
            <div className="bar-label" title={c.category}>{c.category}</div>
            <div className="bar-bg">
              <div className="bar-val" style={{ width: `${Math.max(c.rev > 0 ? 3 : 0, (c.rev / maxCatRev) * 100)}%` }} />
            </div>
            <div className="bar-num">${c.rev.toFixed(2)}</div>
          </div>
        ))}
      </div>

      <div className="panel">
        <div className="filters-bar" style={{ justifyContent: "space-between" }}>
          <h3 style={{ margin: 0 }}>All 100 Apps Earnings Ranking</h3>
          <select className="select" value={catFilter} onChange={(e) => setCatFilter(e.target.value)}>
            <option value="ALL">All 10 Categories</option>
            {categories.map((c) => (
              <option key={c} value={c}>{c}</option>
            ))}
          </select>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Rank</th>
                <th>App</th>
                <th>Category</th>
                <th>Wave</th>
                <th>DAU</th>
                <th>eCPM</th>
                <th>ARPDAU</th>
                <th>Android 30d</th>
                <th>iOS 30d</th>
                <th>Total 30d</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {pagedRows.map((r, i) => {
                const rank = (page - 1) * pageSize + i + 1;
                return (
                  <tr key={r.app.id} className="clickable" onClick={() => onSelectApp(r.app, "metrics")}>
                    <td style={{ fontWeight: 800, color: rank <= 10 ? "var(--amber)" : "var(--muted)" }}>#{rank}</td>
                    <td>
                      <div className="app-cell">
                        <img className="app-icon-sm" src={`/${r.app.assets.iconPngPath}`} alt={r.app.name} loading="lazy" />
                        <div>
                          <div style={{ fontWeight: 700, color: "var(--text)" }}>#{r.app.id} {r.app.name}</div>
                          <div style={{ fontSize: 12.5, color: "var(--muted)" }}>{r.app.admob.formats.join(" · ")}</div>
                        </div>
                      </div>
                    </td>
                    <td style={{ color: "var(--text-secondary)" }}>{r.app.category}</td>
                    <td><span className={`pill pill-${r.app.wave.toLowerCase()}`}>{r.app.wave}</span></td>
                    <td style={{ fontFamily: "var(--font-mono)" }}>{r.sim.dau.toLocaleString()}</td>
                    <td style={{ fontFamily: "var(--font-mono)" }}>${r.sim.ecpm.toFixed(2)}</td>
                    <td style={{ fontFamily: "var(--font-mono)" }}>${r.sim.arpdau.toFixed(4)}</td>
                    <td style={{ fontFamily: "var(--font-mono)" }}>${r.sim.androidRev.toFixed(2)}</td>
                    <td style={{ fontFamily: "var(--font-mono)" }}>${r.sim.iosRev.toFixed(2)}</td>
                    <td style={{ fontWeight: 800, fontFamily: "var(--font-mono)", color: r.sim.totalRev > 0 ? "var(--green)" : "var(--muted)" }}>
                      ${r.sim.totalRev.toFixed(2)}
                    </td>
                    <td>
                      <button
                        className="btn btn-sm"
                        onClick={(e) => {
                          e.stopPropagation();
                          onSelectApp(r.app, "metrics");
                        }}
                      >
                        Log $
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        <Pagination
          totalItems={rows.length}
          page={page}
          pageSize={pageSize}
          onPageChange={setPage}
          onPageSizeChange={setPageSize}
          itemLabel="apps"
        />
      </div>
    </div>
  );
};
