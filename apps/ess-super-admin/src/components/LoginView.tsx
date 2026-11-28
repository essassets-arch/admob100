import React, { useState } from "react";
import { apiFetch, setStoredToken, type AdminUser } from "../api";

interface Props {
  onSignedIn: (admin: AdminUser) => void;
}

export const LoginView: React.FC<Props> = ({ onSignedIn }) => {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPw, setShowPw] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    if (!email.trim() || !password) {
      setError("Enter both your studio admin email and password.");
      return;
    }
    setLoading(true);
    try {
      const res = await apiFetch<{ accessToken: string; admin: AdminUser }>("/v1/admin/login", {
        method: "POST",
        body: JSON.stringify({ email: email.trim(), password }),
      });
      setStoredToken(res.accessToken);
      onSignedIn(res.admin);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Authentication failed.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="login-shell">
      <form className="login-card" onSubmit={handleSubmit} noValidate>
        <div className="login-brand">
          <div className="brand-mark">ESS</div>
          <div>
            <h1 style={{ fontSize: 22, fontWeight: 900 }}>ESS Command OS</h1>
            <div style={{ fontSize: 12, color: "var(--ink-muted)", fontWeight: 600 }}>
              AWS Master Super Admin · 1 to 100+ Games
            </div>
          </div>
        </div>

        <p style={{ fontSize: 13, color: "var(--ink-muted)", lineHeight: 1.5, marginBottom: 8 }}>
          Sign in with your scoped Emperor Smart Solutions RBAC account to manage Live Game Bibles, Policy-Safe AdMob,
          Global Audio/Meme Approvals, and Double-Entry Economy Ledgers.
        </p>

        <label className="field-label" htmlFor="admin-email">Studio Email</label>
        <input
          id="admin-email"
          className="input"
          type="email"
          autoComplete="username"
          placeholder="founder@emperorsmartsolutions.com"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          disabled={loading}
          required
        />

        <label className="field-label" htmlFor="admin-password">Password</label>
        <div className="password-wrap">
          <input
            id="admin-password"
            className="input"
            type={showPw ? "text" : "password"}
            autoComplete="current-password"
            placeholder="Enter password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            disabled={loading}
            required
          />
          <button
            type="button"
            className="pw-toggle"
            aria-label={showPw ? "Hide password" : "Show password"}
            onClick={() => setShowPw((s) => !s)}
          >
            {showPw ? "Hide" : "Show"}
          </button>
        </div>

        {error && (
          <div
            role="alert"
            style={{
              marginTop: 12,
              padding: "9px 12px",
              borderRadius: 10,
              background: "var(--crimson-soft)",
              color: "#991B1B",
              fontSize: 12,
              fontWeight: 700,
            }}
          >
            {error}
          </div>
        )}

        <button
          type="submit"
          className="btn btn-primary"
          disabled={loading}
          style={{ width: "100%", marginTop: 18, padding: "12px 16px", fontSize: 14 }}
        >
          {loading ? "Signing In..." : "Sign In to Command OS"}
        </button>

        <div style={{ marginTop: 16, fontSize: 12, color: "var(--ink-muted)", display: "flex", justifyContent: "space-between" }}>
          <span>Protected by Scoped RBAC &amp; Audit Logs</span>
          <span className="font-mono">ap-south-1</span>
        </div>
      </form>
    </div>
  );
};
