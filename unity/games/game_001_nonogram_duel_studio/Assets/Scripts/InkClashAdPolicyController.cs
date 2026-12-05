using System;
using Emperor.Core;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class RemoteAdMobPolicy
    {
        public int adFreeFirstNGames = 4;          // New-user Ad Honeymoon Shield (controlled live from Admin Panel!)
        public int interstitialCooldownSec = 150;
        public int maxInterstitialsPerSession = 6;
        public bool bannerInGameplay = false;      // Permanently locked false
        public float rewardedCoinMultiplier = 2.0f;
    }

    /// <summary>
    /// Isolated InkClash AdMob Policy Orchestrator (wraps shared Emperor.Core.AdMobManager without modifying #011).
    /// Enforces the Founder-Controlled New-User Honeymoon Shield (default: first 4 games completely ad-free
    /// for banners and interstitials), while keeping opt-in Rewarded Ads available anytime.
    /// </summary>
    public class InkClashAdPolicyController : MonoBehaviour
    {
        private AdMobManager _adMob;
        private RemoteAdMobPolicy _policy = new RemoteAdMobPolicy();
        private int _gamesCompleted;

        public RemoteAdMobPolicy Policy => _policy;
        public int GamesCompleted => _gamesCompleted;
        public bool IsInAdFreeHoneymoon => _gamesCompleted < Math.Max(0, _policy.adFreeFirstNGames);
        public int AdFreeGamesRemaining => Math.Max(0, _policy.adFreeFirstNGames - _gamesCompleted);

        private void Awake()
        {
            _adMob = GetComponent<AdMobManager>() ?? FindFirstObjectByType<AdMobManager>();
        }

        public void SetGamesCompleted(int count)
        {
            _gamesCompleted = Math.Max(0, count);
        }

        public void ApplyRemotePolicy(RemoteAdMobPolicy remote)
        {
            if (remote == null) return;
            _policy = new RemoteAdMobPolicy
            {
                adFreeFirstNGames = Math.Clamp(remote.adFreeFirstNGames, 0, 20),
                interstitialCooldownSec = Math.Max(90, remote.interstitialCooldownSec),
                maxInterstitialsPerSession = Math.Clamp(remote.maxInterstitialsPerSession, 0, 12),
                bannerInGameplay = false, // Non-negotiable Emperor UI Director invariant
                rewardedCoinMultiplier = Math.Clamp(remote.rewardedCoinMultiplier, 1f, 4f)
            };
        }

        private bool IsAdsDisabled => _adMob != null && !_adMob.AdsEnabled;

        public bool ShouldAllowLobbyBanner()
        {
            if (IsAdsDisabled) return false;
            if (IsInAdFreeHoneymoon) return false;
            return _adMob == null || _adMob.IsLobbyBannerVisible;
        }

        public bool CanShowPostMatchInterstitial(bool isRematchFlow = false)
        {
            if (IsAdsDisabled) return false;
            if (isRematchFlow) return false;
            if (IsInAdFreeHoneymoon) return false;
            return _adMob != null && _adMob.CanShowInterstitialNow();
        }

        public void SetGameplayActive(bool active)
        {
            // During active gameplay, Ads-Off release, OR New-User Honeymoon, banner is strictly hidden!
            bool hideBanner = active || IsAdsDisabled || IsInAdFreeHoneymoon;
            _adMob?.SetGameplayActive(hideBanner);
        }

        public string GetHoneymoonStatusBadge()
        {
            if (IsAdsDisabled)
            {
                return "AD-FREE EDITION · ZERO ADS";
            }
            if (IsInAdFreeHoneymoon)
            {
                return $"AD-FREE HONEYMOON ({_gamesCompleted}/{_policy.adFreeFirstNGames} GAMES)";
            }
            return "ETHICAL ADS · ZERO GAMEPLAY BANNERS";
        }
    }
}
