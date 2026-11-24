export interface SqliteExecutor {
  execAsync(sql: string): Promise<void>;
  getFirstAsync<T>(sql: string, params?: unknown[]): Promise<T | null>;
}

export interface Migration {
  version: number;
  name: string;
  upSql: string;
}

/**
 * Generates an OS-Auto-Backup-safe database filename for expo-sqlite.
 * Keeping SQLite files inside standard app internal storage guarantees
 * Android Auto Backup (Google Drive <= 25MB) and iOS iCloud Backup cover user data automatically.
 */
export function getStandardDatabaseName(appId: string, slug: string): string {
  const safeSlug = slug.replace(/[^a-z0-9]/gi, "_").toLowerCase();
  return `emperor_${appId}_${safeSlug}.db`;
}

export async function runSqliteMigrations(
  db: SqliteExecutor,
  migrations: Migration[]
): Promise<{ previousVersion: number; currentVersion: number; appliedCount: number }> {
  await db.execAsync(
    `CREATE TABLE IF NOT EXISTS _emperor_meta (key TEXT PRIMARY KEY NOT NULL, value TEXT NOT NULL);`
  );
  const row = await db.getFirstAsync<{ value: string }>(
    `SELECT value FROM _emperor_meta WHERE key = 'schema_version';`
  );
  const previousVersion = row ? parseInt(row.value, 10) || 0 : 0;

  const pending = [...migrations]
    .sort((a, b) => a.version - b.version)
    .filter((m) => m.version > previousVersion);

  let currentVersion = previousVersion;
  for (const m of pending) {
    await db.execAsync(m.upSql);
    await db.execAsync(
      `INSERT OR REPLACE INTO _emperor_meta (key, value) VALUES ('schema_version', '${m.version}');`
    );
    currentVersion = m.version;
  }

  return { previousVersion, currentVersion, appliedCount: pending.length };
}
