# Game Loop — Simorgh Dominion

This document describes the intended runtime path for the offline Android game.

## Bootstrap order

1. `GameManager.Awake` loads the versioned local save and validates the content packs through `GameRuntime`.
2. If the save is not initialized, `InitializeNewGameFromEconomy` seeds starting resources, creates the level-1 keep and marks the save initialized. Existing progress and balances are preserved.
3. `GameScreenHub` creates the pure gameplay controllers. Any one-shot launcher target is applied.
4. `GameScreenDirector` binds the nine navigation cells and screen panels.
5. `GameSceneRuntimeView.Start` creates the interactive UGUI content for kingdom, army, heroes, campaign, missions, achievements, settings, tutorial and rewards.
6. `GameManager.Update` advances production ticks; each tick respects configured storage caps and saves state.
7. On next startup, offline catch-up is applied once, capped by the economy configuration.

`GameManager` has an earlier script execution order than `GameScreenDirector` so the Hub exists before navigation subscribes to it.

## Scene architecture

| Scene | Builder | Purpose |
|---|---|---|
| `MainMenu.unity` | `GameLauncherSceneBuilder` | Entry scene and start button |
| `GameScene.unity` | `GameSceneBuilder` | Main game, navigation and runtime-built screen views |
| `ShopScene.unity` | `ShopSceneBuilder` | Persian notice; no billing connection in this phase |
| `ArmyScene.unity` | `GameLauncherSceneBuilder` | Launcher into the Army panel |
| `MapScene.unity` | `GameLauncherSceneBuilder` | Launcher into the Level Map panel |

The separate launcher buttons call `SceneBootstrapper.Begin`, which loads GameScene and sets the intended destination. The Store navigation cell saves state and loads ShopScene; its back button returns to the Kingdom panel.

## Gameplay data flow

```
manifest.json → ContentPackManager → JSON content packs
                                     ↓
                                  GameRuntime
                                     ↓
                                  GameScreenHub
                   ┌─────────────────┼─────────────────┐
                   ↓                 ↓                 ↓
              KingdomScreen      ArmyScreen         HeroesScreen
                   ↓                 ↓                 ↓
                         GameState (version 4 save)
                                    ↓
                     BattleSession → LevelMapScreen
                                    ↓
                    ObjectiveSystem → Missions/Achievements
                                    ↓
                         GameSceneRuntimeView
```

## Offline production

- `GameRuntime.ApplyOfflineTicks(now)` calculates elapsed production from `lastTickUnixSeconds`.
- Ticks are limited by `maxOfflineTicks` and `maxOfflineSec`.
- Every resource change is capped by the configured storage values.
- The new total-crystal-earned counter tracks crystal grants from production, offline catch-up, stages and objective claims.
- State is persisted locally in `Application.persistentDataPath/game_state.json`.

## Stage rewards

- The campaign UI resolves battles using the deterministic offline `BattleSession`.
- A win records the stage once and grants storage-capped rewards.
- Draws and losses do not record stage completion or award rewards.
- The Reward panel shows the most recently completed stage and its rewards.
- Repeating a completed stage cannot grant the same stage reward again.

## Save format and migration

- Current save schema: **v4**.
- v1→v2 adds offline tick bookkeeping.
- v2→v3 adds mission/achievement claim tracking and cumulative crystal-earned state.
- v3→v4 adds the first-install initialization flag.
- A clean install receives configured starting resources and a level-1 keep after the content catalogues validate.
- Existing resources, buildings, army, heroes and campaign progress are preserved by the first-install initializer.
- Corrupt files are backed up before a fresh state is created.

## Verification boundary

The repository has source for the builders, runtime UI, controllers and tests. The generated Unity scenes/prefabs, C# compilation, EditMode execution and APK still require Unity 6000.0.28f1 plus Android Build Support. No device or APK verification is currently claimed.
