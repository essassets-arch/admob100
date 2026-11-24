import React, { useEffect, useMemo, useState } from "react";
import type { AppRecord } from "../types";
import { Pagination } from "./Pagination";

interface Props {
  apps: AppRecord[];
  onSelectApp: (app: AppRecord) => void;
}

export const LogoGalleryView: React.FC<Props> = ({ apps, onSelectApp }) => {
  const [catFilter, setCatFilter] = useState("ALL");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const categories = useMemo(() => Array.from(new Set(apps.map((a) => a.category))), [apps]);

  useEffect(() => {
    setPage(1);
  }, [catFilter, search]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return apps.filter((a) => {
      if (catFilter !== "ALL" && a.category !== catFilter) return false;
      if (!q) return true;
      return (
        a.id.includes(q) ||
        a.name.toLowerCase().includes(q) ||
        a.designIdentity.iconMotif.toLowerCase().includes(q) ||
        a.designIdentity.archetype.toLowerCase().includes(q)
      );
    });
  }, [apps, catFilter, search]);

  const paged = useMemo(() => {
    const start = (page - 1) * pageSize;
    return filtered.slice(start, start + pageSize);
  }, [filtered, page, pageSize]);

  return (
    <div className="panel">
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "flex-start", flexWrap: "wrap", gap: 14, marginBottom: 16 }}>
        <div>
          <h2 style={{ margin: "0 0 4px" }}>100 Bespoke App Logos (1024×1024 PNG — Anti-Clone Audit)</h2>
          <div style={{ color: "var(--muted)", fontSize: 14 }}>
            Every single app owns a distinct vector emblem motif, unique color palette, and visual archetype. Click any logo to inspect full use cases &amp; metadata.
          </div>
        </div>
        <div className="filters-bar" style={{ marginBottom: 0 }}>
          <input
            className="input"
            style={{ width: 220 }}
            placeholder="Search app or motif..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select className="select" value={catFilter} onChange={(e) => setCatFilter(e.target.value)}>
            <option value="ALL">All 10 Categories (100 Logos)</option>
            {categories.map((c) => (
              <option key={c} value={c}>{c}</option>
            ))}
          </select>
        </div>
      </div>

      <div className="logo-grid">
        {paged.map((app) => (
          <div key={app.id} className="logo-card" onClick={() => onSelectApp(app)}>
            <img src={`/${app.assets.iconPngPath}`} alt={`${app.name} 1024px logo`} loading="lazy" />
            <div style={{ fontWeight: 700, fontSize: 14, color: "var(--text)" }}>#{app.id} {app.shortName}</div>
            <div style={{ fontSize: 12, color: "var(--muted)" }}>{app.category}</div>
            <div style={{ fontSize: 11.5, color: "var(--text-secondary)", fontWeight: 600 }}>{app.designIdentity.archetype}</div>
            <div className="swatches">
              <span className="swatch" style={{ background: app.designIdentity.primaryColor }} title={app.designIdentity.primaryColor} />
              <span className="swatch" style={{ background: app.designIdentity.secondaryColor }} title={app.designIdentity.secondaryColor} />
              <span className="swatch" style={{ background: app.designIdentity.accentColor }} title={app.designIdentity.accentColor} />
            </div>
            <span className={`pill pill-${app.wave.toLowerCase()}`}>{app.wave} · {app.designIdentity.iconMotif}</span>
          </div>
        ))}
      </div>

      <Pagination
        totalItems={filtered.length}
        page={page}
        pageSize={pageSize}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
        itemLabel="logos"
      />
    </div>
  );
};
