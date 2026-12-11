# Changelog

All notable changes to this project will be documented in this file.

## [0.3.1] - 2026-12-11

- Buttons sample: the Button haptic has a new sound of our own, `Button.wav`, which `iOSSamples/Button.ahap` links and `AndroidSamples/Button.hac` contains. If you copied the sample's files into `Assets/StreamingAssets`, copy them again and delete `4bab56049a1248eeac8397f6c3f850e9short.wav`

## [0.3.0] - 2026-12-07

- AHAP files play on Android too, through `PlayAHAP`, with the AHAP files their description lists and the audio files they reference. Vibration XML files play on Android through `PlayAndroidXML`. Both platforms play through the haptics engine (HapticlabsIO/android-haptics-engine and swift-haptics-engine), which mixes the files playing together and caches what it renders
- `PlaybackOptions` seek into a file and scale its haptics: `Seek`, `AmplitudeScale`, `FrequencyOffset`, `DurationScale`, `AudioVolume`, and on Android `HapticSupportLevel` and `AccuratePulses`. The play methods return a `HapticPlayback`, which `Abort()` stops
- `PreloadAHAP`, `UnloadAHAP`, `UnloadAllAHAP`, `GetAHAPMetadata` and their `AndroidXML` counterparts load files and tell what they play; `ClearHapticsCache` deletes what the engine rendered. `Play` takes the options and routes `androidPath` by its extension, and `PreloadHaptics`, `UnloadHaptics`, `UnloadAllHaptics` and `GetHapticsMetadata` go with it. The `Custom` component preloads its files on both platforms
- On iOS, `PreloadAHAP` also keeps the Core Haptics players it makes, releasing those kept the longest once their audio exceeds what Core Haptics holds, and starts their engine, so that the first playback starts in a few milliseconds
- `GetAndroidCapabilities` tells the haptic capabilities of the Android device: its haptic support level, which effects it plays, its vendor haptics engine, its vibrator's resonance and frequency response, and the limits of its envelope effects
- Callbacks are called on Unity's main thread
- `HapticVideoPlayer` plays the video of the `VideoPlayer` beside it and a haptic file along with it in sync, the video following the haptics. `Play()` and `Pause()` stop and resume both where they are, `Loop` plays them on repeat, as long as the longer of the two lasts, and `Ended` tells when they ended. Without a haptic file, the video plays by itself. The package depends on Unity's built-in video module for it
- HAC and HLA files are deprecated, along with `PlayAndroid`, `PlayHAC`, `PlayHLA`, `PreloadAndroid` and `Unload`: export AHAP or vibration XML files from Hapticlabs Studio instead. They and OGG files keep playing as before
- iOS compiles the sources of HapticlabsPlayer 0.3.0 and HapticsEngine 0.1.0 into `UnityFramework`; Android adds the `io.hapticlabs:ahapplayer` and `io.hapticlabs:xmlplayer` libraries, and a Java helper that calls them on the main thread
- `HapticlabsService.StreamingAssetsPath` gives the path a file of `Assets/StreamingAssets` plays from on the platform the app runs on
- Buttons sample: "All features" opens a button for every feature of the service, and `AndroidSamples/envelope.xml` and `heartbeat.xml` vibration XML files come with it; the AHAP files play on Android too. Its Video section plays `Video/sintel.ahap` with the video it links

## [0.2.0] - 2026-12-01

- Update the iOS dependency to HapticlabsPlayer 0.2.2: patterns play on the advanced player, so the parameter curves of Hapticlabs Studio's exports keep applying on newer iPhones
- Update the Android library to version 1.0.0. Android builds must now target API level 36 or later
- Buttons sample: the warning to check the README no longer blocks the Custom Haptics button, and disappears once a path for the running platform is set
- Add the missing `LICENSE.meta`, which Unity warned about for every project that installs the package from git
- Buttons sample: list the packages its scene needs in its README
- Ship HapticlabsPlayer's source in `Plugins/iOS` instead of requiring its pod, which can't get new versions since CocoaPods trunk went read-only. iOS builds no longer need CocoaPods, and the package now needs Unity 2019.3 or later

## [0.1.2] - 2026-02-04

- Update the Android library to version 0.6.3

## [0.1.1] - 2026-01-23

- Add LICENSE

## [0.1.0] - 2026-01-23

### Added

- Initial release of Hapticlabs Player for Unity.
- Cross-platform haptic playback for Android (.hac) and iOS (.ahap).
- `HapticlabsService` singleton for managing haptic playback.
- `Custom` MonoBehaviour for triggering custom haptic files.
- `BuiltIn` MonoBehaviour for triggering built-in haptic effects.
- Sample scene demonstrating button-triggered haptics.
- Documentation and API reference.
