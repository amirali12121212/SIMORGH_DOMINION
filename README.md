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

## Open and prepare the project in Unity

1. Open this repository with Unity **6000.0.28f1** and allow Package Manager to resolve `Packages/manifest.json`.
2. Run **Simorgh Dominion ▸ Prepare Complete Project (Before APK Build)**. This one command downloads the pinned Vazirmatn v33.003 font and its SIL OFL license (editor-time only), creates the Persian TMP SDF asset, generates all seven shared prefabs and five scenes, and configures the Android build scene order and player settings.
3. Run **Simorgh Dominion ▸ Validate Prepared Project**. Fix any errors shown in the Unity Console before proceeding.
4. Compile the project, run the default 50 non-IAP EditMode tests, open the generated scenes in Play Mode and verify Persian rendering, input and save/load behaviour.
5. Switch the active build target to Android and create a debug APK. Install it on a real device and perform the release checks in `RELEASE_GATE.md`.

The font download happens only in the Unity Editor. The game has no runtime network dependency. If the editor cannot reach GitHub, use the official Vazirmatn TTF and OFL license files at the paths listed in `Assets/Fonts/README.md`. The batch-mode entry point is `SimorghDominion.Editor.SimorghProjectPreparation.PrepareForAndroidBuildBatchmode`.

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

- Run the new one-click Unity preparation command; it generates the `.unity`, `.prefab`, `.asset` and Unity `.meta` files locally.
- Compile all runtime and editor assemblies and run the 50 default non-IAP EditMode tests with Unity Test Runner. The 39 billing/store tests are intentionally gated for the later payment phase.
- Test first install, saves, offline catch-up, navigation, building, army capacity, hero slots, battles and one-time rewards.
- Verify RTL glyph shaping, font coverage, Persian/Latin mixed strings, screen scaling and touch input in Unity and on a real Android device.
- Complete the artwork: Sengir and Mina still share the Simorgh portrait. Interface, visual effects, additional environment details and audio assets are not a complete production set.
- Audio preferences currently save SFX/music toggles and master volume; no music or sound-effect assets/playback are included yet.
- Build and inspect a debug APK. No APK currently exists.

This repository is not ready to ship until the Unity, test, art, RTL and Android device gates above pass.
