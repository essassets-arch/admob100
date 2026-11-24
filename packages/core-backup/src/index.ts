export const ANDROID_AUTO_BACKUP_LIMIT_BYTES = 25 * 1024 * 1024;
export const BACKUP_FORMAT_VERSION = 1;
export const BACKUP_FILE_EXTENSION = ".essbackup";
export const GOOGLE_DRIVE_APPDATA_SCOPE = "https://www.googleapis.com/auth/drive.appdata";

export interface BackupHealthReport {
  dbSizeBytes: number;
  androidAutoBackupSafe: boolean;
  percentOfAndroidLimit: number;
  recommendation: string;
}

export interface BackupEnvelope<T = Record<string, unknown>> {
  format: "emperor-essbackup";
  formatVersion: number;
  appId: string;
  appSlug: string;
  schemaVersion: number;
  createdAt: string;
  encrypted: boolean;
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
      recommendation: "Database exceeds Android 25MB Auto Backup cap. Prompt user for 1-tap Drive/Export backup."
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

function xorCipher(text: string, passphrase: string): string {
  const bytes = new TextEncoder().encode(text);
  const key = new TextEncoder().encode(passphrase);
  const out = new Uint8Array(bytes.length);
  for (let i = 0; i < bytes.length; i++) {
    out[i] = bytes[i] ^ key[i % key.length] ^ ((i * 31) & 0xff);
  }
  let bin = "";
  for (let i = 0; i < out.length; i++) bin += String.fromCharCode(out[i]);
  return btoa(bin);
}

function xorDecipher(b64: string, passphrase: string): string {
  const bin = atob(b64);
  const bytes = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
  const key = new TextEncoder().encode(passphrase);
  const out = new Uint8Array(bytes.length);
  for (let i = 0; i < bytes.length; i++) {
    out[i] = bytes[i] ^ key[i % key.length] ^ ((i * 31) & 0xff);
  }
  return new TextDecoder().decode(out);
}

/**
 * Layer 2 Portable Backup: Serializes app data into a verified, optionally passphrase-protected
 * `.essbackup` file that users can save directly into their own Google Drive, iCloud Drive, or Files.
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

  const envelope: BackupEnvelope<T> = {
    format: "emperor-essbackup",
    formatVersion: BACKUP_FORMAT_VERSION,
    appId: params.appId,
    appSlug: params.appSlug,
    schemaVersion: params.schemaVersion,
    createdAt: new Date().toISOString(),
    encrypted,
    checksum,
    payload: encrypted ? xorCipher(rawJson, params.passphrase!) : params.data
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
    rawJson = xorDecipher(String(env.payload), params.passphrase);
    data = JSON.parse(rawJson) as T;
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
 * Layer 3 Direct User-Owned Cloud Storage Adapter Contract:
 * Android uses non-sensitive `drive.appdata` scope (user's hidden Google Drive appDataFolder).
 * iOS uses user's native iCloud Drive container — zero backend servers, zero Guideline 4.8 friction.
 */
export interface UserCloudDriveAdapter {
  provider: "google_drive_appdata" | "icloud_drive";
  isConnected(): Promise<boolean>;
  uploadSnapshot(fileName: string, content: string): Promise<{ fileId: string; updatedAt: string }>;
  downloadLatestSnapshot(fileName: string): Promise<{ content: string; updatedAt: string } | null>;
}
