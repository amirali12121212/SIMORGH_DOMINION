# Game Loop — Simorgh Dominion

How the game actually runs, and how to test each piece.

## Bootstrap order

1. `GameManager.Awake` — loads `GameState` (versioned JSON save), `GameRuntime`
   (loads content packs, runs manifest checks), creates the `GameScreenHub`
   (one controller per screen + router), applies `PendingTargetScreen` navigation
   (launcher scene intent), refreshes the balance label, applies offline catch-up
   production, saves.
2. `GameScreenDirector.Awake` (views) — caches panels + nav buttons by name,
   subscribes to `MainMenuController.OnScreenChanged`, wires nav-click → panel
   activation.
3. `GameManager.Update` — production ticks every `productionTickSec` seconds
   of game time, capped by storage. Balance label is refreshed each tick.
4. On `Application.quitting` — save.
5. Quit → fresh load next time; production catch-up is applied once more at
   startup (capped by the offline cap in `economy.json`).

## Scene architecture

| Scene | Builder | Role |
|---|---|---|
| `MainMenu.unity` | `GameLauncherSceneBuilder` | Entry scene — logo + "شروع بازی" → loads GameScene |
| `GameScene.unity` | `GameSceneBuilder` | Main scene — all panels as software screens |
| `ShopScene.unity` | `ShopSceneBuilder` | Store — unchanged |
| `ArmyScene.unity` | `GameLauncherSceneBuilder` | Launcher → GameScene, navigates to Army |
| `MapScene.unity` | `GameLauncherSceneBuilder` | Launcher → GameScene, navigates to LevelMap |

Navigation flows through `MainMenuController` (enum + event) and
`GameScreenDirector` (panels + nav buttons). The store is the one exception:
it is its own scene; the director transitions via `SceneManager.LoadScene`.


The `GameManager` owns **only** the clock and save; all logic lives in pure
C# so it can be tested without running Unity.

## Bootstrap data flow

```
manifest.json ──validated──► ContentPackManager
                                   │
                                   ▼
*.json (content packs) ──► ContentLoader → GameRuntime → GameScreenHub
                                                │
                                ┌───────────────┼───────────────┐
                                ▼               ▼               ▼
                            KingdomScreen  ArmyScreen  HeroesScreen
                                │               │               │
                                ▼               ▼               ▼
                          GameState (v3, atomic save, corruption backup)
                                │
                                ▼
                        BattleSession → LevelMapScreen → RewardWindow
                                │
                                ▼
                    ObjectivesScreen → mission claim → storage caps
```

## Key pure-logic classes

| Class | File | Responsibility |
|---|---|---|
| `ContentPackManager` | `Game/Content/ContentPackManager.cs` | Manifest check (checksums) — never runs with corrupt packs |
| `ContentLoader` | `Game/Content/ContentLoader.cs` | JSON → typed catalogues |
| `GameEconomy` | `Game/GameEconomy.cs` | CanAfford/Pay/AddCapped/ProductionFor |
| `GameState` | `Game/GameState.cs` | v3 versioned save, migration, helpers |
| `ObjectiveSystem` | `Game/ObjectiveSystem.cs` | Pure mission/achievement progress evaluation |
| `ObjectivesScreen` | `Game/UI/ObjectivesScreen.cs` | View-models for missions/achievements + claims |
| `TutorialController` | `Game/UI/TutorialController.cs` | Derived tutorial step list |
| `GameRuntime` | `Game/GameRuntime.cs` | Runtime facade + offline catch-up |
| `BattleSession` | `Game/BattleSession.cs` | Deterministic offline battle resolution |
| `GameScreenHub` | `Game/UI/GameScreen.cs` | One of each screen controller |
| Screens | `Game/UI/*.cs` | Pure C# view-models + actions |

## Offline production

- `GameRuntime.ApplyOfflineTicks(now)` walks `lastTickUnixSeconds` → `now`.
- Ticks = `elapsed / productionTickSec`, capped by `maxOfflineTicks` and
  `maxOfflineSec`.
- Production = per-building tick × ticks, capped by storage.
- `lastTickUnixSeconds` advances on each tick and after catch-up.
- Result is saved so no inflation across quits.

## Stage rewards

- `LevelMapScreen.TryCompleteStage(id, resolver)` resolves a battle.
- **Win** → stage marked complete (one-time only) → rewards granted →
  `RewardWindowViewModel.Show(stage)` displays the outcome.
- **Draw / Loss** → stage remains uncompleted → no reward.
- `AlreadyCompleted` is returned on a second call → no double-grant.

## Save format and migration

- `game_state.json` — versioned (v3). v1→v2 migration adds
  `lastTickUnixSeconds`; v2→v3 migration adds claimed-mission lists and
  the cumulative `totalCrystalEarned` baseline.
- Corruption → corrupt-file backup, fresh state, never crash mid-game.
- Atomic write via tmp file + rename.

## What is NOT available in this sandbox

- Unity scene / prefab build (`GameSceneBuilder` — run in Unity)
- Any UI rendering (views to be wired in-engine)
- Any test execution (Unity Test Runner)
- APK / device / real purchases (phases 10–11 forbidden)
