import React, { useCallback, useEffect, useState } from "react";
import { apiFetch } from "../api";

interface RevenueOverviewDto {
  gameId: string;
  mrrUsd: number;
  arrUsd: number;
  activeSubscribers: number;
  totalSubscriptions: number;
  churnPct: number;
  admobObserved: {
    publisherId: string;
    carromAppId: string;
    appStatus: string;
    rewardedPlacementsWired: number;
    bannerZeroClipDock: boolean;
  };
  plans: Array<{ planId: string; name: string; priceUsd: number; interval: string; perks: string }>;
  subscribers: Array<{
    id: string;
    gameId: string;
    userId: string;
    displayName: string;
    planName: string;
    priceUsdCents: number;
    platform: string;
    status: string;
    renewsAt: string;
  }>;
}

export const RevenueAndSubscriptionsView: React.FC<{
  activeGameId: string | null;
  onNotify: (msg: string) => void;
}> = ({ activeGameId, onNotify }) => {
  const [data, setData] = useState<RevenueOverviewDto | null>(null);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const qs = activeGameId ? `?gameId=${encodeURIComponent(activeGameId)}` : "";
      const res = await apiFetch<RevenueOverviewDto>(`/v1/admin/revenue/overview${qs}`);
      setData(res);
    } catch (e) {
      onNotify(e instanceof Error ? e.message : "Failed to load revenue overview");
    } finally {
      setLoading(false);
    }
  }, [activeGameId, onNotify]);

  useEffect(() => {
    void load();
  }, [load]);

  if (loading && !data) return <div className="card">Loading Revenue, Recurring MRR &amp; AdMob Intelligence...</div>;
  if (!data) return <div className="card">Unable to load revenue data.</div>;

  return (
    <div style={{ display: "grid", gap: 16 }}>
      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-label">Monthly Recurring (MRR)</div>
          <div className="kpi-value font-mono">${data.mrrUsd.toFixed(2)}</div>
          <div className="card-sub">ARR: ${data.arrUsd.toFixed(2)}</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Active VIP Subscribers</div>
          <div className="kpi-value font-mono">{data.activeSubscribers}</div>
          <div className="card-sub">Churn: {data.churnPct}%</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">AdMob Publisher Status</div>
          <div className="kpi-value" style={{ fontSize: 18 }}>{data.admobObserved.appStatus.replace(/_/g, " ")}</div>
          <div className="card-sub font-mono">{data.admobObserved.publisherId}</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Rewarded Video Hooks</div>
          <div className="kpi-value font-mono">{data.admobObserved.rewardedPlacementsWired} / 4</div>
          <div className="card-sub">Zero-Clip Banner Dock: {data.admobObserved.bannerZeroClipDock ? "ACTIVE" : "OFF"}</div>
        </div>
      </div>

      <div className="card">
        <div className="card-head">
          <div>
            <div className="card-title">Recurring Subscription Plans (Google Play Billing &amp; StoreKit)</div>
            <div className="card-sub">Server-verified idempotent receipts via POST /v1/billing/verify-receipt across all 100 games</div>
          </div>
          <button type="button" className="btn btn-outline btn-sm" onClick={() => void load()}>Refresh</button>
        </div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Plan ID</th><th>Display Name</th><th>Price (USD)</th><th>Cadence</th><th>Perks</th></tr></thead>
            <tbody>
              {data.plans.map((p) => (
                <tr key={p.planId}>
                  <td className="font-mono">{p.planId}</td>
                  <td><strong>{p.name}</strong></td>
                  <td className="font-mono">${p.priceUsd.toFixed(2)}</td>
                  <td><span className="pill pill-blue">{p.interval.toUpperCase()}</span></td>
                  <td>{p.perks}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-head">
          <div>
            <div className="card-title">Active &amp; Recent Recurring Subscribers</div>
            <div className="card-sub">Real-time subscriber directory with renewal dates and store platform</div>
          </div>
        </div>
        {data.subscribers.length === 0 ? (
          <div className="card-sub" style={{ padding: "12px 0" }}>
            No recurring subscriptions billed yet — once Google Play Billing products are activated in Play Console, verified subscribers appear here automatically.
          </div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Player</th><th>Game</th><th>Plan</th><th>Amount</th><th>Platform</th><th>Status</th><th>Renews</th></tr></thead>
              <tbody>
                {data.subscribers.map((s) => (
                  <tr key={s.id}>
                    <td><strong>{s.displayName}</strong><div className="card-sub font-mono">{s.userId.slice(0, 12)}…</div></td>
                    <td className="font-mono">{s.gameId}</td>
                    <td>{s.planName}</td>
                    <td className="font-mono">${(s.priceUsdCents / 100).toFixed(2)}</td>
                    <td><span className="pill pill-slate">{s.platform}</span></td>
                    <td><span className={`pill ${s.status === "ACTIVE" ? "pill-green" : "pill-amber"}`}>{s.status}</span></td>
                    <td className="font-mono">{s.renewsAt.slice(0, 10)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
};
