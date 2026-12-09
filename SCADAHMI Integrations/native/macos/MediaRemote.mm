// Direct (in-process) control of the now-playing app through Apple's private
// MediaRemote framework. No keyboard or media-key events are posted.
//
// MediaRemote is loaded with dlopen at runtime instead of being linked, so the
// library still loads (and reports a clear status code) on a macOS version
// where it cannot be used. Direct access works up to macOS 15.3; from 15.4 Apple
// checks an entitlement in mediaremoted and denies other clients.
//
// Every exported function returns 0 or a positive length on success and one of
// the negative codes below on failure. Keep the codes in sync with
// MediaRemoteCodes in "SCADAHMI Project/src/playback/IMediaRemoteBridge.cs".

#import <Foundation/Foundation.h>
#include <dispatch/dispatch.h>
#include <dlfcn.h>
#include <math.h>
#include <string.h>

namespace {

constexpr int kOk = 0;
constexpr int kUnsupportedOs = -1;
constexpr int kLoadFailed = -2;
constexpr int kSymbolMissing = -3;
constexpr int kTimeout = -4;
constexpr int kBufferTooSmall = -5;
constexpr int kBadArgument = -6;
constexpr int kFailed = -7;

constexpr double kQueryTimeoutSeconds = 0.75;
constexpr NSUInteger kMaxStringLength = 512;

// MRMediaRemoteCommand values this library sends.
constexpr int kCommandPlay = 0;
constexpr int kCommandPause = 1;
constexpr int kCommandTogglePlayPause = 2;
constexpr int kCommandNextTrack = 4;
constexpr int kCommandPreviousTrack = 5;

typedef void (^BoolBlock)(Boolean);
typedef void (^InfoBlock)(NSDictionary*);
typedef void (^ClientBlock)(id);

// The return value of MRMediaRemoteSendCommand is deliberately ignored: the
// caller confirms the result by reading the player state afterwards.
typedef Boolean (*SendCommandFn)(int, NSDictionary*);
typedef void (*GetIsPlayingFn)(dispatch_queue_t, BoolBlock);
typedef void (*GetInfoFn)(dispatch_queue_t, InfoBlock);
typedef void (*GetClientFn)(dispatch_queue_t, ClientBlock);
typedef CFStringRef (*ClientBundleIdFn)(id);
typedef void (*SetElapsedFn)(double);

struct MediaRemoteApi {
    void* handle = nullptr;
    SendCommandFn sendCommand = nullptr;
    GetIsPlayingFn getIsPlaying = nullptr;
    GetInfoFn getInfo = nullptr;
    GetClientFn getClient = nullptr;        // optional
    ClientBundleIdFn clientBundleId = nullptr;  // optional
    SetElapsedFn setElapsed = nullptr;      // optional
    int status = kLoadFailed;
};

MediaRemoteApi& Api()
{
    static MediaRemoteApi api;
    static dispatch_once_t once;

    dispatch_once(&once, ^{
        api.handle = dlopen(
            "/System/Library/PrivateFrameworks/MediaRemote.framework/MediaRemote",
            RTLD_LAZY);

        if (!api.handle) {
            api.status = kLoadFailed;
            return;
        }

        api.sendCommand = (SendCommandFn)dlsym(api.handle, "MRMediaRemoteSendCommand");
        api.getIsPlaying = (GetIsPlayingFn)dlsym(api.handle, "MRMediaRemoteGetNowPlayingApplicationIsPlaying");
        api.getInfo = (GetInfoFn)dlsym(api.handle, "MRMediaRemoteGetNowPlayingInfo");
        api.getClient = (GetClientFn)dlsym(api.handle, "MRMediaRemoteGetNowPlayingClient");
        api.clientBundleId = (ClientBundleIdFn)dlsym(api.handle, "MRNowPlayingClientGetBundleIdentifier");
        api.setElapsed = (SetElapsedFn)dlsym(api.handle, "MRMediaRemoteSetElapsedTime");

        api.status = (api.sendCommand && api.getIsPlaying && api.getInfo)
            ? kOk
            : kSymbolMissing;
    });

    return api;
}

bool OsAllowsDirectAccess()
{
    NSOperatingSystemVersion version = [NSProcessInfo processInfo].operatingSystemVersion;

    if (version.majorVersion > 15) return false;
    if (version.majorVersion == 15 && version.minorVersion >= 4) return false;
    return true;
}

int Availability()
{
    if (!OsAllowsDirectAccess()) return kUnsupportedOs;
    return Api().status;
}

dispatch_queue_t CallbackQueue()
{
    static dispatch_queue_t queue;
    static dispatch_once_t once;

    dispatch_once(&once, ^{
        queue = dispatch_queue_create("scadahmi.mediaremote", DISPATCH_QUEUE_SERIAL);
    });

    return queue;
}

bool Wait(dispatch_semaphore_t done)
{
    dispatch_time_t deadline = dispatch_time(
        DISPATCH_TIME_NOW, (int64_t)(kQueryTimeoutSeconds * NSEC_PER_SEC));
    return dispatch_semaphore_wait(done, deadline) == 0;
}

// Each query hands MediaRemote a block that runs on CallbackQueue. The block
// keeps its own references to `box` and `done`, so a callback that arrives
// after the timeout only touches memory that is still alive.

int QueryIsPlaying(bool& playing)
{
    MediaRemoteApi& api = Api();
    dispatch_semaphore_t done = dispatch_semaphore_create(0);
    NSMutableDictionary* box = [NSMutableDictionary dictionary];

    api.getIsPlaying(CallbackQueue(), ^(Boolean value) {
        box[@"value"] = @(value != 0);
        dispatch_semaphore_signal(done);
    });

    if (!Wait(done)) return kTimeout;

    playing = [box[@"value"] boolValue];
    return kOk;
}

int QueryInfo(NSDictionary** info)
{
    MediaRemoteApi& api = Api();
    dispatch_semaphore_t done = dispatch_semaphore_create(0);
    NSMutableDictionary* box = [NSMutableDictionary dictionary];

    api.getInfo(CallbackQueue(), ^(NSDictionary* value) {
        if (value) box[@"value"] = value;
        dispatch_semaphore_signal(done);
    });

    if (!Wait(done)) return kTimeout;

    *info = box[@"value"];
    return kOk;
}

int QueryClient(bool& hasClient, NSString** bundleId)
{
    MediaRemoteApi& api = Api();
    hasClient = false;
    *bundleId = nil;

    if (!api.getClient) return kOk;

    dispatch_semaphore_t done = dispatch_semaphore_create(0);
    NSMutableDictionary* box = [NSMutableDictionary dictionary];

    api.getClient(CallbackQueue(), ^(id client) {
        if (client) box[@"client"] = client;
        dispatch_semaphore_signal(done);
    });

    if (!Wait(done)) return kTimeout;

    id client = box[@"client"];
    if (!client) return kOk;

    hasClient = true;

    if (api.clientBundleId) {
        CFStringRef raw = api.clientBundleId(client);
        if (raw) *bundleId = (__bridge NSString*)raw;
    }

    return kOk;
}

id ClippedString(id value)
{
    if (![value isKindOfClass:[NSString class]]) return [NSNull null];

    NSString* text = value;
    if (text.length <= kMaxStringLength) return text;

    NSRange range = [text rangeOfComposedCharacterSequencesForRange:NSMakeRange(0, kMaxStringLength)];
    return [text substringWithRange:range];
}

double NumberOr(id value, double fallback)
{
    if (![value isKindOfClass:[NSNumber class]]) return fallback;

    double number = [value doubleValue];
    return isfinite(number) ? number : fallback;
}

}  // namespace

extern "C" {

// Whether direct MediaRemote access can work on this machine.
__attribute__((visibility("default")))
int scadahmi_mr_status()
{
    @autoreleasepool {
        return Availability();
    }
}

// Sends a MediaRemote command: 0 play, 1 pause, 2 toggle, 4 next, 5 previous.
// A return of 0 means the command was handed to MediaRemote, not that the
// player obeyed; read the state afterwards to confirm.
__attribute__((visibility("default")))
int scadahmi_mr_send_command(int command)
{
    @autoreleasepool {
        int status = Availability();
        if (status != kOk) return status;

        switch (command) {
            case kCommandPlay:
            case kCommandPause:
            case kCommandTogglePlayPause:
            case kCommandNextTrack:
            case kCommandPreviousTrack:
                break;
            default:
                return kBadArgument;
        }

        Api().sendCommand(command, nil);
        return kOk;
    }
}

// Sets the playback position of the now-playing app, in seconds.
__attribute__((visibility("default")))
int scadahmi_mr_set_elapsed(double seconds)
{
    @autoreleasepool {
        int status = Availability();
        if (status != kOk) return status;

        if (!isfinite(seconds) || seconds < 0) return kBadArgument;
        if (!Api().setElapsed) return kSymbolMissing;

        Api().setElapsed(seconds);
        return kOk;
    }
}

// Writes the now-playing state as a NUL-terminated JSON object into `buffer`:
// {"hasClient","isPlaying","title","artist","album","bundleId","elapsed",
//  "duration","rate"}. Returns the JSON length in bytes, or a negative code.
// "elapsed" is already advanced to the moment of the call while playing.
__attribute__((visibility("default")))
int scadahmi_mr_get_state_json(char* buffer, int length)
{
    @autoreleasepool {
        if (!buffer || length <= 0) return kBadArgument;

        int status = Availability();
        if (status != kOk) return status;

        bool playing = false;
        NSDictionary* info = nil;
        bool hasClient = false;
        NSString* bundleId = nil;

        if ((status = QueryIsPlaying(playing)) != kOk) return status;
        if ((status = QueryInfo(&info)) != kOk) return status;
        if ((status = QueryClient(hasClient, &bundleId)) != kOk) return status;

        double duration = NumberOr(info[@"kMRMediaRemoteNowPlayingInfoDuration"], 0);
        double reportedRate = NumberOr(info[@"kMRMediaRemoteNowPlayingInfoPlaybackRate"], 0);
        double elapsed = NumberOr(info[@"kMRMediaRemoteNowPlayingInfoElapsedTime"], 0);
        double rate = playing ? (reportedRate > 0 ? reportedRate : 1.0) : 0.0;

        // MediaRemote reports the elapsed time as of the moment the app last
        // updated it, so move it forward to now while the player is running.
        id stamp = info[@"kMRMediaRemoteNowPlayingInfoTimestamp"];
        if (playing && [stamp isKindOfClass:[NSDate class]]) {
            elapsed += [[NSDate date] timeIntervalSinceDate:(NSDate*)stamp] * rate;
        }
        if (duration > 0 && elapsed > duration) elapsed = duration;
        if (elapsed < 0) elapsed = 0;

        NSMutableDictionary* state = [NSMutableDictionary dictionary];
        state[@"hasClient"] = @(hasClient || info.count > 0);
        state[@"isPlaying"] = @(playing);
        state[@"title"] = ClippedString(info[@"kMRMediaRemoteNowPlayingInfoTitle"]);
        state[@"artist"] = ClippedString(info[@"kMRMediaRemoteNowPlayingInfoArtist"]);
        state[@"album"] = ClippedString(info[@"kMRMediaRemoteNowPlayingInfoAlbum"]);
        state[@"bundleId"] = bundleId ? ClippedString(bundleId) : [NSNull null];
        state[@"elapsed"] = @(elapsed);
        state[@"duration"] = duration > 0 ? @(duration) : (id)[NSNull null];
        state[@"rate"] = @(rate);

        NSError* error = nil;
        NSData* json = [NSJSONSerialization dataWithJSONObject:state options:0 error:&error];
        if (!json) return kFailed;

        if ((NSUInteger)length < json.length + 1) return kBufferTooSmall;

        memcpy(buffer, json.bytes, json.length);
        buffer[json.length] = '\0';
        return (int)json.length;
    }
}

}  // extern "C"
