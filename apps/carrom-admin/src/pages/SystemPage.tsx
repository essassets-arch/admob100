import React, { useCallback, useEffect, useMemo, useState } from "react";
import { adminRequest, formatDateTime, formatNum } from "../api";
import { IconEye, IconEyeOff, IconPlus, IconRefresh, IconSearch } from "../components/Icons";
import { EmptyState, ErrorCard, Modal, PaginationBar, SkeletonRows, StatusBadge } from "../components/UiPrimitives";
import type {
  AdminRole,
  AppControlConfig,
  AuditLogRow,
  LiveTelemetrySnapshot,
  LiveVersionCheckPayload,
  Paginated,
  PushCampaign,
  PushProviderStatus,
  ServerContextInfo,
  TeamMember,
} from "../types";

function campaignStatusMeta(status: PushCampaign["status"]): {
  tone: "success" | "warning" | "danger" | "info" | "neutral";
  label: string;
} {
  switch (status) {
    case "SENT":
      return { tone: "success", label: "Sent" };
    case "PARTIAL":
      return { tone: "warning", label: "Partial" };
    case "SCHEDULED":
      return { tone: "info", label: "Scheduled" };
    case "NO_DEVICES":
      return { tone: "warning", label: "No Devices" };
    case "FAILED":
      return { tone: "danger", label: "Failed" };
    case "CANCELLED":
      return { tone: "neutral", label: "Cancelled" };
    default:
      return { tone: "warning", label: "Test Preview" };
  }
}

export const SystemPage: React.FC<{
  role: AdminRole;
  initialTab?: string;
  refreshSignal: number;
  liveTelemetry?: LiveTelemetrySnapshot | null;
  pushLiveSignal?: number;
  auditLiveSignal?: number;
  maintenanceLiveSignal?: number;
  onToast: (kind: "success" | "error" | "info", msg: string) => void;
  onMaintenanceChange?: (active: boolean) => void;
}> = ({
  role,
  initialTab,
  refreshSignal,
  liveTelemetry,
  pushLiveSignal = 0,
  auditLiveSignal = 0,
  maintenanceLiveSignal = 0,
  onToast,
  onMaintenanceChange,
}) => {
  const [tab, setTab] = useState<"push" | "app-control" | "team-audit">(
    initialTab === "app-control" ? "app-control" : initialTab === "team-audit" ? "team-audit" : "push"
  );

  // Server & Push provider status
  const [serverCtx, setServerCtx] = useState<ServerContextInfo | null>(null);
  const [pushProvider, setPushProvider] = useState<PushProviderStatus | null>(null);

  // Push state
  const [campaigns, setCampaigns] = useState<PushCampaign[]>([]);
  const [pTitle, setPTitle] = useState("");
  const [pBody, setPBody] = useState("");
  const [pLink, setPLink] = useState("carromclash://bucket");
  const [pAudience, setPAudience] = useState<"ALL" | "INACTIVE_3D" | "NEW_USERS" | "REGISTERED">("ALL");
  const [pPlatform, setPPlatform] = useState<"ALL" | "ANDROID" | "IOS">("ALL");
  const [pCountry, setPCountry] = useState("ALL");
  const [pScheduleMode, setPScheduleMode] = useState<"NOW" | "LATER">("NOW");
  const [pScheduleAt, setPScheduleAt] = useState("");
  const [pushFormError, setPushFormError] = useState("");
  const [sendingPush, setSendingPush] = useState(false);
  const [campaignBusyId, setCampaignBusyId] = useState<string | null>(null);

  // App Control & Maintenance state
  const [savedAppCtrl, setSavedAppCtrl] = useState<AppControlConfig | null>(null);
  const [appCtrl, setAppCtrl] = useState<AppControlConfig | null>(null);
  const [ctrlUpdatedAt, setCtrlUpdatedAt] = useState<string | null>(null);
  const [savingCtrl, setSavingCtrl] = useState(false);

  // Quick Maintenance Confirmation Modal
  const [maintModalTarget, setMaintModalTarget] = useState<boolean | null>(null);
  const [maintModalMsg, setMaintModalMsg] = useState("");
  const [maintClearQueues, setMaintClearQueues] = useState(true);
  const [maintCloseWaiting, setMaintCloseWaiting] = useState(true);
  const [togglingMaint, setTogglingMaint] = useState(false);

  // Live Startup Check Preview
  const [liveCheck, setLiveCheck] = useState<LiveVersionCheckPayload | null>(null);
  const [checkingLive, setCheckingLive] = useState(false);

  // Team & Audit state (loaded independently so searching logs NEVER resets unsaved forms!)
  const [team, setTeam] = useState<TeamMember[]>([]);
  const [audits, setAudits] = useState<Paginated<AuditLogRow> | null>(null);
  const [auditsLoading, setAuditsLoading] = useState(false);
  const [auditQ, setAuditQ] = useState("");
  const [auditEntityFilter, setAuditEntityFilter] = useState("ALL");
  const [auditPage, setAuditPage] = useState(1);

  const [addMemberOpen, setAddMemberOpen] = useState(false);
  const [mEmail, setMEmail] = useState("");
  const [mName, setMName] = useState("");
  const [mRole, setMRole] = useState<AdminRole>("SUPPORT");
  const [mPass, setMPass] = useState("");
  const [showMPass, setShowMPass] = useState(false);
  const [mSaving, setMSaving] = useState(false);

  const [editMember, setEditMember] = useState<TeamMember | null>(null);
  const [editRole, setEditRole] = useState<AdminRole>("SUPPORT");
  const [editNewPass, setEditNewPass] = useState("");
  const [showEditPass, setShowEditPass] = useState(false);
  const [editSaving, setEditSaving] = useState(false);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const canLiveOps = role === "OWNER" || role === "LIVE_OPS";
  const isOwner = role === "OWNER";

  useEffect(() => {
    if (initialTab === "push" || initialTab === "app-control" || initialTab === "team-audit") {
      setTab(initialTab);
    }
  }, [initialTab]);

  const fetchLiveVersionPreview = useCallback(async (showToastOnDone = false) => {
    setCheckingLive(true);
    try {
      const res = await fetch("/v1/config/version", { cache: "no-store" });
      if (!res.ok) throw new Error("Unable to verify live startup check.");
      const data = (await res.json()) as LiveVersionCheckPayload;
      setLiveCheck(data);
      if (showToastOnDone) {
        onToast(
          "info",
          data.maintenanceMode
            ? "Live check confirmed: Maintenance Mode is ON for game startup."
            : "Live check confirmed: Game is open and accepting players."
        );
      }
    } catch (err) {
      if (showToastOnDone) {
        onToast("error", err instanceof Error ? err.message : "Live startup check failed.");
      }
    } finally {
      setCheckingLive(false);
    }
  }, [onToast]);

  const loadCore = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const [pushRes, ctrlRes, teamRes] = await Promise.all([
        adminRequest<{
          campaigns: PushCampaign[];
          providerStatus?: PushProviderStatus;
          serverContext?: ServerContextInfo;
        }>("/v1/admin/system/push"),
        adminRequest<{
          appControl: AppControlConfig;
          updatedAt?: string;
          serverContext?: ServerContextInfo;
        }>("/v1/admin/system/app-control"),
        isOwner ? adminRequest<{ members: TeamMember[] }>("/v1/admin/system/team") : Promise.resolve({ members: [] }),
      ]);
      setCampaigns(pushRes.campaigns);
      setPushProvider(pushRes.providerStatus ?? null);
      setServerCtx(ctrlRes.serverContext ?? pushRes.serverContext ?? null);
      setSavedAppCtrl(ctrlRes.appControl);
      setAppCtrl(ctrlRes.appControl);
      setCtrlUpdatedAt(ctrlRes.updatedAt ?? null);
      setTeam(teamRes.members);
      onMaintenanceChange?.(Boolean(ctrlRes.appControl.maintenanceMode));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load system controls.");
    } finally {
      setLoading(false);
    }
  }, [isOwner, onMaintenanceChange]);

  const loadAudits = useCallback(async () => {
    setAuditsLoading(true);
    try {
      const qs = new URLSearchParams({
        page: String(auditPage),
        limit: "25",
      });
      if (auditQ.trim()) qs.set("q", auditQ.trim());
      if (auditEntityFilter !== "ALL") qs.set("entityType", auditEntityFilter);
      const res = await adminRequest<Paginated<AuditLogRow>>(`/v1/admin/system/audit-logs?${qs.toString()}`);
      setAudits(res);
    } catch {
      // keep previous audits visible on transient error
    } finally {
      setAuditsLoading(false);
    }
  }, [auditPage, auditQ, auditEntityFilter]);

  useEffect(() => {
    void loadCore();
    void fetchLiveVersionPreview(false);
  }, [loadCore, fetchLiveVersionPreview, refreshSignal]);

  useEffect(() => {
    let cancelled = false;
    const t = setTimeout(() => {
      if (!cancelled) void loadAudits();
    }, 180);
    return () => {
      cancelled = true;
      clearTimeout(t);
    };
  }, [loadAudits, refreshSignal, auditLiveSignal]);

  // Real-time push device registration / campaign status updates without touching unsaved forms
  useEffect(() => {
    if (pushLiveSignal === 0) return;
    void adminRequest<{
      campaigns: PushCampaign[];
      providerStatus?: PushProviderStatus;
      serverContext?: ServerContextInfo;
    }>("/v1/admin/system/push")
      .then((res) => {
        setCampaigns(res.campaigns);
        if (res.providerStatus) setPushProvider(res.providerStatus);
        if (res.serverContext) setServerCtx(res.serverContext);
      })
      .catch(() => undefined);
  }, [pushLiveSignal]);

  const isAppCtrlDirty = useMemo(() => {
    if (!appCtrl || !savedAppCtrl) return false;
    return JSON.stringify(appCtrl) !== JSON.stringify(savedAppCtrl);
  }, [appCtrl, savedAppCtrl]);

  // Real-time maintenance sync across open admin tabs (preserves unsaved form edits if dirty)
  useEffect(() => {
    if (maintenanceLiveSignal === 0) return;
    void adminRequest<{
      appControl: AppControlConfig;
      updatedAt?: string;
      serverContext?: ServerContextInfo;
    }>("/v1/admin/system/app-control")
      .then((res) => {
        setSavedAppCtrl(res.appControl);
        setCtrlUpdatedAt(res.updatedAt ?? null);
        if (res.serverContext) setServerCtx(res.serverContext);
        if (!isAppCtrlDirty) setAppCtrl(res.appControl);
        onMaintenanceChange?.(Boolean(res.appControl.maintenanceMode));
        void fetchLiveVersionPreview(false);
      })
      .catch(() => undefined);
  }, [maintenanceLiveSignal, isAppCtrlDirty, onMaintenanceChange, fetchLiveVersionPreview]);

  async function handleSendPush(e: React.FormEvent) {
    e.preventDefault();
    setPushFormError("");
    if (pTitle.trim().length < 2) {
      setPushFormError("Please enter a notification title (at least 2 characters).");
      return;
    }
    if (pBody.trim().length < 3) {
      setPushFormError("Please enter a notification message (at least 3 characters).");
      return;
    }
    let scheduledFor: string | null = null;
    if (pScheduleMode === "LATER") {
      if (!pScheduleAt) {
        setPushFormError("Please pick a future date and time for the scheduled notification.");
        return;
      }
      const parsedTs = Date.parse(pScheduleAt);
      if (Number.isNaN(parsedTs) || parsedTs < Date.now() + 60_000) {
        setPushFormError("Scheduled time must be at least 1 minute in the future.");
        return;
      }
      scheduledFor = new Date(parsedTs).toISOString();
    }

    setSendingPush(true);
    try {
      const res = await adminRequest<{ campaign: PushCampaign }>("/v1/admin/system/push", {
        method: "POST",
        body: {
          title: pTitle.trim(),
          body: pBody.trim(),
          deepLink: pLink,
          audience: pAudience,
          platform: pPlatform,
          countryCode: pCountry,
          scheduledFor,
        },
      });
      const c = res.campaign;
      if (c.status === "SCHEDULED") {
        onToast("success", `Scheduled "${c.title}" for ${formatDateTime(c.scheduledFor)}.`);
      } else if (c.status === "SENT" || c.status === "PARTIAL") {
        onToast(
          "success",
          `Sent "${c.title}" to ${formatNum(c.deliveredCount ?? 0)} of ${formatNum(c.targetedDevices ?? 0)} registered devices.`
        );
      } else if (c.status === "NO_DEVICES") {
        onToast("info", "Campaign saved, but 0 registered player devices matched your selected target filters.");
      } else if (c.status === "DRY_RUN") {
        onToast(
          "info",
          `Saved in Test Preview Mode (${formatNum(c.estimatedRecipients)} matching players). Connect push credentials on the server for live phone delivery.`
        );
      } else {
        onToast("error", c.errorSummary || "Notification delivery failed.");
      }
      setPTitle("");
      setPBody("");
      setPScheduleMode("NOW");
      setPScheduleAt("");
      await Promise.all([loadCore(), loadAudits()]);
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Could not send notification.";
      setPushFormError(msg);
      onToast("error", msg);
    } finally {
      setSendingPush(false);
    }
  }

  async function handleCancelCampaign(c: PushCampaign) {
    setCampaignBusyId(c.id);
    try {
      await adminRequest(`/v1/admin/system/push/${encodeURIComponent(c.id)}/cancel`, { method: "POST" });
      onToast("success", `Cancelled scheduled notification "${c.title}".`);
      await Promise.all([loadCore(), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not cancel campaign.");
    } finally {
      setCampaignBusyId(null);
    }
  }

  async function handleSendCampaignNow(c: PushCampaign) {
    setCampaignBusyId(c.id);
    try {
      const res = await adminRequest<{ campaign: PushCampaign }>(
        `/v1/admin/system/push/${encodeURIComponent(c.id)}/send-now`,
        { method: "POST" }
      );
      const updated = res.campaign;
      onToast(
        updated.status === "SENT" ? "success" : "info",
        updated.status === "SENT"
          ? `Delivered "${updated.title}" to ${formatNum(updated.deliveredCount ?? 0)} devices.`
          : `Processed "${updated.title}" (${campaignStatusMeta(updated.status).label}).`
      );
      await Promise.all([loadCore(), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not dispatch campaign.");
    } finally {
      setCampaignBusyId(null);
    }
  }

  function openMaintenanceConfirm(nextEnabled: boolean) {
    setMaintModalMsg(
      appCtrl?.maintenanceMessage ||
        "Carrom Clash servers are undergoing quick maintenance. Back in a few minutes."
    );
    setMaintClearQueues(true);
    setMaintCloseWaiting(true);
    setMaintModalTarget(nextEnabled);
  }

  async function confirmMaintenanceToggle() {
    if (maintModalTarget === null) return;
    if (maintModalTarget && maintModalMsg.trim().length < 4) {
      onToast("error", "Please enter a clear maintenance notice (at least 4 characters).");
      return;
    }
    setTogglingMaint(true);
    try {
      const res = await adminRequest<{
        appControl: AppControlConfig;
        updatedAt: string;
        effect: { notifiedClients: number; clearedQueues: number; closedWaitingRooms: number };
        serverContext?: ServerContextInfo;
      }>("/v1/admin/system/maintenance", {
        method: "POST",
        body: {
          enabled: maintModalTarget,
          message: maintModalMsg.trim(),
          clearQueues: maintClearQueues,
          closeWaitingRooms: maintCloseWaiting,
        },
      });
      setSavedAppCtrl(res.appControl);
      setAppCtrl(res.appControl);
      setCtrlUpdatedAt(res.updatedAt);
      if (res.serverContext) setServerCtx(res.serverContext);
      onMaintenanceChange?.(res.appControl.maintenanceMode);
      setMaintModalTarget(null);

      const eff = res.effect;
      if (res.appControl.maintenanceMode) {
        onToast(
          "success",
          `Maintenance Mode is NOW ON. Notified ${eff.notifiedClients} connected players, cleared ${eff.clearedQueues} queued matches.`
        );
      } else {
        onToast(
          "success",
          `Maintenance Mode turned OFF — Carrom Clash is live and accepting players (${eff.notifiedClients} players notified).`
        );
      }
      await Promise.all([fetchLiveVersionPreview(false), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update Maintenance Mode.");
    } finally {
      setTogglingMaint(false);
    }
  }

  async function handleSaveAppControl(e: React.FormEvent) {
    e.preventDefault();
    if (!appCtrl) return;
    if (appCtrl.maintenanceMessage.trim().length < 4) {
      onToast("error", "Maintenance message must be at least 4 characters.");
      return;
    }
    setSavingCtrl(true);
    try {
      const res = await adminRequest<{
        appControl: AppControlConfig;
        updatedAt: string;
        serverContext?: ServerContextInfo;
      }>("/v1/admin/system/app-control", { method: "PUT", body: appCtrl });
      setSavedAppCtrl(res.appControl);
      setAppCtrl(res.appControl);
      setCtrlUpdatedAt(res.updatedAt);
      if (res.serverContext) setServerCtx(res.serverContext);
      onMaintenanceChange?.(res.appControl.maintenanceMode);
      onToast("success", "App version, maintenance & live event settings saved and active.");
      await Promise.all([fetchLiveVersionPreview(false), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not save app settings.");
    } finally {
      setSavingCtrl(false);
    }
  }

  async function handleAddMember() {
    if (!mEmail.trim() || !mName.trim() || mPass.length < 10) return;
    setMSaving(true);
    try {
      await adminRequest("/v1/admin/system/team", {
        method: "POST",
        body: { email: mEmail.trim(), displayName: mName.trim(), role: mRole, password: mPass },
      });
      onToast("success", `Added ${mName} (${mRole.replace("_", " ")}).`);
      setAddMemberOpen(false);
      setMEmail("");
      setMName("");
      setMPass("");
      await Promise.all([loadCore(), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not add admin.");
    } finally {
      setMSaving(false);
    }
  }

  async function handleUpdateMember() {
    if (!editMember) return;
    if (editNewPass && editNewPass.length < 10) {
      onToast("error", "New password must be at least 10 characters.");
      return;
    }
    setEditSaving(true);
    try {
      const body: Record<string, unknown> = { role: editRole };
      if (editNewPass.trim()) body.newPassword = editNewPass.trim();
      await adminRequest(`/v1/admin/system/team/${encodeURIComponent(editMember.id)}`, {
        method: "PATCH",
        body,
      });
      onToast("success", `Updated access for ${editMember.displayName}.`);
      setEditMember(null);
      setEditNewPass("");
      await Promise.all([loadCore(), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update team member.");
    } finally {
      setEditSaving(false);
    }
  }

  async function toggleMemberActive(m: TeamMember) {
    try {
      await adminRequest(`/v1/admin/system/team/${encodeURIComponent(m.id)}`, {
        method: "PATCH",
        body: { active: !m.active },
      });
      onToast("success", `${m.displayName} ${!m.active ? "enabled" : "disabled"}.`);
      await Promise.all([loadCore(), loadAudits()]);
    } catch (err) {
      onToast("error", err instanceof Error ? err.message : "Could not update team member.");
    }
  }

  if (error) return <ErrorCard message={error} onRetry={loadCore} />;
  if (loading && !appCtrl) return <div className="cc-card"><SkeletonRows rows={6} cols={4} /></div>;

  return (
    <>
      <div className="cc-page-head">
        <div>
          <h2 style={{ margin: 0, fontFamily: "var(--font-display)", fontSize: 22 }}>
            Push Notifications, Maintenance & System
          </h2>
          <p className="cc-page-sub">
            Send or schedule player notifications, switch Maintenance Mode on/off instantly, manage version updates, and review team activity.
          </p>
        </div>
        {serverCtx ? (
          <StatusBadge
            tone={serverCtx.isLocal ? "warning" : "success"}
            label={serverCtx.isLocal ? "Local Test Server" : "Live Production Server"}
          />
        ) : null}
      </div>

      {serverCtx?.isLocal ? (
        <div className="cc-alert cc-alert-warning">
          <strong>{serverCtx.hostLabel}:</strong> Changes saved here apply to your local server only. Live players on Google Play and the App Store connect to{" "}
          <span className="mono">carrom.emperorsmartsolutions.com</span> until deployed to production.
        </div>
      ) : null}

      <div className="cc-tabs">
        <button type="button" className={`cc-tab ${tab === "push" ? "active" : ""}`} onClick={() => setTab("push")}>
          Push Notifications
        </button>
        <button
          type="button"
          className={`cc-tab ${tab === "app-control" ? "active" : ""}`}
          onClick={() => setTab("app-control")}
        >
          App Updates & Maintenance
          {savedAppCtrl?.maintenanceMode ? (
            <span
              className="cc-badge cc-badge-danger"
              style={{ marginLeft: 8, padding: "1px 7px", fontSize: 10.5 }}
            >
              ON
            </span>
          ) : null}
        </button>
        <button
          type="button"
          className={`cc-tab ${tab === "team-audit" ? "active" : ""}`}
          onClick={() => setTab("team-audit")}
        >
          Team & Activity Log
        </button>
      </div>

      {tab === "push" ? (
        <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
          <div className="cc-kpi-grid-3">
            <div className="cc-kpi-card" style={{ cursor: "default" }}>
              <div className="cc-kpi-label">Push Delivery Status</div>
              <div style={{ marginTop: 6 }}>
                <StatusBadge
                  tone={
                    pushProvider?.mode === "FCM_LIVE" || pushProvider?.mode === "PUSH_CENTER"
                      ? "success"
                      : "warning"
                  }
                  label={
                    pushProvider?.mode === "FCM_LIVE"
                      ? "Live Delivery Active"
                      : pushProvider?.mode === "PUSH_CENTER"
                        ? "Push Center Connected"
                        : "Test Preview Mode"
                  }
                />
              </div>
              <div className="cc-kpi-meta" style={{ marginTop: 6 }}>
                {pushProvider?.mode === "TEST_PREVIEW"
                  ? "Configure Firebase push credentials on the server for live delivery to phones."
                  : `Connected to ${pushProvider?.projectId ?? "Carrom Clash"}`}
              </div>
            </div>

            <div className="cc-kpi-card" style={{ cursor: "default" }}>
              <div className="cc-kpi-label">Registered Player Devices</div>
              <div className="cc-kpi-value mono">
                {formatNum(pushProvider?.registeredDevices.total ?? 0)}
              </div>
              <div className="cc-kpi-meta">
                Android: {formatNum(pushProvider?.registeredDevices.android ?? 0)} · iOS:{" "}
                {formatNum(pushProvider?.registeredDevices.ios ?? 0)}
              </div>
            </div>

            <div className="cc-kpi-card" style={{ cursor: "default" }}>
              <div className="cc-kpi-label">Campaign History</div>
              <div className="cc-kpi-value mono">{formatNum(campaigns.length)}</div>
              <div className="cc-kpi-meta">
                Scheduled: {formatNum(campaigns.filter((c) => c.status === "SCHEDULED").length)} · Sent:{" "}
                {formatNum(campaigns.filter((c) => c.status === "SENT" || c.status === "PARTIAL").length)}
              </div>
            </div>
          </div>

          <div className="cc-split-50-50">
            <form className="cc-card" onSubmit={handleSendPush} noValidate>
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Compose Notification</h3>
                  <p className="cc-card-sub">Reach players on Android & iOS with deep-link routing</p>
                </div>
              </div>
              <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
                {pushFormError ? <div className="cc-alert cc-alert-danger">{pushFormError}</div> : null}

                <div className="cc-field">
                  <label className="cc-label">Notification Title</label>
                  <input
                    className="cc-input"
                    maxLength={80}
                    placeholder="e.g., Your Coin Bucket is Full!"
                    value={pTitle}
                    disabled={!canLiveOps}
                    onChange={(e) => {
                      setPTitle(e.target.value);
                      if (pushFormError) setPushFormError("");
                    }}
                  />
                </div>

                <div className="cc-field">
                  <label className="cc-label">Message</label>
                  <textarea
                    className="cc-textarea"
                    maxLength={240}
                    placeholder="Open Carrom Clash to collect your coins and spin the Lucky Wheel."
                    value={pBody}
                    disabled={!canLiveOps}
                    onChange={(e) => {
                      setPBody(e.target.value);
                      if (pushFormError) setPushFormError("");
                    }}
                  />
                  <span className="cc-help">{pBody.length} / 240 characters</span>
                </div>

                <div className="cc-form-grid-3">
                  <div className="cc-field">
                    <label className="cc-label">Audience</label>
                    <select
                      className="cc-select"
                      value={pAudience}
                      disabled={!canLiveOps}
                      onChange={(e) => setPAudience(e.target.value as typeof pAudience)}
                    >
                      <option value="ALL">All Players</option>
                      <option value="INACTIVE_3D">Inactive 3+ Days</option>
                      <option value="NEW_USERS">New Users (3d)</option>
                      <option value="REGISTERED">Google / Apple Linked</option>
                    </select>
                  </div>
                  <div className="cc-field">
                    <label className="cc-label">Platform</label>
                    <select
                      className="cc-select"
                      value={pPlatform}
                      disabled={!canLiveOps}
                      onChange={(e) => setPPlatform(e.target.value as typeof pPlatform)}
                    >
                      <option value="ALL">Android & iOS</option>
                      <option value="ANDROID">Android Only</option>
                      <option value="IOS">iOS Only</option>
                    </select>
                  </div>
                  <div className="cc-field">
                    <label className="cc-label">Country</label>
                    <select
                      className="cc-select"
                      value={pCountry}
                      disabled={!canLiveOps}
                      onChange={(e) => setPCountry(e.target.value)}
                    >
                      <option value="ALL">All Countries</option>
                      <option value="IN">India (IN)</option>
                      <option value="AE">UAE (AE)</option>
                      <option value="US">United States (US)</option>
                      <option value="GB">United Kingdom (GB)</option>
                    </select>
                  </div>
                </div>

                <div className="cc-form-grid-2">
                  <div className="cc-field">
                    <label className="cc-label">Destination Screen</label>
                    <select
                      className="cc-select"
                      value={pLink}
                      disabled={!canLiveOps}
                      onChange={(e) => setPLink(e.target.value)}
                    >
                      <option value="carromclash://lobby">Club Lounge (Home)</option>
                      <option value="carromclash://bucket">Coin Bucket</option>
                      <option value="carromclash://wheel">Lucky Wheel</option>
                      <option value="carromclash://tricks">Trick Shots</option>
                    </select>
                  </div>
                  <div className="cc-field">
                    <label className="cc-label">Delivery Timing</label>
                    <select
                      className="cc-select"
                      value={pScheduleMode}
                      disabled={!canLiveOps}
                      onChange={(e) => setPScheduleMode(e.target.value as "NOW" | "LATER")}
                    >
                      <option value="NOW">Send Immediately</option>
                      <option value="LATER">Schedule for Later</option>
                    </select>
                  </div>
                </div>

                {pScheduleMode === "LATER" ? (
                  <div className="cc-field">
                    <label className="cc-label">Scheduled Date & Time (Your Local Time)</label>
                    <input
                      type="datetime-local"
                      className="cc-input mono"
                      value={pScheduleAt}
                      disabled={!canLiveOps}
                      onChange={(e) => setPScheduleAt(e.target.value)}
                    />
                  </div>
                ) : null}

                <button type="submit" className="cc-btn cc-btn-primary" disabled={!canLiveOps || sendingPush}>
                  {sendingPush
                    ? "Processing..."
                    : pScheduleMode === "LATER"
                      ? "Schedule Notification"
                      : pushProvider?.mode === "TEST_PREVIEW"
                        ? "Save Preview Campaign"
                        : "Send Notification Now"}
                </button>
              </div>
            </form>

            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Recent Campaigns ({campaigns.length})</h3>
                  <p className="cc-card-sub">Sent, scheduled, and preview notification history</p>
                </div>
              </div>
              {campaigns.length === 0 ? (
                <EmptyState
                  title="No campaigns yet"
                  description="Your sent and scheduled player notifications appear here."
                />
              ) : (
                <div className="cc-table-wrap">
                  <table className="cc-table">
                    <thead>
                      <tr>
                        <th>Campaign</th>
                        <th>Delivery</th>
                        <th>Status</th>
                        <th className="right">Actions</th>
                      </tr>
                    </thead>
                    <tbody>
                      {campaigns.map((c) => {
                        const meta = campaignStatusMeta(c.status);
                        const busy = campaignBusyId === c.id;
                        return (
                          <tr key={c.id}>
                            <td>
                              <div className="cc-cell-primary">{c.title}</div>
                              <div className="cc-cell-sub">{c.body.slice(0, 68)}</div>
                              <div className="cc-cell-sub mono" style={{ marginTop: 2 }}>
                                {c.audience} · {c.platform} · {c.countryCode}
                                {c.scheduledFor && c.status === "SCHEDULED"
                                  ? ` · Runs ${formatDateTime(c.scheduledFor)}`
                                  : ""}
                              </div>
                            </td>
                            <td className="mono" style={{ fontSize: 12, whiteSpace: "nowrap" }}>
                              {c.status === "SENT" || c.status === "PARTIAL" || c.status === "FAILED"
                                ? `${formatNum(c.deliveredCount ?? 0)} / ${formatNum(c.targetedDevices ?? 0)}`
                                : `${formatNum(c.estimatedRecipients)} est.`}
                            </td>
                            <td>
                              <StatusBadge tone={meta.tone} label={meta.label} />
                            </td>
                            <td className="right" style={{ whiteSpace: "nowrap" }}>
                              {c.status === "SCHEDULED" && canLiveOps ? (
                                <div style={{ display: "inline-flex", gap: 6 }}>
                                  <button
                                    type="button"
                                    className="cc-btn cc-btn-sm cc-btn-primary"
                                    disabled={busy}
                                    onClick={() => void handleSendCampaignNow(c)}
                                  >
                                    Send Now
                                  </button>
                                  <button
                                    type="button"
                                    className="cc-btn cc-btn-sm"
                                    disabled={busy}
                                    onClick={() => void handleCancelCampaign(c)}
                                  >
                                    Cancel
                                  </button>
                                </div>
                              ) : (
                                <span className="cc-cell-sub mono">{formatDateTime(c.sentAt || c.createdAt)}</span>
                              )}
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>
        </div>
      ) : null}

      {tab === "app-control" && appCtrl && savedAppCtrl ? (
        <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
          {/* Dedicated One-Click Live Maintenance Mode Control Card */}
          <div
            className="cc-card"
            style={{
              borderColor: savedAppCtrl.maintenanceMode ? "var(--danger-border)" : "var(--brand-border)",
            }}
          >
            <div className="cc-card-head">
              <div>
                <div style={{ display: "flex", alignItems: "center", gap: 10, flexWrap: "wrap" }}>
                  <h3 className="cc-card-title">Maintenance Mode</h3>
                  <StatusBadge
                    tone={savedAppCtrl.maintenanceMode ? "danger" : "success"}
                    label={
                      savedAppCtrl.maintenanceMode
                        ? "ACTIVE — Blocking New Matches"
                        : "OFF — Accepting Players"
                    }
                  />
                </div>
                <p className="cc-card-sub">
                  {savedAppCtrl.maintenanceMode
                    ? `Players see: "${savedAppCtrl.maintenanceMessage}"`
                    : "Turn on during upgrades to pause online matchmaking, notify connected players, and show a maintenance notice."}
                </p>
              </div>
              {savedAppCtrl.maintenanceMode ? (
                <button
                  type="button"
                  className="cc-btn cc-btn-primary"
                  disabled={!canLiveOps || togglingMaint}
                  onClick={() => openMaintenanceConfirm(false)}
                >
                  End Maintenance Mode
                </button>
              ) : (
                <button
                  type="button"
                  className="cc-btn cc-btn-danger"
                  disabled={!canLiveOps || togglingMaint}
                  onClick={() => openMaintenanceConfirm(true)}
                >
                  Enable Maintenance Mode
                </button>
              )}
            </div>
            <div className="cc-card-body">
              <div className="cc-form-grid-3">
                <div style={{ padding: "10px 12px", borderRadius: 8, background: "var(--bg-subtle)" }}>
                  <div className="cc-label">Connected Players</div>
                  <div className="mono" style={{ fontSize: 18, fontWeight: 700, marginTop: 2 }}>
                    {formatNum(liveTelemetry?.stats.connectedClients ?? serverCtx?.liveClients ?? 0)}
                  </div>
                </div>
                <div style={{ padding: "10px 12px", borderRadius: 8, background: "var(--bg-subtle)" }}>
                  <div className="cc-label">Active Online Tables</div>
                  <div className="mono" style={{ fontSize: 18, fontWeight: 700, marginTop: 2 }}>
                    {formatNum(liveTelemetry?.stats.activeRooms ?? serverCtx?.activeRooms ?? 0)}
                  </div>
                </div>
                <div style={{ padding: "10px 12px", borderRadius: 8, background: "var(--bg-subtle)" }}>
                  <div className="cc-label">Players in Queue</div>
                  <div className="mono" style={{ fontSize: 18, fontWeight: 700, marginTop: 2 }}>
                    {formatNum(liveTelemetry?.stats.queuedPlayers ?? serverCtx?.queuedPlayers ?? 0)}
                  </div>
                </div>
              </div>
              {ctrlUpdatedAt ? (
                <div className="cc-help" style={{ marginTop: 10 }}>
                  Last published: <span className="mono">{formatDateTime(ctrlUpdatedAt)}</span>
                </div>
              ) : null}
            </div>
          </div>

          {/* Version, Announcement Banner & Event Controls Form */}
          <form className="cc-card" onSubmit={handleSaveAppControl}>
            <div className="cc-card-head">
              <div>
                <div style={{ display: "flex", alignItems: "center", gap: 8, flexWrap: "wrap" }}>
                  <h3 className="cc-card-title">App Version, Announcements & Live Events</h3>
                  {isAppCtrlDirty ? <StatusBadge tone="warning" label="Unsaved Changes" /> : null}
                </div>
                <p className="cc-card-sub">
                  Controls startup version checks, lobby announcement banners, and festival coin multipliers.
                </p>
              </div>
              <div style={{ display: "flex", gap: 8 }}>
                {isAppCtrlDirty ? (
                  <button
                    type="button"
                    className="cc-btn"
                    disabled={savingCtrl}
                    onClick={() => setAppCtrl(savedAppCtrl)}
                  >
                    Discard
                  </button>
                ) : null}
                <button
                  type="submit"
                  className="cc-btn cc-btn-primary"
                  disabled={!canLiveOps || savingCtrl}
                >
                  {savingCtrl ? "Saving..." : "Save & Publish"}
                </button>
              </div>
            </div>

            <div className="cc-card-body" style={{ display: "flex", flexDirection: "column", gap: 16 }}>
              <div style={{ display: "flex", gap: 24, flexWrap: "wrap" }}>
                <label className="cc-switch">
                  <input
                    type="checkbox"
                    checked={appCtrl.forceUpdate}
                    disabled={!canLiveOps}
                    onChange={(e) => setAppCtrl({ ...appCtrl, forceUpdate: e.target.checked })}
                  />
                  <span className="cc-switch-track" />
                  <span style={{ fontWeight: 600 }}>Require Update Below Min Build</span>
                </label>
              </div>

              <div className="cc-field">
                <label className="cc-label">Maintenance Notice Shown to Players</label>
                <input
                  className="cc-input"
                  maxLength={240}
                  disabled={!canLiveOps}
                  value={appCtrl.maintenanceMessage}
                  onChange={(e) => setAppCtrl({ ...appCtrl, maintenanceMessage: e.target.value })}
                />
              </div>

              <div className="cc-form-grid-3">
                <div className="cc-field">
                  <label className="cc-label">Min Android Build Code</label>
                  <input
                    type="number"
                    min={1}
                    max={9999}
                    className="cc-input mono"
                    disabled={!canLiveOps}
                    value={appCtrl.minAndroidVersionCode}
                    onChange={(e) =>
                      setAppCtrl({ ...appCtrl, minAndroidVersionCode: Number(e.target.value) || 1 })
                    }
                  />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Min iOS Build Number</label>
                  <input
                    type="number"
                    min={1}
                    max={9999}
                    className="cc-input mono"
                    disabled={!canLiveOps}
                    value={appCtrl.minIosBuildNumber}
                    onChange={(e) =>
                      setAppCtrl({ ...appCtrl, minIosBuildNumber: Number(e.target.value) || 1 })
                    }
                  />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Latest Store Version</label>
                  <input
                    className="cc-input mono"
                    maxLength={24}
                    disabled={!canLiveOps}
                    value={appCtrl.latestVersionName}
                    onChange={(e) => setAppCtrl({ ...appCtrl, latestVersionName: e.target.value })}
                  />
                </div>
              </div>

              <div className="cc-form-grid-2">
                <div className="cc-field">
                  <label className="cc-label">Lobby Announcement Banner (Optional)</label>
                  <input
                    className="cc-input"
                    maxLength={160}
                    placeholder="e.g., Diwali 2X Club Coins Weekend is Live!"
                    disabled={!canLiveOps}
                    value={appCtrl.lobbyAnnouncementBanner}
                    onChange={(e) => setAppCtrl({ ...appCtrl, lobbyAnnouncementBanner: e.target.value })}
                  />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Weekend / Event Coin Multiplier</label>
                  <select
                    className="cc-select"
                    disabled={!canLiveOps}
                    value={appCtrl.eventCoinMultiplier}
                    onChange={(e) => setAppCtrl({ ...appCtrl, eventCoinMultiplier: Number(e.target.value) })}
                  >
                    <option value={1}>1× (Standard)</option>
                    <option value={1.5}>1.5× Event Boost</option>
                    <option value={2}>2× Double Coins Event</option>
                    <option value={3}>3× Mega Festival Event</option>
                  </select>
                </div>
              </div>

              <div className="cc-form-grid-2">
                <div className="cc-field">
                  <label className="cc-label">Google Play Store Link</label>
                  <input
                    type="url"
                    className="cc-input mono"
                    style={{ fontSize: 12 }}
                    disabled={!canLiveOps}
                    value={appCtrl.playStoreUrl}
                    onChange={(e) => setAppCtrl({ ...appCtrl, playStoreUrl: e.target.value })}
                  />
                </div>
                <div className="cc-field">
                  <label className="cc-label">Apple App Store Link</label>
                  <input
                    type="url"
                    className="cc-input mono"
                    style={{ fontSize: 12 }}
                    disabled={!canLiveOps}
                    value={appCtrl.appStoreUrl}
                    onChange={(e) => setAppCtrl({ ...appCtrl, appStoreUrl: e.target.value })}
                  />
                </div>
              </div>
            </div>
          </form>

          {/* Live App Startup Check Verification Card */}
          <div className="cc-card">
            <div className="cc-card-head">
              <div>
                <h3 className="cc-card-title">Live App Startup Check</h3>
                <p className="cc-card-sub">
                  Exact live status returned when Android and iOS players open Carrom Clash right now.
                </p>
              </div>
              <button
                type="button"
                className="cc-btn cc-btn-sm"
                disabled={checkingLive}
                onClick={() => void fetchLiveVersionPreview(true)}
              >
                <IconRefresh size={14} /> {checkingLive ? "Checking..." : "Verify Live Check"}
              </button>
            </div>
            <div className="cc-card-body">
              {liveCheck ? (
                <div className="cc-form-grid-3">
                  <div>
                    <div className="cc-label">Maintenance Status</div>
                    <div style={{ marginTop: 4 }}>
                      <StatusBadge
                        tone={liveCheck.maintenanceMode ? "danger" : "success"}
                        label={liveCheck.maintenanceMode ? "Maintenance ON" : "Game Open"}
                      />
                    </div>
                  </div>
                  <div>
                    <div className="cc-label">Minimum Supported Builds</div>
                    <div className="mono" style={{ marginTop: 4, fontSize: 13 }}>
                      Android {liveCheck.minSupportedVersionCode} · iOS {liveCheck.minSupportedIosBuildNumber} (v{liveCheck.latestVersionName})
                    </div>
                  </div>
                  <div>
                    <div className="cc-label">Lobby Banner & Event Boost</div>
                    <div style={{ marginTop: 4, fontSize: 13 }}>
                      {liveCheck.lobbyAnnouncementBanner ? `"${liveCheck.lobbyAnnouncementBanner}"` : "No banner"}{" "}
                      · <span className="mono">{liveCheck.eventCoinMultiplier ?? 1}× coins</span>
                    </div>
                  </div>
                </div>
              ) : (
                <div className="cc-help">Click Verify Live Check to inspect the current startup response.</div>
              )}
            </div>
          </div>
        </div>
      ) : null}

      {tab === "team-audit" ? (
        <div style={{ display: "flex", flexDirection: "column", gap: 18 }}>
          {isOwner ? (
            <div className="cc-card">
              <div className="cc-card-head">
                <div>
                  <h3 className="cc-card-title">Admin Team & Roles</h3>
                  <p className="cc-card-sub">Owner, Live-Ops, Support, and Moderator access controls</p>
                </div>
                <button
                  type="button"
                  className="cc-btn cc-btn-primary cc-btn-sm"
                  onClick={() => setAddMemberOpen(true)}
                >
                  <IconPlus size={14} /> Add Admin
                </button>
              </div>
              <div className="cc-table-wrap">
                <table className="cc-table">
                  <thead>
                    <tr>
                      <th>Name & Email</th>
                      <th>Role</th>
                      <th>Last Sign-In</th>
                      <th>Status</th>
                      <th className="right">Access</th>
                    </tr>
                  </thead>
                  <tbody>
                    {team.map((m) => (
                      <tr key={m.id}>
                        <td>
                          <div className="cc-cell-primary">{m.displayName}</div>
                          <div className="cc-cell-sub mono">{m.email}</div>
                        </td>
                        <td>
                          <StatusBadge tone="info" label={m.role.replace("_", " ")} />
                        </td>
                        <td className="mono" style={{ fontSize: 12 }}>
                          {formatDateTime(m.lastLoginAt)}
                        </td>
                        <td>
                          <StatusBadge tone={m.active ? "success" : "danger"} label={m.active ? "Active" : "Disabled"} />
                        </td>
                        <td className="right">
                          <div style={{ display: "inline-flex", gap: 6 }}>
                            <button
                              type="button"
                              className="cc-btn cc-btn-sm"
                              onClick={() => {
                                setEditMember(m);
                                setEditRole(m.role);
                                setEditNewPass("");
                                setShowEditPass(false);
                              }}
                            >
                              Edit
                            </button>
                            <button
                              type="button"
                              className="cc-btn cc-btn-sm"
                              onClick={() => void toggleMemberActive(m)}
                            >
                              {m.active ? "Disable" : "Enable"}
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          ) : null}

          <div className="cc-card">
            <div className="cc-toolbar">
              <strong style={{ fontSize: 14 }}>Permanent Activity Log</strong>
              <select
                className="cc-select"
                style={{ width: 170, marginLeft: "auto" }}
                value={auditEntityFilter}
                onChange={(e) => {
                  setAuditEntityFilter(e.target.value);
                  setAuditPage(1);
                }}
              >
                <option value="ALL">All Categories</option>
                <option value="app_control">Maintenance & Updates</option>
                <option value="push_campaign">Push Notifications</option>
                <option value="wallet">Wallet & Coins</option>
                <option value="ban">Bans & Safety</option>
                <option value="admin_team">Admin Team</option>
              </select>
              <div className="cc-search-box">
                <IconSearch size={15} />
                <input
                  className="cc-input"
                  placeholder="Search action, operator, or reason..."
                  value={auditQ}
                  onChange={(e) => {
                    setAuditQ(e.target.value);
                    setAuditPage(1);
                  }}
                />
              </div>
            </div>
            {auditsLoading && !audits ? (
              <SkeletonRows rows={5} cols={5} />
            ) : !audits || audits.items.length === 0 ? (
              <EmptyState
                title="No activity recorded yet"
                description="Every login, maintenance switch, push campaign, coin grant, and ban appears here permanently."
              />
            ) : (
              <>
                <div className="cc-table-wrap">
                  <table className="cc-table">
                    <thead>
                      <tr>
                        <th>Time</th>
                        <th>Operator</th>
                        <th>Action</th>
                        <th>Target</th>
                        <th>Reason</th>
                      </tr>
                    </thead>
                    <tbody>
                      {audits.items.map((a) => (
                        <tr key={a.id}>
                          <td className="mono" style={{ fontSize: 12 }}>
                            {formatDateTime(a.createdAt)}
                          </td>
                          <td>
                            <div className="cc-cell-primary">{a.actorEmail}</div>
                            <div className="cc-cell-sub">{a.actorRole}</div>
                          </td>
                          <td>
                            <StatusBadge tone="neutral" label={a.action} />
                          </td>
                          <td className="mono" style={{ fontSize: 12 }}>
                            {a.entityType}
                            {a.entityId ? ` · ${a.entityId.slice(0, 12)}` : ""}
                          </td>
                          <td>{a.reason ?? "—"}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <PaginationBar
                  page={audits.page}
                  limit={audits.limit}
                  total={audits.total}
                  totalPages={audits.totalPages}
                  onPageChange={setAuditPage}
                />
              </>
            )}
          </div>
        </div>
      ) : null}

      {/* Maintenance Confirmation Modal */}
      {maintModalTarget !== null ? (
        <Modal
          title={maintModalTarget ? "Enable Maintenance Mode" : "End Maintenance Mode"}
          subtitle={
            maintModalTarget
              ? "Online matchmaking, private rooms, and rematches will pause immediately."
              : "Carrom Clash will immediately reopen for all players."
          }
          onClose={() => setMaintModalTarget(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setMaintModalTarget(null)}>
                Cancel
              </button>
              <button
                type="button"
                className={`cc-btn ${maintModalTarget ? "cc-btn-danger" : "cc-btn-primary"}`}
                disabled={togglingMaint}
                onClick={() => void confirmMaintenanceToggle()}
              >
                {togglingMaint
                  ? "Updating..."
                  : maintModalTarget
                    ? "Turn Maintenance ON Now"
                    : "Turn Maintenance OFF Now"}
              </button>
            </>
          }
        >
          {maintModalTarget ? (
            <>
              <div className="cc-field">
                <label className="cc-label">Notice Displayed to Players</label>
                <textarea
                  className="cc-textarea"
                  maxLength={240}
                  value={maintModalMsg}
                  onChange={(e) => setMaintModalMsg(e.target.value)}
                />
              </div>
              <label className="cc-switch">
                <input
                  type="checkbox"
                  checked={maintClearQueues}
                  onChange={(e) => setMaintClearQueues(e.target.checked)}
                />
                <span className="cc-switch-track" />
                <span>Clear players currently waiting in matchmaking queues</span>
              </label>
              <label className="cc-switch">
                <input
                  type="checkbox"
                  checked={maintCloseWaiting}
                  onChange={(e) => setMaintCloseWaiting(e.target.checked)}
                />
                <span className="cc-switch-track" />
                <span>Close unstarted private waiting rooms (active matches finish safely)</span>
              </label>
            </>
          ) : (
            <div className="cc-alert cc-alert-success">
              Connected players will be notified immediately and online tables will reopen right away.
            </div>
          )}
        </Modal>
      ) : null}

      {/* Add Admin Member Modal */}
      {addMemberOpen ? (
        <Modal
          title="Add Admin Team Member"
          subtitle="Password must be at least 10 characters."
          onClose={() => setAddMemberOpen(false)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setAddMemberOpen(false)}>
                Cancel
              </button>
              <button
                type="button"
                className="cc-btn cc-btn-primary"
                disabled={mSaving || !mEmail.trim() || !mName.trim() || mPass.length < 10}
                onClick={handleAddMember}
              >
                {mSaving ? "Creating..." : "Create Admin"}
              </button>
            </>
          }
        >
          <div className="cc-field">
            <label className="cc-label">Full Name</label>
            <input className="cc-input" value={mName} onChange={(e) => setMName(e.target.value)} />
          </div>
          <div className="cc-form-grid-2">
            <div className="cc-field">
              <label className="cc-label">Work Email</label>
              <input type="email" className="cc-input" value={mEmail} onChange={(e) => setMEmail(e.target.value)} />
            </div>
            <div className="cc-field">
              <label className="cc-label">Role</label>
              <select className="cc-select" value={mRole} onChange={(e) => setMRole(e.target.value as AdminRole)}>
                <option value="SUPPORT">Support (Players & Wallet)</option>
                <option value="LIVE_OPS">Live-Ops (Clubs, Rewards, Ads)</option>
                <option value="MODERATOR">Moderator (Bans, Chat, Audio)</option>
                <option value="OWNER">Owner (Full Access)</option>
              </select>
            </div>
          </div>
          <div className="cc-field">
            <label className="cc-label">Temporary Password (min 10 chars)</label>
            <div className="cc-password-wrap">
              <input
                type={showMPass ? "text" : "password"}
                className="cc-input"
                value={mPass}
                onChange={(e) => setMPass(e.target.value)}
              />
              <button
                type="button"
                className="cc-password-toggle"
                onClick={() => setShowMPass((v) => !v)}
                aria-label={showMPass ? "Hide password" : "Show password"}
                aria-pressed={showMPass}
              >
                {showMPass ? <IconEyeOff size={15} /> : <IconEye size={15} />}
              </button>
            </div>
          </div>
        </Modal>
      ) : null}

      {/* Edit Admin Role / Reset Password Modal */}
      {editMember ? (
        <Modal
          title={`Manage ${editMember.displayName}`}
          subtitle={editMember.email}
          onClose={() => setEditMember(null)}
          footer={
            <>
              <button type="button" className="cc-btn" onClick={() => setEditMember(null)}>
                Cancel
              </button>
              <button
                type="button"
                className="cc-btn cc-btn-primary"
                disabled={editSaving || (editNewPass.length > 0 && editNewPass.length < 10)}
                onClick={() => void handleUpdateMember()}
              >
                {editSaving ? "Saving..." : "Save Changes"}
              </button>
            </>
          }
        >
          <div className="cc-field">
            <label className="cc-label">Role</label>
            <select
              className="cc-select"
              value={editRole}
              onChange={(e) => setEditRole(e.target.value as AdminRole)}
            >
              <option value="SUPPORT">Support (Players & Wallet)</option>
              <option value="LIVE_OPS">Live-Ops (Clubs, Rewards, Ads)</option>
              <option value="MODERATOR">Moderator (Bans, Chat, Audio)</option>
              <option value="OWNER">Owner (Full Access)</option>
            </select>
          </div>
          <div className="cc-field">
            <label className="cc-label">Reset Password (optional, min 10 chars)</label>
            <div className="cc-password-wrap">
              <input
                type={showEditPass ? "text" : "password"}
                className="cc-input"
                placeholder="Leave blank to keep current password"
                value={editNewPass}
                onChange={(e) => setEditNewPass(e.target.value)}
              />
              <button
                type="button"
                className="cc-password-toggle"
                onClick={() => setShowEditPass((v) => !v)}
                aria-label={showEditPass ? "Hide password" : "Show password"}
                aria-pressed={showEditPass}
              >
                {showEditPass ? <IconEyeOff size={15} /> : <IconEye size={15} />}
              </button>
            </div>
          </div>
        </Modal>
      ) : null}
    </>
  );
};
