import React, { useState } from "react";
import { WAVE1_MASTER_UI_SPECS, type MasterUiSpec } from "./wave1Specs";
import {
  Proto001Nonogram,
  Proto011BlockZen,
  Proto021PdfVault,
  Proto031LoanEmi,
  Proto041SoundMeter
} from "./PrototypesSetA";
import {
  Proto051ShiftRoster,
  Proto061HiitTimer,
  Proto071Flashcards,
  Proto081DiyBlueprint,
  Proto091Teleprompter
} from "./PrototypesSetB";

function renderPrototype(appId: string, screenId: string, showAdZones: boolean) {
  switch (appId) {
    case "001": return <Proto001Nonogram screenId={screenId} showAdZones={showAdZones} />;
    case "011": return <Proto011BlockZen screenId={screenId} showAdZones={showAdZones} />;
    case "021": return <Proto021PdfVault screenId={screenId} showAdZones={showAdZones} />;
    case "031": return <Proto031LoanEmi screenId={screenId} showAdZones={showAdZones} />;
    case "041": return <Proto041SoundMeter screenId={screenId} showAdZones={showAdZones} />;
    case "051": return <Proto051ShiftRoster screenId={screenId} showAdZones={showAdZones} />;
    case "061": return <Proto061HiitTimer screenId={screenId} showAdZones={showAdZones} />;
    case "071": return <Proto071Flashcards screenId={screenId} showAdZones={showAdZones} />;
    case "081": return <Proto081DiyBlueprint screenId={screenId} showAdZones={showAdZones} />;
    case "091": return <Proto091Teleprompter screenId={screenId} showAdZones={showAdZones} />;
    default: return null;
  }
}

export const MasterDesignStudioView: React.FC<{ onNotify: (msg: string) => void }> = ({ onNotify }) => {
  const [activeId, setActiveId] = useState<string>("001");
  const [screenIdx, setScreenIdx] = useState<number>(0);
  const [showAdZones, setShowAdZones] = useState<boolean>(false);
  const [compareAllMode, setCompareAllMode] = useState<boolean>(false);

  const spec: MasterUiSpec =
    WAVE1_MASTER_UI_SPECS.find((s) => s.appId === activeId) ?? WAVE1_MASTER_UI_SPECS[0];
  const activeScreen = spec.screens[screenIdx] ?? spec.screens[0];

  const selectApp = (id: string) => {
    setActiveId(id);
    setScreenIdx(0);
    setCompareAllMode(false);
  };

  const copyHex = (hex: string) => {
    navigator.clipboard?.writeText(hex).catch(() => {});
    onNotify(`Copied color token ${hex}`);
  };

  return (
    <div>
      {/* Studio Header Banner */}
      <div className="panel" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", flexWrap: "wrap", gap: 14 }}>
        <div>
          <span className="pill pill-w1" style={{ marginBottom: 6 }}>TOP 10 WAVE 1 FLAGSHIPS · 30 INTERACTIVE SCREENS</span>
          <h2 style={{ margin: "4px 0" }}>Master UI Design Studio — 10 Distinct Boutique Design Languages</h2>
          <div style={{ color: "var(--muted)", fontSize: 14 }}>
            Zero AI-slop templates. Every app has its own visual lineage, typography pairing, spatial navigation, real micro-interactions, and AdMob Safe-Zone anatomy to stay 100% immune to Google Play &amp; Apple 4.3 rejections.
          </div>
        </div>
        <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
          <button
            className={`btn btn-sm ${showAdZones ? "btn-primary" : ""}`}
            onClick={() => setShowAdZones((v) => !v)}
          >
            {showAdZones ? "✓ AdMob Safe Zones ON" : "Inspect AdMob Safe Zones"}
          </button>
          <button
            className={`btn btn-sm ${compareAllMode ? "btn-primary" : ""}`}
            onClick={() => setCompareAllMode((v) => !v)}
          >
            {compareAllMode ? "← Back to Deep-Dive Studio" : "Side-by-Side All 10 Wall"}
          </button>
        </div>
      </div>

      {/* Horizontal 10-App Selector Strip */}
      <div className="studio-strip">
        {WAVE1_MASTER_UI_SPECS.map((s) => (
          <button
            key={s.appId}
            className={`studio-chip ${!compareAllMode && activeId === s.appId ? "active" : ""}`}
            onClick={() => selectApp(s.appId)}
          >
            <img src={`/${s.iconPngPath}`} alt={s.appName} />
            <div style={{ textAlign: "left" }}>
              <div style={{ fontWeight: 700, fontSize: 12.5, lineHeight: 1.2 }}>#{s.appId} {s.appName.split(" ")[0]}</div>
              <div style={{ fontSize: 11, color: !compareAllMode && activeId === s.appId ? "#DBEAFE" : "var(--muted)" }}>
                {s.designLanguageName.split(" ")[0]} {s.designLanguageName.split(" ")[1]}
              </div>
            </div>
          </button>
        ))}
      </div>

      {compareAllMode ? (
        /* Side-by-Side Wall proving zero visual cloning across all 10 flagship apps */
        <div className="studio-wall">
          {WAVE1_MASTER_UI_SPECS.map((s) => (
            <div key={s.appId} className="panel" style={{ padding: 16, display: "flex", flexDirection: "column", alignItems: "center", gap: 12 }}>
              <div style={{ width: "100%", display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                <div>
                  <div style={{ fontWeight: 800, fontSize: 15 }}>#{s.appId} {s.appName}</div>
                  <div style={{ fontSize: 12.5, color: "var(--muted)" }}>{s.designLanguageName}</div>
                </div>
                <button className="btn btn-sm" onClick={() => selectApp(s.appId)}>Inspect ↗</button>
              </div>
              <div style={{ transform: "scale(0.86)", transformOrigin: "top center", marginBottom: -75 }}>
                {renderPrototype(s.appId, s.screens[0].id, showAdZones)}
              </div>
            </div>
          ))}
        </div>
      ) : (
        /* Deep-Dive Interactive Workbench: Live Clickable Device + Complete Design Spec Sheet */
        <div className="studio-workbench">
          {/* Left Column: Interactive Phone + Screen Switcher */}
          <div className="panel studio-phone-col">
            <div style={{ display: "flex", gap: 6, flexWrap: "wrap", justifyContent: "center", marginBottom: 14 }}>
              {spec.screens.map((sc, idx) => (
                <button
                  key={sc.id}
                  className={`btn btn-sm ${screenIdx === idx ? "btn-primary" : ""}`}
                  onClick={() => setScreenIdx(idx)}
                >
                  {idx + 1}. {sc.title}
                </button>
              ))}
            </div>

            {renderPrototype(spec.appId, activeScreen.id, showAdZones)}

            <div className="studio-try-box">
              <strong>Try It Live:</strong> {spec.signatureInteraction}
            </div>
          </div>

          {/* Right Column: Complete Boutique Design System & Monetization Spec */}
          <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
            <div className="panel" style={{ marginBottom: 0 }}>
              <div style={{ display: "flex", alignItems: "center", gap: 14, marginBottom: 12 }}>
                <img className="app-icon-sm" style={{ width: 56, height: 56 }} src={`/${spec.iconPngPath}`} alt={spec.appName} />
                <div>
                  <div style={{ fontSize: 12, fontWeight: 700, color: "var(--primary)", textTransform: "uppercase", letterSpacing: 0.6 }}>
                    #{spec.appId} · {spec.category}
                  </div>
                  <h2 style={{ margin: "2px 0" }}>{spec.appName}</h2>
                  <div style={{ fontSize: 14, fontWeight: 700, color: "var(--text-secondary)" }}>
                    Design Language: “{spec.designLanguageName}”
                  </div>
                </div>
              </div>

              <div style={{ fontSize: 13.5, color: "var(--muted)", marginBottom: 10 }}>
                <strong>Design Lineage:</strong> {spec.inspirationLineage}
              </div>
              <div style={{ background: "var(--bg-subtle)", borderRadius: 10, padding: "11px 14px", fontSize: 14, color: "var(--text-secondary)", borderLeft: "4px solid var(--primary)" }}>
                <strong>Why This Beats Generic AI-Slop:</strong> {spec.whyNotAiSlop}
              </div>
            </div>

            {/* Color System */}
            <div className="panel" style={{ marginBottom: 0 }}>
              <h3 style={{ margin: "0 0 12px" }}>Color System Tokens (Click Hex to Copy)</h3>
              <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fill, minmax(175px, 1fr))", gap: 10 }}>
                {spec.palette.map((tok) => (
                  <button
                    key={tok.role}
                    onClick={() => copyHex(tok.hex)}
                    style={{
                      display: "flex",
                      alignItems: "center",
                      gap: 10,
                      padding: 10,
                      borderRadius: 10,
                      border: "1px solid var(--border)",
                      background: "#ffffff",
                      textAlign: "left",
                      cursor: "pointer"
                    }}
                  >
                    <span style={{ width: 34, height: 34, borderRadius: 8, background: tok.hex, border: "1px solid rgba(15,23,42,0.16)", flexShrink: 0 }} />
                    <div style={{ minWidth: 0 }}>
                      <div style={{ fontWeight: 700, fontSize: 12.5 }}>{tok.role}</div>
                      <div style={{ fontFamily: "var(--font-mono)", fontSize: 11.5, color: "var(--primary)" }}>{tok.hex}</div>
                      <div style={{ fontSize: 11, color: "var(--muted)", whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{tok.usage}</div>
                    </div>
                  </button>
                ))}
              </div>
            </div>

            {/* Typography + Navigation Anatomy */}
            <div className="panel" style={{ marginBottom: 0 }}>
              <div className="form-grid">
                <div>
                  <h3 style={{ margin: "0 0 8px" }}>Typography Pairing</h3>
                  <div style={{ fontSize: 13.5, display: "flex", flexDirection: "column", gap: 4 }}>
                    <div><strong>Display:</strong> {spec.typography.displayFont} ({spec.typography.heroSize})</div>
                    <div><strong>Body:</strong> {spec.typography.bodyFont} ({spec.typography.bodySize})</div>
                    <div><strong>Numerals / Data:</strong> {spec.typography.numericFont}</div>
                  </div>
                </div>
                <div>
                  <h3 style={{ margin: "0 0 8px" }}>Navigation &amp; Thumb Anatomy</h3>
                  <p style={{ margin: 0, fontSize: 13.5, color: "var(--text-secondary)" }}>{spec.navigationChrome}</p>
                </div>
              </div>
            </div>

            {/* Active Screen + AdMob Safe-Zone & Backup Spec */}
            <div className="panel" style={{ marginBottom: 0 }}>
              <h3 style={{ margin: "0 0 10px" }}>Screen Blueprint &amp; AdMob Safe-Zone Architecture</h3>
              <div style={{ background: "#EFF6FF", border: "1px solid #BFDBFE", borderRadius: 10, padding: 12, marginBottom: 12 }}>
                <div style={{ fontWeight: 700, fontSize: 13.5, color: "#1E40AF" }}>
                  Active Screen {screenIdx + 1}: {activeScreen.title}
                </div>
                <div style={{ fontSize: 13.5, color: "var(--text-secondary)", marginTop: 3 }}>{activeScreen.purpose}</div>
                <div style={{ fontSize: 12.5, color: "#0369A1", marginTop: 4, fontWeight: 600 }}>Ad Slot: {activeScreen.adPlacement}</div>
              </div>

              <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 10, fontSize: 13 }}>
                <div style={{ background: "var(--bg-subtle)", borderRadius: 10, padding: 10 }}>
                  <strong>Banner Rule:</strong> {spec.adMobBlueprint.bannerZone}
                </div>
                <div style={{ background: "var(--bg-subtle)", borderRadius: 10, padding: 10 }}>
                  <strong>Rewarded Video (Top eCPM):</strong> {spec.adMobBlueprint.rewardedTrigger}
                </div>
                <div style={{ background: "var(--bg-subtle)", borderRadius: 10, padding: 10 }}>
                  <strong>Interstitial Trigger:</strong> {spec.adMobBlueprint.interstitialMoment}
                </div>
                <div style={{ background: "#ECFDF5", border: "1px solid #A7F3D0", borderRadius: 10, padding: 10, color: "#065F46" }}>
                  <strong>3-Layer Backup UX:</strong> {spec.backupUxPlacement}
                </div>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
