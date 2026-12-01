import React, { useCallback, useEffect, useState } from "react";
import { apiFetch } from "../api";

interface PushCampaignDto {
  id: string;
  gameId: string;
  title: string;
  body: string;
  deepLink: string;
  segment: string;
  countryCode: string;
  status: string;
  audienceCount: number;
  deliveredCount: number;
  openedCount: number;
  createdBy: string;
  createdAt: string;
}

export const PushStudioView: React.FC<{
  activeGameId: string | null;
  onNotify: (msg: string) => void;
}> = ({ activeGameId, onNotify }) => {
  const [campaigns, setCampaigns] = useState<PushCampaignDto[]>([]);
  const [registeredDevices, setRegisteredDevices] = useState(0);
  const [fcmConfigured, setFcmConfigured] = useState(false);
  const [title, setTitle] = useState("Coin Bucket Full — Collect Free Coins!");
  const [body, setBody] = useState("Your Club Coin Bucket is full. Strike the Mumbai Gymkhana table now!");
  const [deepLink, setDeepLink] = useState("carromclash://bucket");
  const [segment, setSegment] = useState<"ALL" | "LAPSED_3D" | "VIP_SUBSCRIBERS" | "NEW_USERS">("ALL");
  const [countryCode, setCountryCode] = useState("ALL");
  const [sending, setSending] = useState(false);

  const load = useCallback(async () => {
    try {
      const qs = activeGameId ? `?gameId=${encodeURIComponent(activeGameId)}` : "";
      const res = await apiFetch<{ registeredDevices: number; fcmConfigured: boolean; items: PushCampaignDto[] }>(`/v1/admin/push/campaigns${qs}`);
      setCampaigns(res.items);
      setRegisteredDevices(res.registeredDevices);
      setFcmConfigured(res.fcmConfigured);
    } catch (e) {
      onNotify(e instanceof Error ? e.message : "Failed to load push campaigns");
    }
  }, [activeGameId, onNotify]);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleSend(e: React.FormEvent) {
    e.preventDefault();
    setSending(true);
    try {
      const res = await apiFetch<{ campaign: PushCampaignDto }>("/v1/admin/push/campaigns", {
        method: "POST",
        body: JSON.stringify({
          gameId: activeGameId ?? "ALL",
          title,
          body,
          deepLink,
          segment,
          countryCode,
        }),
      });
      onNotify(`Campaign "${res.campaign.title}" recorded (${res.campaign.status}, audience: ${res.campaign.audienceCount})`);
      await load();
    } catch (err) {
      onNotify(err instanceof Error ? err.message : "Push dispatch failed");
    } finally {
      setSending(false);
    }
  }

  return (
    <div style={{ display: "grid", gap: 16 }}>
      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-label">Registered FCM Devices</div>
          <div className="kpi-value font-mono">{registeredDevices}</div>
          <div className="card-sub">Android &amp; iOS Push Registry</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">FCM v1 Provider Status</div>
          <div className="kpi-value" style={{ fontSize: 18 }}>{fcmConfigured ? "LIVE FCM v1" : "DRY-RUN READY"}</div>
          <div className="card-sub">Add FCM_SERVICE_ACCOUNT_JSON to /opt/ess/.env</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Campaigns Sent</div>
          <div className="kpi-value font-mono">{campaigns.length}</div>
          <div className="card-sub">Audited in Immutable Admin Log</div>
        </div>
      </div>

      <form className="card" onSubmit={handleSend} style={{ display: "grid", gap: 12 }}>
        <div className="card-head">
          <div>
            <div className="card-title">Compose Segmented Push Notification ({activeGameId ?? "All 100 Games"})</div>
            <div className="card-sub">Target players by game, country, or lifecycle segment via Firebase Cloud Messaging v1</div>
          </div>
          <button type="submit" className="btn btn-primary" disabled={sending}>{sending ? "Dispatching..." : "Send Push Campaign"}</button>
        </div>

        <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr 1fr", gap: 10 }}>
          <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
            Audience Segment
            <select className="input" value={segment} onChange={(e) => setSegment(e.target.value as typeof segment)}>
              <option value="ALL">All Active Players</option>
              <option value="LAPSED_3D">Lapsed 3+ Days (Win-Back)</option>
              <option value="VIP_SUBSCRIBERS">VIP Subscribers Only</option>
              <option value="NEW_USERS">New Installs (&lt;48h)</option>
            </select>
          </label>
          <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
            Country Filter
            <select className="input" value={countryCode} onChange={(e) => setCountryCode(e.target.value)}>
              <option value="ALL">Global (All Countries)</option>
              <option value="IN">India (IN)</option>
              <option value="AE">UAE (AE)</option>
              <option value="GB">United Kingdom (GB)</option>
              <option value="US">United States (US)</option>
            </select>
          </label>
          <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
            Deep Link Route
            <input className="input" value={deepLink} onChange={(e) => setDeepLink(e.target.value)} required />
          </label>
        </div>

        <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
          Notification Title
          <input className="input" value={title} onChange={(e) => setTitle(e.target.value)} maxLength={80} required />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 12, fontWeight: 700 }}>
          Message Body
          <input className="input" value={body} onChange={(e) => setBody(e.target.value)} maxLength={240} required />
        </label>
      </form>

      <div className="card">
        <div className="card-head">
          <div>
            <div className="card-title">Push Campaign Delivery History</div>
            <div className="card-sub">Sent, dry-run, and scheduled retention campaigns</div>
          </div>
        </div>
        {campaigns.length === 0 ? (
          <div className="card-sub" style={{ padding: "12px 0" }}>No push campaigns sent yet. Use the composer above to send your first segmented campaign.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Time</th><th>Scope</th><th>Segment</th><th>Title &amp; Body</th><th>Audience</th><th>Status</th></tr></thead>
              <tbody>
                {campaigns.map((c) => (
                  <tr key={c.id}>
                    <td className="font-mono">{c.createdAt.slice(0, 16).replace("T", " ")}</td>
                    <td className="font-mono">{c.gameId} ({c.countryCode})</td>
                    <td><span className="pill pill-blue">{c.segment}</span></td>
                    <td><strong>{c.title}</strong><div className="card-sub">{c.body}</div></td>
                    <td className="font-mono">{c.audienceCount}</td>
                    <td><span className={`pill ${c.status === "SENT" ? "pill-green" : "pill-amber"}`}>{c.status}</span></td>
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
