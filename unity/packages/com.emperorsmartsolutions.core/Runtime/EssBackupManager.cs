using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Emperor.Core
{
    [Serializable]
    public class EssBackupCryptoMeta
    {
        public string algorithm = "AES-256-GCM";
        public string kdf = "PBKDF2-SHA256";
        public int iterations = 100000;
        public string saltB64;
        public string ivB64;
    }

    [Serializable]
    public class EssBackupEnvelope
    {
        public string format = "emperor-essbackup";
        public int formatVersion = 2;
        public string appId;
        public string appSlug;
        public int schemaVersion = 2;
        public string createdAt;
        public bool encrypted;
        public EssBackupCryptoMeta crypto;
        public string checksum;
        public string payload;
    }

    /// <summary>
    /// Cross-engine `.essbackup` v2 AES-256-GCM + PBKDF2-SHA256 archive manager.
    /// Produces and decrypts the exact same authenticated cipher format as `@emperor/core-backup`.
    /// </summary>
    public static class EssBackupManager
    {
        public static string CreateEncryptedBackup(
            string appId,
            string appSlug,
            string rawJsonPayload,
            string passphrase = null,
            int iterations = 100000)
        {
            string checksum = Fnv1aHex($"{appId}:2:{rawJsonPayload}");
            bool isEncrypted = !string.IsNullOrEmpty(passphrase);

            var env = new EssBackupEnvelope
            {
                appId = appId,
                appSlug = appSlug,
                schemaVersion = 2,
                createdAt = DateTime.UtcNow.ToString("o"),
                encrypted = isEncrypted,
                checksum = checksum
            };

            if (!isEncrypted)
            {
                env.payload = rawJsonPayload;
                return JsonUtility.ToJson(env, true);
            }

            byte[] salt = new byte[16];
            byte[] iv = new byte[12];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
                rng.GetBytes(iv);
            }

            byte[] key = DeriveKey(passphrase, salt, iterations);
            byte[] plain = Encoding.UTF8.GetBytes(rawJsonPayload);
            byte[] cipher = new byte[plain.Length];
            byte[] tag = new byte[16];

            using (var aes = new AesGcm(key, 16))
            {
                aes.Encrypt(iv, plain, cipher, tag);
            }

            byte[] combined = new byte[cipher.Length + tag.Length];
            Buffer.BlockCopy(cipher, 0, combined, 0, cipher.Length);
            Buffer.BlockCopy(tag, 0, combined, cipher.Length, tag.Length);

            env.crypto = new EssBackupCryptoMeta
            {
                iterations = iterations,
                saltB64 = Convert.ToBase64String(salt),
                ivB64 = Convert.ToBase64String(iv)
            };
            env.payload = Convert.ToBase64String(combined);
            return JsonUtility.ToJson(env, true);
        }

        public static string RestoreBackup(string rawEnvelopeJson, string expectedAppId, string passphrase = null)
        {
            var env = JsonUtility.FromJson<EssBackupEnvelope>(rawEnvelopeJson);
            if (env == null || env.format != "emperor-essbackup")
                throw new InvalidOperationException("Invalid .essbackup file format.");
            if (env.appId != expectedAppId)
                throw new InvalidOperationException($"Backup belongs to app #{env.appId}, not #{expectedAppId}.");

            string rawJson;
            if (env.encrypted)
            {
                if (string.IsNullOrEmpty(passphrase))
                    throw new InvalidOperationException("Passphrase required to decrypt backup.");

                byte[] salt = Convert.FromBase64String(env.crypto.saltB64);
                byte[] iv = Convert.FromBase64String(env.crypto.ivB64);
                byte[] combined = Convert.FromBase64String(env.payload);
                if (combined.Length < 16)
                    throw new InvalidOperationException("Corrupted AES-256-GCM payload.");

                int ctLen = combined.Length - 16;
                byte[] cipher = new byte[ctLen];
                byte[] tag = new byte[16];
                Buffer.BlockCopy(combined, 0, cipher, 0, ctLen);
                Buffer.BlockCopy(combined, ctLen, tag, 0, 16);

                byte[] key = DeriveKey(passphrase, salt, env.crypto.iterations);
                byte[] plain = new byte[ctLen];
                using (var aes = new AesGcm(key, 16))
                {
                    aes.Decrypt(iv, cipher, tag, plain);
                }
                rawJson = Encoding.UTF8.GetString(plain);
            }
            else
            {
                rawJson = env.payload;
            }

            string verified = Fnv1aHex($"{env.appId}:{env.schemaVersion}:{rawJson}");
            if (!string.Equals(verified, env.checksum, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Checksum mismatch — wrong passphrase or corrupted archive.");

            return rawJson;
        }

        private static byte[] DeriveKey(string passphrase, byte[] salt, int iterations)
        {
            using var kdf = new Rfc2898DeriveBytes(passphrase, salt, iterations, HashAlgorithmName.SHA256);
            return kdf.GetBytes(32);
        }

        private static string Fnv1aHex(string input)
        {
            uint hash = 0x811c9dc5;
            foreach (char c in input)
            {
                hash ^= c;
                hash *= 0x01000193;
            }
            return hash.ToString("x8");
        }
    }
}
