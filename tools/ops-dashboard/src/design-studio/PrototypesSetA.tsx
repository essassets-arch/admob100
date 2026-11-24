import React, { useState } from "react";
import { PhoneDeviceFrame } from "./PhoneDeviceFrame";

interface ProtoProps {
  screenId: string;
  showAdZones: boolean;
}

/* ============================================================================
   #001 — NONOGRAM STUDIO OFFLINE (Kyoto Paper & Sumi Ink)
============================================================================ */
const TARGET_NONOGRAM = [
  [0, 1, 1, 1, 0],
  [1, 0, 1, 0, 1],
  [1, 1, 1, 1, 1],
  [0, 1, 0, 1, 0],
  [1, 0, 0, 0, 1]
];
const ROW_CLUES = ["3", "1 1 1", "5", "1 1", "1 1"];
const COL_CLUES = ["2 1", "1 2", "3", "1 2", "2 1"];

export const Proto001Nonogram: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [grid, setGrid] = useState<number[][]>([
    [0, 1, 1, 1, 0],
    [1, 2, 1, 2, 1],
    [1, 1, 0, 1, 1],
    [0, 1, 2, 1, 0],
    [0, 0, 0, 0, 1]
  ]);
  const [tool, setTool] = useState<1 | 2>(1); // 1 = Fill, 2 = Cross

  const toggleCell = (r: number, c: number) => {
    setGrid((prev) =>
      prev.map((row, ri) =>
        ri === r ? row.map((v, ci) => (ci === c ? (v === tool ? 0 : tool) : v)) : row
      )
    );
  };

  const solvedCount = grid.flat().filter((v, idx) => {
    const r = Math.floor(idx / 5);
    const c = idx % 5;
    return TARGET_NONOGRAM[r][c] === 1 && v === 1;
  }).length;
  const totalOnes = TARGET_NONOGRAM.flat().filter((v) => v === 1).length;

  return (
    <PhoneDeviceFrame bg="#F7F3EA" showAdZones={showAdZones} bannerVisible={screenId !== "hint"}>
      <div style={{ padding: "10px 16px 14px", color: "#161614", height: "100%", display: "flex", flexDirection: "column" }}>
        {/* Kyoto Minimal Header */}
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", borderBottom: "1.5px solid #161614", paddingBottom: 8, marginBottom: 12 }}>
          <div>
            <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10, letterSpacing: 1.2, color: "#6B6559" }}>NO. 042 · KYOTO 5×5</div>
            <div style={{ fontFamily: '"Fraunces", serif', fontSize: 19, fontWeight: 700, lineHeight: 1.15 }}>Temple Lantern</div>
          </div>
          <div style={{ textAlign: "right", fontFamily: '"JetBrains Mono", monospace', fontSize: 11 }}>
            <div style={{ fontWeight: 700, color: "#1D4E89" }}>{solvedCount}/{totalOnes} INK</div>
            <div style={{ color: "#6B6559" }}>01:48 · ♥♥♥</div>
          </div>
        </div>

        {screenId === "board" && (
          <>
            <div style={{ background: "#FFFDF9", border: "2px solid #161614", borderRadius: 10, padding: 10, boxShadow: "3px 3px 0 rgba(22,22,20,0.12)" }}>
              {/* Column clues */}
              <div style={{ display: "grid", gridTemplateColumns: "46px repeat(5, 1fr)", gap: 3, marginBottom: 4, textAlign: "center", fontFamily: '"JetBrains Mono", monospace', fontSize: 10, fontWeight: 700, color: "#474238" }}>
                <div />
                {COL_CLUES.map((cl, i) => <div key={i}>{cl}</div>)}
              </div>
              {/* Rows */}
              {grid.map((row, r) => {
                const rowMatch = row.every((v, ci) => (TARGET_NONOGRAM[r][ci] === 1 ? v === 1 : v !== 1));
                return (
                  <div key={r} style={{ display: "grid", gridTemplateColumns: "46px repeat(5, 1fr)", gap: 3, marginBottom: 3, alignItems: "center" }}>
                    <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10.5, fontWeight: 700, textAlign: "right", paddingRight: 6, color: rowMatch ? "#A39B8B" : "#161614", textDecoration: rowMatch ? "line-through" : "none" }}>
                      {ROW_CLUES[r]}
                    </div>
                    {row.map((val, c) => (
                      <button
                        key={c}
                        onClick={() => toggleCell(r, c)}
                        style={{
                          aspectRatio: "1 / 1",
                          borderRadius: 5,
                          border: "1.5px solid #161614",
                          background: val === 1 ? "#1D4E89" : "#FFFDF9",
                          color: "#D9482B",
                          fontWeight: 800,
                          fontSize: 16,
                          cursor: "pointer",
                          display: "grid",
                          placeItems: "center",
                          padding: 0
                        }}
                      >
                        {val === 2 ? "×" : ""}
                      </button>
                    ))}
                  </div>
                );
              })}
            </div>

            <div style={{ fontSize: 11, color: "#6B6559", textAlign: "center", marginTop: 8 }}>
              Tap tiles to play — row clues strike through automatically
            </div>

            {/* Ergonomic Floating Thumb Dock */}
            <div style={{ marginTop: "auto", paddingTop: 12, display: "flex", gap: 8 }}>
              <button
                onClick={() => setTool(1)}
                style={{
                  flex: 1,
                  padding: "10px 8px",
                  borderRadius: 10,
                  border: "1.5px solid #161614",
                  background: tool === 1 ? "#1D4E89" : "#FFFDF9",
                  color: tool === 1 ? "#FFFDF9" : "#161614",
                  fontWeight: 700,
                  fontSize: 12.5,
                  cursor: "pointer"
                }}
              >
                ■ Ink Fill
              </button>
              <button
                onClick={() => setTool(2)}
                style={{
                  flex: 1,
                  padding: "10px 8px",
                  borderRadius: 10,
                  border: "1.5px solid #161614",
                  background: tool === 2 ? "#D9482B" : "#FFFDF9",
                  color: tool === 2 ? "#FFFDF9" : "#161614",
                  fontWeight: 700,
                  fontSize: 12.5,
                  cursor: "pointer"
                }}
              >
                × Mark Out
              </button>
            </div>
          </>
        )}

        {screenId === "packs" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 9 }}>
            {[
              ["5×5 Warmup Folio", "180 / 250 solved", "#1D4E89"],
              ["10×10 Classic Editions", "94 / 300 solved", "#0F766E"],
              ["15×15 Deep Logic", "22 / 250 solved", "#B45309"],
              ["20×20 Master Scroll", "4 / 200 solved", "#991B1B"]
            ].map(([title, sub, col]) => (
              <div key={title} style={{ background: "#FFFDF9", border: "1.5px solid #161614", borderRadius: 10, padding: "11px 12px", display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                <div>
                  <div style={{ fontFamily: '"Fraunces", serif', fontWeight: 700, fontSize: 14.5 }}>{title}</div>
                  <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 11, color: "#6B6559" }}>{sub}</div>
                </div>
                <span style={{ background: col, color: "#fff", fontSize: 11, fontWeight: 700, padding: "4px 10px", borderRadius: 6 }}>OPEN</span>
              </div>
            ))}
            <div style={{ marginTop: 4, background: "#EFE9DC", borderRadius: 10, padding: 10, fontSize: 12 }}>
              <strong>Daily Streak:</strong> 14 days · Auto-backed up to your Google Drive / iCloud
            </div>
          </div>
        )}

        {screenId === "hint" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 12, marginTop: 10 }}>
            <div style={{ background: "#FFFDF9", border: "2px solid #161614", borderRadius: 12, padding: 14 }}>
              <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 11, color: "#1D4E89", fontWeight: 700 }}>DEDUCTIVE LOGIC HINT</div>
              <div style={{ fontFamily: '"Fraunces", serif', fontSize: 17, fontWeight: 700, margin: "6px 0" }}>Row 3 has clue “5”</div>
              <p style={{ margin: 0, fontSize: 12.5, color: "#474238" }}>
                Because this board is 5 cells wide, every single square in Row 3 is mathematically guaranteed to be Ink Filled.
              </p>
            </div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#161614", color: showAdZones ? "#92400E" : "#F7F3EA", borderRadius: 12, padding: 14, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              <div style={{ fontSize: 11, fontWeight: 700, letterSpacing: 0.8, opacity: 0.8 }}>OPTIONAL REWARDED VIDEO</div>
              <div style={{ fontSize: 15, fontWeight: 700, margin: "4px 0 8px" }}>Watch 1 short video → +3 Logic Hints</div>
              <div style={{ fontSize: 11.5, opacity: 0.85 }}>Never forced. High Tier-1 eCPM ($15–$35).</div>
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #011 — BLOCK GRID ZEN OFFLINE (Hinoki Woodcraft & Warm Brass)
============================================================================ */
const PIECES = [
  { name: "2-Bar", cells: [[0, 0], [0, 1]] },
  { name: "L-Corner", cells: [[0, 0], [1, 0], [1, 1]] },
  { name: "Square", cells: [[0, 0], [0, 1], [1, 0], [1, 1]] }
];

export const Proto011BlockZen: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [board, setBoard] = useState<number[][]>([
    [1, 1, 0, 0, 1, 1],
    [1, 0, 0, 0, 1, 0],
    [0, 0, 2, 2, 0, 0],
    [0, 1, 2, 2, 0, 0],
    [1, 1, 0, 0, 1, 1],
    [0, 0, 0, 1, 1, 1]
  ]);
  const [selectedPiece, setSelectedPiece] = useState(0);
  const [score, setScore] = useState(4280);
  const [woodSkin, setWoodSkin] = useState<"hinoki" | "walnut" | "slate" | "matcha">("hinoki");

  const skinColors = {
    hinoki: { fill: "#A46B39", alt: "#C88A4B", bg: "#F6EFE4", slot: "#E4D7C4" },
    walnut: { fill: "#5C3A21", alt: "#7C5131", bg: "#F2ECE4", slot: "#DCD1C2" },
    slate: { fill: "#334155", alt: "#475569", bg: "#F1F5F9", slot: "#DCE3EC" },
    matcha: { fill: "#4D7C52", alt: "#689B6E", bg: "#F3F6F0", slot: "#DCE4D5" }
  }[woodSkin];

  const placeAt = (r: number, c: number) => {
    const piece = PIECES[selectedPiece];
    const fits = piece.cells.every(([dr, dc]) => {
      const nr = r + dr;
      const nc = c + dc;
      return nr >= 0 && nr < 6 && nc >= 0 && nc < 6 && board[nr][nc] === 0;
    });
    if (!fits) return;
    const next = board.map((row) => [...row]);
    for (const [dr, dc] of piece.cells) next[r + dr][c + dc] = 2;
    let cleared = 0;
    for (let i = 0; i < 6; i++) {
      if (next[i].every((v) => v > 0)) {
        next[i] = [0, 0, 0, 0, 0, 0];
        cleared++;
      }
    }
    setBoard(next);
    setScore((s) => s + piece.cells.length * 10 + cleared * 120);
  };

  return (
    <PhoneDeviceFrame bg={skinColors.bg} showAdZones={showAdZones} bannerVisible={screenId === "play"}>
      <div style={{ padding: "10px 16px", color: "#2C1D11", height: "100%", display: "flex", flexDirection: "column" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 10 }}>
          <div>
            <div style={{ fontSize: 10.5, fontWeight: 700, color: "#8C6F56", letterSpacing: 1 }}>BEST 9,840</div>
            <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 28, fontWeight: 800, lineHeight: 1.05 }}>{score.toLocaleString()}</div>
          </div>
          <span style={{ background: "#2C1D11", color: "#F6EFE4", fontSize: 11, fontWeight: 700, padding: "5px 10px", borderRadius: 99 }}>
            COMBO ×3
          </span>
        </div>

        {screenId === "play" && (
          <>
            <div style={{ background: "#EADFCF", borderRadius: 14, padding: 8, boxShadow: "inset 0 2px 5px rgba(44,29,17,0.14)" }}>
              <div style={{ display: "grid", gridTemplateColumns: "repeat(6, 1fr)", gap: 5 }}>
                {board.map((row, r) =>
                  row.map((cell, c) => (
                    <button
                      key={`${r}-${c}`}
                      onClick={() => placeAt(r, c)}
                      style={{
                        aspectRatio: "1/1",
                        borderRadius: 7,
                        border: "none",
                        cursor: "pointer",
                        background: cell === 0 ? skinColors.slot : cell === 1 ? skinColors.fill : skinColors.alt,
                        boxShadow: cell > 0 ? "inset 0 2px 0 rgba(255,255,255,0.28), 0 2px 3px rgba(44,29,17,0.25)" : "inset 0 1px 2px rgba(44,29,17,0.12)"
                      }}
                    />
                  ))
                )}
              </div>
            </div>

            <div style={{ fontSize: 11, color: "#7C634C", textAlign: "center", margin: "8px 0 6px" }}>
              Select a wooden piece below, then tap an empty slot
            </div>

            {/* 3-piece wooden dock */}
            <div style={{ marginTop: "auto", background: "#EADFCF", borderRadius: 14, padding: 10, display: "flex", gap: 8 }}>
              {PIECES.map((p, idx) => (
                <button
                  key={p.name}
                  onClick={() => setSelectedPiece(idx)}
                  style={{
                    flex: 1,
                    padding: "9px 6px",
                    borderRadius: 10,
                    border: selectedPiece === idx ? "2px solid #2C1D11" : "1px solid #D3C3AD",
                    background: selectedPiece === idx ? "#FFFDF8" : "transparent",
                    cursor: "pointer",
                    fontWeight: 700,
                    fontSize: 11.5,
                    color: "#2C1D11"
                  }}
                >
                  {p.name}
                </button>
              ))}
            </div>
          </>
        )}

        {screenId === "skins" && (
          <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 10, marginTop: 8 }}>
            {(
              [
                ["hinoki", "Hinoki Cedar", "Free Default", "#A46B39"],
                ["walnut", "Smoked Walnut", "Watch 1 Ad", "#5C3A21"],
                ["slate", "Kyoto Slate", "Free Unlock", "#334155"],
                ["matcha", "Matcha Ceramic", "Watch 1 Ad", "#4D7C52"]
              ] as const
            ).map(([key, title, badge, swatch]) => (
              <button
                key={key}
                onClick={() => setWoodSkin(key)}
                style={{
                  background: "#FFFDF9",
                  border: woodSkin === key ? "2px solid #2C1D11" : "1px solid #D6C7B2",
                  borderRadius: 12,
                  padding: 12,
                  textAlign: "left",
                  cursor: "pointer"
                }}
              >
                <div style={{ width: 34, height: 34, borderRadius: 8, background: swatch, marginBottom: 8 }} />
                <div style={{ fontWeight: 700, fontSize: 13 }}>{title}</div>
                <div style={{ fontSize: 11, color: "#8C6F56" }}>{badge}</div>
              </button>
            ))}
          </div>
        )}

        {screenId === "revive" && (
          <div style={{ margin: "auto 0", background: "#FFFDF8", borderRadius: 16, padding: 18, border: "2px solid #2C1D11", textAlign: "center" }}>
            <div style={{ fontSize: 11, fontWeight: 800, color: "#B45309", letterSpacing: 1 }}>OUT OF MOVES</div>
            <div style={{ fontSize: 21, fontWeight: 800, margin: "6px 0" }}>Clear Center 3×3?</div>
            <p style={{ fontSize: 12.5, color: "#6B5644", margin: "0 0 14px" }}>Keep your 4,280 streak alive with one clean wood-blast revive.</p>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#8B5A2B", color: showAdZones ? "#92400E" : "#fff", padding: "11px 14px", borderRadius: 10, fontWeight: 700, fontSize: 13, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              ▶ Watch 1 Ad to Revive (1×/run)
            </div>
            <div style={{ marginTop: 10, fontSize: 12, color: "#8C6F56", fontWeight: 600 }}>No thanks, start fresh</div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #021 — OFFLINE PDF VAULT TOOLKIT (Swiss Archival Binder)
============================================================================ */
export const Proto021PdfVault: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [quality, setQuality] = useState(60);
  const [locked, setLocked] = useState(true);
  const estMb = (14.8 * (0.12 + (quality / 100) * 0.65)).toFixed(1);

  return (
    <PhoneDeviceFrame bg="#FFFFFF" showAdZones={showAdZones}>
      <div style={{ padding: "8px 16px 12px", color: "#111113", height: "100%", display: "flex", flexDirection: "column" }}>
        {/* Swiss Header */}
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 10 }}>
          <div style={{ fontFamily: '"Plus Jakarta Sans", sans-serif', fontWeight: 800, fontSize: 18 }}>
            <span style={{ color: "#C81E1E" }}>PDF</span> VAULT
          </div>
          <span style={{ background: "#DCFCE7", color: "#15803D", fontFamily: '"JetBrains Mono", monospace', fontSize: 9.5, fontWeight: 700, padding: "4px 8px", borderRadius: 6 }}>
            ● 0 BYTES UPLOADED
          </span>
        </div>

        {screenId === "tools" && (
          <>
            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
              {[
                ["MERGE", "Combine PDFs", "#C81E1E"],
                ["SPLIT", "Extract Pages", "#111113"],
                ["COMPRESS", "Shrink Local", "#111113"],
                ["IMG → PDF", "Scan Sheet", "#111113"],
                ["REORDER", "Drag Pages", "#111113"],
                ["AES LOCK", "Password PDF", "#111113"]
              ].map(([code, sub, col]) => (
                <div key={code} style={{ background: "#F4F4F5", border: "1px solid #E4E4E7", borderRadius: 10, padding: "12px 11px" }}>
                  <div style={{ fontFamily: '"JetBrains Mono", monospace', fontWeight: 800, fontSize: 12, color: col }}>{code}</div>
                  <div style={{ fontSize: 12, color: "#52525B", marginTop: 2 }}>{sub}</div>
                </div>
              ))}
            </div>

            <div style={{ marginTop: 14, borderTop: "1px solid #E4E4E7", paddingTop: 10 }}>
              <div style={{ fontSize: 11, fontWeight: 700, color: "#71717A", letterSpacing: 0.7, marginBottom: 6 }}>RECENT ON DEVICE</div>
              <div style={{ display: "flex", justifyContent: "space-between", fontSize: 12.5, padding: "6px 0", borderBottom: "1px solid #F4F4F5" }}>
                <strong>Lease_Signed_2026.pdf</strong>
                <span style={{ fontFamily: '"JetBrains Mono", monospace', color: "#71717A" }}>1.4 MB</span>
              </div>
              <div style={{ display: "flex", justifyContent: "space-between", fontSize: 12.5, padding: "6px 0" }}>
                <strong>Tax_Receipts_Q4.pdf</strong>
                <span style={{ fontFamily: '"JetBrains Mono", monospace', color: "#71717A" }}>3.1 MB</span>
              </div>
            </div>
          </>
        )}

        {screenId === "compress" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
            <div style={{ background: "#F4F4F5", borderRadius: 12, padding: 14, border: "1px solid #E4E4E7" }}>
              <div style={{ fontSize: 11, fontWeight: 700, color: "#71717A" }}>PORTFOLIO_DECK.PDF · 24 PAGES</div>
              <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", marginTop: 8 }}>
                <span style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 14, color: "#71717A", textDecoration: "line-through" }}>14.8 MB</span>
                <span style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 28, fontWeight: 800, color: "#C81E1E" }}>{estMb} MB</span>
              </div>
              <label style={{ display: "block", marginTop: 10, fontSize: 12, fontWeight: 600 }}>
                Image DPI Quality: {quality}%
                <input type="range" min={15} max={95} value={quality} onChange={(e) => setQuality(Number(e.target.value))} style={{ width: "100%", marginTop: 4 }} />
              </label>
            </div>

            <label style={{ display: "flex", justifyContent: "space-between", alignItems: "center", padding: "10px 12px", border: "1px solid #E4E4E7", borderRadius: 10, fontSize: 13, fontWeight: 600 }}>
              <span>AES-256 Password Lock</span>
              <input type="checkbox" checked={locked} onChange={(e) => setLocked(e.target.checked)} />
            </label>

            <div style={{ background: "#C81E1E", color: "#fff", textAlign: "center", padding: 12, borderRadius: 10, fontWeight: 700, fontSize: 13.5 }}>
              Compress Locally Now →
            </div>
          </div>
        )}

        {screenId === "vault" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#F4F4F5", borderRadius: 10, padding: 12, fontSize: 12.5 }}>
              <strong>Zero-Cloud Guarantee:</strong> Files stay strictly inside your phone storage. Export anytime via encrypted <code>.essbackup</code>.
            </div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#111113", color: showAdZones ? "#92400E" : "#fff", borderRadius: 10, padding: 12, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              <div style={{ fontSize: 11, opacity: 0.8 }}>REWARDED UNLOCK</div>
              <div style={{ fontWeight: 700, fontSize: 13.5, marginTop: 2 }}>Watch 1 Ad → Batch Merge 25+ PDFs</div>
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #031 — LOAN, MORTGAGE & EMI PRO (Zurich Private Banking Ledger)
============================================================================ */
export const Proto031LoanEmi: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [extraMonthly, setExtraMonthly] = useState(250);
  const principal = 360000;
  const r = 0.064 / 12;
  const basePmt = (principal * r) / (1 - Math.pow(1 + r, -360));
  // Compute real payoff months with extra monthly payment
  let bal = principal;
  let months = 0;
  let totalInt = 0;
  while (bal > 0 && months < 360) {
    const interest = bal * r;
    totalInt += interest;
    bal = bal + interest - (basePmt + extraMonthly);
    months++;
  }
  const baseTotalInt = basePmt * 360 - principal;
  const interestSaved = Math.max(0, Math.round(baseTotalInt - totalInt));
  const yearsSaved = ((360 - months) / 12).toFixed(1);

  return (
    <PhoneDeviceFrame bg="#FCFBF7" showAdZones={showAdZones}>
      <div style={{ padding: "8px 16px 12px", color: "#1C2421", height: "100%", display: "flex", flexDirection: "column" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", borderBottom: "1px solid #E5E0D5", paddingBottom: 8, marginBottom: 10 }}>
          <div style={{ fontFamily: '"Fraunces", serif', fontSize: 17, fontWeight: 700, color: "#0B3B2E" }}>Zurich Ledger · EMI</div>
          <span style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10.5, color: "#B8893A", fontWeight: 700 }}>6.40% APR</span>
        </div>

        {screenId === "calc" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#0B3B2E", color: "#FCFBF7", borderRadius: 14, padding: "14px 16px" }}>
              <div style={{ fontSize: 10.5, letterSpacing: 1, opacity: 0.75 }}>MONTHLY PAYMENT ($360K · 30 YR)</div>
              <div style={{ fontFamily: '"Fraunces", serif', fontSize: 32, fontWeight: 700, marginTop: 2 }}>
                ${Math.round(basePmt + extraMonthly).toLocaleString()}
                <span style={{ fontSize: 13, fontWeight: 400, opacity: 0.75 }}>/mo</span>
              </div>
              <div style={{ height: 8, background: "rgba(255,255,255,0.18)", borderRadius: 99, overflow: "hidden", marginTop: 10, display: "flex" }}>
                <div style={{ width: "54%", background: "#4ADE80" }} />
                <div style={{ width: "46%", background: "#D4A353" }} />
              </div>
              <div style={{ display: "flex", justifyContent: "space-between", fontSize: 10.5, marginTop: 5, opacity: 0.85 }}>
                <span>● Principal $360k</span>
                <span>● Interest ${Math.round(totalInt / 1000)}k</span>
              </div>
            </div>

            <div style={{ background: "#FFFFFF", border: "1px solid #E5E0D5", borderRadius: 12, padding: 12 }}>
              <div style={{ display: "flex", justifyContent: "space-between", fontSize: 12.5, fontWeight: 700 }}>
                <span>Extra Monthly Prepayment</span>
                <span style={{ fontFamily: '"JetBrains Mono", monospace', color: "#0B3B2E" }}>+${extraMonthly}/mo</span>
              </div>
              <input
                type="range"
                min={0}
                max={1000}
                step={50}
                value={extraMonthly}
                onChange={(e) => setExtraMonthly(Number(e.target.value))}
                style={{ width: "100%", margin: "8px 0" }}
              />
              <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8, marginTop: 6 }}>
                <div style={{ background: "#F4F7F5", borderRadius: 8, padding: 8 }}>
                  <div style={{ fontSize: 10, color: "#5A6B64", fontWeight: 700 }}>INTEREST SAVED</div>
                  <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 15, fontWeight: 800, color: "#0B3B2E" }}>
                    ${interestSaved.toLocaleString()}
                  </div>
                </div>
                <div style={{ background: "#FBF6EC", borderRadius: 8, padding: 8 }}>
                  <div style={{ fontSize: 10, color: "#8C6928", fontWeight: 700 }}>TIME CUT</div>
                  <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 15, fontWeight: 800, color: "#B8893A" }}>
                    {yearsSaved} yrs
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}

        {screenId === "compare" && (
          <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
            <div style={{ background: "#FFFFFF", border: "1px solid #E5E0D5", borderRadius: 12, padding: 12 }}>
              <div style={{ fontSize: 11, fontWeight: 700, color: "#64748B" }}>BANK A · 30 YR</div>
              <div style={{ fontFamily: '"Fraunces", serif', fontSize: 22, fontWeight: 700, margin: "4px 0" }}>$2,252</div>
              <div style={{ fontSize: 11.5, color: "#475569" }}>6.40% APR<br />Int: $450,820</div>
            </div>
            <div style={{ background: "#FFFFFF", border: "2px solid #0B3B2E", borderRadius: 12, padding: 12 }}>
              <div style={{ fontSize: 10, fontWeight: 800, color: "#B8893A" }}>★ SAVES $186K</div>
              <div style={{ fontFamily: '"Fraunces", serif', fontSize: 22, fontWeight: 700, margin: "4px 0", color: "#0B3B2E" }}>$2,558</div>
              <div style={{ fontSize: 11.5, color: "#475569" }}>5.90% · 20 YR<br />Int: $264,110</div>
            </div>
          </div>
        )}

        {screenId === "schedule" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#FFFFFF", border: "1px solid #E5E0D5", borderRadius: 12, padding: 12, fontFamily: '"JetBrains Mono", monospace', fontSize: 11 }}>
              <div style={{ display: "flex", justifyContent: "space-between", fontWeight: 700, borderBottom: "1px solid #E5E0D5", paddingBottom: 6, marginBottom: 6 }}>
                <span>YEAR</span><span>PRIN</span><span>INT</span><span>BAL</span>
              </div>
              {[
                ["2027", "$7.4k", "$22.6k", "$352k"],
                ["2028", "$7.9k", "$22.1k", "$344k"],
                ["2029", "$8.4k", "$21.6k", "$336k"],
                ["2030", "$9.0k", "$21.0k", "$327k"]
              ].map(([y, p, i, b]) => (
                <div key={y} style={{ display: "flex", justifyContent: "space-between", padding: "4px 0" }}>
                  <span>{y}</span><span style={{ color: "#0B3B2E" }}>{p}</span><span style={{ color: "#B8893A" }}>{i}</span><span>{b}</span>
                </div>
              ))}
            </div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#0B3B2E", color: showAdZones ? "#92400E" : "#FCFBF7", borderRadius: 10, padding: 11, textAlign: "center", fontWeight: 700, fontSize: 12.5, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              ▶ Watch 1 Ad → Export Full 30-Year PDF Ledger
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #041 — SOUND METER (dB) & SPECTRUM (Braun / Teenage Engineering Hardware)
============================================================================ */
const NOISE_PROFILES = {
  library: { label: "QUIET ROOM", db: 38, min: 34, avg: 37, max: 42, tier: "SAFE · Library", color: "#22C55E", bars: [18, 25, 32, 24, 20, 16, 14, 12, 10, 8] },
  office: { label: "CAFE / OFFICE", db: 61, min: 52, avg: 59, max: 67, tier: "NORMAL · Conversation", color: "#38BDF8", bars: [38, 52, 64, 58, 48, 42, 34, 28, 22, 18] },
  traffic: { label: "CITY TRAFFIC", db: 84, min: 76, avg: 82, max: 89, tier: "CAUTION · 8h Limit", color: "#F59E0B", bars: [72, 82, 88, 76, 68, 62, 54, 48, 40, 34] },
  concert: { label: "LOUD CONCERT", db: 99, min: 92, avg: 97, max: 104, tier: "RISK · Ear Protection", color: "#F04E23", bars: [92, 98, 95, 90, 86, 82, 76, 70, 62, 56] }
};

export const Proto041SoundMeter: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [env, setEnv] = useState<keyof typeof NOISE_PROFILES>("traffic");
  const [calOffset, setCalOffset] = useState(0);
  const p = NOISE_PROFILES[env];
  const dbVal = p.db + calOffset;

  return (
    <PhoneDeviceFrame bg="#EAE8E2" showAdZones={showAdZones}>
      <div style={{ padding: "8px 16px 12px", color: "#1B1D1F", height: "100%", display: "flex", flexDirection: "column" }}>
        {/* Engraved Hardware Plate Header */}
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 10 }}>
          <div style={{ fontFamily: '"Space Grotesk", sans-serif', fontWeight: 700, fontSize: 14, letterSpacing: 1.4 }}>
            EMPEROR <span style={{ color: "#F04E23" }}>SPL-01</span>
          </div>
          <span style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10, color: "#57534E" }}>CAL {calOffset >= 0 ? `+${calOffset}` : calOffset}.0 dB</span>
        </div>

        {screenId === "meter" && (
          <>
            {/* Recessed Matte Display Window */}
            <div style={{ background: "#181A1C", color: "#F8FAFC", borderRadius: 14, padding: 14, boxShadow: "inset 0 3px 10px rgba(0,0,0,0.6)" }}>
              <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline" }}>
                <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 44, fontWeight: 800, lineHeight: 1, color: p.color }}>
                  {dbVal}
                  <span style={{ fontSize: 15, color: "#94A3B8", marginLeft: 4 }}>dB</span>
                </div>
                <span style={{ fontSize: 10, fontFamily: '"JetBrains Mono", monospace', background: "rgba(255,255,255,0.08)", padding: "4px 7px", borderRadius: 5, color: p.color }}>
                  {p.tier}
                </span>
              </div>

              {/* 10-band spectrum */}
              <div style={{ display: "flex", alignItems: "flex-end", gap: 5, height: 64, marginTop: 14 }}>
                {p.bars.map((h, idx) => (
                  <div key={idx} style={{ flex: 1, height: `${h}%`, borderRadius: 3, background: h > 80 ? "#F04E23" : p.color, transition: "height 0.25s" }} />
                ))}
              </div>

              <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr 1fr", gap: 8, marginTop: 12, paddingTop: 10, borderTop: "1px solid rgba(255,255,255,0.1)", fontFamily: '"JetBrains Mono", monospace', fontSize: 11 }}>
                <div><span style={{ color: "#64748B" }}>MIN </span><strong>{p.min + calOffset}</strong></div>
                <div><span style={{ color: "#64748B" }}>AVG </span><strong>{p.avg + calOffset}</strong></div>
                <div><span style={{ color: "#64748B" }}>MAX </span><strong style={{ color: "#F04E23" }}>{p.max + calOffset}</strong></div>
              </div>
            </div>

            {/* Interactive Acoustic Simulator Rocker */}
            <div style={{ marginTop: 10, display: "grid", gridTemplateColumns: "1fr 1fr", gap: 6 }}>
              {(Object.keys(NOISE_PROFILES) as Array<keyof typeof NOISE_PROFILES>).map((k) => (
                <button
                  key={k}
                  onClick={() => setEnv(k)}
                  style={{
                    padding: "7px 8px",
                    borderRadius: 8,
                    border: env === k ? "1.5px solid #181A1C" : "1px solid #C8C4BA",
                    background: env === k ? "#FFFFFF" : "#DEDAD0",
                    fontFamily: '"Space Grotesk", sans-serif',
                    fontSize: 11,
                    fontWeight: 700,
                    cursor: "pointer"
                  }}
                >
                  {NOISE_PROFILES[k].label}
                </button>
              ))}
            </div>

            {/* Physical Orange REC Switch */}
            <div style={{ marginTop: "auto", paddingTop: 10, display: "flex", gap: 8 }}>
              <div style={{ flex: 1, background: "#F04E23", color: "#fff", borderRadius: 10, padding: "10px", textAlign: "center", fontWeight: 800, fontSize: 12.5, letterSpacing: 0.6 }}>
                ● REC LOG SESSION
              </div>
            </div>
          </>
        )}

        {screenId === "calibrate" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#FFFFFF", border: "1px solid #CFCBC2", borderRadius: 12, padding: 14 }}>
              <div style={{ fontSize: 11, fontWeight: 700, color: "#57534E" }}>HARDWARE MIC CALIBRATION</div>
              <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginTop: 10 }}>
                <button onClick={() => setCalOffset((v) => Math.max(-15, v - 1))} style={{ width: 40, height: 40, borderRadius: 9, border: "1px solid #1B1D1F", background: "#EAE8E2", fontWeight: 800, fontSize: 18, cursor: "pointer" }}>−</button>
                <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 24, fontWeight: 800 }}>{calOffset >= 0 ? `+${calOffset}` : calOffset}.0 dB</div>
                <button onClick={() => setCalOffset((v) => Math.min(15, v + 1))} style={{ width: 40, height: 40, borderRadius: 9, border: "1px solid #1B1D1F", background: "#EAE8E2", fontWeight: 800, fontSize: 18, cursor: "pointer" }}>+</button>
              </div>
            </div>
            <div style={{ background: "#FFFFFF", border: "1px solid #CFCBC2", borderRadius: 12, padding: 12, fontSize: 12 }}>
              <strong>WHO Reference Tiers</strong>
              <div style={{ marginTop: 6, display: "flex", flexDirection: "column", gap: 4 }}>
                <span>35 dB — Library / Whisper</span>
                <span>60 dB — Normal Office / Speech</span>
                <span>85 dB — Heavy Traffic (8h limit)</span>
                <span style={{ color: "#F04E23", fontWeight: 700 }}>100 dB+ — Ear Protection Required</span>
              </div>
            </div>
          </div>
        )}

        {screenId === "logs" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
            {[
              ["Apt 4B HVAC Unit", "Avg 68 dB · Peak 79 dB", "Nov 22"],
              ["Street Construction", "Avg 86 dB · Peak 97 dB", "Nov 19"]
            ].map(([name, stat, dt]) => (
              <div key={name} style={{ background: "#FFFFFF", border: "1px solid #CFCBC2", borderRadius: 10, padding: 11 }}>
                <div style={{ display: "flex", justifyContent: "space-between", fontWeight: 700, fontSize: 13 }}>
                  <span>{name}</span><span style={{ color: "#78716C", fontSize: 11 }}>{dt}</span>
                </div>
                <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 11.5, color: "#F04E23", marginTop: 3 }}>{stat}</div>
              </div>
            ))}
            <div style={{ background: showAdZones ? "#FEF3C7" : "#181A1C", color: showAdZones ? "#92400E" : "#fff", padding: 11, borderRadius: 10, textAlign: "center", fontWeight: 700, fontSize: 12, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              ▶ Watch 1 Ad → Export Timestamped PDF / CSV Evidence
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};
