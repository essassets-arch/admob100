import React, { useEffect, useState } from "react";
import { PhoneDeviceFrame } from "./PhoneDeviceFrame";

interface ProtoProps {
  screenId: string;
  showAdZones: boolean;
}

/* ============================================================================
   #051 — SHIFT WORK & ROTATING ROSTER (Nordic Hospital Clarity)
============================================================================ */
type ShiftCode = "D" | "E" | "N" | "OFF";
const SHIFT_STYLE: Record<ShiftCode, { bg: string; fg: string; hrs: number; rate: number }> = {
  D: { bg: "#FEF3C7", fg: "#B45309", hrs: 12, rate: 42 },
  E: { bg: "#E0E7FF", fg: "#4338CA", hrs: 8, rate: 46 },
  N: { bg: "#1E3A8A", fg: "#FFFFFF", hrs: 12, rate: 50 },
  OFF: { bg: "#F1F5F9", fg: "#64748B", hrs: 0, rate: 0 }
};

export const Proto051ShiftRoster: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [brush, setBrush] = useState<ShiftCode>("D");
  const [days, setDays] = useState<ShiftCode[]>([
    "D", "D", "N", "N", "OFF", "OFF", "OFF",
    "OFF", "D", "D", "N", "N", "OFF", "OFF",
    "OFF", "OFF", "D", "D", "N", "N", "OFF"
  ]);

  const paintDay = (idx: number) => {
    setDays((prev) => prev.map((d, i) => (i === idx ? brush : d)));
  };

  const totalHours = days.reduce((s, d) => s + SHIFT_STYLE[d].hrs, 0);
  const estPay = days.reduce((s, d) => s + SHIFT_STYLE[d].hrs * SHIFT_STYLE[d].rate, 0);

  return (
    <PhoneDeviceFrame bg="#FFFFFF" showAdZones={showAdZones}>
      <div style={{ padding: "8px 15px 12px", color: "#0F172A", height: "100%", display: "flex", flexDirection: "column" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 8 }}>
          <div>
            <div style={{ fontSize: 10.5, fontWeight: 700, color: "#64748B" }}>ICU WARD · 4-ON / 4-OFF</div>
            <div style={{ fontFamily: '"Plus Jakarta Sans", sans-serif', fontWeight: 800, fontSize: 18 }}>November 2026</div>
          </div>
          <div style={{ textAlign: "right", fontFamily: '"JetBrains Mono", monospace' }}>
            <div style={{ fontSize: 13, fontWeight: 800, color: "#0F766E" }}>${estPay.toLocaleString()}</div>
            <div style={{ fontSize: 10.5, color: "#64748B" }}>{totalHours}h logged</div>
          </div>
        </div>

        {screenId === "calendar" && (
          <>
            <div style={{ display: "grid", gridTemplateColumns: "repeat(7, 1fr)", gap: 4, textAlign: "center", fontSize: 10, fontWeight: 700, color: "#94A3B8", marginBottom: 4 }}>
              {["M", "T", "W", "T", "F", "S", "S"].map((w, i) => <div key={i}>{w}</div>)}
            </div>
            <div style={{ display: "grid", gridTemplateColumns: "repeat(7, 1fr)", gap: 5 }}>
              {days.map((code, idx) => {
                const st = SHIFT_STYLE[code];
                return (
                  <button
                    key={idx}
                    onClick={() => paintDay(idx)}
                    style={{
                      borderRadius: 8,
                      border: "1px solid #E2E8F0",
                      background: st.bg,
                      color: st.fg,
                      padding: "6px 2px",
                      cursor: "pointer",
                      display: "flex",
                      flexDirection: "column",
                      alignItems: "center",
                      gap: 2
                    }}
                  >
                    <span style={{ fontSize: 9.5, opacity: 0.75 }}>{idx + 1}</span>
                    <span style={{ fontSize: 11, fontWeight: 800 }}>{code}</span>
                  </button>
                );
              })}
            </div>

            <div style={{ fontSize: 11, color: "#64748B", textAlign: "center", marginTop: 8 }}>
              Pick a shift brush below and tap any day to repaint
            </div>

            {/* Sticky Bottom Stamp Brush Bar */}
            <div style={{ marginTop: "auto", background: "#F4F7FA", borderRadius: 12, padding: 8, display: "flex", gap: 6, border: "1px solid #E2E8F0" }}>
              {(["D", "E", "N", "OFF"] as ShiftCode[]).map((code) => (
                <button
                  key={code}
                  onClick={() => setBrush(code)}
                  style={{
                    flex: 1,
                    padding: "8px 4px",
                    borderRadius: 8,
                    border: brush === code ? "2px solid #0F172A" : "1px solid #CBD5E1",
                    background: SHIFT_STYLE[code].bg,
                    color: SHIFT_STYLE[code].fg,
                    fontWeight: 800,
                    fontSize: 12,
                    cursor: "pointer"
                  }}
                >
                  {code}
                </button>
              ))}
            </div>
          </>
        )}

        {screenId === "patterns" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
            {[
              ["4-On / 4-Off (2D · 2N · 4OFF)", "Hospital & EMS Standard"],
              ["Pitman 2-2-3 Rotation", "Police & Fire 12h"],
              ["Continental 8-Hour Loop", "Manufacturing Plants"]
            ].map(([name, desc]) => (
              <div key={name} style={{ background: "#F4F7FA", border: "1px solid #E2E8F0", borderRadius: 10, padding: 11 }}>
                <div style={{ fontWeight: 700, fontSize: 13 }}>{name}</div>
                <div style={{ fontSize: 11.5, color: "#64748B" }}>{desc} · Paint 12 months in 1 tap</div>
              </div>
            ))}
          </div>
        )}

        {screenId === "pay" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#F4F7FA", borderRadius: 12, padding: 12, border: "1px solid #E2E8F0", fontSize: 12.5 }}>
              <div style={{ display: "flex", justifyContent: "space-between", padding: "4px 0" }}><span>Day Hours (72h × $42)</span><strong>$3,024</strong></div>
              <div style={{ display: "flex", justifyContent: "space-between", padding: "4px 0" }}><span>Night Differential (+$8/h)</span><strong>$3,600</strong></div>
              <div style={{ display: "flex", justifyContent: "space-between", padding: "6px 0 0", borderTop: "1px solid #CBD5E1", color: "#0F766E", fontWeight: 800 }}><span>Estimated Gross</span><span>${estPay.toLocaleString()}</span></div>
            </div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#0F766E", color: showAdZones ? "#92400E" : "#fff", padding: 11, borderRadius: 10, textAlign: "center", fontWeight: 700, fontSize: 12, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              ▶ Watch 1 Ad → Compare Partner Roster &amp; Export Pay PDF
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #061 — HIIT, TABATA & BOXING TIMER (Kinetic Gym Wall-Clock)
============================================================================ */
export const Proto061HiitTimer: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [phase, setPhase] = useState<"WORK" | "REST" | "PREP">("WORK");
  const [sec, setSec] = useState(20);
  const [running, setRunning] = useState(false);

  useEffect(() => {
    if (!running) return;
    const t = setInterval(() => {
      setSec((s) => (s <= 1 ? (phase === "WORK" ? 10 : 20) : s - 1));
    }, 1000);
    return () => clearInterval(t);
  }, [running, phase]);

  const theme =
    screenId === "presets" || screenId === "summary"
      ? { bg: "#0B0C0E", fg: "#FFFFFF", lightStatus: true }
      : phase === "WORK"
        ? { bg: "#C6F62A", fg: "#0B0C0E", lightStatus: false }
        : phase === "REST"
          ? { bg: "#E11D48", fg: "#FFFFFF", lightStatus: true }
          : { bg: "#F59E0B", fg: "#0B0C0E", lightStatus: false };

  return (
    <PhoneDeviceFrame
      bg={theme.bg}
      statusLight={theme.lightStatus}
      showAdZones={showAdZones}
      bannerVisible={screenId === "presets"}
      bannerNote="Banner ONLY on Preset Deck — hidden during live workout!"
    >
      <div style={{ padding: "8px 18px 16px", color: theme.fg, height: "100%", display: "flex", flexDirection: "column" }}>
        {screenId === "clock" && (
          <>
            <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
              <span style={{ fontFamily: '"Barlow Condensed", sans-serif', fontWeight: 800, fontSize: 22, letterSpacing: 1 }}>
                TABATA · ROUND 4 / 8
              </span>
              <span style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 12, fontWeight: 700 }}>02:30 LEFT</span>
            </div>

            {/* Round Pips */}
            <div style={{ display: "flex", gap: 4, marginTop: 8 }}>
              {[1, 2, 3, 4, 5, 6, 7, 8].map((r) => (
                <div
                  key={r}
                  style={{
                    flex: 1,
                    height: 6,
                    borderRadius: 99,
                    background: r <= 4 ? theme.fg : "rgba(0,0,0,0.22)"
                  }}
                />
              ))}
            </div>

            <div style={{ margin: "auto 0", textAlign: "center" }}>
              <div style={{ fontFamily: '"Barlow Condensed", sans-serif', fontSize: 26, fontWeight: 800, letterSpacing: 3 }}>
                {phase}
              </div>
              <div style={{ fontFamily: '"Barlow Condensed", sans-serif', fontSize: 106, fontWeight: 800, lineHeight: 0.9, letterSpacing: -2 }}>
                00:{String(sec).padStart(2, "0")}
              </div>
              <div style={{ marginTop: 8, fontSize: 13, fontWeight: 700, opacity: 0.78 }}>
                NEXT: {phase === "WORK" ? "REST · 00:10" : "WORK · 00:20"}
              </div>
            </div>

            {/* Interactive Phase Switch + Play/Pause */}
            <div style={{ display: "flex", gap: 6, marginBottom: 8 }}>
              {(["WORK", "REST", "PREP"] as const).map((p) => (
                <button
                  key={p}
                  onClick={() => {
                    setPhase(p);
                    setSec(p === "WORK" ? 20 : p === "REST" ? 10 : 5);
                  }}
                  style={{
                    flex: 1,
                    padding: "7px",
                    borderRadius: 8,
                    border: `1.5px solid ${theme.fg}`,
                    background: phase === p ? theme.fg : "transparent",
                    color: phase === p ? theme.bg : theme.fg,
                    fontWeight: 800,
                    fontSize: 11.5,
                    cursor: "pointer"
                  }}
                >
                  {p}
                </button>
              ))}
            </div>
            <button
              onClick={() => setRunning((r) => !r)}
              style={{
                width: "100%",
                padding: "13px",
                borderRadius: 12,
                border: "none",
                background: theme.fg,
                color: theme.bg,
                fontFamily: '"Barlow Condensed", sans-serif',
                fontSize: 22,
                fontWeight: 800,
                letterSpacing: 1.5,
                cursor: "pointer"
              }}
            >
              {running ? "PAUSE TIMER" : "START LIVE CLOCK"}
            </button>
          </>
        )}

        {screenId === "presets" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ fontFamily: '"Barlow Condensed", sans-serif', fontSize: 26, fontWeight: 800 }}>WORKOUT DECKS</div>
            {[
              ["TABATA CLASSIC", "20s Work / 10s Rest · 8 Rounds", "#C6F62A"],
              ["BOXING PRO ROUNDS", "3:00 Work / 1:00 Rest · 12 Rounds", "#E11D48"],
              ["KETTLEBELL EMOM", "Every Minute · 20 Rounds", "#F59E0B"]
            ].map(([t, s, c]) => (
              <div key={t} style={{ background: "#181A1F", borderLeft: `5px solid ${c}`, borderRadius: 10, padding: "12px 14px" }}>
                <div style={{ fontFamily: '"Barlow Condensed", sans-serif', fontSize: 20, fontWeight: 800 }}>{t}</div>
                <div style={{ fontSize: 12, color: "#94A3B8" }}>{s}</div>
              </div>
            ))}
          </div>
        )}

        {screenId === "summary" && (
          <div style={{ margin: "auto 0", textAlign: "center" }}>
            <div style={{ color: "#C6F62A", fontFamily: '"Barlow Condensed", sans-serif', fontSize: 34, fontWeight: 800 }}>SESSION CRUSHED</div>
            <div style={{ fontSize: 14, color: "#94A3B8", margin: "6px 0 18px" }}>8 Rounds · 04:00 Total · 6-Day Streak</div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#181A1F", color: showAdZones ? "#92400E" : "#fff", padding: 12, borderRadius: 10, fontSize: 12, border: showAdZones ? "2px dashed #D97706" : "1px solid #2A2E37" }}>
              Natural Transition Interstitial Zone (≥180s cooldown)
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #071 — SPACED REPETITION CARDS SM-2 (Oxford Index Card & Fountain Ink)
============================================================================ */
const FLASHCARDS = [
  { deck: "NEUROANATOMY · CARD 4/14", q: "Which cranial nerve innervates the superior oblique muscle of the eye?", a: "CN IV — Trochlear Nerve (SO₄ · LR₆ mnemonic)" },
  { deck: "AWS ARCHITECT · CARD 5/14", q: "What is the maximum payload size of a single Amazon SQS standard message?", a: "256 KB (larger payloads use S3 Extended Client Library)" },
  { deck: "SPANISH B2 · CARD 6/14", q: "Translate idiomatically: “A pesar de todo, valió la pena.”", a: "“In spite of everything, it was worth it.”" }
];

export const Proto071Flashcards: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [cardIdx, setCardIdx] = useState(0);
  const [flipped, setFlipped] = useState(false);
  const card = FLASHCARDS[cardIdx];

  const rateNext = () => {
    setFlipped(false);
    setCardIdx((i) => (i + 1) % FLASHCARDS.length);
  };

  return (
    <PhoneDeviceFrame bg="#EFECE4" showAdZones={showAdZones} bannerVisible={screenId !== "study"}>
      <div style={{ padding: "8px 16px 14px", color: "#163A70", height: "100%", display: "flex", flexDirection: "column" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 10 }}>
          <div style={{ fontFamily: '"Fraunces", serif', fontWeight: 700, fontSize: 17 }}>Oxford SM-2</div>
          <span style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10.5, background: "#E2DDD0", padding: "3px 8px", borderRadius: 6, fontWeight: 700 }}>
            14 DUE TODAY
          </span>
        </div>

        {screenId === "study" && (
          <>
            {/* Physical 3x5 Ruled Index Card */}
            <button
              onClick={() => setFlipped((f) => !f)}
              style={{
                flex: 1,
                background: "#FFFDF8",
                borderRadius: 12,
                border: "1px solid #D5CEBF",
                boxShadow: "0 8px 20px rgba(22,58,112,0.10), 0 2px 4px rgba(0,0,0,0.06)",
                padding: 0,
                textAlign: "left",
                cursor: "pointer",
                display: "flex",
                flexDirection: "column",
                overflow: "hidden"
              }}
            >
              <div style={{ padding: "10px 14px", borderBottom: "2px solid #C2413B", fontFamily: '"JetBrains Mono", monospace', fontSize: 10, fontWeight: 700, color: "#64748B", display: "flex", justifyContent: "space-between" }}>
                <span>{card.deck}</span>
                <span>{flipped ? "ANSWER" : "TAP TO FLIP"}</span>
              </div>
              <div
                style={{
                  flex: 1,
                  padding: "18px 16px",
                  backgroundImage: "repeating-linear-gradient(transparent, transparent 27px, #E6EEF8 28px)",
                  display: "flex",
                  flexDirection: "column",
                  justifyContent: "center"
                }}
              >
                <div style={{ fontFamily: '"Fraunces", serif', fontSize: 18, fontWeight: 600, color: "#0F172A", lineHeight: 1.45 }}>
                  {card.q}
                </div>
                {flipped && (
                  <div style={{ marginTop: 18, paddingTop: 12, borderTop: "1.5px dashed #163A70", color: "#15803D", fontWeight: 700, fontSize: 14.5 }}>
                    {card.a}
                  </div>
                )}
              </div>
            </button>

            <div style={{ marginTop: 12, display: "grid", gridTemplateColumns: "repeat(4, 1fr)", gap: 6 }}>
              {[
                ["Again", "1m", "#C2413B"],
                ["Hard", "6h", "#B45309"],
                ["Good", "4d", "#163A70"],
                ["Easy", "11d", "#15803D"]
              ].map(([lbl, iv, col]) => (
                <button
                  key={lbl}
                  onClick={rateNext}
                  style={{
                    background: "#FFFDF8",
                    border: `1.5px solid ${col}`,
                    color: col,
                    borderRadius: 9,
                    padding: "8px 4px",
                    cursor: "pointer",
                    fontWeight: 700,
                    fontSize: 11.5
                  }}
                >
                  <div>{lbl}</div>
                  <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10, opacity: 0.8 }}>{iv}</div>
                </button>
              ))}
            </div>
          </>
        )}

        {screenId === "decks" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 9 }}>
            {[
              ["Neuroanatomy Finals", "14 due · 320 cards"],
              ["AWS Solutions Architect", "8 due · 480 cards"],
              ["Spanish B2 Idioms", "22 due · 610 cards"]
            ].map(([name, meta]) => (
              <div key={name} style={{ background: "#FFFDF8", border: "1px solid #D5CEBF", borderRadius: 10, padding: 12 }}>
                <div style={{ fontFamily: '"Fraunces", serif', fontWeight: 700, fontSize: 15, color: "#0F172A" }}>{name}</div>
                <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 11, color: "#163A70", marginTop: 2 }}>{meta}</div>
              </div>
            ))}
            <div style={{ background: "#DCFCE7", color: "#166534", fontSize: 11.5, padding: "8px 10px", borderRadius: 8, fontWeight: 600 }}>
              ✓ Backed up to your personal Drive / iCloud
            </div>
          </div>
        )}

        {screenId === "forecast" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#FFFDF8", border: "1px solid #D5CEBF", borderRadius: 12, padding: 12 }}>
              <div style={{ fontSize: 11, fontWeight: 700, color: "#64748B", marginBottom: 10 }}>7-DAY REVIEW WORKLOAD</div>
              <div style={{ display: "flex", alignItems: "flex-end", gap: 8, height: 80 }}>
                {[68, 42, 85, 50, 34, 60, 28].map((h, i) => (
                  <div key={i} style={{ flex: 1, height: `${h}%`, background: i === 0 ? "#C2413B" : "#163A70", borderRadius: "4px 4px 0 0" }} />
                ))}
              </div>
            </div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#163A70", color: showAdZones ? "#92400E" : "#fff", padding: 11, borderRadius: 10, textAlign: "center", fontWeight: 700, fontSize: 12, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              ▶ Watch 1 Ad → Unlock Exam Cram Mode (24h)
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #081 — DIY PAINT, TILE & CONCRETE PRO (Architect's Blueprint)
============================================================================ */
export const Proto081DiyBlueprint: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [perimeter, setPerimeter] = useState(52);
  const [height, setHeight] = useState(9);
  const [coats, setCoats] = useState(2);
  const [openings, setOpenings] = useState(3);

  const grossSqFt = perimeter * height;
  const netSqFt = Math.max(40, grossSqFt - openings * 18);
  const gallons = Math.ceil(((netSqFt * coats) / 350) * 1.1);
  const estCost = gallons * 44;

  return (
    <PhoneDeviceFrame bg="#FAFBFD" showAdZones={showAdZones}>
      <div style={{ color: "#1E293B", height: "100%", display: "flex", flexDirection: "column" }}>
        {/* Authentic Prussian Blueprint Schematic Header */}
        <div
          style={{
            background: "#102E52",
            color: "#FFFFFF",
            padding: "10px 16px 14px",
            backgroundImage:
              "linear-gradient(rgba(147,197,253,0.12) 1px, transparent 1px), linear-gradient(90deg, rgba(147,197,253,0.12) 1px, transparent 1px)",
            backgroundSize: "18px 18px"
          }}
        >
          <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10, color: "#93C5FD", letterSpacing: 1 }}>
            SHEET A-01 · LIVING ROOM PAINT
          </div>
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", marginTop: 4 }}>
            <div style={{ fontFamily: '"Space Grotesk", sans-serif', fontSize: 28, fontWeight: 700, color: "#FB923C" }}>
              {gallons} Gal <span style={{ fontSize: 13, color: "#E2E8F0", fontWeight: 500 }}>({coats} coats)</span>
            </div>
            <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 13, fontWeight: 700 }}>~${estCost}</div>
          </div>
          <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 10.5, color: "#BFDBFE", marginTop: 3 }}>
            NET WALL: {netSqFt} sq.ft (incl. +10% waste margin)
          </div>
        </div>

        <div style={{ padding: "12px 16px", flex: 1, display: "flex", flexDirection: "column", gap: 9 }}>
          {screenId === "paint" && (
            <>
              <label style={{ fontSize: 12, fontWeight: 700 }}>
                Room Perimeter: <span style={{ fontFamily: '"JetBrains Mono", monospace', color: "#102E52" }}>{perimeter} ft</span>
                <input type="range" min={24} max={120} value={perimeter} onChange={(e) => setPerimeter(Number(e.target.value))} style={{ width: "100%" }} />
              </label>
              <label style={{ fontSize: 12, fontWeight: 700 }}>
                Wall Height: <span style={{ fontFamily: '"JetBrains Mono", monospace', color: "#102E52" }}>{height} ft</span>
                <input type="range" min={7} max={14} value={height} onChange={(e) => setHeight(Number(e.target.value))} style={{ width: "100%" }} />
              </label>
              <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
                <div style={{ background: "#FFFFFF", border: "1px solid #CBD5E1", borderRadius: 10, padding: 9 }}>
                  <div style={{ fontSize: 10.5, color: "#64748B", fontWeight: 700 }}>COATS</div>
                  <div style={{ display: "flex", gap: 6, marginTop: 5 }}>
                    {[1, 2, 3].map((n) => (
                      <button key={n} onClick={() => setCoats(n)} style={{ flex: 1, padding: "5px 0", borderRadius: 6, border: "1px solid #102E52", background: coats === n ? "#102E52" : "#fff", color: coats === n ? "#fff" : "#102E52", fontWeight: 700, cursor: "pointer" }}>{n}</button>
                    ))}
                  </div>
                </div>
                <div style={{ background: "#FFFFFF", border: "1px solid #CBD5E1", borderRadius: 10, padding: 9 }}>
                  <div style={{ fontSize: 10.5, color: "#64748B", fontWeight: 700 }}>DOORS / WINS</div>
                  <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginTop: 5 }}>
                    <button onClick={() => setOpenings((v) => Math.max(0, v - 1))} style={{ width: 26, height: 26, borderRadius: 6, border: "1px solid #CBD5E1", cursor: "pointer" }}>−</button>
                    <strong style={{ fontFamily: '"JetBrains Mono", monospace' }}>{openings}</strong>
                    <button onClick={() => setOpenings((v) => Math.min(10, v + 1))} style={{ width: 26, height: 26, borderRadius: 6, border: "1px solid #CBD5E1", cursor: "pointer" }}>+</button>
                  </div>
                </div>
              </div>
              <div style={{ marginTop: "auto", background: "#EA580C", color: "#fff", textAlign: "center", padding: 10, borderRadius: 10, fontWeight: 700, fontSize: 12.5 }}>
                + Add {gallons} Gal to Hardware List
              </div>
            </>
          )}

          {screenId === "hub" && (
            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
              {["Paint Gallons", "Floor Tile + Grout", "Concrete Bags", "Drywall Sheets", "Mulch / Soil", "Lumber Board-Ft"].map((m) => (
                <div key={m} style={{ background: "#FFFFFF", border: "1px solid #CBD5E1", borderRadius: 10, padding: "11px 10px", fontWeight: 700, fontSize: 12.5 }}>
                  {m}
                </div>
              ))}
            </div>
          )}

          {screenId === "list" && (
            <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
              <div style={{ background: "#FFFFFF", border: "1px solid #CBD5E1", borderRadius: 10, padding: 11, fontSize: 12.5 }}>
                <div>☑ Living Room Paint — <strong>{gallons} Gal Matte</strong></div>
                <div style={{ marginTop: 5 }}>☐ Bathroom Tile — <strong>9 Boxes (12×24")</strong></div>
                <div style={{ marginTop: 5 }}>☐ Patio Concrete — <strong>14 Bags (80 lb)</strong></div>
              </div>
              <div style={{ background: showAdZones ? "#FEF3C7" : "#102E52", color: showAdZones ? "#92400E" : "#fff", padding: 10, borderRadius: 10, textAlign: "center", fontWeight: 700, fontSize: 12, border: showAdZones ? "2px dashed #D97706" : "none" }}>
                ▶ Watch 1 Ad → Export Contractor PDF Takeoff
              </div>
            </div>
          )}
        </div>
      </div>
    </PhoneDeviceFrame>
  );
};

/* ============================================================================
   #091 — CREATOR TELEPROMPTER STUDIO (Cinema Director Monitor)
============================================================================ */
export const Proto091Teleprompter: React.FC<ProtoProps> = ({ screenId, showAdZones }) => {
  const [playing, setPlaying] = useState(false);
  const [mirror, setMirror] = useState(false);
  const [wpm, setWpm] = useState(140);
  const [offset, setOffset] = useState(0);

  useEffect(() => {
    if (!playing) return;
    const t = setInterval(() => {
      setOffset((o) => (o > 155 ? 0 : o + wpm / 60));
    }, 60);
    return () => clearInterval(t);
  }, [playing, wpm]);

  return (
    <PhoneDeviceFrame
      bg="#090A0D"
      statusLight
      showAdZones={showAdZones}
      bannerVisible={screenId === "scripts"}
      bannerNote="Banner ONLY on Scripts Library — zero ads while filming!"
    >
      <div style={{ padding: "8px 16px 14px", color: "#F8FAFC", height: "100%", display: "flex", flexDirection: "column" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 10, fontFamily: '"JetBrains Mono", monospace', fontSize: 10.5 }}>
          <span style={{ color: playing ? "#EF4444" : "#94A3B8", fontWeight: 700 }}>
            {playing ? "● LIVE SCROLL" : "○ STANDBY"}
          </span>
          <span style={{ color: "#F59E0B", fontWeight: 700 }}>{wpm} WPM · {mirror ? "MIRROR" : "DIRECT"}</span>
        </div>

        {screenId === "prompter" && (
          <>
            {/* Director Viewfinder Stage with Tungsten Eye-Line Marker */}
            <div
              style={{
                position: "relative",
                flex: 1,
                border: "1px solid #262936",
                borderRadius: 12,
                background: "#050608",
                overflow: "hidden",
                padding: "14px 16px"
              }}
            >
              {/* Tungsten Eye-Line Focus Band */}
              <div
                style={{
                  position: "absolute",
                  left: 0,
                  right: 0,
                  top: 46,
                  height: 36,
                  borderTop: "1px solid rgba(245,158,11,0.45)",
                  borderBottom: "1px solid rgba(245,158,11,0.45)",
                  background: "rgba(245,158,11,0.08)",
                  pointerEvents: "none",
                  display: "flex",
                  justifyContent: "space-between",
                  alignItems: "center",
                  padding: "0 4px",
                  color: "#F59E0B",
                  fontSize: 11,
                  fontWeight: 800
                }}
              >
                <span>▶</span>
                <span>◀</span>
              </div>

              <div
                style={{
                  transform: `translateY(-${offset}px) ${mirror ? "scaleX(-1)" : ""}`,
                  transition: "transform 0.06s linear",
                  fontFamily: '"Plus Jakarta Sans", sans-serif',
                  fontSize: 17.5,
                  fontWeight: 600,
                  lineHeight: 1.55,
                  paddingTop: 36
                }}
              >
                Stop paying monthly fees for tools that should work offline on your phone.
                <br /><br />
                Today I want to show you how Emperor Smart Solutions builds 100 fast, private apps with zero cloud lock-in and crystal-clear design.
                <br /><br />
                Hit subscribe below and grab the free link in the description!
              </div>
            </div>

            {/* Studio Transport Rail */}
            <div style={{ marginTop: 10, background: "#16181F", borderRadius: 12, padding: 10, display: "flex", flexDirection: "column", gap: 8 }}>
              <div style={{ display: "flex", alignItems: "center", gap: 8, fontSize: 11 }}>
                <span style={{ color: "#94A3B8" }}>SPEED</span>
                <input type="range" min={90} max={200} value={wpm} onChange={(e) => setWpm(Number(e.target.value))} style={{ flex: 1 }} />
              </div>
              <div style={{ display: "flex", gap: 8 }}>
                <button
                  onClick={() => setPlaying((p) => !p)}
                  style={{
                    flex: 2,
                    padding: "9px",
                    borderRadius: 9,
                    border: "none",
                    background: playing ? "#EF4444" : "#F59E0B",
                    color: playing ? "#fff" : "#090A0D",
                    fontWeight: 800,
                    fontSize: 12.5,
                    cursor: "pointer"
                  }}
                >
                  {playing ? "PAUSE" : "▶ PLAY SCRIPT"}
                </button>
                <button
                  onClick={() => setMirror((m) => !m)}
                  style={{
                    flex: 1,
                    padding: "9px",
                    borderRadius: 9,
                    border: "1px solid #334155",
                    background: mirror ? "#334155" : "transparent",
                    color: "#F8FAFC",
                    fontWeight: 700,
                    fontSize: 11.5,
                    cursor: "pointer"
                  }}
                >
                  ⇄ MIRROR
                </button>
              </div>
            </div>
          </>
        )}

        {screenId === "scripts" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 9 }}>
            {[
              ["YouTube Intro — Ep. 14", "1m 42s @ 140 WPM · 238 words"],
              ["Investor 2-Min Pitch", "2m 05s @ 135 WPM · 282 words"],
              ["Instagram Reel Hook", "0m 38s @ 155 WPM · 98 words"]
            ].map(([t, s]) => (
              <div key={t} style={{ background: "#16181F", border: "1px solid #262936", borderRadius: 10, padding: 11 }}>
                <div style={{ fontWeight: 700, fontSize: 13.5 }}>{t}</div>
                <div style={{ fontFamily: '"JetBrains Mono", monospace', fontSize: 11, color: "#F59E0B", marginTop: 3 }}>{s}</div>
              </div>
            ))}
          </div>
        )}

        {screenId === "rig" && (
          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ background: "#16181F", border: "1px solid #262936", borderRadius: 10, padding: 12, fontSize: 12.5 }}>
              <strong>Beam-Splitter Glass Rig</strong>
              <div style={{ color: "#94A3B8", marginTop: 4 }}>Horizontal Mirror + 3-2-1 Countdown + Bluetooth Shutter Pause</div>
            </div>
            <div style={{ background: showAdZones ? "#FEF3C7" : "#F59E0B", color: showAdZones ? "#92400E" : "#090A0D", padding: 11, borderRadius: 10, textAlign: "center", fontWeight: 800, fontSize: 12, border: showAdZones ? "2px dashed #D97706" : "none" }}>
              ▶ Watch 1 Ad → Unlock Front-Camera Overlay (24h)
            </div>
          </div>
        )}
      </div>
    </PhoneDeviceFrame>
  );
};
