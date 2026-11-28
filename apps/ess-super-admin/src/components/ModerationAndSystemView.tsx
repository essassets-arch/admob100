import React, { useEffect, useState } from "react";
import { apiFetch } from "../api";
import type { AuditLogItem } from "../types";

interface Props {
  mode: "chat" | "team" | "audit";
  onNotify: (msg: string) => void;
  onMutated: () => void;
}

interface ChatReport {
  id: string;
  gameId: string;
  reportedUserId: string;
  reason: string;
  status: string;
  transcript: Array<{ senderName: string; body: string; createdAt: string }>;
  createdAt: string;
}

interface TeamRow {
  id: string;
  email: string;
  displayName: string;
  role: string;
  allowedGameIds: string[];
  active: boolean;
}

export const ModerationAndSystemView: React.FC<Props> = ({ mode, onNotify, onMutated }) => {
  const [reports, setReports] = useState<ChatReport[]>([]);
  const [team, setTeam] = useState<TeamRow[]>([]);
  const [audits, setAudits] = useState<AuditLogItem[]>([]);

  async function load() {
    if (mode === "chat") {
      const r = await apiFetch<{ items: ChatReport[] }>("/v1/admin/chat/reports");
      setReports(r.items);
    } else if (mode === "team") {
      const r = await apiFetch<{ items: TeamRow[] }>("/v1/admin/team");
      setTeam(r.items);
    } else {
      const r = await apiFetch<{ items: AuditLogItem[] }>("/v1/admin/audit-logs?limit=50");
      setAudits(r.items);
    }
  }

  useEffect(() => {
    void load();
  }, [mode]);

  async function moderate(reportId: string, action: "MUTE_1H" | "SHADOW_MUTE" | "DISMISS") {
    await apiFetch("/v1/admin/chat/moderate", {
      method: "POST",
      body: JSON.stringify({ reportId, action, reason: `Moderation action ${action} via Super Admin` }),
    });
    onNotify(`Chat report updated: ${action}`);
    await load();
    onMutated();
  }

  if (mode === "chat") {
    return (
      <div>
        <div className="card-head">
          <div>
            <h2 style={{ fontSize: 22, fontWeight: 900 }}>Universal Chat Safety &amp; Moderation Queue</h2>
            <div className="card-sub">Multi-language EN/HI/GU/Hinglish filter + 15-message transcript snapshots + Shadow-Mute</div>
          </div>
        </div>
        <div className="card">
          {reports.map((r) => (
            <div key={r.id} style={{ padding: 14, border: "1px solid var(--border)", borderRadius: 12, marginBottom: 12 }}>
              <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 10 }}>
                <div>
                  <span className="pill pill-blue">{r.gameId}</span>{" "}
                  <strong>{r.reason}</strong>
                </div>
                <span className={`pill ${r.status === "OPEN" ? "pill-red" : "pill-green"}`}>{r.status}</span>
              </div>
              <div style={{ marginTop: 10, padding: 10, borderRadius: 8, background: "var(--surface-subtle)", fontSize: 12 }}>
                {r.transcript.map((t, i) => (
                  <div key={i}><strong>{t.senderName}:</strong> {t.body}</div>
                ))}
              </div>
              {r.status === "OPEN" && (
                <div style={{ display: "flex", gap: 8, marginTop: 10 }}>
                  <button type="button" className="btn btn-danger btn-sm" onClick={() => moderate(r.id, "MUTE_1H")}>Mute 1h</button>
                  <button type="button" className="btn btn-primary btn-sm" onClick={() => moderate(r.id, "SHADOW_MUTE")}>Shadow-Mute</button>
                  <button type="button" className="btn btn-outline btn-sm" onClick={() => moderate(r.id, "DISMISS")}>Dismiss</button>
                </div>
              )}
            </div>
          ))}
        </div>
      </div>
    );
  }

  if (mode === "team") {
    return (
      <div>
        <div className="card-head">
          <div>
            <h2 style={{ fontSize: 22, fontWeight: 900 }}>Team &amp; Scoped Studio RBAC</h2>
            <div className="card-sub">Least-privilege separation of duties across all 100 games</div>
          </div>
        </div>
        <div className="card">
          <div className="table-wrap">
            <table>
              <thead><tr><th>Name</th><th>Email</th><th>Role</th><th>Allowed Game Scope</th><th>Status</th></tr></thead>
              <tbody>
                {team.map((t) => (
                  <tr key={t.id}>
                    <td><strong>{t.displayName}</strong></td>
                    <td className="font-mono">{t.email}</td>
                    <td><span className="pill pill-blue">{t.role}</span></td>
                    <td className="font-mono">{t.allowedGameIds.join(", ")}</td>
                    <td><span className="pill pill-green">{t.active ? "ACTIVE" : "DISABLED"}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div>
      <div className="card-head">
        <div>
          <h2 style={{ fontSize: 22, fontWeight: 900 }}>Immutable Admin Audit Trail</h2>
          <div className="card-sub">Every Bible publish, AdMob edit, Audio approval/kill-switch, and Wallet adjustment logged permanently</div>
        </div>
      </div>
      <div className="card">
        <div className="table-wrap">
          <table>
            <thead><tr><th>Timestamp</th><th>Actor</th><th>Role</th><th>Action</th><th>Game</th><th>Reason</th></tr></thead>
            <tbody>
              {audits.map((a) => (
                <tr key={a.id}>
                  <td className="font-mono">{a.createdAt.slice(0, 19).replace("T", " ")}</td>
                  <td>{a.actorId}</td>
                  <td><span className="pill pill-slate">{a.role}</span></td>
                  <td className="font-mono"><strong>{a.action}</strong></td>
                  <td className="font-mono">{a.gameId ?? "GLOBAL"}</td>
                  <td>{a.reason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
};
