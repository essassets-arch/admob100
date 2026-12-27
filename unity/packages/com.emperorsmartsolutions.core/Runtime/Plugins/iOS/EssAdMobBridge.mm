//
// EssAdMobBridge.mm
// Emperor Smart Solutions — Universal iOS AdMob, Google UMP GDPR & Apple ATT Bridge
// Links against GoogleMobileAds, UserMessagingPlatform, and AppTrackingTransparency (iOS 15.0+).
//

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AVFoundation/AVFoundation.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <AdSupport/AdSupport.h>
#import <objc/message.h>
#include <stdlib.h>
#include <string.h>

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

#if __has_include(<UnityAds/UnityAds.h>) && __has_include(<UnityAds/UnityAds-Swift.h>)
#import <UnityAds/UnityAds.h>
#import <UnityAds/UnityAds-Swift.h>
#define ESS_HAS_UNITY_ADS_SDK 1
#else
#define ESS_HAS_UNITY_ADS_SDK 0
#endif

#if __has_include(<UnityAdapter/GADMediationAdapterUnity.h>)
#import <UnityAdapter/GADMediationAdapterUnity.h>
#define ESS_HAS_UNITY_MEDIATION_ADAPTER 1
#else
#define ESS_HAS_UNITY_MEDIATION_ADAPTER 0
#endif

extern "C" void UnitySendMessage(const char *obj, const char *method, const char *msg);
extern "C" void UnityPause(int pause);
extern "C" int UnityIsPaused(void);
extern "C" UIViewController *UnityGetGLViewController(void);
extern "C" UIWindow *UnityGetMainWindow(void);

static BOOL EssIsUsableGameWindow(UIWindow *w) {
    if (!w || w.hidden || w.alpha <= 0.01 || !w.rootViewController) return NO;
    if (fabs(w.windowLevel - UIWindowLevelNormal) >= 1.0) return NO;
    NSString *cls = NSStringFromClass([w class]) ?: @"";
    if ([cls containsString:@"TextEffects"] || [cls containsString:@"Keyboard"]) return NO;
    return YES;
}

static UIViewController *EssRootUnityViewController(void) {
    UIViewController *glVc = UnityGetGLViewController();
    if (glVc && EssIsUsableGameWindow(glVc.viewIfLoaded.window)) {
        return glVc;
    }
    UIViewController *fallback = nil;
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
        if (![scene isKindOfClass:[UIWindowScene class]]) continue;
        UIWindowScene *ws = (UIWindowScene *)scene;
        if (ws.session.role && ![ws.session.role isEqualToString:UIWindowSceneSessionRoleApplication]) continue;
        if (ws.activationState != UISceneActivationStateForegroundActive &&
            ws.activationState != UISceneActivationStateForegroundInactive) {
            continue;
        }
        BOOL isActive = (ws.activationState == UISceneActivationStateForegroundActive);
        for (UIWindow *w in ws.windows) {
            if (!EssIsUsableGameWindow(w)) continue;
            if (isActive && w.isKeyWindow) {
                return w.rootViewController;
            }
            if (!fallback) {
                fallback = w.rootViewController;
            }
        }
    }
    return fallback ?: glVc;
}

static UIViewController *EssTopViewController(void) {
    UIViewController *root = EssRootUnityViewController();
    if (!root || root.isBeingDismissed || root.isBeingPresented) {
        return nil;
    }
    while (root.presentedViewController &&
           !root.presentedViewController.isBeingDismissed &&
           !root.presentedViewController.isBeingPresented) {
        root = root.presentedViewController;
    }
    if (!root || root.presentedViewController.isBeingDismissed || root.presentedViewController.isBeingPresented) {
        return nil;
    }
    if (root.viewIfLoaded && (root.viewIfLoaded.window == nil || root.viewIfLoaded.window.hidden)) {
        return nil;
    }
    return root;
}

static NSString *EssSafeString(const char *cstr) {
    if (!cstr) return @"";
    return [NSString stringWithUTF8String:cstr] ?: @"";
}

#if ESS_HAS_UNITY_ADS_SDK
@interface EssUnityInterstitialDelegate : NSObject <UADSInterstitialShowDelegate>
@property (nonatomic, copy) void (^onShowStart)(void);
@property (nonatomic, copy) void (^onShowFinished)(void);
@property (nonatomic, copy) void (^onShowFailed)(NSInteger code, NSString *message);
@end

@implementation EssUnityInterstitialDelegate
- (void)showDidStart:(UADSInterstitialAd *)unityAd {
    if (self.onShowStart) self.onShowStart();
}
- (void)showDidClick:(UADSInterstitialAd *)unityAd {}
- (void)showDidComplete:(UADSInterstitialAd *)unityAd with:(enum UADSShowFinishState)finishState {
    if (self.onShowFinished) self.onShowFinished();
}
- (void)showDidFail:(UADSInterstitialAd *)unityAd error:(id<UnityAdsError>)error {
    NSInteger code = error ? error.code : -1;
    NSString *msg = error ? (error.message ?: @"") : @"";
    if (self.onShowFailed) {
        self.onShowFailed(code, msg);
    } else if (self.onShowFinished) {
        self.onShowFinished();
    }
}
@end

@interface EssUnityRewardedDelegate : NSObject <UADSRewardedShowDelegate>
@property (nonatomic, copy) void (^onShowStart)(void);
@property (nonatomic, copy) void (^onReward)(void);
@property (nonatomic, copy) void (^onComplete)(BOOL completed);
@property (nonatomic, copy) void (^onFail)(NSInteger code, NSString *message);
@end

@implementation EssUnityRewardedDelegate
- (void)showDidStart:(UADSRewardedAd *)unityAd {
    if (self.onShowStart) self.onShowStart();
}
- (void)showDidClick:(UADSRewardedAd *)unityAd {}
- (void)showDidReceiveReward:(UADSRewardedAd *)unityAd {
    if (self.onReward) self.onReward();
}
- (void)showDidComplete:(UADSRewardedAd *)unityAd with:(enum UADSShowFinishState)finishState {
    if (self.onComplete) self.onComplete(finishState == UADSShowFinishStateCompleted);
}
- (void)showDidFail:(UADSRewardedAd *)unityAd error:(id<UnityAdsError>)error {
    NSInteger code = error ? error.code : -1;
    NSString *msg = error ? (error.message ?: @"") : @"";
    if (self.onFail) self.onFail(code, msg);
}
@end

@interface EssUnityBannerDelegate : NSObject <UADSBannerAdDelegate>
@property (nonatomic, copy) void (^onImpression)(void);
@property (nonatomic, copy) void (^onFailShow)(void);
@end

@implementation EssUnityBannerDelegate
- (void)bannerImpression:(UADSBannerAd *)banner {
    if (self.onImpression) self.onImpression();
}
- (void)bannerDidClick:(UADSBannerAd *)banner {}
- (void)bannerDidFailShow:(UADSBannerAd *)banner error:(id<UnityAdsError>)error {
    if (self.onFailShow) self.onFailShow();
}
@end
#endif

#if ESS_HAS_GMA_SDK
@interface EssIosAdMobController : NSObject <GADBannerViewDelegate, GADFullScreenContentDelegate, GADNativeAdLoaderDelegate, GADNativeAdDelegate>
@property (nonatomic, copy) NSString *unityObjectName;
@property (nonatomic, copy) NSString *bannerUnitId;
@property (nonatomic, copy) NSString *interstitialUnitId;
@property (nonatomic, copy) NSString *rewardedUnitId;
@property (nonatomic, copy) NSString *appOpenUnitId;
@property (nonatomic, copy) NSString *nativeUnitId;

@property (nonatomic, strong) GADBannerView *bannerView;
@property (nonatomic, strong) GADInterstitialAd *interstitialAd;
@property (nonatomic, strong) GADRewardedAd *rewardedAd;
@property (nonatomic, strong) GADAppOpenAd *appOpenAd;
@property (nonatomic, strong) GADAdLoader *nativeAdLoader;
@property (nonatomic, strong) GADNativeAd *preloadedNativeAd;
@property (nonatomic, strong) GADNativeAd *displayedNativeAd;
@property (nonatomic, assign) BOOL nativeAdLoading;
@property (nonatomic, assign) NSTimeInterval lastNativeAdLoadAt;
@property (nonatomic, assign) NSTimeInterval nativeAdLoadedAt;
@property (nonatomic, assign) NSInteger nativeAdRetryAttempt;
@property (nonatomic, assign) BOOL nativeOverlayVisible;
@property (nonatomic, assign) BOOL nativeCloseUnlocked;
@property (nonatomic, assign) NSInteger nativeOverlaySeq;
@property (nonatomic, assign) NSInteger nativeCountdownRemaining;
@property (nonatomic, strong) NSTimer *nativeCountdownTimer;
@property (nonatomic, strong) UIView *nativeOverlayView;
@property (nonatomic, strong) UIButton *nativeCloseButton;
@property (nonatomic, strong) UIScrollView *nativeAdScrollContainer;
@property (nonatomic, strong) GADNativeAdView *nativeAdView;

@property (nonatomic, assign) BOOL initialized;
@property (nonatomic, assign) BOOL adsStarted;
@property (nonatomic, assign) BOOL attPromptDispatched;
@property (nonatomic, assign) BOOL bannerShouldShow;
@property (nonatomic, assign) BOOL bannerAtTop;
@property (nonatomic, strong) NSArray<NSLayoutConstraint *> *adMobBannerConstraints;
@property (nonatomic, strong) NSArray<NSLayoutConstraint *> *unityBannerConstraints;
@property (nonatomic, assign) BOOL bannerLoaded;
@property (nonatomic, assign) BOOL bannerFailed;
@property (nonatomic, assign) BOOL bannerLoading;
@property (nonatomic, assign) NSTimeInterval lastBannerLoadAt;
@property (nonatomic, assign) BOOL rewardedEarnedInCurrentShow;
@property (nonatomic, assign) BOOL rewardedCallbackSent;
@property (nonatomic, assign) BOOL rewardedInFlight;
@property (nonatomic, assign) BOOL showingRewarded;
@property (nonatomic, assign) BOOL interstitialAllowUnityFallback;
@property (nonatomic, copy) NSString *pendingRewardedUserId;
@property (nonatomic, copy) NSString *pendingRewardedCustomData;
@property (nonatomic, copy) NSString *activeFullScreenFormat;
@property (nonatomic, assign) NSTimeInterval appOpenLoadedAt;
@property (nonatomic, assign) NSTimeInterval lastInterstitialLoadAt;
@property (nonatomic, assign) NSTimeInterval lastRewardedLoadAt;
@property (nonatomic, assign) NSTimeInterval lastAppOpenLoadAt;
@property (nonatomic, assign) NSTimeInterval lastUnityInitAttemptAt;
@property (nonatomic, assign) NSTimeInterval lastUnityInterstitialLoadAt;
@property (nonatomic, assign) NSTimeInterval lastUnityRewardedLoadAt;
@property (nonatomic, assign) NSTimeInterval lastUnityBannerLoadAt;
@property (nonatomic, assign) BOOL interstitialLoading;
@property (nonatomic, assign) BOOL rewardedLoading;
@property (nonatomic, assign) BOOL appOpenLoading;
@property (nonatomic, assign) NSInteger bannerRetryAttempt;
@property (nonatomic, assign) NSInteger interstitialRetryAttempt;
@property (nonatomic, assign) NSInteger rewardedRetryAttempt;
@property (nonatomic, assign) NSInteger appOpenRetryAttempt;
@property (nonatomic, strong) id didBecomeActiveObserver;
@property (nonatomic, strong) id appWillResignActiveObserver;
@property (nonatomic, strong) id appDidBecomeActiveLifecycleObserver;
@property (nonatomic, assign) BOOL unityPausedByAd;
@property (nonatomic, assign) BOOL appInBackground;
@property (nonatomic, assign) BOOL deferResumeUnityUntilActive;
@property (nonatomic, assign) NSInteger fullScreenShowSeq;
@property (nonatomic, assign) BOOL fullScreenContentVerified;
@property (nonatomic, strong) id<GADFullScreenPresentingAd> presentingGmaAd;
@property (nonatomic, weak) UIViewController *presentingViewControllerRef;
@property (nonatomic, assign) NSInteger appOpenPendingRetries;

// Unity Ads Direct SDK Fallback Waterfall State
@property (nonatomic, copy) NSString *unityGameId;
@property (nonatomic, copy) NSString *unityBannerPlacement;
@property (nonatomic, copy) NSString *unityInterstitialPlacement;
@property (nonatomic, copy) NSString *unityRewardedPlacement;
@property (nonatomic, assign) BOOL unityTestMode;
@property (nonatomic, assign) BOOL unityInitStarted;
@property (nonatomic, assign) BOOL unityInitialized;
@property (nonatomic, assign) BOOL unityInterstitialLoading;
@property (nonatomic, assign) BOOL unityRewardedLoading;
@property (nonatomic, assign) BOOL unityBannerLoading;
@property (nonatomic, assign) BOOL unityRewardedEarned;
@property (nonatomic, assign) NSInteger unityInterstitialRetryAttempt;
@property (nonatomic, assign) NSInteger unityRewardedRetryAttempt;
@property (nonatomic, assign) NSInteger unityBannerRetryAttempt;
@property (nonatomic, strong) NSMutableArray<NSString *> *recentDiagnostics;
#if ESS_HAS_UNITY_ADS_SDK
@property (nonatomic, strong) UADSInterstitialAd *unityInterstitialAd;
@property (nonatomic, strong) UADSRewardedAd *unityRewardedAd;
@property (nonatomic, strong) UADSInterstitialAd *presentingUnityInterstitialAd;
@property (nonatomic, strong) UADSRewardedAd *presentingUnityRewardedAd;
@property (nonatomic, strong) UADSBannerAd *unityBannerAd;
@property (nonatomic, strong) EssUnityInterstitialDelegate *unityInterstitialDelegate;
@property (nonatomic, strong) EssUnityRewardedDelegate *unityRewardedDelegate;
@property (nonatomic, strong) EssUnityBannerDelegate *unityBannerDelegate;
#endif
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

- (instancetype)init {
    self = [super init];
    if (self) {
        _recentDiagnostics = [NSMutableArray array];
        __weak typeof(self) weakSelf = self;
        _appWillResignActiveObserver = [[NSNotificationCenter defaultCenter]
            addObserverForName:UIApplicationWillResignActiveNotification
                        object:nil
                         queue:[NSOperationQueue mainQueue]
                    usingBlock:^(NSNotification * _Nonnull note) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                strongSelf.appInBackground = YES;
            }
        }];
        _appDidBecomeActiveLifecycleObserver = [[NSNotificationCenter defaultCenter]
            addObserverForName:UIApplicationDidBecomeActiveNotification
                        object:nil
                         queue:[NSOperationQueue mainQueue]
                    usingBlock:^(NSNotification * _Nonnull note) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            strongSelf.appInBackground = NO;
            if (strongSelf.deferResumeUnityUntilActive) {
                [strongSelf resumeUnityAfterFullScreenAd];
            }
            if (strongSelf.adsStarted && strongSelf.bannerShouldShow && !strongSelf.bannerLoaded) {
                [strongSelf requestBannerLoadIfEligible];
            }
            if (strongSelf.adsStarted && strongSelf.nativeUnitId.length > 0 && strongSelf.preloadedNativeAd == nil && !strongSelf.nativeOverlayVisible) {
                [strongSelf loadNativeAd];
            }
            if (strongSelf.adsStarted) {
                [strongSelf updateBannerVisibility];
            }
        }];
    }
    return self;
}

- (void)dealloc {
    [self cleanupNativeOverlayViewsOnly];
    self.preloadedNativeAd = nil;
    self.nativeAdLoader = nil;
    if (self.appWillResignActiveObserver) {
        [[NSNotificationCenter defaultCenter] removeObserver:self.appWillResignActiveObserver];
        self.appWillResignActiveObserver = nil;
    }
    if (self.appDidBecomeActiveLifecycleObserver) {
        [[NSNotificationCenter defaultCenter] removeObserver:self.appDidBecomeActiveLifecycleObserver];
        self.appDidBecomeActiveLifecycleObserver = nil;
    }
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

- (void)emitDiagnostic:(NSString *)detail {
    if (detail.length == 0) return;
    NSLog(@"[ESSAdMob] %@", detail);
    @synchronized (self) {
        if (!self.recentDiagnostics) {
            self.recentDiagnostics = [NSMutableArray array];
        }
        [self.recentDiagnostics addObject:detail];
        while (self.recentDiagnostics.count > 8) {
            [self.recentDiagnostics removeObjectAtIndex:0];
        }
    }
    [self sendUnityMethod:@"OnNativeAdDiagnostic" message:detail];
}

- (NSString *)diagnosticSummaryJson {
    NSUserDefaults *defaults = [NSUserDefaults standardUserDefaults];
    NSInteger gdprApplies = [defaults integerForKey:@"IABTCF_gdprApplies"];
    NSInteger umpConsentStatus = 0;
    NSInteger privacyReq = 0;
#if ESS_HAS_UMP_SDK
    umpConsentStatus = (NSInteger)UMPConsentInformation.sharedInstance.consentStatus;
    privacyReq = (NSInteger)UMPConsentInformation.sharedInstance.privacyOptionsRequirementStatus;
#endif
    NSInteger attStatus = -1;
    NSString *idfaStr = @"not_authorized";
    if (@available(iOS 14.5, *)) {
        attStatus = (NSInteger)ATTrackingManager.trackingAuthorizationStatus;
        if (attStatus == (NSInteger)ATTrackingManagerAuthorizationStatusAuthorized) {
            NSString *uuid = ASIdentifierManager.sharedManager.advertisingIdentifier.UUIDString;
            if (uuid.length > 0 && ![uuid isEqualToString:@"00000000-0000-0000-0000-000000000000"]) {
                idfaStr = uuid;
            }
        }
    }
    BOOL unityInterReady = NO;
    BOOL unityRewReady = NO;
    BOOL unityBannerReady = NO;
#if ESS_HAS_UNITY_ADS_SDK
    unityInterReady = (self.unityInterstitialAd != nil);
    unityRewReady = (self.unityRewardedAd != nil);
    unityBannerReady = (self.unityBannerAd != nil);
#endif
    NSArray<NSString *> *recentCopy = @[];
    @synchronized (self) {
        recentCopy = self.recentDiagnostics ? [self.recentDiagnostics copy] : @[];
    }
    NSDictionary *infoDict = NSBundle.mainBundle.infoDictionary;
    NSString *shortVer = infoDict[@"CFBundleShortVersionString"] ?: @"";
    NSString *buildVer = infoDict[@"CFBundleVersion"] ?: @"";
    NSDictionary *payload = @{
        @"appVer": [NSString stringWithFormat:@"%@ (%@)", shortVer, buildVer],
        @"adsStarted": @(self.adsStarted),
        @"hasUnitySdk": @(ESS_HAS_UNITY_ADS_SDK),
        @"hasUnityAdapter": @(ESS_HAS_UNITY_MEDIATION_ADAPTER),
        @"umpStatus": @(umpConsentStatus),
        @"privacyReq": @(privacyReq),
        @"gdprApplies": @(gdprApplies),
        @"attStatus": @(attStatus),
        @"idfa": idfaStr,
        @"unityInit": @(self.unityInitialized),
        @"presenting": @(self.activeFullScreenFormat.length > 0),
        @"bannerAtTop": @(self.bannerAtTop),
        @"bannerShouldShow": @(self.bannerShouldShow),
        @"gmaBanner": @(self.bannerLoaded),
        @"unityBanner": @(unityBannerReady),
        @"gmaInter": @(self.interstitialAd != nil),
        @"unityInter": @(unityInterReady),
        @"gmaRew": @(self.rewardedAd != nil),
        @"unityRew": @(unityRewReady),
        @"gmaAppOpen": @([self isAppOpenReady]),
        @"gmaNative": @(self.preloadedNativeAd != nil),
        @"nativeLoading": @(self.nativeAdLoading),
        @"nativeOverlay": @(self.nativeOverlayVisible),
        @"recent": recentCopy
    };
    NSError *jsonErr = nil;
    NSData *data = [NSJSONSerialization dataWithJSONObject:payload options:0 error:&jsonErr];
    if (!data || jsonErr) return @"{}";
    return [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding] ?: @"{}";
}

- (void)pauseUnityForFullScreenAd {
    if (!self.unityPausedByAd) {
        self.unityPausedByAd = YES;
        if (!UnityIsPaused()) {
            UnityPause(1);
        }
    }
}

- (void)resumeUnityAfterFullScreenAd {
    if (!self.unityPausedByAd && !UnityIsPaused()) {
        return;
    }
    if (self.appInBackground || UIApplication.sharedApplication.applicationState != UIApplicationStateActive) {
        self.deferResumeUnityUntilActive = YES;
        return;
    }
    self.deferResumeUnityUntilActive = NO;
    self.unityPausedByAd = NO;
    if (UnityIsPaused()) {
        UnityPause(0);
    }
    NSError *audioErr = nil;
    [[AVAudioSession sharedInstance] setCategory:AVAudioSessionCategoryAmbient error:&audioErr];
    UIWindow *win = UnityGetMainWindow() ?: EssRootUnityViewController().viewIfLoaded.window;
    if (win && !win.hidden && !win.isKeyWindow) {
        [win makeKeyAndVisible];
    }
}

- (NSInteger)beginFullScreenShowForFormat:(NSString *)format {
    self.fullScreenShowSeq += 1;
    self.fullScreenContentVerified = NO;
    self.activeFullScreenFormat = format;
    [self updateBannerVisibility];
    return self.fullScreenShowSeq;
}

- (void)markFullScreenContentVerified {
    self.fullScreenContentVerified = YES;
}

- (void)releasePresentingAdReferences {
    self.presentingGmaAd = nil;
    self.presentingViewControllerRef = nil;
#if ESS_HAS_UNITY_ADS_SDK
    self.presentingUnityInterstitialAd = nil;
    self.presentingUnityRewardedAd = nil;
#endif
}

- (void)clearFullScreenShowTracking {
    self.fullScreenShowSeq += 1;
    self.activeFullScreenFormat = nil;
    [self releasePresentingAdReferences];
    [self updateBannerVisibility];
}

- (void)handleBlankModalRecoveredForFormat:(NSString *)format seq:(NSInteger)seq {
    if (self.fullScreenShowSeq != seq) return;
    [self clearFullScreenShowTracking];
    [self resumeUnityAfterFullScreenAd];
    if ([format isEqualToString:@"rewarded"] || [format isEqualToString:@"unity_rewarded"]) {
        self.rewardedEarnedInCurrentShow = NO;
        self.unityRewardedEarned = NO;
        [self emitRewardedResultOnce:NO];
        [self loadRewarded];
        [self loadUnityRewarded];
    } else if ([format isEqualToString:@"interstitial"] || [format isEqualToString:@"unity_interstitial"]) {
        [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
        [self loadInterstitial];
        [self loadUnityInterstitial];
    } else if ([format isEqualToString:@"app_open"]) {
        [self loadAppOpen];
    }
}

- (void)scheduleBlankModalWatchdogForFormat:(NSString *)format seq:(NSInteger)seq {
    __weak typeof(self) weakSelf = self;
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(6.0 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf || strongSelf.fullScreenShowSeq != seq) return;
        if (strongSelf.fullScreenContentVerified || strongSelf.appInBackground) return;
        UIViewController *anchorVc = strongSelf.presentingViewControllerRef ?: EssRootUnityViewController();
        UIViewController *presented = anchorVc.presentedViewController ?: EssRootUnityViewController().presentedViewController;
        if (presented != nil && !presented.isBeingDismissed) {
            UIViewController *dismissHost = presented.presentingViewController ?: anchorVc ?: EssRootUnityViewController();
            NSString *vcClass = NSStringFromClass([presented class]) ?: @"unknown";
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"blank_modal_watchdog:%@:%@", format, vcClass]];
            [dismissHost dismissViewControllerAnimated:YES completion:^{
                __strong typeof(weakSelf) cbSelf = weakSelf;
                if (cbSelf) {
                    [cbSelf handleBlankModalRecoveredForFormat:format seq:seq];
                }
            }];
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(1.0 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) fSelf = weakSelf;
                if (fSelf && fSelf.fullScreenShowSeq == seq) {
                    [fSelf handleBlankModalRecoveredForFormat:format seq:seq];
                }
            });
        } else {
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"blank_show_stalled:%@", format]];
            [strongSelf handleBlankModalRecoveredForFormat:format seq:seq];
        }
    });
}

- (void)configureUnityAdsFallback:(NSString *)gameId
                             banner:(NSString *)bannerPlacement
                       interstitial:(NSString *)interPlacement
                           rewarded:(NSString *)rewardPlacement
                           testMode:(BOOL)testMode {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.unityGameId = gameId ?: @"";
        self.unityBannerPlacement = bannerPlacement ?: @"";
        self.unityInterstitialPlacement = interPlacement ?: @"";
        self.unityRewardedPlacement = rewardPlacement ?: @"";
        self.unityTestMode = testMode;
        [self syncUnityMediationTestMode];
        if (self.adsStarted && self.unityGameId.length > 0) {
            [self startUnityAdsIfConfigured];
        }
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
            UIViewController *vc = EssTopViewController() ?: EssRootUnityViewController();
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

- (void)updateUnitIdsBanner:(NSString *)bannerId
               interstitial:(NSString *)interId
                   rewarded:(NSString *)rewardId
                    appOpen:(NSString *)appOpenId {
    dispatch_async(dispatch_get_main_queue(), ^{
        BOOL bannerChanged = ![self.bannerUnitId isEqualToString:(bannerId ?: @"")];
        BOOL interChanged = ![self.interstitialUnitId isEqualToString:(interId ?: @"")];
        BOOL rewardChanged = ![self.rewardedUnitId isEqualToString:(rewardId ?: @"")];
        BOOL appOpenChanged = ![self.appOpenUnitId isEqualToString:(appOpenId ?: @"")];

        self.bannerUnitId = bannerId ?: @"";
        self.interstitialUnitId = interId ?: @"";
        self.rewardedUnitId = rewardId ?: @"";
        self.appOpenUnitId = appOpenId ?: @"";
        if (!self.adsStarted) return;

        if (bannerChanged) {
            if (self.bannerView) {
                [self.bannerView removeFromSuperview];
                self.bannerView = nil;
            }
            self.bannerLoaded = NO;
            self.bannerLoading = NO;
            self.bannerFailed = NO;
            self.bannerRetryAttempt = 0;
            self.lastBannerLoadAt = 0;
            if (self.bannerShouldShow) {
                [self setupAdaptiveBannerIfNeeded];
                [self requestBannerLoadIfEligible];
            }
        }
        if (interChanged) {
            self.interstitialAd = nil;
            self.interstitialLoading = NO;
            self.interstitialRetryAttempt = 0;
            self.lastInterstitialLoadAt = 0;
            [self loadInterstitial];
        }
        if (rewardChanged) {
            self.rewardedAd = nil;
            self.rewardedLoading = NO;
            self.rewardedRetryAttempt = 0;
            self.lastRewardedLoadAt = 0;
            [self loadRewarded];
        }
        if (appOpenChanged) {
            self.appOpenAd = nil;
            self.appOpenLoading = NO;
            self.appOpenRetryAttempt = 0;
            self.lastAppOpenLoadAt = 0;
            [self loadAppOpen];
        }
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
            [self startUnityAdsIfConfigured];
            [self setupAdaptiveBannerIfNeeded];
            [self updateBannerVisibility];
            [self sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            return;
        }
        self.adsStarted = YES;
        [self syncUnityAdsPrivacy];
        [GADMobileAds sharedInstance].audioVideoManager.audioSessionIsApplicationManaged = NO;
        __weak typeof(self) weakSelf = self;
        // Failsafe: start Unity Ads fallback even if GMA initialization stalls on slow/offline start
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(3.5 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) fbSelf = weakSelf;
            if (fbSelf && !fbSelf.unityInitialized && !fbSelf.unityInitStarted && fbSelf.unityGameId.length > 0) {
                [fbSelf startUnityAdsIfConfigured];
            }
        });
        [[GADMobileAds sharedInstance] startWithCompletionHandler:^(GADInitializationStatus * _Nonnull status) {
            dispatch_async(dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) strongSelf = weakSelf;
                if (!strongSelf) return;
                [strongSelf startUnityAdsIfConfigured];
                [strongSelf setupAdaptiveBannerIfNeeded];
                [strongSelf requestBannerLoadIfEligible];
                [strongSelf loadInterstitial];
                [strongSelf loadRewarded];
                [strongSelf loadAppOpen];
                [strongSelf loadNativeAd];
                [strongSelf updateBannerVisibility];
                [strongSelf sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            });
        }];
    });
}

- (void)attachBannerConstraints:(GADBannerView *)banner inViewController:(UIViewController *)vc {
    if (self.adMobBannerConstraints.count > 0) {
        [NSLayoutConstraint deactivateConstraints:self.adMobBannerConstraints];
        self.adMobBannerConstraints = nil;
    }
    if (banner.superview != vc.view) {
        [banner removeFromSuperview];
        [vc.view addSubview:banner];
    }
    NSArray<NSLayoutConstraint *> *constraints;
    if (@available(iOS 11.0, *)) {
        NSLayoutConstraint *edge = self.bannerAtTop
            ? [banner.topAnchor constraintEqualToAnchor:vc.view.safeAreaLayoutGuide.topAnchor]
            : [banner.bottomAnchor constraintEqualToAnchor:vc.view.safeAreaLayoutGuide.bottomAnchor];
        constraints = @[
            edge,
            [banner.centerXAnchor constraintEqualToAnchor:vc.view.centerXAnchor],
            [banner.widthAnchor constraintEqualToConstant:320.0],
            [banner.heightAnchor constraintEqualToConstant:50.0]
        ];
    } else {
        NSLayoutConstraint *edge = self.bannerAtTop
            ? [banner.topAnchor constraintEqualToAnchor:vc.view.topAnchor]
            : [banner.bottomAnchor constraintEqualToAnchor:vc.view.bottomAnchor];
        constraints = @[
            edge,
            [banner.centerXAnchor constraintEqualToAnchor:vc.view.centerXAnchor],
            [banner.widthAnchor constraintEqualToConstant:320.0],
            [banner.heightAnchor constraintEqualToConstant:50.0]
        ];
    }
    self.adMobBannerConstraints = constraints;
    [NSLayoutConstraint activateConstraints:constraints];
    [vc.view bringSubviewToFront:banner];
}

- (void)attachUnityBannerConstraints:(UIView *)bannerView inViewController:(UIViewController *)vc {
    if (self.unityBannerConstraints.count > 0) {
        [NSLayoutConstraint deactivateConstraints:self.unityBannerConstraints];
        self.unityBannerConstraints = nil;
    }
    if (bannerView.superview != vc.view) {
        [bannerView removeFromSuperview];
        [vc.view addSubview:bannerView];
    }
    NSArray<NSLayoutConstraint *> *constraints;
    if (@available(iOS 11.0, *)) {
        NSLayoutConstraint *edge = self.bannerAtTop
            ? [bannerView.topAnchor constraintEqualToAnchor:vc.view.safeAreaLayoutGuide.topAnchor]
            : [bannerView.bottomAnchor constraintEqualToAnchor:vc.view.safeAreaLayoutGuide.bottomAnchor];
        constraints = @[
            edge,
            [bannerView.centerXAnchor constraintEqualToAnchor:vc.view.centerXAnchor],
            [bannerView.widthAnchor constraintEqualToConstant:320.0],
            [bannerView.heightAnchor constraintEqualToConstant:50.0]
        ];
    } else {
        NSLayoutConstraint *edge = self.bannerAtTop
            ? [bannerView.topAnchor constraintEqualToAnchor:vc.view.topAnchor]
            : [bannerView.bottomAnchor constraintEqualToAnchor:vc.view.bottomAnchor];
        constraints = @[
            edge,
            [bannerView.centerXAnchor constraintEqualToAnchor:vc.view.centerXAnchor],
            [bannerView.widthAnchor constraintEqualToConstant:320.0],
            [bannerView.heightAnchor constraintEqualToConstant:50.0]
        ];
    }
    self.unityBannerConstraints = constraints;
    [NSLayoutConstraint activateConstraints:constraints];
    [vc.view bringSubviewToFront:bannerView];
}

- (void)setBannerAtTop:(BOOL)top {
    dispatch_async(dispatch_get_main_queue(), ^{
        self->_bannerAtTop = top;
        UIViewController *vc = EssRootUnityViewController();
        if (vc && vc.view) {
            if (self.bannerView != nil) {
                self.bannerView.rootViewController = vc;
                [self attachBannerConstraints:self.bannerView inViewController:vc];
            }
#if ESS_HAS_UNITY_ADS_SDK
            if (self.unityBannerAd != nil) {
                [self attachUnityBannerConstraints:self.unityBannerAd.view inViewController:vc];
            }
#endif
            [vc.view setNeedsLayout];
            [vc.view layoutIfNeeded];
        }
        [self updateBannerVisibility];
    });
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

    // Strictly compact 320x50pt standard banner (prevents oversized ~110pt Large Anchored Adaptive banners)
    GADAdSize adSize = GADAdSizeBanner;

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
    if (!self.adsStarted || !self.bannerView) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.bannerLoading && self.lastBannerLoadAt > 0 && (now - self.lastBannerLoadAt) >= 15.0) {
        self.bannerLoading = NO;
    }
    if (self.bannerLoaded || self.bannerLoading) return;
    if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive) return;
    if (self.lastBannerLoadAt > 0 && (now - self.lastBannerLoadAt) < 12.0) {
        if (self.bannerShouldShow) {
            NSTimeInterval remaining = MAX(1.5, 12.5 - (now - self.lastBannerLoadAt));
            __weak typeof(self) weakSelf = self;
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(remaining * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) retrySelf = weakSelf;
                if (retrySelf && retrySelf.bannerShouldShow && !retrySelf.bannerLoaded) {
                    [retrySelf requestBannerLoadIfEligible];
                }
            });
        }
        return;
    }

    self.bannerLoading = YES;
    self.lastBannerLoadAt = now;
    [self.bannerView loadRequest:[GADRequest request]];
}

- (void)setBannerVisible:(BOOL)visible {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.bannerShouldShow = visible;
        if (visible && self.adsStarted) {
            [self maybeRetryUnityAdsInit];
            [self setupAdaptiveBannerIfNeeded];
            NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
            if (!self.bannerLoaded && self.bannerRetryAttempt >= 2 && (now - self.lastBannerLoadAt) >= 15.0) {
                self.bannerRetryAttempt = 0;
            }
            if (!self.bannerLoaded && self.unityBannerRetryAttempt >= 2 && (now - self.lastUnityBannerLoadAt) >= 15.0) {
                self.unityBannerRetryAttempt = 0;
            }
            [self requestBannerLoadIfEligible];
            if (!self.bannerLoaded && (self.bannerUnitId.length == 0 || self.bannerFailed || (self.lastBannerLoadAt > 0 && (now - self.lastBannerLoadAt) >= 5.0))) {
                [self loadUnityBannerFallbackIfEligible];
            } else if (!self.bannerLoaded) {
                __weak typeof(self) weakSelf = self;
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(5.5 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                    __strong typeof(weakSelf) fbSelf = weakSelf;
                    if (fbSelf && fbSelf.bannerShouldShow && !fbSelf.bannerLoaded) {
                        [fbSelf loadUnityBannerFallbackIfEligible];
                    }
                });
            }
        }
        [self updateBannerVisibility];
    });
}

- (void)updateBannerVisibility {
    BOOL fullScreenOpen = self.showingRewarded || self.nativeOverlayVisible || (self.activeFullScreenFormat.length > 0);
    BOOL showAdMob = !fullScreenOpen && self.bannerShouldShow && self.bannerLoaded && (self.bannerView != nil);
    BOOL showUnity = NO;
#if ESS_HAS_UNITY_ADS_SDK
    showUnity = !fullScreenOpen && self.bannerShouldShow && !self.bannerLoaded && (self.unityBannerAd != nil);
    if (self.unityBannerAd != nil) {
        self.unityBannerAd.view.hidden = !showUnity;
        if (showUnity && self.unityBannerAd.view.superview) {
            [self.unityBannerAd.view.superview bringSubviewToFront:self.unityBannerAd.view];
        }
    }
#endif
    if (self.bannerView != nil) {
        self.bannerView.hidden = !showAdMob;
        if (showAdMob && self.bannerView.superview) {
            [self.bannerView.superview bringSubviewToFront:self.bannerView];
            [self.bannerView layoutIfNeeded];
        }
    }

    CGFloat scale = UIScreen.mainScreen.scale;
    int heightPx = 0;
    if (showAdMob && self.bannerView != nil) {
        CGFloat rawPt = MAX(self.bannerView.bounds.size.height, self.bannerView.adSize.size.height);
        CGFloat clampedPt = MIN(MAX(rawPt, 50.0), 54.0);
        heightPx = (int)llround(clampedPt * scale);
    } else if (showUnity) {
#if ESS_HAS_UNITY_ADS_SDK
        CGFloat rawPt = MAX(self.unityBannerAd.view.bounds.size.height, 50.0);
        CGFloat clampedPt = MIN(rawPt, 54.0);
        heightPx = (int)llround(clampedPt * scale);
#endif
    }
    [self sendUnityMethod:@"OnNativeBannerHeightPx" message:[NSString stringWithFormat:@"%d", MAX(0, heightPx)]];
}

- (NSTimeInterval)retryDelayForAttempt:(NSInteger)attempt {
    if (attempt <= 0) return 15.0;
    return 45.0;
}

- (void)loadInterstitial {
    if (!self.adsStarted || self.interstitialUnitId.length == 0 || self.interstitialAd != nil) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.interstitialLoading && (now - self.lastInterstitialLoadAt) >= 20.0) {
        self.interstitialLoading = NO;
    }
    if (self.interstitialLoading) return;
    if (self.lastInterstitialLoadAt > 0 && (now - self.lastInterstitialLoadAt) < 8.0) return;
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
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"gma_interstitial_load_fail:%ld:%@", (long)error.code, error.localizedDescription ?: @""]];
            [strongSelf loadUnityInterstitial];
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
        [self maybeRetryUnityAdsInit];
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if (self.adsStarted && self.interstitialAd == nil && self.interstitialUnitId.length > 0) {
            if ((now - self.lastInterstitialLoadAt) >= 8.0) {
                self.interstitialRetryAttempt = 0;
            }
            [self loadInterstitial];
        }
        if (self.unityInitialized) {
            if ((now - self.lastUnityInterstitialLoadAt) >= 8.0) {
                self.unityInterstitialRetryAttempt = 0;
            }
            [self loadUnityInterstitial];
        }
    });
}

- (void)loadRewarded {
    if (!self.adsStarted || self.rewardedUnitId.length == 0 || self.rewardedAd != nil) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.rewardedLoading && (now - self.lastRewardedLoadAt) >= 20.0) {
        self.rewardedLoading = NO;
    }
    if (self.rewardedLoading) return;
    if (self.lastRewardedLoadAt > 0 && (now - self.lastRewardedLoadAt) < 8.0) return;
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
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"gma_rewarded_load_fail:%ld:%@", (long)error.code, error.localizedDescription ?: @""]];
            [strongSelf loadUnityRewarded];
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
        [self maybeRetryUnityAdsInit];
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if (self.adsStarted && self.rewardedAd == nil && self.rewardedUnitId.length > 0) {
            if ((now - self.lastRewardedLoadAt) >= 8.0) {
                self.rewardedRetryAttempt = 0;
            }
            [self loadRewarded];
        }
        if (self.unityInitialized) {
            if ((now - self.lastUnityRewardedLoadAt) >= 8.0) {
                self.unityRewardedRetryAttempt = 0;
            }
            [self loadUnityRewarded];
        }
    });
}

- (void)loadAppOpen {
    if (!self.adsStarted || self.appOpenUnitId.length == 0 || self.appOpenAd != nil) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.appOpenLoading && (now - self.lastAppOpenLoadAt) >= 20.0) {
        self.appOpenLoading = NO;
    }
    if (self.appOpenLoading) return;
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
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"gma_app_open_load_fail:%ld:%@", (long)error.code, error.localizedDescription ?: @""]];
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
    if (self.interstitialAd != nil) return YES;
#if ESS_HAS_UNITY_ADS_SDK
    if (self.unityInterstitialAd != nil) return YES;
#endif
    return NO;
}

- (BOOL)isAdMobInterstitialReady {
    return self.interstitialAd != nil;
}

- (BOOL)isRewardedReady {
    if (self.rewardedInFlight) return NO;
    if (self.rewardedAd != nil) return YES;
#if ESS_HAS_UNITY_ADS_SDK
    if (self.unityRewardedAd != nil) return YES;
#endif
    return NO;
}

- (BOOL)isAppOpenReady {
    if (!self.appOpenAd) return NO;
    NSTimeInterval age = [[NSDate date] timeIntervalSince1970] - self.appOpenLoadedAt;
    return age < (4.0 * 3600.0);
}

- (void)showInterstitial {
    [self showInterstitialAllowUnityFallback:YES];
}

- (void)showInterstitialAllowUnityFallback:(BOOL)allowUnityFallback {
    dispatch_async(dispatch_get_main_queue(), ^{
        if ([self.activeFullScreenFormat isEqualToString:@"interstitial"] ||
            [self.activeFullScreenFormat isEqualToString:@"unity_interstitial"]) {
            return;
        }
        self.interstitialAllowUnityFallback = allowUnityFallback;
        if (self.rewardedInFlight || self.nativeOverlayVisible || self.activeFullScreenFormat.length > 0 ||
            UIApplication.sharedApplication.applicationState != UIApplicationStateActive) {
            [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
            return;
        }
        UIViewController *vc = EssTopViewController();
        if (!vc) {
            [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
            return;
        }
        if (!self.interstitialAd) {
            if (allowUnityFallback) [self maybeRetryUnityAdsInit];
            BOOL fbShown = allowUnityFallback ? [self tryShowUnityInterstitialFallbackFromViewController:vc] : NO;
            [self loadInterstitial];
            if (!fbShown) {
                [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
            }
            return;
        }
        GADInterstitialAd *ad = self.interstitialAd;
        NSError *presentError = nil;
        if (![ad canPresentFromRootViewController:vc error:&presentError]) {
            self.interstitialAd = nil;
            [self emitDiagnostic:[NSString stringWithFormat:@"gma_interstitial_cant_present:%ld:%@", (long)presentError.code, presentError.localizedDescription ?: @""]];
            [self loadInterstitial];
            BOOL fbShown = allowUnityFallback ? [self tryShowUnityInterstitialFallbackFromViewController:vc] : NO;
            if (!fbShown) {
                [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
            }
            return;
        }
        self.interstitialAd = nil;
        self.presentingGmaAd = ad;
        self.presentingViewControllerRef = vc;
        NSInteger seq = [self beginFullScreenShowForFormat:@"interstitial"];
        [self scheduleBlankModalWatchdogForFormat:@"interstitial" seq:seq];
        [self pauseUnityForFullScreenAd];
        [ad presentFromRootViewController:vc];
    });
}

- (void)showAppOpen {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.rewardedInFlight || self.nativeOverlayVisible || self.activeFullScreenFormat.length > 0 ||
            UIApplication.sharedApplication.applicationState != UIApplicationStateActive) return;
        UIViewController *root = EssRootUnityViewController();
        UIViewController *vc = EssTopViewController();
        if (!vc && root.presentedViewController &&
            (root.presentedViewController.isBeingDismissed || root.presentedViewController.isBeingPresented) &&
            self.appOpenPendingRetries < 3 && [self isAppOpenReady]) {
            self.appOpenPendingRetries += 1;
            __weak typeof(self) weakSelf = self;
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.20 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) strongSelf = weakSelf;
                if (strongSelf) [strongSelf showAppOpen];
            });
            return;
        }
        self.appOpenPendingRetries = 0;
        if (![self isAppOpenReady] || !vc) {
            [self loadAppOpen];
            return;
        }
        GADAppOpenAd *ad = self.appOpenAd;
        NSError *presentError = nil;
        if (![ad canPresentFromRootViewController:vc error:&presentError]) {
            self.appOpenAd = nil;
            [self emitDiagnostic:[NSString stringWithFormat:@"gma_app_open_cant_present:%ld:%@", (long)presentError.code, presentError.localizedDescription ?: @""]];
            [self loadAppOpen];
            return;
        }
        self.appOpenAd = nil;
        self.presentingGmaAd = ad;
        self.presentingViewControllerRef = vc;
        NSInteger seq = [self beginFullScreenShowForFormat:@"app_open"];
        [self scheduleBlankModalWatchdogForFormat:@"app_open" seq:seq];
        [self pauseUnityForFullScreenAd];
        [ad presentFromRootViewController:vc];
    });
}

- (void)emitRewardedResultOnce:(BOOL)earned {
    if (self.rewardedCallbackSent) return;
    self.rewardedCallbackSent = YES;
    self.rewardedInFlight = NO;
    self.showingRewarded = NO;
    self.pendingRewardedUserId = nil;
    self.pendingRewardedCustomData = nil;
    [self updateBannerVisibility];
    [self sendUnityMethod:@"OnNativeRewardedResult" message:(earned ? @"1" : @"0")];
}

- (void)showRewardedWithUserId:(NSString *)userId customData:(NSString *)customData {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.rewardedInFlight) {
            return;
        }
        if (self.activeFullScreenFormat.length > 0 || self.nativeOverlayVisible) {
            [self sendUnityMethod:@"OnNativeRewardedResult" message:@"0"];
            return;
        }
        self.rewardedInFlight = YES;
        self.rewardedCallbackSent = NO;
        self.pendingRewardedUserId = userId;
        self.pendingRewardedCustomData = customData;
        if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive) {
            [self loadRewarded];
            [self emitRewardedResultOnce:NO];
            return;
        }
        UIViewController *vc = EssTopViewController();
        if (!vc) {
            [self loadRewarded];
            [self emitRewardedResultOnce:NO];
            return;
        }
        if (!self.rewardedAd) {
            [self maybeRetryUnityAdsInit];
            [self loadRewarded];
            if (![self tryShowUnityRewardedFallbackFromViewController:vc userId:userId customData:customData]) {
                [self emitRewardedResultOnce:NO];
            }
            return;
        }
        GADRewardedAd *ad = self.rewardedAd;
        NSError *presentError = nil;
        if (![ad canPresentFromRootViewController:vc error:&presentError]) {
            self.rewardedAd = nil;
            [self emitDiagnostic:[NSString stringWithFormat:@"gma_rewarded_cant_present:%ld:%@", (long)presentError.code, presentError.localizedDescription ?: @""]];
            [self loadRewarded];
            if (![self tryShowUnityRewardedFallbackFromViewController:vc userId:userId customData:customData]) {
                [self emitRewardedResultOnce:NO];
            }
            return;
        }
        self.rewardedAd = nil;
        self.presentingGmaAd = ad;
        self.presentingViewControllerRef = vc;
        self.showingRewarded = YES;
        self.rewardedEarnedInCurrentShow = NO;
        NSInteger seq = [self beginFullScreenShowForFormat:@"rewarded"];
        [self scheduleBlankModalWatchdogForFormat:@"rewarded" seq:seq];

        if (userId.length > 0 || customData.length > 0) {
            GADServerSideVerificationOptions *ssv = [[GADServerSideVerificationOptions alloc] init];
            if (userId.length > 0) ssv.userIdentifier = userId;
            if (customData.length > 0) ssv.customRewardString = customData;
            ad.serverSideVerificationOptions = ssv;
        }

        [self pauseUnityForFullScreenAd];
        __weak typeof(self) weakSelf = self;
        [ad presentFromRootViewController:vc userDidEarnRewardHandler:^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                [strongSelf markFullScreenContentVerified];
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
        UIViewController *vc = EssTopViewController() ?: EssRootUnityViewController();
        if (!vc) {
            [self sendUnityMethod:@"OnNativePrivacyOptionsClosed" message:@"1"];
            return;
        }
        __weak typeof(self) weakSelf = self;
        [UMPConsentForm presentPrivacyOptionsFormFromViewController:vc completionHandler:^(NSError * _Nullable formError) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                [strongSelf syncUnityAdsPrivacy];
                [strongSelf sendUnityMethod:@"OnNativePrivacyOptionsClosed" message:@"1"];
            }
        }];
    });
#else
    [self sendUnityMethod:@"OnNativePrivacyOptionsClosed" message:@"1"];
#endif
}

#pragma mark - GADBannerViewDelegate

- (void)bannerViewDidReceiveAd:(GADBannerView *)bannerView {
    self.bannerLoading = NO;
    self.bannerLoaded = YES;
    self.bannerFailed = NO;
    self.bannerRetryAttempt = 0;
#if ESS_HAS_UNITY_ADS_SDK
    if (self.unityBannerAd != nil) {
        [self.unityBannerAd.view removeFromSuperview];
        self.unityBannerAd = nil;
    }
#endif
    [self updateBannerVisibility];
}

- (void)bannerViewDidRecordImpression:(GADBannerView *)bannerView {
    [self sendUnityMethod:@"OnNativeAdImpression" message:@"banner"];
}

- (void)bannerView:(GADBannerView *)bannerView didFailToReceiveAdWithError:(NSError *)error {
    self.bannerLoading = NO;
    self.bannerLoaded = NO;
    self.bannerFailed = YES;
    [self emitDiagnostic:[NSString stringWithFormat:@"gma_banner_load_fail:%ld:%@", (long)error.code, error.localizedDescription ?: @""]];
    [self updateBannerVisibility];
    [self loadUnityBannerFallbackIfEligible];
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

- (void)adWillPresentFullScreenContent:(id<GADFullScreenPresentingAd>)ad {
    [self pauseUnityForFullScreenAd];
}

- (void)adDidRecordImpression:(id<GADFullScreenPresentingAd>)ad {
    [self markFullScreenContentVerified];
    NSString *fmt;
    if ([ad isKindOfClass:[GADRewardedAd class]]) {
        fmt = @"rewarded";
    } else if ([ad isKindOfClass:[GADAppOpenAd class]]) {
        fmt = @"app_open";
    } else {
        fmt = self.activeFullScreenFormat.length > 0 ? self.activeFullScreenFormat : @"interstitial";
    }
    [self sendUnityMethod:@"OnNativeAdImpression" message:fmt];
}

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad {
    BOOL isRewarded = [ad isKindOfClass:[GADRewardedAd class]];
    BOOL isAppOpen = [ad isKindOfClass:[GADAppOpenAd class]];
    [self clearFullScreenShowTracking];
    [self resumeUnityAfterFullScreenAd];
    if (isRewarded) {
        self.showingRewarded = NO;
        BOOL earned = self.rewardedEarnedInCurrentShow;
        self.rewardedEarnedInCurrentShow = NO;
        [self emitRewardedResultOnce:earned];
        [self loadRewarded];
    } else if (isAppOpen) {
        self.appOpenRetryAttempt = 0;
        if (!self.appOpenAd) [self loadAppOpen];
    } else {
        self.interstitialRetryAttempt = 0;
        [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"1"];
        if (!self.interstitialAd) [self loadInterstitial];
    }
}

- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError *)error {
    BOOL isRewarded = [ad isKindOfClass:[GADRewardedAd class]];
    BOOL isAppOpen = [ad isKindOfClass:[GADAppOpenAd class]];
    [self clearFullScreenShowTracking];
    [self resumeUnityAfterFullScreenAd];
    [self emitDiagnostic:[NSString stringWithFormat:@"gma_present_fail:%ld:%@", (long)error.code, error.localizedDescription ?: @""]];
    UIViewController *vc = EssTopViewController();
    if (isRewarded) {
        self.showingRewarded = NO;
        self.rewardedEarnedInCurrentShow = NO;
        NSString *uid = self.pendingRewardedUserId;
        NSString *cdata = self.pendingRewardedCustomData;
        [self loadRewarded];
        if (!vc || ![self tryShowUnityRewardedFallbackFromViewController:vc userId:uid customData:cdata]) {
            [self emitRewardedResultOnce:NO];
        }
    } else if (isAppOpen) {
        [self loadAppOpen];
    } else {
        [self loadInterstitial];
        BOOL fbShown = (self.interstitialAllowUnityFallback && vc) ? [self tryShowUnityInterstitialFallbackFromViewController:vc] : NO;
        if (!fbShown) {
            [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
        }
    }
}

#pragma mark - Unity Ads Direct SDK Fallback Waterfall

- (void)syncUnityMediationTestMode {
#if ESS_HAS_UNITY_MEDIATION_ADAPTER
    GADMediationAdapterUnity.testMode = self.unityTestMode;
#else
    Class adapterCls = NSClassFromString(@"GADMediationAdapterUnity");
    SEL setSel = NSSelectorFromString(@"setTestMode:");
    if (adapterCls && [adapterCls respondsToSelector:setSel]) {
        ((void (*)(Class, SEL, BOOL))objc_msgSend)(adapterCls, setSel, self.unityTestMode);
    }
#endif
}

- (void)syncUnityAdsPrivacy {
    [self syncUnityMediationTestMode];
#if ESS_HAS_UNITY_ADS_SDK
    NSUserDefaults *defaults = [NSUserDefaults standardUserDefaults];
    NSInteger gdprApplies = [defaults integerForKey:@"IABTCF_gdprApplies"];
    NSString *purposes = [defaults stringForKey:@"IABTCF_PurposeConsents"] ?: @"";
    BOOL tcfConsent = (gdprApplies != 1) || (purposes.length > 0 && [purposes characterAtIndex:0] == '1');
    BOOL attGranted = YES;
    if (@available(iOS 14.5, *)) {
        attGranted = (ATTrackingManager.trackingAuthorizationStatus == ATTrackingManagerAuthorizationStatusAuthorized);
    }
    [UnityAds setUserConsent:tcfConsent];
    [UnityAds setNonBehavioral:(!tcfConsent || !attGranted)];
#endif
}

- (void)maybeRetryUnityAdsInit {
#if ESS_HAS_UNITY_ADS_SDK
    if (self.unityInitialized || self.unityInitStarted || self.unityGameId.length == 0) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if ((now - self.lastUnityInitAttemptAt) >= 15.0) {
        [self startUnityAdsIfConfigured];
    }
#endif
}

- (void)startUnityAdsIfConfigured {
#if ESS_HAS_UNITY_ADS_SDK
    if (self.unityGameId.length == 0) return;
    [self syncUnityAdsPrivacy];

    if ([UnityAds isInitialized]) {
        self.unityInitialized = YES;
        [self loadUnityInterstitial];
        [self loadUnityRewarded];
        if (!self.bannerLoaded && (self.bannerUnitId.length == 0 || self.bannerFailed)) {
            [self loadUnityBannerFallbackIfEligible];
        }
        return;
    }
    if (self.unityInitStarted) return;
    self.unityInitStarted = YES;
    self.lastUnityInitAttemptAt = [[NSDate date] timeIntervalSince1970];

    UADSInitializationConfigurationBuilder *builder = [[UADSInitializationConfigurationBuilder alloc] initWithGameId:self.unityGameId];
    builder = [builder withTestMode:self.unityTestMode];
    UADSInitializationConfiguration *config = [builder build];

    __weak typeof(self) weakSelf = self;
    [UnityAds initialize:config completion:^(id<UnityAdsError> _Nullable error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            if (error) {
                strongSelf.unityInitStarted = NO;
                [strongSelf emitDiagnostic:[NSString stringWithFormat:@"unity_init_fail:%ld:%@", (long)error.code, error.message ?: @""]];
                return;
            }
            strongSelf.unityInitialized = YES;
            [strongSelf loadUnityInterstitial];
            [strongSelf loadUnityRewarded];
            if (!strongSelf.bannerLoaded && (strongSelf.bannerUnitId.length == 0 || strongSelf.bannerFailed)) {
                [strongSelf loadUnityBannerFallbackIfEligible];
            }
        });
    }];
#endif
}

- (void)loadUnityInterstitial {
#if ESS_HAS_UNITY_ADS_SDK
    if (!self.unityInitialized || self.unityInterstitialPlacement.length == 0) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.unityInterstitialLoading && (now - self.lastUnityInterstitialLoadAt) >= 20.0) {
        self.unityInterstitialLoading = NO;
    }
    if (self.unityInterstitialAd != nil || self.unityInterstitialLoading) return;
    self.unityInterstitialLoading = YES;
    self.lastUnityInterstitialLoadAt = now;
    UADSLoadConfiguration *loadCfg = [[[UADSLoadConfigurationBuilder alloc] initWithPlacementId:self.unityInterstitialPlacement] build];
    __weak typeof(self) weakSelf = self;
    [UADSInterstitialAd load:loadCfg completion:^(UADSInterstitialAd * _Nullable ad, id<UnityAdsError> _Nullable error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            strongSelf.unityInterstitialLoading = NO;
            if (error || !ad) {
                [strongSelf emitDiagnostic:[NSString stringWithFormat:@"unity_interstitial_load_fail:%ld:%@", (long)(error ? error.code : -1), error ? (error.message ?: @"") : @"nil_ad"]];
                if (strongSelf.unityInterstitialRetryAttempt < 2) {
                    NSTimeInterval delay = [strongSelf retryDelayForAttempt:strongSelf.unityInterstitialRetryAttempt++];
                    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                        __strong typeof(weakSelf) retrySelf = weakSelf;
                        if (retrySelf && retrySelf.unityInterstitialAd == nil) [retrySelf loadUnityInterstitial];
                    });
                }
                return;
            }
            strongSelf.unityInterstitialRetryAttempt = 0;
            __weak typeof(self) expireWeakSelf = strongSelf;
            ad.onAdExpired = ^(UnityAd * _Nonnull expiredAd) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    __strong typeof(weakSelf) expSelf = expireWeakSelf;
                    if (expSelf && expSelf.unityInterstitialAd == expiredAd) {
                        expSelf.unityInterstitialAd = nil;
                        [expSelf loadUnityInterstitial];
                    }
                });
            };
            strongSelf.unityInterstitialAd = ad;
        });
    }];
#endif
}

- (void)loadUnityRewarded {
#if ESS_HAS_UNITY_ADS_SDK
    if (!self.unityInitialized || self.unityRewardedPlacement.length == 0) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.unityRewardedLoading && (now - self.lastUnityRewardedLoadAt) >= 20.0) {
        self.unityRewardedLoading = NO;
    }
    if (self.unityRewardedAd != nil || self.unityRewardedLoading) return;
    self.unityRewardedLoading = YES;
    self.lastUnityRewardedLoadAt = now;
    UADSLoadConfiguration *loadCfg = [[[UADSLoadConfigurationBuilder alloc] initWithPlacementId:self.unityRewardedPlacement] build];
    __weak typeof(self) weakSelf = self;
    [UADSRewardedAd load:loadCfg completion:^(UADSRewardedAd * _Nullable ad, id<UnityAdsError> _Nullable error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            strongSelf.unityRewardedLoading = NO;
            if (error || !ad) {
                [strongSelf emitDiagnostic:[NSString stringWithFormat:@"unity_rewarded_load_fail:%ld:%@", (long)(error ? error.code : -1), error ? (error.message ?: @"") : @"nil_ad"]];
                if (strongSelf.unityRewardedRetryAttempt < 2) {
                    NSTimeInterval delay = [strongSelf retryDelayForAttempt:strongSelf.unityRewardedRetryAttempt++];
                    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                        __strong typeof(weakSelf) retrySelf = weakSelf;
                        if (retrySelf && retrySelf.unityRewardedAd == nil) [retrySelf loadUnityRewarded];
                    });
                }
                return;
            }
            strongSelf.unityRewardedRetryAttempt = 0;
            __weak typeof(self) expireWeakSelf = strongSelf;
            ad.onAdExpired = ^(UnityAd * _Nonnull expiredAd) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    __strong typeof(weakSelf) expSelf = expireWeakSelf;
                    if (expSelf && expSelf.unityRewardedAd == expiredAd) {
                        expSelf.unityRewardedAd = nil;
                        [expSelf loadUnityRewarded];
                    }
                });
            };
            strongSelf.unityRewardedAd = ad;
        });
    }];
#endif
}

- (BOOL)tryShowUnityInterstitialFallbackFromViewController:(UIViewController *)vc {
#if ESS_HAS_UNITY_ADS_SDK
    if (!self.unityInitialized || self.unityInterstitialAd == nil || !vc ||
        UIApplication.sharedApplication.applicationState != UIApplicationStateActive) {
        [self loadUnityInterstitial];
        return NO;
    }
    UADSInterstitialAd *ad = self.unityInterstitialAd;
    self.unityInterstitialAd = nil;
    self.presentingUnityInterstitialAd = ad;
    self.presentingViewControllerRef = vc;
    NSInteger seq = [self beginFullScreenShowForFormat:@"unity_interstitial"];
    [self scheduleBlankModalWatchdogForFormat:@"unity_interstitial" seq:seq];

    EssUnityInterstitialDelegate *del = [[EssUnityInterstitialDelegate alloc] init];
    __weak typeof(self) weakSelf = self;
    del.onShowStart = ^{
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            [strongSelf markFullScreenContentVerified];
            [strongSelf pauseUnityForFullScreenAd];
            [strongSelf sendUnityMethod:@"OnNativeAdImpression" message:@"unity_ads:interstitial"];
        });
    };
    del.onShowFinished = ^{
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            BOOL verified = strongSelf.fullScreenContentVerified;
            [strongSelf clearFullScreenShowTracking];
            [strongSelf resumeUnityAfterFullScreenAd];
            strongSelf.unityInterstitialRetryAttempt = 0;
            [strongSelf sendUnityMethod:@"OnNativeInterstitialClosed" message:(verified ? @"1" : @"0")];
            [strongSelf loadUnityInterstitial];
        });
    };
    del.onShowFailed = ^(NSInteger code, NSString *message) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            [strongSelf clearFullScreenShowTracking];
            [strongSelf resumeUnityAfterFullScreenAd];
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"unity_interstitial_show_fail:%ld:%@", (long)code, message ?: @""]];
            [strongSelf sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
            [strongSelf loadUnityInterstitial];
        });
    };
    self.unityInterstitialDelegate = del;

    [self pauseUnityForFullScreenAd];
    @try {
        UADSShowConfigurationBuilder *sb = [[UADSShowConfigurationBuilder alloc] init];
        sb = [sb withViewController:vc];
        [ad show:[sb build] delegate:del];
        return YES;
    } @catch (NSException *ex) {
        [self clearFullScreenShowTracking];
        [self resumeUnityAfterFullScreenAd];
        [self emitDiagnostic:[NSString stringWithFormat:@"unity_interstitial_exc:%@", ex.reason ?: @""]];
        [self loadUnityInterstitial];
        return NO;
    }
#else
    return NO;
#endif
}

- (BOOL)tryShowUnityRewardedFallbackFromViewController:(UIViewController *)vc userId:(NSString *)userId customData:(NSString *)customData {
#if ESS_HAS_UNITY_ADS_SDK
    if (!self.unityInitialized || self.unityRewardedAd == nil || !vc ||
        UIApplication.sharedApplication.applicationState != UIApplicationStateActive) {
        [self loadUnityRewarded];
        return NO;
    }
    UADSRewardedAd *ad = self.unityRewardedAd;
    self.unityRewardedAd = nil;
    self.presentingUnityRewardedAd = ad;
    self.presentingViewControllerRef = vc;
    self.unityRewardedEarned = NO;
    self.showingRewarded = YES;
    NSInteger seq = [self beginFullScreenShowForFormat:@"unity_rewarded"];
    [self scheduleBlankModalWatchdogForFormat:@"unity_rewarded" seq:seq];

    if (userId.length > 0) {
        [UnityAds setUserIdentifier:userId];
    }

    EssUnityRewardedDelegate *del = [[EssUnityRewardedDelegate alloc] init];
    __weak typeof(self) weakSelf = self;
    del.onShowStart = ^{
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            [strongSelf markFullScreenContentVerified];
            [strongSelf pauseUnityForFullScreenAd];
            [strongSelf sendUnityMethod:@"OnNativeAdImpression" message:@"unity_ads:rewarded"];
        });
    };
    del.onReward = ^{
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (strongSelf) {
            [strongSelf markFullScreenContentVerified];
            strongSelf.unityRewardedEarned = YES;
        }
    };
    del.onComplete = ^(BOOL completed) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            [strongSelf clearFullScreenShowTracking];
            [strongSelf resumeUnityAfterFullScreenAd];
            BOOL earned = strongSelf.unityRewardedEarned || completed;
            strongSelf.unityRewardedEarned = NO;
            [strongSelf emitRewardedResultOnce:earned];
            strongSelf.unityRewardedRetryAttempt = 0;
            [strongSelf loadUnityRewarded];
        });
    };
    del.onFail = ^(NSInteger code, NSString *message) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            [strongSelf clearFullScreenShowTracking];
            [strongSelf resumeUnityAfterFullScreenAd];
            [strongSelf emitDiagnostic:[NSString stringWithFormat:@"unity_rewarded_show_fail:%ld:%@", (long)code, message ?: @""]];
            strongSelf.unityRewardedEarned = NO;
            [strongSelf emitRewardedResultOnce:NO];
            [strongSelf loadUnityRewarded];
        });
    };
    self.unityRewardedDelegate = del;

    [self pauseUnityForFullScreenAd];
    @try {
        UADSShowConfigurationBuilder *sb = [[UADSShowConfigurationBuilder alloc] init];
        sb = [sb withViewController:vc];
        if (customData.length > 0) {
            sb = [sb withCustomRewardString:customData];
        }
        [ad show:[sb build] delegate:del];
        return YES;
    } @catch (NSException *ex) {
        [self clearFullScreenShowTracking];
        [self resumeUnityAfterFullScreenAd];
        self.showingRewarded = NO;
        [self emitDiagnostic:[NSString stringWithFormat:@"unity_rewarded_exc:%@", ex.reason ?: @""]];
        [self loadUnityRewarded];
        return NO;
    }
#else
    return NO;
#endif
}

- (void)loadUnityBannerFallbackIfEligible {
#if ESS_HAS_UNITY_ADS_SDK
    if (!self.unityInitialized || self.unityBannerPlacement.length == 0) return;
    if (self.bannerLoaded || self.unityBannerAd != nil) return;
    NSTimeInterval nowBanner = [[NSDate date] timeIntervalSince1970];
    if (self.unityBannerLoading && (nowBanner - self.lastUnityBannerLoadAt) < 15.0) return;
    UIViewController *rootVc = EssRootUnityViewController();
    if (!rootVc || !rootVc.view) return;

    self.unityBannerLoading = YES;
    self.lastUnityBannerLoadAt = [[NSDate date] timeIntervalSince1970];
    EssUnityBannerDelegate *del = [[EssUnityBannerDelegate alloc] init];
    __weak typeof(self) weakSelf = self;
    del.onImpression = ^{
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (strongSelf) [strongSelf sendUnityMethod:@"OnNativeAdImpression" message:@"unity_ads:banner"];
    };
    del.onFailShow = ^{
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                [strongSelf emitDiagnostic:@"unity_banner_show_fail"];
                if (strongSelf.unityBannerAd) {
                    [strongSelf.unityBannerAd.view removeFromSuperview];
                    strongSelf.unityBannerAd = nil;
                }
                [strongSelf updateBannerVisibility];
            }
        });
    };
    self.unityBannerDelegate = del;

    UADSBannerLoadConfigurationBuilder *bb = [[UADSBannerLoadConfigurationBuilder alloc]
        initWithPlacementId:self.unityBannerPlacement
                 bannerSize:CGSizeMake(320.0, 50.0)
                   delegate:del];
    [UADSBannerAd load:[bb build] completion:^(UADSBannerAd * _Nullable banner, id<UnityAdsError> _Nullable error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            strongSelf.unityBannerLoading = NO;
            if (error || !banner || strongSelf.bannerLoaded) {
                if (!strongSelf.bannerLoaded && (error || !banner)) {
                    [strongSelf emitDiagnostic:[NSString stringWithFormat:@"unity_banner_load_fail:%ld:%@", (long)(error ? error.code : -1), error ? (error.message ?: @"") : @"nil_banner"]];
                }
                if (!strongSelf.bannerLoaded && strongSelf.bannerShouldShow && strongSelf.unityBannerRetryAttempt < 2) {
                    NSTimeInterval delay = [strongSelf retryDelayForAttempt:strongSelf.unityBannerRetryAttempt++];
                    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                        __strong typeof(weakSelf) retrySelf = weakSelf;
                        if (retrySelf && !retrySelf.bannerLoaded && retrySelf.bannerShouldShow && retrySelf.unityBannerAd == nil) {
                            [retrySelf loadUnityBannerFallbackIfEligible];
                        }
                    });
                }
                return;
            }
            UIViewController *vcNow = EssRootUnityViewController();
            if (!vcNow || !vcNow.view) return;
            strongSelf.unityBannerRetryAttempt = 0;
            strongSelf.unityBannerAd = banner;
            banner.view.translatesAutoresizingMaskIntoConstraints = NO;
            banner.view.hidden = !strongSelf.bannerShouldShow;
            [strongSelf attachUnityBannerConstraints:banner.view inViewController:vcNow];
            [strongSelf updateBannerVisibility];
        });
    }];
#endif
}

// ==================== GOOGLE ADMOB NATIVE ADVANCED FULL-SCREEN OVERLAY ====================

- (void)configureNativeAdUnitId:(NSString *)unitId {
    dispatch_async(dispatch_get_main_queue(), ^{
        NSString *nextUnit = [unitId stringByTrimmingCharactersInSet:[NSCharacterSet whitespaceAndNewlineCharacterSet]] ?: @"";
        BOOL changed = ![nextUnit isEqualToString:(self.nativeUnitId ?: @"")];
        self.nativeUnitId = nextUnit;
        if (!self.adsStarted) return;
        if (changed) {
            self.preloadedNativeAd = nil;
            self.nativeAdLoader = nil;
            self.nativeAdLoading = NO;
            self.nativeAdRetryAttempt = 0;
            self.lastNativeAdLoadAt = 0;
        }
        if (self.nativeUnitId.length > 0 && self.preloadedNativeAd == nil) {
            [self loadNativeAd];
        }
    });
}

- (BOOL)isNativeAdReady {
    if (self.preloadedNativeAd == nil) return NO;
    if (self.nativeAdLoadedAt > 0 && ([[NSDate date] timeIntervalSince1970] - self.nativeAdLoadedAt) >= (55.0 * 60.0)) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (self.preloadedNativeAd != nil && self.nativeAdLoadedAt > 0 &&
                ([[NSDate date] timeIntervalSince1970] - self.nativeAdLoadedAt) >= (55.0 * 60.0)) {
                self.preloadedNativeAd = nil;
                self.nativeAdLoadedAt = 0;
                [self loadNativeAd];
            }
        });
        return NO;
    }
    return YES;
}

- (BOOL)isNativeAdOverlayVisible {
    return self.nativeOverlayVisible;
}

- (void)warmUpNativeAd {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (!self.adsStarted || self.nativeUnitId.length == 0) return;
        if (self.preloadedNativeAd != nil) {
            if (self.nativeAdLoadedAt > 0 && ([[NSDate date] timeIntervalSince1970] - self.nativeAdLoadedAt) >= (55.0 * 60.0)) {
                self.preloadedNativeAd = nil;
                self.nativeAdLoadedAt = 0;
            } else {
                return;
            }
        }
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if ((now - self.lastNativeAdLoadAt) >= 15.0) {
            self.nativeAdRetryAttempt = 0;
        }
        [self loadNativeAd];
    });
}

- (void)loadNativeAd {
    if (!self.adsStarted || self.nativeUnitId.length == 0 || self.preloadedNativeAd != nil) return;
    NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
    if (self.nativeAdLoading && (now - self.lastNativeAdLoadAt) >= 20.0) {
        self.nativeAdLoading = NO;
    }
    if (self.nativeAdLoading) return;
    UIViewController *vc = EssRootUnityViewController();
    if (!vc) return;

    self.nativeAdLoading = YES;
    self.lastNativeAdLoadAt = now;

    GADNativeAdViewAdOptions *viewOpts = [[GADNativeAdViewAdOptions alloc] init];
    viewOpts.preferredAdChoicesPosition = GADAdChoicesPositionTopLeftCorner;
    GADNativeAdMediaAdLoaderOptions *mediaOpts = [[GADNativeAdMediaAdLoaderOptions alloc] init];
    mediaOpts.mediaAspectRatio = GADMediaAspectRatioAny;
    GADVideoOptions *videoOpts = [[GADVideoOptions alloc] init];
    videoOpts.startMuted = YES;

    self.nativeAdLoader = [[GADAdLoader alloc] initWithAdUnitID:self.nativeUnitId
                                             rootViewController:vc
                                                        adTypes:@[GADAdLoaderAdTypeNative]
                                                        options:@[viewOpts, mediaOpts, videoOpts]];
    self.nativeAdLoader.delegate = self;
    [self.nativeAdLoader loadRequest:[GADRequest request]];
}

- (void)adLoader:(GADAdLoader *)adLoader didReceiveNativeAd:(GADNativeAd *)nativeAd {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (adLoader != self.nativeAdLoader) return;
        self.nativeAdLoading = NO;
        self.nativeAdRetryAttempt = 0;
        nativeAd.delegate = self;
        self.preloadedNativeAd = nativeAd;
        self.nativeAdLoadedAt = [[NSDate date] timeIntervalSince1970];
    });
}

- (void)adLoader:(GADAdLoader *)adLoader didFailToReceiveAdWithError:(NSError *)error {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (adLoader != self.nativeAdLoader) return;
        self.nativeAdLoading = NO;
        [self emitDiagnostic:[NSString stringWithFormat:@"gma_native_load_fail:%ld:%@", (long)error.code, error.localizedDescription ?: @""]];
        if (self.nativeAdRetryAttempt < 2) {
            NSTimeInterval delay = [self retryDelayForAttempt:self.nativeAdRetryAttempt++];
            __weak typeof(self) weakSelf = self;
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) retrySelf = weakSelf;
                if (retrySelf && retrySelf.preloadedNativeAd == nil) {
                    [retrySelf loadNativeAd];
                }
            });
        }
    });
}

- (void)nativeAdDidRecordImpression:(GADNativeAd *)nativeAd {
    [self sendUnityMethod:@"OnNativeAdImpression" message:@"native_advanced"];
}

- (BOOL)showNativeAdOverlayWithCountdownSec:(NSInteger)countdownSec {
    if (!self.adsStarted || self.nativeUnitId.length == 0) {
        return NO;
    }
    if (self.rewardedInFlight || self.activeFullScreenFormat.length > 0) {
        return NO;
    }
    if (self.nativeOverlayVisible) {
        return YES;
    }
    // Only open the full-screen Native Ad overlay when a fresh, non-expired GADNativeAd is ready (never show an empty or expired ad screen).
    if (![self isNativeAdReady]) {
        [self warmUpNativeAd];
        return NO;
    }
    NSInteger safeCountdown = MAX(1, MIN(5, countdownSec));
    self.nativeOverlayVisible = YES;
    self.nativeCloseUnlocked = NO;
    dispatch_async(dispatch_get_main_queue(), ^{
        [self presentNativeOverlayOnMainThread:safeCountdown];
    });
    return YES;
}

- (void)presentNativeOverlayOnMainThread:(NSInteger)countdownSec {
    UIViewController *vc = EssRootUnityViewController();
    GADNativeAd *ad = self.preloadedNativeAd;
    if (!vc || !vc.view || !ad) {
        self.nativeOverlayVisible = NO;
        self.nativeCloseUnlocked = NO;
        [self updateBannerVisibility];
        [self sendUnityMethod:@"OnNativeAdOverlayClosed" message:@"no_fill"];
        return;
    }

    [self cleanupNativeOverlayViewsOnly];
    self.preloadedNativeAd = nil;
    self.nativeAdLoadedAt = 0;
    self.displayedNativeAd = ad;
    self.nativeCloseUnlocked = NO;
    ad.rootViewController = vc;
    ad.delegate = self;

    NSInteger seq = ++self.nativeOverlaySeq;
    [self updateBannerVisibility];

    UIView *overlay = [[UIView alloc] initWithFrame:vc.view.bounds];
    overlay.translatesAutoresizingMaskIntoConstraints = NO;
    overlay.backgroundColor = [UIColor colorWithRed:0.027 green:0.071 blue:0.169 alpha:0.96];
    overlay.userInteractionEnabled = YES;
    [vc.view addSubview:overlay];
    [NSLayoutConstraint activateConstraints:@[
        [overlay.topAnchor constraintEqualToAnchor:vc.view.topAnchor],
        [overlay.bottomAnchor constraintEqualToAnchor:vc.view.bottomAnchor],
        [overlay.leadingAnchor constraintEqualToAnchor:vc.view.leadingAnchor],
        [overlay.trailingAnchor constraintEqualToAnchor:vc.view.trailingAnchor]
    ]];

    UILayoutGuide *safe = overlay.safeAreaLayoutGuide;

    // 1. TOP HEADER BAR — STRICTLY OUTSIDE GADNativeAdView's clickable hierarchy!
    // Counts 3 -> 2 -> 1 (disabled) then unlocks into clickable Close (X) button.
    UIView *headerBar = [[UIView alloc] init];
    headerBar.translatesAutoresizingMaskIntoConstraints = NO;
    [overlay addSubview:headerBar];

    UILabel *statusLbl = [[UILabel alloc] init];
    statusLbl.translatesAutoresizingMaskIntoConstraints = NO;
    statusLbl.text = @"SPONSORED";
    statusLbl.textColor = [UIColor colorWithRed:0.72 green:0.79 blue:0.93 alpha:1.0];
    statusLbl.font = [UIFont boldSystemFontOfSize:13.0];
    [headerBar addSubview:statusLbl];

    UIButton *closeBtn = [UIButton buttonWithType:UIButtonTypeCustom];
    closeBtn.translatesAutoresizingMaskIntoConstraints = NO;
    [closeBtn setTitle:[NSString stringWithFormat:@"%ld", (long)countdownSec] forState:UIControlStateNormal];
    [closeBtn setTitleColor:[UIColor colorWithRed:0.961 green:0.773 blue:0.259 alpha:1.0] forState:UIControlStateNormal];
    closeBtn.titleLabel.font = [UIFont boldSystemFontOfSize:18.0];
    closeBtn.accessibilityLabel = @"Close ad";
    closeBtn.backgroundColor = [UIColor colorWithRed:0.063 green:0.125 blue:0.290 alpha:1.0];
    closeBtn.layer.cornerRadius = 22.0;
    closeBtn.layer.borderWidth = 2.0;
    closeBtn.layer.borderColor = [UIColor colorWithRed:0.431 green:0.510 blue:0.690 alpha:1.0].CGColor;
    closeBtn.enabled = NO;
    [closeBtn addTarget:self action:@selector(handleNativeOverlayCloseTap) forControlEvents:UIControlEventTouchUpInside];
    [headerBar addSubview:closeBtn];

    [NSLayoutConstraint activateConstraints:@[
        [headerBar.topAnchor constraintEqualToAnchor:safe.topAnchor constant:12.0],
        [headerBar.leadingAnchor constraintEqualToAnchor:safe.leadingAnchor constant:18.0],
        [headerBar.trailingAnchor constraintEqualToAnchor:safe.trailingAnchor constant:-18.0],
        [headerBar.heightAnchor constraintEqualToConstant:44.0],
        [statusLbl.leadingAnchor constraintEqualToAnchor:headerBar.leadingAnchor],
        [statusLbl.centerYAnchor constraintEqualToAnchor:headerBar.centerYAnchor],
        [statusLbl.trailingAnchor constraintLessThanOrEqualToAnchor:closeBtn.leadingAnchor constant:-12.0],
        [closeBtn.trailingAnchor constraintEqualToAnchor:headerBar.trailingAnchor],
        [closeBtn.centerYAnchor constraintEqualToAnchor:headerBar.centerYAnchor],
        [closeBtn.widthAnchor constraintEqualToConstant:44.0],
        [closeBtn.heightAnchor constraintEqualToConstant:44.0]
    ]];

    // 2. CENTER STAGE — displays the real GADNativeAdView IMMEDIATELY below the separate header bar!
    UIView *centerStage = [[UIView alloc] init];
    centerStage.translatesAutoresizingMaskIntoConstraints = NO;
    [overlay addSubview:centerStage];
    [NSLayoutConstraint activateConstraints:@[
        [centerStage.topAnchor constraintEqualToAnchor:headerBar.bottomAnchor constant:18.0],
        [centerStage.bottomAnchor constraintEqualToAnchor:safe.bottomAnchor constant:-16.0],
        [centerStage.leadingAnchor constraintEqualToAnchor:safe.leadingAnchor constant:18.0],
        [centerStage.trailingAnchor constraintEqualToAnchor:safe.trailingAnchor constant:-18.0]
    ]];

    UIScrollView *scroll = [[UIScrollView alloc] init];
    scroll.translatesAutoresizingMaskIntoConstraints = NO;
    [centerStage addSubview:scroll];
    [NSLayoutConstraint activateConstraints:@[
        [scroll.topAnchor constraintEqualToAnchor:centerStage.topAnchor],
        [scroll.bottomAnchor constraintEqualToAnchor:centerStage.bottomAnchor],
        [scroll.leadingAnchor constraintEqualToAnchor:centerStage.leadingAnchor],
        [scroll.trailingAnchor constraintEqualToAnchor:centerStage.trailingAnchor]
    ]];

    GADNativeAdView *adView = [self buildAndBindNativeAdView:ad];
    self.nativeAdView = adView;
    [scroll addSubview:adView];
    [NSLayoutConstraint activateConstraints:@[
        [adView.topAnchor constraintEqualToAnchor:scroll.contentLayoutGuide.topAnchor],
        [adView.bottomAnchor constraintEqualToAnchor:scroll.contentLayoutGuide.bottomAnchor],
        [adView.leadingAnchor constraintEqualToAnchor:scroll.contentLayoutGuide.leadingAnchor],
        [adView.trailingAnchor constraintEqualToAnchor:scroll.contentLayoutGuide.trailingAnchor],
        [adView.widthAnchor constraintEqualToAnchor:scroll.frameLayoutGuide.widthAnchor]
    ]];

    self.nativeOverlayView = overlay;
    self.nativeCloseButton = closeBtn;
    self.nativeAdScrollContainer = scroll;
    self.nativeCountdownRemaining = countdownSec;

    [vc.view bringSubviewToFront:overlay];

    __weak typeof(self) weakSelf = self;
    NSTimer *countdownTimer = [NSTimer timerWithTimeInterval:1.0 repeats:YES block:^(NSTimer * _Nonnull timer) {
        __strong typeof(weakSelf) strongSelf = weakSelf;
        if (!strongSelf || seq != strongSelf.nativeOverlaySeq || !strongSelf.nativeOverlayVisible) {
            [timer invalidate];
            return;
        }
        strongSelf.nativeCountdownRemaining -= 1;
        if (strongSelf.nativeCountdownRemaining > 0) {
            [strongSelf.nativeCloseButton setTitle:[NSString stringWithFormat:@"%ld", (long)strongSelf.nativeCountdownRemaining]
                                          forState:UIControlStateNormal];
        } else {
            [timer invalidate];
            strongSelf.nativeCountdownTimer = nil;
            strongSelf.nativeCloseUnlocked = YES;
            [strongSelf.nativeCloseButton setTitle:@"X" forState:UIControlStateNormal];
            [strongSelf.nativeCloseButton setTitleColor:[UIColor whiteColor] forState:UIControlStateNormal];
            strongSelf.nativeCloseButton.backgroundColor = [UIColor colorWithRed:0.114 green:0.196 blue:0.388 alpha:1.0];
            strongSelf.nativeCloseButton.layer.borderColor = [UIColor colorWithRed:0.910 green:0.757 blue:0.353 alpha:1.0].CGColor;
            strongSelf.nativeCloseButton.enabled = YES;
        }
    }];
    [[NSRunLoop mainRunLoop] addTimer:countdownTimer forMode:NSRunLoopCommonModes];
    self.nativeCountdownTimer = countdownTimer;
}

- (void)handleNativeOverlayCloseTap {
    if (!self.nativeCloseUnlocked) return;
    [self dismissNativeAdOverlayWithReason:@"user_closed" notifyUnity:YES];
}

- (GADNativeAdView *)buildAndBindNativeAdView:(GADNativeAd *)nativeAd {
    GADNativeAdView *adView = [[GADNativeAdView alloc] init];
    adView.translatesAutoresizingMaskIntoConstraints = NO;
    adView.backgroundColor = [UIColor colorWithRed:0.063 green:0.125 blue:0.290 alpha:1.0];
    adView.layer.cornerRadius = 18.0;
    adView.layer.borderWidth = 2.0;
    adView.layer.borderColor = [UIColor colorWithRed:0.788 green:0.643 blue:0.298 alpha:1.0].CGColor;
    adView.clipsToBounds = YES;

    UIStackView *stack = [[UIStackView alloc] init];
    stack.translatesAutoresizingMaskIntoConstraints = NO;
    stack.axis = UILayoutConstraintAxisVertical;
    stack.spacing = 12.0;
    [adView addSubview:stack];
    [NSLayoutConstraint activateConstraints:@[
        [stack.topAnchor constraintEqualToAnchor:adView.topAnchor constant:16.0],
        [stack.bottomAnchor constraintEqualToAnchor:adView.bottomAnchor constant:-16.0],
        [stack.leadingAnchor constraintEqualToAnchor:adView.leadingAnchor constant:16.0],
        [stack.trailingAnchor constraintEqualToAnchor:adView.trailingAnchor constant:-16.0]
    ]];

    // Attribution row: keep left space clear for SDK GADAdChoicesPositionTopLeftCorner + visible "Ad" pill badge
    UIView *attrRow = [[UIView alloc] init];
    attrRow.translatesAutoresizingMaskIntoConstraints = NO;
    UILabel *adBadge = [[UILabel alloc] init];
    adBadge.translatesAutoresizingMaskIntoConstraints = NO;
    adBadge.text = @"  Ad  ";
    adBadge.textColor = [UIColor colorWithRed:0.035 green:0.075 blue:0.169 alpha:1.0];
    adBadge.font = [UIFont boldSystemFontOfSize:11.0];
    adBadge.backgroundColor = [UIColor colorWithRed:0.961 green:0.773 blue:0.259 alpha:1.0];
    adBadge.layer.cornerRadius = 6.0;
    adBadge.clipsToBounds = YES;
    [attrRow addSubview:adBadge];
    [NSLayoutConstraint activateConstraints:@[
        [adBadge.topAnchor constraintEqualToAnchor:attrRow.topAnchor],
        [adBadge.bottomAnchor constraintEqualToAnchor:attrRow.bottomAnchor],
        [adBadge.leadingAnchor constraintEqualToAnchor:attrRow.leadingAnchor constant:26.0],
        [adBadge.heightAnchor constraintEqualToConstant:20.0]
    ]];
    [stack addArrangedSubview:attrRow];

    // Icon + Headline + Advertiser row
    UIStackView *topRow = [[UIStackView alloc] init];
    topRow.axis = UILayoutConstraintAxisHorizontal;
    topRow.alignment = UIStackViewAlignmentCenter;
    topRow.spacing = 12.0;

    UIImageView *iconImg = [[UIImageView alloc] init];
    iconImg.translatesAutoresizingMaskIntoConstraints = NO;
    iconImg.contentMode = UIViewContentModeScaleAspectFill;
    iconImg.layer.cornerRadius = 10.0;
    iconImg.clipsToBounds = YES;
    [NSLayoutConstraint activateConstraints:@[
        [iconImg.widthAnchor constraintEqualToConstant:48.0],
        [iconImg.heightAnchor constraintEqualToConstant:48.0]
    ]];
    if (nativeAd.icon.image) {
        iconImg.image = nativeAd.icon.image;
        iconImg.hidden = NO;
    } else {
        iconImg.hidden = YES;
    }
    adView.iconView = iconImg;
    [topRow addArrangedSubview:iconImg];

    UIStackView *titleCol = [[UIStackView alloc] init];
    titleCol.axis = UILayoutConstraintAxisVertical;
    titleCol.spacing = 3.0;

    UILabel *headlineLbl = [[UILabel alloc] init];
    headlineLbl.text = nativeAd.headline ?: @"";
    headlineLbl.textColor = [UIColor whiteColor];
    headlineLbl.font = [UIFont boldSystemFontOfSize:17.0];
    headlineLbl.numberOfLines = 2;
    adView.headlineView = headlineLbl;
    [titleCol addArrangedSubview:headlineLbl];

    UILabel *advLbl = [[UILabel alloc] init];
    if (nativeAd.advertiser.length > 0) {
        advLbl.text = nativeAd.advertiser;
        advLbl.hidden = NO;
    } else {
        advLbl.hidden = YES;
    }
    advLbl.textColor = [UIColor colorWithRed:0.62 green:0.72 blue:0.91 alpha:1.0];
    advLbl.font = [UIFont systemFontOfSize:12.0];
    advLbl.numberOfLines = 1;
    adView.advertiserView = advLbl;
    [titleCol addArrangedSubview:advLbl];

    [topRow addArrangedSubview:titleCol];
    [stack addArrangedSubview:topRow];

    // Mandatory GADMediaView
    GADMediaView *mediaView = [[GADMediaView alloc] init];
    mediaView.translatesAutoresizingMaskIntoConstraints = NO;
    mediaView.backgroundColor = [UIColor colorWithRed:0.031 green:0.078 blue:0.196 alpha:1.0];
    mediaView.layer.cornerRadius = 12.0;
    mediaView.clipsToBounds = YES;
    [mediaView.heightAnchor constraintEqualToConstant:210.0].active = YES;
    mediaView.mediaContent = nativeAd.mediaContent;
    adView.mediaView = mediaView;
    [stack addArrangedSubview:mediaView];

    // Body text
    UILabel *bodyLbl = [[UILabel alloc] init];
    if (nativeAd.body.length > 0) {
        bodyLbl.text = nativeAd.body;
        bodyLbl.hidden = NO;
    } else {
        bodyLbl.hidden = YES;
    }
    bodyLbl.textColor = [UIColor colorWithRed:0.863 green:0.902 blue:1.0 alpha:1.0];
    bodyLbl.font = [UIFont systemFontOfSize:14.0];
    bodyLbl.numberOfLines = 3;
    adView.bodyView = bodyLbl;
    [stack addArrangedSubview:bodyLbl];

    // CTA button (bottom of card, userInteractionEnabled=NO per GMA iOS SDK requirement so GADNativeAdView handles clicks)
    UIButton *ctaBtn = [UIButton buttonWithType:UIButtonTypeCustom];
    ctaBtn.translatesAutoresizingMaskIntoConstraints = NO;
    if (nativeAd.callToAction.length > 0) {
        [ctaBtn setTitle:[nativeAd.callToAction uppercaseString] forState:UIControlStateNormal];
        ctaBtn.hidden = NO;
    } else {
        ctaBtn.hidden = YES;
    }
    [ctaBtn setTitleColor:[UIColor whiteColor] forState:UIControlStateNormal];
    ctaBtn.titleLabel.font = [UIFont boldSystemFontOfSize:15.0];
    ctaBtn.backgroundColor = [UIColor colorWithRed:0.094 green:0.722 blue:0.416 alpha:1.0];
    ctaBtn.layer.cornerRadius = 12.0;
    ctaBtn.userInteractionEnabled = NO;
    [ctaBtn.heightAnchor constraintEqualToConstant:48.0].active = YES;
    adView.callToActionView = ctaBtn;
    [stack addArrangedSubview:ctaBtn];

    adView.nativeAd = nativeAd;
    return adView;
}

- (void)cleanupNativeOverlayViewsOnly {
    if (self.nativeCountdownTimer) {
        [self.nativeCountdownTimer invalidate];
        self.nativeCountdownTimer = nil;
    }
    if (self.nativeAdView) {
        self.nativeAdView.nativeAd = nil;
        [self.nativeAdView removeFromSuperview];
        self.nativeAdView = nil;
    }
    self.displayedNativeAd = nil;
    if (self.nativeOverlayView) {
        [self.nativeOverlayView removeFromSuperview];
        self.nativeOverlayView = nil;
    }
    self.nativeCloseButton = nil;
    self.nativeAdScrollContainer = nil;
}

- (void)dismissNativeAdOverlayWithReason:(NSString *)reason notifyUnity:(BOOL)notifyUnity {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.nativeOverlaySeq += 1;
        BOOL wasVisible = self.nativeOverlayVisible;
        self.nativeOverlayVisible = NO;
        self.nativeCloseUnlocked = NO;
        [self cleanupNativeOverlayViewsOnly];
        [self updateBannerVisibility];
        if (self.adsStarted && self.nativeUnitId.length > 0 && self.preloadedNativeAd == nil) {
            [self loadNativeAd];
        }
        if (notifyUnity && wasVisible) {
            [self sendUnityMethod:@"OnNativeAdOverlayClosed" message:(reason ?: @"closed")];
        }
    });
}

@end
#endif

extern "C" {

void EssIosAdMob_ConfigureUnityAdsFallback(const char *gameId, const char *bannerPlacement, const char *interPlacement, const char *rewardPlacement, bool testMode) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] configureUnityAdsFallback:EssSafeString(gameId)
                                                       banner:EssSafeString(bannerPlacement)
                                                 interstitial:EssSafeString(interPlacement)
                                                     rewarded:EssSafeString(rewardPlacement)
                                                     testMode:testMode ? YES : NO];
#endif
}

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

void EssIosAdMob_UpdateUnitIds(const char *bannerId, const char *interId, const char *rewardId, const char *appOpenId) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] updateUnitIdsBanner:EssSafeString(bannerId)
                                           interstitial:EssSafeString(interId)
                                               rewarded:EssSafeString(rewardId)
                                                appOpen:EssSafeString(appOpenId)];
#endif
}

void EssIosAdMob_SetBannerVisible(bool visible) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] setBannerVisible:visible ? YES : NO];
#endif
}

void EssIosAdMob_SetBannerAtTop(bool top) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] setBannerAtTop:top ? YES : NO];
#endif
}

bool EssIosAdMob_IsInterstitialReady(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isInterstitialReady] ? true : false;
#else
    return false;
#endif
}

bool EssIosAdMob_IsAdMobInterstitialReady(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isAdMobInterstitialReady] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_ShowInterstitial(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] showInterstitial];
#endif
}

void EssIosAdMob_ShowInterstitialWithFallbackOption(bool allowUnityFallback) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] showInterstitialAllowUnityFallback:allowUnityFallback ? YES : NO];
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

const char *EssIosAdMob_GetDiagnosticSummary(void) {
#if ESS_HAS_GMA_SDK
    NSString *summary = [[EssIosAdMobController shared] diagnosticSummaryJson] ?: @"{}";
    return strdup([summary UTF8String]);
#else
    return strdup("{\"adsStarted\":false,\"note\":\"NO_GMA_SDK\"}");
#endif
}

void EssIosAdMob_FreeString(const char *ptr) {
    if (ptr) {
        free((void *)ptr);
    }
}

void EssIosAdMob_ConfigureNativeAdUnitId(const char *nativeUnitId) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] configureNativeAdUnitId:EssSafeString(nativeUnitId)];
#endif
}

bool EssIosAdMob_IsNativeAdReady(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isNativeAdReady] ? true : false;
#else
    return false;
#endif
}

bool EssIosAdMob_IsNativeAdOverlayVisible(void) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] isNativeAdOverlayVisible] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_WarmUpNativeAd(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] warmUpNativeAd];
#endif
}

bool EssIosAdMob_ShowNativeAdOverlay(int countdownSec) {
#if ESS_HAS_GMA_SDK
    return [[EssIosAdMobController shared] showNativeAdOverlayWithCountdownSec:(NSInteger)countdownSec] ? true : false;
#else
    return false;
#endif
}

void EssIosAdMob_DismissNativeAdOverlay(void) {
#if ESS_HAS_GMA_SDK
    [[EssIosAdMobController shared] dismissNativeAdOverlayWithReason:@"api_dismissed" notifyUnity:NO];
#endif
}

}
