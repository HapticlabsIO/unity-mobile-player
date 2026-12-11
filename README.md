# Hapticlabs Player for Unity

Play one `.ahap` file on iOS and Android, in sync with its audio and with video. Hapticlabs Player is a Unity package for custom haptics in mobile games and apps, triggered from your scripts or from components you add to GameObjects. Design the haptics in [Hapticlabs Studio](https://www.hapticlabs.io/mobile), or bring `.ahap` files you already have.

## Features

- Simple API for triggering haptics
- Plays AHAP files on Android and iOS, with the audio they reference, and vibration XML files on Android
- Seeks into files, scales their haptics, aborts playbacks, preloads files and reads what they play
- Plays videos in sync with the haptics, through Unity's `VideoPlayer` and the `HapticVideoPlayer` component, which pauses them and plays them on repeat
- Editor and runtime integration
- Sample scenes for quick start

## Installation

The package is on [OpenUPM](https://openupm.com/packages/io.hapticlabs.unityplayer/). With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html), run this in your project's folder:

```sh
openupm add io.hapticlabs.unityplayer
```

Or add the registry by hand:

1. In **Edit > Project Settings > Package Manager**, add a scoped registry with the name `package.openupm.com`, the URL `https://package.openupm.com` and the scopes `io.hapticlabs.unityplayer` and `com.google.external-dependency-manager`.
2. In **Window > Package Manager**, choose **My Registries**, select **Hapticlabs Player** and click **Install**.

Adding the package by its git URL fails: it depends on Google's External Dependency Manager, which adds the Android libraries to your build and is on OpenUPM, not on Unity's own registry.

The package needs Unity 2019.3 or later, and Android builds have to target API level 36 or later.

## Usage

0. [Optional, but recommended] Create custom haptic files with [Hapticlabs Studio](https://www.hapticlabs.io/mobile).
1. Add the provided scripts (e.g., `Custom`, `BuiltIn`) to your GameObjects.
2. Add your custom haptic files to `Assets/StreamingAssets`: `.ahap` files for both platforms, `.xml` files for Android.
3. Reference your custom haptic files by their relative path in `Assets/StreamingAssets`.
4. Use the scripts' `TriggerHaptics` methods to play the haptics.

### Advanced

You can directly interface with the `HapticlabsService` API for full control: playback options, aborting, preloading and metadata. See
[API documentation](Documentation/API.md).

## Samples

- Import sample scenes from the Package Manager window under the Hapticlabs Player package.
- Follow the instructions in each sample's README for setup (including copying StreamingAssets if required).
- The Buttons sample's `sintel.mp4` is 0:25 to 0:31 of the [Sintel trailer](https://durian.blender.org/), © copyright Blender Foundation | durian.blender.org, licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). It's scaled down to 640×360 and faded in and out.

## Documentation

- See the [Documentation](Documentation/) folder for API details and advanced usage.
- Visit [docs.hapticlabs.io](https://docs.hapticlabs.io/mobile/unity/) for the guide to exporting haptics from Hapticlabs Studio and playing them in Unity.

## Support

For help and feedback, visit [hapticlabs.io/mobile](https://hapticlabs.io/mobile) or contact support via the website.

---

Enjoy building with Hapticlabs Player!
