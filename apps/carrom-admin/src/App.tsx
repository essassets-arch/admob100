import React, { useCallback, useEffect, useState } from "react";
import { adminRequest, formatClockTime, setStoredToken, setUnauthorizedHandler } from "./api";
import {
  CarromLogoMark,
  IconAds,
  IconArmory,
  IconClubs,
  IconDashboard,
  IconLive,
  IconLogout,
  IconMatches,
  IconMenu,
  IconPlayers,
  IconRefresh,
  IconRewards,
  IconSearch,
  IconSettings,
  IconShield,
  IconTarget,
  IconWallet,
} from "./components/Icons";
import { Modal, ToastStack, type ToastItem } from "./components/UiPrimitives";
import { useAdminLiveSocket } from "./hooks/useAdminLiveSocket";
import { useLiveClock } from "./hooks/useLiveClock";
import { AdsControlPage } from "./pages/AdsControlPage";
import { ArmoryPage } from "./pages/ArmoryPage";
import { ClubsRulesPage } from "./pages/ClubsRulesPage";
import { DashboardPage } from "./pages/DashboardPage";
import { LiveTablesPage } from "./pages/LiveTablesPage";
import { LoginPage } from "./pages/LoginPage";
import { MatchesPage } from "./pages/MatchesPage";
import { ModerationPage } from "./pages/ModerationPage";
import { PlayersPage } from "./pages/PlayersPage";
import { RewardsPage } from "./pages/RewardsPage";
import { SystemPage } from "./pages/SystemPage";
import { TrickShotsPage } from "./pages/TrickShotsPage";
import { WalletPage } from "./pages/WalletPage";
import type { AdminSessionUser, DashboardPayload, NavPageId, Paginated, PlayerRow } from "./types";

interface NavItemDef {
  id: NavPageId;
  label: string;
  group: "Core" | "Players & Economy" | "Content & Ads" | "Safety & System";
  icon: React.FC<{ size?: number }>;
}

const NAV_ITEMS: NavItemDef[] = [
  { id: "dashboard", label: "Dashboard", group: "Core", icon: IconDashboard },
  { id: "live-tables", label: "Live Tables", group: "Core", icon: IconLive },
  { id: "matches", label: "Match History", group: "Core", icon: IconMatches },
  { id: "players", label: "Players", group: "Players & Economy", icon: IconPlayers },
  { id: "wallet", label: "Wallet & Coins", group: "Players & Economy", icon: IconWallet },
  { id: "clubs-rules", label: "Clubs & Rules", group: "Content & Ads", icon: IconClubs },
  { id: "armory", label: "Armory", group: "Content & Ads", icon: IconArmory },
  { id: "trick-shots", label: "Trick Shots", group: "Content & Ads", icon: IconTarget },
  { id: "rewards", label: "Daily Rewards", group: "Content & Ads", icon: IconRewards },
  { id: "ads", label: "Ads Control", group: "Content & Ads", icon: IconAds },
  { id: "moderation", label: "Moderation & Audio", group: "Safety & System", icon: IconShield },
  { id: "system", label: "Push & System", group: "Safety & System", icon: IconSettings },
];

const NAV_GROUPS = ["Core", "Players & Economy", "Content & Ads", "Safety & System"] as const;

function readInitialUrlState(): {
  page: NavPageId;
  playerId: string | null;
  subTab: string;
  statusFilter: string;
  flaggedOnly: boolean;
  opponentFilter: "all" | "human" | "bot";
} {
  const sp = new URLSearchParams(window.location.search);
  const rawPage = sp.get("page") as NavPageId | null;
  const page: NavPageId = NAV_ITEMS.some((i) => i.id === rawPage) ? (rawPage as NavPageId) : "dashboard";
  const rawOpp = sp.get("opponent");
  const opponentFilter: "all" | "human" | "bot" = rawOpp === "human" || rawOpp === "bot" ? rawOpp : "all";
  return {
    page,
    playerId: sp.get("player"),
    subTab: sp.get("tab") || "",
    statusFilter: sp.get("status") || "ALL",
    flaggedOnly: sp.get("flaggedOnly") === "true",
    opponentFilter,
  };
}

export const App: React.FC = () => {
  const [admin, setAdmin] = useState<AdminSessionUser | null>(null);
  const [checkingAuth, setCheckingAuth] = useState(true);
  const [authNotice, setAuthNotice] = useState("");

  const init = readInitialUrlState();
  const [page, setPage] = useState<NavPageId>(init.page);
  const [selectedPlayerId, setSelectedPlayerId] = useState<string | null>(init.playerId);
  const [subTab, setSubTab] = useState(init.subTab);
  const [statusFilter, setStatusFilter] = useState(init.statusFilter);
  const [flaggedOnly, setFlaggedOnly] = useState(init.flaggedOnly);
  const [opponentFilter, setOpponentFilter] = useState<"all" | "human" | "bot">(init.opponentFilter);

  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [refreshSignal, setRefreshSignal] = useState(0);
  const [toasts, setToasts] = useState<ToastItem[]>([]);
  const [attentionBadge, setAttentionBadge] = useState(0);
  const [maintenanceActive, setMaintenanceActive] = useState(false);

  const live = useAdminLiveSocket({
    enabled: Boolean(admin),
    onMaintenanceMode: setMaintenanceActive,
    onAttentionCount: setAttentionBadge,
  });
  const nowMs = useLiveClock(1000);

  // Ctrl+K Quick Jump Command Palette
  const [cmdOpen, setCmdOpen] = useState(false);
  const [cmdQuery, setCmdQuery] = useState("");
  const [cmdPlayers, setCmdPlayers] = useState<PlayerRow[]>([]);

  const pushToast = useCallback((kind: "success" | "error" | "info", message: string) => {
    const id = `${Date.now()}_${Math.random().toString(36).slice(2, 6)}`;
    setToasts((prev) => [...prev, { id, kind, message }]);
    setTimeout(() => {
      setToasts((prev) => prev.filter((t) => t.id !== id));
    }, 4000);
  }, []);

  const syncUrl = useCallback(
    (nextPage: NavPageId, nextPlayer: string | null, extra?: Record<string, string>) => {
      const sp = new URLSearchParams();
      sp.set("page", nextPage);
      if (nextPlayer) sp.set("player", nextPlayer);
      if (extra) {
        for (const [k, v] of Object.entries(extra)) {
          if (v) sp.set(k, v);
        }
      }
      window.history.replaceState(null, "", `?${sp.toString()}`);
    },
    []
  );

  const navigate = useCallback(
    (nextPage: NavPageId, query?: Record<string, string>) => {
      setPage(nextPage);
      const nextPlayer = query?.player ?? null;
      setSelectedPlayerId(nextPlayer);
      setSubTab(query?.tab ?? "");
      setStatusFilter(query?.status ?? "ALL");
      setFlaggedOnly(query?.flaggedOnly === "true");
      setOpponentFilter(
        query?.opponent === "human" || query?.opponent === "bot" ? query.opponent : "all"
      );
      setMobileMenuOpen(false);
      syncUrl(nextPage, nextPlayer, query);
    },
    [syncUrl]
  );

  const openPlayer = useCallback(
    (userId: string) => {
      navigate("players", { player: userId });
    },
    [navigate]
  );

  // Restore session on mount
  useEffect(() => {
    setUnauthorizedHandler(() => {
      setAdmin(null);
      setAuthNotice("Your session expired. Please sign in again.");
    });
    void adminRequest<{ authenticated: boolean; admin: AdminSessionUser | null }>("/v1/admin/auth/session", {
      skipAuthRedirect: true,
    })
      .then((res) => setAdmin(res.authenticated ? res.admin : null))
      .catch(() => setAdmin(null))
      .finally(() => setCheckingAuth(false));
    return () => setUnauthorizedHandler(null);
  }, []);

  // Poll lightweight badge counts for Moderation attention dot & global Maintenance indicator
  useEffect(() => {
    if (!admin) return;
    void adminRequest<DashboardPayload>("/v1/admin/dashboard?range=7d")
      .then((d) => {
        setAttentionBadge(d.attention.openChatReports + d.attention.pendingVoiceClips);
        setMaintenanceActive(Boolean(d.attention.maintenanceMode));
      })
      .catch(() => undefined);
  }, [admin, refreshSignal]);

  // Ctrl+K shortcut
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        setCmdOpen((v) => !v);
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  // Live player search inside Ctrl+K
  useEffect(() => {
    if (!cmdOpen || !admin || cmdQuery.trim().length < 2) {
      setCmdPlayers([]);
      return;
    }
    const t = setTimeout(() => {
      void adminRequest<Paginated<PlayerRow>>(
        `/v1/admin/players?q=${encodeURIComponent(cmdQuery.trim())}&limit=5`
      )
        .then((res) => setCmdPlayers(res.items))
        .catch(() => setCmdPlayers([]));
    }, 220);
    return () => clearTimeout(t);
  }, [cmdOpen, admin, cmdQuery]);

  async function handleLogout() {
    try {
      await adminRequest("/v1/admin/auth/logout", { method: "POST" });
    } catch {
      // ignore
    }
    setStoredToken("");
    setAdmin(null);
    setAuthNotice("You have been signed out.");
  }

  if (checkingAuth) {
    return (
      <div style={{ minHeight: "100vh", display: "grid", placeItems: "center", background: "var(--bg-canvas)" }}>
        <div style={{ textAlign: "center" }}>
          <div className="cc-brand-mark" style={{ width: 46, height: 46, margin: "0 auto 12px" }}>
            <CarromLogoMark size={26} />
          </div>
          <div style={{ color: "var(--text-secondary)", fontWeight: 500 }}>Loading Carrom Clash Admin...</div>
        </div>
      </div>
    );
  }

  if (!admin) {
    return (
      <LoginPage
        notice={authNotice}
        onSuccess={(user) => {
          setAuthNotice("");
          setAdmin(user);
        }}
      />
    );
  }

  const currentNav = NAV_ITEMS.find((i) => i.id === page) ?? NAV_ITEMS[0];
  const filteredPages = NAV_ITEMS.filter(
    (i) => !cmdQuery.trim() || i.label.toLowerCase().includes(cmdQuery.trim().toLowerCase())
  );

  return (
    <div className="cc-shell">
      {mobileMenuOpen ? (
        <div className="cc-mobile-backdrop" onClick={() => setMobileMenuOpen(false)} />
      ) : null}

      <aside className={`cc-sidebar ${mobileMenuOpen ? "mobile-open" : ""}`} aria-label="Primary navigation">
        <div className="cc-brand">
          <div className="cc-brand-left">
            <div className="cc-brand-mark">
              <CarromLogoMark size={19} />
            </div>
            <div style={{ minWidth: 0 }}>
              <div className="cc-brand-name">Carrom Clash</div>
              <div className="cc-brand-sub">Admin Console</div>
            </div>
          </div>
        </div>

        <nav className="cc-rail-scroll">
          {NAV_GROUPS.map((group) => (
            <div key={group}>
              <div className="cc-nav-group-label">{group}</div>
              <div className="cc-nav-list">
                {NAV_ITEMS.filter((i) => i.group === group).map((item) => {
                  const Icon = item.icon;
                  const active = page === item.id;
                  return (
                    <button
                      key={item.id}
                      type="button"
                      className={`cc-nav-item ${active ? "active" : ""}`}
                      onClick={() => navigate(item.id)}
                    >
                      <Icon size={16} />
                      <span>{item.label}</span>
                      {item.id === "moderation" && attentionBadge > 0 ? (
                        <span className="cc-nav-badge">{attentionBadge}</span>
                      ) : null}
                    </button>
                  );
                })}
              </div>
            </div>
          ))}
        </nav>

        <div className="cc-rail-footer">
          <div className="cc-user-chip">
            <div className="cc-avatar-circle">{admin.displayName.charAt(0).toUpperCase()}</div>
            <div style={{ minWidth: 0 }}>
              <div className="cc-user-name">{admin.displayName}</div>
              <div className="cc-user-role">{admin.role.replace("_", " ")}</div>
            </div>
          </div>
          <button
            type="button"
            className="cc-icon-btn"
            style={{ color: "#c2b4a2" }}
            onClick={handleLogout}
            title="Sign out"
            aria-label="Sign out"
          >
            <IconLogout size={16} />
          </button>
        </div>
      </aside>

      <div className="cc-main-col">
        <header className="cc-topbar">
          <div className="cc-topbar-left">
            <button
              type="button"
              className="cc-icon-btn cc-mobile-menu-btn"
              onClick={() => setMobileMenuOpen((v) => !v)}
              aria-label="Toggle navigation menu"
            >
              <IconMenu size={19} />
            </button>
            <div style={{ minWidth: 0 }}>
              <div className="cc-breadcrumbs">
                <span>{currentNav.group}</span>
                <span>/</span>
                <span>{selectedPlayerId ? "Player Profile" : currentNav.label}</span>
              </div>
              <h1 className="cc-page-title">{selectedPlayerId ? "Player 360° Profile" : currentNav.label}</h1>
            </div>
          </div>

          <div className="cc-topbar-right">
            <button
              type="button"
              className="cc-cmd-trigger"
              onClick={() => {
                setCmdQuery("");
                setCmdOpen(true);
              }}
            >
              <IconSearch size={14} />
              <span className="cc-cmd-label">Quick jump or find player...</span>
              <span className="cc-kbd">Ctrl K</span>
            </button>
            <span className="cc-live-clock" title="Current local time">
              {formatClockTime(nowMs)}
            </span>
            <span
              className={`cc-live-pill ${live.status}`}
              title={
                live.status === "live"
                  ? "Real-time updates active"
                  : live.status === "reconnecting"
                    ? "Reconnecting to real-time updates..."
                    : "Real-time updates paused"
              }
            >
              <span className="cc-live-dot" />
              {live.status === "live"
                ? "Live"
                : live.status === "reconnecting"
                  ? "Reconnecting"
                  : live.status === "connecting"
                    ? "Connecting"
                    : "Offline"}
            </span>
            <button
              type="button"
              className="cc-btn cc-btn-sm"
              onClick={() => {
                setRefreshSignal((s) => s + 1);
                live.requestSnapshot();
              }}
              title="Refresh current view"
            >
              <IconRefresh size={14} /> <span className="cc-refresh-label">Refresh</span>
            </button>
          </div>
        </header>

        {maintenanceActive ? (
          <div className="cc-maint-banner" role="status">
            <span>
              <strong>Maintenance Mode is Active</strong> — Online matchmaking and new tables are paused for players.
            </span>
            <button
              type="button"
              className="cc-maint-banner-btn"
              onClick={() => navigate("system", { tab: "app-control" })}
            >
              Manage Maintenance
            </button>
          </div>
        ) : null}

        <main className="cc-content">
          {page === "dashboard" ? (
            <DashboardPage
              refreshSignal={refreshSignal + live.signals.dashboard}
              liveTelemetry={live.liveTelemetry}
              onNavigate={navigate}
            />
          ) : null}
          {page === "live-tables" ? (
            <LiveTablesPage
              role={admin.role}
              initialOpponent={opponentFilter}
              onOpponentChange={(opp) => {
                setOpponentFilter(opp);
                syncUrl("live-tables", null, opp === "all" ? undefined : { opponent: opp });
              }}
              refreshSignal={refreshSignal}
              liveTelemetry={live.liveTelemetry}
              wsLive={live.status === "live"}
              onToast={pushToast}
              onOpenPlayer={openPlayer}
            />
          ) : null}
          {page === "matches" ? (
            <MatchesPage
              role={admin.role}
              initialFlaggedOnly={flaggedOnly}
              refreshSignal={refreshSignal + live.signals.matches}
              onToast={pushToast}
              onOpenPlayer={openPlayer}
            />
          ) : null}
          {page === "players" ? (
            <PlayersPage
              role={admin.role}
              selectedPlayerId={selectedPlayerId}
              initialStatus={statusFilter}
              refreshSignal={refreshSignal + live.signals.players}
              onlineUserIds={live.liveTelemetry?.onlineUserIds}
              onSelectPlayer={(id) => {
                setSelectedPlayerId(id);
                syncUrl("players", id);
              }}
              onNavigate={navigate}
              onToast={pushToast}
            />
          ) : null}
          {page === "wallet" ? (
            <WalletPage refreshSignal={refreshSignal + live.signals.wallet} onOpenPlayer={openPlayer} />
          ) : null}
          {page === "clubs-rules" ? (
            <ClubsRulesPage
              role={admin.role}
              refreshSignal={refreshSignal + live.signals.config}
              liveTelemetry={live.liveTelemetry}
              onToast={pushToast}
            />
          ) : null}
          {page === "armory" ? (
            <ArmoryPage
              role={admin.role}
              refreshSignal={refreshSignal + live.signals.config}
              onToast={pushToast}
            />
          ) : null}
          {page === "trick-shots" ? (
            <TrickShotsPage
              role={admin.role}
              refreshSignal={refreshSignal + live.signals.config}
              onToast={pushToast}
            />
          ) : null}
          {page === "rewards" ? (
            <RewardsPage
              role={admin.role}
              refreshSignal={refreshSignal + live.signals.config}
              onToast={pushToast}
            />
          ) : null}
          {page === "ads" ? (
            <AdsControlPage
              role={admin.role}
              initialTab={subTab}
              refreshSignal={refreshSignal + live.signals.config}
              onToast={pushToast}
              onOpenPlayer={openPlayer}
            />
          ) : null}
          {page === "moderation" ? (
            <ModerationPage
              role={admin.role}
              initialTab={subTab}
              refreshSignal={refreshSignal + live.signals.moderation}
              onToast={pushToast}
              onOpenPlayer={openPlayer}
            />
          ) : null}
          {page === "system" ? (
            <SystemPage
              role={admin.role}
              initialTab={subTab}
              refreshSignal={refreshSignal}
              liveTelemetry={live.liveTelemetry}
              pushLiveSignal={live.signals.push}
              auditLiveSignal={live.signals.audit}
              maintenanceLiveSignal={live.signals.maintenance}
              onToast={pushToast}
              onMaintenanceChange={setMaintenanceActive}
            />
          ) : null}
        </main>
      </div>

      {cmdOpen ? (
        <Modal
          title="Quick Jump"
          subtitle="Jump straight to any admin page or search a player by name."
          onClose={() => setCmdOpen(false)}
        >
          <input
            autoFocus
            className="cc-input"
            placeholder="Type a page name or player name..."
            value={cmdQuery}
            onChange={(e) => setCmdQuery(e.target.value)}
          />
          {cmdPlayers.length > 0 ? (
            <div>
              <div className="cc-label" style={{ marginBottom: 6 }}>Matching Players</div>
              <div style={{ display: "flex", flexDirection: "column", gap: 4 }}>
                {cmdPlayers.map((p) => (
                  <button
                    key={p.userId}
                    type="button"
                    className="cc-btn"
                    style={{ justifyContent: "space-between", width: "100%" }}
                    onClick={() => {
                      setCmdOpen(false);
                      openPlayer(p.userId);
                    }}
                  >
                    <span>{p.displayName}</span>
                    <span className="mono" style={{ fontSize: 12, color: "var(--text-muted)" }}>
                      Lv.{p.playerLevel} · {p.eloRating} ELO
                    </span>
                  </button>
                ))}
              </div>
            </div>
          ) : null}
          <div>
            <div className="cc-label" style={{ marginBottom: 6 }}>Pages</div>
            <div style={{ display: "flex", flexDirection: "column", gap: 4, maxHeight: 260, overflowY: "auto" }}>
              {filteredPages.map((item) => (
                <button
                  key={item.id}
                  type="button"
                  className="cc-btn"
                  style={{ justifyContent: "space-between", width: "100%" }}
                  onClick={() => {
                    setCmdOpen(false);
                    navigate(item.id);
                  }}
                >
                  <span>{item.label}</span>
                  <span style={{ fontSize: 11.5, color: "var(--text-muted)" }}>{item.group}</span>
                </button>
              ))}
            </div>
          </div>
        </Modal>
      ) : null}

      <ToastStack toasts={toasts} onDismiss={(id) => setToasts((prev) => prev.filter((t) => t.id !== id))} />
    </div>
  );
};
