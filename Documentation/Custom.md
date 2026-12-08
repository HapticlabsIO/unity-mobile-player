# Custom Component

The `Custom` MonoBehaviour allows you to trigger custom haptic feedback patterns in your Unity project using the Hapticlabs Player package.

## Overview

Attach this component to a GameObject to reference and play haptic files for Android and iOS platforms. It preloads the files when it awakes, so that they play with low latency.

## Inspector Fields

- **androidPath**: Path to the Android haptic file within `Assets/StreamingAssets`: an `.ahap` or vibration `.xml` file exported from Hapticlabs Studio (e.g., `AndroidSamples/envelope.xml`), or a deprecated `.hac` file.
- **iosPath**: Path to the iOS `.ahap` file within `Assets/StreamingAssets` (e.g., `iOSSamples/Button.ahap`).

The same `.ahap` file can serve both platforms.

## Usage

1. Add the `Custom` component to a GameObject in your scene.
2. Set the `androidPath` and `iosPath` fields to the relative paths of your haptic files in `Assets/StreamingAssets`.
3. Call `TriggerHaptics()` (e.g., from a button click) to play the haptic feedback.

## Example

```csharp
using Hapticlabs.Player;

public class MyButton : MonoBehaviour
{
    public HapticlabsCustom hapticCustom;

    public void OnButtonPressed()
    {
        hapticCustom.TriggerHaptics();
    }
}
```

## Notes

- Ensure the referenced haptic files are present in `Assets/StreamingAssets`.
- The component validates paths and warns if files are missing or invalid.
- For playback options, aborting and metadata, call `HapticlabsService` directly.

For more details, see the main [API documentation](./API.md) or visit [hapticlabs.io/mobile](https://hapticlabs.io/mobile).
