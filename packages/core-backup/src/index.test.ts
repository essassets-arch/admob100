import { describe, expect, it } from "vitest";
import {
  aes256GcmDecryptPure,
  aes256GcmEncryptPure,
  ANDROID_AUTO_BACKUP_LIMIT_BYTES,
  checkAndroidAutoBackupHealth,
  createEncryptedPortableBackupAsync,
  createPortableBackup,
  pbkdf2Sha256Pure,
  restorePortableBackup,
  restorePortableBackupAsync
} from "./index.js";

describe("@emperor/core-backup (v2 AES-256-GCM)", () => {
  it("flags when SQLite approaches or exceeds Android 25MB auto-backup limit", () => {
    expect(checkAndroidAutoBackupHealth(5 * 1024 * 1024).androidAutoBackupSafe).toBe(true);
    expect(checkAndroidAutoBackupHealth(ANDROID_AUTO_BACKUP_LIMIT_BYTES + 1).androidAutoBackupSafe).toBe(false);
  });

  it("round-trips async AES-256-GCM + PBKDF2-SHA256 .essbackup v2 and rejects wrong passphrases", async () => {
    const raw = await createEncryptedPortableBackupAsync({
      appId: "001",
      appSlug: "nonogram-studio-offline",
      schemaVersion: 3,
      data: { solved: 42, playerName: "KyotoMaster" },
      passphrase: "emperor-strong-passphrase",
      iterations: 20_000
    });

    const parsed = JSON.parse(raw);
    expect(parsed.formatVersion).toBe(2);
    expect(parsed.crypto.algorithm).toBe("AES-256-GCM");
    expect(parsed.crypto.kdf).toBe("PBKDF2-SHA256");

    const restored = await restorePortableBackupAsync<{ solved: number; playerName: string }>({
      rawText: raw,
      expectedAppId: "001",
      passphrase: "emperor-strong-passphrase"
    });
    expect(restored.data.solved).toBe(42);
    expect(restored.data.playerName).toBe("KyotoMaster");

    await expect(
      restorePortableBackupAsync({
        rawText: raw,
        expectedAppId: "001",
        passphrase: "wrong-password"
      })
    ).rejects.toThrow();
  });

  it("proves bit-for-bit interoperability between pure-TS AES-256-GCM and native WebCrypto", async () => {
    const salt = new Uint8Array(16).fill(7);
    const iv = new Uint8Array(12).fill(3);
    const plaintext = new TextEncoder().encode('{"streak":14,"coins":850}');

    const keyPure = pbkdf2Sha256Pure(new TextEncoder().encode("cross-engine"), salt, 1000, 32);
    const ctPure = aes256GcmEncryptPure(keyPure, iv, plaintext);

    // Decrypt pure-TS ciphertext using Node native WebCrypto!
    const webKey = await globalThis.crypto.subtle.importKey(
      "raw",
      keyPure as BufferSource,
      "AES-GCM",
      false,
      ["encrypt", "decrypt"]
    );
    const webDecrypted = new Uint8Array(
      await globalThis.crypto.subtle.decrypt(
        { name: "AES-GCM", iv: iv as BufferSource, tagLength: 128 },
        webKey,
        ctPure as BufferSource
      )
    );
    expect(new TextDecoder().decode(webDecrypted)).toBe('{"streak":14,"coins":850}');

    // Encrypt with Node native WebCrypto and decrypt with pure-TS!
    const webEncrypted = new Uint8Array(
      await globalThis.crypto.subtle.encrypt(
        { name: "AES-GCM", iv: iv as BufferSource, tagLength: 128 },
        webKey,
        plaintext as BufferSource
      )
    );
    const pureDecrypted = aes256GcmDecryptPure(keyPure, iv, webEncrypted);
    expect(new TextDecoder().decode(pureDecrypted)).toBe('{"streak":14,"coins":850}');
  });

  it("round-trips synchronous AES-256-GCM backup and blocks mismatched app IDs", () => {
    const raw = createPortableBackup({
      appId: "091",
      appSlug: "creator-teleprompter-studio",
      schemaVersion: 2,
      data: { scripts: [{ title: "Launch Hook" }] },
      passphrase: "studio-key"
    });

    const restored = restorePortableBackup<{ scripts: Array<{ title: string }> }>({
      rawText: raw,
      expectedAppId: "091",
      passphrase: "studio-key"
    });
    expect(restored.data.scripts[0].title).toBe("Launch Hook");

    expect(() => restorePortableBackup({ rawText: raw, expectedAppId: "001", passphrase: "studio-key" })).toThrow();
  });
});
