#import <AppKit/AppKit.h>
#import <CoreGraphics/CoreGraphics.h>
#import <IOKit/hidsystem/ev_keymap.h>

extern "C" {

__attribute__((visibility("default")))
int scadahmi_media_key(int keyCode)
{
    NSLog(@"Sending media key event: keyCode=%d", keyCode);
    @autoreleasepool {
        // Construct key-down and key-up events.
        const int states[] = { NX_KEYDOWN, NX_KEYUP };

        for (int state : states) {
            const int flags = state << 8;
            const int data1 = (keyCode << 16) | flags;

            NSEvent* event = [NSEvent
                otherEventWithType:NSEventTypeSystemDefined
                location:NSZeroPoint
                modifierFlags:0
                timestamp:0
                windowNumber:0
                context:nil
                subtype:8
                data1:data1
                data2:-1
            ];

            if (!event || !event.CGEvent)
                return 0;

            NSLog(@"Posting media key event: keyCode=%d, state=%d", keyCode, state);

            CGEventPost(kCGHIDEventTap, event.CGEvent);
        }

        return 1;
    }
}

__attribute__((visibility("default")))
int scadahmi_play_pause()
{
    return scadahmi_media_key(NX_KEYTYPE_PLAY);
}

}