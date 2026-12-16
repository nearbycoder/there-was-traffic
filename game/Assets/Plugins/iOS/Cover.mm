#import <UIKit/UIKit.h>

// Unity 7 takes the launch screen away as soon as there is a window, but its first picture only comes a good while later. Until then everything would be black.
// So the same screen lies on top of the window until the game says that there is something to see. Called from Scripts/App/Picture.cs.
static UIView *cover;
static id watch;

extern "C" void TrafficShow(void)
{
    if (!watch) return;
    [NSNotificationCenter.defaultCenter removeObserver:watch]; watch = nil; UIView *old = cover; cover = nil;
    [UIView animateWithDuration:.25 animations:^{ old.alpha = 0; } completion:^(BOOL done) { [old removeFromSuperview]; }];
}

@interface TrafficCover : NSObject
@end

@implementation TrafficCover
+ (void)load
{
    watch = [NSNotificationCenter.defaultCenter addObserverForName:UIWindowDidBecomeVisibleNotification object:nil queue:nil usingBlock:^(NSNotification *note)
    {
        // There are two windows: first an empty one that comes with every SwiftUI app, then the one of the game in front of it. The cover moves on to the newest.
        UIWindow *window = note.object; NSString *name = [NSBundle.mainBundle objectForInfoDictionaryKey:@"UILaunchStoryboardName"];
        if (!name || ![window isMemberOfClass:UIWindow.class]) return;
        if (!cover)
        {
            cover = [[UIStoryboard storyboardWithName:name bundle:nil] instantiateInitialViewController].view;
            cover.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight; cover.layer.zPosition = 1;
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 20 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{ TrafficShow(); });   // whatever happens, nobody has to look at it for ever
        }
        cover.frame = window.bounds; [window addSubview:cover];
    }];
}
@end
