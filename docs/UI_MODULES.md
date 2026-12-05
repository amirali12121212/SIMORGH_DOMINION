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
| 8 | Store | (done) `SimorghDominion.Store` | (already shipped) | `StoreController` / `StoreScreenView` |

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

`MainMenuController` owns the screen enum. View panels hide/show off
`OnScreenChanged`. The nav bar (منو / قلمرو / ارتش / قهرمانان / نقشه /
فروشگاه / تنظیمات) wires each button to `menu.Show(GameScreen.X)`.

## What this sandbox cannot do

- Build or compile any of the views — they require Unity.
- Verify any RTL rendering — requires a device or editor.

The view-model layer is written and validated (migrations, snapshots,
actions). It is honestly **not verified in-engine**.
