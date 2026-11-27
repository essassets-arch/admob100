# Carrom Clash — AWS ECS/Aurora/Valkey Authoritative API (`@emperor/carrom-aws-api`)

Production Fastify 5 + TypeScript + Prisma (Aurora PostgreSQL 3NF) + ElastiCache Valkey backend powering **Carrom Clash** on port **`4201`** (isolated from sibling services).

## Key Capabilities
- **Authoritative Deterministic Physics (`/v1/ws/carrom`):** Executes the exact integer fixed-point 240Hz substep `CarromEngine` bit-identical to Unity 6.3 C# (`CarromEngine.cs`) for **Disc Pool**, **Classic Carrom (Queen/Cover)**, and **Freestyle** across **1v1** and **2v2 Teams**.
- **Private Cross-Play Rooms (`CAR-XXXX`):** Seamless WebGL + Android + iOS private rooms with 2v2 team seat switching and 1-Tap Rematch.
- **Zero-Dead-Lobby 5s AI Fallback:** Public ELO queues seamlessly launch against a skill-matched deterministic bot if no human joins within 5 seconds.
- **Zero Pay-To-Win Armory:** 100% cosmetic-only catalog verified 1:1 with `unity/games/game_021_carrom_clash/Assets/Resources/carrom_cosmetics.json` with dual-gate merit unlocks (`Level + Earned Coins`) and 24-hour opt-in trials.
- **ESS Security & DPDP Compliance:** Helmet headers, CORS allowlist, Zod `.strict()` DTOs, rotating refresh tokens with reuse-family revocation, immediate `401`/`4001` erasure revocation, append-only idempotent coin ledger, and `/health` + `/ready` probes.

## Commands
```powershell
# Typecheck
npx tsc --noEmit -p tsconfig.json

# Run all unit, C# vs TS parity, security, and 1v1/2v2 WebSocket E2E tests
npx vitest run

# Validate & generate Prisma schema
npx prisma validate
npx prisma generate

# Run locally on port 4201 (zero-DB in-memory mode by default)
npx tsx src/index.ts
```
