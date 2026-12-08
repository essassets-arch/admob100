//
// EssAdMobBridge.mm
// Emperor Smart Solutions — Universal iOS AdMob, Google UMP GDPR & Apple ATT Bridge
// Links against GoogleMobileAds, UserMessagingPlatform, and AppTrackingTransparency (iOS 15.0+).
//

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <AdSupport/AdSupport.h>

#if __has_include(<GoogleMobileAds/GoogleMobileAds.h>)
#import <GoogleMobileAds/GoogleMobileAds.h>
#define ESS_HAS_GMA_SDK 1
#else
#define ESS_HAS_GMA_SDK 0
#endif

#if __has_include(<UserMessagingPlatform/UserMessagingPlatform.h>)
#import <UserMessagingPlatform/UserMessagingPlatform.h>
#define ESS_HAS_UMP_SDK 1
#else
#define ESS_HAS_UMP_SDK 0
#endif

extern "C" void UnitySendMessage(const char *obj, const char *method, const char *msg);
extern UIViewController *UnityGetGLViewController(void);

static UIViewController *EssTopViewController(void) {
    UIViewController *root = UnityGetGLViewController();
    if (!root) {
        for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
            if ([scene isKindOfClass:[UIWindowScene class]]) {
                UIWindowScene *ws = (UIWindowScene *)scene;
                for (UIWindow *w in ws.windows) {
                    if (w.isKeyWindow && w.rootViewController) {
                        root = w.rootViewController;
                        break;
                    }
                }
            }
            if (root) break;
        }
    }
    while (root.presentedViewController && !root.presentedViewController.isBeingDismissed) {
        root = root.presentedViewController;
    }
    return root;
}

static NSString *EssSafeString(const char *cstr) {
    if (!cstr) return @"";
    return [NSString stringWithUTF8String:cstr] ?: @"";
}

#if ESS_HAS_GMA_SDK
@interface EssIosAdMobController : NSObject <GADBannerViewDelegate, GADFullScreenContentDelegate>
@property (nonatomic, copy) NSString *unityObjectName;
@property (nonatomic, copy) NSString *bannerUnitId;
@property (nonatomic, copy) NSString *interstitialUnitId;
@property (nonatomic, copy) NSString *rewardedUnitId;
@property (nonatomic, copy) NSString *appOpenUnitId;

@property (nonatomic, strong) GADBannerView *bannerView;
@property (nonatomic, strong) GADInterstitialAd *interstitialAd;
@property (nonatomic, strong) GADRewardedAd *rewardedAd;
@property (nonatomic, strong) GADAppOpenAd *appOpenAd;

@property (nonatomic, assign) BOOL initialized;
@property (nonatomic, assign) BOOL adsStarted;
@property (nonatomic, assign) BOOL bannerShouldShow;
@property (nonatomic, assign) BOOL rewardedEarnedInCurrentShow;
@property (nonatomic, assign) BOOL showingRewarded;
@property (nonatomic, assign) NSTimeInterval appOpenLoadedAt;
@property (nonatomic, assign) NSInteger bannerRetryAttempt;
@property (nonatomic, assign) NSInteger interstitialRetryAttempt;
@property (nonatomic, assign) NSInteger rewardedRetryAttempt;
@property (nonatomic, assign) NSInteger appOpenRetryAttempt;
@end

@implementation EssIosAdMobController

+ (instancetype)shared {
    static EssIosAdMobController *instance = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        instance = [[EssIosAdMobController alloc] init];
    });
    return instance;
}

- (void)sendUnityMethod:(NSString *)method message:(NSString *)message {
    NSString *objCopy = [self.unityObjectName copy];
    if (objCopy.length == 0) return;
    NSString *methodCopy = [method copy];
    NSString *msgCopy = [(message ?: @"") copy];
    dispatch_async(dispatch_get_main_queue(), ^{
        UnitySendMessage([objCopy UTF8String], [methodCopy UTF8String], [msgCopy UTF8String]);
    });
}

- (void)initializeWithObject:(NSString *)unityObj
                      banner:(NSString *)bannerId
                interstitial:(NSString *)interId
                    rewarded:(NSString *)rewardId
                     appOpen:(NSString *)appOpenId {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.unityObjectName = unityObj;
        self.bannerUnitId = bannerId;
        self.interstitialUnitId = interId;
        self.rewardedUnitId = rewardId;
        self.appOpenUnitId = appOpenId;

        if (self.initialized) {
            [self updateBannerVisibility];
            [self sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            return;
        }
        self.initialized = YES;

#if ESS_HAS_UMP_SDK
        UMPRequestParameters *params = [[UMPRequestParameters alloc] init];
        params.tagForUnderAgeOfConsent = NO;
        __weak typeof(self) weakSelf = self;
        [UMPConsentInformation.sharedInstance
            requestConsentInfoUpdateWithParameters:params
                                 completionHandler:^(NSError * _Nullable requestError) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            UIViewController *vc = EssTopViewController();
            [UMPConsentForm loadAndPresentIfRequiredFromViewController:vc
                                                     completionHandler:^(NSError * _Nullable formError) {
                [strongSelf requestAttThenStartMobileAds];
            }];
        }];
#else
        [self requestAttThenStartMobileAds];
#endif
    });
}

- (void)requestAttThenStartMobileAds {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 14.5, *)) {
            ATTrackingManagerAuthorizationStatus status = ATTrackingManager.trackingAuthorizationStatus;
            if (status == ATTrackingManagerAuthorizationStatusNotDetermined) {
                // Brief delay ensures the root UIWindow is fully active before showing Apple's ATT prompt.
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.6 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus newStatus) {
                        [self startMobileAdsSdk];
                    }];
                });
                return;
            }
        }
        [self startMobileAdsSdk];
    });
}

- (void)startMobileAdsSdk {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.adsStarted) {
            [self sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            return;
        }
        self.adsStarted = YES;
        __weak typeof(self) weakSelf = self;
        [[GADMobileAds sharedInstance] startWithCompletionHandler:^(GADInitializationStatus * _Nonnull status) {
            dispatch_async(dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) strongSelf = weakSelf;
                if (!strongSelf) return;
                [strongSelf setupAdaptiveBannerIfNeeded];
                [strongSelf loadInterstitial];
                [strongSelf loadRewarded];
                [strongSelf loadAppOpen];
                [strongSelf updateBannerVisibility];
                [strongSelf sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            });
        }];
    });
}

- (void)setupAdaptiveBannerIfNeeded {
    if (self.bannerUnitId.length == 0 || self.bannerView != nil) return;
    UIViewController *vc = EssTopViewController();
    if (!vc || !vc.view) return;

    CGRect frame = vc.view.bounds;
    if (@available(iOS 11.0, *)) {
        frame = UIEdgeInsetsInsetRect(vc.view.bounds, vc.view.safeAreaInsets);
    }
    CGFloat viewWidth = MAX(320.0, frame.size.width);
    GADAdSize adSize = GADCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(viewWidth);

    GADBannerView *banner = [[GADBannerView alloc] initWithAdSize:adSize];
    banner.adUnitID = self.bannerUnitId;
    banner.rootViewController = vc;
    banner.delegate = self;
    banner.translatesAutoresizingMaskIntoConstraints = NO;
    banner.hidden = !self.bannerShouldShow;
    [vc.view addSubview:banner];

    if (@available(iOS 11.0, *)) {
        [NSLayoutConstraint activateConstraints:@[
            [banner.bottomAnchor constraintEqualToAnchor:vc.view.safeAreaLayoutGuide.bottomAnchor],
            [banner.centerXAnchor constraintEqualToAnchor:vc.view.centerXAnchor]
        ]];
    } else {
        [NSLayoutConstraint activateConstraints:@[
            [banner.bottomAnchor constraintEqualToAnchor:vc.view.bottomAnchor],
            [banner.centerXAnchor constraintEqualToAnchor:vc.view.centerXAnchor]
        ]];
    }

    self.bannerView = banner;
    [banner loadRequest:[GADRequest request]];
}

- (void)setBannerVisible:(BOOL)visible {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.bannerShouldShow = visible;
        [self updateBannerVisibility];
    });
}

- (void)updateBannerVisibility {
    if (!self.bannerView) {
        [self sendUnityMethod:@"OnNativeBannerHeightPx" message:@"0"];
        return;
    }
    self.bannerView.hidden = !self.bannerShouldShow;
    if (self.bannerShouldShow) {
        CGFloat scale = UIScreen.mainScreen.scale;
        int heightPx = (int)llround(self.bannerView.adSize.size.height * scale);
        [self sendUnityMethod:@"OnNativeBannerHeightPx" message:[NSString stringWithFormat:@"%d", MAX(0, heightPx)]];
    } else {
        [self sendUnityMethod:@"OnNativeBannerHeightPx" message:@"0"];
    }
}

- (NSTimeInterval)retryDelayForAttempt:(NSInteger)attempt {
    if (attempt <= 0) return 5.0;
    if (attempt == 1) return 15.0;
    return 30.0;
}

- (void)loadInterstitial {
    if (self.interstitialUnitId.length == 0 || self.interstitialAd != nil) return;
    __weak typeof(self) weakSelf = self;
    [GADInterstitialAd loadWithAdUnitID:self.interstitialUnitId
                                request:[GADRequest request]
                      completionHandler:^(GADInterstitialAd * _Nullable ad, NSError * _Nullable error) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf) return;
        if (error || !ad) {
            if (strongSelf.interstitialRetryAttempt < 3) {
                NSTimeInterval delay = [strongSelf retryDelayForAttempt:strongSelf.interstitialRetryAttempt++];
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                    __strong typeof(weakSelf) retrySelf = weakSelf;
                    if (retrySelf && !retrySelf.interstitialAd) {
                        [retrySelf loadInterstitial];
                    }
                });
            }
            return;
        }
        strongSelf.interstitialRetryAttempt = 0;
        strongSelf.interstitialAd = ad;
        strongSelf.interstitialAd.fullScreenContentDelegate = strongSelf;
    }];
}

- (void)loadRewarded {
    if (self.rewardedUnitId.length == 0 || self.rewardedAd != nil) return;
    __weak typeof(self) weakSelf = self;
    [GADRewardedAd loadWithAdUnitID:self.rewardedUnitId
                            request:[GADRequest request]
                  completionHandler:^(GADRewardedAd * _Nullable ad, NSError * _Nullable error) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf) return;
        if (error || !ad) {
            if (strongSelf.rewardedRetryAttempt < 3) {
                NSTimeInterval delay = [strongSelf retryDelayForAttempt:strongSelf.rewardedRetryAttempt++];
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                    __strong typeof(weakSelf) retrySelf = weakSelf;
                    if (retrySelf && !retrySelf.rewardedAd) {
                        [retrySelf loadRewarded];
                    }
                });
            }
            return;
        }
        strongSelf.rewardedRetryAttempt = 0;
        strongSelf.rewardedAd = ad;
        strongSelf.rewardedAd.fullScreenContentDelegate = strongSelf;
    }];
}

- (void)warmUpRewarded {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.rewardedAd != nil || self.rewardedUnitId.length == 0) return;
        self.rewardedRetryAttempt = 0;
        [self loadRewarded];
    });
}

- (void)loadAppOpen {
    if (self.appOpenUnitId.length == 0 || self.appOpenAd != nil) return;
    __weak typeof(self) weakSelf = self;
    [GADAppOpenAd loadWithAdUnitID:self.appOpenUnitId
                           request:[GADRequest request]
                 completionHandler:^(GADAppOpenAd * _Nullable ad, NSError * _Nullable error) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf) return;
        if (error || !ad) {
            if (strongSelf.appOpenRetryAttempt < 3) {
                NSTimeInterval delay = [strongSelf retryDelayForAttempt:strongSelf.appOpenRetryAttempt++];
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                    __strong typeof(weakSelf) retrySelf = weakSelf;
                    if (retrySelf && !retrySelf.appOpenAd) {
                        [retrySelf loadAppOpen];
                    }
                });
            }
            return;
        }
        strongSelf.appOpenRetryAttempt = 0;
        strongSelf.appOpenAd = ad;
        strongSelf.appOpenAd.fullScreenContentDelegate = strongSelf;
        strongSelf.appOpenLoadedAt = [[NSDate date] timeIntervalSince1970];
    }];
}

- (BOOL)isInterstitialReady {
    return self.interstitialAd != nil;
}

- (BOOL)isRewardedReady {
    return self.rewardedAd != nil;
}

- (BOOL)isAppOpenReady {
    if (!self.appOpenAd) return NO;
    NSTimeInterval age = [[NSDate date] timeIntervalSince1970] - self.appOpenLoadedAt;
    return age < (4.0 * 3600.0);
}

- (void)showInterstitial {
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *vc = EssTopViewController();
        if (!self.interstitialAd || !vc) {
            [self loadInterstitial];
            return;
        }
        GADInterstitialAd *ad = self.interstitialAd;
        self.interstitialAd = nil;
        [ad presentFromRootViewController:vc];
        [self sendUnityMethod:@"OnNativeAdImpression" message:@"interstitial"];
    });
}

- (void)showAppOpen {
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *vc = EssTopViewController();
        if (![self isAppOpenReady] || !vc) {
            [self loadAppOpen];
            return;
        }
        GADAppOpenAd *ad = self.appOpenAd;
        self.appOpenAd = nil;
        [ad presentFromRootViewController:vc];
        [self sendUnityMethod:@"OnNativeAdImpression" message:@"app_open"];
    });
}

- (void)showRewardedWithUserId:(NSString *)userId customData:(NSString *)customData {
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *vc = EssTopViewController();
        if (!self.rewardedAd || !vc) {
            [self loadRewarded];
            [self sendUnityMethod:@"OnNativeRewardedResult" message:@"0"];
            return;
        }
        GADRewardedAd *ad = self.rewardedAd;
        self.rewardedAd = nil;
        self.showingRewarded = YES;
        self.rewardedEarnedInCurrentShow = NO;

        if (userId.length > 0 || customData.length > 0) {
            GADServerSideVerificationOptions *ssv = [[GADServerSideVerificationOptions alloc] init];
            if (userId.length > 0) ssv.userIdentifier = userId;
            if (customData.length > 0) ssv.customRewardString = customData;
            ad.serverSideVerificationOptions = ssv;
        }

        __weak typeof(self) weakSelf = self;
        [ad presentFromRootViewController:vc userDidEarnRewardHandler:^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                strongSelf.rewardedEarnedInCurrentShow = YES;
            }
        }];
    });
}

- (BOOL)isPrivacyOptionsRequired {
#if ESS_HAS_UMP_SDK
    return UMPConsentInformation.sharedInstance.privacyOptionsRequirementStatus == UMPPrivacyOptionsRequirementStatusRequired;
#else
    return NO;
#endif
}

- (void)openPrivacyOptionsForm {
#if ESS_HAS_UMP_SDK
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *vc = EssTopViewController();
        if (!vc) return;
        [UMPConsentForm presentPrivacyOptionsFormFromViewController:vc completionHandler:^(NSError * _Nullable formError) {
            // Preferences updated cleanly inside Google UMP SDK
        }];
    });
#endif
}

#pragma mark - GADBannerViewDelegate

- (void)bannerViewDidReceiveAd:(GADBannerView *)bannerView {
    self.bannerRetryAttempt = 0;
    [self updateBannerVisibility];
    [self sendUnityMethod:@"OnNativeAdImpression" message:@"banner"];
}

- (void)bannerView:(GADBannerView *)bannerView didFailToReceiveAdWithError:(NSError *)error {
    [self sendUnityMethod:@"OnNativeBannerHeightPx" message:@"0"];
    if (self.bannerRetryAttempt < 3 && self.bannerView) {
        NSTimeInterval delay = [self retryDelayForAttempt:self.bannerRetryAttempt++];
        __weak typeof(self) weakSelf = self;
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf && strongSelf.bannerView) {
                [strongSelf.bannerView loadRequest:[GADRequest request]];
            }
        });
    }
}

#pragma mark - GADFullScreenContentDelegate

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad {
    if (self.showingRewarded) {
        self.showingRewarded = NO;
        BOOL earned = self.rewardedEarnedInCurrentShow;
        self.rewardedEarnedInCurrentShow = NO;
        [self sendUnityMethod:@"OnNativeRewardedResult" message:(earned ? @"1" : @"0")];
        [self loadRewarded];
    } else {
        if (!self.interstitialAd) [self loadInterstitial];
        if (!self.appOpenAd) [self loadAppOpen];
    }
}

- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError *)error {
    if (self.showingRewarded) {
        self.showingRewarded = NO;
        self.rewardedEarnedInCurrentShow = NO;
        [self sendUnityMethod:@"OnNativeRewardedResult" message:@"0"];
        [self loadRewarded];
    } else {
        [self loadInterstitial];
        [self loadAppOpen];
    }
}

@end
#endif

extern "C" {

void EssIosAdMob_Initialize(const char *unityObj, const char *bannerId, const char *interId, const char *rewardId, const char *appOpenId) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] initializeWithObject:EssSafeString(unityObj)
                                                  banner:EssSafeString(bannerId)
                                            interstitial:EssSafeString(interId)
                                                rewarded:EssSafeString(rewardId)
                                                 appOpen:EssSafeString(appOpenId)];
#else
    NSString *obj = EssSafeString(unityObj);
    if (obj.length > 0) {
        UnitySendMessage([obj UTF8String], "OnNativeAdsReady", "1");
    }
#endif
}

void EssIosAdMob_SetBannerVisible(bool visible) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] setBannerVisible:visible ? YES : NO];
#endif
}

bool EssIosAdMob_IsInterstitialReady(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isInterstitialReady] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_ShowInterstitial(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] showInterstitial];
#endif
}

bool EssIosAdMob_IsRewardedReady(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isRewardedReady] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_WarmUpRewarded(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] warmUpRewarded];
#endif
}

void EssIosAdMob_ShowRewardedWithSsv(const char *ssvUserId, const char *ssvCustomData) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] showRewardedWithUserId:EssSafeString(ssvUserId)
                                                customData:EssSafeString(ssvCustomData)];
#endif
}

bool EssIosAdMob_IsAppOpenReady(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isAppOpenReady] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_ShowAppOpen(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] showAppOpen];
#endif
}

bool EssIosAdMob_IsPrivacyOptionsRequired(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isPrivacyOptionsRequired] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_OpenPrivacyOptionsForm(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] openPrivacyOptionsForm];
#endif
}

}
