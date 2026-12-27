import React, { useState } from "react";
import { adminRequest, AdminRequestError, setStoredToken } from "../api";
import { CarromLogoMark, IconEye, IconEyeOff } from "../components/Icons";
import type { AdminSessionUser } from "../types";

interface LoginPageProps {
  notice?: string;
  onSuccess: (admin: AdminSessionUser) => void;
}

export const LoginPage: React.FC<LoginPageProps> = ({ notice, onSuccess }) => {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [rememberMe, setRememberMe] = useState(true);
  const [showPassword, setShowPassword] = useState(false);
  const [capsLockOn, setCapsLockOn] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMsg, setErrorMsg] = useState("");

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setErrorMsg("");
    const cleanEmail = email.trim();
    if (!cleanEmail || !cleanEmail.includes("@")) {
      setErrorMsg("Please enter a valid work email address.");
      return;
    }
    if (password.length < 6) {
      setErrorMsg("Please enter your password.");
      return;
    }

    setSubmitting(true);
    try {
      const res = await adminRequest<{ admin: AdminSessionUser; accessToken?: string }>("/v1/admin/auth/login", {
        method: "POST",
        body: { email: cleanEmail, password, rememberMe },
        skipAuthRedirect: true,
      });
      if (res.accessToken) setStoredToken(res.accessToken);
      onSuccess(res.admin);
    } catch (err) {
      if (err instanceof AdminRequestError) {
        setErrorMsg(err.message);
      } else {
        setErrorMsg("Unable to sign in right now. Please try again.");
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="cc-login-shell">
      <section className="cc-login-brand">
        <div style={{ display: "flex", alignItems: "center", gap: 12 }}>
          <div className="cc-brand-mark" style={{ width: 42, height: 42 }}>
            <CarromLogoMark size={24} />
          </div>
          <div>
            <div style={{ fontFamily: "var(--font-display)", fontSize: 19, fontWeight: 700 }}>Carrom Clash</div>
            <div style={{ fontSize: 12, color: "#b6a897" }}>Operations & Live Control</div>
          </div>
        </div>

        <div style={{ maxWidth: 440 }}>
          <p
            className="mono"
            style={{
              fontSize: 11,
              letterSpacing: "0.1em",
              textTransform: "uppercase",
              color: "#e0a944",
              marginBottom: 12,
            }}
          >
            CARROM CLASH STUDIO CONSOLE
          </p>
          <h1
            style={{
              fontFamily: "var(--font-display)",
              fontSize: 36,
              lineHeight: 1.12,
              letterSpacing: "-0.02em",
              margin: "0 0 16px",
              color: "#fbf5ea",
            }}
          >
            Run tables, players, coins & live ads from one calm workspace.
          </h1>
          <p style={{ color: "#bfb2a2", fontSize: 14.5, margin: 0, lineHeight: 1.65 }}>
            Monitor live multiplayer rooms, inspect match outcomes, manage player wallets, tune City Clubs & Trick
            Shots, and control Android & iOS ad placements in real time.
          </p>
        </div>

        <div style={{ display: "grid", gridTemplateColumns: "repeat(3, 1fr)", gap: 14, maxWidth: 460 }}>
          {[
            { label: "Live Tables", desc: "1v1, 2v2 & Private" },
            { label: "Player 360°", desc: "Wallet, Armory & Bans" },
            { label: "Live Tuning", desc: "Ads, Clubs & Rewards" },
          ].map((item) => (
            <div
              key={item.label}
              style={{
                padding: "12px 14px",
                borderRadius: 10,
                background: "rgba(255, 248, 236, 0.05)",
                border: "1px solid rgba(255, 248, 236, 0.1)",
              }}
            >
              <div style={{ fontWeight: 600, fontSize: 13, color: "#faf3e6" }}>{item.label}</div>
              <div style={{ fontSize: 11.5, color: "#a99b8b", marginTop: 2 }}>{item.desc}</div>
            </div>
          ))}
        </div>
      </section>

      <main className="cc-login-panel">
        <form className="cc-login-card" onSubmit={handleSubmit} noValidate>
          <div>
            <h2
              style={{
                fontFamily: "var(--font-display)",
                fontSize: 23,
                fontWeight: 700,
                margin: "0 0 4px",
                letterSpacing: "-0.02em",
              }}
            >
              Sign in to Carrom Clash Admin
            </h2>
            <p style={{ margin: 0, color: "var(--text-secondary)", fontSize: 13.5 }}>
              Use your studio operator account to continue.
            </p>
          </div>

          {notice ? (
            <div className="cc-alert cc-alert-info" role="status">
              {notice}
            </div>
          ) : null}

          {errorMsg ? (
            <div className="cc-alert cc-alert-danger" role="alert">
              {errorMsg}
            </div>
          ) : null}

          <div className="cc-field">
            <label className="cc-label" htmlFor="admin-email">
              Work Email
            </label>
            <input
              id="admin-email"
              type="email"
              autoComplete="email"
              className="cc-input"
              placeholder="name@emperorsmartsolutions.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              disabled={submitting}
              required
            />
          </div>

          <div className="cc-field">
            <label className="cc-label" htmlFor="admin-password">
              Password
            </label>
            <div className="cc-password-wrap">
              <input
                id="admin-password"
                type={showPassword ? "text" : "password"}
                autoComplete="current-password"
                className="cc-input"
                placeholder="Enter your password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                onKeyUp={(e) => setCapsLockOn(e.getModifierState("CapsLock"))}
                disabled={submitting}
                required
              />
              <button
                type="button"
                className="cc-password-toggle"
                onClick={() => setShowPassword((v) => !v)}
                aria-label={showPassword ? "Hide password" : "Show password"}
                aria-pressed={showPassword}
              >
                {showPassword ? <IconEyeOff size={16} /> : <IconEye size={16} />}
              </button>
            </div>
            {capsLockOn ? (
              <span className="cc-help" style={{ color: "var(--brass)" }}>
                Caps Lock is on
              </span>
            ) : null}
          </div>

          <label style={{ display: "flex", alignItems: "center", gap: 8, fontSize: 13, cursor: "pointer" }}>
            <input
              type="checkbox"
              checked={rememberMe}
              onChange={(e) => setRememberMe(e.target.checked)}
              disabled={submitting}
            />
            <span>Keep me signed in on this device (8 hours)</span>
          </label>

          <button type="submit" className="cc-btn cc-btn-primary" style={{ height: 40 }} disabled={submitting}>
            {submitting ? "Signing in..." : "Sign In"}
          </button>

          <p className="cc-help" style={{ margin: 0, textAlign: "center" }}>
            Need access or a password reset? Contact your Studio Owner.
          </p>
        </form>
      </main>
    </div>
  );
};
