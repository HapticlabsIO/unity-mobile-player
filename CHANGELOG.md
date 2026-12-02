# Changelog

All notable changes to this project will be documented in this file.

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
