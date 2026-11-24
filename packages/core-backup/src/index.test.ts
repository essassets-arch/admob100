import { describe, expect, it } from "vitest";
import {
  ANDROID_AUTO_BACKUP_LIMIT_BYTES,
  checkAndroidAutoBackupHealth,
  createPortableBackup,
  restorePortableBackup
} from "./index.js";

describe("@emperor/core-backup", () => {
  it("flags when SQLite approaches or exceeds Android 25MB auto-backup limit", () => {
    expect(checkAndroidAutoBackupHealth(5 * 1024 * 1024).androidAutoBackupSafe).toBe(true);
    expect(checkAndroidAutoBackupHealth(ANDROID_AUTO_BACKUP_LIMIT_BYTES + 1).androidAutoBackupSafe).toBe(false);
  });

  it("round-trips passphrase-encrypted .essbackup files and rejects wrong passphrases", () => {
    const raw = createPortableBackup({
      appId: "032",
      appSlug: "zero-cloud-envelope-budget",
      schemaVersion: 2,
      data: { envelopes: [{ name: "Groceries", limit: 450 }] },
      passphrase: "my-secret-passphrase"
    });

    const restored = restorePortableBackup<{ envelopes: Array<{ name: string; limit: number }> }>({
      rawText: raw,
      expectedAppId: "032",
      passphrase: "my-secret-passphrase"
    });
    expect(restored.data.envelopes[0].limit).toBe(450);

    expect(() =>
      restorePortableBackup({
        rawText: raw,
        expectedAppId: "032",
        passphrase: "wrong-password"
      })
    ).toThrow();
  });

  it("blocks restoring a backup from a different Emperor app ID", () => {
    const raw = createPortableBackup({
      appId: "001",
      appSlug: "nonogram-studio-offline",
      schemaVersion: 1,
      data: { solved: 42 }
    });
    expect(() => restorePortableBackup({ rawText: raw, expectedAppId: "032" })).toThrow();
  });
});
