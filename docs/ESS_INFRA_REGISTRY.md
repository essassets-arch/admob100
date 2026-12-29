# ESS Multi-Platform Infrastructure Registry (`admob100` — Zero Plaintext Secrets)

> **SECURITY LAW:** NEVER commit passwords, API tokens, SSH keys, `.env` secrets, or credentialed `DATABASE_URL` strings here. Record ONLY host aliases, secret vault paths, env var names, and port allocations.

- **Last Updated:** `2026-12-28` (**Carrom Admin Console live on Contabo VPS `vmi3189237` (`95.111.242.173`)** inside isolated `/home/ubuntu/carrom-admin` (`ess-carrom-admin:20261227_151257`, `sha256:6f7c4927ea3a62897c9c76e3fbbee7b29c2e688fe42bc5b7e027ea997d909652`, `nginx/nginx-unprivileged:1-alpine3.24` non-root `read_only`, `127.0.0.1:3310`, Certbot Let's Encrypt HTTPS valid through `2027-03-27`, Hostinger DNS `carrom-admin -> 95.111.242.173` `TTL 300`, deployed via `scripts/release/DeployCarromAdminToContabo.ps1`); proxies `/v1/*` + `wss://.../v1/ws/admin` over TLS directly to live AWS `carrom_api` (`https://carrom.emperorsmartsolutions.com`, `13.54.107.62`, `carrom-aws-api:admin-ws-20261228_063658` `sha256:27001c2df30a50d594bbfaf5f4f0313ca60e70f9b1591e9d2d63dca81816f60a`, SSM `c01643be-bacc-4d2b-94bf-f83b6c55fde3`, pre-deploy S3 DB backup `ess_pg_20261228_063706.sql.gz` `939.9 KiB`), now wired via dedicated least-privilege `Campaign Manager` bridge (`carrom-push-bridge@emperorsmartsolutions.com`, secret in AWS SSM `/ess/prod/carrom/ess_push_bridge_password`) to Contabo **ESS Push Center** (`https://push-api.emperorsmartsolutions.com`, game `75d1c23e-3bad-4a16-b6e3-74d0281986cb`) for live Android/iOS device counts, campaign history, and real delivery!)
- **Apple App Store iOS Release Vault (Outside Git — Zero Plaintext Secrets!):** `C:\Users\SYSTEM3\.ess-vault\ios\` (Apple Team `TK76923XQR`, `iOS Distribution` cert `8ZQF686T82`, ASC API Key `Q4727J2WQH`, GitHub Actions `macos-26` secrets encrypted on `essassets-arch/admob100`):
  - **Carrom Clash: Club Tour** — App Apple ID `6843290784`, Profile `548K7ZQRXR`, live AWS Sydney `carrom_api` running `APPLE_CLIENT_IDS=com.emperorsmartsolutions.carromclash`
  - **InkClash: Nonogram Duel** — App Apple ID `6849505401`, Bundle ID `com.emperorsmartsolutions.nonogramduelstudio`, Profile `696N5Y457F` (`APPLE_PROVISION_PROFILE_INKCLASH_BASE64`), AdMob iOS `ca-app-pub-9661048212416719~3290244711`, Unity Ads iOS Game ID `800543768`, live AWS Sydney `nonogram_api` running `APPLE_CLIENT_IDS=com.emperorsmartsolutions.nonogramduelstudio` & `MIN_BINARY_VERSION=1.0.0`
- **Unified Local Orchestrator:** `node tools/start-ess-studio.mjs` (starts `:4250`, `:3300`, `:4200`, `:4201`, `:4175`, `:4176`; Flipora Pod runs independently on `:4202`; intentionally excludes retired `apps/inkclash-admin` `:4300`)
- **Unified AWS IaC Directory:** `infrastructure/ess-aws-terraform/` (consolidating legacy `infrastructure/aws-terraform/` and `infrastructure/carrom-terraform/`)

---

## 1. Compute Hosts & Cloud Accounts Directory

| Host Alias | Platform / Provider | Role & Primary Workloads | Access Method (No Secrets) | Backup Target & Schedule |
| :--- | :--- | :--- | :--- | :--- |
| `aws-prod-survival` | AWS Cloud (`ap-southeast-2` Sydney, Account `772530610652`) | **LIVE Ultra-Lean Survival Stack (~\$15.90/mo)** — EC2 `t4g.small` (`i-0e26ecd0613bc6f67`, Static IP `13.54.107.62`) running Caddy Auto-HTTPS (Let's Encrypt verified `2026-11-29`) + `ess-super-admin` + `ess-platform-core-api` + `carrom-aws-api` + `nonogram-aws-api` + PostgreSQL 16 + Redis 7 + AWS Budgets (`\$10/\$15/\$25`) | AWS CLI SSO `ess-prod` + Zero-SSH AWS SSM Session Manager (`C:\Users\SYSTEM3\.ess-vault\aws_survival_super_admin.txt`) | Automated daily 03:00 UTC encrypted `pg_dump` → S3 `ess-prod-survival-backups-20261129141649884600000001` (30d retention) |
| `contabo-vps-ess` | Contabo VPS (`vmi3189237`, Static IP `95.111.242.173`) | **Multi-Project Ubuntu Host (62 GiB RAM)** — Host Nginx + Certbot HTTPS + isolated per-project Docker stacks under `/home/ubuntu/*`, including `/home/ubuntu/carrom-admin` (`ess-carrom-admin` on `127.0.0.1:3310`) + `/home/ubuntu/push-admin` (`127.0.0.1:3400`) + sibling ESS SaaS projects | SSH key `~/.ssh/id_ed25519` (`root@95.111.242.173`) | Per-project backup folders under `/home/ubuntu/*_backups/` + `.deploy-backups/` (strictly isolated from Hostinger) |
| `hostinger-fleet-ess` | Hostinger Business Plan (`147.93.101.43:65002`, user `u362391755`) | Primary DNS (`ns1/ns2.dns-parking.com`) + Root domain `emperorsmartsolutions.com` (`public_html/app-ads.txt` verified `200 OK`) | Official `@hostinger/mcp` OAuth + SSH key `~/.ssh/id_ed25519_hostinger` Port `65002` | Pre-change snapshots strictly inside `/home/u362391755/_fleet_vault/backups/` (`chmod 700`) |
| `aws-prod-mumbai` | AWS Cloud (`ap-south-1` Mumbai — Scale-Up Blueprint) | **Enterprise Multi-AZ Scale-Up IaC** (`infrastructure/ess-aws-terraform/`) for ECS Fargate + Multi-AZ Aurora + Valkey + WAF once traffic scales past 5,000+ CCU | AWS IAM profile `ess-prod` | Aurora automated snapshots (14–35d PITR, KMS encrypted) + S3 versioned CDN bucket |
| `local-dev-win` | Local Windows Workstation (`DESKTOP-OSKHQLU`) | Unity `6000.3.29f1` LTS builds (WebGL + Android IL2CPP ARM64), local Super Admin, Platform Core API, isolated WS game pods & LAN phone QA (`192.168.1.7`) | Local shell / ADB (`C:\Android\Sdk\platform-tools\adb.exe`) | Git repo (`d:\projects\admob100`) + local `.essbackup` v2 tests |
| `cf-ess-edge` | Cloudflare | DNS, WAF, Bot Protection, SSL Full (Strict), legacy CF Workers (`game-server-cf`, `nonogram-duel-cf`) | `wrangler` / `cf` OAuth profile | DNS zone JSON snapshot before mutations |

---

## 2. Master Service-to-Infrastructure & Port Allocation Map

All local backend/admin ports bind strictly to `127.0.0.1` except mobile LAN QA reverse proxies (`:4175`, `:4176`) explicitly started for phone testing on Wi-Fi:

| Service / App | Env | Local Port | Bind | Runtime / Stack | Database / Redis Scope | Healthcheck URL | Status |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- | :---: |
| **`apps/ess-super-admin`** | Local / AWS ECS | `3300` | `127.0.0.1` | React + Vite + TS + Tailwind (Nginx container in AWS) | Calls `ess-platform-core-api` (`:4250`) | `http://127.0.0.1:3300/` | `ACTIVE` |
| **`apps/carrom-admin`** | Local / Contabo VPS | `3310` | `127.0.0.1` | React 19 + Vite 6 + TS (`nginx/nginx-unprivileged:1-alpine3.24` container `ess-carrom-admin` in `/home/ubuntu/carrom-admin`) | Contabo Nginx proxies `/v1/*` + `wss://.../v1/ws/admin` over TLS -> AWS `carrom.emperorsmartsolutions.com` (`carrom_021` schema) | `https://carrom-admin.emperorsmartsolutions.com/` | `ACTIVE` |
| **`services/ess-platform-core-api`** | Local / AWS ECS | `4250` | `127.0.0.1` | Fastify 5 + Prisma + `rate-limiter-flexible` | Aurora schema `platform_core` · Valkey `ess:core:*` | `http://127.0.0.1:4250/health` | `ACTIVE` |
| **`services/nonogram-aws-api`** (Pod `#001`) | Local / AWS ECS | `4200` | `127.0.0.1` | Fastify 5 WS + Nonogram Engine (`1v1`/`2v2`) | Aurora schema `pod_nonogram` · Valkey `game:inkclash_001:*` | `http://127.0.0.1:4200/health` | `ACTIVE` |
| **`services/carrom-aws-api`** (Pod `#021`) | Local / AWS ECS | `4201` | `127.0.0.1` | Fastify 5 WS + 240Hz Fixed-Point Carrom Engine (`1v1`/`2v2`) | Aurora schema `pod_carrom` · Valkey `game:carrom_clash_021:*` | `http://127.0.0.1:4201/health` | `ACTIVE` |
| **`Flipora/Server`** (External Repo Pod `#022`) | Local / AWS Survival | `4202` | `0.0.0.0` | Zero-dep Node 22 RFC-6455 WS Card Pod (`flipora-pod`) | Stateless rooms + Heartbeat/Ban check -> `ess-platform-core-api` | `http://127.0.0.1:4202/health` | `READY_TO_DEPLOY` |
| **`tools/nonogram-duel-qa`** (WebGL Proxy) | Local LAN QA | `4175` | `0.0.0.0` | Node HTTP/WS proxy → `game_001` WebGL + `:4200` + `:4250` | None | `http://127.0.0.1:4175/health` | `ACTIVE` |
| **`tools/carrom-qa`** (WebGL Proxy) | Local LAN QA | `4176` | `0.0.0.0` | Node HTTP/WS proxy → `game_021` WebGL + `:4201` + `:4250` | None | `http://127.0.0.1:4176/health` | `ACTIVE` |
| **`tools/duel-qa-harness`** | Local QA | `4173` | `127.0.0.1` | Split-screen `#011` Block Grid Zen QA harness | None | `http://127.0.0.1:4173/` | `ACTIVE` |
| **`tools/ops-dashboard`** | Legacy Local | `4100` | `127.0.0.1` | Static 100-app design studio / registry viewer | Reads `registry/apps/*.json` | `http://127.0.0.1:4100/` | `LEGACY_KEEP` |
| **`apps/inkclash-admin`** | Retired | `4300` | `127.0.0.1` | Replaced by `apps/ess-super-admin` (`:3300`) | None | Redirects to `:3300` | `DEPRECATED` |

---

## 3. Production Domains, Secrets Manager Keys & Local Keystore Vault (NEVER Store Values in Git!)
- **Root Domain (Hostinger DNS — Verified LIVE `2026-12-29`):** `emperorsmartsolutions.com` (`@ -> 147.93.101.43`, TTL `300`, DNS rollback snapshot `/home/u362391755/_fleet_vault/backups/dns_emperorsmartsolutions_20261229_072926/rollback.json` from prior `189.72.184.154`) → `https://emperorsmartsolutions.com/app-ads.txt` & `https://www.emperorsmartsolutions.com/app-ads.txt` (`200 OK`, `167` lines: `pub-9242941777849545` + `pub-9661048212416719` + `unity.com, 165507400` + `facebook.com, 1015715961606549` + resellers; pre-change Hostinger snapshots `/home/u362391755/_fleet_vault/backups/emperorsmartsolutions.com_app_ads_20261225_055902/app-ads.txt` & `20261229_072021`)
- **AWS `ap-southeast-2` Live Production Subdomains (`13.54.107.62`, TTL `300`, Let's Encrypt HTTPS Verified `2026-11-29`):**
  - `https://admin.emperorsmartsolutions.com` → `ess-super-admin:3300` (`200 OK`, CORS + `SUPER_ADMIN` login verified)
  - `https://carrom-admin.emperorsmartsolutions.com` (+ `wss://.../v1/ws/admin`, `/v1/*`) → **Contabo VPS `95.111.242.173`** (`/home/ubuntu/carrom-admin` `ess-carrom-admin` on `127.0.0.1:3310`, Host Nginx + Certbot HTTPS verified `2026-12-27`, proxies API/WS over TLS to live AWS `https://carrom.emperorsmartsolutions.com`; Owner password in AWS SSM `/ess/prod/founder_admin_password`)
  - `https://api.emperorsmartsolutions.com` → `ess-platform-core-api:4250` (`200 OK`, `storageMode: "prisma"`, `103` games, analytics timeseries verified)
  - `https://carrom.emperorsmartsolutions.com` (+ `wss://.../v1/ws/carrom`, `/health`, `/app-ads.txt`, `/privacy`, `/account-deletion`) → `carrom-aws-api:4201` (all `200 OK`)
  - `https://nonogram.emperorsmartsolutions.com` (+ `wss://.../v1/ws/duel`, `/health`, `/app-ads.txt`, `/privacy`, `/account-deletion`, `/r/:code`) → `nonogram-aws-api:4200` (deployed via `scripts/release/DeployNonogramAwsPod.ps1`; requires Hostinger DNS `A` record `nonogram -> 13.54.107.62`, TTL `300`)
  - `https://emperorsmartsolutions.com/privacy/block-grid-zen-offline/` → Hostinger static privacy policy for Block Grid Zen `#011` (`200 OK` verified `2026-12-04`)
  - `https://flipora.emperorsmartsolutions.com` (+ `wss://flipora.emperorsmartsolutions.com`, `/health`) → `flipora-pod:4202` (`READY_TO_DEPLOY` — add DNS `A` record `flipora -> 13.54.107.62` & push ECR image `flipora-pod`)
- **Local Android Play Upload Keystores (Outside Git — Zero Plaintext Secrets!):**
  - Carrom Clash `#021`: `C:\Users\SYSTEM3\.ess-vault\carrom_clash_upload.jks` (Alias: `carrom_upload`, Env Vars: `CARROM_KEYSTORE_PATH`, `CARROM_KEYSTORE_PASS`, `CARROM_KEY_ALIAS`, `CARROM_KEY_PASS`)
  - InkClash Nonogram `#001`: `C:\Users\SYSTEM3\.ess-vault\nonogram_upload.jks` (Alias: `nonogram_upload`, Env Vars: `NONOGRAM_KEYSTORE_PATH`, `NONOGRAM_KEYSTORE_PASS`, `NONOGRAM_KEY_ALIAS`, `NONOGRAM_KEY_PASS`)
  - Block Grid Zen `#011`: `C:\Users\SYSTEM3\.ess-vault\blockgrid_upload.jks` (Alias: `blockgrid_upload`, Env Vars: `BLOCKGRID_KEYSTORE_PATH`, `BLOCKGRID_KEYSTORE_PASS`, `BLOCKGRID_KEY_ALIAS`, `BLOCKGRID_KEY_PASS`)
- **Google Cloud OAuth 2.0 Project (`karanmack5356@gmail.com` — Published In Production):** `carrom-clash-516310` (Vault path outside Git: `C:\Users\SYSTEM3\.ess-vault\carrom_oauth_secrets.txt`; Web Client + 3 Android SHA-1 Clients covering Play App Signing, Legacy Lineage & Upload Key)
- **AWS Secrets Manager Variable Names:**
  - `DATABASE_URL` (`ess/prod/platform-core/database-url`)
  - `REDIS_URL` (`ess/prod/platform-core/valkey-url`)
  - `JWT_ACCESS_SECRET` & `JWT_REFRESH_SECRET` & `ADMIN_JWT_SECRET` (`ess/prod/platform-core/jwt-secrets`)
  - `ESS_INTERNAL_SERVICE_KEY` (`ess/prod/platform-core/internal-hmac-key` — shared between Platform Core and Game Pods)
  - `ADMIN_SUPER_EMAIL` & `ADMIN_SUPER_PASSWORD_HASH` (Argon2id hash stored strictly in Secrets Manager)
  - `GOOGLE_CLIENT_IDS`, `SNAPCHAT_CLIENT_ID`, `FACEBOOK_APP_ID`, `FACEBOOK_APP_SECRET` (`ess/prod/carrom/oauth-secrets`)
  - `FCM_SERVICE_ACCOUNT_JSON` (AWS SSM `SecureString` `/ess/prod/carrom/fcm_service_account_b64` — Firebase project `ess-multigame-notifications` live HTTP v1 push credentials)
  - `ESS_PUSH_API_URL`, `ESS_PUSH_GAME_ID`, `ESS_PUSH_BRIDGE_EMAIL`, `ESS_PUSH_BRIDGE_PASSWORD` (AWS SSM `SecureString` `/ess/prod/carrom/ess_push_bridge_password` — dedicated least-privilege `Campaign Manager` bridge to Contabo `https://push-api.emperorsmartsolutions.com`)

---

## 4. Storage, Backups & Decommission Registry

| Service / Stack | Backup / Rollback Strategy | Retention Policy | Last Verified Drill | Status |
| :--- | :--- | :--- | :--- | :---: |
| `infrastructure/ess-aws-terraform/` | Aurora PITR + KMS snapshot + ECS `deployment_circuit_breaker` auto-rollback + S3 versioning | 14d–35d PITR | `UNVERIFIED (Pending AWS Credentials)` | `ACTIVE` |
| `infrastructure/aws-terraform/` & `carrom-terraform/` | Superseded by `infrastructure/ess-aws-terraform/` | Retained read-only during cutover | N/A | `DEPRECATED` |
| `apps/inkclash-admin/` | Superseded by `apps/ess-super-admin/` | Retained with redirect stub | Verified `2026-11-28` | `DEPRECATED` |
