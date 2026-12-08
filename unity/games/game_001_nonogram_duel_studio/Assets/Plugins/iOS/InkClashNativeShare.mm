#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

extern UIViewController* UnityGetGLViewController(void);

extern "C" {

void InkClashIosShareImageAndText(const char* imagePathUtf8, const char* textUtf8) {
    NSString* imagePath = imagePathUtf8 ? [NSString stringWithUTF8String:imagePathUtf8] : nil;
    NSString* shareText = textUtf8 ? [NSString stringWithUTF8String:textUtf8] : @"";

    dispatch_async(dispatch_get_main_queue(), ^{
        NSMutableArray* items = [NSMutableArray array];
        if (imagePath.length > 0 && [[NSFileManager defaultManager] fileExistsAtPath:imagePath]) {
            UIImage* image = [UIImage imageWithContentsOfFile:imagePath];
            if (image != nil) {
                [items addObject:image];
            } else {
                NSURL* fileUrl = [NSURL fileURLWithPath:imagePath];
                if (fileUrl != nil) [items addObject:fileUrl];
            }
        }
        if (shareText.length > 0) {
            [items addObject:shareText];
        }
        if (items.count == 0) return;

        UIViewController* topVc = UnityGetGLViewController();
        if (topVc == nil) return;
        while (topVc.presentedViewController != nil && !topVc.presentedViewController.isBeingDismissed) {
            topVc = topVc.presentedViewController;
        }

        UIActivityViewController* activityVc = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
        if (activityVc.popoverPresentationController != nil) {
            activityVc.popoverPresentationController.sourceView = topVc.view;
            CGRect bounds = topVc.view.bounds;
            activityVc.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(bounds), CGRectGetMidY(bounds), 1.0, 1.0);
            activityVc.popoverPresentationController.permittedArrowDirections = 0;
        }
        [topVc presentViewController:activityVc animated:YES completion:nil];
    });
}

}
