import { describe, expect, it } from "vitest";
import { getStandardDatabaseName, runSqliteMigrations } from "./index.js";

describe("@emperor/core-storage", () => {
  it("builds deterministic OS-backup-safe database names", () => {
    expect(getStandardDatabaseName("032", "zero-cloud-envelope-budget")).toBe(
      "emperor_032_zero_cloud_envelope_budget.db"
    );
  });

  it("applies only pending migrations in ascending order", async () => {
    const executed: string[] = [];
    const res = await runSqliteMigrations(
      {
        execAsync: async (sql) => {
          executed.push(sql);
        },
        getFirstAsync: async <T,>() => ({ value: "1" }) as unknown as T
      },
      [
        { version: 1, name: "init", upSql: "CREATE TABLE t1 (id INT);" },
        { version: 3, name: "add_tags", upSql: "CREATE TABLE t3 (id INT);" },
        { version: 2, name: "add_items", upSql: "CREATE TABLE t2 (id INT);" }
      ]
    );
    expect(res).toEqual({ previousVersion: 1, currentVersion: 3, appliedCount: 2 });
    expect(executed.some((s) => s.includes("CREATE TABLE t1"))).toBe(false);
    expect(executed.findIndex((s) => s.includes("t2"))).toBeLessThan(
      executed.findIndex((s) => s.includes("t3"))
    );
  });
});
