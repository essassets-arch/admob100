import React, { useCallback, useEffect, useState } from "react";
import { apiFetch } from "../api";

interface RemoteConfigDto {
  gameId: string;
  maintenanceMode: boolean;
  minSupportedVersionCode: number;
  bannerInGameplayEnabled: boolean;
  botFallbackDelayMs: number;
  eventCoinMultiplier: number;
  announcementBanner: string;
  updatedBy: string;
  updatedAt: string;
}

interface ReleaseGateDto {
  id: string;
  gameId: string;
  versionName: string;
  versionCode: number;
  passedCount: number;
  totalCount: number;
  aabSizeMb: number;
  status: "PASSED" | "BLOCKED";
  verifiedAt: string;
}

export const RemoteConfigAndGatesView: React.FC<{
  gameId: string;
  mode: "remote-config" | "release-gates";
  onNotify: (msg: string) => void;
}> = ({ gameId, mode, onNotify }) => {
  const [cfg, setCfg] = useState<RemoteConfigDto | null>(null);
  const [gates, setGates] = useState<ReleaseGateDto[]>([]);
  const [saving, setSaving] = useState(false);

  const load = useCallback(async () => {
    try {
      if (mode === "remote-config") {
        const res = await apiFetch<{ config: RemoteConfigDto }>(`/v1/admin/remote-config/${encodeURIComponent(gameId)}`);
        setCfg(res.config);
      } else {
        const res = await apiFetch<{ items: ReleaseGateDto[] }>(`/v1/admin/release-gates?gameId=${encodeURIComponent(gameId)}`);
        setGates(res.items);
      }
    } catch (e) {
      onNotify(e instanceof Error ? e.message : "Failed to load configuration");
    }
  }, [gameId, mode, onNotify]);

  useEffect(() => {
    void load();
  }, [load]);

  async function saveConfig(e: React.FormEvent) {
    e.preventDefault();
    if (!cfg) return;
    setSaving(true);
    try {
      const res = await apiFetch<{ config: RemoteConfigDto }>(`/v1/admin/remote-config/${encodeURIComponent(gameId)}`, {
        method: "PUT",
        body: JSON.stringify({
          maintenanceMode: cfg.maintenanceMode,
          minSupportedVersionCode: Number(cfg.minSupportedVersionCode),
          bannerInGameplayEnabled: cfg.bannerInGameplayEnabled,
          botFallbackDelayMs: Number(cfg.botFallbackDelayMs),
          eventCoinMultiplier: Number(cfg.eventCoinMultiplier),
          announcementBanner: cfg.announcementBanner,
        }),
      });
      setCfg(res.config);
      onNotify(`Remote Config for ${gameId} published live (zero Play Store upload needed!).`);
    } catch (err) {
      onNotify(err instanceof Error ? err.message : "Failed to save remote config");
    } finally {
      setSaving(false);
    }
  }

  if (mode === "release-gates") {
    return (
      <div className="card">
        <div className="card-head">
          <div>
            <div className="card-title">15-Point Hard Pre-AAB Release Gate History</div>
            <div className="card-sub">Every Play Store bundle MUST pass PreAabReleaseGate.ps1 (15/15) before promotion</div>
          </div>
          <button type="button" className="btn btn-outline btn-sm" onClick={() => void load()}>Refresh</button>
        </div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Game ID</th><th>Version</th><th>Gates Passed</th><th>Bundle Size</th><th>Status</th><th>Verified At (UTC)</th></tr></thead>
            <tbody>
              {gates.map((g) => (
                <tr key={g.id}>
                  <td className="font-mono">{g.gameId}</td>
                  <td className="font-mono">v{g.versionName} (Build {g.versionCode})</td>
                  <td className="font-mono"><strong>{g.passedCount} / {g.totalCount}</strong></td>
                  <td className="font-mono">{g.aabSizeMb.toFixed(2)} MB</td>
                  <td><span className={`pill ${g.status === "PASSED" ? "pill-green" : "pill-red"}`}>{g.status}</span></td>
                  <td className="font-mono">{g.verifiedAt.slice(0, 19).replace("T", " ")}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    );
  }

  if (!cfg) return <div className="card">Loading Remote Config for {gameId}...</div>;

  return (
    <form className="card" onSubmit={saveConfig} style={{ display: "grid", gap: 14 }}>
      <div className="card-head">
        <div>
          <div className="card-title">Zero-Upload Remote Config &amp; Kill-Switches ({gameId})</div>
          <div className="card-sub">Changes propagate to live phones within 30s — no Play Store rebuild required</div>
        </div>
        <button type="submit" className="btn btn-primary" disabled={saving}>{saving ? "Publishing..." : "Publish Live Config"}</button>
      </div>

      <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 12 }}>
        <label style={{ display: "flex", alignItems: "center", gap: 10, padding: 12, border: "1px solid #cbd5e1", borderRadius: 8 }}>
          <input type="checkbox" checked={cfg.maintenanceMode} onChange={(e) => setCfg({ ...cfg, maintenanceMode: e.target.checked })} />
          <div><strong>Maintenance Mode Kill-Switch</strong><div className="card-sub">Gracefully pauses new online matches during upgrades</div></div>
        </label>
        <label style={{ display: "flex", alignItems: "center", gap: 10, padding: 12, border: "1px solid #cbd5e1", borderRadius: 8 }}>
          <input type="checkbox" checked={cfg.bannerInGameplayEnabled} onChange={(e) => setCfg({ ...cfg, bannerInGameplayEnabled: e.target.checked })} />
          <div><strong>Zero-Clip Banner in Gameplay</strong><div className="card-sub">Toggle bottom AdMob banner dock during active shots</div></div>
        </label>
      </div>

      <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr 1fr", gap: 12 }}>
        <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
          Force-Update Min Version Code
          <input type="number" className="input" min={1} max={9999} value={cfg.minSupportedVersionCode} onChange={(e) => setCfg({ ...cfg, minSupportedVersionCode: Number(e.target.value) })} />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
          Bot Fallback Delay (ms)
          <input type="number" className="input" min={1000} max={30000} step={500} value={cfg.botFallbackDelayMs} onChange={(e) => setCfg({ ...cfg, botFallbackDelayMs: Number(e.target.value) })} />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
          Event Coin Multiplier (1× – 5×)
          <input type="number" className="input" min={1} max={5} step={0.5} value={cfg.eventCoinMultiplier} onChange={(e) => setCfg({ ...cfg, eventCoinMultiplier: Number(e.target.value) })} />
        </label>
      </div>

      <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
        Live Lobby Announcement Banner (optional)
        <input className="input" placeholder="e.g. Diwali 2X Prize Pot Event Live!" value={cfg.announcementBanner} onChange={(e) => setCfg({ ...cfg, announcementBanner: e.target.value })} maxLength={160} />
      </label>

      <div className="card-sub font-mono">Last updated by {cfg.updatedBy} at {cfg.updatedAt}</div>
    </form>
  );
};
