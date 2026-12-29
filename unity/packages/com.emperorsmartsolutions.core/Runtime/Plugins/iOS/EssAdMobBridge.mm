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

#if __has_include(<FBAudienceNetwork/FBAudienceNetwork.h>)
#import <FBAudienceNetwork/FBAudienceNetwork.h>
#define ESS_HAS_META_AUDIENCE_NETWORK 1
#else
#define ESS_HAS_META_AUDIENCE_NETWORK 0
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
@property (nonatomic, assign) BOOL bannerLoaded;
@property (nonatomic, assign) BOOL bannerFailed;
@property (nonatomic, assign) BOOL bannerLoading;
@property (nonatomic, assign) NSTimeInterval lastBannerLoadAt;
@property (nonatomic, assign) BOOL rewardedEarnedInCurrentShow;
@property (nonatomic, assign) BOOL rewardedCallbackSent;
@property (nonatomic, assign) BOOL rewardedInFlight;
@property (nonatomic, assign) BOOL showingRewarded;
@property (nonatomic, copy) NSString *pendingRewardedUserId;
@property (nonatomic, copy) NSString *pendingRewardedCustomData;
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
@property (nonatomic, strong) NSMutableArray<NSString *> *recentDiagnostics;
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
        @"hasMetaAdapter": @(ESS_HAS_META_AUDIENCE_NETWORK),
        @"umpStatus": @(umpConsentStatus),
        @"privacyReq": @(privacyReq),
        @"gdprApplies": @(gdprApplies),
        @"attStatus": @(attStatus),
        @"idfa": idfaStr,
        @"presenting": @(self.activeFullScreenFormat.length > 0),
        @"bannerAtTop": @(self.bannerAtTop),
        @"bannerShouldShow": @(self.bannerShouldShow),
        @"gmaBanner": @(self.bannerLoaded),
        @"gmaInter": @(self.interstitialAd != nil),
        @"gmaRew": @(self.rewardedAd != nil),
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
    if ([format isEqualToString:@"rewarded"]) {
        self.rewardedEarnedInCurrentShow = NO;
        [self emitRewardedResultOnce:NO];
        [self loadRewarded];
    } else if ([format isEqualToString:@"interstitial"]) {
        [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
        [self loadInterstitial];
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

- (void)syncMetaAdvertiserTrackingFromAtt {
#if ESS_HAS_META_AUDIENCE_NETWORK
    BOOL attGranted = NO;
    if (@available(iOS 14.5, *)) {
        attGranted = (ATTrackingManager.trackingAuthorizationStatus == ATTrackingManagerAuthorizationStatusAuthorized);
    }
    [FBAdSettings setAdvertiserTrackingEnabled:attGranted];
#endif
}

- (void)invokeAttPromptWithFailsafe {
    if (self.attPromptDispatched) return;
    self.attPromptDispatched = YES;
    if (@available(iOS 14.5, *)) {
        if (ATTrackingManager.trackingAuthorizationStatus != ATTrackingManagerAuthorizationStatusNotDetermined) {
            [self syncMetaAdvertiserTrackingFromAtt];
            [self startMobileAdsSdk];
            return;
        }
        __weak typeof(self) weakSelf = self;
        // Guarantee MobileAds starts even if iOS ATT prompt stalls under Screen Time / MDM restrictions
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(4.5 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf && !strongSelf.adsStarted) {
                [strongSelf syncMetaAdvertiserTrackingFromAtt];
                [strongSelf startMobileAdsSdk];
            }
        });
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus newStatus) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (strongSelf) {
                [strongSelf syncMetaAdvertiserTrackingFromAtt];
                [strongSelf startMobileAdsSdk];
            }
        }];
    } else {
        [self syncMetaAdvertiserTrackingFromAtt];
        [self startMobileAdsSdk];
    }
}

- (void)startMobileAdsSdk {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.adsStarted) {
            [self syncMetaAdvertiserTrackingFromAtt];
            [self setupAdaptiveBannerIfNeeded];
            [self updateBannerVisibility];
            [self sendUnityMethod:@"OnNativeAdsReady" message:@"1"];
            return;
        }
        self.adsStarted = YES;
        [self syncMetaAdvertiserTrackingFromAtt];
        [GADMobileAds sharedInstance].audioVideoManager.audioSessionIsApplicationManaged = NO;
        __weak typeof(self) weakSelf = self;
        [[GADMobileAds sharedInstance] startWithCompletionHandler:^(GADInitializationStatus * _Nonnull status) {
            dispatch_async(dispatch_get_main_queue(), ^{
                __strong typeof(weakSelf) strongSelf = weakSelf;
                if (!strongSelf) return;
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

- (void)setBannerAtTop:(BOOL)top {
    dispatch_async(dispatch_get_main_queue(), ^{
        self->_bannerAtTop = top;
        UIViewController *vc = EssRootUnityViewController();
        if (vc && vc.view) {
            if (self.bannerView != nil) {
                self.bannerView.rootViewController = vc;
                [self attachBannerConstraints:self.bannerView inViewController:vc];
            }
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
            [self setupAdaptiveBannerIfNeeded];
            NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
            if (!self.bannerLoaded && self.bannerRetryAttempt >= 2 && (now - self.lastBannerLoadAt) >= 15.0) {
                self.bannerRetryAttempt = 0;
            }
            [self requestBannerLoadIfEligible];
        }
        [self updateBannerVisibility];
    });
}

- (void)updateBannerVisibility {
    BOOL fullScreenOpen = self.showingRewarded || self.nativeOverlayVisible || (self.activeFullScreenFormat.length > 0);
    BOOL showAdMob = !fullScreenOpen && self.bannerShouldShow && self.bannerLoaded && (self.bannerView != nil);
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
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if (self.adsStarted && self.interstitialAd == nil && self.interstitialUnitId.length > 0) {
            if ((now - self.lastInterstitialLoadAt) >= 8.0) {
                self.interstitialRetryAttempt = 0;
            }
            [self loadInterstitial];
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
        NSTimeInterval now = [[NSDate date] timeIntervalSince1970];
        if (self.adsStarted && self.rewardedAd == nil && self.rewardedUnitId.length > 0) {
            if ((now - self.lastRewardedLoadAt) >= 8.0) {
                self.rewardedRetryAttempt = 0;
            }
            [self loadRewarded];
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
    return self.interstitialAd != nil;
}

- (BOOL)isRewardedReady {
    return !self.rewardedInFlight && self.rewardedAd != nil;
}

- (BOOL)isAppOpenReady {
    if (!self.appOpenAd) return NO;
    NSTimeInterval age = [[NSDate date] timeIntervalSince1970] - self.appOpenLoadedAt;
    return age < (4.0 * 3600.0);
}

- (void)showInterstitial {
    dispatch_async(dispatch_get_main_queue(), ^{
        if ([self.activeFullScreenFormat isEqualToString:@"interstitial"]) {
            return;
        }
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
            [self loadInterstitial];
            [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
            return;
        }
        GADInterstitialAd *ad = self.interstitialAd;
        NSError *presentError = nil;
        if (![ad canPresentFromRootViewController:vc error:&presentError]) {
            self.interstitialAd = nil;
            [self emitDiagnostic:[NSString stringWithFormat:@"gma_interstitial_cant_present:%ld:%@", (long)presentError.code, presentError.localizedDescription ?: @""]];
            [self loadInterstitial];
            [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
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
            [self loadRewarded];
            [self emitRewardedResultOnce:NO];
            return;
        }
        GADRewardedAd *ad = self.rewardedAd;
        NSError *presentError = nil;
        if (![ad canPresentFromRootViewController:vc error:&presentError]) {
            self.rewardedAd = nil;
            [self emitDiagnostic:[NSString stringWithFormat:@"gma_rewarded_cant_present:%ld:%@", (long)presentError.code, presentError.localizedDescription ?: @""]];
            [self loadRewarded];
            [self emitRewardedResultOnce:NO];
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
    if (isRewarded) {
        self.showingRewarded = NO;
        self.rewardedEarnedInCurrentShow = NO;
        [self loadRewarded];
        [self emitRewardedResultOnce:NO];
    } else if (isAppOpen) {
        [self loadAppOpen];
    } else {
        [self loadInterstitial];
        [self sendUnityMethod:@"OnNativeInterstitialClosed" message:@"0"];
    }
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
