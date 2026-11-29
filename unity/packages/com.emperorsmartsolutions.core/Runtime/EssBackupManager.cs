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

            EncryptAes256Gcm(key, iv, plain, cipher, tag);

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
                DecryptAes256Gcm(key, iv, cipher, tag, plain);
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

        private static void EncryptAes256Gcm(byte[] key, byte[] iv, byte[] plain, byte[] cipher, byte[] tag)
        {
            try
            {
                using var aes = new AesGcm(key);
                aes.Encrypt(iv, plain, cipher, tag);
                return;
            }
            catch (PlatformNotSupportedException) { }

            // Managed NIST SP 800-38D AES-256-GCM fallback for Mono Editor & Unity WebGL Wasm
            using var aesAlg = Aes.Create();
            aesAlg.KeySize = 256;
            aesAlg.Key = key;
            aesAlg.Mode = CipherMode.ECB;
            aesAlg.Padding = PaddingMode.None;
            using var enc = aesAlg.CreateEncryptor();

            byte[] h = new byte[16];
            enc.TransformBlock(new byte[16], 0, 16, h, 0);

            byte[] j0 = BuildJ0(iv);
            GctrXor(enc, j0, plain, cipher);
            byte[] ghash = ComputeGhash(h, cipher);
            byte[] s = new byte[16];
            enc.TransformBlock(j0, 0, 16, s, 0);
            for (int i = 0; i < 16; i++) tag[i] = (byte)(ghash[i] ^ s[i]);
        }

        private static void DecryptAes256Gcm(byte[] key, byte[] iv, byte[] cipher, byte[] tag, byte[] plain)
        {
            try
            {
                using var aes = new AesGcm(key);
                aes.Decrypt(iv, cipher, tag, plain);
                return;
            }
            catch (PlatformNotSupportedException) { }

            // Managed NIST SP 800-38D AES-256-GCM verify-then-decrypt fallback
            using var aesAlg = Aes.Create();
            aesAlg.KeySize = 256;
            aesAlg.Key = key;
            aesAlg.Mode = CipherMode.ECB;
            aesAlg.Padding = PaddingMode.None;
            using var enc = aesAlg.CreateEncryptor();

            byte[] h = new byte[16];
            enc.TransformBlock(new byte[16], 0, 16, h, 0);

            byte[] j0 = BuildJ0(iv);
            byte[] ghash = ComputeGhash(h, cipher);
            byte[] s = new byte[16];
            enc.TransformBlock(j0, 0, 16, s, 0);

            int diff = 0;
            for (int i = 0; i < 16; i++)
            {
                byte expected = (byte)(ghash[i] ^ s[i]);
                diff |= expected ^ tag[i];
            }
            if (diff != 0)
                throw new CryptographicException("AES-256-GCM authentication tag mismatch.");

            GctrXor(enc, j0, cipher, plain);
        }

        private static byte[] BuildJ0(byte[] iv)
        {
            if (iv == null || iv.Length != 12)
                throw new CryptographicException("AES-256-GCM requires a 96-bit (12-byte) IV.");
            byte[] j0 = new byte[16];
            Buffer.BlockCopy(iv, 0, j0, 0, 12);
            j0[15] = 1;
            return j0;
        }

        private static void GctrXor(ICryptoTransform ecbEnc, byte[] j0, byte[] input, byte[] output)
        {
            byte[] cb = (byte[])j0.Clone();
            byte[] ks = new byte[16];
            int offset = 0;
            while (offset < input.Length)
            {
                Inc32(cb);
                ecbEnc.TransformBlock(cb, 0, 16, ks, 0);
                int take = Math.Min(16, input.Length - offset);
                for (int i = 0; i < take; i++)
                    output[offset + i] = (byte)(input[offset + i] ^ ks[i]);
                offset += take;
            }
        }

        private static void Inc32(byte[] counterBlock)
        {
            for (int i = 15; i >= 12; i--)
            {
                counterBlock[i]++;
                if (counterBlock[i] != 0) break;
            }
        }

        private static byte[] ComputeGhash(byte[] h, byte[] cipher)
        {
            byte[] y = new byte[16];
            byte[] block = new byte[16];
            int offset = 0;
            while (offset < cipher.Length)
            {
                Array.Clear(block, 0, 16);
                int take = Math.Min(16, cipher.Length - offset);
                Buffer.BlockCopy(cipher, offset, block, 0, take);
                for (int i = 0; i < 16; i++) y[i] ^= block[i];
                y = Gf128Multiply(y, h);
                offset += take;
            }

            // Final 128-bit length block: bitlen(AAD=0) || bitlen(cipher)
            Array.Clear(block, 0, 16);
            ulong cBits = (ulong)cipher.Length * 8UL;
            for (int i = 0; i < 8; i++)
                block[15 - i] = (byte)((cBits >> (i * 8)) & 0xFF);
            for (int i = 0; i < 16; i++) y[i] ^= block[i];
            return Gf128Multiply(y, h);
        }

        private static byte[] Gf128Multiply(byte[] x, byte[] y)
        {
            byte[] z = new byte[16];
            byte[] v = (byte[])y.Clone();
            for (int i = 0; i < 128; i++)
            {
                if ((x[i >> 3] & (0x80 >> (i & 7))) != 0)
                {
                    for (int b = 0; b < 16; b++) z[b] ^= v[b];
                }
                bool lsb = (v[15] & 1) != 0;
                for (int b = 15; b > 0; b--)
                    v[b] = (byte)((v[b] >> 1) | ((v[b - 1] & 1) << 7));
                v[0] = (byte)(v[0] >> 1);
                if (lsb) v[0] ^= 0xE1;
            }
            return z;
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
