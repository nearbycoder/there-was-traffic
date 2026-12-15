#import <UIKit/UIKit.h>

// Small knocks one can feel. 0 light, 1 medium, 2 heavy. Called from Scripts/App/Buzz.cs on the main thread.
extern "C" void TrafficBuzz(int kind)
{
    static UIImpactFeedbackGenerator *knock[3];
    if (!knock[0])
    {
        knock[0] = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        knock[1] = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        knock[2] = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    }
    if (kind < 0 || kind > 2) return;
    [knock[kind] impactOccurred];
    [knock[kind] prepare];
}
