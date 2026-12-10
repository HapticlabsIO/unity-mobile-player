import Foundation

/// What `HapticlabsBridge.mm` calls for `HapticlabsPlayer.shared`, whose API is Swift-only: `@objc`
/// functions, called from Unity's thread, which is the main thread the player is called from.
@objc(HapticlabsUnityPlayer)
public final class HapticlabsUnityPlayer: NSObject {
  /// What aborts the playbacks in progress, by the ids the C# side gave them
  private static var playbacks: [Int: @MainActor () -> Void] = [:]

  /// Plays an AHAP file, tells `onStart` the host time at which the playback started, in seconds,
  /// and how fast its media plays, and calls `onCompletion` once the playback completes or is
  /// aborted with `abortPlayback`. A file that can't be played completes at once.
  @objc(playPath:seek:amplitudeScale:frequencyOffset:durationScale:audioVolume:playbackId:onStart:onCompletion:)
  public static func play(
    path: String, seek: Double, amplitudeScale: Double, frequencyOffset: Double,
    durationScale: Double, audioVolume: Double, playbackId: Int,
    onStart: @escaping (Double, Double) -> Void, onCompletion: @escaping () -> Void
  ) {
    MainActor.assumeIsolated {
      // Registered before playing, so that a playback that completes at once unregisters itself
      playbacks[playbackId] = {}
      let abort = HapticlabsPlayer.shared.play(
        path: path, seek: seek, amplitudeScale: amplitudeScale, frequencyOffset: frequencyOffset,
        durationScale: durationScale, audioVolume: audioVolume,
        onStart: { start in onStart(start.hostTime, start.mediaRate) }
      ) {
        playbacks[playbackId] = nil
        onCompletion()
      }
      if playbacks[playbackId] != nil {
        playbacks[playbackId] = abort
      }
    }
  }

  @objc(abortPlayback:)
  public static func abortPlayback(_ playbackId: Int) {
    MainActor.assumeIsolated {
      playbacks[playbackId]?()
    }
  }

  /// Preloads an AHAP file, and calls `onLoaded` once it's loaded.
  @objc(preloadPath:onLoaded:)
  public static func preload(path: String, onLoaded: @escaping () -> Void) {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.preload(path: path, completion: onLoaded)
    }
  }

  @objc(unloadPath:)
  public static func unload(path: String) {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.unload(path: path)
    }
  }

  @objc(unloadAll)
  public static func unloadAll() {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.unloadAll()
    }
  }

  @objc(clearCache)
  public static func clearCache() {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.clearCache()
    }
  }

  /// Reads what an AHAP file plays: `onMetadata` gets its media paths, its duration in seconds, or
  /// -1 if it's infinite, and whether its media has audio or video. `onNone` is called if the
  /// file can't be read.
  @objc(metadataOfPath:onMetadata:onNone:)
  public static func metadata(
    ofPath path: String,
    onMetadata: @escaping ([String], Double, Bool, Bool) -> Void,
    onNone: @escaping () -> Void
  ) {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.getMetadata(path: path) { metadata in
        guard let metadata else {
          onNone()
          return
        }
        onMetadata(
          metadata.mediaPaths, metadata.duration.isFinite ? metadata.duration : -1,
          metadata.referencesAudio, metadata.referencesVideo)
      }
    }
  }

  @objc(setHapticsMuted:)
  public static func setHapticsMuted(_ muted: Bool) {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.isHapticsMuted = muted
    }
  }

  @objc(isHapticsMuted)
  public static func isHapticsMuted() -> Bool {
    MainActor.assumeIsolated {
      let muted: Bool = HapticlabsPlayer.shared.isHapticsMuted
      return muted
    }
  }

  @objc(setAudioMuted:)
  public static func setAudioMuted(_ muted: Bool) {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.isAudioMuted = muted
    }
  }

  @objc(isAudioMuted)
  public static func isAudioMuted() -> Bool {
    MainActor.assumeIsolated {
      let muted: Bool = HapticlabsPlayer.shared.isAudioMuted
      return muted
    }
  }

  @objc(playPredefinedVibration:)
  public static func playPredefinedVibration(_ name: String) {
    MainActor.assumeIsolated {
      HapticlabsPlayer.shared.playPredefinedIOSVibration(name)
    }
  }
}
