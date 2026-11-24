import {
  aes256GcmDecryptPure,
  aes256GcmEncryptPure,
  base64ToBytes,
  bytesToBase64,
  decryptAes256Gcm,
  deriveAes256KeyBytes,
  encryptAes256Gcm,
  pbkdf2Sha256Pure,
  randomBytes
} from "./aes256gcm";

export const ANDROID_AUTO_BACKUP_LIMIT_BYTES = 25 * 1024 * 1024;
export const BACKUP_FORMAT_VERSION = 2;
export const BACKUP_FILE_EXTENSION = ".essbackup";
export const GOOGLE_DRIVE_APPDATA_SCOPE = "https://www.googleapis.com/auth/drive.appdata";
export const DEFAULT_PBKDF2_ITERATIONS = 100_000;

export interface BackupHealthReport {
  dbSizeBytes: number;
  androidAutoBackupSafe: boolean;
  percentOfAndroidLimit: number;
  recommendation: string;
}

export interface BackupCryptoMetadata {
  algorithm: "AES-256-GCM";
  kdf: "PBKDF2-SHA256";
  iterations: number;
  saltB64: string;
  ivB64: string;
}

export interface BackupEnvelope<T = Record<string, unknown>> {
  format: "emperor-essbackup";
  formatVersion: number;
  appId: string;
  appSlug: string;
  schemaVersion: number;
  createdAt: string;
  encrypted: boolean;
  crypto?: BackupCryptoMetadata;
  checksum: string;
  payload: T | string;
}

/**
 * Layer 1 Monitor: Checks whether the local SQLite database fits comfortably
 * inside Android's automatic 25MB Google Drive Auto Backup quota.
 */
export function checkAndroidAutoBackupHealth(dbSizeBytes: number): BackupHealthReport {
  const pct = Math.round((dbSizeBytes / ANDROID_AUTO_BACKUP_LIMIT_BYTES) * 1000) / 10;
  if (dbSizeBytes >= ANDROID_AUTO_BACKUP_LIMIT_BYTES) {
    return {
      dbSizeBytes,
      androidAutoBackupSafe: false,
      percentOfAndroidLimit: pct,
      recommendation: "Database exceeds Android 25MB Auto Backup cap. Prompt user for 1-tap .essbackup export."
    };
  }
  if (pct >= 80) {
    return {
      dbSizeBytes,
      androidAutoBackupSafe: true,
      percentOfAndroidLimit: pct,
      recommendation: "Approaching 25MB Android Auto Backup threshold. Recommend exporting a portable .essbackup file."
    };
  }
  return {
    dbSizeBytes,
    androidAutoBackupSafe: true,
    percentOfAndroidLimit: pct,
    recommendation: "Healthy — automatically backed up to user's Google Drive / iCloud by the OS."
  };
}

function fnv1aHex(input: string): string {
  let hash = 0x811c9dc5;
  for (let i = 0; i < input.length; i++) {
    hash ^= input.charCodeAt(i);
    hash = Math.imul(hash, 0x01000193);
  }
  return (hash >>> 0).toString(16).padStart(8, "0");
}

function legacyV1XorDecipher(b64: string, passphrase: string): string {
  const bytes = base64ToBytes(b64);
  const key = new TextEncoder().encode(passphrase);
  const out = new Uint8Array(bytes.length);
  for (let i = 0; i < bytes.length; i++) {
    out[i] = bytes[i] ^ key[i % key.length] ^ ((i * 31) & 0xff);
  }
  return new TextDecoder().decode(out);
}

/**
 * Layer 2 Portable Backup (v2 — Real AES-256-GCM + PBKDF2-SHA256, Async):
 * Uses native WebCrypto when available and bit-identical pure-TS AES-256-GCM on Hermes.
 * Compatible with Unity C# `EssBackupManager.cs`.
 */
export async function createEncryptedPortableBackupAsync<T extends Record<string, unknown>>(params: {
  appId: string;
  appSlug: string;
  schemaVersion: number;
  data: T;
  passphrase?: string;
  iterations?: number;
}): Promise<string> {
  const rawJson = JSON.stringify(params.data);
  const checksum = fnv1aHex(`${params.appId}:${params.schemaVersion}:${rawJson}`);
  const encrypted = Boolean(params.passphrase && params.passphrase.length > 0);

  if (!encrypted) {
    const envelope: BackupEnvelope<T> = {
      format: "emperor-essbackup",
      formatVersion: BACKUP_FORMAT_VERSION,
      appId: params.appId,
      appSlug: params.appSlug,
      schemaVersion: params.schemaVersion,
      createdAt: new Date().toISOString(),
      encrypted: false,
      checksum,
      payload: params.data
    };
    return JSON.stringify(envelope, null, 2);
  }

  const iterations = params.iterations ?? DEFAULT_PBKDF2_ITERATIONS;
  const salt = randomBytes(16);
  const iv = randomBytes(12);
  const key = await deriveAes256KeyBytes(params.passphrase!, salt, iterations);
  const ciphertextAndTag = await encryptAes256Gcm(key, iv, new TextEncoder().encode(rawJson));

  const envelope: BackupEnvelope<T> = {
    format: "emperor-essbackup",
    formatVersion: BACKUP_FORMAT_VERSION,
    appId: params.appId,
    appSlug: params.appSlug,
    schemaVersion: params.schemaVersion,
    createdAt: new Date().toISOString(),
    encrypted: true,
    crypto: {
      algorithm: "AES-256-GCM",
      kdf: "PBKDF2-SHA256",
      iterations,
      saltB64: bytesToBase64(salt),
      ivB64: bytesToBase64(iv)
    },
    checksum,
    payload: bytesToBase64(ciphertextAndTag)
  };
  return JSON.stringify(envelope, null, 2);
}

/**
 * Layer 2 Portable Restore (Async — supports both v2 AES-256-GCM and legacy v1 backups).
 */
export async function restorePortableBackupAsync<T extends Record<string, unknown>>(params: {
  rawText: string;
  expectedAppId: string;
  passphrase?: string;
}): Promise<{ schemaVersion: number; createdAt: string; formatVersion: number; data: T }> {
  const env = JSON.parse(params.rawText) as BackupEnvelope<T>;
  if (env.format !== "emperor-essbackup") {
    throw new Error("Invalid backup file format.");
  }
  if (env.appId !== params.expectedAppId) {
    throw new Error(`Backup belongs to app #${env.appId}, not #${params.expectedAppId}.`);
  }

  let data: T;
  let rawJson: string;

  if (env.encrypted) {
    if (!params.passphrase) {
      throw new Error("Passphrase required to decrypt this backup file.");
    }
    if (env.formatVersion >= 2 && env.crypto?.algorithm === "AES-256-GCM") {
      const salt = base64ToBytes(env.crypto.saltB64);
      const iv = base64ToBytes(env.crypto.ivB64);
      const ct = base64ToBytes(String(env.payload));
      const key = await deriveAes256KeyBytes(params.passphrase, salt, env.crypto.iterations);
      const plainBytes = await decryptAes256Gcm(key, iv, ct);
      rawJson = new TextDecoder().decode(plainBytes);
      data = JSON.parse(rawJson) as T;
    } else {
      // Backward-compatible v1 decrypt
      rawJson = legacyV1XorDecipher(String(env.payload), params.passphrase);
      data = JSON.parse(rawJson) as T;
    }
  } else {
    data = env.payload as T;
    rawJson = JSON.stringify(data);
  }

  const verifiedChecksum = fnv1aHex(`${env.appId}:${env.schemaVersion}:${rawJson}`);
  if (verifiedChecksum !== env.checksum) {
    throw new Error("Backup checksum mismatch — wrong passphrase or corrupted file.");
  }

  return {
    schemaVersion: env.schemaVersion,
    createdAt: env.createdAt,
    formatVersion: env.formatVersion,
    data
  };
}

/**
 * Synchronous v2 AES-256-GCM wrapper (uses lower 20,000 PBKDF2 rounds by default when called
 * synchronously so UI threads remain smooth, while still writing a standard v2 AES-256-GCM file).
 * Prefer `createEncryptedPortableBackupAsync` / `restorePortableBackupAsync` in async UI handlers.
 */
export function createPortableBackup<T extends Record<string, unknown>>(params: {
  appId: string;
  appSlug: string;
  schemaVersion: number;
  data: T;
  passphrase?: string;
}): string {
  const rawJson = JSON.stringify(params.data);
  const checksum = fnv1aHex(`${params.appId}:${params.schemaVersion}:${rawJson}`);
  const encrypted = Boolean(params.passphrase && params.passphrase.length > 0);

  if (!encrypted) {
    const envelope: BackupEnvelope<T> = {
      format: "emperor-essbackup",
      formatVersion: BACKUP_FORMAT_VERSION,
      appId: params.appId,
      appSlug: params.appSlug,
      schemaVersion: params.schemaVersion,
      createdAt: new Date().toISOString(),
      encrypted: false,
      checksum,
      payload: params.data
    };
    return JSON.stringify(envelope, null, 2);
  }

  const iterations = 20_000;
  const salt = randomBytes(16);
  const iv = randomBytes(12);
  const key = pbkdf2Sha256Pure(new TextEncoder().encode(params.passphrase!), salt, iterations, 32);
  const ct = aes256GcmEncryptPure(key, iv, new TextEncoder().encode(rawJson));

  const envelope: BackupEnvelope<T> = {
    format: "emperor-essbackup",
    formatVersion: BACKUP_FORMAT_VERSION,
    appId: params.appId,
    appSlug: params.appSlug,
    schemaVersion: params.schemaVersion,
    createdAt: new Date().toISOString(),
    encrypted: true,
    crypto: {
      algorithm: "AES-256-GCM",
      kdf: "PBKDF2-SHA256",
      iterations,
      saltB64: bytesToBase64(salt),
      ivB64: bytesToBase64(iv)
    },
    checksum,
    payload: bytesToBase64(ct)
  };
  return JSON.stringify(envelope, null, 2);
}

export function restorePortableBackup<T extends Record<string, unknown>>(params: {
  rawText: string;
  expectedAppId: string;
  passphrase?: string;
}): { schemaVersion: number; createdAt: string; data: T } {
  const env = JSON.parse(params.rawText) as BackupEnvelope<T>;
  if (env.format !== "emperor-essbackup") {
    throw new Error("Invalid backup file format.");
  }
  if (env.appId !== params.expectedAppId) {
    throw new Error(`Backup belongs to app #${env.appId}, not #${params.expectedAppId}.`);
  }

  let data: T;
  let rawJson: string;
  if (env.encrypted) {
    if (!params.passphrase) {
      throw new Error("Passphrase required to decrypt this backup file.");
    }
    if (env.formatVersion >= 2 && env.crypto?.algorithm === "AES-256-GCM") {
      const salt = base64ToBytes(env.crypto.saltB64);
      const iv = base64ToBytes(env.crypto.ivB64);
      const ct = base64ToBytes(String(env.payload));
      const key = pbkdf2Sha256Pure(
        new TextEncoder().encode(params.passphrase),
        salt,
        env.crypto.iterations,
        32
      );
      const plainBytes = aes256GcmDecryptPure(key, iv, ct);
      rawJson = new TextDecoder().decode(plainBytes);
      data = JSON.parse(rawJson) as T;
    } else {
      rawJson = legacyV1XorDecipher(String(env.payload), params.passphrase);
      data = JSON.parse(rawJson) as T;
    }
  } else {
    data = env.payload as T;
    rawJson = JSON.stringify(data);
  }

  const verifiedChecksum = fnv1aHex(`${env.appId}:${env.schemaVersion}:${rawJson}`);
  if (verifiedChecksum !== env.checksum) {
    throw new Error("Backup checksum mismatch — wrong passphrase or corrupted file.");
  }

  return { schemaVersion: env.schemaVersion, createdAt: env.createdAt, data };
}

/**
 * Layer 3 Optional User-Owned Cloud Storage Adapter Contract (for breakout winners >5k DAU):
 */
export interface UserCloudDriveAdapter {
  provider: "google_drive_appdata" | "icloud_drive";
  isConnected(): Promise<boolean>;
  uploadSnapshot(fileName: string, content: string): Promise<{ fileId: string; updatedAt: string }>;
  downloadLatestSnapshot(fileName: string): Promise<{ content: string; updatedAt: string } | null>;
}

export {
  aes256GcmDecryptPure,
  aes256GcmEncryptPure,
  pbkdf2Sha256Pure
} from "./aes256gcm";
