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
  - Preloads an `.ahap` file for low-latency playback, and keeps it in memory until `UnloadAHAP` or `UnloadAllAHAP`. Calls `onLoaded` once the file is loaded. On iOS it also keeps Core Haptics players made for it, which playbacks with the options it was loaded with and the full audio volume start on. Core Haptics holds about 4 MB of media audio across the app: once that runs out, the players kept the longest are released first, and are made again when their file plays next. Preloading also starts the engine they play on, until it stops after about 2 minutes idle, so that the first playback needn't wait for it. For a file whose media audio Core Haptics plays, that uses the app's audio session, as playing does, which with the default category stops other apps' music.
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
- `AndroidHapticCapabilities GetAndroidCapabilities()`
    - Gets the haptic capabilities of the device, see [`AndroidHapticCapabilities`](#hapticlabsplayerandroidhapticcapabilities).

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
    - Mutes or unmutes haptic playback for .ahap files on iOS. Playbacks go on meanwhile, and the audio of their media plays on. While Core Haptics plays media audio, the haptics fade out, and back in, over about a second.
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
- `void Validate()` — Throws an `ArgumentOutOfRangeException` for a value outside of its range. The play methods call it.

## `Hapticlabs.Player.HapticVideoPlayer`

A component that plays the video of the `VideoPlayer` beside it, and a haptic file along with it, with the audio of the media the file links: once, or on repeat with `Loop`. The haptic playback sets the time: it starts once the video is prepared, from the start, and the video follows it, from where it is and at the rate `DurationScale` plays the media's audio. Pausing stops the haptics, the audio and the video where they are, and they go on from there together. At the end, the video goes back to its start. Without a haptic file for the platform the app runs on, and in the Editor, the video plays by itself, still muted, and pausing, resuming, `Loop` and `Ended` work the same.

Set its fields in the Inspector, or from a script:

- `string AndroidHapticsPath`, `string IOSHapticsPath` — The haptic file for each platform, as `Play` takes them: an `.ahap` file, or on Android an `.xml` file. Empty plays the video by itself. Another file, or one added to a video that plays, starts where the video is, and without one the video plays on from where it is. On Android, a file of another format logs an error and plays the video by itself.
- `bool PlayOnEnable = true` — Whether it plays once enabled and the video is prepared.
- `bool Loop = false` — Whether the haptics and the video play on repeat. Each round lasts until both the haptic file and the video ended, so the longer of the two sets its length, and then both start again from their beginning. Without haptics, the video repeats. A change while it plays goes on from where it is.
- `PlaybackOptions Options` — How the haptic file plays, other than `Seek`, which doesn't apply. A change while it plays, also of their fields, restarts it from where it is. Setting options outside of their ranges throws an `ArgumentOutOfRangeException`.
- `void Play()`, `void Pause()` — Plays the haptics and the video from where they are, once the video is prepared, or stops them there.
- `bool IsPlaying` — Whether the haptics, or without them the video, play.
- `event Action Ended` — Called once the haptic file, or without one the video, played to its end, which a `Loop` never does. The video is back at its start then, and `Play()` plays it again.

Another video, set on the `VideoPlayer`, joins the haptics where they are once it's prepared; along with another haptic file in the same frame, or without haptics, it starts from the beginning. Changes apply in the next frame. Set the video and where it renders on the `VideoPlayer` before this component is added or enabled, so that it shows the first frame. The video's audio doesn't play: link the video in the haptic file, so that the file plays its audio along with the haptics. Preload the haptic file to start without delay, and with `Loop`, so that each round doesn't load it before it starts. Disabling the component stops its playback.

```csharp
var videoPlayer = gameObject.AddComponent<VideoPlayer>();
videoPlayer.url = Application.streamingAssetsPath + "/Video/sintel.mp4";
var hapticVideo = gameObject.AddComponent<HapticVideoPlayer>();
var ahap = HapticlabsService.StreamingAssetsPath("Video/sintel.ahap");
hapticVideo.AndroidHapticsPath = ahap;
hapticVideo.IOSHapticsPath = ahap;
hapticVideo.Loop = true;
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

## `Hapticlabs.Player.AndroidHapticCapabilities`

The haptic capabilities of the Android device the app runs on, from `GetAndroidCapabilities`. The fields that the device doesn't report are `null`, and those of the frequency profile and the envelope effects are `null` before Android 16.

- `int HapticSupportLevel` — The device's haptic support level, from 0 to 4, which sets how files play.
- `bool AreOnOffHapticsSupported`, `bool AreAmplitudeControlHapticsSupported`, `bool AreAudioCoupledHapticsSupported`, `bool AreEnvelopeHapticsSupported` — Whether the device vibrates on and off, at different amplitudes, along with audio, and with envelope effects of amplitude and frequency curves.
- `bool AreVendorHapticsSupported`, `int? VendorHapticsVersion` — Whether the OS has a vendor haptics engine, such as Xiaomi's for IEEE 2861.3, and the version of the format it plays.
- `float? ResonanceFrequency`, `float? QFactor` — The resonance frequency of the vibrator in Hz, and its Q factor.
- `float? MinFrequency`, `float? MaxFrequency`, `float? MaxAcceleration`, `Dictionary<int, float> FrequencyResponse` — The frequencies the vibrator plays, in Hz, the highest acceleration it reaches, in g, and the acceleration it reaches by frequency.
- `long? EnvelopeControlPointMinDurationMillis`, `long? EnvelopeControlPointMaxDurationMillis`, `long? EnvelopeMaxDurationMillis`, `int? EnvelopeMaxControlPointCount` — The limits of envelope effects: the durations of a control point and of an envelope, in milliseconds, and how many control points it has.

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
