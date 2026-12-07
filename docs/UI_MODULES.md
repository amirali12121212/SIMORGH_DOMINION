# UI Modules — Simorgh Dominion

Gameplay rules remain in pure C# controllers and view models. The runtime adapter `GameSceneRuntimeView` builds the UGUI controls, binds button actions to those controllers and updates the resource balance through `GameScreenDirector`.

## Screen inventory

| Screen | Controller / source | Visible actions |
|---|---|---|
| Main menu | `MainMenuController` | Enter kingdom, open campaign |
| Kingdom | `KingdomScreen` | Build and upgrade buildings |
| Army | `ArmyScreen` | Train units when resources allow |
| Heroes | `HeroesScreen` | Recruit and upgrade heroes |
| Level map | `LevelMapScreen` + `BattleSession` | Resolve offline stage battles and award first-time rewards |
| Missions | `ObjectivesScreen` (mission mode) | View objective progress and claim each reward once |
| Achievements | `ObjectivesScreen` (achievement mode) | View achievement progress and claim each reward once |
| Tutorial | `TutorialController` | View the derived five-step onboarding sequence |
| Settings | `SettingsScreen` | Toggle sound/music, set master volume, reset preferences |
| Reward | `RewardWindowViewModel` | Review the most recently won stage and return to kingdom |
| Store | `StoreDeferredView` | Read the deferred-purchase notice and return to the game |

## Runtime UI wiring

- `Assets/Scripts/Game/UI/GameSceneRuntimeView.cs` creates a scroll view for each game panel, populates cards from the controller view models and attaches action handlers.
- `GameSceneBuilder` adds this component to `GameRoot` and assigns all imported art sprites.
- `GameScreenDirector` handles panel visibility and navigation; `GameManager` is ordered before the director so the Hub exists before navigation is wired.
- UI input scenes include an EventSystem and StandaloneInputModule.
- The store has a dedicated non-purchasing scene in this phase. Its builder does not create or connect a Bazaar billing manager.

## RTL / Persian rendering

- Canvas reference size: 1080×1920 portrait, Scale With Screen Size.
- Navigation starts from the lower-right corner.
- Persian copy is right-aligned and includes a right-to-left direction marker.
- Resource values are shown with Persian labels; the store's Persian digit formatter remains available for the future IAP phase.

**Important limitation:** right alignment and bidi direction markers do not guarantee complete Persian/Arabic glyph shaping in TextMeshPro. A dedicated RTL text component must be installed and visually verified in Unity before release. The current repository has not passed this in-engine check.

## Art

The runtime view resolves Sprite references by the source image's filename. The scene builder imports PNG assets under `Assets/Art/` as compressed sprites, disables mipmaps/readability and attaches those sprites to the runtime component. `SimorghArtImporter` applies the same profile to future art imports.

The repository currently has 27 PNG files. The Sengir and Mina heroes still share the Simorgh portrait; interface, visual effects and additional environment art are not yet a complete production set.

## Prefabs

`GamePrefabFactory` builds seven shared prefab types under `Assets/Prefabs/`:

- `Buildings/BuildingCard.prefab`
- `Units/UnitCard.prefab`
- `Heroes/HeroCard.prefab`
- `Resources/ResourceChip.prefab`
- `UI/ScreenButton.prefab`
- `UI/NavCell.prefab`
- `Effects/RewardBurst.prefab`

The prefab builder has not yet been executed in Unity, so these binary scene assets are not present in the repository.

## Verification status

Static scripts validate source wiring and asset references. They do not prove the generated scene compiles or that UI looks correct. Open the generated scenes, run the default EditMode suite and verify Persian layout, touch targets, scroll behaviour and low-end Android performance before release.
