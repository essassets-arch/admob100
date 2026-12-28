//
// CarromFirebaseAnalyticsBridge.mm
// Policy-Safe Native Firebase Google Analytics (GA4) Bridge for Carrom Clash (iOS).
// - Shares the default FIRApp configured with ESSiOSNotificationBridge (GoogleService-Info.plist).
// - Runs [FIRApp configure] strictly on the main thread (race-free with Push/AppCheck) and
//   offloads JSON parsing + FIRAnalytics logging onto a dedicated serial background queue so
//   Unity's render/main thread never stalls.
//

#import <Foundation/Foundation.h>

#if __has_include(<FirebaseCore/FirebaseCore.h>)
#import <FirebaseCore/FirebaseCore.h>
#define CARROM_HAS_FIREBASE_CORE 1
#else
#define CARROM_HAS_FIREBASE_CORE 0
#endif

#if __has_include(<FirebaseAnalytics/FirebaseAnalytics.h>)
#import <FirebaseAnalytics/FirebaseAnalytics.h>
#define CARROM_HAS_FIREBASE_ANALYTICS 1
#else
#define CARROM_HAS_FIREBASE_ANALYTICS 0
#endif

static dispatch_queue_t CarromAnalyticsQueue(void) {
    static dispatch_queue_t queue = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        queue = dispatch_queue_create("com.emperorsmartsolutions.carromclash.analytics", DISPATCH_QUEUE_SERIAL);
    });
    return queue;
}

static NSString *CarromAnalyticsCopySafeString(const char *cstr) {
    if (!cstr) return @"";
    NSString *s = [NSString stringWithUTF8String:cstr];
    return s ?: @"";
}

static NSString *CarromAnalyticsClamp(NSString *value, NSUInteger maxLen) {
    if (!value) return @"";
    NSString *trimmed = [value stringByTrimmingCharactersInSet:[NSCharacterSet whitespaceAndNewlineCharacterSet]];
    if (trimmed.length <= maxLen) return trimmed;
    return [trimmed substringToIndex:maxLen];
}

static BOOL CarromEnsureFirebaseConfiguredMainThread(void) {
#if CARROM_HAS_FIREBASE_CORE
    __block BOOL ready = NO;
    void (^configureBlock)(void) = ^{
        @try {
            if ([FIRApp defaultApp] != nil) {
                ready = YES;
                return;
            }
            NSString *plistPath = [[NSBundle mainBundle] pathForResource:@"GoogleService-Info" ofType:@"plist"];
            if (plistPath.length == 0) {
                NSLog(@"[CarromFirebaseAnalytics] GoogleService-Info.plist missing in main bundle; analytics skipped.");
                ready = NO;
                return;
            }
            [FIRApp configure];
            ready = ([FIRApp defaultApp] != nil);
        } @catch (NSException *ex) {
            NSLog(@"[CarromFirebaseAnalytics] FIRApp configure warning: %@", ex.reason);
            ready = ([FIRApp defaultApp] != nil);
        }
    };

    if ([NSThread isMainThread]) {
        configureBlock();
    } else {
        dispatch_sync(dispatch_get_main_queue(), configureBlock);
    }
    return ready;
#else
    return NO;
#endif
}

extern "C" {

void CarromIosAnalytics_Initialize(void) {
#if CARROM_HAS_FIREBASE_ANALYTICS
    if (!CarromEnsureFirebaseConfiguredMainThread()) return;
    dispatch_async(CarromAnalyticsQueue(), ^{
        @try {
            [FIRAnalytics setAnalyticsCollectionEnabled:YES];
        } @catch (NSException *ex) {
            NSLog(@"[CarromFirebaseAnalytics] initialize warning: %@", ex.reason);
        }
    });
#else
    NSLog(@"[CarromFirebaseAnalytics] FirebaseAnalytics pod not linked yet.");
#endif
}

void CarromIosAnalytics_SetUserId(const char *userId) {
#if CARROM_HAS_FIREBASE_ANALYTICS
    NSString *clamped = CarromAnalyticsClamp(CarromAnalyticsCopySafeString(userId), 64);
    if (clamped.length == 0) return;
    if (!CarromEnsureFirebaseConfiguredMainThread()) return;
    dispatch_async(CarromAnalyticsQueue(), ^{
        @try {
            [FIRAnalytics setUserID:clamped];
        } @catch (NSException *ex) {
            NSLog(@"[CarromFirebaseAnalytics] setUserId warning: %@", ex.reason);
        }
    });
#else
    (void)userId;
#endif
}

void CarromIosAnalytics_SetUserProperty(const char *name, const char *value) {
#if CARROM_HAS_FIREBASE_ANALYTICS
    NSString *clampedName = CarromAnalyticsClamp(CarromAnalyticsCopySafeString(name), 24);
    NSString *clampedVal = CarromAnalyticsClamp(CarromAnalyticsCopySafeString(value), 36);
    if (clampedName.length == 0) return;
    if (!CarromEnsureFirebaseConfiguredMainThread()) return;
    dispatch_async(CarromAnalyticsQueue(), ^{
        @try {
            [FIRAnalytics setUserPropertyString:clampedVal forName:clampedName];
        } @catch (NSException *ex) {
            NSLog(@"[CarromFirebaseAnalytics] setUserProperty warning: %@", ex.reason);
        }
    });
#else
    (void)name;
    (void)value;
#endif
}

void CarromIosAnalytics_LogEvent(const char *eventName, const char *paramsJson) {
#if CARROM_HAS_FIREBASE_ANALYTICS
    NSString *clampedName = CarromAnalyticsClamp(CarromAnalyticsCopySafeString(eventName), 40);
    if (clampedName.length == 0) return;
    NSString *jsonCopy = CarromAnalyticsCopySafeString(paramsJson);
    if (!CarromEnsureFirebaseConfiguredMainThread()) return;
    dispatch_async(CarromAnalyticsQueue(), ^{
        @try {
            NSMutableDictionary<NSString *, id> *params = nil;
            NSString *trimmedJson = [jsonCopy stringByTrimmingCharactersInSet:[NSCharacterSet whitespaceAndNewlineCharacterSet]];
            if (trimmedJson.length > 0) {
                NSData *data = [trimmedJson dataUsingEncoding:NSUTF8StringEncoding];
                if (data) {
                    NSError *err = nil;
                    id obj = [NSJSONSerialization JSONObjectWithData:data options:0 error:&err];
                    if (!err && [obj isKindOfClass:[NSDictionary class]]) {
                        NSDictionary *dict = (NSDictionary *)obj;
                        params = [NSMutableDictionary dictionaryWithCapacity:MIN(dict.count, 25)];
                        NSUInteger count = 0;
                        for (id rawKey in dict) {
                            if (count >= 25) break;
                            if (![rawKey isKindOfClass:[NSString class]]) continue;
                            NSString *key = CarromAnalyticsClamp((NSString *)rawKey, 40);
                            if (key.length == 0) continue;
                            id rawVal = dict[rawKey];
                            if (!rawVal || rawVal == [NSNull null]) continue;

                            if ([rawVal isKindOfClass:[NSNumber class]]) {
                                if (CFGetTypeID((__bridge CFTypeRef)rawVal) == CFBooleanGetTypeID()) {
                                    params[key] = @([(NSNumber *)rawVal boolValue] ? 1 : 0);
                                } else {
                                    params[key] = rawVal;
                                }
                            } else if ([rawVal isKindOfClass:[NSString class]]) {
                                params[key] = CarromAnalyticsClamp((NSString *)rawVal, 100);
                            } else {
                                params[key] = CarromAnalyticsClamp([rawVal description], 100);
                            }
                            count++;
                        }
                    }
                }
            }
            [FIRAnalytics logEventWithName:clampedName parameters:params];
        } @catch (NSException *ex) {
            NSLog(@"[CarromFirebaseAnalytics] logEvent warning: %@", ex.reason);
        }
    });
#else
    (void)eventName;
    (void)paramsJson;
#endif
}

} // extern "C"
