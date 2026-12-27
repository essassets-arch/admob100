import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatDateTime } from "../api";
import { IconPlus } from "../components/Icons";
import { EmptyState, ErrorCard, Modal, SkeletonRows, SlideDrawer, StatusBadge } from "../components/UiPrimitives";
import type { AdminRole, ModerationPayload } from "../types";

export const ModerationPage: React.FC<{
  role: AdminRole;
  initialTab?: string;
  refreshSignal: number;
  onToast: (kind: "success" | "error", msg: string) => void;
  onOpenPlayer: (userId: string) => void;
}> = ({ role, initialTab, refreshSignal, onToast, onOpenPlayer }) => {
  const [tab, setTab] = useState<"bans" | "chat" | "voice">(
    initialTab === "chat" ? "chat" : initialTab === "voice" ? "voice" : "bans"
  );
  const [data, setData] = useState<ModerationPayload | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  // Ban Modal
  const [banOpen, setBanOpen] = useState(false);
  const [banType, setBanType] = useState<"USER" | "DEVICE" | "IP_HASH">("USER");
  const [banTarget, setBanTarget] = useState("");
  const [banHours, setBanHours] = useState(0);
  const [banReason, setBanReason] = useState("");
  const [banSaving, setBanSaving] = useState(false);

  // Revoke Ban Modal
  const [revokeId, setRevokeId] = useState<string | null>(null);
  const [revokeReason, setRevokeReason] = useState("");

  // Blocked words
  const [newWord, setNewWord] = useState("");

  // Chat report review drawer
  const [activeReportId, setActiveReportId] = useState<string | null>(null);
  const [reportNote, setReportNote] = useState("");

  // Voice clip upload drawer
  const [uploadOpen, setUploadOpen] = useState(false);
  const [clipId, setClipId] = useState("");
  const [clipTitle, setClipTitle] = useState("");
  const [clipCaption, setClipCaption] = useState("");
  const [clipLang, setClipLang] = useState("hi-IN");
  const [clipTrigger, setClipTrigger] = useState("MANUAL_SOUNDBOARD");
  const [clipAudioUrl, setClipAudioUrl] = useState("");
  const [clipSaving, setClipSaving] = useState(false);

  const canMod = role === "OWNER" || role === "MODERATOR";

  useEffect(() => {
    if (initialTab === "chat" || initialTab === "voice" || initialTab === "bans") setTab(initialTab);
  }, [initialTab]);

  const load = useCallback(async () => {
    setError("");
    try {
      const res = await adminRequest<ModerationPayload>("/v1/admin/moderation");
      setData(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load moderation tools.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load, refreshSignal]);

  async function issueBan() {
    if (banTarget.trim().length < 2 || banReason.trim().length < 4) return;
    setBanSaving(true);
    try {
      await adminRequest("/v1/admin/moderation/bans", {
        method: "POST",
        body: { targetType: banType, targetValue: banTarget.trim(), durationHours: Number(banHours), reason: banReason.trim() },
      });
      onToast("success", "Ban issued and enforced immediately.");
      setBanOpen(false);
      setBanTarget("");
      setBanReason("");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not issue ban.");
    } finally {
      setBanSaving(false);
    }
  }

  async function revokeBan() {
    if (!revokeId || revokeReason.trim().length < 3) return;
    try {
      await adminRequest(`/v1/admin/moderation/bans/${encodeURIComponent(revokeId)}/revoke`, {
        method: "POST",
        body: { reason: revokeReason.trim() },
      });
      onToast("success", "Ban revoked.");
      setRevokeId(null);
      setRevokeReason("");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not revoke ban.");
    }
  }

  async function resolveReport(action: "MUTE_1H" | "MUTE_24H" | "SHADOW_MUTE" | "BAN" | "DISMISS") {
    if (!activeReportId) return;
    const reason = reportNote.trim() || `Resolved with ${action}`;
    try {
      await adminRequest(`/v1/admin/moderation/chat-reports/${encodeURIComponent(activeReportId)}/action`, {
        method: "POST",
        body: { action, reason },
      });
      onToast("success", "Chat report resolved.");
      setActiveReportId(null);
      setReportNote("");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not resolve report.");
    }
  }

  async function saveWords(words: string[]) {
    try {
      await adminRequest("/v1/admin/moderation/blocked-words", { method: "PUT", body: { words } });
      onToast("success", "Blocked words filter updated.");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update blocked words.");
    }
  }

  async function handleFileRead(file: File) {
    if (file.size > 256 * 1024) {
      onToast("error", "Audio clip must be 256 KB or smaller.");
      return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === "string") setClipAudioUrl(reader.result);
    };
    reader.readAsDataURL(file);
  }

  async function submitVoiceClip() {
    if (!clipId.trim() || !clipTitle.trim() || !clipCaption.trim()) return;
    setClipSaving(true);
    try {
      await adminRequest("/v1/admin/moderation/voice-clips", {
        method: "POST",
        body: {
          clipId: clipId.trim().toLowerCase(),
          title: clipTitle.trim(),
          captionText: clipCaption.trim(),
          language: clipLang,
          triggerType: clipTrigger,
          durationMs: 1500,
          ...(clipAudioUrl ? { audioDataUrl: clipAudioUrl } : {}),
        },
      });
      onToast("success", `Voice clip "${clipTitle}" uploaded for review.`);
      setUploadOpen(false);
      setClipId("");
      setClipTitle("");
      setClipCaption("");
      setClipAudioUrl("");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not upload voice clip.");
    } finally {
      setClipSaving(false);
    }
  }

  async function setClipStatus(id: string, status: "APPROVED" | "MUTED" | "REJECTED") {
    try {
      await adminRequest(`/v1/admin/moderation/voice-clips/${encodeURIComponent(id)}/status`, {
        method: "POST",
        body: { status, reason: `Status set to ${status} by moderator` },
      });
      onToast("success", status === "MUTED" ? `Muted "${id}" globally.` : `Voice clip marked ${status}.`);
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update voice clip.");
    }
  }

  async function toggleGlobalMute(muted: boolean) {
    try {
      await adminRequest("/v1/admin/moderation/voice-global-mute", {
        method: "POST",
        body: { muted, reason: muted ? "Emergency voice mute activated" : "Global voice audio restored" },
      });
      onToast("success", muted ? "All table voice clips muted globally." : "Table voice clips unmuted.");
      await load();
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not toggle global voice mute.");
    }
  }

  if (error) return <ErrorCard message={error} onRetry={load} />;
  if (loading || !data) return <div className="cc-card"><SkeletonRows rows={6} cols={5} /></div>;

  const activeReport = data.chatReports.find((r) => r.id === activeReportId) ?? null;

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>Moderation, Bans & Audio</h2>
          <p className="cc-page-sub">Manage player/device bans, resolve reported chat transcripts, edit blocked words, and moderate voice lines.</p>
        </div>
        {tab === "bans" && canMod ? (
          <button type="button" className="cc-btn cc-btn-primary" onClick={() => setBanOpen(true)}>
            <IconPlus size={15} /> Issue Ban
          </button>
        ) : null}
        {tab === "voice" && canMod ? (
          <button type="button" className="cc-btn cc-btn-primary" onClick={() => setUploadOpen(true)}>
            <IconPlus size={15} /> Upload Voice Clip
          </button>
        ) : null}
      </div>

      <div className="cc-tabs">
        <button type="button" className={`cc-tab ${tab === "bans" ? "active" : ""}`} onClick={() => setTab("bans")}>
          Bans ({data.bans.filter((b) => b.status === "ACTIVE").length} Active)
        </button>
        <button type="button" className={`cc-tab ${tab === "chat" ? "active" : ""}`} onClick={() => setTab("chat")}>
          Chat Reports & Filter ({data.chatReports.filter((r) => r.status === "OPEN").length} Open)
        </button>
        <button type="button" className={`cc-tab ${tab === "voice" ? "active" : ""}`} onClick={() => setTab("voice")}>
          Voice Clips & Reactions ({data.voiceClips.length})
        </button>
      </div>

      {tab === "bans" ? (
        <div className="cc-card">
          {data.bans.length === 0 ? (
            <EmptyState
              title="No active bans"
              description="Any player, device, or network ban issued by moderators appears here with full history."
              actionLabel={canMod ? "Issue Ban" : undefined}
              onAction={canMod ? () => setBanOpen(true) : undefined}
            />
          ) : (
            <div className="cc-table-wrap">
              <table className="cc-table">
                <thead>
                  <tr>
                    <th>Target</th>
                    <th>Type</th>
                    <th>Reason</th>
                    <th>Duration</th>
                    <th>Status</th>
                    <th className="right">Action</th>
                  </tr>
                </thead>
                <tbody>
                  {data.bans.map((b) => (
                    <tr key={b.id}>
                      <td>
                        <div className="cc-cell-primary">{b.targetDisplayName ?? b.targetValue}</div>
                        <div className="cc-cell-sub mono">{b.targetValue}</div>
                      </td>
                      <td><StatusBadge tone="neutral" label={b.targetType} /></td>
                      <td>{b.reason}</td>
                      <td className="mono" style={{ fontSize: 12 }}>{b.expiresAt ? `Until ${formatDateTime(b.expiresAt)}` : "Permanent"}</td>
                      <td><StatusBadge tone={b.status === "ACTIVE" ? "danger" : "success"} label={b.status} /></td>
                      <td className="right">
                        {b.status === "ACTIVE" && canMod ? (
                          <button type="button" className="cc-btn cc-btn-sm" onClick={() => setRevokeId(b.id)}>
                            Revoke
                          </button>
                        ) : "—"}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      ) : null}

      {tab === "chat" ? (
        <div className="cc-split-65-35">
          <div className="cc-card">
            <div className="cc-card-head"><h3 className="cc-card-title">Player Chat Reports</h3></div>
            {data.chatReports.length === 0 ? (
              <EmptyState title="Inbox clear" description="No reported table chats right now." />
            ) : (
              <div className="cc-table-wrap">
                <table className="cc-table">
                  <thead><tr><th>Reported Player</th><th>Reason</th><th>Status</th><th className="right">Review</th></tr></thead>
                  <tbody>
                    {data.chatReports.map((r) => (
                      <tr key={r.id}>
                        <td>
                          <button type="button" className="cc-link-btn" onClick={() => onOpenPlayer(r.reportedUserId)}>
                            {r.reportedDisplayName ?? r.reportedUserId.slice(0, 10)}
                          </button>
                          <div className="cc-cell-sub mono">{formatDateTime(r.createdAt)}</div>
                        </td>
                        <td>{r.reason}</td>
                        <td>
                          <StatusBadge
                            tone={r.status === "OPEN" ? "danger" : "success"}
                            label={r.status === "OPEN" ? "Open" : r.resolutionAction ?? "Resolved"}
                          />
                        </td>
                        <td className="right">
                          <button type="button" className="cc-btn cc-btn-sm" onClick={() => setActiveReportId(r.id)}>
                            Inspect
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="cc-card">
            <div className="cc-card-head">
              <div>
                <h3 className="cc-card-title">Blocked Words Filter</h3>
                <p className="cc-card-sub">Blocks English, Hindi, Gujarati & Hinglish spam/abuse</p>
              </div>
            </div>
            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
              <div style={{ display: "flex", gap: 8 }}>
                <input
                  className="cc-input"
                  placeholder="Add blocked word or phrase..."
                  value={newWord}
                  disabled={!canMod}
                  onChange={(e) => setNewWord(e.target.value)}
                />
                <button
                  type="button"
                  className="cc-btn cc-btn-primary"
                  disabled={!canMod || newWord.trim().length < 2}
                  onClick={() => {
                    const clean = newWord.trim().toLowerCase();
                    if (!clean) return;
                    setNewWord("");
                    void saveWords([...data.blockedWords, clean]);
                  }}
                >
                  Add
                </button>
              </div>
              <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                {data.blockedWords.map((w) => (
                  <span key={w} className="cc-badge cc-badge-neutral" style={{ gap: 6 }}>
                    {w}
                    {canMod ? (
                      <button
                        type="button"
                        style={{ border: 0, background: "transparent", cursor: "pointer", padding: 0, fontWeight: 700 }}
                        aria-label={`Remove ${w}`}
                        onClick={() => void saveWords(data.blockedWords.filter((x) => x !== w))}
                      >
                        ×
                      </button>
                    ) : null}
                  </span>
                ))}
              </div>
            </div>
          </div>
        </div>
      ) : null}

      {tab === "voice" ? (
        <div className="cc-card">
          <div className="cc-card-head">
            <div>
              <h3 className="cc-card-title">Regional Voice Clips & Table Reactions</h3>
              <p className="cc-card-sub">Approve studio clips or use 1-click mute if any audio needs to be silenced</p>
            </div>
            <label className="cc-switch">
              <input type="checkbox" checked={data.globalVoiceMute} disabled={!canMod} onChange={(e) => void toggleGlobalMute(e.target.checked)} />
              <span className="cc-switch-track" />
              <span style={{ fontWeight: 600, color: data.globalVoiceMute ? "var(--danger)" : "inherit" }}>
                Global Voice Mute
              </span>
            </label>
          </div>
          <div className="cc-table-wrap">
            <table className="cc-table">
              <thead>
                <tr>
                  <th>Clip</th>
                  <th>Language & Event</th>
                  <th>Preview</th>
                  <th>Status</th>
                  <th className="right">Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.voiceClips.map((c) => (
                  <tr key={c.clipId}>
                    <td>
                      <div className="cc-cell-primary">{c.title}</div>
                      <div className="cc-cell-sub mono">{c.clipId} · {c.captionText}</div>
                    </td>
                    <td>
                      <div>{c.language}</div>
                      <div className="cc-cell-sub">{c.triggerType.replace(/_/g, " ")}</div>
                    </td>
                    <td>
                      {c.audioDataUrl ? (
                        <audio controls preload="none" src={c.audioDataUrl} style={{ height: 28, maxWidth: 180 }} />
                      ) : (
                        <span className="cc-cell-sub">Bundled in app</span>
                      )}
                    </td>
                    <td>
                      <StatusBadge
                        tone={c.status === "APPROVED" ? "success" : c.status === "PENDING_APPROVAL" ? "warning" : "danger"}
                        label={c.status.replace("_", " ")}
                      />
                    </td>
                    <td className="right">
                      {canMod ? (
                        <div className="cc-actions-row" style={{ justifyContent: "flex-end" }}>
                          {c.status !== "APPROVED" ? (
                            <button type="button" className="cc-btn cc-btn-sm cc-btn-primary" onClick={() => void setClipStatus(c.clipId, "APPROVED")}>
                              Approve
                            </button>
                          ) : null}
                          {c.status !== "MUTED" ? (
                            <button type="button" className="cc-btn cc-btn-sm cc-btn-soft-danger" onClick={() => void setClipStatus(c.clipId, "MUTED")}>
                              Mute
                            </button>
                          ) : null}
                        </div>
                      ) : "—"}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ) : null}

      {banOpen ? (
        <Modal
          title="Issue Player or Device Ban"
          subtitle="User bans immediately suspend the account and disconnect active matches."
          onClose={() => setBanOpen(false)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setBanOpen(false)}>Cancel</button>
              <button type="button" className="cc-btn cc-btn-danger" disabled={banSaving || banTarget.trim().length < 2 || banReason.trim().length < 4} onClick={issueBan}>
                {banSaving ? "Applying..." : "Confirm Ban"}
              </button>
            </>
          }
        >
          <div className="cc-form-grid-2">
            <div className="cc-field">
              <label className="cc-label">Ban Target Type</label>
              <select className="cc-select" value={banType} onChange={(e) => setBanType(e.target.value as typeof banType)}>
                <option value="USER">Player ID</option>
                <option value="DEVICE">Device ID</option>
                <option value="IP_HASH">IP Address / Hash</option>
              </select>
            </div>
            <div className="cc-field">
              <label className="cc-label">Duration</label>
              <select className="cc-select" value={banHours} onChange={(e) => setBanHours(Number(e.target.value))}>
                <option value={0}>Permanent</option>
                <option value={24}>24 Hours</option>
                <option value={168}>7 Days</option>
                <option value={720}>30 Days</option>
              </select>
            </div>
          </div>
          <div className="cc-field">
            <label className="cc-label">Target Value</label>
            <input className="cc-input mono" placeholder="Paste Player UUID, Device ID, or IP..." value={banTarget} onChange={(e) => setBanTarget(e.target.value)} />
          </div>
          <div className="cc-field">
            <label className="cc-label">Reason (required)</label>
            <input className="cc-input" placeholder="e.g., Confirmed abusive chat or coin farming" value={banReason} onChange={(e) => setBanReason(e.target.value)} />
          </div>
        </Modal>
      ) : null}

      {revokeId ? (
        <Modal
          title="Revoke Ban?"
          subtitle="If this was a Player ID ban, their account status will be restored to Active."
          onClose={() => setRevokeId(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setRevokeId(null)}>Cancel</button>
              <button type="button" className="cc-btn cc-btn-primary" disabled={revokeReason.trim().length < 3} onClick={revokeBan}>
                Confirm Revoke
              </button>
            </>
          }
        >
          <div className="cc-field">
            <label className="cc-label">Reason (required)</label>
            <input className="cc-input" placeholder="e.g., Appeal verified" value={revokeReason} onChange={(e) => setRevokeReason(e.target.value)} />
          </div>
        </Modal>
      ) : null}

      {activeReport ? (
        <SlideDrawer
          title="Chat Report Transcript"
          subtitle={`Reason: ${activeReport.reason} · ${formatDateTime(activeReport.createdAt)}`}
          onClose={() => setActiveReportId(null)}
          footer={
            activeReport.status === "OPEN" && canMod ? (
              <div className="cc-actions-row">
                <button type="button" className="cc-btn cc-btn-sm" onClick={() => void resolveReport("DISMISS")}>Dismiss</button>
                <button type="button" className="cc-btn cc-btn-sm" onClick={() => void resolveReport("MUTE_1H")}>Mute 1h</button>
                <button type="button" className="cc-btn cc-btn-sm" onClick={() => void resolveReport("SHADOW_MUTE")}>Shadow-Mute</button>
                <button type="button" className="cc-btn cc-btn-sm cc-btn-danger" onClick={() => void resolveReport("BAN")}>Ban Player</button>
              </div>
            ) : undefined
          }
        >
          <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
            {activeReport.transcript.length === 0 ? (
              <p className="cc-help">No chat lines were attached to this report.</p>
            ) : (
              activeReport.transcript.map((m, idx) => (
                <div key={idx} style={{ padding: "9px 12px", borderRadius: 8, background: "var(--bg-subtle)", border: "1px solid var(--border-subtle)" }}>
                  <div style={{ fontWeight: 600, fontSize: 12.5 }}>{m.senderName}</div>
                  <div style={{ fontSize: 13.5, marginTop: 2 }}>{m.body}</div>
                </div>
              ))
            )}
          </div>
          {activeReport.status === "OPEN" && canMod ? (
            <div className="cc-field">
              <label className="cc-label">Moderator Note</label>
              <input className="cc-input" placeholder="Optional resolution note..." value={reportNote} onChange={(e) => setReportNote(e.target.value)} />
            </div>
          ) : null}
        </SlideDrawer>
      ) : null}

      {uploadOpen ? (
        <SlideDrawer
          title="Upload Voice Clip"
          subtitle="Supports WAV, MP3, OGG, or WebM up to 256 KB."
          onClose={() => setUploadOpen(false)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setUploadOpen(false)}>Cancel</button>
              <button type="button" className="cc-btn cc-btn-primary" disabled={clipSaving || !clipId.trim() || !clipTitle.trim()} onClick={submitVoiceClip}>
                {clipSaving ? "Uploading..." : "Upload for Review"}
              </button>
            </>
          }
        >
          <div className="cc-field">
            <label className="cc-label">Clip Slug ID</label>
            <input className="cc-input mono" placeholder="e.g., meme_super_shot" value={clipId} onChange={(e) => setClipId(e.target.value)} />
          </div>
          <div className="cc-field">
            <label className="cc-label">Display Title</label>
            <input className="cc-input" placeholder="e.g., Super Shot!" value={clipTitle} onChange={(e) => setClipTitle(e.target.value)} />
          </div>
          <div className="cc-field">
            <label className="cc-label">In-Match Caption</label>
            <input className="cc-input" placeholder="Text bubble shown on table" value={clipCaption} onChange={(e) => setClipCaption(e.target.value)} />
          </div>
          <div className="cc-form-grid-2">
            <div className="cc-field">
              <label className="cc-label">Language</label>
              <select className="cc-select" value={clipLang} onChange={(e) => setClipLang(e.target.value)}>
                <option value="hi-IN">Hindi</option>
                <option value="gu-IN">Gujarati</option>
                <option value="en-IN">English (IN)</option>
                <option value="mr-IN">Marathi</option>
                <option value="pa-IN">Punjabi</option>
              </select>
            </div>
            <div className="cc-field">
              <label className="cc-label">Trigger Event</label>
              <select className="cc-select" value={clipTrigger} onChange={(e) => setClipTrigger(e.target.value)}>
                <option value="MANUAL_SOUNDBOARD">Manual Soundboard</option>
                <option value="ON_QUEEN_POCKET">Queen Pocketed</option>
                <option value="ON_QUEEN_COVER">Queen Covered</option>
                <option value="ON_FOUL">Striker Foul</option>
                <option value="ON_WIN">Match Win</option>
              </select>
            </div>
          </div>
          <div className="cc-field">
            <label className="cc-label">Audio File (Optional, max 256 KB)</label>
            <input type="file" accept=".wav,.mp3,.ogg,.webm,audio/*" onChange={(e) => e.target.files?.[0] && void handleFileRead(e.target.files[0])} />
            {clipAudioUrl ? <audio controls src={clipAudioUrl} style={{ width: "100%", marginTop: 6 }} /> : null}
          </div>
        </SlideDrawer>
      ) : null}
    </>
  );
};
