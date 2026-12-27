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

export function formatRelativeTime(iso: string | null | undefined): string {
  if (!iso) return "—";
  const diffSec = Math.floor((Date.now() - Date.parse(iso)) / 1000);
  if (!Number.isFinite(diffSec)) return "—";
  if (diffSec < 60) return "just now";
  if (diffSec < 3600) return `${Math.floor(diffSec / 60)}m ago`;
  if (diffSec < 86400) return `${Math.floor(diffSec / 3600)}h ago`;
  return new Date(iso).toLocaleDateString("en-US", { month: "short", day: "numeric", year: "numeric" });
}

export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return "—";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "—";
  return d.toLocaleString("en-US", {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}
