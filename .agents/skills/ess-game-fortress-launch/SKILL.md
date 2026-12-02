---
name: ess-game-fortress-launch
description: >-
  Production security, server-authoritative economy, Google ECDSA AdMob SSV,
  opaque OAuth ticket, real-time WebSocket resilience, Platform Core sync,
  encrypted Terraform S3 state, and zero-plaintext AWS KMS secret rotation
  runbook for all ESS multiplayer games. Use before launching, auditing, or
  hardening any game backend, WebSocket gateway, or AWS deployment stack.
---

# ESS Game Fortress & Production Launch Runbook (`admob100`)

Use this runbook whenever hardening, auditing, or launching any of the 100 ESS multiplayer game backends, Platform Core sync paths, or AWS survival/production stacks.

## 1. Encrypted Infrastructure & Zero-Plaintext Secret Rotation
1. **Remote Encrypted Terraform State:** NEVER commit `.terraform/`, `terraform.tfstate`, or `terraform.tfstate.backup` to Git. Keep them in `.gitignore` and configure an encrypted S3 backend (`encrypt = true`, versioning enabled).
2. **EC2 & Reverse Proxy Hardening:**
   - Set `delete_on_termination = false` on production root EBS volumes.
   - Redirect `:80` strictly to `301 https://{host}{uri}` in Caddy/Nginx.
   - Configure Docker `json-file` log rotation (`max-size: 10m`, `max-file: 3`) on every container.
   - Verify database backups with `gzip -t` and `test -s` before uploading to AES256-encrypted versioned S3.
3. **Zero-Plaintext Secret Rotation:** Rotate Postgres, Redis, JWT access/refresh, Admin JWT, Game JWT, Internal HMAC key, and Founder Admin password in-memory via CSPRNG over AWS SSM (`scripts/rotate-aws-survival-secrets.ps1`), archiving the founder password strictly as an AWS KMS SSM `SecureString` (`/ess/prod/founder_admin_password`). Never print secrets to stdout, Markdown, or Git.

## 2. Server-Authoritative Economy & Financial Concurrency Locks
1. **Row Locks & Deterministic Idempotency:** Wrap all wallet, chest, daily streak, lucky spin, coin bucket, vault, daily mission, stake escrow, and armory mutations in Prisma ACID transactions with ordered `SELECT ... FOR UPDATE` row locks and **server-derived deterministic idempotency keys** (e.g., `chest_claim_${chestId}`, `daily_coins_${utcDate}`, `match_win_${matchId}_${userId}` — never trust client-supplied keys).
2. **Persisted Cosmetic Trials:** Store timed cosmetic trials (`CosmeticTrial` table with `expiresAt`) in PostgreSQL and auto-revert expired equipped items back to defaults on snapshot hydration.
3. **Anti-Farm & Elo Integrity:**
   - Gate ranked Elo + coin prizes strictly to ranked public matches (private friend rooms remain unranked / zero coin farm).
   - Prevent Trick-Shot / single-player level replay coin farming (pay first clear only; record personal-best stars/shots on replays).
4. **Complete DPDP Account Erasure (`DELETE /v1/auth/account`):** Scrub `displayName`, `emailMasked`, `avatarUrl`, reset `avatarProvider = "default"`, delete OAuth identity links and cosmetic trials, revoke all refresh tokens, remove from both global AND country Redis leaderboards (`<game>:lb:country:<CC>`), disconnect active WebSockets, and propagate erasure to Platform Core.

## 3. Google ECDSA-SHA256 AdMob SSV Verification
1. Expose `GET /v1/admob/ssv-callback` verifying Google's official ECDSA-SHA256 signatures against `https://www.gstatic.com/admob/reward/verifier-keys.json` (cached 24h with fallback refresh on unknown `key_id`).
2. Strip `signature` and `key_id` parameters from the raw query string in exact original order before hashing/verifying.
3. Persist verified `transaction_id` values in `AdMobSsvGrant` (`@unique`) so replayed callbacks are idempotent no-ops, and enforce server-side UTC daily caps on all rewarded placements (`lucky_spin`, `coin_bucket_2x`, `daily_2x`, `match_2x`, `armory_trial`).

## 4. Zero-Leak Auth, OAuth Tickets & Proxy Trust
1. **Opaque 60s OAuth Launch Tickets:** NEVER put raw JWT access tokens in external browser OAuth URLs. Issue a single-use 60s opaque ticket via `POST /v1/auth/oauth/ticket` (stored in Redis/memory with server-generated `sessionId`) and open `startUrl` with the opaque ticket + PKCE (`code_verifier`/`code_challenge`) for Google, Facebook, and Snapchat.
2. **Client Auto-Refresh & Ban Enforcement:** Implement transparent `401` JWT refresh + single retry in the Unity HTTP client (`CarromAwsClient`-style), issue a fresh `refreshToken` on OAuth link/switch, and enforce Platform Core global ban checks on login and WebSocket connect.
3. **Single-Hop Proxy & Distributed Rate Limits:** Use `trustProxy: (_address: string, hop: number) => hop === 1` in Fastify v4 behind a single Caddy/Nginx hop and back `@fastify/rate-limit` with Redis.

## 5. Multiplayer WebSocket Resilience & Fair Play
1. **Global & Per-Event Throttling:** Apply a per-socket global token bucket (e.g., `45` messages / `5s`) in addition to per-event chat/audio/gift cooldowns.
2. **Stakes Escrow & Turn/Reconnect Authority:**
   - Debit club entry stakes into escrow at match start with automatic refund rollback on match abort/creation failure.
   - Run an authoritative server turn timer (`25s`) emitting `TURN_TIMEOUT` and auto-forfeiting after `3` consecutive timeouts.
   - Provide a `30s` disconnect grace window emitting `OPPONENT_RECONNECTING` / `OPPONENT_RECONNECTED` and supporting `REJOIN_ROOM` + client exponential reconnect (`1s→2s→4s→8s→15s`, fatal-close guard on `4001/4002/4003`).
3. **Fair Play & Catalog Parity:**
   - Use `crypto.randomInt` for 50/50 first-turn break and alternate cleanly on rematch; reset all seats cleanly on 2v2 rematch; reap idle waiting rooms and enforce 1 open waiting room per user.
   - Keep server gift IDs/prices and approved audio clip IDs aligned 1:1 with Unity `EssSocialChatEngine`, moderating custom captions and honoring global kill-switches.
   - Report real connected client counts (`this.clients.size`) for CCU and live club counts — never hardcoded fake numbers.

## 6. Platform Core & Super Admin Production Hygiene
1. Gate all dev admin seed accounts, sample players/reports, and fake CCU stubs strictly to `NODE_ENV !== "production"`, and throw at startup if `ADMIN_SUPER_PASSWORD` uses any known default or `< 12` chars in production.
2. Before upserting into `wallet_accounts` during cross-pod match settlement, always run `INSERT INTO users (...) VALUES (...) ON CONFLICT (id) DO NOTHING` to prevent PostgreSQL FK crashes for newly registered players.
3. Require authentication on `/v1/push/register` and `/v1/billing/verify-receipt` (failing closed with `501` in production when Play/Apple verification keys are absent), keep telemetry rate-limit windows in milliseconds (`60_000`), and verify `game-manifest.json` `capabilities[]` strings match Super Admin navigation checks.

## 7. Windows PowerShell & Parity Verification Gotchas
- **PowerShell 5.1:** Never chain commands with `&&`; use newlines + `if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }`.
- **Unity Batchmode:** Always launch `Unity.exe -batchmode` via `Start-Process -Wait -PassThru` (direct `& Unity.exe` detaches immediately on Windows).
- **Engine Parity:** Whenever modifying deterministic game rules or bot AI, mirror changes in both TypeScript and Unity C# and execute both `pnpm --filter @emperor/<game>-aws-api test` (bit-for-bit parity) and Unity EditMode tests (`0` failures) before building.
