// Deletes the crash reports Crashlytics holds while collection is off; called from CrashReporting.cs.
// Firebase's Unity API has no such call. FIRCrashlytics is looked up at run time, so this builds
// without Crashlytics' headers and does nothing in a game that removed the package.
#import <Foundation/Foundation.h>

extern "C" void UnityTemplateDeleteUnsentCrashReports()
{
    Class crashlyticsClass = NSClassFromString(@"FIRCrashlytics");
    SEL sharedInstance = NSSelectorFromString(@"crashlytics");
    SEL deleteUnsentReports = NSSelectorFromString(@"deleteUnsentReports");
    if (crashlyticsClass == nil || ![crashlyticsClass respondsToSelector:sharedInstance])
    {
        return;
    }
    id crashlytics = ((id (*)(id, SEL))[crashlyticsClass methodForSelector:sharedInstance])(crashlyticsClass, sharedInstance);
    if ([crashlytics respondsToSelector:deleteUnsentReports])
    {
        ((void (*)(id, SEL))[crashlytics methodForSelector:deleteUnsentReports])(crashlytics, deleteUnsentReports);
    }
}
