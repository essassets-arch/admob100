import { describe, expect, it, vi } from "vitest";
import type { PrismaClient } from "@prisma/client";
import { PrismaCarromStore } from "../store/prismaStore.js";

describe("PrismaCarromStore — Atomic Transaction & Security Boundaries", () => {
  it("reports healthy when SELECT 1 succeeds and degraded when DB throws", async () => {
    const okPrisma = {
      $queryRaw: vi.fn().mockResolvedValue([{ "?column?": 1 }]),
      $disconnect: vi.fn().mockResolvedValue(undefined),
    } as unknown as PrismaClient;

    const okStore = new PrismaCarromStore("postgresql://mock", undefined, okPrisma);
    expect(await okStore.isHealthy()).toBe(true);

    const badPrisma = {
      $queryRaw: vi.fn().mockRejectedValue(new Error("Connection refused")),
      $disconnect: vi.fn().mockResolvedValue(undefined),
    } as unknown as PrismaClient;

    const badStore = new PrismaCarromStore("postgresql://mock", undefined, badPrisma);
    expect(await badStore.isHealthy()).toBe(false);
  });

  it("enforces refresh token reuse family revocation inside a single Prisma transaction", async () => {
    const updateMany = vi.fn().mockResolvedValue({ count: 3 });
    const mockTx = {
      refreshToken: {
        findUnique: vi.fn().mockResolvedValue({
          id: "rt-1",
          userId: "user-1",
          familyId: "fam-99",
          tokenHash: "old-hash",
          usedAt: new Date("2026-11-26T00:00:00Z"), // Already used -> reuse attack!
          revokedAt: null,
          expiresAt: new Date("2027-01-01T00:00:00Z"),
        }),
        updateMany,
      },
    };
    const mockPrisma = {
      $transaction: vi.fn(async (cb: (tx: unknown) => Promise<unknown>) => cb(mockTx)),
      $disconnect: vi.fn().mockResolvedValue(undefined),
    } as unknown as PrismaClient;

    const store = new PrismaCarromStore("postgresql://mock", undefined, mockPrisma);
    const res = await store.rotateRefreshToken("old-hash", "new-hash", new Date("2027-02-01T00:00:00Z"));
    expect(res).toBeNull();
    expect(updateMany).toHaveBeenCalledWith(
      expect.objectContaining({
        where: { familyId: "fam-99", revokedAt: null },
      })
    );
  });

  it("enforces dual-gate merit level check in unlockCosmetic transaction", async () => {
    const mockTx = {
      carromProfile: {
        findUnique: vi.fn().mockResolvedValue({ userId: "u-1", playerLevel: 1 }),
      },
      cosmeticUnlock: {
        findUnique: vi.fn().mockResolvedValue(null),
      },
    };
    const mockPrisma = {
      $transaction: vi.fn(async (cb: (tx: unknown) => Promise<unknown>) => cb(mockTx)),
      $disconnect: vi.fn().mockResolvedValue(undefined),
    } as unknown as PrismaClient;

    const store = new PrismaCarromStore("postgresql://mock", undefined, mockPrisma);
    await expect(store.unlockCosmetic("u-1", "striker_obsidian_crown")).rejects.toThrow(
      /Requires Player Level 8/
    );
  });

  it("erases account atomically (marks DELETED, scrubs displayName, wipes OAuth identities, revokes tokens, writes AuditLog)", async () => {
    const userUpdate = vi.fn().mockResolvedValue({});
    const profileUpdateMany = vi.fn().mockResolvedValue({ count: 1 });
    const oauthDeleteMany = vi.fn().mockResolvedValue({ count: 1 });
    const rtUpdateMany = vi.fn().mockResolvedValue({ count: 2 });
    const auditCreate = vi.fn().mockResolvedValue({});

    const mockTx = {
      user: { update: userUpdate },
      carromProfile: { updateMany: profileUpdateMany },
      oAuthIdentity: { deleteMany: oauthDeleteMany },
      refreshToken: { updateMany: rtUpdateMany },
      auditLog: { create: auditCreate },
    };
    const mockPrisma = {
      user: { findUnique: vi.fn().mockResolvedValue({ id: "u-erase", status: "ACTIVE" }) },
      $transaction: vi.fn(async (cb: (tx: unknown) => Promise<unknown>) => cb(mockTx)),
      $disconnect: vi.fn().mockResolvedValue(undefined),
    } as unknown as PrismaClient;

    const store = new PrismaCarromStore("postgresql://mock", undefined, mockPrisma);
    const ok = await store.eraseUserAccount("u-erase");
    expect(ok).toBe(true);
    expect(userUpdate).toHaveBeenCalledTimes(1);
    expect(profileUpdateMany).toHaveBeenCalledTimes(1);
    expect(oauthDeleteMany).toHaveBeenCalledTimes(1);
    expect(rtUpdateMany).toHaveBeenCalledTimes(1);
    expect(auditCreate).toHaveBeenCalledWith(
      expect.objectContaining({
        data: expect.objectContaining({ action: "ACCOUNT_ERASED", userId: "u-erase" }),
      })
    );
  });
});
