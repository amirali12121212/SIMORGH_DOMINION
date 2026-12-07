# Game Design — Simorgh Dominion

Aliased **فرمانروایان سیمرغ** (Simorgh Dominion). Offline single-player
strategic kingdom-management and strategy game in Persian RTL. No Firebase,
no backend, no multiplayer, no accounts. Original design — no copyrighted IP.

## Design principles

1. **Progression is offline-friendly.** The player can complete the campaign
   with resources, buildings and army only. Real-money purchases accelerate
   but never gate the game.
2. **No inflation.** Production totals are capped by storage.
3. **No pay-to-win.** Paid content (crystal packs) only speeds non-strategic
   goals (cosmetic prestige, early-stage speed-ups that don't change outcome).
4. **Data-driven balance.** All costs, levels, production, rewards and stage
   stats live in `Assets/Resources/Game/Content/*.json`. No scattered constants
   in C#. Every run re-reads the files, so tuning is a text edit.
5. **Persian RTL UI throughout**, right-hand layouts, Persian numerals in the
   UI, Arabic script direction.

## Game systems

### Resources
| Id | Name (fa) | Starting | Max | Production | Usage |
|----|-----------|----------|-----|------------|-------|
| gold | طلا | 200 | 5000 | Gold vault + stage rewards | Buildings, heroes, units |
| wood | چوب | 500 | 10000 | Wood mill | Buildings, barracks |
| stone | سنگ | 300 | 10000 | Stone quarry | Defense, barracks |
| crystal | کریستال | 0 | 50000 | Crystal mine (small) | Heroes, premium, stage unlocks |

### Buildings (8)
| Id | Name (fa) | Levels | What it does |
|----|-----------|--------|--------------|
| keep | قلعه اصلی | 3 | Base; health, production multiplier |
| woodmill | کارخانه چوب | 3 | Wood production |
| quarry | سنگ‌بُن | 3 | Stone production |
| goldvault | صندوق طلا | 3 | Gold production |
| crystalmine | معدن کریستال | 3 | Crystal production (slow) |
| barracks | اردوگاه نظامی | 3 | Army slots 6 → 12 → 24 |
| heroshrine | میدان قهرمانان | 2 | Hero slots 1 → 3 |
| defensetower | برج دفاعی | 2 | Defense bonus 20% → 45% |

All buildings level in 3 steps (except heroshrine/defensetower in 2).

### Units (3) — army army
| Id | Name (fa) | Attack | Health | Speed | Targeting |
|----|-----------|--------|--------|-------|-----------|
| foot | سرباز پیاده | 18→42 | 120→250 | 1.0→1.1 | front |
| archer | تیرانداز | 26→60 | 80→165 | 1.2→1.4 | backline |
| knight | شوالیه | 34→75 | 220→480 | 0.8→0.9 | front |

### Heroes (3) — original design
| Id | Name (fa) | Power (atk) | Notes |
|----|-----------|-------------|-------|
| simorgh | سیمرغ | 55→130 | Frontline burst |
| sengir | سنگیر | 40→95 | Heavy counter |
| mina | مینا | 65→140 | Backline burst |

### Campaign — 6 stages
| # | Stage (fa) | Difficulty | Rewards |
|---|------------|-----------|---------|
| 1 | قلعه مرزهای شرق | 1 | 120 gold, 80 wood, 60 stone |
| 2 | دره گرگ | 2 | 200 gold, 120 wood, 100 stone |
| 3 | کوه خاکستری | 3 | 320 gold, 200 wood, 160 stone, 10 crystal |
| 4 | شهر راهزنان | 4 | 450 gold, 300 wood, 250 stone, 25 crystal |
| 5 | قلعه سیمرغ | 5 | 600 gold, 450 wood, 350 stone, 50 crystal |
| 6 | قلعه خورشید | 6 | 1000 gold, 800 wood, 600 stone, 100 crystal |

Stage completion grants a one-time reward and marks the stage done. Gold,
wood, stone, crystal are capped by storage.

### Battle resolution
Offline, deterministic: player power = army + hero power (per the runtime);
enemy power = Σ enemy count × (health/10 + attack × 2) × enemyStrength.
Win if player ≥ enemy × 1.05; Draw if ≥ enemy × 0.75; else Loss. No randomness,
no retries, no streaks — symmetric and balanceable.

### Economy
- Production tick: every 10 seconds of accumulated game time.
- Offline cap: 120 seconds (12 ticks), no inflation.
- Level production scale: 1.0 / 1.6 / 2.3 for levels 1/2/3.
- Starting resources: gold 200 / wood 500 / stone 300 / crystal 0.

### Save format
Single JSON at `Application.persistentDataPath/game_state.json`. Versioned
(currently v3). Corrupt file is backed up and the player starts fresh; a
second file `game_state.json.corrupt.<timestamp>` is written.

Version history:
- v1: initial (buildings, army, heroes, stages, resources)
- v2: adds offline-tick bookkeeping (`lastTickUnixSeconds`) — v1 saves treated
  as "just started" (no bonus from before the update)
- v3: adds missions/achievements — `claimedMissions`, `claimedAchievements`
  (one-time claims) and `totalCrystalEarned` (cumulative crystal granted by
  production, offline catch-up, stage rewards and objective claims). Menu
  grants nothing by default; the v3 baseline uses the current crystal balance.

### Missions & Achievements
Data-driven: `Assets/Resources/Game/Content/missions.json` (6 missions) and
`achievements.json` (6 achievements). Kinds measured against live state:
`buildings_built` (excludes the keep), `kingdom_level` (keep level),
`units_trained` (army never decreases), `heroes_recruited` (count of unlocked
heroes), `crystal_earned` (cumulative crystal paid out), `stages_won`
(completed stages), `stone_and_wood_dense` (current wood + stone stock).
Claims are one-time, never double-granted, and capped by storage. Claiming is
performed strictly — incomplete, unknown or already-claimed objectives never
grant.

### Tutorial
Pure-logic `TutorialController` derives 5 steps from live state — build a
building, recruit a unit, recruit a hero, clear stage 1, claim a mission.
Steps are never stored in the save and never reopen once done.

## Why data files and not scattered constants
- Tuning a balance constant is a one-line text edit.
- A misconfigured file is caught by `python3 tools/validate_content.py`
  before the game ever loads it.
- Future content updates replace whole JSON packs with a manifest check,
  not a code change.
