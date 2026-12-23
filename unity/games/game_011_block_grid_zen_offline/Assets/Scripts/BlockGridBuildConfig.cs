namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Single source of truth for Block Grid Zen (#011) release metadata, live AdMob Unit IDs,
    /// ESS Master Super Admin Game ID, and Google Play compliance constants.
    /// </summary>
    public static class BlockGridBuildConfig
    {
        public const string GameId = "011";
        public const string PlatformGameId = "block_grid_011";
        public const string DisplayTitle = "Block Grid Zen";
        public const string AndroidPackageId = "com.emperorsmartsolutions.block_grid_zen_offline";
        public const string AndroidVersionName = "1.1.3";
        public const int CurrentAndroidVersionCode = 5;

        // v1.1.3 ships with Google Play-linked Ready AdMob App ID (pub-9661048212416719~8154172127)
        // + Unity Ads Bidding Mediation & Direct SDK Fallback Waterfall (Game ID 800543800)
        // + Mandatory App Update Gate (Play In-App Updates + Store Redirect + Cancel/Exit)
        // + UMP EEA/UK GDPR Consent + ESS Multi-Game Firebase Push Notifications (FID + Play Integrity App Check)
        // + Live ESS AWS Master Super Admin policy control. Zero banners in gameplay.
        public const bool AdsEnabledInRelease = true;

        public const string AndroidAdMobAppId = "ca-app-pub-9661048212416719~8154172127";
        public const string AndroidBannerUnitId = "ca-app-pub-9661048212416719/2750811360";
        public const string AndroidInterstitialUnitId = "ca-app-pub-9661048212416719/1073225625";
        public const string AndroidRewardedUnitId = "ca-app-pub-9661048212416719/5447971944";
        public const string AndroidAppOpenUnitId = "ca-app-pub-9661048212416719/7962067605";

        // Public Unity Ads Android identifiers (AdMob Bidding Mediation + Direct SDK Fallback; Stats API Key stays strictly server-side / AdMob Console only)
        public const string AndroidUnityAdsGameId = "800543800";
        public const string AndroidUnityAdsBannerPlacement = "BP_Banner_Android";
        public const string AndroidUnityAdsInterstitialPlacement = "BP_Interstitial_Android";
        public const string AndroidUnityAdsRewardedPlacement = "BP_Rewarded_Android";

        public const string PrivacyPolicyUrl = "https://emperorsmartsolutions.com/privacy/block-grid-zen-offline/";
        public const string SupportEmail = "support@emperorsmartsolutions.com";
    }
}
