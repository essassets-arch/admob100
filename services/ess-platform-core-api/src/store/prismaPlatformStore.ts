import crypto from "node:crypto";
import { PrismaClient } from "@prisma/client";
import type { ExecutableGameBible } from "@emperor/ess-game-shared";
import type { PlatformEnv } from "../config/env.js";
import {
  PlatformCoreStore,
  type AdminAuditRecord,
  type BibleVersionEntry,
  type DoubleEntryRecord,
  type GlobalBanRecord,
} from "./platformStore.js";

export interface IPrismaTxClient {
  $queryRawUnsafe<T = unknown>(query: string, ...values: unknown[]): Promise<T>;
  $executeRawUnsafe(query: string, ...values: unknown[]): Promise<number>;
}

export interface IPrismaPlatformClient {
  $transaction<T>(fn: (tx: IPrismaTxClient) => Promise<T>): Promise<T>;
  $executeRawUnsafe(query: string, ...values: unknown[]): Promise<number>;
  $disconnect(): Promise<void>;
}

export type IPlatformCoreStore = PlatformCoreStore;

export class PrismaPlatformCoreStore extends PlatformCoreStore {
  public override readonly storageMode = "prisma" as const;
  private readonly prisma: IPrismaPlatformClient;

  constructor(env: PlatformEnv, customClient?: IPrismaPlatformClient) {
    super(env);
    this.prisma = customClient ?? (new PrismaClient() as unknown as IPrismaPlatformClient);
  }

  override async transferDoubleEntry(params: {
    gameId: string;
    debitAccount: string;
    creditAccount: string;
    currency: string;
    amountMinor: number;
    reason: string;
    idempotencyKey: string;
    actorId: string | null;
  }): Promise<{ ok: true; entry: DoubleEntryRecord; replay: boolean } | { ok: false; code: string }> {
    if (!Number.isInteger(params.amountMinor) || params.amountMinor <= 0) {
      return { ok: false, code: "INVALID_INTEGER_AMOUNT" };
    }

    const playerIdsToLock: string[] = [];
    if (params.debitAccount.startsWith("player:")) {
      playerIdsToLock.push(params.debitAccount.slice("player:".length));
    }
    if (params.creditAccount.startsWith("player:")) {
      const cid = params.creditAccount.slice("player:".length);
      if (!playerIdsToLock.includes(cid)) playerIdsToLock.push(cid);
    }
    playerIdsToLock.sort();

    return this.prisma.$transaction(async (tx) => {
      const existingRows = await tx.$queryRawUnsafe<Array<{
        id: string;
        tx_group_id: string;
        game_id: string;
        debit_account: string;
        credit_account: string;
        currency: string;
        amount_minor: bigint | number | string;
        reason: string;
        idempotency_key: string;
        actor_id: string | null;
        created_at: Date | string;
      }>>(
        `SELECT id, tx_group_id, game_id, debit_account, credit_account, currency, amount_minor, reason, idempotency_key, actor_id, created_at
         FROM double_entry_ledger
         WHERE game_id = $1 AND idempotency_key = $2
         LIMIT 1`,
        params.gameId,
        params.idempotencyKey,
      );

      if (existingRows.length > 0) {
        const row = existingRows[0];
        return {
          ok: true,
          replay: true,
          entry: {
            id: row.id,
            txGroupId: row.tx_group_id,
            gameId: row.game_id,
            debitAccount: row.debit_account,
            creditAccount: row.credit_account,
            currency: row.currency,
            amountMinor: Number(row.amount_minor),
            reason: row.reason,
            idempotencyKey: row.idempotency_key,
            actorId: row.actor_id,
            createdAt: typeof row.created_at === "string" ? row.created_at : row.created_at.toISOString(),
          },
        };
      }

      const lockedBalances = new Map<string, { balanceMinor: bigint; frozen: boolean }>();
      for (const uid of playerIdsToLock) {
        await tx.$executeRawUnsafe(
          `INSERT INTO wallet_accounts (id, game_id, user_id, currency, balance_minor, frozen, updated_at)
           VALUES ($1::uuid, $2, $3::uuid, $4, 0, false, NOW())
           ON CONFLICT (game_id, user_id, currency) DO NOTHING`,
          crypto.randomUUID(),
          params.gameId,
          uid,
          params.currency,
        );
        const rows = await tx.$queryRawUnsafe<Array<{ balance_minor: bigint | string | number; frozen: boolean }>>(
          `SELECT balance_minor, frozen
           FROM wallet_accounts
           WHERE game_id = $1 AND user_id = $2::uuid AND currency = $3
           FOR UPDATE`,
          params.gameId,
          uid,
          params.currency,
        );
        const row = rows[0] ?? { balance_minor: 0n, frozen: false };
        lockedBalances.set(uid, { balanceMinor: BigInt(row.balance_minor), frozen: Boolean(row.frozen) });
      }

      const amt = BigInt(params.amountMinor);
      if (params.debitAccount.startsWith("player:")) {
        const debitUid = params.debitAccount.slice("player:".length);
        const state = lockedBalances.get(debitUid);
        if (!state) return { ok: false, code: "WALLET_NOT_FOUND" };
        if (state.frozen) return { ok: false, code: "WALLET_FROZEN" };
        if (state.balanceMinor < amt) return { ok: false, code: "INSUFFICIENT_BALANCE" };
        const nextBal = state.balanceMinor - amt;
        await tx.$executeRawUnsafe(
          `UPDATE wallet_accounts SET balance_minor = $1, updated_at = NOW()
           WHERE game_id = $2 AND user_id = $3::uuid AND currency = $4`,
          nextBal.toString(),
          params.gameId,
          debitUid,
          params.currency,
        );
        this.walletBalances.set(`${params.gameId}:${debitUid}:${params.currency}`, nextBal);
      }

      if (params.creditAccount.startsWith("player:")) {
        const creditUid = params.creditAccount.slice("player:".length);
        const state = lockedBalances.get(creditUid) ?? { balanceMinor: 0n, frozen: false };
        const nextBal = state.balanceMinor + amt;
        await tx.$executeRawUnsafe(
          `UPDATE wallet_accounts SET balance_minor = $1, updated_at = NOW()
           WHERE game_id = $2 AND user_id = $3::uuid AND currency = $4`,
          nextBal.toString(),
          params.gameId,
          creditUid,
          params.currency,
        );
        this.walletBalances.set(`${params.gameId}:${creditUid}:${params.currency}`, nextBal);
      }

      const entry: DoubleEntryRecord = {
        id: crypto.randomUUID(),
        txGroupId: crypto.randomUUID(),
        gameId: params.gameId,
        debitAccount: params.debitAccount,
        creditAccount: params.creditAccount,
        currency: params.currency,
        amountMinor: params.amountMinor,
        reason: params.reason,
        idempotencyKey: params.idempotencyKey,
        actorId: params.actorId,
        createdAt: new Date().toISOString(),
      };

      await tx.$executeRawUnsafe(
        `INSERT INTO double_entry_ledger
         (id, tx_group_id, game_id, debit_account, credit_account, currency, amount_minor, reason, idempotency_key, actor_id, created_at)
         VALUES ($1::uuid, $2::uuid, $3, $4, $5, $6, $7, $8, $9, $10, $11::timestamptz)`,
        entry.id,
        entry.txGroupId,
        entry.gameId,
        entry.debitAccount,
        entry.creditAccount,
        entry.currency,
        entry.amountMinor.toString(),
        entry.reason,
        entry.idempotencyKey,
        entry.actorId,
        entry.createdAt,
      );

      this.ledgerIdempotency.set(`${params.gameId}:${params.idempotencyKey}`, entry);
      this.ledger.unshift(entry);
      if (this.ledger.length > 5000) this.ledger.pop();
      return { ok: true, entry, replay: false };
    });
  }

  override publishNewBible(gameId: string, bible: ExecutableGameBible, actorEmail: string): BibleVersionEntry {
    const entry = super.publishNewBible(gameId, bible, actorEmail);
    void this.prisma
      .$executeRawUnsafe(
        `INSERT INTO game_bible_versions (id, game_id, version, status, bible_json, published_by, created_at)
         VALUES ($1::uuid, $2, $3, $4, $5::jsonb, $6, $7::timestamptz)
         ON CONFLICT (game_id, version) DO UPDATE SET status = EXCLUDED.status, bible_json = EXCLUDED.bible_json`,
        crypto.randomUUID(),
        gameId,
        entry.version,
        entry.status,
        JSON.stringify(entry.bible),
        actorEmail,
        entry.publishedAt,
      )
      .catch(() => undefined);
    return entry;
  }

  override revokeGlobalBan(banId: string): GlobalBanRecord | null {
    const ban = super.revokeGlobalBan(banId);
    if (ban) {
      void this.prisma
        .$executeRawUnsafe(`UPDATE global_bans SET active = false WHERE id = $1::uuid`, ban.id)
        .catch(() => undefined);
    }
    return ban;
  }

  override recordAdminAudit(params: Omit<AdminAuditRecord, "id" | "createdAt">): AdminAuditRecord {
    const rec = super.recordAdminAudit(params);
    void this.prisma
      .$executeRawUnsafe(
        `INSERT INTO admin_audit_logs
         (id, actor_id, role, game_id, action, target_type, target_id, before_json, after_json, reason, ip_hash, created_at)
         VALUES ($1::uuid, $2, $3, $4, $5, $6, $7, $8::jsonb, $9::jsonb, $10, $11, $12::timestamptz)`,
        rec.id,
        rec.actorId,
        rec.role,
        rec.gameId,
        rec.action,
        rec.targetType,
        rec.targetId,
        rec.beforeJson ? JSON.stringify(rec.beforeJson) : null,
        rec.afterJson ? JSON.stringify(rec.afterJson) : null,
        rec.reason,
        rec.ipHash,
        rec.createdAt,
      )
      .catch(() => undefined);
    return rec;
  }

  override async close(): Promise<void> {
    await this.prisma.$disconnect().catch(() => undefined);
  }
}

export function createPlatformCoreStore(env: PlatformEnv, customClient?: IPrismaPlatformClient): PlatformCoreStore {
  if (customClient || (env.DATABASE_URL && env.DATABASE_URL.trim().length > 0)) {
    return new PrismaPlatformCoreStore(env, customClient);
  }
  return new PlatformCoreStore(env);
}
