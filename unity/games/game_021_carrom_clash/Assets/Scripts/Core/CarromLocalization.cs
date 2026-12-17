using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Emperor.Core.UI;
using TMPro;
using UnityEngine;

namespace Emperor.CarromClash.Core
{
    public struct CarromLanguageOption
    {
        public string Code;
        public string Tag;
        public string NativeName;
        public string EnglishName;
        public bool IsRtl;
    }

    /// <summary>
    /// 8-language runtime localization service for Carrom Clash (en, hi, es, pt, fr, id, tr, ar).
    /// Supports silent OS-locale first-launch detection, live language switching across all screens
    /// and EssGameSocialHud, zero external dependencies, and full placeholder-safe formatting.
    /// </summary>
    public static class CarromLocalization
    {
        public static readonly CarromLanguageOption[] SupportedLanguages =
        {
            new CarromLanguageOption { Code = "en", Tag = "EN", NativeName = "English",          EnglishName = "English",    IsRtl = false },
            new CarromLanguageOption { Code = "hi", Tag = "HI", NativeName = "\u0939\u093F\u0928\u094D\u0926\u0940", EnglishName = "Hindi",      IsRtl = false }, // हिन्दी
            new CarromLanguageOption { Code = "es", Tag = "ES", NativeName = "Espa\u00F1ol",     EnglishName = "Spanish",    IsRtl = false }, // Español
            new CarromLanguageOption { Code = "pt", Tag = "PT", NativeName = "Portugu\u00EAs",   EnglishName = "Portuguese", IsRtl = false }, // Português
            new CarromLanguageOption { Code = "fr", Tag = "FR", NativeName = "Fran\u00E7ais",    EnglishName = "French",     IsRtl = false }, // Français
            new CarromLanguageOption { Code = "id", Tag = "ID", NativeName = "Bahasa Indonesia", EnglishName = "Indonesian", IsRtl = false },
            new CarromLanguageOption { Code = "tr", Tag = "TR", NativeName = "T\u00FCrk\u00E7e",  EnglishName = "Turkish",    IsRtl = false }, // Türkçe
            new CarromLanguageOption { Code = "ar", Tag = "AR", NativeName = "\u0627\u0644\u0639\u0631\u0628\u064A\u0629", EnglishName = "Arabic", IsRtl = true } // العربية
        };

        private static readonly Dictionary<string, Dictionary<string, string>> Tables =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        private static bool _loadedFromResources;
        public static string CurrentCode { get; private set; } = "en";
        public static bool IsRtl => string.Equals(CurrentCode, "ar", StringComparison.OrdinalIgnoreCase);

        public static void EnsureLoaded()
        {
            if (_loadedFromResources) return;
            _loadedFromResources = true;
            var ta = Resources.Load<TextAsset>("Localization/carrom_i18n");
            if (ta != null && !string.IsNullOrEmpty(ta.text))
                LoadFromJsonString(ta.text);
        }

        public static void Initialize(string savedLanguageCode, SystemLanguage? osLanguageOverride = null, string cultureIsoOverride = null)
        {
            EnsureLoaded();
            SystemLanguage osLang = osLanguageOverride ?? Application.systemLanguage;
            string cultureIso = cultureIsoOverride;
            if (string.IsNullOrEmpty(cultureIso))
            {
                try { cultureIso = CultureInfo.CurrentUICulture?.TwoLetterISOLanguageName; }
                catch { cultureIso = string.Empty; }
            }
            string resolved = ResolveInitialLanguageCode(savedLanguageCode, osLang, cultureIso);
            SetLanguage(resolved);
        }

        public static void SetLanguage(string code)
        {
            EnsureLoaded();
            string norm = NormalizeCode(code);
            CurrentCode = string.IsNullOrEmpty(norm) ? "en" : norm;
        }

        public static string NormalizeCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string clean = raw.Trim().ToLowerInvariant();
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (SupportedLanguages[i].Code == clean)
                    return clean;
            }
            return string.Empty;
        }

        public static string ResolveInitialLanguageCode(string savedCode, SystemLanguage osLang, string cultureTwoLetterIso = null)
        {
            string saved = NormalizeCode(savedCode);
            if (!string.IsNullOrEmpty(saved))
                return saved;

            switch (osLang)
            {
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Arabic: return "ar";
            }

            if (Enum.TryParse("Hindi", true, out SystemLanguage hindiEnum) && osLang == hindiEnum)
                return "hi";

            if (!string.IsNullOrEmpty(cultureTwoLetterIso))
            {
                string isoNorm = NormalizeCode(cultureTwoLetterIso);
                if (!string.IsNullOrEmpty(isoNorm))
                    return isoNorm;
            }

            return "en";
        }

        public static CarromLanguageOption GetLanguageInfo(string code = null)
        {
            string target = string.IsNullOrEmpty(code) ? CurrentCode : NormalizeCode(code);
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (SupportedLanguages[i].Code == target)
                    return SupportedLanguages[i];
            }
            return SupportedLanguages[0];
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            EnsureLoaded();

            if (Tables.TryGetValue(CurrentCode, out var cur) && cur.TryGetValue(key, out string val) && !string.IsNullOrEmpty(val))
                return val;
            if (Tables.TryGetValue("en", out var en) && en.TryGetValue(key, out string enVal) && !string.IsNullOrEmpty(enVal))
                return enVal;
            return key;
        }

        public static string Tf(string key, params object[] args)
        {
            string pattern = T(key);
            if (args == null || args.Length == 0) return pattern;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public static bool TryGetRaw(string langCode, string key, out string value)
        {
            EnsureLoaded();
            value = null;
            if (string.IsNullOrEmpty(langCode) || string.IsNullOrEmpty(key)) return false;
            return Tables.TryGetValue(langCode, out var tbl) && tbl.TryGetValue(key, out value);
        }

        public static IReadOnlyList<string> GetAllEnglishKeys()
        {
            EnsureLoaded();
            var list = new List<string>();
            if (Tables.TryGetValue("en", out var en))
            {
                foreach (string k in en.Keys) list.Add(k);
            }
            return list;
        }

        public static string GetClubName(string clubId, string fallback)
        {
            string k = "club_" + (clubId ?? "").ToLowerInvariant() + "_name";
            return HasTranslation(k) ? T(k) : fallback;
        }

        public static string GetClubShortName(string clubId, string fallback)
        {
            string k = "club_" + (clubId ?? "").ToLowerInvariant() + "_short";
            return HasTranslation(k) ? T(k) : fallback;
        }

        public static string GetClubSubtitle(string clubId, string fallback)
        {
            string k = "club_" + (clubId ?? "").ToLowerInvariant() + "_sub";
            return HasTranslation(k) ? T(k) : fallback;
        }

        public static string GetTrickTitle(int levelId, string fallback)
        {
            string k = "trick_" + levelId + "_title";
            return HasTranslation(k) ? T(k) : fallback;
        }

        public static string GetCosmeticName(string itemId, string fallback)
        {
            string k = "cosmetic_" + itemId + "_name";
            return HasTranslation(k) ? T(k) : fallback;
        }

        public static string GetCosmeticSubtitle(string itemId, string fallback)
        {
            string k = "cosmetic_" + itemId + "_sub";
            return HasTranslation(k) ? T(k) : fallback;
        }

        private static bool HasTranslation(string key)
        {
            EnsureLoaded();
            return (Tables.TryGetValue(CurrentCode, out var cur) && cur.ContainsKey(key))
                || (Tables.TryGetValue("en", out var en) && en.ContainsKey(key));
        }

        public static EssSocialHudLocalization BuildSocialHudLocalization()
        {
            return new EssSocialHudLocalization
            {
                ChatBadge = T("social_btn_chat"),
                ClubChatTitle = T("social_title"),
                MuteButton = T("social_mute"),
                UnmuteButton = T("social_unmute"),
                ReportButton = T("social_report"),
                OpponentMuted = T("social_opponent_muted"),
                OpponentUnmuted = T("social_opponent_unmuted"),
                ReportFiledFormat = T("social_report_filed_fmt"),
                EmptyFeedPrompt = T("social_empty_feed"),
                TabQuickChat = T("social_tab_quick"),
                TabVoicePacks = T("social_tab_voice"),
                TabGifts = T("social_tab_gifts"),
                InputPlaceholder = T("social_placeholder"),
                SendButton = T("social_send"),
                PrevButton = T("social_prev"),
                NextButton = T("social_next"),
                PackWord = T("social_pack"),
                CoinsUnit = T("coins_word"),
                BlockedPrefix = T("social_blocked"),
                YouPrefix = T("social_you"),
                VoicePrefix = T("social_voice_prefix"),
                VoiceWord = T("social_voice_word"),
                PlayedPrefix = T("social_played"),
                GiftPrefix = T("social_gift_prefix"),
                SentGiftPrefix = T("social_sent_gift"),
                SentToTableFormat = T("social_sent_table_fmt"),
                QuickChatLabels = new[]
                {
                    T("social_quick_0"),
                    T("social_quick_1"),
                    T("social_quick_2"),
                    T("social_quick_3"),
                    T("social_quick_4"),
                    T("social_quick_5")
                },
                GiftNames = new[]
                {
                    T("social_gift_0"),
                    T("social_gift_1"),
                    T("social_gift_2")
                }
            };
        }

        public static void LoadFromJsonString(string json)
        {
            Tables.Clear();
            _loadedFromResources = true;
            if (string.IsNullOrEmpty(json)) return;

            int p = 0;
            SkipWs(json, ref p);
            if (!Expect(json, ref p, '{')) return;

            while (p < json.Length)
            {
                SkipWs(json, ref p);
                if (p < json.Length && json[p] == '}') { p++; break; }
                string langCode = ReadJsonString(json, ref p);
                SkipWs(json, ref p);
                if (!Expect(json, ref p, ':')) break;
                SkipWs(json, ref p);
                if (!Expect(json, ref p, '{')) break;

                var langDict = new Dictionary<string, string>(StringComparer.Ordinal);
                while (p < json.Length)
                {
                    SkipWs(json, ref p);
                    if (p < json.Length && json[p] == '}') { p++; break; }
                    string key = ReadJsonString(json, ref p);
                    SkipWs(json, ref p);
                    if (!Expect(json, ref p, ':')) break;
                    SkipWs(json, ref p);
                    string val = ReadJsonString(json, ref p);
                    if (!string.IsNullOrEmpty(key)) langDict[key] = val ?? "";
                    SkipWs(json, ref p);
                    if (p < json.Length && json[p] == ',') p++;
                }
                if (!string.IsNullOrEmpty(langCode))
                    Tables[langCode.Trim().ToLowerInvariant()] = langDict;

                SkipWs(json, ref p);
                if (p < json.Length && json[p] == ',') p++;
            }
        }

        private static void SkipWs(string s, ref int p)
        {
            while (p < s.Length && char.IsWhiteSpace(s[p])) p++;
        }

        private static bool Expect(string s, ref int p, char ch)
        {
            if (p < s.Length && s[p] == ch) { p++; return true; }
            return false;
        }

        private static string ReadJsonString(string s, ref int p)
        {
            if (p >= s.Length || s[p] != '"') return string.Empty;
            p++;
            var sb = new StringBuilder();
            while (p < s.Length)
            {
                char c = s[p++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (p >= s.Length) break;
                char esc = s[p++];
                switch (esc)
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
                        if (p + 4 <= s.Length && int.TryParse(s.Substring(p, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int cp))
                        {
                            sb.Append((char)cp);
                            p += 4;
                        }
                        break;
                    default: sb.Append(esc); break;
                }
            }
            return sb.ToString();
        }
    }
}
