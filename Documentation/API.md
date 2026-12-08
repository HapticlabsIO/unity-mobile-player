# Hapticlabs Player API Documentation

## Overview

This document describes the main public classes and methods provided by the Hapticlabs Player Unity package.

Files play through the haptics engine, which mixes the haptics of the files playing together, plays the audio of the media they reference, and caches what it renders on disk: AHAP files on Android and iOS, vibration XML files on Android. The deprecated HAC and HLA formats and OGG files play on Android as before.

Paths are relative to Android's `assets/` directory on Android, and to the app's main bundle on iOS. For files in Unity's `Assets/StreamingAssets`, use the relative path on Android (e.g. `AndroidSamples/envelope.xml`), and add the prefix `Data/Raw/` on iOS (e.g. `Data/Raw/iOSSamples/Button.ahap`).

---

## `Hapticlabs.Player.HapticlabsService`

Singleton service for managing haptic playback. Callbacks are called on Unity's main thread.

### Properties

- `Instance` — Singleton instance.

### Delegates

- `public delegate void CompletionCallback();`
    - Called when haptic playback completes or is aborted, or when a file is loaded.
- `public delegate void FailureCallback(string errorMessage);`
    - Called when a deprecated format fails to play, providing an error message.
- `public delegate void MetadataCallback(HapticMetadata metadata);`
    - Called with what a file plays, or `null` if it can't be read.

### Cross-Platform (Android and iOS) Methods

- `HapticPlayback Play(string androidPath, string iosPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)`
  - Plays a haptic pattern from the given paths for Android and iOS, with the default options. On Android, the file plays by its extension: `.ahap` and `.xml` files like `PlayAHAP` and `PlayAndroidXML`, the deprecated `.hac`, `.hla` and `.ogg` files or a directory of them like `PlayHAC`, `PlayHLA` and `PlayOGG`, without aborting. Calls `onCompletion` once the playback is complete or aborted, or `onFailure` if a deprecated format fails to play. Returns the playback, to abort it.
- `HapticPlayback Play(string androidPath, string iosPath, PlaybackOptions options, CompletionCallback onCompletion = null, FailureCallback onFailure = null)`
  - The same with `PlaybackOptions`, which apply to the haptics engine's formats.
- `void PreloadHaptics(string androidPath, string iosPath, int hapticSupportLevel = -1, CompletionCallback onLoaded = null)`
  - Preloads the file that `Play` plays on the current platform, so that it plays with low latency, like `PreloadAHAP` and `PreloadAndroidXML`. On Android, an `.ogg` file preloads like `PreloadOGG`, and a `.hac` file or a directory like `PreloadAndroid`.
- `void UnloadHaptics(string androidPath, string iosPath, int hapticSupportLevel = -1)`
  - Unloads the file that `PreloadHaptics` preloaded on the current platform.
- `void UnloadAllHaptics()`
  - Unloads all AHAP and vibration XML files that were preloaded. The deprecated formats and OGG files stay loaded, see `UnloadAll`.
- `void GetHapticsMetadata(string androidPath, string iosPath, MetadataCallback onMetadata)`
  - Gets what the file that `Play` plays on the current platform plays, or `null` if it can't be read, or is of one of the deprecated formats, an `.ogg` file or a directory.
- `HapticPlayback PlayAHAP(string path, PlaybackOptions options = null, CompletionCallback onCompletion = null)`
  - Plays an `.ahap` file, together with the `.ahap` files its description lists and the audio files it references. Plays right away if the file is preloaded. Returns the playback, to abort it.
- `void PreloadAHAP(string path, int hapticSupportLevel = -1, CompletionCallback onLoaded = null)`
  - Preloads an `.ahap` file for low-latency playback, and keeps it in memory until `UnloadAHAP` or `UnloadAllAHAP`. Calls `onLoaded` once the file is loaded.
- `void UnloadAHAP(string path, int hapticSupportLevel = -1)`
  - Unloads an `.ahap` file preloaded with `PreloadAHAP`, with the level it was preloaded with.
- `void UnloadAllAHAP()`
  - Unloads all `.ahap` files preloaded with `PreloadAHAP`.
- `void GetAHAPMetadata(string path, MetadataCallback onMetadata)`
  - Gets what an `.ahap` file plays.
- `void ClearHapticsCache()`
  - Deletes the files rendered for `.ahap` and vibration XML files from disk, such as the audio extracted from their media. They are rendered again when the files play or preload next.
- `void PlayBuiltIn(AndroidBuiltInEffect androidEffect, IOSBuiltInEffect iosEffect)`
  - Plays a built-in haptic effect.

### Android only Methods

These are only compiled for Android builds, so wrap calls in `#if UNITY_ANDROID && !UNITY_EDITOR`.

- `HapticPlayback PlayAndroidXML(string path, PlaybackOptions options = null, CompletionCallback onCompletion = null)`
    - Plays a vibration XML file, together with the media it links in an `hl_media` comment. Both of Android's root tags play, `vibration-effect` and `hapticPattern`. Repeating effects play until the playback is aborted.
- `void PreloadAndroidXML(string path, int hapticSupportLevel = -1, CompletionCallback onLoaded = null)`
    - Preloads a vibration XML file for low-latency playback, and keeps it in memory until `UnloadAndroidXML` or `UnloadAllAndroidXML`.
- `void UnloadAndroidXML(string path, int hapticSupportLevel = -1)`
    - Unloads a vibration XML file preloaded with `PreloadAndroidXML`.
- `void UnloadAllAndroidXML()`
    - Unloads all vibration XML files preloaded with `PreloadAndroidXML`.
- `void GetAndroidXMLMetadata(string path, MetadataCallback onMetadata)`
    - Gets what a vibration XML file plays. The metadata of a file with repeating effects has no duration.
- `void PlayPredefinedAndroidEffect(AndroidBuiltInEffect effect)`
    - Plays a built-in Android haptic effect.
- `void PlayOGG(string oggPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)`
    - Plays an .ogg file on Android. Calls onCompletion once playback has completed, or onFailure if something went wrong.
- `void PreloadOGG(string oggPath)`
    - Preloads an .ogg file for Android for lower latency playback.
- `void UnloadOGG(string oggPath)`
    - Unloads a specific .ogg file from memory.
- `void UnloadAll()`
    - Unloads all preloaded .hac files, directories and .ogg files from memory. AHAP and vibration XML files stay loaded, see `UnloadAllHaptics`.

#### Deprecated

[HAC](https://docs.hapticlabs.io/mobile/hacfiles/) and [HLA](https://docs.hapticlabs.io/mobile/hlafiles/) files are deprecated: export AHAP or vibration XML files from Hapticlabs Studio instead, and play them with `PlayAHAP` or `PlayAndroidXML`. These keep working for the time being, and warn when compiled:

- `void PlayAndroid(string hacPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)`
    - Plays a .hac file, or a directory of .hla and .ogg files, on Android.
- `void PlayHAC(string hacPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)`
    - Plays a .hac file on Android.
- `void PlayHLA(string hlaPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)`
    - Plays a .hla file on Android.
- `void PreloadAndroid(string hacPath)`
    - Preloads a .hac file, or a directory, for lower latency playback.
- `void Unload(string directoryOrHacPath)`
    - Unloads a specific .hac file or directory from memory.

### iOS only Methods

These are only compiled for iOS builds, so wrap calls in `#if UNITY_IOS && !UNITY_EDITOR`.

- `void SetAHAPHapticsMuted(bool muted)`
    - Mutes or unmutes haptic playback for .ahap files on iOS. Playbacks go on meanwhile, and the audio of their media plays on.
- `bool IsAHAPHapticsMuted()`
    - Returns whether haptic playback is muted for .ahap files on iOS.
- `void SetAHAPAudioMuted(bool muted)`
    - Mutes or unmutes audio playback for .ahap files on iOS. Playbacks go on meanwhile, and their haptics play on.
- `bool IsAHAPAudioMuted()`
    - Returns whether audio playback is muted for .ahap files on iOS.
- `void PlayPredefinedIOSEffect(IOSBuiltInEffect effect)`
    - Plays a built-in iOS haptic effect.

### Static Methods

- `string AndroidFormatOf(string path)`
    - The format the haptics engine plays a file as on Android, by its extension: `"ahap"` or `"xml"`, or `null` for the deprecated formats, OGG files and directories.
- `string StreamingAssetsPath(string streamingAssetsPath)`
    - The path the service plays a file of `Assets/StreamingAssets` from on the platform the app runs on: under `Data/Raw` in the iOS app's main bundle, unchanged in the Android app's assets.

---

## `Hapticlabs.Player.PlaybackOptions`

How a file plays. The scales and the offset change the haptics, and `DurationScale` stretches the audio of the file's media along with them. All fields have defaults:

- `int HapticSupportLevel = -1` — The playback method to load for on Android, as a haptic support level from 0 to 4, such as 3 to always play OGGs. -1 for the device's level.
- `double Seek = 0` — Where to start playing, in seconds after the start, in the playback's time, where `DurationScale` stretched the haptics and the audio. Haptics and audio that started before then play from there on, except transients, which can't start part-way through. 0 or more.
- `double AmplitudeScale = 1` — What to multiply the intensity of the haptics with, up to full scale. 0 or more.
- `double FrequencyOffset = 0` — What to add to the sharpness of the haptics, from -1 to 1. It stays from 0 to 1.
- `double DurationScale = 1` — What to multiply the durations of the haptics with, such as 2 to play them half as fast. More than 0. Transients stay transients. Stretches the media's audio too, by 0.5 to 2.
- `bool AccuratePulses = false` — Whether pulses play as the device's primitives on Android's haptic support levels 1, 2 and 4, which is crisper, but silences the other haptics around each pulse for about a tenth of a second.
- `double AudioVolume = 1` — The volume of the media's audio, from 0 for silence to 1 for the volume the file sets.
- `bool PlaysVideo = false` — Whether the enabled `HapticVideoPlayer`s play along with the playback, in sync with its haptics and audio, until it ends.
- `void Validate()` — Throws an `ArgumentOutOfRangeException` for a value outside of its range. The play methods call it.

## `Hapticlabs.Player.HapticVideoPlayer`

A component that plays the video of the `VideoPlayer` beside it along with the playbacks started with `PlaysVideo`, while it's enabled: from where the playback is, at the rate `DurationScale` plays the media's audio, until the playback ends. Then it goes back to the start. Enabled while such a playback plays, it joins it from where it is.

Set the video and where it renders on the `VideoPlayer` before this component is added or enabled, so that it shows the first frame. The video's audio doesn't play: link the video in the haptic file, so that the file plays its audio along with the haptics.

```csharp
var videoPlayer = gameObject.AddComponent<VideoPlayer>();
videoPlayer.url = Application.streamingAssetsPath + "/Video/sintel.mp4";
gameObject.AddComponent<HapticVideoPlayer>();

HapticlabsService.Instance.PlayAHAP(
    HapticlabsService.StreamingAssetsPath("Video/sintel.ahap"), new PlaybackOptions { PlaysVideo = true });
```

## `Hapticlabs.Player.HapticPlayback`

A playback of a haptic file, which completes when it's complete or aborted.

- `bool IsComplete` — Whether the playback is complete or aborted.
- `void Abort()` — Aborts the playback, which completes it. Does nothing once it's complete, or for the deprecated formats.

## `Hapticlabs.Player.HapticMetadata`

What a haptic file plays.

- `string[] MediaPaths` — The media the file links to, each as an http(s) URL, an absolute path in the filesystem or a path in the app's assets (Android) or main bundle (iOS). Empty if it links none.
- `TimeSpan? Duration` — How long the file plays: until both its haptics and its media end. `null` if its haptics repeat forever.
- `bool ReferencesAudio` — Whether any of the media has audio.
- `bool ReferencesVideo` — Whether any of the media has video.

## Example

```csharp
using Hapticlabs.Player;

// Half as fast and softer, stopped after a second
var playback = HapticlabsService.Instance.PlayAHAP(
    "Data/Raw/iOSSamples/CatPurring.ahap",
    new PlaybackOptions { DurationScale = 2, AmplitudeScale = 0.5 },
    () => Debug.Log("Done"));
StartCoroutine(AbortAfter(playback, 1f));

HapticlabsService.Instance.GetAHAPMetadata("Data/Raw/iOSSamples/CatPurring.ahap",
    metadata => Debug.Log(metadata == null ? "Can't be read" : $"Lasts {metadata.Duration}"));
```

For more details, see the [Custom](./Custom.md) and [BuiltIn](./BuiltIn.md) components, or visit [hapticlabs.io/mobile](https://hapticlabs.io/mobile).
