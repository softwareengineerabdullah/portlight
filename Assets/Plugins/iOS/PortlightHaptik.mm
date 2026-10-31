// Portlight: hafif dokunsal geri bildirim (UIImpactFeedbackGenerator). Haptik.cs [DllImport("__Internal")] ile çağırır.
#import <UIKit/UIKit.h>

extern "C" void PortlightHaptik(int tur)
{
    if (tur >= 3) {
        UINotificationFeedbackGenerator *g = [[UINotificationFeedbackGenerator alloc] init];
        [g notificationOccurred:UINotificationFeedbackTypeSuccess];
        return;
    }
    UIImpactFeedbackStyle s = tur == 0 ? UIImpactFeedbackStyleLight : tur == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleRigid;
    UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
    [g impactOccurred];
}
