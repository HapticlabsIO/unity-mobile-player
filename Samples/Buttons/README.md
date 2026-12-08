# Buttons Sample

This sample demonstrates how to use the Hapticlabs Player package to trigger haptic feedback in your Unity mobile project using button interactions.

## What the Sample Does

- Shows two interactive UI buttons.
- Each button triggers haptic feedback using the Hapticlabs Player runtime scripts.
  - One button uses Built-In haptic effects. One effect can be chosen for each iOS and Android.
  - The other button uses Custom haptic effects. An .ahap or vibration .xml file for Android and an .ahap file for iOS can be chosen from the Assets/StreamingAssets folder.
- "All features" at the top opens a button for every feature of `HapticlabsService` (`Scripts/FeatureDemo.cs`): playback options, aborting, preloading, metadata, the cache, mutes, built-in effects, video in sync with the haptics, vibration XML and the deprecated formats. They play the sample's files, so copy them first (see below).

## Requirements

The sample scene uses packages that the Hapticlabs Player package itself doesn't depend on. Your project needs:

- **Unity UI** (`com.unity.ugui`): the canvas, buttons and texts. Without it the scene is empty.
- **Input System** (`com.unity.inputsystem`): the scene's `EventSystem` uses its `InputSystemUIInputModule`. In Project Settings > Player > Other Settings, set Active Input Handling to "Input System Package (New)" or "Both".
- **Universal RP** (`com.unity.render-pipelines.universal`), optional: the scene's camera and 2D light are components of its 2D renderer. Without it Unity logs two missing-script warnings for them, and the buttons still work.

## Setup Instructions

Custom haptics are file-based. For Android and iOS to be able to play back these files, they need to be present on the mobile device. In Unity, the Assets/StreamingAssets folder is packaged with the application. This package searches this folder for custom haptic files.

### 1. Copy StreamingAssets

The custom haptics sample requires custom haptic files to be present in your project's `Assets/StreamingAssets` directory.

- After importing the sample, locate the `Assets/Samples/HapticlabsPlayer/<version>/Buttons/Assets/StreamingAssets` folder in your project.
- If `Assets/StreamingAssets` does not exist in your project, create it.
- Manually copy all files and folders from `Assets/Samples/HapticlabsPlayer/<version>/Buttons/Assets/StreamingAssets` to your project's `Assets/StreamingAssets` directory.

### 2. Reference StreamingAssets in Scripts

- In the sample scene, button scripts reference custom haptic files by their relative path within `Assets/StreamingAssets`.
- When you first import the sample, the Custom Haptics button does not reference any haptic files (so it won't create any haptics), and a warning points here. Select `AndroidSamples/envelope.xml` or `iOSSamples/Button.ahap` for Android, and `iOSSamples/Button.ahap` for iOS. The warning disappears once the path for the platform the app runs on is set.
- Feel free to try out the other provided haptic files. Once you are ready to create your own custom haptic effects, visit [https://www.hapticlabs.io/mobile](https://www.hapticlabs.io/mobile).

## Build Settings

- To run this sample on your device, add the sample scene to your project's Build Settings and set it as the first scene.

## Learn More

For more information and advanced usage, visit [hapticlabs.io/mobile](https://www.hapticlabs.io/mobile).

---

Enjoy exploring haptic feedback with Hapticlabs Player!
