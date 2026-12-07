# Release Gate — Simorgh Dominion

**Updated:** 2026-12-07  
**Working branch:** `agent/unity-readiness-fixes`  
**Unity:** 6000.0.28f1  
**Scope:** Offline Android gameplay only. Cafe Bazaar IAP is explicitly deferred.

This document distinguishes source code and static checks from assets that still require an actual Unity Editor, Unity Test Runner or Android device.

## Implemented in the repository

| Area | Current repository state |
|---|---|
| Gameplay core | Economy, buildings, save/load, offline catch-up, army, heroes, campaign/battle resolution, missions, achievements and tutorial logic are present |
| First install | Save schema v4 adds an initialization flag; a fresh valid install seeds configured resources and a level-1 keep while preserving existing progress |
| Gameplay UI | Runtime UGUI adapter creates kingdom, army, heroes, campaign, missions, achievements, settings, tutorial and reward panels, and binds controller actions |
| Gameplay constraints | Army training checks barracks slots; new hero recruitment checks hero-shrine capacity |
| Persian text | RTLTMPro v4.0.0 is pinned and used by game, launcher and deferred-shop text; the scene builders look for a Persian SDF font asset |
| Shop / IAP phase | Offline Persian notice scene; billing source and billing tests are guarded by `SIMORGH_BAZAAR_IAP`; no purchase flow is active by default |
| Unity setup | Package manifest, runtime/test assembly definitions, art importer, scene/prefab builders and Android build configurator are committed |
| Art | 27 PNG files are in the repository; importer configures compressed Sprite settings |

## Required Unity work before a release build

1. Open in Unity **6000.0.28f1** and allow Package Manager to resolve dependencies.
2. Create `Assets/Fonts/PersianFallback SDF.asset` as described in `Assets/Fonts/README.md`.
3. Run:
   - `Simorgh Dominion ▸ Build Game Prefabs`
   - `Simorgh Dominion ▸ Build Game Scene`
   - `Simorgh Dominion ▸ Build Launcher Scenes`
   - `Simorgh Dominion ▸ Build Shop Scene (Purchases Deferred)`
   - `Simorgh Dominion ▸ Configure Android Build (IAP Deferred)`
4. Resolve all Unity Console compile/import errors and inspect all generated scenes/prefabs.
5. Run the default **49 non-IAP EditMode tests** in Unity Test Runner.
6. Build a debug APK and test fresh install, save/restart, offline progression, navigation, gameplay, Persian rendering, touch interaction and performance on a real Android device.

## Explicitly not complete / not verified

- No `.unity` scene files, `.prefab` files or Unity-generated `.meta` files have been produced in this repository yet. The builder scripts exist but must run inside Unity.
- Unity C# compilation has not been run here.
- The 49 default EditMode tests are authored but have not been executed in Unity.
- No APK or AAB has been created; no Android device test has been performed.
- The expected Persian SDF font asset is not committed; RTLTMPro is wired but the final glyph atlas and rendered output must be verified.
- Only 27 art PNGs exist. Sengir and Mina still share the Simorgh portrait. Interface, visual effects and additional environment artwork are incomplete.
- Audio preferences persist, but actual music and sound-effect assets/playback are not implemented.
- The 39 billing/store tests and Poolakey integration are intentionally excluded from this release phase.

## Android build settings

The configurator prepares portrait orientation, Android minimum API 26, target API 35, ARM64 and IL2CPP for Unity 6000.0.28f1. A unique Android Application Identifier must still be supplied in Player Settings. The configurator does not create an APK.

## Decision

**Not release-ready.** The repository now has more complete runtime UI wiring and a defined Android setup path, but the Unity import/compile, generated scenes and prefabs, test execution, art completion, font verification and device/APK gates remain open.
