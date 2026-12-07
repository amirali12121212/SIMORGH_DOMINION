# TEST REPORT — SIMORGH DOMINION

**Updated:** 2026-12-07  
**Working branch:** `agent/finalize-build-readiness`  
**Unity target:** 6000.0.28f1  
**Scope:** Offline gameplay phase; in-app purchases deferred.

## 1. Automated GitHub validation

Latest confirmed successful static workflow run used during this report:

- Run: https://github.com/amirali12121212/SIMORGH_DOMINION/actions/runs/47813005060
- Job: `validate-game-content`
- Result: **SUCCESS**

Completed workflow steps:
- Validate Unity project structure and wiring
- Check art pack manifest
- Validate store catalogue
- Validate game content packs
- Validate content pack manifest
- Validate documentation file presence

These are repository/static checks only. They do **not** invoke the Unity Editor, compile C#, run Unity Test Runner, generate scenes/prefabs or produce an APK.

## 2. Authored Unity EditMode tests

| Test file | Authored tests | Current status |
|---|---:|---|
| `GameLogicTests.cs` | 15 | Not run in Unity |
| `GameScreensTests.cs` | 20 | Not run in Unity |
| `ObjectiveTests.cs` | 15 | Not run in Unity |
| **Default gameplay suite** | **50** | **Not run in Unity** |
| `PurchaseFlowTests.cs` | 26 | IAP-gated; not run |
| `StoreSystemTests.cs` | 13 | IAP-gated; not run |
| **Deferred billing suite** | **39** | Intentionally excluded from current phase |

The 50 default tests cover game logic, first-install initialization, save migration, settings, building/army/hero flows, slot limits, campaign progression, sequential stage locks, offline production, missions, achievements and tutorial logic. They are source files only until executed by Unity Test Runner.

The 39 payment/store tests are wrapped in `SIMORGH_BAZAAR_IAP`. Do not define that symbol in the offline gameplay phase.

## 3. Source changes included in the working branch

- Fixed launcher title variable shadowing that prevented a valid text assignment.
- Wired launcher start buttons to the scene transition method and added EventSystems to generated scenes.
- Removed a duplicate `[Serializable]` attribute.
- Added first-install initialization and save schema v4 migration; existing resources and progress are preserved.
- Added the runtime UI adapter and hooked the main gameplay panels to the screen controllers.
- Enforced barracks capacity for army training and hero-shrine capacity for new hero recruitment.
- Enforced sequential campaign-stage unlocking in the controller itself, not just by disabling a UI button.
- Added an offline-only shop page; billing code and billing tests are compile-gated.
- Added Unity package/assembly definitions, Sprite import settings and Android build configuration.
- Added RTLTMPro v4.0.0 for Persian text processing.
- Added a one-click Editor preparation pipeline that downloads the pinned OFL-licensed Vazirmatn font, creates the SDF asset, generates five scenes and seven prefabs, configures Android and validates the generated files.

## 4. Not yet executed or produced

| Check or artifact | Status | Requirement |
|---|---|---|
| Unity C# compile | Not run | Unity 6000.0.28f1 Editor |
| Runtime Play Mode | Not run | Unity Editor |
| 50 default EditMode tests | Not run | Unity Test Runner |
| Generated scenes | Not present | Run scene builders in Unity |
| Generated prefabs | Not present | Run prefab builder in Unity |
| Unity `.meta` files | Not present | Unity asset import |
| Persian SDF font asset | Not present | Generate from a licensed font in TMP Font Asset Creator |
| RTL visual verification | Not run | Unity Editor + Android device |
| Android APK/AAB | Not produced | Unity Android Build Support |
| Device/performance test | Not run | Real Android device |

## 5. Content limitations

- 27 PNG art files are present in the repository.
- Sengir and Mina still use the Simorgh portrait; separate portraits remain to be created.
- Interface details, visual effects and additional environment art are incomplete.
- Audio preferences persist, but no music or sound-effect assets or playback components are included.
- The SDF font asset is documented but not committed; the RTLTMPro code path is integrated, but final glyph coverage and mixed-direction rendering must be checked visually.

## 6. Android build configuration

The editor configurator sets portrait orientation, minimum API 26, target API 35, ARM64 and IL2CPP for the project's Unity version. A unique Android Application Identifier must be set manually. This configuration helper does not create an APK.

## 7. Verdict

**Static repository checks pass. The game is not yet a verified Unity build and is not release-ready.**

The next acceptance gates are: generate scenes/prefabs in Unity, create the Persian SDF font asset, compile successfully, run the 50 default EditMode tests, verify the game in Play Mode, complete the remaining art/audio and test a debug APK on a real Android device. The payment integration remains intentionally deferred.
