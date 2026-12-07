# SIMORGH DOMINION — فرمانروایان سیمرغ

An offline, single-player Persian kingdom strategy game for Android. The project includes original Persian-myth-inspired artwork, kingdom building, resource production, army progression, heroes, an offline campaign, missions, achievements and a tutorial.

## Current development state

- **Engine:** Unity 6000.0.28f1
- **Language/UI:** C# and uGUI/TextMeshPro, with RTLTMPro v4.0.0 for Persian text shaping
- **Platform:** Android, portrait, ARM64
- **Game mode:** Offline single-player; no backend, account, multiplayer, chat or always-online requirement
- **Payments:** Cafe Bazaar IAP is intentionally deferred. The default phase builds an offline store notice. Poolakey source and billing tests are excluded unless the explicit `SIMORGH_BAZAAR_IAP` scripting symbol is later enabled.
- **Art currently committed:** 27 PNG files. The full art set is not complete.
- **Unity build status:** Scene and prefab builders are committed but have not yet been executed in Unity. No Unity compile, EditMode test run, APK or device verification is claimed.

Read `RELEASE_GATE.md` and `TEST_REPORT.md` before using this as a release candidate.

## Main implementation areas

| Area | Source |
|---|---|
| Save data, first-install initialization and economy | `Assets/Scripts/Game/GameState.cs`, `GameEconomy.cs` |
| Buildings, army and hero controllers | `Assets/Scripts/Game/UI/KingdomScreen.cs`, `ArmyScreen.cs`, `HeroesScreen.cs` |
| Offline campaign and battle resolution | `Assets/Scripts/Game/UI/LevelMapScreen.cs`, `Assets/Scripts/Game/BattleSession.cs` |
| Missions, achievements and tutorial | `Assets/Scripts/Game/ObjectiveSystem.cs`, `ObjectivesScreen.cs`, `TutorialController.cs` |
| Runtime Persian UGUI screens | `Assets/Scripts/Game/UI/GameSceneRuntimeView.cs` |
| Scene, prefab and art import builders | `Assets/Editor/` |
| Android build settings helper | `Assets/Editor/AndroidBuildConfigurator.cs` |

## Open and generate the project in Unity

1. Open this repository with Unity **6000.0.28f1**.
2. Let Package Manager resolve the checked-in `Packages/manifest.json`. It pins TextMeshPro 3.0.6, uGUI 2.0.0, Unity Test Framework 1.4.5 and RTLTMPro 4.0.0.
3. Create the Persian SDF font asset using the instructions in `Assets/Fonts/README.md`. The expected asset path is `Assets/Fonts/PersianFallback SDF.asset`.
4. Run these Unity menu commands in order:
   - `Simorgh Dominion ▸ Build Game Prefabs`
   - `Simorgh Dominion ▸ Build Game Scene`
   - `Simorgh Dominion ▸ Build Launcher Scenes`
   - `Simorgh Dominion ▸ Build Shop Scene (Purchases Deferred)`
   - `Simorgh Dominion ▸ Configure Android Build (IAP Deferred)`
5. Set a unique Android Application Identifier in Player Settings.
6. Compile the project, run the EditMode suite, open the generated scenes in Play Mode, then create and test a debug APK on a real Android device.

The game scene builder attaches the runtime view adapter, imports artwork as compressed sprites and creates the gameplay panels from the existing controller view models. Builder source is not proof that Unity successfully generated or compiled the scenes.

## Static validation (does not need Unity)

Run from the repository root:

```bash
python3 tools/validate_project.py
python3 tools/scan_art.py
python3 tools/check_catalogue.py
python3 tools/validate_content.py
python3 tools/check_manifest.py
```

GitHub Actions runs the static checks on pushes and pull requests. These checks do **not** compile C#, execute Unity tests, create scenes or build an APK.

## Known remaining work

- Execute the scene and prefab builders in Unity; commit the generated `.unity`, `.prefab` and Unity-generated `.meta` files after inspection.
- Compile all runtime and editor assemblies and run the 50 default non-IAP EditMode tests with Unity Test Runner. The 39 billing/store tests are intentionally gated for the later payment phase.
- Test first install, saves, offline catch-up, navigation, building, army capacity, hero slots, battles and one-time rewards.
- Verify RTL glyph shaping, font coverage, Persian/Latin mixed strings, screen scaling and touch input in Unity and on a real Android device.
- Complete the artwork: Sengir and Mina still share the Simorgh portrait. Interface, visual effects, additional environment details and audio assets are not a complete production set.
- Audio preferences currently save SFX/music toggles and master volume; no music or sound-effect assets/playback are included yet.
- Build and inspect a debug APK. No APK currently exists.

This repository is not ready to ship until the Unity, test, art, RTL and Android device gates above pass.
