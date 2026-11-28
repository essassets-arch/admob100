const TOKEN_KEY = "ess_super_admin_jwt";

export interface AdminUser {
  id: string;
  email: string;
  displayName: string;
  role: "SUPER_ADMIN" | "LIVE_OPS" | "FINANCE" | "RISK" | "SUPPORT";
  allowedGameIds: string[];
}

export function getStoredToken(): string | null {
  return sessionStorage.getItem(TOKEN_KEY);
}

export function setStoredToken(tok: string | null): void {
  if (tok) sessionStorage.setItem(TOKEN_KEY, tok);
  else sessionStorage.removeItem(TOKEN_KEY);
}

export async function apiFetch<T>(url: string, opts: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(opts.headers as Record<string, string> | undefined),
  };
  if (token) headers.Authorization = `Bearer ${token}`;

  const res = await fetch(url, { ...opts, headers });
  const text = await res.text();
  let json: unknown = {};
  try {
    json = text ? JSON.parse(text) : {};
  } catch {
    json = { message: text };
  }
  if (!res.ok) {
    const errObj = json as { message?: string; code?: string };
    throw new Error(errObj.message || errObj.code || `HTTP ${res.status}`);
  }
  return json as T;
}
