//
// CarromIosAuthBridge.mm
// Native iOS Sign in with Apple (ASAuthorizationAppleIDProvider),
// In-App Secure OAuth (ASWebAuthenticationSession — Apple Guideline 4.0 compliant),
// and Native Share Sheet (UIActivityViewController) for Carrom Clash.
//

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AuthenticationServices/AuthenticationServices.h>

extern "C" void UnitySendMessage(const char *obj, const char *method, const char *msg);
extern UIViewController *UnityGetGLViewController(void);

static UIWindow *CarromKeyWindow(void) {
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

static UIViewController *CarromTopViewController(void) {
    UIViewController *root = UnityGetGLViewController() ?: CarromKeyWindow().rootViewController;
    while (root.presentedViewController && !root.presentedViewController.isBeingDismissed) {
        root = root.presentedViewController;
    }
    if (root.presentedViewController && root.presentedViewController.isBeingDismissed) {
        return nil;
    }
    return root;
}

static NSString *CarromSafeString(const char *cstr) {
    if (!cstr) return @"";
    return [NSString stringWithUTF8String:cstr] ?: @"";
}

@interface CarromIosAuthController : NSObject <
    ASAuthorizationControllerDelegate,
    ASAuthorizationControllerPresentationContextProviding,
    ASWebAuthenticationPresentationContextProviding>
@property (nonatomic, copy) NSString *unityObjectName;
@property (nonatomic, strong) ASAuthorizationController *authController;
@property (nonatomic, strong) ASWebAuthenticationSession *webAuthSession;
@end

@implementation CarromIosAuthController

+ (instancetype)shared {
    static CarromIosAuthController *instance = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        instance = [[CarromIosAuthController alloc] init];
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
    UIViewController *vc = CarromTopViewController();
    return vc.view.window ?: CarromKeyWindow();
}

- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession *)session {
    UIViewController *vc = CarromTopViewController();
    return vc.view.window ?: CarromKeyWindow();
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

- (void)startWebAuthSession:(NSString *)unityObj url:(NSString *)urlStr callbackScheme:(NSString *)scheme {
    dispatch_async(dispatch_get_main_queue(), ^{
        self.unityObjectName = unityObj;
        NSURL *authUrl = [NSURL URLWithString:urlStr];
        if (!authUrl) {
            [self sendUnityMethod:@"OnNativeWebOAuthCallback" message:@"ERROR:INVALID_URL"];
            return;
        }
        if (self.webAuthSession != nil) {
            [self.webAuthSession cancel];
            self.webAuthSession = nil;
        }
        __weak typeof(self) weakSelf = self;
        __block ASWebAuthenticationSession *createdSession = nil;
        ASWebAuthenticationSession *session = [[ASWebAuthenticationSession alloc]
            initWithURL:authUrl
      callbackURLScheme:(scheme.length > 0 ? scheme : @"carromclash")
      completionHandler:^(NSURL * _Nullable callbackURL, NSError * _Nullable error) {
            __strong typeof(weakSelf) strongSelf = weakSelf;
            if (!strongSelf) return;
            if (strongSelf.webAuthSession == createdSession) {
                strongSelf.webAuthSession = nil;
            }
            if (callbackURL && callbackURL.absoluteString.length > 0) {
                [strongSelf sendUnityMethod:@"OnNativeWebOAuthCallback" message:callbackURL.absoluteString];
            } else {
                NSString *errText = error ? error.localizedDescription : @"CANCELLED";
                [strongSelf sendUnityMethod:@"OnNativeWebOAuthCallback" message:[NSString stringWithFormat:@"ERROR:%@", errText]];
            }
        }];
        createdSession = session;
        session.presentationContextProvider = self;
        session.prefersEphemeralWebBrowserSession = NO;
        self.webAuthSession = session;
        [session start];
    });
}

- (void)presentShareText:(NSString *)text {
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *vc = CarromTopViewController();
        if (!vc || text.length == 0) return;
        UIActivityViewController *activity = [[UIActivityViewController alloc] initWithActivityItems:@[text] applicationActivities:nil];
        if (activity.popoverPresentationController) {
            activity.popoverPresentationController.sourceView = vc.view;
            activity.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(vc.view.bounds), CGRectGetMidY(vc.view.bounds), 1, 1);
        }
        [vc presentViewController:activity animated:YES completion:nil];
    });
}

@end

extern "C" {

void CarromIos_StartSignInWithApple(const char *unityObj) {
    [[CarromIosAuthController shared] startSignInWithApple:CarromSafeString(unityObj)];
}

void CarromIos_StartWebOAuth(const char *unityObj, const char *authUrl, const char *callbackScheme) {
    [[CarromIosAuthController shared] startWebAuthSession:CarromSafeString(unityObj)
                                                      url:CarromSafeString(authUrl)
                                           callbackScheme:CarromSafeString(callbackScheme)];
}

void CarromIos_ShareText(const char *shareText) {
    [[CarromIosAuthController shared] presentShareText:CarromSafeString(shareText)];
}

}
