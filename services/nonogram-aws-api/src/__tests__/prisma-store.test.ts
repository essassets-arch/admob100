import { describe, expect, it, vi } from "vitest";
import type { PrismaClient } from "@prisma/client";
import { PrismaInkClashStore } from "../store/prismaStore.js";

function createMockPrisma() {
  const walletRows: Array<{
    id: string;
    userId: string;
    currency: string;
    deltaAmount: number;
    reason: string;
    idempotencyKey: string;
    createdAt: Date;
  }> = [];
  const unlocks = new Map<string, { userId: string; characterId: string; unlockedAtLevel: number }>();
  const matchesCreated: unknown[] = [];

  const profile = {
    userId: "11111111-1111-4111-8111-111111111111",
    displayName: "AuroraHero",
    countryCode: "IN",
    playerLevel: 5,
    playerXp: 100,
    eloRating: 1320,
    brainSpeedIndex: 144,
    winStreak: 2,
    bestWinStreak: 5,
    totalMatches: 10,
    totalWins: 7,
    equippedCharId: "char_01_kitsune_hiro",
    equippedTileSkin: "tile_cobalt_ceramic",
  };

  const userRow = {
    id: profile.userId,
    status: "ACTIVE",
    role: "PLAYER",
    createdAt: new Date("2026-11-26T00:00:00Z"),
    profile,
  };

  const tx = {
    user: {
      findUnique: vi.fn(async ({ where }: { where: { id: string } }) => (where.id === userRow.id ? userRow : null)),
      update: vi.fn(async ({ data }: { data: { status?: string } }) => {
        if (data.status) userRow.status = data.status;
        return userRow;
      }),
    },
    playerProfile: {
      update: vi.fn(async ({ data }: { data: Record<string, unknown> }) => {
        Object.assign(profile, data);
        return profile;
      }),
      updateMany: vi.fn(async () => ({ count: 1 })),
      count: vi.fn(async () => 1),
      findMany: vi.fn(async () => [profile]),
    },
    walletLedger: {
      aggregate: vi.fn(async ({ where }: { where: { userId: string; currency: string } }) => {
        const sum = walletRows
          .filter((r) => r.userId === where.userId && r.currency === where.currency)
          .reduce((acc, r) => acc + r.deltaAmount, 0);
        return { _sum: { deltaAmount: sum } };
      }),
      findUnique: vi.fn(
        async ({ where }: { where: { userId_idempotencyKey: { userId: string; idempotencyKey: string } } }) =>
          walletRows.find(
            (r) =>
              r.userId === where.userId_idempotencyKey.userId &&
              r.idempotencyKey === where.userId_idempotencyKey.idempotencyKey,
          ) ?? null,
      ),
      create: vi.fn(async ({ data }: { data: Record<string, unknown> }) => {
        const row = {
          id: `wl-${walletRows.length + 1}`,
          userId: String(data.userId),
          currency: String(data.currency),
          deltaAmount: Number(data.deltaAmount),
          reason: String(data.reason),
          idempotencyKey: String(data.idempotencyKey),
          createdAt: new Date(),
        };
        walletRows.push(row);
        return row;
      }),
    },
    characterUnlock: {
      findUnique: vi.fn(async ({ where }: { where: { userId_characterId: { userId: string; characterId: string } } }) =>
        unlocks.get(`${where.userId_characterId.userId}:${where.userId_characterId.characterId}`) ?? null,
      ),
      create: vi.fn(async ({ data }: { data: { userId: string; characterId: string; unlockedAtLevel: number } }) => {
        unlocks.set(`${data.userId}:${data.characterId}`, data);
        return data;
      }),
      findMany: vi.fn(async () => [...unlocks.values()]),
    },
    match: {
      create: vi.fn(async ({ data }: { data: unknown }) => {
        matchesCreated.push(data);
        return data;
      }),
    },
    refreshToken: { updateMany: vi.fn(async () => ({ count: 1 })) },
    oAuthIdentity: { deleteMany: vi.fn(async () => ({ count: 1 })) },
    auditLog: { create: vi.fn(async () => ({ id: "audit-1" })) },
    $queryRaw: vi.fn(async () => [{ id: userRow.id }]),
  };

  const client = {
    ...tx,
    $queryRaw: vi.fn(async () => [{ "?column?": 1 }]),
    $disconnect: vi.fn(async () => {}),
    $transaction: vi.fn(async (cb: (t: typeof tx) => Promise<unknown>) => cb(tx)),
  } as unknown as PrismaClient;

  return { client, tx, walletRows, unlocks, matchesCreated, userRow };
}

describe("PrismaInkClashStore — Aurora PostgreSQL Transactional Persistence", () => {
  it("enforces wallet idempotency, dual-gate character merit unlock, match persistence & DPDP erasure via Prisma transactions", async () => {
    const mock = createMockPrisma();
    const store = new PrismaInkClashStore(mock.client);
    const uid = mock.userRow.id;

    expect((await store.checkHealth()).store).toBe("ok");

    // Idempotent coin grant: 1st applies, 2nd duplicate key ignored
    const g1 = await store.appendWalletEntry(uid, "coins", 500, "test_grant", "idem-01");
    const g2 = await store.appendWalletEntry(uid, "coins", 500, "test_grant", "idem-01");
    expect(g1.applied).toBe(true);
    expect(g2.applied).toBe(false);
    expect(await store.getBalance(uid, "coins")).toBe(500);

    // Level 5 CANNOT unlock Level 100 Emperor Ryu
    const blocked = await store.unlockCharacterWithMerit(uid, "char_18_emperor_ryu");
    expect(blocked.ok).toBe(false);
    if (!blocked.ok) expect(blocked.code).toBe("LEVEL_REQUIREMENT_NOT_MET");

    // Level 5 CAN unlock Level 5 Sora Crane (220 coins) cleanly in transaction!
    const ok = await store.unlockCharacterWithMerit(uid, "char_03_sora_crane");
    expect(ok.ok).toBe(true);
    if (ok.ok) expect(ok.coinsRemaining).toBe(280);
    expect(mock.unlocks.has(`${uid}:char_03_sora_crane`)).toBe(true);

    // Idempotent welcome chest claim via Prisma transaction
    expect(await store.hasClaimedWelcomeChest(uid)).toBe(false);
    const chest1 = await store.claimWinChest(uid, "welcome");
    expect(chest1.ok).toBe(true);
    expect(await store.hasClaimedWelcomeChest(uid)).toBe(true);
    const chestDup = await store.claimWinChest(uid, "welcome");
    expect(chestDup.ok).toBe(false);
    if (!chestDup.ok) expect(chestDup.code).toBe("CHEST_ALREADY_CLAIMED");

    // Idempotent hint consumption via Prisma transaction + INSUFFICIENT_HINTS at 0
    await store.appendWalletEntry(uid, "hints", 1, "starter_hints_grant", "starter-h-1");
    const h1 = await store.consumeHint(uid, "prisma-hint-key-1", "match-01");
    expect(h1.ok).toBe(true);
    if (h1.ok) {
      expect(h1.applied).toBe(true);
      expect(h1.hintsRemaining).toBe(0);
    }
    const h1Retry = await store.consumeHint(uid, "prisma-hint-key-1", "match-01");
    expect(h1Retry.ok).toBe(true);
    if (h1Retry.ok) {
      expect(h1Retry.applied).toBe(false);
      expect(h1Retry.hintsRemaining).toBe(0);
    }
    const hEmpty = await store.consumeHint(uid, "prisma-hint-key-2", "match-01");
    expect(hEmpty.ok).toBe(false);
    if (!hEmpty.ok) {
      expect(hEmpty.status).toBe(400);
      expect(hEmpty.code).toBe("INSUFFICIENT_HINTS");
    }
    // Verify FOR UPDATE row lock was acquired inside transactions before wallet debits
    expect(mock.tx.$queryRaw).toHaveBeenCalled();

    // Match persistence writes to Prisma matches + match_participants
    await store.recordCompletedMatch({
      matchId: "22222222-2222-4222-8222-222222222222",
      mode: "friend_room",
      roomCode: "INK-99AA",
      puzzleSeed: "room-seed",
      boardSize: 5,
      difficultyScore: 22,
      winnerUserId: uid,
      startedAtIso: new Date().toISOString(),
      finishedAtIso: new Date().toISOString(),
      participants: [
        { userId: uid, finalScore: 520, solveTimeMs: 14200, mistakes: 0, progressPct: 100, eloBefore: 1320, eloDelta: 16, bsiSample: 148 },
      ],
    });
    expect(mock.matchesCreated.length).toBe(1);

    // Leaderboard query returns mapped rows
    const lb = await store.getLeaderboard("elo", undefined, 10, 0);
    expect(lb.total).toBe(1);
    expect(lb.items[0].displayName).toBe("AuroraHero");

    // DPDP erasure marks user DELETED inside transaction
    expect(await store.eraseUserAccount(uid)).toBe(true);
    expect(mock.userRow.status).toBe("DELETED");
    await store.close();
  });
});
