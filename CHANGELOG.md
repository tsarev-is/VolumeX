# Changelog

All notable changes to this project are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), versions follow [Semantic Versioning](https://semver.org/).

## [1.0.2] — 2026-12-13

### Fixed

- Turning the boost on from the Quick Settings tile after a reboot no longer switches off the saved equalizer and bass.
- Android 14: the boost turned on from the tile no longer disappears after a while; the app opens when the system requires it.
- Android 16: “Back” with the preset list open closes the list instead of the app.
- Turning the sound off and on quickly no longer leaves the boost without its background service.
- Turning the boost off while it is still rising takes effect at once.
- The boost, equalizer and bass stay switched on when the effect is temporarily unavailable at start, and come back by themselves.
- The equalizer always shows the curve that is applied, and a preset chosen right after moving a band is kept.
- The volume and bass dials follow the finger around the arc and reach both ends; before, only movement to the left and right counted.
- Equalizer bands react to a touch anywhere in their column; a second finger no longer disturbs a dial or a band.
- The effect is set up again after another app took it over and gave it back.
- When another app holds the sound effects, the app says so instead of calling the device unsupported, and the tile stays clickable.
- The loudness warning also appears when the boost was first turned on from the tile.
- Diagnostics show the gain only while it is applied; hearing aids are recognised as an output on Android 12.

## [1.0.1] — 2026-10-17

### Changed

- The project is renamed to VolumeX: namespaces, assemblies, solution and the logcat tag (`adb logcat -s VolumeX`).
- New screenshots, including one with the Russian interface.

## [1.0.0] — 2026-10-12

First public release.

### Added

- Volume boost above the system maximum for every app, without root: 100–150%.
- Bass control from −9 to +9 dB.
- Equalizer with 5, 7 or 10 bands and a custom curve.
- Quick Settings tile to turn the boost on and off without opening the app.
- Keeps working in the background while other apps play.
- The boost, equalizer and bass are restored when the app is opened again, e.g. after a reboot.
- Diagnostics: current audio output, media volume, active effect and gain, system effects.
- Hearing and speaker warning when the boost is first switched on.
- English, Russian and German interface; on Android 13+ the language can be chosen per app.
- Light and dark theme following the system.

[1.0.2]: https://github.com/tsarev-is/VolumeX/releases/tag/v1.0.2
[1.0.1]: https://github.com/tsarev-is/VolumeX/releases/tag/v1.0.1
[1.0.0]: https://github.com/tsarev-is/VolumeX/releases/tag/v1.0.0
