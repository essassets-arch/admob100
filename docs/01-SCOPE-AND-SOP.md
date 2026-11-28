# 01 — Scope, Roles & Master SOP (`admob100` v2.0 Platform)

## 1. Mission & Target Audience
Emperor Smart Solutions operates a 100-app publishing portfolio combining Unity 6.3 flagship multiplayer games and Expo offline-first apps. This v2.0 consolidation unifies live-ops, monetization, audio/meme compliance, economy accounting, and moderation into **ONE AWS Master Super Admin** + **ONE Multi-Game Platform Core API**, while keeping real-time WebSocket gameplay fault-isolated per game and upgrading both **Carrom Clash (`#021`)** and **InkClash Nonogram (`#001`)** to studio flagship parity.

## 2. Locked In-Scope Deliverables
1. **Repository Memory Maps & Infra Registry:** Up-to-date `docs/MEMORY_MAP.md`, `docs/00`–`04`, `docs/ESS_INFRA_REGISTRY.md`, and declarative `registry/games/*.manifest.json`.
2. **Shared Truth & Social HUD Packages:** `packages/ess-game-shared` (Carrom & Nonogram `WorldGeometry` + tests, Executable Live Game Bible schemas, EN/HI/GU/Hinglish profanity/scam filter) and `packages/game-social-hud` + Unity `EssGameSocialHud.cs`.
3. **Consolidated Platform Core API (`services/ess-platform-core-api`, `:4250`):** Scoped Studio RBAC, Argon2id admin auth, Redis sliding-window/token-bucket rate limits, Double-Entry Ledger, Executable Live Game Bible, Policy-Safe AdMob controls, Server-Authoritative Daily Hooks (Spinner, Coin Bucket, 4-Slot Chests, Golden Keys), Global Audio/Meme Approval Vault (with 1-click kill-switch), Global Ban List, and Chat Moderation.
4. **Fault-Isolated Real-Time Game Pods & Unified Terraform:** Lean Carrom (`:4201`) & Nonogram (`:4200`, upgraded with `2v2` Team Relay) WS pods wired to Platform Core + unified `infrastructure/ess-aws-terraform/`.
5. **ONE AWS Master Super Admin (`apps/ess-super-admin`, `:3300`):** Searchable `All 100 Games ↔ Single Game` (`Ctrl+K`) switcher, 4-zone adaptive sidebar, clickable Command-Center KPIs, Live Game Bible, Policy-Safe AdMob, Audio/Meme Approval Studio, Player 360°, Ledger, Chat Mod, RBAC, and Audit Logs — replacing `apps/inkclash-admin`.
6. **Carrom Clash v2.1 (`#021`) & InkClash Nonogram v4.0 (`#001`):** First-screen `PLAY ONLINE` (`1v1`/`2v2`/Private) + `PLAY OFFLINE` (`Pass & Play 1v1/2v2` + `vs Bot`), Daily Lucky Spinner, Timed Coin Bucket, 4-Slot Win Chests + Golden Keys, distinct tactile worlds (Dark Heritage Club vs. Sunlit Kyoto Washi Atelier), single-source `WorldGeometry` + NUnit tests + `?debugGeometry=1`, and corner-docked `@ess/game-social-hud`.

## 3. Explicit Non-Goals (Anti-Scope-Creep)
- No real-money gambling/cash payouts (100% virtual Coins/Gems + Opt-In Rewarded AdMob + future cosmetic/VIP IAP only).
- No live AWS `terraform apply` or production Aurora credentials stored in Git (verified locally via schema/tests/IaC structure; live AWS deployment gated on staging credentials).
- No rewriting the remaining 97 planned Expo utility apps in this sprint (all 100 remain visible and manageable inside the Super Admin's All-100 Portfolio view).

## 4. User Roles & Scoped Permissions Matrix (RBAC)

| Role | Scope | Allowed Actions | Strictly Denied |
| :--- | :--- | :--- | :--- |
| `GUEST` / `PLAYER` | Own `userId` only | Play Online/Offline, claim Daily Hooks, send moderated chat/gifts, DPDP export/erasure | Accessing any other player's wallet, admin routes, or unapproved audio clips |
| `SUPPORT` | Assigned `allowedGameIds[]` | View Players 360°, Match Replays, Chat Reports; Mute/Dismiss reports | Editing Game Bible, AdMob, Audio Vault approvals, Wallet bulk ops, RBAC |
| `LIVE_OPS` | Assigned `allowedGameIds[]` | Draft/Publish Live Game Bible, Rules, Themes, Spinner/Bucket odds, Approve/Reject/Mute Audio Vault | Manual wallet ledger adjustments, Permanent global bans, Team RBAC |
| `FINANCE` | Global or Scoped | Inspect Double-Entry Ledger, reconcile Escrow/Sinks, audited bonus adjustments with mandatory reason | Editing Game Rules, Audio Vault, RBAC, deleting ledger rows |
| `RISK` | Global | Global Device/IP Ban List, Anti-Cheat alerts, Freeze wallets, Shadow-Mute offenders | Editing Game Bible, AdMob Unit IDs, RBAC |
| `SUPER_ADMIN` | Global (`["*"]`) | All modules + Emergency Kill-Switches + Team RBAC + Maintenance Mode | Deleting or modifying immutable `double_entry_ledger` or `admin_audit_logs` |
