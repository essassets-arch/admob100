# `@emperor/nonogram-aws-api` — InkClash: Live Logic Duel AWS Production Backend

Isolated production backend for **#001 InkClash: Live Logic Duel**, leaving `#011 Block Grid Zen` (`services/game-server-cf/`) and `#091 Creator Teleprompter Studio` completely untouched.

## Architecture
- **Runtime:** Fastify 5 + TypeScript (strict) + `@fastify/websocket` + Zod strict DTO validation + Helmet + CORS allowlist + Rate Limiting + Redacted Pino structured logging.
- **Database Schema (`prisma/schema.prisma`):** Normalized 3NF Amazon Aurora PostgreSQL schema with UUID PKs, explicit FK cascade rules, `CHECK` constraints, append-only integer `wallet_ledger` (`UNIQUE(user_id, idempotency_key)`), and query-aligned leaderboard indexes.
- **Real-Time & Caching:** Amazon ElastiCache Valkey/Redis (`ioredis`) with deterministic in-memory fallback for zero-dependency local dev & CI test execution.
- **Core Game Engine (`src/engine/nonogramEngine.ts`):** 1:1 deterministic parity with Unity C# `NonogramSolver.cs` (`FNV-1a` + `Mulberry32` + O(N*K) DP Zero-Guess Solver + 6-tier difficulty grader + Brain Speed Index `BSI`).
- **Authoritative Anti-Cheat PvP (`WS /v1/ws/duel`):** Server NEVER transmits the puzzle solution matrix in Ranked 1v1 or `INK-XXXX` Friend Room Code races. All cell moves, cross-clear Ink Splashes, mini-grid silhouettes, ELO deltas, and BSI ratings are computed server-side.
- **Merit-Only Economy:** Character unlocks require BOTH reaching `requiredPlayerLevel` AND spending earned in-game coins — zero direct real-money pay-to-win shortcuts.

## Commands
```bash
pnpm --filter @emperor/nonogram-aws-api run prisma:validate
pnpm --filter @emperor/nonogram-aws-api run typecheck
pnpm --filter @emperor/nonogram-aws-api run build
pnpm --filter @emperor/nonogram-aws-api run test
pnpm --filter @emperor/nonogram-aws-api run dev
```

## Load Testing (`k6`)
```bash
k6 run -e API_BASE_URL=https://api-staging.inkclash.app services/nonogram-aws-api/load-tests/k6-duel-load.js
```
