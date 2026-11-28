import React, { useEffect, useState } from "react";
import { apiFetch } from "../api";

interface Props {
  mode: "players" | "ledger";
  activeGameId: string | null;
  onNotify: (msg: string) => void;
}

interface PlayerRow {
  userId: string;
  displayName: string;
  status: string;
  countryCode: string;
  coins: number;
  gems: number;
  profile: { level: number; trophies: number; goldenKeys: number; winStreak: number } | null;
}

interface LedgerRow {
  id: string;
  gameId: string;
  debitAccount: string;
  creditAccount: string;
  currency: string;
  amountMinor: number;
  reason: string;
  actorId: string | null;
  createdAt: string;
}

export const PlayersAndLedgerView: React.FC<Props> = ({ mode, activeGameId, onNotify }) => {
  const [players, setPlayers] = useState<PlayerRow[]>([]);
  const [ledger, setLedger] = useState<LedgerRow[]>([]);
  const [search, setSearch] = useState("");
  const [adjustTarget, setAdjustTarget] = useState<PlayerRow | null>(null);
  const [adjAmount, setAdjAmount] = useState(500);
  const [adjReason, setAdjReason] = useState("Support goodwill bonus");

  const gameScope = activeGameId ?? "carrom_clash_021";

  async function load() {
    if (mode === "players") {
      const res = await apiFetch<{ items: PlayerRow[] }>(`/v1/admin/players?gameId=${gameScope}&q=${encodeURIComponent(search)}`);
      setPlayers(res.items);
    } else {
      const qs = activeGameId ? `?gameId=${activeGameId}` : "";
      const res = await apiFetch<{ items: LedgerRow[] }>(`/v1/admin/ledger${qs}`);
      setLedger(res.items);
    }
  }

  useEffect(() => {
    void load();
  }, [mode, activeGameId, search]);

  async function submitAdjustment() {
    if (!adjustTarget) return;
    try {
      await apiFetch("/v1/admin/ledger/adjust", {
        method: "POST",
        body: JSON.stringify({
          gameId: gameScope,
          userId: adjustTarget.userId,
          currency: "coins",
          direction: "CREDIT",
          amountMinor: Number(adjAmount),
          reason: adjReason,
          idempotencyKey: `ui-adj-${Date.now()}`,
        }),
      });
      onNotify(`Credited +${adjAmount} coins to ${adjustTarget.displayName} via Double-Entry Ledger`);
      setAdjustTarget(null);
      await load();
    } catch (e) {
      onNotify(e instanceof Error ? e.message : "Adjustment failed");
    }
  }

  if (mode === "players") {
    return (
      <div>
        <div className="card-head">
          <div>
            <h2 style={{ fontSize: 22, fontWeight: 900 }}>Players Directory &amp; 360° Inspector</h2>
            <div className="card-sub">Scoped to <span className="font-mono">{gameScope}</span> · Double-Entry wallets &amp; audited adjustments</div>
          </div>
          <input className="input" style={{ width: 260 }} placeholder="Search player name or UUID..." value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
        <div className="card">
          <div className="table-wrap">
            <table>
              <thead><tr><th>Player</th><th>Status</th><th>Level / ELO</th><th>Coins / Gems</th><th>Keys</th><th>Action</th></tr></thead>
              <tbody>
                {players.map((p) => (
                  <tr key={p.userId}>
                    <td><strong>{p.displayName}</strong><div className="card-sub font-mono">{p.userId.slice(0, 12)}...</div></td>
                    <td><span className={`pill ${p.status === "ACTIVE" ? "pill-green" : "pill-red"}`}>{p.status}</span></td>
                    <td className="font-mono">Lv {p.profile?.level ?? 1} · {p.profile?.trophies ?? 1200} ELO</td>
                    <td className="font-mono">{p.coins.toLocaleString()} C · {p.gems} G</td>
                    <td className="font-mono">{p.profile?.goldenKeys ?? 0}</td>
                    <td>
                      <button type="button" className="btn btn-outline btn-sm" onClick={() => setAdjustTarget(p)}>Adjust Wallet</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {adjustTarget && (
          <div className="backdrop" onClick={() => setAdjustTarget(null)}>
            <div className="modal" onClick={(e) => e.stopPropagation()}>
              <div className="card-title">Audited Double-Entry Wallet Grant — {adjustTarget.displayName}</div>
              <div className="card-sub" style={{ marginBottom: 14 }}>Creates balanced Treasury Debit → Player Credit ledger entry + immutable Audit Log.</div>
              <label className="field-label">Coins (Integer Minor Units)</label>
              <input className="input font-mono" type="number" min={1} max={100000} value={adjAmount} onChange={(e) => setAdjAmount(Number(e.target.value))} />
              <label className="field-label">Mandatory Audit Reason</label>
              <input className="input" value={adjReason} onChange={(e) => setAdjReason(e.target.value)} />
              <div style={{ display: "flex", gap: 10, marginTop: 16 }}>
                <button type="button" className="btn btn-primary" onClick={submitAdjustment}>Confirm Double-Entry Grant</button>
                <button type="button" className="btn btn-outline" onClick={() => setAdjustTarget(null)}>Cancel</button>
              </div>
            </div>
          </div>
        )}
      </div>
    );
  }

  return (
    <div>
      <div className="card-head">
        <div>
          <h2 style={{ fontSize: 22, fontWeight: 900 }}>Immutable Double-Entry Coin &amp; Gem Ledger</h2>
          <div className="card-sub">Strict BIGINT minor units · Zero balance drift · Idempotency key protected</div>
        </div>
      </div>
      <div className="card">
        <div className="table-wrap">
          <table>
            <thead><tr><th>Timestamp</th><th>Game</th><th>Debit Account</th><th>Credit Account</th><th>Amount</th><th>Reason</th></tr></thead>
            <tbody>
              {ledger.map((l) => (
                <tr key={l.id}>
                  <td className="font-mono">{l.createdAt.slice(0, 19).replace("T", " ")}</td>
                  <td className="font-mono">{l.gameId}</td>
                  <td className="font-mono">{l.debitAccount}</td>
                  <td className="font-mono">{l.creditAccount}</td>
                  <td className="font-mono"><strong>{l.amountMinor.toLocaleString()} {l.currency}</strong></td>
                  <td>{l.reason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
};
