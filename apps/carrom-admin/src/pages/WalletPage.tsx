import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatDateTime, formatNum, formatRelativeTime } from "../api";
import { IconSearch } from "../components/Icons";
import { EmptyState, ErrorCard, MiniAreaChart, PaginationBar, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import { useLiveClock } from "../hooks/useLiveClock";
import type { LedgerRow, Paginated, WalletSummaryPayload } from "../types";

interface WalletPageProps {
  refreshSignal: number;
  onOpenPlayer: (userId: string) => void;
}

export const WalletPage: React.FC<WalletPageProps> = ({ refreshSignal, onOpenPlayer }) => {
  const [range, setRange] = useState<"7d" | "30d">("7d");
  const [summary, setSummary] = useState<WalletSummaryPayload | null>(null);
  const [ledger, setLedger] = useState<Paginated<LedgerRow> | null>(null);
  const nowMs = useLiveClock(1000);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [search, setSearch] = useState("");
  const [debouncedQ, setDebouncedQ] = useState("");
  const [currency, setCurrency] = useState("ALL");
  const [direction, setDirection] = useState("ALL");
  const [minAmount, setMinAmount] = useState("");
  const [page, setPage] = useState(1);

  useEffect(() => {
    const t = setTimeout(() => {
      setDebouncedQ(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(t);
  }, [search]);

  const load = useCallback(async (isCancelled?: () => boolean) => {
    setError("");
    try {
      const qs = new URLSearchParams({ page: String(page), limit: "25" });
      if (debouncedQ) qs.set("q", debouncedQ);
      if (currency !== "ALL") qs.set("currency", currency);
      if (direction !== "ALL") qs.set("direction", direction);
      if (minAmount && Number(minAmount) > 0) qs.set("minAmount", minAmount);

      const [sumRes, ledRes] = await Promise.all([
        adminRequest<WalletSummaryPayload>(`/v1/admin/wallet/summary?range=${range}`),
        adminRequest<Paginated<LedgerRow>>(`/v1/admin/wallet/ledger?${qs.toString()}`),
      ]);
      if (isCancelled?.()) return;
      setSummary(sumRes);
      setLedger(ledRes);
    } catch (err) {
      if (isCancelled?.()) return;
      setError(err instanceof Error ? err.message : "Unable to load coin ledger.");
    } finally {
      if (!isCancelled?.()) setLoading(false);
    }
  }, [range, debouncedQ, currency, direction, minAmount, page]);

  useEffect(() => {
    let cancelled = false;
    void load(() => cancelled);
    return () => {
      cancelled = true;
    };
  }, [load, refreshSignal]);

  if (error) return <ErrorCard message={error} onRetry={() => void load()} />;

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Wallet & Coin Economy</h2>
          <p className="cc-page-sub">Audit every coin credit and spend, monitor economy balance, and review top balances.</p>
        </div>
        <div className="cc-actions-row">
          {(["7d", "30d"] as const).map((r) => (
            <button key={r} type="button" className={`cc-btn cc-btn-sm ${range === r ? "cc-btn-primary" : ""}`} onClick={() => setRange(r)}>
              Last {r}
            </button>
          ))}
        </div>
      </div>

      {summary ? (
        <>
          <div className="cc-kpi-grid">
            <div className="cc-kpi-card">
              <div className="cc-kpi-top"><span>Coins Minted ({range})</span><StatusBadge tone="success" label="Credits" /></div>
              <div className="cc-kpi-val">+{formatNum(summary.totalMinted)}</div>
            </div>
            <div className="cc-kpi-card">
              <div className="cc-kpi-top"><span>Coins Spent ({range})</span><StatusBadge tone="warning" label="Debits" /></div>
              <div className="cc-kpi-val">{summary.totalSpent > 0 ? `-${formatNum(summary.totalSpent)}` : "0"}</div>
            </div>
            <div className="cc-kpi-card">
              <div className="cc-kpi-top"><span>Net Economy Change</span></div>
              <div className="cc-kpi-val">{summary.netChange >= 0 ? "+" : ""}{formatNum(summary.netChange)}</div>
            </div>
          </div>

          <div className="cc-split-65-35">
            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Daily Coins Minted vs. Spent</h3>
                  <p className="cc-card-sub">Solid emerald: minted · Dashed brass: spent</p>
                </div>
              </div>
              <div className="cc-card-body">
                <MiniAreaChart
                  data={summary.dailyFlow.map((d) => ({ label: d.date.slice(5), value: d.minted, secondary: d.spent }))}
                />
              </div>
            </div>

            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Top Coin Holders</h3>
                  <p className="cc-card-sub">Helps spot sudden coin spikes or farming</p>
                </div>
              </div>
              {summary.topHolders.length === 0 ? (
                <EmptyState title="No balances yet" description="Top player balances appear once players join." />
              ) : (
                <div className="cc-table-wrap">
                  <table className="cc-table">
                    <thead><tr><th>Player</th><th className="right">Coins</th></tr></thead>
                    <tbody>
                      {summary.topHolders.slice(0, 8).map((h) => (
                        <tr key={h.userId}>
                          <td>
                            <button type="button" className="cc-link-btn" onClick={() => onOpenPlayer(h.userId)}>
                              {h.displayName}
                            </button>
                            <div className="cc-cell-sub">Lv.{h.playerLevel} · {h.countryCode}</div>
                          </td>
                          <td className="right mono" style={{ fontWeight: 700 }}>{formatNum(h.coins)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>
        </>
      ) : null}

      <div className="cc-card">
        <div className="cc-toolbar">
          <div className="cc-search-box">
            <IconSearch size={15} />
            <input
              className="cc-input"
              placeholder="Search player name, ID, or reason..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>
          <select className="cc-select" style={{ width: 130 }} value={currency} onChange={(e) => { setCurrency(e.target.value); setPage(1); }}>
            <option value="ALL">All Items</option>
            <option value="coins">Coins</option>
            <option value="freezes">Shields</option>
          </select>
          <select className="cc-select" style={{ width: 130 }} value={direction} onChange={(e) => { setDirection(e.target.value); setPage(1); }}>
            <option value="ALL">All Types</option>
            <option value="credit">Credits (+)</option>
            <option value="debit">Debits (-)</option>
          </select>
          <input
            type="number"
            min={0}
            className="cc-input mono"
            style={{ width: 140 }}
            placeholder="Min amount"
            value={minAmount}
            onChange={(e) => { setMinAmount(e.target.value); setPage(1); }}
          />
        </div>

        {loading && !ledger ? (
          <SkeletonRows rows={6} cols={5} />
        ) : !ledger || ledger.items.length === 0 ? (
          <EmptyState title="No ledger entries found" description="Every coin reward, match entry, and admin adjustment appears here." />
        ) : (
          <>
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Time</th>
                    <th>Player</th>
                    <th>Type / Reason</th>
                    <th>Currency</th>
                    <th className="right">Amount</th>
                  </tr>
                </thead>
                <tbody>
                  {ledger.items.map((l) => (
                    <tr key={l.id}>
                      <td style={{ whiteSpace: "nowrap" }}>
                        <div className="cc-cell-primary mono" style={{ fontSize: 12 }}>
                          {formatDateTime(l.createdAt)}
                        </div>
                        <div className="cc-cell-sub mono">{formatRelativeTime(l.createdAt, nowMs)}</div>
                      </td>
                      <td>
                        <button type="button" className="cc-link-btn" onClick={() => onOpenPlayer(l.userId)}>
                          {l.displayName}
                        </button>
                      </td>
                      <td>{l.reason}</td>
                      <td style={{ textTransform: "capitalize" }}>{l.currency}</td>
                      <td className="right mono" style={{ fontWeight: 700, color: l.deltaAmount >= 0 ? "var(--brand)" : "var(--danger)" }}>
                        {l.deltaAmount >= 0 ? `+${formatNum(l.deltaAmount)}` : formatNum(l.deltaAmount)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <PaginationBar
              page={ledger.page}
              limit={ledger.limit}
              total={ledger.total}
              totalPages={ledger.totalPages}
              onPageChange={setPage}
            />
          </>
        )}
      </div>
    </>
  );
};
