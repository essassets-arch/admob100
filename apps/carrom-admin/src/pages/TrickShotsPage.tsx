import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatNum } from "../api";
import { ErrorCard, Modal, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import type { AdminRole, TrickShotLevel } from "../types";

export const TrickShotsPage: React.FC<{
  role: AdminRole;
  refreshSignal: number;
  onToast: (kind: "success" | "error", msg: string) => void;
}> = ({ role, refreshSignal, onToast }) => {
  const [levels, setLevels] = useState<TrickShotLevel[]>([]);
  const [chapter, setChapter] = useState("ALL");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [editing, setEditing] = useState<TrickShotLevel | null>(null);
  const [saving, setSaving] = useState(false);

  const canEdit = role === "OWNER" || role === "LIVE_OPS";

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const res = await adminRequest<{ levels: TrickShotLevel[] }>("/v1/admin/trick-shots");
      setLevels(res.levels);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load Trick Shots.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  async function handleSave() {
    if (!editing) return;
    if (Number(editing.parShots) > Number(editing.maxShots)) {
      onToast("error", "Par shots cannot be greater than max allowed shots.");
      return;
    }
    setSaving(true);
    try {
      await adminRequest(`/v1/admin/trick-shots/${editing.id}`, {
        method: "PUT",
        body: {
          parShots: Number(editing.parShots),
          maxShots: Number(editing.maxShots),
          coinReward: Number(editing.coinReward),
          enabled: editing.enabled,
        },
      });
      onToast("success", `Updated Level #${editing.id} (${editing.title}).`);
      setEditing(null);
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update level.");
    } finally {
      setSaving(false);
    }
  }

  if (error) return <ErrorCard message={error} onRetry={load} />;

  const shown = chapter === "ALL" ? levels : levels.filter((l) => String(l.chapter) === chapter);
  const totalClears = levels.reduce((s, l) => s + l.analytics.clears, 0);
  const total3Star = levels.reduce((s, l) => s + l.analytics.stars3, 0);

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Trick Shots Manager</h2>
          <p className="cc-page-sub">Track level completion funnel, star ratings, average shots, and tune rewards across all 20 levels.</p>
        </div>
        <select className="cc-select" style={{ width: 190 }} value={chapter} onChange={(e) => setChapter(e.target.value)}>
          <option value="ALL">All 3 Chapters (20)</option>
          <option value="1">Chapter 1: Fundamentals</option>
          <option value="2">Chapter 2: Cushion & Queen</option>
          <option value="3">Chapter 3: Grandmaster</option>
        </select>
      </div>

      <div className="cc-kpi-grid">
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Active Levels</span></div>
          <div className="cc-kpi-val">{levels.filter((l) => l.enabled).length} / {levels.length}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Total Level Clears</span></div>
          <div className="cc-kpi-val">{formatNum(totalClears)}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>3-Star Mastery Rate</span></div>
          <div className="cc-kpi-val">{totalClears > 0 ? `${Math.round((total3Star / totalClears) * 100)}%` : "0%"}</div>
        </div>
      </div>

      <div className="cc-card">
        {loading && levels.length === 0 ? (
          <SkeletonRows rows={8} cols={7} />
        ) : (
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead>
                <tr>
                  <th>Level</th>
                  <th>Rules</th>
                  <th className="right">Par / Max</th>
                  <th className="right">Reward</th>
                  <th className="right">Clears & Avg Shots</th>
                  <th className="right">1★ / 2★ / 3★</th>
                  <th>Status</th>
                  <th className="right">Edit</th>
                </tr>
              </thead>
              <tbody>
                {shown.map((l) => (
                  <tr key={l.id}>
                    <td>
                      <div className="cc-cell-primary">#{l.id} · {l.title}</div>
                      <div className="cc-cell-sub">Chapter {l.chapter} · {l.pieceCount} pieces</div>
                    </td>
                    <td>
                      {l.requireQueenCover ? (
                        <StatusBadge tone="danger" label="Queen Cover" />
                      ) : (
                        <StatusBadge tone="neutral" label="Standard" />
                      )}
                    </td>
                    <td className="right mono">{l.parShots} / {l.maxShots}</td>
                    <td className="right mono">{formatNum(l.coinReward)}</td>
                    <td className="right mono">
                      {formatNum(l.analytics.clears)} clears {l.analytics.avgShots > 0 ? `(${l.analytics.avgShots} avg)` : ""}
                    </td>
                    <td className="right mono">
                      {l.analytics.stars1} / {l.analytics.stars2} / {l.analytics.stars3}
                    </td>
                    <td>
                      <StatusBadge tone={l.enabled ? "success" : "warning"} label={l.enabled ? "Live" : "Disabled"} />
                    </td>
                    <td className="right">
                      <button type="button" className="cc-btn cc-btn-sm" disabled={!canEdit} onClick={() => setEditing({ ...l })}>
                        Edit
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {editing ? (
        <Modal
          title={`Level #${editing.id} — ${editing.title}`}
          subtitle="Adjust par shots, max allowed shots, coin reward, or temporarily disable this level."
          onClose={() => setEditing(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setEditing(null)}>Cancel</button>
              <button
                type="button"
                className="cc-btn cc-btn-primary"
                disabled={saving || Number(editing.parShots) > Number(editing.maxShots)}
                onClick={handleSave}
              >
                {saving ? "Saving..." : "Save Level"}
              </button>
            </>
          }
        >
          {Number(editing.parShots) > Number(editing.maxShots) ? (
            <div style={{ color: "var(--danger, #dc2626)", fontSize: 13, marginBottom: 8 }}>
              Par shots cannot be higher than max allowed shots.
            </div>
          ) : null}
          <div className="cc-form-grid-3">
            <div className="cc-field">
              <label className="cc-label">Par Shots (3★)</label>
              <input type="number" min={1} max={10} className="cc-input mono" value={editing.parShots} onChange={(e) => setEditing({ ...editing, parShots: Number(e.target.value) })} />
            </div>
            <div className="cc-field">
              <label className="cc-label">Max Shots</label>
              <input type="number" min={1} max={15} className="cc-input mono" value={editing.maxShots} onChange={(e) => setEditing({ ...editing, maxShots: Number(e.target.value) })} />
            </div>
            <div className="cc-field">
              <label className="cc-label">Coin Reward</label>
              <input type="number" min={0} max={50000} className="cc-input mono" value={editing.coinReward} onChange={(e) => setEditing({ ...editing, coinReward: Number(e.target.value) })} />
            </div>
          </div>
          <label className="cc-switch">
            <input type="checkbox" checked={editing.enabled} onChange={(e) => setEditing({ ...editing, enabled: e.target.checked })} />
            <span className="cc-switch-track" />
            <span>Level Active for Players</span>
          </label>
        </Modal>
      ) : null}
    </>
  );
};
