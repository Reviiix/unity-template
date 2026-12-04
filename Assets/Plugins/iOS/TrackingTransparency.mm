// Apple's App Tracking Transparency prompt for the ads; called from TrackingTransparency.cs.
#import <AppTrackingTransparency/AppTrackingTransparency.h>

typedef void (*UnityTemplateTrackingCallback)(int status);

extern "C" int UnityTemplateTrackingStatus()
{
    if (@available(iOS 14, *))
    {
        return (int)[ATTrackingManager trackingAuthorizationStatus];
    }
    return 3;
}

extern "C" void UnityTemplateRequestTracking(UnityTemplateTrackingCallback callback)
{
    if (@available(iOS 14, *))
    {
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status)
        {
            dispatch_async(dispatch_get_main_queue(), ^{
                if (callback) callback((int)status);
            });
        }];
        return;
    }
    if (callback) callback(3);
}
