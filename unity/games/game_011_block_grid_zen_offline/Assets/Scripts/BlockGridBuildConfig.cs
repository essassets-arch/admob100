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
        public const string AndroidVersionName = "1.1.0";
        public const int CurrentAndroidVersionCode = 2;

        // v1.1.0 ships with UX-Safe Google AdMob (pub-9661048212416719) + UMP EEA/UK GDPR Consent
        // + Live ESS AWS Master Super Admin policy control. Zero banners during active gameplay.
        public const bool AdsEnabledInRelease = true;

        public const string AndroidAdMobAppId = "ca-app-pub-9661048212416719~3666942836";
        public const string AndroidBannerUnitId = "ca-app-pub-9661048212416719/9797236911";
        public const string AndroidInterstitialUnitId = "ca-app-pub-9661048212416719/3231828562";
        public const string AndroidRewardedUnitId = "ca-app-pub-9661048212416719/3742964450";
        public const string AndroidAppOpenUnitId = "ca-app-pub-9661048212416719/7602318413";

        public const string PrivacyPolicyUrl = "https://emperorsmartsolutions.com/privacy/block-grid-zen-offline/";
        public const string SupportEmail = "support@emperorsmartsolutions.com";
    }
}
