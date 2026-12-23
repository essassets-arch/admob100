using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace Emperor.Core
{
    [Serializable]
    public class EssRemoteAudioClipDto
    {
        public string clipId;
        public string title;
        public string captionText;
        public string language;
        public string triggerType;
        public string audioUrl;
    }

    [Serializable]
    public class EssRemoteAdUnitIdsDto
    {
        public string rewarded = "";
        public string interstitial = "";
        public string banner = "";
        public string appOpen = "";
        public string native = "";
    }

    [Serializable]
    public class EssRemoteAdPlacementDto
    {
        public string id = "";
        public string label = "";
        public bool enabled = true;
        public string format = "rewarded";
        public int dailyCap = 0;
        public int cooldownSec = 0;
        public int maxPerSession = 0;
        public string rewardItem = "";
        public int rewardAmount = 0;
        public string unitIdOverrideAndroid = "";
        public string unitIdOverrideIos = "";
    }

    [Serializable]
    public class EssRemoteAdMobPolicyDto
    {
        public bool enabled = true;
        public int adFreeFirstNGames = 3;
        public int adFreeFirstHours = 0;
        public int interstitialCooldownSec = 180;
        public int interstitialEveryNMatches = 2;
        public int maxInterstitialsPerSession = 5;
        public int suppressInterstitialAfterRewardedSec = 120;
        public float rewardedWinMultiplier = 2f;
        public bool bannerInGameplay = false;
        public string[] bannerAllowedScreens;
        public int appOpenCooldownHours = 4;
        public bool skipAppOpenOnFirstLaunch = true;
        public EssRemoteAdUnitIdsDto androidUnitIds;
        public EssRemoteAdUnitIdsDto iosUnitIds;
        public EssRemoteAdPlacementDto[] placements;
    }

    [Serializable]
    public class EssRemoteConfigDto
    {
        public string gameId = "";
        public bool maintenanceMode = false;
        public int minSupportedVersionCode = 1;
        public bool bannerInGameplayEnabled = false;
        public int botFallbackDelayMs = 5000;
        public float eventCoinMultiplier = 1f;
        public string announcementBanner = "";
    }

    [Serializable]
    public class EssOfflinePracticeSyncDto
    {
        public string gameId;
        public string mode;
        public int awardedXp;
    }

    [Serializable]
    public class EssRemoteLiveBibleDto
    {
        public int bibleVersion = 1;
        public EssRemoteAdMobPolicyDto admob;
    }

    [Serializable]
    public class EssRemoteBootstrapDto
    {
        public string gameId;
        public string displayName;
        public string status;
        public string podUrl;
        public string podProdUrl;
        public int bibleVersion = 1;
        public long versionNumber = 0;
        public string gameKey = "";
        public string publisherAckStatus = "";
        public EssRemoteAdMobPolicyDto admob;
        public EssRemoteLiveBibleDto liveBible;
        public EssRemoteConfigDto remoteConfig;
        public EssRemoteAudioClipDto[] approvedAudioPack;
    }

    public static class EssPublisherCryptoVerifier
    {
        private static readonly BigInteger P = (BigInteger.One << 255) - 19;
        private static readonly BigInteger L = (BigInteger.One << 252) + BigInteger.Parse("27742317777372353535851937790883648493");
        private static readonly BigInteger D = Mod(-121665 * ModInverse(121666, P), P);
        private static readonly BigInteger SqrtM1 = BigInteger.ModPow(2, (P - 1) / 4, P);
        private static readonly EdwardsPoint BasePoint = InitializeBasePoint();

        private readonly struct EdwardsPoint
        {
            public readonly BigInteger X;
            public readonly BigInteger Y;
            public readonly BigInteger Z;
            public readonly BigInteger T;
            public EdwardsPoint(BigInteger x, BigInteger y, BigInteger z, BigInteger t) { X = x; Y = y; Z = z; T = t; }
            public static readonly EdwardsPoint Identity = new EdwardsPoint(BigInteger.Zero, BigInteger.One, BigInteger.One, BigInteger.Zero);
        }

        private static EdwardsPoint InitializeBasePoint()
        {
            BigInteger by = Mod(4 * ModInverse(5, P), P);
            BigInteger? bx = RecoverX(by, 0);
            if (!bx.HasValue) throw new InvalidOperationException("Invalid Ed25519 base point.");
            return new EdwardsPoint(bx.Value, by, BigInteger.One, Mod(bx.Value * by, P));
        }

        public static string Sha256Hex(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? string.Empty));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        public static bool VerifyEd25519(byte[] message, string signatureBase64, string publicKeyRawBase64)
        {
            if (message == null || string.IsNullOrWhiteSpace(signatureBase64) || string.IsNullOrWhiteSpace(publicKeyRawBase64)) return false;
            byte[] sig;
            byte[] pub;
            try
            {
                sig = Convert.FromBase64String(signatureBase64.Trim());
                pub = Convert.FromBase64String(publicKeyRawBase64.Trim());
            }
            catch (FormatException) { return false; }
            if (sig.Length != 64 || pub.Length != 32) return false;
            EdwardsPoint? a = DecodePoint(pub);
            if (!a.HasValue) return false;
            byte[] rBytes = new byte[32];
            byte[] sBytes = new byte[32];
            Buffer.BlockCopy(sig, 0, rBytes, 0, 32);
            Buffer.BlockCopy(sig, 32, sBytes, 0, 32);
            EdwardsPoint? r = DecodePoint(rBytes);
            if (!r.HasValue) return false;
            BigInteger s = FromLittleEndianUnsigned(sBytes);
            if (s >= L) return false;
            byte[] hashInput = new byte[64 + message.Length];
            Buffer.BlockCopy(rBytes, 0, hashInput, 0, 32);
            Buffer.BlockCopy(pub, 0, hashInput, 32, 32);
            Buffer.BlockCopy(message, 0, hashInput, 64, message.Length);
            byte[] hDigest;
            using (var sha512 = SHA512.Create()) { hDigest = sha512.ComputeHash(hashInput); }
            BigInteger h = FromLittleEndianUnsigned(hDigest) % L;
            EdwardsPoint lhs = ScalarMultiply(BasePoint, s);
            EdwardsPoint rhs = PointAdd(r.Value, ScalarMultiply(a.Value, h));
            return PointsEqual(lhs, rhs);
        }

        private static EdwardsPoint? DecodePoint(byte[] encoded)
        {
            byte[] copy = new byte[32];
            Buffer.BlockCopy(encoded, 0, copy, 0, 32);
            int sign = (copy[31] & 0x80) >> 7;
            copy[31] &= 0x7F;
            BigInteger y = FromLittleEndianUnsigned(copy);
            if (y >= P) return null;
            BigInteger? x = RecoverX(y, sign);
            if (!x.HasValue) return null;
            return new EdwardsPoint(x.Value, y, BigInteger.One, Mod(x.Value * y, P));
        }

        private static BigInteger? RecoverX(BigInteger y, int sign)
        {
            BigInteger y2 = Mod(y * y, P);
            BigInteger u = Mod(y2 - 1, P);
            BigInteger v = Mod(D * y2 + 1, P);
            BigInteger v3 = Mod(v * v * v, P);
            BigInteger v7 = Mod(v3 * v3 * v, P);
            BigInteger x = Mod(u * v3 * BigInteger.ModPow(Mod(u * v7, P), (P - 5) / 8, P), P);
            BigInteger vx2 = Mod(v * x * x, P);
            if (vx2 != u)
            {
                if (vx2 == Mod(-u, P)) x = Mod(x * SqrtM1, P);
                else return null;
            }
            if (x.IsZero && sign == 1) return null;
            if ((int)(x & BigInteger.One) != sign) x = Mod(P - x, P);
            return x;
        }

        private static EdwardsPoint PointAdd(EdwardsPoint p, EdwardsPoint q)
        {
            BigInteger a = Mod((p.Y - p.X) * (q.Y - q.X), P);
            BigInteger b = Mod((p.Y + p.X) * (q.Y + q.X), P);
            BigInteger c = Mod(2 * D * p.T * q.T, P);
            BigInteger d = Mod(2 * p.Z * q.Z, P);
            BigInteger e = Mod(b - a, P);
            BigInteger f = Mod(d - c, P);
            BigInteger g = Mod(d + c, P);
            BigInteger h = Mod(b + a, P);
            return new EdwardsPoint(Mod(e * f, P), Mod(g * h, P), Mod(f * g, P), Mod(e * h, P));
        }

        private static EdwardsPoint ScalarMultiply(EdwardsPoint pt, BigInteger scalar)
        {
            EdwardsPoint res = EdwardsPoint.Identity;
            EdwardsPoint add = pt;
            BigInteger k = scalar;
            while (k > BigInteger.Zero)
            {
                if ((k & BigInteger.One) == BigInteger.One) res = PointAdd(res, add);
                add = PointAdd(add, add);
                k >>= 1;
            }
            return res;
        }

        private static bool PointsEqual(EdwardsPoint p, EdwardsPoint q)
        {
            return Mod(p.X * q.Z, P) == Mod(q.X * p.Z, P) && Mod(p.Y * q.Z, P) == Mod(q.Y * p.Z, P);
        }

        private static BigInteger FromLittleEndianUnsigned(byte[] littleEndian)
        {
            byte[] padded = new byte[littleEndian.Length + 1];
            Buffer.BlockCopy(littleEndian, 0, padded, 0, littleEndian.Length);
            return new BigInteger(padded);
        }

        private static BigInteger Mod(BigInteger a, BigInteger m) { BigInteger r = a % m; return r < 0 ? r + m : r; }
        private static BigInteger ModInverse(BigInteger a, BigInteger m) => BigInteger.ModPow(Mod(a, m), m - 2, m);
    }

    public static class EssPublisherBootstrapParser
    {
        private static readonly Regex GameplayBannerRegex = new Regex(
            @"(gameplay|in[_-]?game|match[_-]?banner|board[_-]?banner|active[_-]?play)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool IsGameplayBannerPlacement(string placementKey, string adFormat)
        {
            if (!string.Equals(adFormat, "BANNER", StringComparison.OrdinalIgnoreCase)) return false;
            return !string.IsNullOrEmpty(placementKey) && GameplayBannerRegex.IsMatch(placementKey);
        }

        public static bool TryParseSignedBootstrap(
            string rawJson,
            string expectedGameKey,
            string expectedPublicKeyRawBase64,
            long minAcceptedVersion,
            DateTime utcNow,
            out EssRemoteBootstrapDto result,
            out string ackStatus,
            out string errorReason)
        {
            result = null;
            ackStatus = "REJECTED_SCHEMA";
            errorReason = null;

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                errorReason = "EMPTY_RESPONSE";
                return false;
            }

            Dictionary<string, object> root;
            try { root = MiniJsonCodec.Deserialize(rawJson) as Dictionary<string, object>; }
            catch (Exception ex) { errorReason = $"MALFORMED_JSON:{ex.Message}"; return false; }
            if (root == null) { errorReason = "INVALID_ENVELOPE"; return false; }

            string gameKey = GetStr(root, "gameKey");
            string gameId = GetStr(root, "gameId");
            string versionStr = GetStr(root, "versionNumber");
            string payloadSha = GetStr(root, "payloadSha256");
            string sig = GetStr(root, "signatureEd25519");
            string canonical = GetStr(root, "canonicalPayload");
            string expiresStr = GetStr(root, "expiresAt");

            if (!long.TryParse(versionStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ver) || ver <= 0)
            {
                errorReason = "INVALID_VERSION";
                return false;
            }
            if (!string.Equals(gameKey, expectedGameKey, StringComparison.Ordinal))
            {
                errorReason = "GAME_KEY_MISMATCH";
                return false;
            }
            if (ver < minAcceptedVersion)
            {
                errorReason = "DOWNGRADE_REJECTED";
                return false;
            }
            if (string.IsNullOrEmpty(canonical) || string.IsNullOrEmpty(payloadSha))
            {
                ackStatus = "REJECTED_SIGNATURE";
                errorReason = "MISSING_CANONICAL_OR_SHA256";
                return false;
            }
            if (!string.Equals(EssPublisherCryptoVerifier.Sha256Hex(canonical), payloadSha, StringComparison.OrdinalIgnoreCase))
            {
                ackStatus = "REJECTED_SIGNATURE";
                errorReason = "SHA256_MISMATCH";
                return false;
            }
            if (!string.IsNullOrWhiteSpace(expectedPublicKeyRawBase64))
            {
                byte[] canonicalBytes = Encoding.UTF8.GetBytes(canonical);
                if (!EssPublisherCryptoVerifier.VerifyEd25519(canonicalBytes, sig, expectedPublicKeyRawBase64))
                {
                    ackStatus = "REJECTED_SIGNATURE";
                    errorReason = "INVALID_ED25519_SIGNATURE";
                    return false;
                }
            }
            if (!string.IsNullOrEmpty(expiresStr) &&
                DateTime.TryParse(expiresStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime expUtc) &&
                expUtc < utcNow)
            {
                errorReason = "CONFIG_EXPIRED";
                return false;
            }

            Dictionary<string, object> payload = null;
            try { payload = MiniJsonCodec.Deserialize(canonical) as Dictionary<string, object>; }
            catch (Exception ex) { errorReason = $"INVALID_CANONICAL_PAYLOAD:{ex.Message}"; return false; }
            if (payload == null) { errorReason = "MISSING_PAYLOAD_OBJECT"; return false; }

            var polDict = payload.TryGetValue("policy", out object po) ? po as Dictionary<string, object> : null;
            var loDict = payload.TryGetValue("liveOps", out object loObj) ? loObj as Dictionary<string, object> : null;
            var plDict = payload.TryGetValue("placements", out object plObj) ? plObj as Dictionary<string, object> : null;

            bool adsEnabled = GetBool(payload, "adsEnabled", false) && !GetBool(payload, "killSwitchActive", false);
            var androidUnits = new EssRemoteAdUnitIdsDto();
            var iosUnits = new EssRemoteAdUnitIdsDto();
            var placementsList = new List<EssRemoteAdPlacementDto>();

            if (plDict != null)
            {
                foreach (KeyValuePair<string, object> kv in plDict)
                {
                    var item = kv.Value as Dictionary<string, object>;
                    if (item == null) continue;

                    string fmt = (GetStr(item, "format") ?? "REWARDED").ToUpperInvariant();
                    bool lockedGameplay = GameplayBannerRegex.IsMatch(kv.Key) && fmt == "BANNER";
                    bool enabled = !lockedGameplay && GetBool(item, "enabled", false);
                    string androidId = GetStr(item, "androidAdUnitId") ?? "";
                    string iosId = GetStr(item, "iosAdUnitId") ?? "";
                    string fallbackId = GetStr(item, "adUnitId") ?? "";
                    if (string.IsNullOrEmpty(androidId) && string.IsNullOrEmpty(iosId))
                    {
                        androidId = fallbackId;
                    }

                    placementsList.Add(new EssRemoteAdPlacementDto
                    {
                        id = kv.Key,
                        label = kv.Key,
                        enabled = enabled,
                        format = fmt.ToLowerInvariant(),
                        dailyCap = (int)GetLong(item, "dailyCap", GetLong(item, "maxPerSession", 0)),
                        cooldownSec = (int)GetLong(item, "cooldownSeconds", 0),
                        maxPerSession = (int)GetLong(item, "maxPerSession", 0),
                        rewardItem = GetStr(item, "rewardItem") ?? "",
                        rewardAmount = (int)GetLong(item, "rewardAmount", 0),
                        unitIdOverrideAndroid = androidId,
                        unitIdOverrideIos = iosId,
                    });

                    if (enabled && !lockedGameplay)
                    {
                        if (fmt == "BANNER")
                        {
                            if (string.IsNullOrEmpty(androidUnits.banner)) androidUnits.banner = androidId;
                            if (string.IsNullOrEmpty(iosUnits.banner)) iosUnits.banner = iosId;
                        }
                        else if (fmt == "INTERSTITIAL")
                        {
                            if (string.IsNullOrEmpty(androidUnits.interstitial)) androidUnits.interstitial = androidId;
                            if (string.IsNullOrEmpty(iosUnits.interstitial)) iosUnits.interstitial = iosId;
                        }
                        else if (fmt == "REWARDED" || fmt == "REWARDED_INTERSTITIAL")
                        {
                            if (string.IsNullOrEmpty(androidUnits.rewarded)) androidUnits.rewarded = androidId;
                            if (string.IsNullOrEmpty(iosUnits.rewarded)) iosUnits.rewarded = iosId;
                        }
                        else if (fmt == "APP_OPEN")
                        {
                            if (string.IsNullOrEmpty(androidUnits.appOpen)) androidUnits.appOpen = androidId;
                            if (string.IsNullOrEmpty(iosUnits.appOpen)) iosUnits.appOpen = iosId;
                        }
                    }
                }
            }

            var admobPolicy = new EssRemoteAdMobPolicyDto
            {
                enabled = adsEnabled,
                interstitialCooldownSec = polDict != null ? (int)GetLong(polDict, "cooldownSeconds", 120) : 120,
                interstitialEveryNMatches = polDict != null ? (int)GetLong(polDict, "interstitialIntervalRounds", 3) : 3,
                maxInterstitialsPerSession = polDict != null ? (int)GetLong(polDict, "sessionCap", 5) : 5,
                bannerInGameplay = false,
                bannerAllowedScreens = new[] { "LOBBY", "SHOP", "LEAGUES" },
                androidUnitIds = androidUnits,
                iosUnitIds = iosUnits,
                placements = placementsList.ToArray(),
            };

            var remoteCfg = new EssRemoteConfigDto
            {
                gameId = gameId ?? gameKey,
                maintenanceMode = loDict != null && GetBool(loDict, "maintenanceMode", false),
                bannerInGameplayEnabled = false,
                botFallbackDelayMs = loDict != null ? (int)GetLong(loDict, "botWaitSeconds", 5) * 1000 : 5000,
                eventCoinMultiplier = loDict != null ? (float)GetDouble(loDict, "coinMultiplier", 1.0) : 1f,
                announcementBanner = loDict != null ? (GetStr(loDict, "inGameAnnouncement") ?? "") : "",
            };

            result = new EssRemoteBootstrapDto
            {
                gameId = gameId ?? gameKey,
                gameKey = gameKey,
                displayName = gameKey,
                status = "ACTIVE",
                bibleVersion = ver > int.MaxValue ? int.MaxValue : (int)ver,
                versionNumber = ver,
                publisherAckStatus = "APPLIED",
                admob = admobPolicy,
                remoteConfig = remoteCfg,
            };

            ackStatus = "APPLIED";
            return true;
        }

        private static string GetStr(Dictionary<string, object> d, string k) => d.TryGetValue(k, out object v) && v != null ? v.ToString() : null;
        private static bool GetBool(Dictionary<string, object> d, string k, bool fb) => d.TryGetValue(k, out object v) && v is bool b ? b : fb;
        private static long GetLong(Dictionary<string, object> d, string k, long fb)
        {
            if (d.TryGetValue(k, out object v) && v != null && long.TryParse(v.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)) return parsed;
            return fb;
        }
        private static double GetDouble(Dictionary<string, object> d, string k, double fb)
        {
            if (d.TryGetValue(k, out object v) && v != null && double.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)) return parsed;
            return fb;
        }

        private sealed class MiniJsonCodec : IDisposable
        {
            private const int MaxDepth = 64;
            private StringReader _r;
            private int _depth;
            private MiniJsonCodec(string json) { _r = new StringReader(json ?? string.Empty); }
            public static object Deserialize(string json) { using (var p = new MiniJsonCodec(json)) return p.ReadValue(); }
            public void Dispose() { _r?.Dispose(); _r = null; }
            private void SkipWs() { while (_r.Peek() != -1 && char.IsWhiteSpace((char)_r.Peek())) _r.Read(); }
            private char PeekChar() { SkipWs(); int p = _r.Peek(); return p == -1 ? '\0' : (char)p; }
            private object ReadValue()
            {
                char c = PeekChar();
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == '\0') throw new FormatException("Unexpected end of JSON");
                string w = ReadWord();
                if (w == "true") return true;
                if (w == "false") return false;
                if (w == "null") return null;
                if (w.IndexOf('.') != -1 || w.IndexOf('e') != -1 || w.IndexOf('E') != -1)
                    return double.Parse(w, NumberStyles.Float, CultureInfo.InvariantCulture);
                return long.Parse(w, NumberStyles.Integer, CultureInfo.InvariantCulture);
            }
            private Dictionary<string, object> ReadObject()
            {
                if (++_depth > MaxDepth) throw new FormatException("JSON nesting exceeds max depth");
                try
                {
                    var d = new Dictionary<string, object>();
                    _r.Read();
                    while (true)
                    {
                        char c = PeekChar();
                        if (c == '\0') throw new FormatException("Unterminated object");
                        if (c == ',') { _r.Read(); continue; }
                        if (c == '}') { _r.Read(); return d; }
                        string k = ReadString();
                        if (PeekChar() != ':') throw new FormatException("Expected ':'");
                        _r.Read();
                        d[k] = ReadValue();
                    }
                }
                finally { _depth--; }
            }
            private List<object> ReadArray()
            {
                if (++_depth > MaxDepth) throw new FormatException("JSON nesting exceeds max depth");
                try
                {
                    var l = new List<object>();
                    _r.Read();
                    while (true)
                    {
                        char c = PeekChar();
                        if (c == '\0') throw new FormatException("Unterminated array");
                        if (c == ',') { _r.Read(); continue; }
                        if (c == ']') { _r.Read(); return l; }
                        l.Add(ReadValue());
                    }
                }
                finally { _depth--; }
            }
            private string ReadWord()
            {
                var sb = new StringBuilder();
                while (_r.Peek() != -1)
                {
                    char c = (char)_r.Peek();
                    if ("{}[],:\"\t\n\r ".IndexOf(c) != -1) break;
                    sb.Append((char)_r.Read());
                }
                return sb.ToString();
            }
            private string ReadString()
            {
                var sb = new StringBuilder();
                _r.Read();
                while (_r.Peek() != -1)
                {
                    char c = (char)_r.Read();
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        int n = _r.Read();
                        if (n == -1) break;
                        switch ((char)n)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                var hex = new char[4];
                                for (int i = 0; i < 4; i++)
                                {
                                    int chCode = _r.Read();
                                    if (chCode == -1) throw new FormatException("Truncated \\u escape in JSON string");
                                    hex[i] = (char)chCode;
                                }
                                if (!int.TryParse(new string(hex), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int codeUnit))
                                    throw new FormatException("Invalid \\u hex escape in JSON string");
                                sb.Append((char)codeUnit);
                                break;
                        }
                    }
                    else sb.Append(c);
                }
                throw new FormatException("Unterminated string");
            }
        }
    }

    /// <summary>
    /// Shared Unity client supporting ESS Publisher Control Center (/api/v1/sdk/games/:gameKey/bootstrap)
    /// and legacy Core API (/v1/public/games/:gameId/bootstrap), verifying checksums/signatures, enforcing
    /// downgrade protection, acknowledging applied configs, and reporting monetization telemetry.
    /// </summary>
    public class EssPlatformCoreClient : MonoBehaviour
    {
        private const string PrefLastVerPrefix = "ESS_Pub_LastVer_";

        [SerializeField] private string localCoreApiUrl = "http://127.0.0.1:4250";
        [SerializeField] private string localPublisherApiUrl = "http://127.0.0.1:4100";
        [SerializeField] private string productionCoreApiUrl = "https://api.emperorsmartsolutions.com";
        [SerializeField] private string publisherGameKey = "";
        [SerializeField] private string publisherSdkKey = "";
        [SerializeField] private string signingPublicKeyRawBase64 = "";

        private string _explicitApiBaseUrl = "";

        public string ActiveCoreApiUrl { get; private set; }
        public EssRemoteBootstrapDto LastBootstrap { get; private set; }
        public bool IsCoreReachable { get; private set; }
        public bool IsPublisherControlCenterMode => !string.IsNullOrEmpty(publisherSdkKey);

        private void Awake()
        {
            HydratePublisherSettingsFromStorage();
            ActiveCoreApiUrl = ResolveCoreBaseUrl();
        }

        public void ConfigurePublisherControlCenter(
            string apiBaseUrl,
            string gameKey,
            string sdkClientKey,
            string publicKeyRawBase64 = null)
        {
            _explicitApiBaseUrl = (apiBaseUrl ?? "").Trim().TrimEnd('/');
            publisherGameKey = (gameKey ?? "").Trim();
            publisherSdkKey = (sdkClientKey ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(publicKeyRawBase64))
            {
                signingPublicKeyRawBase64 = publicKeyRawBase64.Trim();
            }
            ActiveCoreApiUrl = ResolveCoreBaseUrl();
        }

        private void HydratePublisherSettingsFromStorage()
        {
            if (string.IsNullOrEmpty(publisherGameKey))
            {
                publisherGameKey = PlayerPrefs.GetString("ESS_PUBLISHER_GAME_KEY", "");
            }
            if (string.IsNullOrEmpty(publisherSdkKey))
            {
                publisherSdkKey = PlayerPrefs.GetString("ESS_PUBLISHER_SDK_KEY", "");
                if (string.IsNullOrEmpty(publisherSdkKey))
                {
                    publisherSdkKey = Environment.GetEnvironmentVariable("ESS_PUBLISHER_SDK_KEY") ?? "";
                }
            }
            if (string.IsNullOrEmpty(_explicitApiBaseUrl))
            {
                _explicitApiBaseUrl = PlayerPrefs.GetString("ESS_PUBLISHER_API_URL", "").Trim().TrimEnd('/');
            }
            if (string.IsNullOrEmpty(signingPublicKeyRawBase64))
            {
                signingPublicKeyRawBase64 = PlayerPrefs.GetString("ESS_PUBLISHER_PUBLIC_KEY", "");
            }
        }

        public string ResolveCoreBaseUrl()
        {
            if (!string.IsNullOrEmpty(_explicitApiBaseUrl))
            {
                return _explicitApiBaseUrl;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            string page = Application.absoluteURL ?? "";
            if (Uri.TryCreate(page, UriKind.Absolute, out Uri uri) && !string.IsNullOrEmpty(uri.Host))
            {
                if (uri.Port == 4175 || uri.Port == 4176 || uri.Port == 3300)
                {
                    return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
                }
                if (uri.Host == "127.0.0.1" || uri.Host == "localhost")
                {
                    int localPort = IsPublisherControlCenterMode ? 4100 : 4250;
                    return $"{uri.Scheme}://{uri.Host}:{localPort}";
                }
            }
            return productionCoreApiUrl;
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            return IsPublisherControlCenterMode ? localPublisherApiUrl : localCoreApiUrl;
#else
            return productionCoreApiUrl;
#endif
        }

        public void FetchGameBootstrap(string gameId, Action<EssRemoteBootstrapDto, List<EssAudioMemeSlot>> onSuccess = null, Action<string> onError = null)
        {
            HydratePublisherSettingsFromStorage();
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();

            if (IsPublisherControlCenterMode)
            {
                string effectiveKey = string.IsNullOrEmpty(publisherGameKey) ? gameId : publisherGameKey;
                string url = $"{ActiveCoreApiUrl}/api/v1/sdk/games/{UnityWebRequest.EscapeURL(effectiveKey)}/bootstrap";
                StartCoroutine(GetJsonWithSdkKeyRoutine(url, publisherSdkKey,
                    json =>
                    {
                        IsCoreReachable = true;
                        long minVer = long.TryParse(PlayerPrefs.GetString(PrefLastVerPrefix + effectiveKey, "0"), out long cachedVer) ? cachedVer : 0L;
                        if (EssPublisherBootstrapParser.TryParseSignedBootstrap(
                                json,
                                effectiveKey,
                                signingPublicKeyRawBase64,
                                minVer,
                                DateTime.UtcNow,
                                out EssRemoteBootstrapDto parsed,
                                out string ackStatus,
                                out string errReason))
                        {
                            PlayerPrefs.SetString(PrefLastVerPrefix + effectiveKey, parsed.versionNumber.ToString(CultureInfo.InvariantCulture));
                            PlayerPrefs.Save();
                            LastBootstrap = parsed;
                            SendPublisherConfigAck(effectiveKey, parsed.versionNumber, "APPLIED");
                            onSuccess?.Invoke(parsed, new List<EssAudioMemeSlot>());
                        }
                        else
                        {
                            if (minVer > 0) SendPublisherConfigAck(effectiveKey, minVer, ackStatus);
                            onError?.Invoke(errReason ?? "PUBLISHER_CONFIG_INVALID");
                        }
                    },
                    err =>
                    {
                        IsCoreReachable = false;
                        onError?.Invoke(err);
                    }));
                return;
            }

            string legacyUrl = $"{ActiveCoreApiUrl}/v1/public/games/{UnityWebRequest.EscapeURL(gameId)}/bootstrap";
            StartCoroutine(GetJsonRoutine(legacyUrl,
                json =>
                {
                    IsCoreReachable = true;
                    try
                    {
                        var parsed = JsonUtility.FromJson<EssRemoteBootstrapDto>(json);
                        if (parsed != null)
                        {
                            if (parsed.admob == null && parsed.liveBible != null && parsed.liveBible.admob != null)
                            {
                                parsed.admob = parsed.liveBible.admob;
                            }
                            LastBootstrap = parsed;
                            var slots = new List<EssAudioMemeSlot>();
                            if (parsed.approvedAudioPack != null)
                            {
                                for (int i = 0; i < parsed.approvedAudioPack.Length; i++)
                                {
                                    var c = parsed.approvedAudioPack[i];
                                    if (c == null || string.IsNullOrEmpty(c.clipId)) continue;
                                    slots.Add(new EssAudioMemeSlot
                                    {
                                        clipId = c.clipId,
                                        title = string.IsNullOrEmpty(c.title) ? c.clipId : c.title,
                                        language = string.IsNullOrEmpty(c.language) ? "EN" : c.language,
                                        triggerEvent = c.triggerType ?? "manual",
                                        approved = true,
                                        killSwitched = false
                                    });
                                }
                            }
                            onSuccess?.Invoke(parsed, slots);
                            return;
                        }
                    }
                    catch { }
                    onError?.Invoke("PARSE_BOOTSTRAP_FAILED");
                },
                err =>
                {
                    IsCoreReachable = false;
                    onError?.Invoke(err);
                }));
        }

        private void SendPublisherConfigAck(string gameKey, long configVersion, string ackStatus)
        {
            if (string.IsNullOrEmpty(publisherSdkKey) || string.IsNullOrEmpty(gameKey)) return;
            string platform = GetPublisherPlatformName();
            string deviceHash = EssPublisherCryptoVerifier.Sha256Hex(SystemInfo.deviceUniqueIdentifier + "|" + gameKey);
            string appVer = string.IsNullOrEmpty(Application.version) ? "1.0.0" : Application.version;
            string url = $"{ActiveCoreApiUrl}/api/v1/sdk/games/{UnityWebRequest.EscapeURL(gameKey)}/config/ack";
            string body = $"{{\"deviceIdHash\":\"{deviceHash}\",\"appVersion\":\"{appVer}\",\"platform\":\"{platform}\",\"configVersion\":{configVersion},\"status\":\"{ackStatus}\"}}";
            StartCoroutine(PostJsonRoutine(url, null, body, _ => { }, _ => { }, publisherSdkKey));
        }

        private static string GetPublisherPlatformName()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return "IOS";
#elif UNITY_WEBGL && !UNITY_EDITOR
            return "WEBGL";
#elif UNITY_STANDALONE_WIN
            return "WINDOWS";
#else
            return "ANDROID";
#endif
        }

        public void SubmitSocialReport(string gameId, string bearerToken, EssSocialReportPayload payload, Action<bool> onComplete = null)
        {
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();
            string url = $"{ActiveCoreApiUrl}/v1/games/{UnityWebRequest.EscapeURL(gameId)}/social/report";
            string body = JsonUtility.ToJson(payload);
            StartCoroutine(PostJsonRoutine(url, bearerToken, body, _ => onComplete?.Invoke(true), _ => onComplete?.Invoke(false)));
        }

        public void SyncOfflinePracticeXp(string gameId, string bearerToken, string mode, int awardedXp, Action<bool> onComplete = null)
        {
            if (awardedXp <= 0 || string.IsNullOrEmpty(bearerToken))
            {
                onComplete?.Invoke(false);
                return;
            }
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();
            string url = $"{ActiveCoreApiUrl}/v1/games/{UnityWebRequest.EscapeURL(gameId)}/offline-practice/sync";
            var dto = new EssOfflinePracticeSyncDto { gameId = gameId, mode = mode ?? "offline_practice", awardedXp = awardedXp };
            StartCoroutine(PostJsonRoutine(url, bearerToken, JsonUtility.ToJson(dto), _ => onComplete?.Invoke(true), _ => onComplete?.Invoke(false)));
        }

        public void TrackTelemetryEvent(string gameId, string eventType, string deviceKey, string countryCode = "IN", string metadataJson = "{}")
        {
            if (string.IsNullOrEmpty(gameId) || string.IsNullOrEmpty(eventType)) return;
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();

            if (IsPublisherControlCenterMode)
            {
                string effectiveKey = string.IsNullOrEmpty(publisherGameKey) ? gameId : publisherGameKey;
                int adsWatched = eventType.IndexOf("AD_", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
                int matchesPlayed = string.Equals(eventType, "MATCH_COMPLETE", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                int activePlayers = string.Equals(eventType, "SESSION_START", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                string pubUrl = $"{ActiveCoreApiUrl}/api/v1/sdk/games/{UnityWebRequest.EscapeURL(effectiveKey)}/telemetry/events";
                string pubBody = $"{{\"downloads\":0,\"matchesPlayed\":{matchesPlayed},\"adsWatched\":{adsWatched},\"activePlayers\":{activePlayers}}}";
                StartCoroutine(PostJsonRoutine(pubUrl, null, pubBody, _ => { }, _ => { }, publisherSdkKey));
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            const string plat = "android";
#elif UNITY_IOS && !UNITY_EDITOR
            const string plat = "ios";
#elif UNITY_WEBGL && !UNITY_EDITOR
            const string plat = "webgl";
#else
            const string plat = "android";
#endif
            string safeDev = (deviceKey ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
            string safeCc = string.IsNullOrEmpty(countryCode) || countryCode.Length != 2 ? "IN" : countryCode.ToUpperInvariant();
            string safeMeta = string.IsNullOrWhiteSpace(metadataJson) ? "{}" : metadataJson;
            string payload = $"{{\"events\":[{{\"gameId\":\"{gameId}\",\"eventType\":\"{eventType}\",\"deviceKey\":\"{safeDev}\",\"platform\":\"{plat}\",\"countryCode\":\"{safeCc}\",\"metadata\":{safeMeta}}}]}}";
            string url = $"{ActiveCoreApiUrl}/v1/telemetry/events";
            StartCoroutine(PostJsonRoutine(url, null, payload, _ => { }, _ => { }));
        }

        private IEnumerator GetJsonRoutine(string url, Action<string> onOk, Action<string> onErr)
        {
            using var req = UnityWebRequest.Get(url);
            req.timeout = 4;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onOk?.Invoke(req.downloadHandler.text);
            else
                onErr?.Invoke(req.error ?? "NETWORK_ERROR");
        }

        private IEnumerator GetJsonWithSdkKeyRoutine(string url, string sdkKey, Action<string> onOk, Action<string> onErr)
        {
            using var req = UnityWebRequest.Get(url);
            if (!string.IsNullOrEmpty(sdkKey)) req.SetRequestHeader("x-ess-sdk-key", sdkKey);
            req.timeout = 6;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onOk?.Invoke(req.downloadHandler.text);
            else
                onErr?.Invoke(req.error ?? "NETWORK_ERROR");
        }

        private IEnumerator PostJsonRoutine(string url, string bearerToken, string jsonBody, Action<string> onOk, Action<string> onErr, string sdkKeyHeader = null)
        {
            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(sdkKeyHeader))
            {
                req.SetRequestHeader("x-ess-sdk-key", sdkKeyHeader);
            }
            if (!string.IsNullOrEmpty(bearerToken))
            {
                req.SetRequestHeader("Authorization", $"Bearer {bearerToken}");
            }
            req.timeout = 6;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onOk?.Invoke(req.downloadHandler.text);
            else
                onErr?.Invoke(req.error ?? "NETWORK_ERROR");
        }
    }
}
