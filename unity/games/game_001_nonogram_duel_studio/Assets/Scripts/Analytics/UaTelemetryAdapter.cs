using System;
using System.Collections.Generic;
using Emperor.Core;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    public enum RewardedAdPlacement
    {
        DoubleDaily = 0,
        ExtraHint = 1,
        ContinueSaga = 2
    }

    public struct SkAdNetwork4Conversion
    {
        public int FineValue;        // 0..63
        public string CoarseValue;   // "low" | "medium" | "high"
        public bool LockWindow;
    }

    public struct UaTelemetryRecord
    {
        public string EventName;
        public string TimestampUtc;
        public Dictionary<string, string> Params;
    }

    /// <summary>
    /// $1M Global UA Telemetry Adapter (AppsFlyer / Adjust MMP + SKAdNetwork 4.0) &
    /// Rewarded-Ad-Only Mediation Guard for InkClash.
    /// - Tracks the 8 core UA/ROAS funnel milestones without logging PII.
    /// - Strictly enforces ZERO BANNER ADS on `03_Live_1v1_Battle_Board` / active gameplay screens!
    /// </summary>
    public class UaTelemetryAdapter : MonoBehaviour
    {
        public const string EvtTutorialComplete = "tutorial_complete";
        public const string EvtFirstDuelWin = "first_duel_win";
        public const string EvtDailyClaimed = "daily_claimed";
        public const string EvtCharacterUnlocked = "character_unlocked";
        public const string EvtRoomCodeJoined = "room_code_joined";
        public const string EvtShareCardClicked = "share_card_clicked";
        public const string EvtD1Return = "d1_return";
        public const string EvtD7Return = "d7_return";

        private static readonly HashSet<string> BannerBannedScreens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "03_Live_1v1_Battle_Board",
            "03_Live_1v1_Nonogram_Board",
            "02_BothWay_VS_Clash_Stage"
        };

        private readonly List<UaTelemetryRecord> _recentEvents = new List<UaTelemetryRecord>(64);
        private AdMobManager _adMob;

        public IReadOnlyList<UaTelemetryRecord> RecentEvents => _recentEvents;
        public string ActiveScreenName { get; private set; } = "01_Home_Battle_Hub";
        public bool IsActiveGameplay { get; private set; }
        public SkAdNetwork4Conversion LastSkAdConversion { get; private set; }

        public event Action<UaTelemetryRecord> OnEventTracked;

        private void Awake()
        {
            _adMob = FindFirstObjectByType<AdMobManager>();
        }

        /// <summary>
        /// Authoritative Zero-Banner Mediation Guard.
        /// Any attempt to render a banner on `03_Live_1v1_Battle_Board` or during active gameplay is hard-blocked.
        /// </summary>
        public static bool IsBannerAllowedOnScreen(string screenName, bool isActiveGameplay)
        {
            if (isActiveGameplay) return false;
            if (string.IsNullOrWhiteSpace(screenName)) return false;
            return !BannerBannedScreens.Contains(screenName.Trim());
        }

        public bool CanShowBannerNow()
        {
            return IsBannerAllowedOnScreen(ActiveScreenName, IsActiveGameplay);
        }

        public void SetScreenContext(string screenName, bool activeGameplay)
        {
            ActiveScreenName = string.IsNullOrWhiteSpace(screenName) ? "01_Home_Battle_Hub" : screenName;
            IsActiveGameplay = activeGameplay || BannerBannedScreens.Contains(ActiveScreenName);
            _adMob?.SetGameplayActive(IsActiveGameplay);
        }

        /// <summary>
        /// Opt-in Rewarded-Ad-Only Mediation wrapper (Double Daily, Extra Hint, Continue).
        /// Never triggers forced interstitials or banners during gameplay.
        /// </summary>
        public void RequestRewardedAd(RewardedAdPlacement placement, Action<bool> onComplete)
        {
            if (_adMob == null) _adMob = FindFirstObjectByType<AdMobManager>();
            TrackEvent("rewarded_ad_requested", new Dictionary<string, string>
            {
                ["placement"] = placement.ToString(),
                ["screen"] = ActiveScreenName
            });

            if (_adMob != null)
            {
                _adMob.ShowRewardedAd(granted =>
                {
                    if (granted)
                    {
                        TrackEvent("rewarded_ad_completed", new Dictionary<string, string>
                        {
                            ["placement"] = placement.ToString()
                        });
                    }
                    onComplete?.Invoke(granted);
                });
                return;
            }

            bool devSim = Application.isEditor || Debug.isDebugBuild;
            onComplete?.Invoke(devSim);
        }

        public void TrackTutorialComplete(int boardSize) =>
            TrackEvent(EvtTutorialComplete, new Dictionary<string, string> { ["board_size"] = boardSize.ToString() });

        public void TrackFirstDuelWin(int elo, int bsiScore) =>
            TrackEvent(EvtFirstDuelWin, new Dictionary<string, string>
            {
                ["elo"] = elo.ToString(),
                ["bsi"] = bsiScore.ToString()
            });

        public void TrackDailyClaimed(int streakDay, bool doubled) =>
            TrackEvent(EvtDailyClaimed, new Dictionary<string, string>
            {
                ["streak_day"] = streakDay.ToString(),
                ["doubled"] = doubled ? "1" : "0"
            });

        public void TrackCharacterUnlocked(string characterId, int playerLevel) =>
            TrackEvent(EvtCharacterUnlocked, new Dictionary<string, string>
            {
                ["character_id"] = characterId ?? "",
                ["player_level"] = playerLevel.ToString()
            });

        public void TrackRoomCodeJoined(string source) =>
            TrackEvent(EvtRoomCodeJoined, new Dictionary<string, string>
            {
                ["source"] = string.IsNullOrWhiteSpace(source) ? "manual" : source
            });

        public void TrackShareCardClicked(int bsiScore, float topPercent) =>
            TrackEvent(EvtShareCardClicked, new Dictionary<string, string>
            {
                ["bsi"] = bsiScore.ToString(),
                ["top_pct"] = topPercent.ToString("F1")
            });

        public void EvaluateRetentionDayEvents(string firstInstallUtcDate, DateTime nowUtc, ref bool sentD1, ref bool sentD7)
        {
            if (string.IsNullOrWhiteSpace(firstInstallUtcDate)) return;
            if (!DateTime.TryParseExact(firstInstallUtcDate, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime installDate))
                return;

            int daysSinceInstall = (int)(nowUtc.Date - installDate.Date).TotalDays;
            if (daysSinceInstall >= 1 && !sentD1)
            {
                sentD1 = true;
                TrackEvent(EvtD1Return, new Dictionary<string, string> { ["days_since_install"] = daysSinceInstall.ToString() });
            }
            if (daysSinceInstall >= 7 && !sentD7)
            {
                sentD7 = true;
                TrackEvent(EvtD7Return, new Dictionary<string, string> { ["days_since_install"] = daysSinceInstall.ToString() });
            }
        }

        /// <summary>
        /// Computes Apple SKAdNetwork 4.0 conversion schema (0..63 fine value + coarse bucket)
        /// reflecting high-retention skill engagement for $1M global UA optimization.
        /// </summary>
        public static SkAdNetwork4Conversion ComputeSkAdNetwork4Conversion(
            int totalWins,
            int playerLevel,
            bool d1Returned,
            bool sharedStoryCard,
            bool joinedFriendRoom)
        {
            int fine = 0;
            fine += Math.Clamp(totalWins, 0, 15);
            fine += Math.Clamp(playerLevel - 1, 0, 15);
            if (d1Returned) fine += 12;
            if (sharedStoryCard) fine += 10;
            if (joinedFriendRoom) fine += 11;
            fine = Math.Clamp(fine, 0, 63);

            string coarse = fine >= 36 ? "high" : fine >= 14 ? "medium" : "low";
            bool lockWin = fine >= 48;
            return new SkAdNetwork4Conversion { FineValue = fine, CoarseValue = coarse, LockWindow = lockWin };
        }

        public void UpdateSkAdNetwork4(int totalWins, int playerLevel, bool d1Returned, bool sharedStoryCard, bool joinedFriendRoom)
        {
            LastSkAdConversion = ComputeSkAdNetwork4Conversion(totalWins, playerLevel, d1Returned, sharedStoryCard, joinedFriendRoom);
#if INKCLASH_NATIVE_SDK && UNITY_IOS && !UNITY_EDITOR
            // Forward LastSkAdConversion to native StoreKit SKAdNetwork 4.0 postback bridge when native SDK is compiled.
            Debug.Log($"[InkClash UA][SKAN4] fine={LastSkAdConversion.FineValue} coarse={LastSkAdConversion.CoarseValue} lock={LastSkAdConversion.LockWindow}");
#endif
        }

        public void TrackEvent(string eventName, Dictionary<string, string> parameters = null)
        {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            var rec = new UaTelemetryRecord
            {
                EventName = eventName.Trim(),
                TimestampUtc = DateTime.UtcNow.ToString("O"),
                Params = parameters ?? new Dictionary<string, string>()
            };
            if (_recentEvents.Count >= 64) _recentEvents.RemoveAt(0);
            _recentEvents.Add(rec);
            OnEventTracked?.Invoke(rec);

#if INKCLASH_NATIVE_SDK
            // Hook point for AppsFlyer.sendEvent(rec.EventName, rec.Params) & Adjust.trackEvent(...)
#endif
            Debug.Log($"[InkClash UA] Event -> {rec.EventName}");
        }
    }
}
