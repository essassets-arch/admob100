import React, { useMemo, useState } from "react";
import type { GameRecord } from "../types";

interface Props {
  games: GameRecord[];
  activeGameId: string | null;
  onSelect: (gameId: string | null) => void;
  onClose: () => void;
}

export const GameSwitcherModal: React.FC<Props> = ({ games, activeGameId, onSelect, onClose }) => {
  const [query, setQuery] = useState("");

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return games
      .filter(
        (g) =>
          !q ||
          g.displayName.toLowerCase().includes(q) ||
          g.gameId.toLowerCase().includes(q) ||
          g.registrySlot.includes(q) ||
          g.genre.toLowerCase().includes(q),
      )
      .slice(0, 30);
  }, [games, query]);

  return (
    <div className="backdrop" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()} aria-label="Searchable 100-Game Switcher">
        <div className="card-head" style={{ marginBottom: 10 }}>
          <div>
            <div className="card-title">Switch Game Context (All {games.length} Apps)</div>
            <div className="card-sub">Search by name, gameId, slot (#001..#100), or genre</div>
          </div>
          <button type="button" className="btn btn-outline btn-sm" onClick={onClose}>Esc</button>
        </div>

        <input
          className="input"
          autoFocus
          placeholder="Search Carrom, InkClash, Block Grid, 021, Puzzle..."
          value={query}
          onChange={(e) => setQuery(e.target.value)}
        />

        <div style={{ marginTop: 12, display: "flex", flexDirection: "column", gap: 6 }}>
          <button
            type="button"
            className={`btn ${activeGameId === null ? "btn-primary" : "btn-outline"}`}
            style={{ justifyContent: "space-between", width: "100%" }}
            onClick={() => {
              onSelect(null);
              onClose();
            }}
          >
            <span>ALL {games.length} GAMES — GLOBAL PORTFOLIO OVERVIEW</span>
            <span className="pill pill-blue">GLOBAL</span>
          </button>

          {filtered.map((g) => (
            <button
              key={g.gameId}
              type="button"
              className={`btn ${activeGameId === g.gameId ? "btn-primary" : "btn-outline"}`}
              style={{ justifyContent: "space-between", width: "100%", textAlign: "left" }}
              onClick={() => {
                onSelect(g.gameId);
                onClose();
              }}
            >
              <span>
                <span className="theme-swatch" style={{ background: g.worldTheme.bgPrimary }} />
                <span className="font-mono" style={{ marginRight: 8, opacity: 0.7 }}>#{g.registrySlot}</span>
                <strong>{g.displayName}</strong>
                <span style={{ marginLeft: 8, fontSize: 11, opacity: 0.75 }}>{g.worldTheme.name}</span>
              </span>
              <span className={`pill ${g.isFlagshipUnity ? "pill-green" : "pill-slate"}`}>
                {g.isFlagshipUnity ? `${g.livePodTelemetry.ccu} CCU` : g.engine.toUpperCase()}
              </span>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
};
