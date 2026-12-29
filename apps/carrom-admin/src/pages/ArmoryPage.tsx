import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatNum } from "../api";
import { ErrorCard, Modal, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import type { AdminRole, ArmoryItem } from "../types";

export const ArmoryPage: React.FC<{
  role: AdminRole;
  refreshSignal: number;
  onToast: (kind: "success" | "error", msg: string) => void;
}> = ({ role, refreshSignal, onToast }) => {
  const [items, setItems] = useState<ArmoryItem[]>([]);
  const [tab, setTab] = useState<"striker" | "board" | "puck" | "trail">("striker");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [editing, setEditing] = useState<ArmoryItem | null>(null);
  const [saving, setSaving] = useState(false);

  const canEdit = role === "OWNER" || role === "LIVE_OPS";

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const res = await adminRequest<{ items: ArmoryItem[] }>("/v1/admin/armory");
      setItems(res.items);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load Armory catalog.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  async function saveEdit() {
    if (!editing) return;
    setSaving(true);
    try {
      await adminRequest(`/v1/admin/armory/${encodeURIComponent(editing.id)}`, {
        method: "PUT",
        body: {
          coinCost: Number(editing.coinCost),
          requiredLevel: Number(editing.requiredLevel),
          rarity: editing.rarity,
          allow24hTrial: editing.allow24hTrial,
          featured: editing.featured,
          enabled: editing.enabled,
        },
      });
      onToast("success", `Saved "${editing.name}" settings.`);
      setEditing(null);
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not save armory item.");
    } finally {
      setSaving(false);
    }
  }

  if (error) return <ErrorCard message={error} onRetry={load} />;

  const filtered = items.filter((i) => i.category === tab);
  const totalOwned = items.reduce((sum, i) => sum + i.stats.ownedCount, 0);
  const activeTrials = items.reduce((sum, i) => sum + i.stats.activeTrialCount, 0);

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Armory Catalog</h2>
          <p className="cc-page-sub">Manage Strikers, Boards, Pucks, and Flick Trails. Prices, level locks, and 24H trials enforce live on purchase.</p>
        </div>
      </div>

      <div className="cc-kpi-grid">
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Active Items</span></div>
          <div className="cc-kpi-val">{items.filter((i) => i.enabled).length} / {items.length}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>24H Trial Eligible</span></div>
          <div className="cc-kpi-val">{items.filter((i) => i.allow24hTrial && i.enabled).length}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Total Player Unlocks</span></div>
          <div className="cc-kpi-val">{formatNum(totalOwned)}</div>
        </div>
        <div className="cc-kpi-card">
          <div className="cc-kpi-top"><span>Active 24H Trials</span></div>
          <div className="cc-kpi-val">{formatNum(activeTrials)}</div>
        </div>
      </div>

      <div className="cc-tabs">
        {(
          [
            ["striker", "Strikers"],
            ["board", "Boards"],
            ["puck", "Puck Sets"],
            ["trail", "Flick Trails"],
          ] as const
        ).map(([id, label]) => (
          <button key={id} type="button" className={`cc-tab ${tab === id ? "active" : ""}`} onClick={() => setTab(id)}>
            {label} ({items.filter((i) => i.category === id).length})
          </button>
        ))}
      </div>

      <div className="cc-card">
        {loading && items.length === 0 ? (
          <SkeletonRows rows={6} cols={6} />
        ) : (
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead>
                <tr>
                  <th>Item</th>
                  <th>Rarity</th>
                  <th className="right">Price</th>
                  <th className="right">Unlock Lv</th>
                  <th className="right">Owned / Equipped / Trials</th>
                  <th>24H Trial & Status</th>
                  <th className="right">Edit</th>
                </tr>
              </thead>
              <tbody>
                {filtered.map((item) => (
                  <tr key={item.id}>
                    <td>
                      <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
                        <span
                          style={{
                            width: 26,
                            height: 26,
                            borderRadius: "50%",
                            background: item.primaryHex,
                            border: `3px solid ${item.accentHex}`,
                            flexShrink: 0,
                          }}
                        />
                        <div>
                          <div className="cc-cell-primary">
                            {item.name} {item.featured ? <StatusBadge tone="warning" label="Featured" /> : null}
                          </div>
                          <div className="cc-cell-sub">{item.subtitle}</div>
                        </div>
                      </div>
                    </td>
                    <td style={{ textTransform: "capitalize" }}>{item.rarity}</td>
                    <td className="right mono">{item.coinCost === 0 ? "Free" : formatNum(item.coinCost)}</td>
                    <td className="right mono">Lv.{item.requiredLevel}</td>
                    <td className="right mono">
                      {formatNum(item.stats.ownedCount)} / {formatNum(item.stats.equippedCount)} / {formatNum(item.stats.activeTrialCount)}
                    </td>
                    <td>
                      <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                        <StatusBadge tone={item.enabled ? "success" : "danger"} label={item.enabled ? "Active" : "Disabled"} />
                        {item.allow24hTrial ? <StatusBadge tone="info" label="24H Trial" /> : null}
                      </div>
                    </td>
                    <td className="right">
                      <button type="button" className="cc-btn cc-btn-sm" disabled={!canEdit} onClick={() => setEditing({ ...item })}>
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
          title={`Edit ${editing.name}`}
          subtitle="All items remain cosmetic-only with equal striker physics."
          onClose={() => setEditing(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setEditing(null)}>Cancel</button>
              <button type="button" className="cc-btn cc-btn-primary" disabled={saving} onClick={saveEdit}>
                {saving ? "Saving..." : "Save Item"}
              </button>
            </>
          }
        >
          <div className="cc-form-grid-3">
            <div className="cc-field">
              <label className="cc-label">Coin Price</label>
              <input
                type="number"
                min={0}
                className="cc-input mono"
                value={editing.coinCost}
                onChange={(e) => setEditing({ ...editing, coinCost: Math.max(0, Number(e.target.value)) })}
              />
            </div>
            <div className="cc-field">
              <label className="cc-label">Unlock Level</label>
              <input
                type="number"
                min={1}
                max={100}
                className="cc-input mono"
                value={editing.requiredLevel}
                onChange={(e) => setEditing({ ...editing, requiredLevel: Math.max(1, Number(e.target.value)) })}
              />
            </div>
            <div className="cc-field">
              <label className="cc-label">Rarity</label>
              <select
                className="cc-select"
                value={editing.rarity}
                onChange={(e) => setEditing({ ...editing, rarity: e.target.value as ArmoryItem["rarity"] })}
              >
                <option value="starter">Starter</option>
                <option value="classic">Classic</option>
                <option value="artisan">Artisan</option>
                <option value="signature">Signature</option>
              </select>
            </div>
          </div>

          <label className="cc-switch">
            <input type="checkbox" checked={editing.allow24hTrial} onChange={(e) => setEditing({ ...editing, allow24hTrial: e.target.checked })} />
            <span className="cc-switch-track" />
            <span>Allow 24H Rewarded Ad Free Trial</span>
          </label>
          <label className="cc-switch">
            <input type="checkbox" checked={editing.featured} onChange={(e) => setEditing({ ...editing, featured: e.target.checked })} />
            <span className="cc-switch-track" />
            <span>Mark as Featured in Armory</span>
          </label>
          <label className="cc-switch">
            <input type="checkbox" checked={editing.enabled} onChange={(e) => setEditing({ ...editing, enabled: e.target.checked })} />
            <span className="cc-switch-track" />
            <span>Visible & Available in Store</span>
          </label>
        </Modal>
      ) : null}
    </>
  );
};
