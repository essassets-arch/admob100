//
// InkClashIosAuthBridge.mm
// Native iOS Sign in with Apple (ASAuthorizationAppleIDProvider — Apple Guideline 4.8 compliant).
//

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AuthenticationServices/AuthenticationServices.h>

extern "C" void UnitySendMessage(const char *obj, const char *method, const char *msg);
extern UIViewController *UnityGetGLViewController(void);

static UIWindow *InkClashKeyWindow(void) {
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
        if ([scene isKindOfClass:[UIWindowScene class]]) {
            UIWindowScene *ws = (UIWindowScene *)scene;
            for (UIWindow *w in ws.windows) {
                if (w.isKeyWindow) return w;
            }
        }
    }
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
        if ([scene isKindOfClass:[UIWindowScene class]]) {
            UIWindowScene *ws = (UIWindowScene *)scene;
            if (ws.windows.firstObject) return ws.windows.firstObject;
        }
    }
    return nil;
}

static UIViewController *InkClashTopViewController(void) {
    UIViewController *root = UnityGetGLViewController() ?: InkClashKeyWindow().rootViewController;
    while (root.presentedViewController && !root.presentedViewController.isBeingDismissed) {
        root = root.presentedViewController;
    }
    if (root.presentedViewController && root.presentedViewController.isBeingDismissed) {
        return nil;
    }
    return root;
}

static NSString *InkClashSafeString(const char *cstr) {
    if (!cstr) return @"";
    return [NSString stringWithUTF8String:cstr] ?: @"";
}

@interface InkClashIosAuthController : NSObject <
    ASAuthorizationControllerDelegate,
    ASAuthorizationControllerPresentationContextProviding>
@property (nonatomic, copy) NSString *unityObjectName;
@property (nonatomic, strong) ASAuthorizationController *authController;
@end

@implementation InkClashIosAuthController

+ (instancetype)shared {
    static InkClashIosAuthController *instance = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        instance = [[InkClashIosAuthController alloc] init];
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

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController *)controller {
    UIViewController *vc = InkClashTopViewController();
    return vc.view.window ?: InkClashKeyWindow();
}

- (void)startSignInWithApple:(NSString *)unityObj {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.authController != nil) {
            return;
        }
        self.unityObjectName = unityObj;
        ASAuthorizationAppleIDProvider *provider = [[ASAuthorizationAppleIDProvider alloc] init];
        ASAuthorizationAppleIDRequest *request = [provider createRequest];
        request.requestedScopes = @[ASAuthorizationScopeFullName, ASAuthorizationScopeEmail];

        ASAuthorizationController *controller = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[request]];
        controller.delegate = self;
        controller.presentationContextProvider = self;
        self.authController = controller;
        [controller performRequests];
    });
}

- (void)authorizationController:(ASAuthorizationController *)controller
   didCompleteWithAuthorization:(ASAuthorization *)authorization {
    self.authController = nil;
    if ([authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]]) {
        ASAuthorizationAppleIDCredential *cred = (ASAuthorizationAppleIDCredential *)authorization.credential;
        NSString *idToken = cred.identityToken
            ? [[NSString alloc] initWithData:cred.identityToken encoding:NSUTF8StringEncoding]
            : @"";
        if (idToken.length > 10) {
            [self sendUnityMethod:@"OnNativeAppleSignInToken" message:idToken];
            return;
        }
    }
    [self sendUnityMethod:@"OnNativeAppleSignInError" message:@"MISSING_APPLE_ID_TOKEN"];
}

- (void)authorizationController:(ASAuthorizationController *)controller
           didCompleteWithError:(NSError *)error {
    self.authController = nil;
    NSString *msg = error.localizedDescription ?: @"APPLE_SIGN_IN_CANCELLED";
    [self sendUnityMethod:@"OnNativeAppleSignInError" message:msg];
}

@end

extern "C" {

void InkClashIos_StartSignInWithApple(const char *unityObj) {
    [[InkClashIosAuthController shared] startSignInWithApple:InkClashSafeString(unityObj)];
}

}
