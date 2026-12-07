# SIMORGH DOMINION

**فرمانروایان سیمرغ** is an offline, single-player Persian kingdom strategy game for Android. It uses original Persian-myth-inspired art and gameplay systems for building, resource production, army training, heroes, campaign battles, missions, achievements and a tutorial.

## Current development phase

- Unity target: **6000.0.28f1**.
- Offline single-player gameplay. No backend, account, multiplayer, chat or always-online requirement.
- Cafe Bazaar in-app purchases are **deliberately deferred**. The default build contains an offline shop notice; billing source and its tests are excluded unless the explicit `SIMORGH_BAZAAR_IAP` scripting symbol is added later.
- Current repository includes 27 original PNG assets and content packs for buildings, units, heroes, stages, economy, missions and achievements.
- The editor scripts generate game scenes and prefabs; they have **not yet been executed in Unity**. No compiled APK, Unity test run or device verification is claimed.

Read `RELEASE_GATE.md` and `TEST_REPORT.md` before treating this as a release build.

## Main systems

| Area | Implementation |
|---|---|
| Economy, buildings and save data | `Assets/Scripts/Game/GameState.cs`, `GameEconomy.cs` |
| Army, heroes and battle resolver | `ArmyScreen.cs`, `HeroesScreen.cs`, `BattleSession.cs` |
| Campaign, missions and achievements | `LevelMapScreen.cs`, `ObjectiveSystem.cs`, `ObjectivesScreen.cs` |
| Tutorial and settings | `TutorialController.cs`, `SettingsScreen.cs` |
| Runtime UGUI adapter | `Assets/Scripts/Game/UI/GameSceneRuntimeView.cs` |
| Art import and scene generation | `Assets/Editor/SimorghArtImporter.cs`, `Assets/Editor/*Builder.cs` |
| Android build configuration | `Assets/Editor/AndroidBuildConfigurator.cs` |

## Open and prepare the project

1. Open the repository folder in Unity **6000.0.28f1**. The checked-in `Packages/manifest.json` pins TextMeshPro, uGUI and Unity Test Framework dependencies.
2. Wait for Unity to import the assets and create their `.meta` files.
3. Run the menu commands in this order:
   - `Simorgh Dominion ▸ Build Game Prefabs`
   - `Simorgh Dominion ▸ Build Game Scene`
   - `Simorgh Dominion ▸ Build Launcher Scenes`
   - `Simorgh Dominion ▸ Build Shop Scene (Purchases Deferred)`
   - `Simorgh Dominion ▸ Configure Android Build (IAP Deferred)`
4. Set a unique Android Application Identifier in Player Settings. Select Android as the active platform and use Build Settings to create a debug APK.
5. Run the EditMode tests with Unity Test Runner and test the APK on a real Android device before any release.

The scene builder now attaches `GameSceneRuntimeView`, which creates the interactive UGUI panels and binds them to the pure gameplay controllers. The generated screens still need in-Unity verification; the builder code itself is not proof of a successful scene or APK.

## Static validation (no Unity required)

Run:

```bash
python3 tools/validate_project.py
python3 tools/scan_art.py
python3 tools/check_catalogue.py
python3 tools/validate_content.py
python3 tools/check_manifest.py
```

GitHub Actions runs these static checks on pushes and pull requests. They do **not** compile C#, execute Unity EditMode tests, generate scenes or build an APK.

## Known remaining work

- Generate the actual `.unity` scenes and `.prefab` assets in Unity; Unity will create their `.meta` files on import.
- Compile all runtime and editor assemblies; run the active EditMode suite (47 non-IAP tests) in Unity.
- Verify navigation, saving, first-install initialization, campaign progression, Persian font shaping/RTL, screen scaling and low-end Android performance on a device.
- Complete the art set: the two non-Simorgh hero portraits, interface details, effects and any remaining environment art are not yet finished. Only 27 PNG files are currently in the repository.
- Create and inspect an Android APK. No APK currently exists.

This project is not ready to ship until the Unity and device gates above pass.
