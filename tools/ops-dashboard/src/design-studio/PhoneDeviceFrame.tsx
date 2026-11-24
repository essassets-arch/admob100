import React from "react";

interface Props {
  bg: string;
  statusLight?: boolean;
  showAdZones: boolean;
  bannerVisible?: boolean;
  bannerNote?: string;
  children: React.ReactNode;
}

export const PhoneDeviceFrame: React.FC<Props> = ({
  bg,
  statusLight = false,
  showAdZones,
  bannerVisible = true,
  bannerNote = "50dp Adaptive Banner · ≥16dp safe separation",
  children
}) => {
  const statusColor = statusLight ? "#F8FAFC" : "#0F172A";

  return (
    <div className="phone-shell">
      <div className="phone-screen" style={{ background: bg }}>
        {/* Hardware status bar + camera pill */}
        <div className="phone-status" style={{ color: statusColor }}>
          <span style={{ fontWeight: 700, fontSize: 12 }}>9:41</span>
          <div className="phone-island" />
          <div style={{ display: "flex", gap: 5, alignItems: "center", fontSize: 11, fontWeight: 700 }}>
            <span>AIRPLANE</span>
            <span
              style={{
                display: "inline-block",
                width: 18,
                height: 9,
                border: `1.5px solid ${statusColor}`,
                borderRadius: 3,
                padding: 1
              }}
            >
              <span style={{ display: "block", width: "80%", height: "100%", background: statusColor, borderRadius: 1 }} />
            </span>
          </div>
        </div>

        {/* Interactive App Viewport */}
        <div className="phone-content">{children}</div>

        {/* Optional AdMob Adaptive Banner Slot */}
        {bannerVisible ? (
          <div
            className="phone-ad-slot"
            style={{
              background: showAdZones ? "#FEF3C7" : statusLight ? "rgba(255,255,255,0.06)" : "#F1F5F9",
              borderTop: showAdZones ? "2px dashed #D97706" : `1px solid ${statusLight ? "rgba(255,255,255,0.12)" : "#E2E8F0"}`,
              color: showAdZones ? "#92400E" : statusLight ? "#94A3B8" : "#64748B"
            }}
          >
            <span className="phone-ad-badge">AD</span>
            <span>{showAdZones ? bannerNote : "AdMob Adaptive Banner (320×50) · Safe Zone"}</span>
          </div>
        ) : showAdZones ? (
          <div
            className="phone-ad-slot"
            style={{
              background: "#DCFCE7",
              borderTop: "2px dashed #15803D",
              color: "#166534"
            }}
          >
            <span>✓ ZERO-DISTRACTION FOCUS SCREEN — Banner intentionally hidden</span>
          </div>
        ) : null}

        {/* Home indicator */}
        <div className="phone-home-bar-wrap" style={{ background: bg }}>
          <div className="phone-home-bar" style={{ background: statusLight ? "rgba(255,255,255,0.4)" : "rgba(15,23,42,0.28)" }} />
        </div>
      </div>
    </div>
  );
};
