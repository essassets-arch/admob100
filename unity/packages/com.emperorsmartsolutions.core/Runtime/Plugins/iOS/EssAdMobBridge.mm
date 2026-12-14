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

static UIViewController *EssRootUnityViewController(void) {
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
    return root;
}

static UIViewController *EssTopViewController(void) {
    UIViewController *root = EssRootUnityViewController();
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
@property (nonatomic, assign) BOOL attPromptDispatched;
@property (nonatomic, assign) BOOL bannerShouldShow;
@property (nonatomic, assign) BOOL bannerLoaded;
@property (nonatomic, assign) BOOL bannerLoading;
@property (nonatomic, assign) NSTimeInterval lastBannerLoadAt;
@property (nonatomic, assign) BOOL rewardedEarnedInCurrentShow;
@property (nonatomic, assign) BOOL showingRewarded;
@property (nonatomic, copy) NSString *activeFullScreenFormat;
@property (nonatomic, assign) NSTimeInterval appOpenLoadedAt;
@property (nonatomic, assign) NSTimeInterval lastInterstitialLoadAt;
@property (nonatomic, assign) NSTimeInterval lastRewardedLoadAt;
@property (nonatomic, assign) NSTimeInterval lastAppOpenLoadAt;
@property (nonatomic, assign) BOOL interstitialLoading;
@property (nonatomic, assign) BOOL rewardedLoading;
@property (nonatomic, assign) BOOL appOpenLoading;
@property (nonatomic, assign) NSInteger bannerRetryAttempt;
@property (nonatomic, assign) NSInteger interstitialRetryAttempt;
@property (nonatomic, assign) NSInteger rewardedRetryAttempt;
@property (nonatomic, assign) NSInteger appOpenRetryAttempt;
@property (nonatomic, strong) id didBecomeActiveObserver;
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
                if (UIApplication.sharedApplication.applicationState == UIApplicationStateActive) {
                    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.35 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                        [self invokeAttPromptWithFailsafe];
                    });
                } else if (!self.didBecomeActiveObserver) {
                    __weak typeof(self) weakSelf = self;
                    self.didBecomeActiveObserver = [[NSNotificationCenter defaultCenter]
                        addObserverForName:UIApplicationDidBecomeActiveNotification
                                    object:nil
                                     queue:[NSOperationQueue mainQueue]
                                usingBlock:^(NSNotification * _Nonnull note) {
                        __strong typeof(weakSelf) strongSelf = weakSelf;
                        if (!strongSelf) return;
                        if (strongSelf.didBecomeActiveObserver) {
                            [[NSNotificationCenter defaultCenter] removeObserver:strongSelf.didBecomeActiveObserver];
                            strongSelf.didBecomeActiveObserver = nil;
                        }
                        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.25 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                            [strongSelf invokeAttPromptWithFailsafe];
                        });
                    }];
                    // Failsafe if scene becomes active before observer registers
                    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(4.5 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                        __strong typeof(weakSelf) strongSelf = weakSelf;
                        if (strongSelf && !strongSelf.adsStarted && !strongSelf.attPromptDispatched) {
                            [strongSelf invokeAttPromptWithFailsafe];
                        }
                    });
                }
                return;
            }
        }
        [self startMobileAdsSdk];
    });
}

- (void)invokeAttPromptWithFailsafe {
    if (self.attPromptDispatched) return;
    self.attPromptDispatched = YES;
    if (@available(iOS 14.5, *)) {
        if (ATTrackingManager.trackingAuthorizationStatus != ATTrackingManagerAuthorizationStatusNotDetermined) {
            [self startMobileAdsSdk];
            return;
        }
        __weak typeof(self) weakSelf = self;
        // Guarantee MobileAds starts even if iOS ATT prompt stalls under Screen Time / MDM restrictions
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(4.5 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf && !strongSelf.adsStarted) {
                [strongSelf startMobileAdsSdk];
            }
        });
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus newStatus) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                [strongSelf startMobileAdsSdk];
            }
        }];
    } else {
        [self startMobileAdsSdk];
    }
}

- (void)startMobileAdsSdk {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.adsStarted) {
            [self setupAdaptiveBannerIfNeeded];
            [self updateBannerVisibility];
            [self sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            return;
        }
        self.adsStarted = YES;
        __weak typeof(self) weakSelf = self;
        [[GADMobileAds sharedInstance] startWithCompletionHandler:^(GADInitializationStatus * _Nonnull status) {
            dispatch_async(dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) strongSelf = weakSelf;
                if (!strongSelf) return;
                if (strongSelf.bannerShouldShow) {
                    [strongSelf setupAdaptiveBannerIfNeeded];
                    [strongSelf requestBannerLoadIfEligible];
                }
                [strongSelf loadRewarded];
                [strongSelf updateBannerVisibility];
                [strongSelf sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            });
        }];
    });
}

- (void)attachBannerConstraints:(GADBannerView *)banner inViewController:(UIViewController *)vc {
    [banner removeFromSuperview];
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
    [vc.view bringSubviewToFront:banner];
}

- (void)setupAdaptiveBannerIfNeeded {
    if (!self.adsStarted || self.bannerUnitId.length == 0) return;
    UIViewController *vc = EssRootUnityViewController();
    if (!vc || !vc.view) return;

    if (self.bannerView != nil) {
        if (self.bannerView.superview != vc.view) {
            self.bannerView.rootViewController = vc;
            [self attachBannerConstraints:self.bannerView inViewController:vc];
        }
        [vc.view bringSubviewToFront:self.bannerView];
        return;
    }

    CGFloat width = 0.0;
    if (@available(iOS 11.0, *)) {
        width = vc.view.safeAreaLayoutGuide.layoutFrame.size.width;
    }
    if (width < 320.0) {
        width = vc.view.bounds.size.width;
    }
    if (width < 320.0) {
        width = UIScreen.mainScreen.bounds.size.width;
    }
    CGFloat viewWidth = MAX(320.0, width);
    GADAdSize adSize = GADCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(viewWidth);

    GADBannerView *banner = [[GADBannerView alloc] initWithAdSize:adSize];
    banner.adUnitID = self.bannerUnitId;
    banner.rootViewController = vc;
    banner.delegate = self;
    banner.translatesAutoresizingMaskIntoConstraints = NO;
    banner.hidden = YES;

    self.bannerLoaded = NO;
    self.bannerLoading = NO;
    self.bannerView = banner;
    [self attachBannerConstraints:banner inViewController:vc];
}

- (void)requestBannerLoadIfEligible {
    if (!self.adsStarted || !self.bannerShouldShow || !self.bannerView) return;
    if (self.bannerLoaded || self.bannerLoading) return;
    if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.lastBannerLoadAt > 0 && (now - self.lastBannerLoadAt) < 12.0) return;

    self.bannerLoading = YES;
    self.lastBannerLoadAt = now;
    [self.bannerView loadRequest:[GADRequest request]];
}

- (void)setBannerVisible:(BOOL)visible {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.bannerShouldShow = visible;
        if (visible && self.adsStarted) {
            [self setupAdaptiveBannerIfNeeded];
            if (!self.bannerLoaded && self.bannerRetryAttempt >= 2) {
                NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
                if ((now - self.lastBannerLoadAt) >= 45.0) {
                    self.bannerRetryAttempt = 0;
                }
            }
            [self requestBannerLoadIfEligible];
        }
        [self updateBannerVisibility];
    });
}

- (void)updateBannerVisibility {
    if (!self.bannerView) {
        [self sendUnityMethod:@"OnNativeBannerHeightPx" message:@"0"];
        return;
    }
    BOOL showNow = self.bannerShouldShow && self.bannerLoaded;
    self.bannerView.hidden = !showNow;
    if (showNow) {
        if (self.bannerView.superview) {
            [self.bannerView.superview bringSubviewToFront:self.bannerView];
        }
        CGFloat scale = UIScreen.mainScreen.scale;
        CGFloat ptHeight = MAX(self.bannerView.bounds.size.height, self.bannerView.adSize.size.height);
        int heightPx = (int)llround(ptHeight * scale);
        [self sendUnityMethod:@"OnNativeBannerHeightPx" message:[NSString stringWithFormat:@"%d", MAX(0, heightPx)]];
    } else {
        [self sendUnityMethod:@"OnNativeBannerHeightPx" message:@"0"];
    }
}

- (NSTimeInterval)retryDelayForAttempt:(NSInteger)attempt {
    if (attempt <= 0) return 15.0;
    return 45.0;
}

- (void)loadInterstitial {
    if (!self.adsStarted || self.interstitialUnitId.length == 0 || self.interstitialAd != nil || self.interstitialLoading) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.lastInterstitialLoadAt > 0 && (now - self.lastInterstitialLoadAt) < 12.0) return;
    self.interstitialLoading = YES;
    self.lastInterstitialLoadAt = now;
    __weak typeof(self) weakSelf = self;
    [GADInterstitialAd loadWithAdUnitID:self.interstitialUnitId
                                request:[GADRequest request]
                      completionHandler:^(GADInterstitialAd * _Nullable ad, NSError * _Nullable error) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf) return;
        strongSelf.interstitialLoading = NO;
        if (error || !ad) {
            if (strongSelf.interstitialRetryAttempt < 2) {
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

- (void)warmUpInterstitial {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (!self.adsStarted || self.interstitialAd != nil || self.interstitialUnitId.length == 0) return;
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if ((now - self.lastInterstitialLoadAt) >= 45.0) {
            self.interstitialRetryAttempt = 0;
        }
        [self loadInterstitial];
    });
}

- (void)loadRewarded {
    if (!self.adsStarted || self.rewardedUnitId.length == 0 || self.rewardedAd != nil || self.rewardedLoading) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.lastRewardedLoadAt > 0 && (now - self.lastRewardedLoadAt) < 12.0) return;
    self.rewardedLoading = YES;
    self.lastRewardedLoadAt = now;
    __weak typeof(self) weakSelf = self;
    [GADRewardedAd loadWithAdUnitID:self.rewardedUnitId
                            request:[GADRequest request]
                  completionHandler:^(GADRewardedAd * _Nullable ad, NSError * _Nullable error) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf) return;
        strongSelf.rewardedLoading = NO;
        if (error || !ad) {
            if (strongSelf.rewardedRetryAttempt < 2) {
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
        if (!self.adsStarted || self.rewardedAd != nil || self.rewardedUnitId.length == 0) return;
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if ((now - self.lastRewardedLoadAt) >= 45.0) {
            self.rewardedRetryAttempt = 0;
        }
        [self loadRewarded];
    });
}

- (void)loadAppOpen {
    if (!self.adsStarted || self.appOpenUnitId.length == 0 || self.appOpenAd != nil || self.appOpenLoading) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.lastAppOpenLoadAt > 0 && (now - self.lastAppOpenLoadAt) < 12.0) return;
    self.appOpenLoading = YES;
    self.lastAppOpenLoadAt = now;
    __weak typeof(self) weakSelf = self;
    [GADAppOpenAd loadWithAdUnitID:self.appOpenUnitId
                           request:[GADRequest request]
                 completionHandler:^(GADAppOpenAd * _Nullable ad, NSError * _Nullable error) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf) return;
        strongSelf.appOpenLoading = NO;
        if (error || !ad) {
            if (strongSelf.appOpenRetryAttempt < 2) {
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

- (void)warmUpAppOpen {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (!self.adsStarted || [self isAppOpenReady] || self.appOpenUnitId.length == 0) return;
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if ((now - self.lastAppOpenLoadAt) >= 45.0) {
            self.appOpenRetryAttempt = 0;
        }
        [self loadAppOpen];
    });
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
        self.showingRewarded = NO;
        self.activeFullScreenFormat = @"interstitial";
        [ad presentFromRootViewController:vc];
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
        self.showingRewarded = NO;
        self.activeFullScreenFormat = @"app_open";
        [ad presentFromRootViewController:vc];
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
        self.activeFullScreenFormat = @"rewarded";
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
    self.bannerLoading = NO;
    self.bannerLoaded = YES;
    self.bannerRetryAttempt = 0;
    [self updateBannerVisibility];
}

- (void)bannerViewDidRecordImpression:(GADBannerView *)bannerView {
    [self sendUnityMethod:@"OnNativeAdImpression" message:@"banner"];
}

- (void)bannerView:(GADBannerView *)bannerView didFailToReceiveAdWithError:(NSError *)error {
    self.bannerLoading = NO;
    self.bannerLoaded = NO;
    [self updateBannerVisibility];
    if (self.bannerRetryAttempt < 2 && self.bannerShouldShow && self.bannerView) {
        NSTimeInterval delay = [self retryDelayForAttempt:self.bannerRetryAttempt++];
        __weak typeof(self) weakSelf = self;
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf && strongSelf.bannerView && strongSelf.bannerShouldShow && !strongSelf.bannerLoaded) {
                [strongSelf requestBannerLoadIfEligible];
            }
        });
    }
}

#pragma mark - GADFullScreenContentDelegate

- (void)adDidRecordImpression:(id<GADFullScreenPresentingAd>)ad {
    NSString *fmt = self.activeFullScreenFormat.length > 0
        ? self.activeFullScreenFormat
        : (self.showingRewarded ? @"rewarded" : @"interstitial");
    [self sendUnityMethod:@"OnNativeAdImpression" message:fmt];
}

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad {
    self.activeFullScreenFormat = nil;
    if (self.showingRewarded) {
        self.showingRewarded = NO;
        BOOL earned = self.rewardedEarnedInCurrentShow;
        self.rewardedEarnedInCurrentShow = NO;
        [self sendUnityMethod:@"OnNativeRewardedResult" message:(earned ? @"1" : @"0")];
        [self loadRewarded];
    } else if ([ad isKindOfClass:[GADAppOpenAd class]]) {
        self.appOpenRetryAttempt = 0;
        if (!self.appOpenAd) [self loadAppOpen];
    } else {
        self.interstitialRetryAttempt = 0;
        if (!self.interstitialAd) [self loadInterstitial];
    }
}

- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError *)error {
    self.activeFullScreenFormat = nil;
    if (self.showingRewarded) {
        self.showingRewarded = NO;
        self.rewardedEarnedInCurrentShow = NO;
        [self sendUnityMethod:@"OnNativeRewardedResult" message:@"0"];
        [self loadRewarded];
    } else if ([ad isKindOfClass:[GADAppOpenAd class]]) {
        [self loadAppOpen];
    } else {
        [self loadInterstitial];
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

void EssIosAdMob_WarmUpInterstitial(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] warmUpInterstitial];
#endif
}

void EssIosAdMob_WarmUpAppOpen(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] warmUpAppOpen];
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
