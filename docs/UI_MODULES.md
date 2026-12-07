# UI Modules — Simorgh Dominion

Gameplay rules remain in pure C# controllers and view models. The runtime adapter `GameSceneRuntimeView` creates the UGUI controls, binds actions to those controllers and updates the resource balance through `GameScreenDirector`.

## Screen inventory

| Screen | Controller / source | Visible behaviour |
|---|---|---|
| Main menu | `MainMenuController` | Enter kingdom and open campaign |
| Kingdom | `KingdomScreen` | Build and upgrade buildings |
| Army | `ArmyScreen` | Train units when the barracks has available slots and resources |
| Heroes | `HeroesScreen` | Recruit/upgrade heroes subject to hero-shrine slots |
| Level map | `LevelMapScreen` + `BattleSession` | Resolve offline campaign stages and award one-time stage rewards |
| Missions | `ObjectivesScreen` (mission mode) | Track objectives and claim each reward once |
| Achievements | `ObjectivesScreen` (achievement mode) | Track achievements and claim each reward once |
| Tutorial | `TutorialController` | Show the five state-derived onboarding steps within Settings |
| Settings | `SettingsScreen` | Persist SFX/music preferences, adjust master output volume and reset preferences |
| Reward | `RewardWindowViewModel` | Review the most recently won stage and return to the kingdom |
| Store | `StoreDeferredView` | Display the purchase-deferral notice and return to the game |

## Runtime UI wiring

- `Assets/Scripts/Game/UI/GameSceneRuntimeView.cs` creates scroll views for the gameplay panels, populates cards from the controller view models and attaches action handlers.
- `GameSceneBuilder` adds this component to `GameRoot` and assigns all imported art sprites.
- `GameScreenDirector` handles panel visibility and navigation; `GameManager` is ordered before the director so the Hub exists before navigation is wired.
- Launcher scenes use `SceneBootstrapper.Begin` from their visible start buttons.
- UI input scenes include an EventSystem and StandaloneInputModule.
- The shop has a dedicated non-purchasing scene in this phase. Its builder does not create or connect a Bazaar billing manager.

## Persian / RTL rendering

- Text components use **RTLTMPro 4.0.0**, pinned in `Packages/manifest.json`, with Farsi mode and forced mixed-direction text processing.
- Canvas reference size: 1080×1920 portrait, Scale With Screen Size.
- Navigation starts from the lower-right corner.
- Scene builders look for the Persian SDF font at `Assets/Fonts/PersianFallback SDF.asset`.
- Font creation and license guidance is in `Assets/Fonts/README.md`.

**Important limitation:** the RTL text component is wired, but the SDF font asset does not exist in the repository yet. The glyph atlas must be generated in Unity and visually verified with Persian, Arabic, digits and mixed Latin text before release.

## Art

The runtime view resolves Sprite references by the source image's filename. The main scene builder imports PNG assets under `Assets/Art/` as compressed sprites, disables mipmaps/readability and attaches those sprites to the runtime component. `SimorghArtImporter` applies a compatible profile to future art imports.

The repository currently has 27 PNG files. The Sengir and Mina heroes still share the Simorgh portrait; interface, visual effects and additional environment art are not yet a complete production set.

## Audio

The settings screen persists SFX/music preference flags and master volume. The master volume is applied to `AudioListener.volume`, but no music or sound-effect audio assets, AudioSources or playback controller are present yet. The toggle controls do not currently mute a set of implemented sound clips; this remains a content/runtime task.

## Prefabs

`GamePrefabFactory` builds seven shared prefab types under `Assets/Prefabs/`:

- `Buildings/BuildingCard.prefab`
- `Units/UnitCard.prefab`
- `Heroes/HeroCard.prefab`
- `Resources/ResourceChip.prefab`
- `UI/ScreenButton.prefab`
- `UI/NavCell.prefab`
- `Effects/RewardBurst.prefab`

The prefab builder has not yet been executed in Unity, so these files are not present in the repository.

## Verification status

Static scripts validate source wiring and asset references. They do not prove the generated scene compiles or that the UI looks correct. Open the generated scenes, compile the project, run the 49 default EditMode tests and verify Persian layout, touch targets, scrolling and low-end Android performance before release.
