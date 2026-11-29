using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Emperor.Core
{
    public enum EssChatModerationDecision
    {
        Allow,
        Mask,
        Block
    }

    public struct EssChatModerationResult
    {
        public EssChatModerationDecision Decision;
        public string CleanText;
        public string Reason;
    }

    [Serializable]
    public class EssSocialChatEntry
    {
        public string id;
        public string senderId;
        public string senderName;
        public string text;
        public string kind; // "chat" | "quick" | "audio" | "gift" | "system"
        public long timestampMs;
    }

    [Serializable]
    public class EssAudioMemeSlot
    {
        public string clipId;
        public string title;
        public string language;
        public string triggerEvent;
        public bool approved;
        public bool killSwitched;
    }

    [Serializable]
    public class EssTableGiftDef
    {
        public string giftId;
        public string label;
        public int coinCost;
        public string iconResourcePath;
    }

    [Serializable]
    public class EssSocialReportPayload
    {
        public string gameId;
        public string roomId;
        public string reportedPlayerId;
        public string reason;
        public List<EssSocialChatEntry> last15Messages = new List<EssSocialChatEntry>();
    }

    /// <summary>
    /// Universal `@ess/game-social-hud` headless runtime controller for all Unity games.
    /// 1:1 C# parity with `packages/ess-game-shared/src/social/chatFilter.ts` and `packages/game-social-hud`.
    /// Enforces EN/HI/GU/Hinglish profanity + leetspeak + UPI/phone/WhatsApp/URL blocking,
    /// sliding-window rate limits (4 msgs/10s, 4s audio cooldown, 3 gifts/15s), Under-13 Quick-Only mode,
    /// Admin Audio Kill-Switch, 1-tap Mute, and 15-message Report Snapshots.
    /// </summary>
    public class EssSocialChatEngine
    {
        public const int MaxMessagesPerWindow = 4;
        public const double ChatWindowSeconds = 10.0;
        public const double AudioCooldownSeconds = 4.0;
        public const int MaxGiftsPerWindow = 3;
        public const double GiftWindowSeconds = 15.0;
        public const int MaxHistoryEntries = 15;

        private static readonly string[] SevereTerms =
        {
            "fuck", "shit", "bitch", "bastard", "asshole", "cunt", "dick", "slut", "whore", "nigger", "faggot",
            "madarchod", "behenchod", "bhenchod", "bhosdike", "bhosda", "chutiya", "chutiye", "harami", "kamina",
            "kutta", "kutti", "randi", "gandu", "lodu", "lauda", "bsdk", "mc", "bc",
            "gando", "bhosdi", "chod", "chodu", "lavda", "kutto"
        };

        private static readonly Regex UrlRegex = new Regex(@"(https?:\/\/|www\.|[a-z0-9-]+\.(com|in|net|org|gg|me|ly|xyz)\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex UpiRegex = new Regex(@"\b[a-z0-9.\-_]{2,}@(okaxis|okicici|okhdfcbank|oksbi|ybl|ibl|axl|paytm|upi|apl)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new Regex(@"(?:\+?\d[\s\-().]*){9,14}", RegexOptions.Compiled);
        private static readonly Regex OffPlatformRegex = new Regex(@"\b(whatsapp|wa\.me|telegram|t\.me|insta|instagram|snapchat|dm\s*me|call\s*me|gpay|phonepe|paytm\s*karo)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly Queue<double> _chatTimestamps = new Queue<double>();
        private readonly Queue<double> _giftTimestamps = new Queue<double>();
        private double _lastAudioTime = -999.0;

        private readonly List<EssSocialChatEntry> _history = new List<EssSocialChatEntry>(MaxHistoryEntries + 2);
        private readonly HashSet<string> _mutedSenderIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string GameId { get; }
        public bool IsUnder13SafeChat { get; set; }
        public bool GlobalAudioKillSwitch { get; set; }
        public string[] QuickChatPresets { get; }
        public List<EssAudioMemeSlot> ApprovedAudioSlots { get; } = new List<EssAudioMemeSlot>();
        public List<EssTableGiftDef> GiftCatalog { get; } = new List<EssTableGiftDef>();
        public IReadOnlyList<EssSocialChatEntry> History => _history;

        public EssSocialChatEngine(string gameId)
        {
            GameId = string.IsNullOrWhiteSpace(gameId) ? "carrom_clash_021" : gameId;
            bool isCarrom = GameId.Contains("carrom", StringComparison.OrdinalIgnoreCase);

            QuickChatPresets = isCarrom
                ? new[] { "Nice Cut!", "Clean Rebound!", "Cover Queen!", "Well Played!", "One More Board!", "Good Break!" }
                : new[] { "GG! Fast Solve!", "Clean Deduction!", "Cross-Clear!", "Close Race!", "Rematch?", "Pure Logic!" };

            if (isCarrom)
            {
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "meme_rani_to_pappa_ni", title = "Rani to Pappa ni!", language = "GU", triggerEvent = "queen_pocket", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "meme_wah_ustad", title = "Wah Ustad!", language = "HI", triggerEvent = "nice_cut", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "meme_striker_gayo", title = "Striker Gayo!", language = "GU", triggerEvent = "foul", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "meme_jordaar_shot", title = "Jordaar Shot!", language = "GU", triggerEvent = "rebound", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "meme_chai_lao", title = "Chai Lao!", language = "HI", triggerEvent = "win", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "meme_cover_pakku", title = "Cover Pakku!", language = "GU", triggerEvent = "queen_cover", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "sfx_sniper_shot", title = "Sniper Shot!", language = "SFX", triggerEvent = "nice_cut", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "sfx_oops_foul", title = "Oops! Foul!", language = "SFX", triggerEvent = "foul", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "sfx_clutch_queen", title = "Clutch Queen!", language = "SFX", triggerEvent = "queen_pocket", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "sfx_royal_fanfare", title = "Royal Fanfare", language = "SFX", triggerEvent = "win", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "sfx_coin_rain", title = "Coin Rain!", language = "SFX", triggerEvent = "win", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "sfx_powder_flex", title = "Powder Flex", language = "SFX", triggerEvent = "powder", approved = true });
            }
            else
            {
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "nono_sumi_brush", title = "Master Stroke!", language = "EN", triggerEvent = "row_clear", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "nono_kyoto_gong", title = "Kyoto Gong!", language = "EN", triggerEvent = "cross_clear", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "nono_wah_dimag", title = "Tez Dimaag!", language = "HI", triggerEvent = "fast_solve", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "nono_ekdam_saras", title = "Ekdam Saras!", language = "GU", triggerEvent = "combo", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "nono_splash_alert", title = "Ink Splash!", language = "EN", triggerEvent = "splash", approved = true });
                ApprovedAudioSlots.Add(new EssAudioMemeSlot { clipId = "nono_gg_bow", title = "Arigato GG!", language = "EN", triggerEvent = "gg", approved = true });
            }

            string giftIcon = isCarrom ? "Art/Icons3D/icon_gift_chai" : "Art/Icons/icon_gift_chai";
            GiftCatalog.Add(new EssTableGiftDef { giftId = "gift_masala_chai", label = "Cutting Chai", coinCost = 25, iconResourcePath = giftIcon });
            GiftCatalog.Add(new EssTableGiftDef { giftId = "gift_brass_salute", label = "Club Salute", coinCost = 50, iconResourcePath = giftIcon });
            GiftCatalog.Add(new EssTableGiftDef { giftId = "gift_royal_crown", label = "Royal Crown", coinCost = 100, iconResourcePath = giftIcon });
        }

        public static string NormalizeLeetspeak(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string s = raw.ToLowerInvariant()
                .Replace('@', 'a')
                .Replace('4', 'a')
                .Replace('3', 'e')
                .Replace('1', 'i')
                .Replace('!', 'i')
                .Replace('0', 'o')
                .Replace('$', 's')
                .Replace('5', 's')
                .Replace('7', 't');
            return Regex.Replace(s, @"[^a-z\s]", " ");
        }

        public static EssChatModerationResult ModerateMessage(string rawText, bool strict = true)
        {
            string trimmed = (rawText ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
                return new EssChatModerationResult { Decision = EssChatModerationDecision.Block, CleanText = "", Reason = "EMPTY_MESSAGE" };
            if (trimmed.Length > 120)
                trimmed = trimmed.Substring(0, 120);

            if (UpiRegex.IsMatch(trimmed))
                return new EssChatModerationResult { Decision = EssChatModerationDecision.Block, CleanText = "", Reason = "UPI_SCAM_BLOCKED" };
            if (PhoneRegex.IsMatch(trimmed))
                return new EssChatModerationResult { Decision = EssChatModerationDecision.Block, CleanText = "", Reason = "PHONE_PII_BLOCKED" };
            if (OffPlatformRegex.IsMatch(trimmed))
                return new EssChatModerationResult { Decision = EssChatModerationDecision.Block, CleanText = "", Reason = "OFF_PLATFORM_SOLICITATION_BLOCKED" };
            if (UrlRegex.IsMatch(trimmed))
            {
                if (strict)
                    return new EssChatModerationResult { Decision = EssChatModerationDecision.Block, CleanText = "", Reason = "EXTERNAL_URL_BLOCKED" };
                return new EssChatModerationResult { Decision = EssChatModerationDecision.Mask, CleanText = UrlRegex.Replace(trimmed, "[link removed]"), Reason = "URL_MASKED" };
            }

            string normalized = NormalizeLeetspeak(trimmed);
            string[] tokens = normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                string tok = tokens[i];
                for (int t = 0; t < SevereTerms.Length; t++)
                {
                    if (tok == SevereTerms[t] || (SevereTerms[t].Length >= 5 && tok.Contains(SevereTerms[t])))
                    {
                        return new EssChatModerationResult
                        {
                            Decision = EssChatModerationDecision.Block,
                            CleanText = "",
                            Reason = "PROFANITY_ABUSE_BLOCKED"
                        };
                    }
                }
            }

            return new EssChatModerationResult
            {
                Decision = EssChatModerationDecision.Allow,
                CleanText = trimmed,
                Reason = "OK"
            };
        }

        public bool TryPrepareChatSend(string text, bool isQuickPreset, double nowSec, out string cleanText, out string rejectReason)
        {
            cleanText = "";
            rejectReason = "";

            if (IsUnder13SafeChat && !isQuickPreset)
            {
                rejectReason = "UNDER_13_QUICK_CHAT_ONLY";
                return false;
            }

            while (_chatTimestamps.Count > 0 && nowSec - _chatTimestamps.Peek() > ChatWindowSeconds)
                _chatTimestamps.Dequeue();

            if (_chatTimestamps.Count >= MaxMessagesPerWindow)
            {
                rejectReason = "RATE_LIMITED_4_PER_10S";
                return false;
            }

            var mod = ModerateMessage(text, strict: true);
            if (mod.Decision == EssChatModerationDecision.Block)
            {
                rejectReason = mod.Reason;
                return false;
            }

            _chatTimestamps.Enqueue(nowSec);
            cleanText = mod.CleanText;
            return true;
        }

        public bool TryTriggerAudioMeme(string clipId, double nowSec, out EssAudioMemeSlot slot, out string rejectReason)
        {
            slot = null;
            rejectReason = "";

            if (GlobalAudioKillSwitch)
            {
                rejectReason = "GLOBAL_AUDIO_KILL_SWITCH_ACTIVE";
                return false;
            }
            if (nowSec - _lastAudioTime < AudioCooldownSeconds)
            {
                rejectReason = "AUDIO_COOLDOWN_4S";
                return false;
            }

            for (int i = 0; i < ApprovedAudioSlots.Count; i++)
            {
                if (ApprovedAudioSlots[i].clipId == clipId)
                {
                    if (!ApprovedAudioSlots[i].approved || ApprovedAudioSlots[i].killSwitched)
                    {
                        rejectReason = "AUDIO_CLIP_NOT_APPROVED";
                        return false;
                    }
                    slot = ApprovedAudioSlots[i];
                    _lastAudioTime = nowSec;
                    return true;
                }
            }

            rejectReason = "AUDIO_CLIP_UNKNOWN";
            return false;
        }

        public bool TryTriggerGift(string giftId, double nowSec, out EssTableGiftDef gift, out string rejectReason)
        {
            gift = null;
            rejectReason = "";

            while (_giftTimestamps.Count > 0 && nowSec - _giftTimestamps.Peek() > GiftWindowSeconds)
                _giftTimestamps.Dequeue();

            if (_giftTimestamps.Count >= MaxGiftsPerWindow)
            {
                rejectReason = "GIFT_RATE_LIMITED_3_PER_15S";
                return false;
            }

            for (int i = 0; i < GiftCatalog.Count; i++)
            {
                if (GiftCatalog[i].giftId == giftId)
                {
                    gift = GiftCatalog[i];
                    _giftTimestamps.Enqueue(nowSec);
                    return true;
                }
            }

            rejectReason = "GIFT_UNKNOWN";
            return false;
        }

        public bool IsSenderMuted(string senderId) => !string.IsNullOrEmpty(senderId) && _mutedSenderIds.Contains(senderId);

        public bool ToggleMuteSender(string senderId)
        {
            if (string.IsNullOrEmpty(senderId)) return false;
            if (_mutedSenderIds.Contains(senderId))
            {
                _mutedSenderIds.Remove(senderId);
                return false;
            }
            _mutedSenderIds.Add(senderId);
            return true;
        }

        public void RecordEntry(string senderId, string senderName, string text, string kind)
        {
            if (IsSenderMuted(senderId) && kind != "system") return;
            _history.Add(new EssSocialChatEntry
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 10),
                senderId = senderId ?? "unknown",
                senderName = string.IsNullOrWhiteSpace(senderName) ? "Player" : senderName,
                text = text ?? "",
                kind = kind ?? "chat",
                timestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
            while (_history.Count > MaxHistoryEntries) _history.RemoveAt(0);
        }

        public EssSocialReportPayload BuildReportSnapshot(string roomId, string reportedPlayerId, string reason)
        {
            var payload = new EssSocialReportPayload
            {
                gameId = GameId,
                roomId = string.IsNullOrEmpty(roomId) ? "local-table" : roomId,
                reportedPlayerId = string.IsNullOrEmpty(reportedPlayerId) ? "rival" : reportedPlayerId,
                reason = string.IsNullOrWhiteSpace(reason) ? "abusive_chat" : reason
            };
            for (int i = 0; i < _history.Count; i++) payload.last15Messages.Add(_history[i]);
            return payload;
        }
    }
}
