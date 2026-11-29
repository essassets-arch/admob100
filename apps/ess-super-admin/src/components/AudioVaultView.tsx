import React, { useEffect, useState } from "react";
import { apiFetch, getStoredToken } from "../api";
import type { AudioVaultItem, GameRecord } from "../types";

interface Props {
  activeGameId: string | null;
  games: GameRecord[];
  onNotify: (msg: string) => void;
  onMutated: () => void;
}

/**
 * Generates a valid 16-bit PCM RIFF/WAVE base64 sample in-browser for operators testing
 * magic-byte upload quarantine without needing a local file handy.
 */
function generateCleanStudioWavBase64(): string {
  const sampleRate = 16000;
  const numSamples = 6400; // 0.40s
  const bytes = new Uint8Array(44 + numSamples * 2);
  const view = new DataView(bytes.buffer);
  const writeStr = (off: number, s: string) => {
    for (let i = 0; i < s.length; i++) bytes[off + i] = s.charCodeAt(i);
  };
  writeStr(0, "RIFF");
  view.setUint32(4, 36 + numSamples * 2, true);
  writeStr(8, "WAVE");
  writeStr(12, "fmt ");
  view.setUint32(16, 16, true);
  view.setUint16(20, 1, true);
  view.setUint16(22, 1, true);
  view.setUint32(24, sampleRate, true);
  view.setUint32(28, sampleRate * 2, true);
  view.setUint16(32, 2, true);
  view.setUint16(34, 16, true);
  writeStr(36, "data");
  view.setUint32(40, numSamples * 2, true);
  for (let i = 0; i < numSamples; i++) {
    const t = i / sampleRate;
    const p = i / numSamples;
    const env = Math.min(1, p * 12) * Math.exp(-p * 3.5);
    const freq = p < 0.5 ? 587.33 : 880.0;
    const val = Math.round(Math.sin(2 * Math.PI * freq * t) * env * 20000);
    view.setInt16(44 + i * 2, val, true);
  }
  let bin = "";
  for (let i = 0; i < bytes.length; i++) bin += String.fromCharCode(bytes[i]);
  return btoa(bin);
}

export const AudioVaultView: React.FC<Props> = ({ activeGameId, games, onNotify, onMutated }) => {
  const [items, setItems] = useState<AudioVaultItem[]>([]);
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [reviewing, setReviewing] = useState<AudioVaultItem | null>(null);
  const [playingClipId, setPlayingClipId] = useState<string | null>(null);
  const [previewBlobUrl, setPreviewBlobUrl] = useState<string | null>(null);
  const [previewError, setPreviewError] = useState<string | null>(null);

  const [chkOriginal, setChkOriginal] = useState(false);
  const [chkNoHate, setChkNoHate] = useState(false);
  const [chkLoudness, setChkLoudness] = useState(false);
  const [reason, setReason] = useState("Verified original studio voice line (-14 LUFS)");

  // Upload drawer state
  const [uploadOpen, setUploadOpen] = useState(false);
  const [upClipId, setUpClipId] = useState("clip_studio_guj_06");
  const [upGameId, setUpGameId] = useState<string>(activeGameId ?? "carrom_clash_021");
  const [upTitle, setUpTitle] = useState("Balle Balle Shot!");
  const [upCaption, setUpCaption] = useState("What a clean cut shot!");
  const [upLang, setUpLang] = useState("hi-IN");
  const [upTrigger, setUpTrigger] = useState("MANUAL_SOUNDBOARD");
  const [upDuration, setUpDuration] = useState(1400);
  const [upLufs, setUpLufs] = useState(-14.0);
  const [upBase64, setUpBase64] = useState<string>("");
  const [upFileName, setUpFileName] = useState<string>("");
  const [uploading, setUploading] = useState(false);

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

  useEffect(() => {
    return () => {
      if (previewBlobUrl) URL.revokeObjectURL(previewBlobUrl);
    };
  }, [previewBlobUrl]);

  async function loadRealAudioPreview(clip: AudioVaultItem) {
    setPreviewError(null);
    setPlayingClipId(clip.clipId);
    try {
      const token = getStoredToken();
      const url = clip.audioUrl.startsWith("/v1/") ? clip.audioUrl : `/v1/public/audio/${clip.clipId}`;
      const res = await fetch(url, {
        headers: token ? { Authorization: `Bearer ${token}` } : {},
      });
      if (!res.ok) {
        const err = await res.text();
        throw new Error(`Audio stream blocked (${res.status}): ${err}`);
      }
      const blob = await res.blob();
      const nextUrl = URL.createObjectURL(blob);
      setPreviewBlobUrl((prev) => {
        if (prev) URL.revokeObjectURL(prev);
        return nextUrl;
      });
    } catch (e) {
      setPreviewError(e instanceof Error ? e.message : "Could not load audio stream");
    }
  }

  function handleFilePick(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;
    if (file.size > 256 * 1024) {
      onNotify("File exceeds strict 256 KB audio vault security limit.");
      return;
    }
    setUpFileName(file.name);
    const reader = new FileReader();
    reader.onload = () => {
      const res = String(reader.result || "");
      const idx = res.indexOf("base64,");
      setUpBase64(idx >= 0 ? res.slice(idx + 7) : res);
    };
    reader.readAsDataURL(file);
  }

  async function submitUpload(e: React.FormEvent) {
    e.preventDefault();
    const payloadB64 = upBase64 || generateCleanStudioWavBase64();
    setUploading(true);
    try {
      await apiFetch("/v1/admin/audio-vault/upload", {
        method: "POST",
        body: JSON.stringify({
          clipId: upClipId.trim().toLowerCase(),
          gameId: upGameId === "GLOBAL" ? null : upGameId,
          title: upTitle.trim(),
          captionText: upCaption.trim(),
          language: upLang,
          triggerType: upTrigger,
          durationMs: Number(upDuration),
          loudnessLufs: Number(upLufs),
          unlockMethod: "FREE_DEFAULT",
          priceCoins: 0,
          audioBase64: payloadB64,
        }),
      });
      onNotify(`Uploaded "${upTitle}" into PENDING_APPROVAL quarantine (magic-bytes verified!).`);
      setUploadOpen(false);
      setUpBase64("");
      setUpFileName("");
      await load();
      onMutated();
    } catch (err) {
      onNotify(err instanceof Error ? err.message : "Audio upload rejected");
    } finally {
      setUploading(false);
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
            Zero DMCA risk: every Gujarati/Hindi/Hinglish/Regional clip verifies magic bytes, enters quarantine, streams real WAV/OGG/MP3 preview, and supports 1-Click Global Mute.
          </div>
        </div>
        <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
          <button
            type="button"
            className="btn btn-primary btn-sm"
            onClick={() => {
              setUpClipId(`clip_studio_${Date.now().toString().slice(-5)}`);
              setUpGameId(activeGameId ?? "carrom_clash_021");
              setUploadOpen(true);
            }}
          >
            + Upload Audio Clip
          </button>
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

      {playingClipId && (
        <div className="card" style={{ marginBottom: 16, display: "flex", alignItems: "center", justifyContent: "space-between", gap: 14, flexWrap: "wrap" }}>
          <div>
            <div style={{ fontSize: 12, fontWeight: 800, color: "var(--cobalt)" }}>REAL AUDIO STREAM AUDITION</div>
            <div className="font-mono" style={{ fontSize: 12 }}>{playingClipId}</div>
            {previewError && <div style={{ color: "var(--crimson)", fontSize: 12 }}>{previewError}</div>}
          </div>
          {previewBlobUrl && (
            <audio key={previewBlobUrl} controls autoPlay src={previewBlobUrl} style={{ height: 36, minWidth: 280 }} />
          )}
          <button type="button" className="btn btn-outline btn-sm" onClick={() => setPlayingClipId(null)}>
            Dismiss Player
          </button>
        </div>
      )}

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
              {items.length === 0 ? (
                <tr>
                  <td colSpan={6} style={{ textAlign: "center", padding: 28, color: "var(--ink-muted)" }}>
                    No audio clips in this filter. Click "+ Upload Audio Clip" to submit a regional soundboard line.
                  </td>
                </tr>
              ) : (
                items.map((c) => (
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
                      <button type="button" className="btn btn-outline btn-sm" onClick={() => void loadRealAudioPreview(c)}>
                        Play Audio
                      </button>
                      {c.status === "PENDING_APPROVAL" && (
                        <button
                          type="button"
                          className="btn btn-primary btn-sm"
                          onClick={() => {
                            setReviewing(c);
                            setChkOriginal(false);
                            setChkNoHate(false);
                            setChkLoudness(false);
                            void loadRealAudioPreview(c);
                          }}
                        >
                          Review
                        </button>
                      )}
                      {c.status === "APPROVED" && (
                        <button type="button" className="btn btn-danger btn-sm" onClick={() => void triggerKillSwitch(c)}>
                          Global Mute
                        </button>
                      )}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {uploadOpen && (
        <div className="drawer-backdrop" onClick={() => setUploadOpen(false)}>
          <form className="drawer" onSubmit={submitUpload} onClick={(e) => e.stopPropagation()}>
            <div className="card-head">
              <div>
                <div className="card-title">Upload Audio / Meme Clip (Quarantine)</div>
                <div className="card-sub">Magic-byte verified (.wav / .mp3 / .ogg / .webm &lt;= 256 KB)</div>
              </div>
              <button type="button" className="btn btn-outline btn-sm" onClick={() => setUploadOpen(false)}>Close</button>
            </div>

            <label className="field-label">Clip ID (slug)</label>
            <input className="input font-mono" value={upClipId} onChange={(e) => setUpClipId(e.target.value)} required />

            <label className="field-label" style={{ marginTop: 10 }}>Game Scope</label>
            <select className="input" value={upGameId} onChange={(e) => setUpGameId(e.target.value)}>
              <option value="GLOBAL">GLOBAL (All 100 ESS Games)</option>
              {games.filter((g) => g.isFlagshipUnity).map((g) => (
                <option key={g.gameId} value={g.gameId}>#{g.registrySlot} {g.displayName}</option>
              ))}
            </select>

            <label className="field-label" style={{ marginTop: 10 }}>Title &amp; In-Match Caption</label>
            <input className="input" value={upTitle} onChange={(e) => setUpTitle(e.target.value)} placeholder="Clip title" required />
            <input className="input" style={{ marginTop: 6 }} value={upCaption} onChange={(e) => setUpCaption(e.target.value)} placeholder="Caption shown in toast" required />

            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8, marginTop: 10 }}>
              <div>
                <label className="field-label">Language</label>
                <select className="input" value={upLang} onChange={(e) => setUpLang(e.target.value)}>
                  {["gu-IN", "hi-IN", "en-IN", "mr-IN", "pa-IN", "ta-IN", "te-IN", "bn-IN", "ja-JP"].map((l) => (
                    <option key={l} value={l}>{l}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="field-label">Trigger Event</label>
                <select className="input" value={upTrigger} onChange={(e) => setUpTrigger(e.target.value)}>
                  {["MANUAL_SOUNDBOARD", "ON_QUEEN_POCKET", "ON_QUEEN_COVER", "ON_FOUL", "ON_CROSS_CLEAR", "ON_WIN"].map((t) => (
                    <option key={t} value={t}>{t}</option>
                  ))}
                </select>
              </div>
            </div>

            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8, marginTop: 10 }}>
              <div>
                <label className="field-label">Duration (ms)</label>
                <input className="input font-mono" type="number" min={200} max={5000} value={upDuration} onChange={(e) => setUpDuration(Number(e.target.value))} />
              </div>
              <div>
                <label className="field-label">Loudness (LUFS)</label>
                <input className="input font-mono" type="number" step="0.1" min={-24} max={-6} value={upLufs} onChange={(e) => setUpLufs(Number(e.target.value))} />
              </div>
            </div>

            <label className="field-label" style={{ marginTop: 12 }}>Audio File (.wav / .mp3 / .ogg / .webm, max 256 KB)</label>
            <input type="file" accept=".wav,.mp3,.ogg,.webm,audio/*" onChange={handleFilePick} style={{ fontSize: 12 }} />
            <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginTop: 8 }}>
              <span className="card-sub">{upFileName ? `Selected: ${upFileName}` : "Or synthesize a valid -14 LUFS studio test WAV"}</span>
              <button
                type="button"
                className="btn btn-outline btn-sm"
                onClick={() => {
                  setUpBase64(generateCleanStudioWavBase64());
                  setUpFileName("studio_test_chime.wav (RIFF/WAVE)");
                }}
              >
                Use Studio WAV
              </button>
            </div>

            <div style={{ display: "flex", gap: 10, marginTop: 18 }}>
              <button type="submit" className="btn btn-primary" disabled={uploading}>
                {uploading ? "Verifying Magic Bytes..." : "Upload to Quarantine"}
              </button>
              <button type="button" className="btn btn-outline" onClick={() => setUploadOpen(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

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
              <div style={{ fontWeight: 700, marginBottom: 8 }}>Caption: "{reviewing.captionText}"</div>
              {previewBlobUrl ? (
                <audio key={previewBlobUrl} controls src={previewBlobUrl} style={{ width: "100%", height: 36 }} />
              ) : (
                <button type="button" className="btn btn-outline btn-sm" onClick={() => void loadRealAudioPreview(reviewing)}>
                  Load Real Audio Stream
                </button>
              )}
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
                onClick={() => void submitReview("APPROVE")}
              >
                Approve &amp; Publish to CDN
              </button>
              <button type="button" className="btn btn-danger" onClick={() => void submitReview("REJECT")}>
                Reject Clip
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
