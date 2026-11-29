import React, { useCallback, useEffect, useState } from "react";
import { apiFetch } from "../api";

interface TimeSeriesBucket {
  bucketLabel: string;
  downloads: number;
  trafficSessions: number;
  matches: number;
  humanMatches: number;
  botFallbackMatches: number;
  adImpressions: number;
  rewardedCompletions: number;
  interactions: number;
}

interface AnalyticsTimeSeriesResponse {
  gameId: string;
  range: "24h" | "7d" | "30d";
  generatedAt: string;
  summary: {
    totalDownloads: number;
    activeSessions: number;
    uniqueDevices: number;
    totalMatches: number;
    humanMatches: number;
    botFallbackMatches: number;
    adImpressions: number;
    bannerImpressions: number;
    interstitialImpressions: number;
    rewardedCompletions: number;
    powderUses: number;
    powerShotUses: number;
    proSightUses: number;
    chatAndAudioInteractions: number;
  };
  socialProviders: Record<string, number>;
  topAudioMemes: Array<{ clipId: string; count: number }>;
  series: TimeSeriesBucket[];
}

interface InteractionRow {
  id: string;
  gameId: string;
  eventType: string;
  userId: string | null;
  platform: string;
  countryCode: string;
  metadata: Record<string, string | number | boolean>;
  createdAt: string;
}

interface InteractionsResponse {
  page: number;
  limit: number;
  total: number;
  totalPages: number;
  items: InteractionRow[];
}

interface Props {
  activeGameId: string | null;
  onNotify: (msg: string) => void;
}

function SvgBarAreaChart({
  title,
  subtitle,
  data,
  valueKey,
  color,
}: {
  title: string;
  subtitle: string;
  data: TimeSeriesBucket[];
  valueKey: keyof TimeSeriesBucket;
  color: string;
}) {
  const values = data.map((d) => Number(d[valueKey] ?? 0));
  const maxVal = Math.max(1, ...values);
  const total = values.reduce((a, b) => a + b, 0);
  const w = 520;
  const h = 155;
  const padL = 12;
  const padR = 12;
  const padT = 16;
  const padB = 24;
  const innerW = w - padL - padR;
  const innerH = h - padT - padB;
  const stepX = data.length > 1 ? innerW / (data.length - 1) : innerW;

  const points = data.map((d, i) => {
    const v = Number(d[valueKey] ?? 0);
    const x = padL + i * stepX;
    const y = padT + innerH - (v / maxVal) * innerH;
    return { x, y, v, label: d.bucketLabel };
  });

  const linePath = points.map((p, i) => `${i === 0 ? "M" : "L"}${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ");
  const areaPath =
    points.length > 0
      ? `${linePath} L${points[points.length - 1].x.toFixed(1)},${(padT + innerH).toFixed(1)} L${points[0].x.toFixed(1)},${(padT + innerH).toFixed(1)} Z`
      : "";

  return (
    <div className="card">
      <div className="card-head">
        <div>
          <div className="card-title">{title}</div>
          <div className="card-sub">{subtitle}</div>
        </div>
        <div className="font-mono" style={{ fontSize: 20, fontWeight: 800, color }}>
          {total.toLocaleString()}
        </div>
      </div>
      <div style={{ width: "100%", overflowX: "auto" }}>
        <svg viewBox={`0 0 ${w} ${h}`} style={{ width: "100%", height: 165, display: "block" }}>
          <line x1={padL} y1={padT + innerH} x2={w - padR} y2={padT + innerH} stroke="rgba(148,163,184,0.22)" strokeWidth="1" />
          <line x1={padL} y1={padT + innerH * 0.5} x2={w - padR} y2={padT + innerH * 0.5} stroke="rgba(148,163,184,0.12)" strokeDasharray="4 4" strokeWidth="1" />
          {areaPath && <path d={areaPath} fill={color} fillOpacity="0.16" />}
          {linePath && <path d={linePath} fill="none" stroke={color} strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" />}
          {points.map((p, i) => (
            <g key={i}>
              <circle cx={p.x} cy={p.y} r={p.v > 0 ? 3.5 : 1.5} fill={color} />
              {(i === 0 || i === points.length - 1 || i % Math.max(1, Math.floor(points.length / 5)) === 0) && (
                <text x={p.x} y={h - 6} textAnchor="middle" fill="#64748B" fontSize="9" fontFamily="monospace">
                  {p.label}
                </text>
              )}
            </g>
          ))}
        </svg>
      </div>
    </div>
  );
}

export const AnalyticsAndTrafficView: React.FC<Props> = ({ activeGameId, onNotify }) => {
  const [range, setRange] = useState<"24h" | "7d" | "30d">("24h");
  const [eventFilter, setEventFilter] = useState("");
  const [page, setPage] = useState(1);
  const [data, setData] = useState<AnalyticsTimeSeriesResponse | null>(null);
  const [feed, setFeed] = useState<InteractionsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadAnalytics = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qsGame = activeGameId ? `&gameId=${encodeURIComponent(activeGameId)}` : "";
      const qsType = eventFilter ? `&eventType=${encodeURIComponent(eventFilter)}` : "";
      const [ts, inter] = await Promise.all([
        apiFetch<AnalyticsTimeSeriesResponse>(`/v1/admin/analytics/timeseries?range=${range}${qsGame}`),
        apiFetch<InteractionsResponse>(`/v1/admin/analytics/interactions?page=${page}&limit=15${qsGame}${qsType}`),
      ]);
      setData(ts);
      setFeed(inter);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load analytics.");
    } finally {
      setLoading(false);
    }
  }, [activeGameId, range, eventFilter, page]);

  useEffect(() => {
    void loadAnalytics();
  }, [loadAnalytics]);

  async function emitSampleTrafficBurst() {
    const gid = activeGameId ?? "carrom_clash_021";
    const dev = `qa-device-${Math.floor(Math.random() * 99999)}`;
    await apiFetch("/v1/telemetry/events", {
      method: "POST",
      body: JSON.stringify({
        events: [
          { gameId: gid, eventType: "APP_INSTALL", deviceKey: dev, platform: "android", countryCode: "IN" },
          { gameId: gid, eventType: "SESSION_START", deviceKey: dev, platform: "android", countryCode: "IN" },
          { gameId: gid, eventType: "SOCIAL_LOGIN", deviceKey: dev, platform: "android", metadata: { provider: "snapchat" } },
          { gameId: gid, eventType: "MATCH_START", deviceKey: dev, platform: "android", metadata: { mode: "classic_queen", botSeats: 1 } },
          { gameId: gid, eventType: "POWDER_USED", deviceKey: dev, platform: "android", metadata: { turn: 2 } },
          { gameId: gid, eventType: "POWER_SHOT_USED", deviceKey: dev, platform: "android", metadata: { turn: 3 } },
          { gameId: gid, eventType: "AUDIO_MEME_PLAY", deviceKey: dev, platform: "android", metadata: { clipId: "meme_rani_to_pappa_ni" } },
          { gameId: gid, eventType: "AD_IMPRESSION", deviceKey: dev, platform: "android", metadata: { format: "banner" } },
          { gameId: gid, eventType: "AD_REWARDED_COMPLETE", deviceKey: dev, platform: "android", metadata: { placement: "double_bucket" } },
        ],
      }),
    });
    onNotify("Recorded live end-to-end telemetry batch into Platform Core.");
    await loadAnalytics();
  }

  if (loading && !data) {
    return <div className="card">Loading real-time downloads, traffic &amp; interaction telemetry...</div>;
  }

  if (error) {
    return (
      <div className="card">
        <div className="card-title" style={{ color: "var(--crimson)" }}>Telemetry Load Error</div>
        <p className="card-sub" style={{ marginTop: 6 }}>{error}</p>
        <button type="button" className="btn btn-primary btn-sm" style={{ marginTop: 12 }} onClick={() => void loadAnalytics()}>
          Retry
        </button>
      </div>
    );
  }

  const s = data!.summary;
  const botPct = s.totalMatches > 0 ? Math.round((s.botFallbackMatches / s.totalMatches) * 100) : 0;
  const humanPct = s.totalMatches > 0 ? 100 - botPct : 0;

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
      <div style={{ display: "flex", flexWrap: "wrap", alignItems: "center", justifyContent: "space-between", gap: 10 }}>
        <div>
          <div className="font-display" style={{ fontSize: 20, fontWeight: 800 }}>
            Downloads, Traffic Over Time &amp; Live Interactions
          </div>
          <div className="card-sub">
            Scope: <strong className="font-mono">{data!.gameId}</strong> · AdMob Publisher <strong className="font-mono">pub-9661048212416719</strong>
          </div>
        </div>
        <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
          {(["24h", "7d", "30d"] as const).map((r) => (
            <button
              key={r}
              type="button"
              className={`btn btn-sm ${range === r ? "btn-primary" : "btn-outline"}`}
              onClick={() => setRange(r)}
            >
              {r.toUpperCase()}
            </button>
          ))}
          <button type="button" className="btn btn-outline btn-sm" onClick={() => void emitSampleTrafficBurst()}>
            Test Telemetry Event
          </button>
          <button type="button" className="btn btn-primary btn-sm" onClick={() => void loadAnalytics()}>
            Refresh
          </button>
        </div>
      </div>

      {/* Top 6 Actionable Analytics KPI Cards (balanced 3x2 grid on desktop, 1-col on mobile) */}
      <div className="kpi-row" style={{ gridTemplateColumns: "repeat(auto-fit, minmax(260px, 1fr))" }}>
        <div className="kpi-card">
          <div className="kpi-label">App Downloads</div>
          <div className="kpi-val" style={{ color: "var(--cobalt)" }}>{s.totalDownloads.toLocaleString()}</div>
          <div className="kpi-hint">{s.uniqueDevices} unique devices</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Active Sessions</div>
          <div className="kpi-val" style={{ color: "var(--emerald)" }}>{s.activeSessions.toLocaleString()}</div>
          <div className="kpi-hint">Window: {range.toUpperCase()}</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Matches (Human / 100-Girl Bot)</div>
          <div className="kpi-val">{s.totalMatches.toLocaleString()}</div>
          <div className="kpi-hint">{humanPct}% Human · {botPct}% Bot Fallback</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">AdMob Impressions</div>
          <div className="kpi-val" style={{ color: "var(--amber)" }}>{s.adImpressions.toLocaleString()}</div>
          <div className="kpi-hint">{s.rewardedCompletions} Rewarded · {s.bannerImpressions} Banner</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Powder &amp; Power Shots</div>
          <div className="kpi-val" style={{ color: "#7C3AED" }}>{(s.powderUses + s.powerShotUses).toLocaleString()}</div>
          <div className="kpi-hint">{s.powderUses} Powder · {s.powerShotUses} Power</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-label">Chat &amp; Voice Memes</div>
          <div className="kpi-val" style={{ color: "var(--crimson)" }}>{s.chatAndAudioInteractions.toLocaleString()}</div>
          <div className="kpi-hint">Live social interactions</div>
        </div>
      </div>

      {/* Interactive Time-Series Charts */}
      <div className="grid-split" style={{ gridTemplateColumns: "repeat(auto-fit, minmax(320px, 1fr))" }}>
        <SvgBarAreaChart
          title="App Downloads Over Time"
          subtitle="Deduplicated new installs per device across Android, iOS & WebGL"
          data={data!.series}
          valueKey="downloads"
          color="#2563EB"
        />
        <SvgBarAreaChart
          title="Traffic & Active Sessions Over Time"
          subtitle="Real-time player session starts & active traffic curve"
          data={data!.series}
          valueKey="trafficSessions"
          color="#059669"
        />
      </div>

      <div className="grid-split" style={{ gridTemplateColumns: "repeat(auto-fit, minmax(320px, 1fr))" }}>
        <SvgBarAreaChart
          title="AdMob Impressions Over Time"
          subtitle="Policy-safe Lobby Banner + Post-Match Interstitial + Opt-In Rewarded"
          data={data!.series}
          valueKey="adImpressions"
          color="#D97706"
        />
        <div className="card">
          <div className="card-head">
            <div>
              <div className="card-title">Social Login &amp; Snapchat Bitmoji Mix</div>
              <div className="card-sub">OAuth provider adoption &amp; top played soundboard memes</div>
            </div>
          </div>
          <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 14 }}>
            <div>
              <div style={{ fontSize: 11, fontWeight: 700, color: "var(--ink-muted)", marginBottom: 8 }}>AUTH PROVIDERS</div>
              {Object.entries(data!.socialProviders).map(([prov, count]) => (
                <div key={prov} style={{ display: "flex", justifyContent: "space-between", padding: "5px 0", borderBottom: "1px solid var(--border)" }}>
                  <span style={{ textTransform: "capitalize", fontWeight: 600 }}>
                    {prov === "snapchat" ? "Snapchat (Bitmoji)" : prov}
                  </span>
                  <span className="font-mono" style={{ fontWeight: 700 }}>{count}</span>
                </div>
              ))}
            </div>
            <div>
              <div style={{ fontSize: 11, fontWeight: 700, color: "var(--ink-muted)", marginBottom: 8 }}>TOP VOICE MEMES</div>
              {data!.topAudioMemes.length === 0 ? (
                <div className="card-sub">No audio meme plays recorded in this window yet.</div>
              ) : (
                data!.topAudioMemes.map((m) => (
                  <div key={m.clipId} style={{ display: "flex", justifyContent: "space-between", padding: "5px 0", borderBottom: "1px solid var(--border)" }}>
                    <span className="font-mono" style={{ fontSize: 12 }}>{m.clipId}</span>
                    <span className="font-mono" style={{ fontWeight: 700 }}>{m.count}</span>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Live Paginated Player Interaction Stream */}
      <div className="card">
        <div className="card-head">
          <div>
            <div className="card-title">Live Player Interaction Feed ({feed?.total ?? 0})</div>
            <div className="card-sub">Real-time installs, matches, powder sprinkles, power shots, voice memes, and AdMob events</div>
          </div>
          <div style={{ display: "flex", gap: 8 }}>
            <select
              className="input"
              style={{ width: 210 }}
              value={eventFilter}
              onChange={(e) => {
                setEventFilter(e.target.value);
                setPage(1);
              }}
            >
              <option value="">All Event Types</option>
              <option value="APP_INSTALL">App Downloads</option>
              <option value="SESSION_START">Sessions</option>
              <option value="MATCH_START">Matches</option>
              <option value="POWDER_USED">Boric Powder Used</option>
              <option value="POWER_SHOT_USED">Power Shot Used</option>
              <option value="AUDIO_MEME_PLAY">Voice Meme Played</option>
              <option value="SOCIAL_LOGIN">Social / Bitmoji Login</option>
              <option value="AD_IMPRESSION">AdMob Impressions</option>
              <option value="AD_REWARDED_COMPLETE">Rewarded Completed</option>
            </select>
          </div>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Time (UTC)</th>
                <th>Event</th>
                <th>Game</th>
                <th>Platform / Region</th>
                <th>Interaction Details</th>
              </tr>
            </thead>
            <tbody>
              {!feed || feed.items.length === 0 ? (
                <tr>
                  <td colSpan={5} style={{ textAlign: "center", padding: 24, color: "var(--ink-muted)" }}>
                    No live telemetry events yet. Launch Carrom Clash or click <strong>Test Telemetry Event</strong> to verify ingestion.
                  </td>
                </tr>
              ) : (
                feed.items.map((row) => (
                  <tr key={row.id}>
                    <td className="font-mono" style={{ fontSize: 12 }}>{new Date(row.createdAt).toLocaleTimeString()}</td>
                    <td><span className="badge">{row.eventType}</span></td>
                    <td className="font-mono" style={{ fontSize: 12 }}>{row.gameId}</td>
                    <td className="font-mono" style={{ fontSize: 12 }}>{row.platform.toUpperCase()} · {row.countryCode}</td>
                    <td className="font-mono" style={{ fontSize: 12 }}>{JSON.stringify(row.metadata)}</td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {feed && feed.totalPages > 1 && (
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginTop: 12 }}>
            <span className="card-sub">Page {feed.page} of {feed.totalPages}</span>
            <div style={{ display: "flex", gap: 6 }}>
              <button type="button" className="btn btn-outline btn-sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Prev</button>
              <button type="button" className="btn btn-outline btn-sm" disabled={page >= feed.totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
