const API_BASE = ((import.meta as unknown as { env?: Record<string, string> }).env?.VITE_CARROM_API_URL || "").replace(
  /\/+$/,
  ""
);

const TOKEN_STORAGE_KEY = "carrom_admin_token_v1";

export class AdminRequestError extends Error {
  constructor(
    message: string,
    public readonly statusCode: number,
    public readonly code?: string,
    public readonly retryAfterSec?: number
  ) {
    super(message);
  }
}

let onUnauthorizedHandler: (() => void) | null = null;
export function setUnauthorizedHandler(fn: (() => void) | null) {
  onUnauthorizedHandler = fn;
}

export function getStoredToken(): string {
  try {
    return sessionStorage.getItem(TOKEN_STORAGE_KEY) || "";
  } catch {
    return "";
  }
}

export function buildAdminWebSocketUrl(): string {
  const token = getStoredToken();
  let wsBase: string;
  if (API_BASE) {
    wsBase = API_BASE.replace(/^http:/i, "ws:").replace(/^https:/i, "wss:");
  } else {
    const proto = window.location.protocol === "https:" ? "wss:" : "ws:";
    wsBase = `${proto}//${window.location.host}`;
  }
  const query = token ? `?token=${encodeURIComponent(token)}` : "";
  return `${wsBase}/v1/ws/admin${query}`;
}

export function setStoredToken(token: string) {
  try {
    if (token) sessionStorage.setItem(TOKEN_STORAGE_KEY, token);
    else sessionStorage.removeItem(TOKEN_STORAGE_KEY);
  } catch {
    // ignore storage errors
  }
}

function readCsrfCookie(): string {
  if (typeof document === "undefined") return "";
  for (const part of document.cookie.split(";")) {
    const idx = part.indexOf("=");
    if (idx <= 0) continue;
    const k = part.slice(0, idx).trim();
    if (k === "carrom_admin_csrf") {
      try {
        return decodeURIComponent(part.slice(idx + 1).trim());
      } catch {
        return part.slice(idx + 1).trim();
      }
    }
  }
  return "";
}

export async function adminRequest<T>(
  path: string,
  options: {
    method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
    body?: unknown;
    signal?: AbortSignal;
    skipAuthRedirect?: boolean;
  } = {}
): Promise<T> {
  const method = options.method ?? "GET";
  const headers: Record<string, string> = {
    Accept: "application/json",
  };
  if (options.body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  const csrf = readCsrfCookie();
  if (csrf && method !== "GET") {
    headers["X-CSRF-Token"] = csrf;
  }

  const token = getStoredToken();
  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const res = await fetch(`${API_BASE}${path}`, {
    method,
    headers,
    credentials: "include",
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
    signal: options.signal,
  });

  const text = await res.text();
  let json: Record<string, unknown> | null = null;
  try {
    json = text ? (JSON.parse(text) as Record<string, unknown>) : null;
  } catch {
    json = null;
  }

  if (!res.ok) {
    if (res.status === 401 && !options.skipAuthRedirect) {
      setStoredToken("");
      onUnauthorizedHandler?.();
    }
    const msg =
      typeof json?.message === "string"
        ? json.message
        : res.status === 429
          ? "Too many requests. Please wait a moment and try again."
          : "Unable to complete request. Please try again.";
    throw new AdminRequestError(
      msg,
      res.status,
      typeof json?.code === "string" ? json.code : undefined,
      typeof json?.retryAfterSec === "number" ? json.retryAfterSec : undefined
    );
  }

  return json as T;
}

export function formatNum(n: number | null | undefined): string {
  return new Intl.NumberFormat("en-US").format(Math.round(Number(n ?? 0)));
}

export function formatRelativeTime(iso: string | null | undefined, nowMs: number = Date.now()): string {
  if (!iso) return "—";
  const ts = Date.parse(iso);
  if (Number.isNaN(ts)) return "—";
  const diffSec = Math.max(0, Math.floor((nowMs - ts) / 1000));
  if (diffSec < 5) return "Just now";
  if (diffSec < 60) return `${diffSec}s ago`;
  if (diffSec < 3600) {
    const m = Math.floor(diffSec / 60);
    const s = diffSec % 60;
    return `${m}m ${String(s).padStart(2, "0")}s ago`;
  }
  if (diffSec < 86400) {
    const h = Math.floor(diffSec / 3600);
    const m = Math.floor((diffSec % 3600) / 60);
    return m > 0 ? `${h}h ${m}m ago` : `${h}h ago`;
  }
  const days = Math.floor(diffSec / 86400);
  if (days < 7) {
    const h = Math.floor((diffSec % 86400) / 3600);
    return h > 0 ? `${days}d ${h}h ago` : `${days}d ago`;
  }
  return new Date(ts).toLocaleDateString("en-US", { month: "short", day: "numeric", year: "numeric" });
}

export function formatDateTime(iso: string | null | undefined, includeSeconds = true): string {
  if (!iso) return "—";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "—";
  const now = new Date();
  const isToday =
    d.getFullYear() === now.getFullYear() &&
    d.getMonth() === now.getMonth() &&
    d.getDate() === now.getDate();
  const timeStr = d.toLocaleTimeString("en-US", {
    hour: "2-digit",
    minute: "2-digit",
    ...(includeSeconds ? { second: "2-digit" } : {}),
    hour12: true,
  });
  if (isToday) return `Today, ${timeStr}`;
  const dateStr = d.toLocaleDateString("en-US", {
    month: "short",
    day: "numeric",
    ...(d.getFullYear() !== now.getFullYear() ? { year: "numeric" } : {}),
  });
  return `${dateStr}, ${timeStr}`;
}

export function formatClockTime(nowMs: number): string {
  return new Date(nowMs).toLocaleTimeString("en-US", {
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
    hour12: true,
  });
}

export function formatDurationSec(totalSec: number): string {
  const s = Math.max(0, Math.floor(totalSec));
  const hrs = Math.floor(s / 3600);
  const mins = Math.floor((s % 3600) / 60);
  const secs = s % 60;
  if (hrs > 0) return `${hrs}h ${String(mins).padStart(2, "0")}m ${String(secs).padStart(2, "0")}s`;
  if (mins > 0) return `${mins}m ${String(secs).padStart(2, "0")}s`;
  return `${secs}s`;
}
