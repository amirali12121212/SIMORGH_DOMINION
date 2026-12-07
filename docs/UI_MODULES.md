# UI Modules — Simorgh Dominion

All UI screens are built around **pure C# view models**. Rendering (UGUI)
is a thin layer that binds to these — no business logic lives in views.

## Screen inventory

| # | Screen | File | Controller | State-driven view-model |
|---|--------|------|------------|---------------------------|
| 1 | Main menu | `Game/UI/SettingsScreen.cs` | `MainMenuController` | `Current` (enum), `OnScreenChanged` |
| 2 | Kingdom | `Game/UI/KingdomScreen.cs` | `KingdomScreen` | BuildAll → BuildingViewModel[] |
| 3 | Army | `Game/UI/ArmyScreen.cs` | `ArmyScreen` | BuildAll → UnitViewModel[] |
| 4 | Heroes | `Game/UI/HeroesScreen.cs` | `HeroesScreen` | BuildAll → HeroViewModel[] |
| 5 | Level map | `Game/UI/LevelMapScreen.cs` | `LevelMapScreen` | Snapshot → StageSnapshot[] |
| 6 | Reward window | `Game/UI/SettingsScreen.cs` | `RewardWindowViewModel` | Show(stage) / Hide() |
| 7 | Settings | `Game/UI/SettingsScreen.cs` | `SettingsScreen` | Get / Set toggles / SetVolume / ResetToDefaults |
| 8 | Missions | `Game/UI/ObjectivesScreen.cs` | `ObjectivesScreen` (missions mode) | BuildAll / Claim / ClaimableCount |
| 9 | Achievements | `Game/UI/ObjectivesScreen.cs` | `ObjectivesScreen` (achievements mode) | BuildAll / Claim / ClaimableCount |
| 10 | Tutorial | `Game/UI/TutorialController.cs` | `TutorialController` | BuildAll (derived steps) / IsComplete |
| 11 | Store | (done) `SimorghDominion.Store` | (already shipped) | `StoreController` / `StoreScreenView` |

## Pure-logic principles

- **No UI types in controllers** — no `Selectable`, no `TextMeshProUGUI`,
  no `Transform`. Controllers take a `GameRuntime` (or `GameState`) and
  return immutable view-model objects.
- **Tests only touch controllers** via their public API — no scene, no
  MonoBehaviour, no Resources.
- **Views call controllers, never the other way around** — views bind
  events (e.g. `OnScreenChanged`) and paint the view-model.

## RTL / Persian rendering

The required visual layer does the following (in views, not in these files):

- Right-aligned layouts (`CanvasScaler` 1080×1920 portrait, `ScaleWithScreenSize`)
- Persian numerals in the UI (`٬` thousands, `٫` decimals) — mirror
  `StoreScreenView.Number()`
- `RTLTMPro` components where RTL text is shown
- No page-turn animation, no fades, no web links — RTL, calm, military-
  Persian aesthetic

## Navigation

Navigation includes `Missions` and `Achievements` (9-cell nav bar: منو، قلمرو، ارتش، قهرمانان، نقشه، فروشگاه، تنظیمات، مأموریت‌ها، دستاوردها). Advanced screens remain placeholder shells until views are wired in-engine. `MainMenuController` owns the screen enum. View panels hide/show off
`OnScreenChanged`. `GameScreenDirector` wires each nav button to
`menu.Show(GameScreen.X)`; the store is special-cased — it transitions to the
ShopScene. `MainMenu.unity` / `ArmyScene.unity` / `MapScene.unity` are thin
launcher scenes that set `PendingTargetScreen` (consumed by `GameManager`) and
load `GameScene.unity`.

## Prefabs

`Assets/Prefabs/` — built by `GamePrefabFactory`:
| Prefab | Purpose |
|---|---|
| `Buildings/BuildingCard.prefab` | one building row (icon + name + level + production) |
| `Units/UnitCard.prefab` | one unit row (name + count + attack) |
| `Heroes/HeroCard.prefab` | one hero row (name + ability + level) |
| `Resources/ResourceChip.prefab` | one resource chip (🪙  amount) |
| `UI/ScreenButton.prefab` | generic styled button |
| `UI/NavCell.prefab` | nav-bar cell |
| `Effects/RewardBurst.prefab` | stage-reward overlay (title + summary) |

None of these prefabs or scenes exist in the repository yet — they are
generated when the three builder scripts run inside Unity. They are not
hand-authored binary files.

## What this sandbox cannot do

- Build or compile any of the views — they require Unity.
- Verify any RTL rendering — requires a device or editor.

The view-model layer is written and validated (migrations, snapshots,
actions). It is honestly **not verified in-engine**.
