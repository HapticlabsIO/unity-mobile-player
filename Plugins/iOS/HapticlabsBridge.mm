#import <CoreMedia/CoreMedia.h>
#import <Foundation/Foundation.h>

#import <UnityFramework/UnityFramework-Swift.h>

// The C entry points that HapticlabsService calls through DllImport, forwarded to
// HapticlabsUnityPlayer (Plugins/iOS/HapticlabsUnityBridge.swift). Unity calls them from the
// main thread, and the callbacks are called back from it.

typedef void (*CompletionCallback)(unsigned int id);
typedef void (*StartCallback)(unsigned int id, double hostTime, double mediaRate);
typedef void (*MetadataCallback)(unsigned int id, bool found, const char *mediaPaths,
                                 double durationSeconds, bool referencesAudio,
                                 bool referencesVideo);

extern "C" {

void _playPredefinedIOSVibration(const char *patternName) {
  [HapticlabsUnityPlayer playPredefinedVibration:[NSString stringWithUTF8String:patternName]];
}

void _playIOSAHAP(const char *path, double seek, double amplitudeScale, double frequencyOffset,
                  double durationScale, double audioVolume, unsigned int id,
                  StartCallback onStart, CompletionCallback onCompletion) {
  [HapticlabsUnityPlayer playPath:[NSString stringWithUTF8String:path]
                             seek:seek
                   amplitudeScale:amplitudeScale
                  frequencyOffset:frequencyOffset
                    durationScale:durationScale
                      audioVolume:audioVolume
                       playbackId:id
                          onStart:^(double hostTime, double mediaRate) {
                            if (onStart != NULL)
                              onStart(id, hostTime, mediaRate);
                          }
                     onCompletion:^{
                       if (onCompletion != NULL)
                         onCompletion(id);
                     }];
}

// The clock of the playback starts: the host time clock, in seconds
double _iosHostTimeSeconds() {
  return CMTimeGetSeconds(CMClockGetTime(CMClockGetHostTimeClock()));
}

void _abortIOSPlayback(unsigned int id) {
  [HapticlabsUnityPlayer abortPlayback:id];
}

void _preloadIOSAHAP(const char *path, unsigned int id, CompletionCallback onLoaded) {
  [HapticlabsUnityPlayer preloadPath:[NSString stringWithUTF8String:path]
                            onLoaded:^{
                              if (onLoaded != NULL)
                                onLoaded(id);
                            }];
}

void _unloadIOSAHAP(const char *path) {
  [HapticlabsUnityPlayer unloadPath:[NSString stringWithUTF8String:path]];
}

void _unloadAllIOSAHAP() {
  [HapticlabsUnityPlayer unloadAll];
}

void _clearIOSHapticsCache() {
  [HapticlabsUnityPlayer clearCache];
}

// Reports the file's media paths one per line, and its duration in seconds, or -1 if it's infinite
void _getIOSAHAPMetadata(const char *path, unsigned int id, MetadataCallback onMetadata) {
  [HapticlabsUnityPlayer metadataOfPath:[NSString stringWithUTF8String:path]
      onMetadata:^(NSArray<NSString *> *mediaPaths, double durationSeconds, BOOL referencesAudio,
                   BOOL referencesVideo) {
        if (onMetadata != NULL) {
          NSString *joinedPaths = [mediaPaths componentsJoinedByString:@"\n"];
          onMetadata(id, true, [joinedPaths UTF8String], durationSeconds, referencesAudio,
                     referencesVideo);
        }
      }
      onNone:^{
        if (onMetadata != NULL)
          onMetadata(id, false, "", -1, false, false);
      }];
}

void _setIOSAHAPHapticsMuted(bool muted) {
  [HapticlabsUnityPlayer setHapticsMuted:muted];
}

bool _isIOSAHAPHapticsMuted() {
  return [HapticlabsUnityPlayer isHapticsMuted];
}

void _setIOSAHAPAudioMuted(bool muted) {
  [HapticlabsUnityPlayer setAudioMuted:muted];
}

bool _isIOSAHAPAudioMuted() {
  return [HapticlabsUnityPlayer isAudioMuted];
}
}
