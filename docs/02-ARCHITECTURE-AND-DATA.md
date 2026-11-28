# 02 — Platform Architecture, Data Schema & Security Fortress (`admob100`)

## 1. Control Plane vs. Fault-Isolated Runtime Pods

```mermaid
flowchart LR
    Admin["apps/ess-super-admin (:3300)"] -->|Admin JWT + CSRF| Core["services/ess-platform-core-api (:4250)"]
    UnityCarrom["Carrom Clash #021"] -->|Bootstrap/Auth/Hooks/Social| Core
    UnityNono["InkClash Nonogram #001"] -->|Bootstrap/Auth/Hooks/Social| Core
    UnityCarrom -->|WS /v1/ws/carrom| PodCarrom["Carrom WS Pod (:4201)"]
    UnityNono -->|WS /v1/ws/duel| PodNono["Nonogram WS Pod (:4200)"]
    PodCarrom -.->|X-ESS-Internal-Key| Core
    PodNono -.->|X-ESS-Internal-Key| Core
    Core --> PG[("Aurora PostgreSQL 3NF\n(game_id scoped)")]
    Core --> Redis[("ElastiCache Valkey\n(game:{gameId}:*)")]
    Core --> CDN["S3 + CloudFront CDN\n(Live Bible + Approved Audio)"]
```

## 2. Normalized 3NF Data Model (`services/ess-platform-core-api/prisma/schema.prisma`)
- **Identity & Access:** `users`, `oauth_identities`, `refresh_tokens` (SHA-256 hashed + `family_id` replay revocation), `admin_accounts` (Argon2id hash, `role`, `allowed_game_ids[]`), `global_bans`, `admin_audit_logs` (immutable before/after JSON + actor + reason + IP hash).
- **Multi-Game Control Plane:** `game_registry` (`game_id` PK, `display_name`, `genre`, `world_theme_json`, `capabilities_json`, `pod_url`, `status`), `game_bible_versions` (`(game_id, version)` unique, `status: DRAFT|PUBLISHED|ARCHIVED`, `bible_json`, `published_by`), `audio_meme_clips` (`clip_id`, `game_id` nullable for global, `status: PENDING_APPROVAL|APPROVED|REJECTED|MUTED`, `language`, `trigger_type`, `loudness_lufs`, `approved_by_admin_id`).
- **Economy & Daily Hooks (`BIGINT` minor units — zero floating point!):** `wallet_accounts` (`(game_id, user_id, currency)` unique, `balance_minor BIGINT`, `CHECK >= 0`), `double_entry_ledger` (`tx_group_id`, `game_id`, `debit_account`, `credit_account`, `currency`, `amount_minor BIGINT`, `reason`, `idempotency_key` unique per `(game_id, idempotency_key)`), `game_player_profiles` (`(game_id, user_id)` PK, `level`, `xp`, `trophies`, `golden_keys`, `offline_xp_date`, `offline_xp_today`), `daily_spin_claims`, `coin_bucket_states` (`last_collected_at`), `win_chest_slots`.
- **Social & Moderation:** `chat_messages` (`game_id`, `channel`, `room_code`, `kind`, `body`), `chat_reports` (`transcript_json` snapshot of last 15 messages, `status`), `user_mutes` (`until_at`, `shadow_muted`).

## 3. Offline vs. Online Anti-Cheat Economy Split

| Action | Offline Pass & Play (`1v1`/`2v2`) | Offline `vs Bot` | Online `1v1` / `2v2` | Online Private Room |
| :--- | :---: | :---: | :---: | :---: |
| **Coins & Gems** | Local score only (`0` mint) | Tiny starter cap only | Authoritative Double-Entry Pot | Friendly stake only |
| **Trophies (ELO)** | None | None | Scaled `+25 / -15` | None (anti-boost) |
| **4-Slot Win Chests & Keys** | None | None | Awarded (`3` wins = `1` Golden Key) | Daily mission only |
| **Practice XP** | `+20 XP` (`100/day` server cap) | `+15 XP` (`75/day` server cap) | `+100` (`1v1`) / `+120` (`2v2`) | `+40 XP` (`200/day` cap) |
| **In-Match Social HUD** | Local audio moments | Local audio moments | Full `@ess/game-social-hud` | Full + room invite |

## 4. Security Fortress Level 4 Controls
1. **5-Layer Rate Limiting & Safe IP Trust:** Cloudflare WAF → AWS WAFv2 → ALB/Nginx → Distributed Redis sliding-window/token-bucket (`rate-limiter-flexible`) using exact `TRUST_PROXY_HOPS` (rejecting client-spoofed `X-Forwarded-For`), composite `IP + email` login penalty box, and per-socket WS token buckets (`4 chat/10s`, `1 audio/4s`, `3 gifts/15s`).
2. **Default-Deny Zero-Trust Auth:** Every `/v1/admin/*` route enforces `requireAdminScope(allowedRoles, targetGameId)`; player routes enforce verified Bearer JWT + server-side `userId` ownership (zero client-trusted `userId`, `role`, or `coins`).
3. **Upload & Payload Safety:** Strict Zod `.strict()` DTOs, magic-byte validation on audio uploads (`.wav`/`.webm`/`.mp3`/`.ogg`, `<= 256 KB`), stack-trace redaction in production, and Argon2id password hashing.
4. **Financial Concurrency:** Ordered account locking + atomic ACID transaction + unique `idempotencyKey` preventing double-spend races on Spinner, Bucket, Chest, Gift, and Match Settlement endpoints.
