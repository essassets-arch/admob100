import React, { useEffect, useState } from "react";
import { apiFetch } from "../api";
import type { AudioVaultItem } from "../types";

interface Props {
  activeGameId: string | null;
  onNotify: (msg: string) => void;
  onMutated: () => void;
}

export const AudioVaultView: React.FC<Props> = ({ activeGameId, onNotify, onMutated }) => {
  const [items, setItems] = useState<AudioVaultItem[]>([]);
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [reviewing, setReviewing] = useState<AudioVaultItem | null>(null);
  const [chkOriginal, setChkOriginal] = useState(false);
  const [chkNoHate, setChkNoHate] = useState(false);
  const [chkLoudness, setChkLoudness] = useState(false);
  const [reason, setReason] = useState("Verified original studio voice line (-14 LUFS)");

  async function load() {
    const qs = new URLSearchParams();
    if (statusFilter !== "ALL") qs.set("status", statusFilter);
    if (activeGameId) qs.set("gameId", activeGameId);
    const res = await apiFetch<{ items: AudioVaultItem[] }>(`/v1/admin/audio-vault?${qs.toString()}`);
    setItems(res.items);
  }

  useEffect(() => {
    void load();
  }, [statusFilter, activeGameId]);

  function previewTone() {
    try {
      const ctx = new AudioContext();
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = "triangle";
      osc.frequency.setValueAtTime(520, ctx.currentTime);
      osc.frequency.exponentialRampToValueAtTime(780, ctx.currentTime + 0.18);
      gain.gain.setValueAtTime(0.18, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.28);
      osc.connect(gain).connect(ctx.destination);
      osc.start();
      osc.stop(ctx.currentTime + 0.3);
    } catch {
      // ignore audio context block
    }
  }

  async function submitReview(decision: "APPROVE" | "REJECT") {
    if (!reviewing) return;
    try {
      await apiFetch(`/v1/admin/audio-vault/${reviewing.clipId}/review`, {
        method: "POST",
        body: JSON.stringify({
          decision,
          checklistOriginalLicensed: chkOriginal,
          checklistZeroHateSlurs: chkNoHate,
          checklistClearVolume: chkLoudness,
          reason,
        }),
      });
      onNotify(`${reviewing.title} marked ${decision === "APPROVE" ? "APPROVED (Live on CDN)" : "REJECTED"}`);
      setReviewing(null);
      await load();
      onMutated();
    } catch (e) {
      onNotify(e instanceof Error ? e.message : "Review failed");
    }
  }

  async function triggerKillSwitch(clip: AudioVaultItem) {
    try {
      await apiFetch(`/v1/admin/audio-vault/${clip.clipId}/kill-switch`, {
        method: "POST",
        body: JSON.stringify({ reason: "1-Click Global Emergency Mute triggered from Super Admin" }),
      });
      onNotify(`EMERGENCY MUTE active for ${clip.title} across all games!`);
      await load();
      onMutated();
    } catch (e) {
      onNotify(e instanceof Error ? e.message : "Kill-switch failed");
    }
  }

  return (
    <div>
      <div className="card-head">
        <div>
          <h2 style={{ fontSize: 22, fontWeight: 900 }}>Global Audio &amp; Regional Meme Approval Vault</h2>
          <div className="card-sub">
            Zero DMCA risk: every Gujarati/Hindi/Hinglish/Regional clip stays quarantined until compliance approval, with 1-Click Global Mute.
          </div>
        </div>
        <div style={{ display: "flex", gap: 8 }}>
          {["ALL", "PENDING_APPROVAL", "APPROVED", "MUTED", "REJECTED"].map((st) => (
            <button
              key={st}
              type="button"
              className={`btn btn-sm ${statusFilter === st ? "btn-primary" : "btn-outline"}`}
              onClick={() => setStatusFilter(st)}
            >
              {st.replace("_", " ")}
            </button>
          ))}
        </div>
      </div>

      <div className="card">
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Clip &amp; Caption</th>
                <th>Scope</th>
                <th>Lang &amp; Trigger</th>
                <th>LUFS / Duration</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {items.map((c) => (
                <tr key={c.clipId}>
                  <td>
                    <strong>{c.title}</strong>
                    <div className="card-sub">{c.captionText}</div>
                  </td>
                  <td className="font-mono">{c.gameId ?? "GLOBAL (100)"}</td>
                  <td>
                    <span className="pill pill-blue">{c.language}</span>{" "}
                    <span className="font-mono" style={{ fontSize: 11 }}>{c.triggerType}</span>
                  </td>
                  <td className="font-mono">{c.loudnessLufs} LUFS · {(c.durationMs / 1000).toFixed(2)}s</td>
                  <td>
                    <span
                      className={`pill ${
                        c.status === "APPROVED"
                          ? "pill-green"
                          : c.status === "PENDING_APPROVAL"
                            ? "pill-amber"
                            : "pill-red"
                      }`}
                    >
                      {c.status}
                    </span>
                  </td>
                  <td style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                    <button type="button" className="btn btn-outline btn-sm" onClick={previewTone}>Play</button>
                    {c.status === "PENDING_APPROVAL" && (
                      <button
                        type="button"
                        className="btn btn-primary btn-sm"
                        onClick={() => {
                          setReviewing(c);
                          setChkOriginal(false);
                          setChkNoHate(false);
                          setChkLoudness(false);
                        }}
                      >
                        Review
                      </button>
                    )}
                    {c.status === "APPROVED" && (
                      <button type="button" className="btn btn-danger btn-sm" onClick={() => triggerKillSwitch(c)}>
                        Global Mute
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {reviewing && (
        <div className="drawer-backdrop" onClick={() => setReviewing(null)}>
          <div className="drawer" onClick={(e) => e.stopPropagation()}>
            <div className="card-head">
              <div>
                <div className="card-title">Compliance Review: {reviewing.title}</div>
                <div className="card-sub font-mono">{reviewing.clipId} · {reviewing.language}</div>
              </div>
              <button type="button" className="btn btn-outline btn-sm" onClick={() => setReviewing(null)}>Close</button>
            </div>
            <div style={{ padding: 14, borderRadius: 12, background: "var(--surface-subtle)", marginBottom: 14 }}>
              <div style={{ fontWeight: 700, marginBottom: 6 }}>Caption: "{reviewing.captionText}"</div>
              <button type="button" className="btn btn-outline btn-sm" onClick={previewTone}>Preview Audio Waveform</button>
            </div>
            <div style={{ fontWeight: 800, fontSize: 12, marginBottom: 8 }}>MANDATORY STORE-SAFETY CHECKLIST</div>
            <label style={{ display: "flex", gap: 8, marginBottom: 8, fontSize: 13 }}>
              <input type="checkbox" checked={chkOriginal} onChange={(e) => setChkOriginal(e.target.checked)} />
              Original studio / licensed recording (zero copyrighted movie rips)
            </label>
            <label style={{ display: "flex", gap: 8, marginBottom: 8, fontSize: 13 }}>
              <input type="checkbox" checked={chkNoHate} onChange={(e) => setChkNoHate(e.target.checked)} />
              Zero hate speech, slurs, or harassment across EN/HI/GU/Regional
            </label>
            <label style={{ display: "flex", gap: 8, marginBottom: 14, fontSize: 13 }}>
              <input type="checkbox" checked={chkLoudness} onChange={(e) => setChkLoudness(e.target.checked)} />
              Clean -14 LUFS loudness normalization (&lt;= 5s, &lt;= 256 KB)
            </label>
            <label className="field-label">Audit Reason</label>
            <input className="input" value={reason} onChange={(e) => setReason(e.target.value)} />
            <div style={{ display: "flex", gap: 10, marginTop: 18 }}>
              <button
                type="button"
                className="btn btn-emerald"
                disabled={!chkOriginal || !chkNoHate || !chkLoudness}
                onClick={() => submitReview("APPROVE")}
              >
                Approve &amp; Publish to CDN
              </button>
              <button type="button" className="btn btn-danger" onClick={() => submitReview("REJECT")}>
                Reject Clip
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
