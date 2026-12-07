using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    // ---- Serializable state --------------------------------------------------

    [Serializable]
    public class GameBuildingInstance
    {
        public string id;
        public int level;
        public long health;
        public bool unlocked;
    }

    [Serializable]
    public class GameArmyUnitInstance
    {
        public string unitId;
        public int level;
        public int count;
    }

    [Serializable]
    public class GameHeroInstance
    {
        public string heroId;
        public int level;
        public bool unlocked;
    }

    [Serializable]
    public class GameSettings
    {
        public bool sfxEnabled = true;
        public bool musicEnabled = true;
        public float masterVolume = 0.8f;
    }

    [Serializable]
    public class GameStateData
    {
        public int version = 1;
        public bool initialized = false;
        public long gold = 0;
        public long wood = 0;
        public long stone = 0;
        public long crystal = 0;
        public List<GameBuildingInstance> buildings = new List<GameBuildingInstance>();
        public List<GameArmyUnitInstance> army = new List<GameArmyUnitInstance>();
        public List<GameHeroInstance> heroes = new List<GameHeroInstance>();
        public List<string> completedStages = new List<string>();
        public List<string> claimedMissions = new List<string>();
        public List<string> claimedAchievements = new List<string>();
        public long totalCrystalEarned = 0;
        public GameSettings settings = new GameSettings();
        public long lastTickUnixSeconds = 0;
    }

    /// <summary>
    /// Versioned, resilient, offline game-state save. Keeps the save at
    /// persistentDataPath/game_state.json. Handles corrupt files by keeping a
    /// backup and starting fresh — never crashes gameplay.
    /// </summary>
    public static class GameState
    {
        private const int CurrentVersion = 4;

        /// <summary>Test hook: overrides the save path (unit tests).</summary>
        internal static string FilePathOverride;

        public static string FilePath =>
            FilePathOverride ?? Path.Combine(Application.persistentDataPath, "game_state.json");

        public static GameStateData Data;

        /// <summary>Migrations: from version N → N+1. v1→v2 adds offline tick bookkeeping.</summary>
        private static readonly Dictionary<int, Action<GameStateData>> Migrations = new Dictionary<int, Action<GameStateData>>
        {
            {
                1,
                d =>
                {
                    // v2 adds the offline-tick bookkeeping field. Old saves (v1)
                    // lack it; treat them as "just started" — no offline bonus
                    // from before the update.
                    if (d.lastTickUnixSeconds <= 0)
                        d.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
            },
            {
                2,
                d =>
                {
                    // v3 adds missions/achievements: claimed-tracking and the cumulative
                    // crystal-earned counter. Old saves grant nothing by default.
                    d.claimedMissions = d.claimedMissions ?? new List<string>();
                    d.claimedAchievements = d.claimedAchievements ?? new List<string>();
                    if (d.totalCrystalEarned <= 0)
                        d.totalCrystalEarned = d.crystal; // best-effort baseline: already-earned crystal counts
                }
            },
            {
                3,
                d =>
                {
                    // v4 records whether the first-install state was seeded.
                    // Preserve existing progress; an empty/zeroed legacy save is
                    // initialized once by GameManager after content loads.
                    d.initialized =
                        (d.buildings != null && d.buildings.Any(b => b != null && b.id == "keep" && b.unlocked)) ||
                        (d.army != null && d.army.Any(a => a != null && a.count > 0)) ||
                        (d.heroes != null && d.heroes.Any(h => h != null && h.unlocked)) ||
                        (d.completedStages != null && d.completedStages.Count > 0) ||
                        d.gold > 0 || d.wood > 0 || d.stone > 0 || d.crystal > 0;
                }
            }
        };

        public static void Load()
        {
            Data = new GameStateData();
            try
            {
                if (!File.Exists(FilePath))
                {
                    Data = NewState(Data);
                    return;
                }

                var json = File.ReadAllText(FilePath);
                var parsed = JsonUtility.FromJson<GameStateData>(json);
                if (parsed == null)
                {
                    Debug.LogWarning("[GameState] Parse returned null — starting fresh");
                    BackupCorruptFile();
                    Data = NewState(Data);
                    return;
                }

                // Backfill missing fields from older versions
                Backfill(parsed);

                // Apply migrations from the saved version up to the current one.
                if (parsed.version < CurrentVersion)
                {
                    for (int v = parsed.version; v < CurrentVersion; v++)
                        Migrate(parsed, v);
                }
                else if (parsed.version > CurrentVersion)
                {
                    Debug.LogWarning($"[GameState] Save version {parsed.version} is newer than supported {CurrentVersion} — loading as-is without migration.");
                }

                Data = parsed;
                Data = NewStateDefaults(Data);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameState] Load failed ({e.Message}) — starting fresh.");
                BackupCorruptFile();
                Data = NewState(Data);
            }
        }

        private static void Backfill(GameStateData d)
        {
            d.buildings = d.buildings ?? new List<GameBuildingInstance>();
            d.army = d.army ?? new List<GameArmyUnitInstance>();
            d.heroes = d.heroes ?? new List<GameHeroInstance>();
            d.completedStages = d.completedStages ?? new List<string>();
            d.settings = d.settings ?? new GameSettings();
        }

        private static void Migrate(GameStateData data, int fromVersion)
        {
            if (Migrations.TryGetValue(fromVersion, out var fn))
            {
                fn(data);
                data.version = fromVersion + 1;
                Debug.Log($"[GameState] migrated state from v{fromVersion}");
            }
        }

        private static void BackupCorruptFile()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var backup = FilePath + ".corrupt." + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                    File.Copy(FilePath, backup, true);
                    Debug.LogWarning($"[GameState] corrupt save backed up to {Path.GetFileName(backup)}");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameState] failed to back up corrupt save: {e.Message}");
            }
        }

        private static GameStateData NewState(GameStateData d) => NewStateDefaults(d ?? new GameStateData());

        private static GameStateData NewStateDefaults(GameStateData d)
        {
            if (d == null) return new GameStateData();
            d.settings = d.settings ?? new GameSettings();
            d.buildings = d.buildings ?? new List<GameBuildingInstance>();
            d.army = d.army ?? new List<GameArmyUnitInstance>();
            d.heroes = d.heroes ?? new List<GameHeroInstance>();
            d.completedStages = d.completedStages ?? new List<string>();
            d.claimedMissions = d.claimedMissions ?? new List<string>();
            d.claimedAchievements = d.claimedAchievements ?? new List<string>();
            d.version = CurrentVersion;
            return d;
        }

        public static void Save()
        {
            if (Data == null) return;
            try
            {
                Data.version = CurrentVersion;
                var json = JsonUtility.ToJson(Data, prettyPrint: true);
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                File.Move(tmp, FilePath, true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameState] Save failed: {e.Message}");
            }
        }

        /// <summary>Fresh state with economy starting resources.</summary>
        public static void InitializeNewGameFromEconomy(EconomyConfig economy)
        {
            if (Data == null) Data = new GameStateData();
            if (economy == null) return;

            bool hasProgress =
                (Data.buildings != null && Data.buildings.Any(b => b != null && b.id != "keep" && b.unlocked)) ||
                (Data.army != null && Data.army.Any(a => a != null && a.count > 0)) ||
                (Data.heroes != null && Data.heroes.Any(h => h != null && h.unlocked)) ||
                (Data.completedStages != null && Data.completedStages.Count > 0);

            bool hasResources = Data.gold > 0 || Data.wood > 0 || Data.stone > 0 || Data.crystal > 0;
            if (!hasProgress && !hasResources && economy.startingResources != null)
            {
                Data.gold = economy.startingResources.gold;
                Data.wood = economy.startingResources.wood;
                Data.stone = economy.startingResources.stone;
                Data.crystal = economy.startingResources.crystal;
            }

            Data.buildings = Data.buildings ?? new List<GameBuildingInstance>();
            if (!Data.buildings.Any(b => b != null && b.id == "keep" && b.unlocked))
                Data.buildings.Add(new GameBuildingInstance { id = "keep", level = 1, health = 900, unlocked = true });

            Data.claimedMissions = Data.claimedMissions ?? new List<string>();
            Data.claimedAchievements = Data.claimedAchievements ?? new List<string>();
            Data.army = Data.army ?? new List<GameArmyUnitInstance>();
            Data.heroes = Data.heroes ?? new List<GameHeroInstance>();
            Data.completedStages = Data.completedStages ?? new List<string>();
            Data.settings = Data.settings ?? new GameSettings();
            Data.version = CurrentVersion;
            if (Data.lastTickUnixSeconds <= 0)
                Data.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Data.initialized = true;
            Save();
        }

        // ---- Resources --------------------------------------------------------

        public static ResourceAmount CurrentResources()
        {
            if (Data == null) return ResourceAmount.Zero();
            return new ResourceAmount { gold = Data.gold, wood = Data.wood, stone = Data.stone, crystal = Data.crystal };
        }

        public static bool TryAddResources(ResourceAmount amount, ResourceAmount caps)
        {
            if (Data == null || amount == null) return false;
            var current = CurrentResources();
            var capped = GameEconomy.AddCapped(current, amount, caps);
            Data.gold = capped.gold;
            Data.wood = capped.wood;
            Data.stone = capped.stone;
            Data.crystal = capped.crystal;
            Save();
            return true;
        }

        // ---- Buildings ---------------------------------------------------------

        public static GameBuildingInstance GetBuildingInstance(string id)
        {
            return Data?.buildings?.FirstOrDefault(b => b.id == id);
        }

        public static bool IsBuildingUnlocked(string id)
        {
            var b = GetBuildingInstance(id);
            return b != null && b.unlocked;
        }

        /// <summary>Builds a building for the first time.</summary>
        public static bool TryBuildBuilding(BuildingDefinition def, EconomyConfig economy)
        {
            if (def == null || Data == null || economy == null) return false;
            if (IsBuildingUnlocked(def.id)) return false;

            var cost = def.Level(1)?.cost;
            if (cost == null) return false;

            var current = CurrentResources();
            if (!GameEconomy.CanAfford(current, cost)) return false;

            var paid = GameEconomy.Pay(current, cost);
            Data.gold = paid.gold; Data.wood = paid.wood; Data.stone = paid.stone; Data.crystal = paid.crystal;

            Data.buildings.Add(new GameBuildingInstance { id = def.id, level = 1, health = def.Level(1).health, unlocked = true });
            Save();
            return true;
        }

        /// <summary>Upgrades an existing building one level.</summary>
        public static bool TryUpgradeBuilding(BuildingDefinition def, int targetLevel)
        {
            if (def == null || Data == null) return false;
            var b = GetBuildingInstance(def.id);
            if (b == null || !b.unlocked) return false;
            if (targetLevel <= b.level) return false;
            if (targetLevel > def.maxLevel) return false;

            var lv = def.Level(targetLevel);
            if (lv == null) return false;

            var current = CurrentResources();
            if (!GameEconomy.CanAfford(current, lv.cost)) return false;

            var paid = GameEconomy.Pay(current, lv.cost);
            Data.gold = paid.gold; Data.wood = paid.wood; Data.stone = paid.stone; Data.crystal = paid.crystal;

            b.level = targetLevel;
            b.health = lv.health;
            Save();
            return true;
        }

        // ---- Army ------------------------------------------------------------

        /// <summary>Recruits a unit for the first time (or tops up count).</summary>
        public static bool TrainUnit(UnitDefinition unit, int level, int count)
        {
            if (unit == null || Data == null || count < 1) return false;
            var lv = unit.Level(level);
            if (lv == null) return false;

            var current = CurrentResources();
            var cost = lv.cost.Copy();
            cost.gold = cost.gold * count;
            cost.wood = cost.wood * count;
            cost.stone = cost.stone * count;
            cost.crystal = cost.crystal * count;

            if (!GameEconomy.CanAfford(current, cost)) return false;

            var paid = GameEconomy.Pay(current, cost);
            Data.gold = paid.gold; Data.wood = paid.wood; Data.stone = paid.stone; Data.crystal = paid.crystal;

            var existing = Data.army.FirstOrDefault(a => a.unitId == unit.id && a.level == level);
            if (existing != null) existing.count += count;
            else Data.army.Add(new GameArmyUnitInstance { unitId = unit.id, level = level, count = count });
            Save();
            return true;
        }

        public static int ArmyTotal() => Data?.army?.Sum(a => a.count) ?? 0;

        // ---- Heroes ------------------------------------------------------------

        /// <summary>Recruits a hero for the first time (or levels him up).</summary>
        public static bool RecruitHero(HeroDefinition hero, int targetLevel)
        {
            if (hero == null || Data == null) return false;
            var lv = hero.Level(targetLevel);
            if (lv == null) return false;

            var existing = Data.heroes.FirstOrDefault(h => h.heroId == hero.id);
            if (existing != null && !existing.unlocked) return false; // already locked? treat as fresh
            if (existing != null && existing.level >= targetLevel) return false;

            var current = CurrentResources();
            if (!GameEconomy.CanAfford(current, lv.cost)) return false;

            var paid = GameEconomy.Pay(current, lv.cost);
            Data.gold = paid.gold; Data.wood = paid.wood; Data.stone = paid.stone; Data.crystal = paid.crystal;

            if (existing != null)
            {
                existing.level = targetLevel;
            }
            else
            {
                Data.heroes.Add(new GameHeroInstance { heroId = hero.id, level = targetLevel, unlocked = true });
            }
            Save();
            return true;
        }

        public static GameHeroInstance GetHeroInstance(string heroId)
        {
            return Data?.heroes?.FirstOrDefault(h => h.heroId == heroId);
        }

        // ---- Missions & Achievements ------------------------------------------

        /// <summary>
        /// Snapshot of every value the objectives measure. Pure — no side effects.
        /// "buildings_built" intentionally excludes the keep (it is built by
        /// default) so the mission measures *additional* buildings.
        /// </summary>
        public static ObjectiveSnapshot BuildObjectiveSnapshot()
        {
            if (Data == null) return new ObjectiveSnapshot();
            int keepLevel = GetBuildingInstance("keep")?.level ?? 0;
            int buildingsBuilt = (Data.buildings ?? new List<GameBuildingInstance>())
                .Count(b => b.id != "keep" && b.unlocked);
            int units = Data.army?.Sum(a => a.count) ?? 0;
            int heroes = Data.heroes?.Count(h => h.unlocked) ?? 0;
            int stages = Data.completedStages?.Count ?? 0;
            long stoneAndWood = Data.stone + Data.wood;
            return new ObjectiveSnapshot(keepLevel, buildingsBuilt, units, heroes, stages, Data.totalCrystalEarned, stoneAndWood);
        }

        /// <summary>
        /// Records crystal that was granted (production, offline catch-up, stage
        /// rewards, objective claims). Never subtracts. Does not save — the caller owns persistence.
        /// </summary>
        public static void TrackCrystalEarned(long amount)
        {
            if (Data == null || amount <= 0) return;
            Data.totalCrystalEarned += amount;
        }

        /// <summary>
        /// Claims a mission or achievement exactly once. Strict rules:
        ///  - the objective must be complete (measured against live state)
        ///  - it must not already be claimed (never double-grant)
        ///  - storage caps bound the reward (no inflation)
        ///  - requires a valid economy config (never silently grants with no caps)
        /// Returns true when the claim succeeded.
        /// </summary>
        public static bool ClaimObjective(ObjectiveDefinition def, bool isAchievement, EconomyConfig economy)
        {
            if (def == null || Data == null) return false;
            if (economy == null || economy.storageCaps == null) return false;

            var claimed = isAchievement ? Data.claimedAchievements : Data.claimedMissions;
            if (claimed == null || claimed.Contains(def.id)) return false;

            var snapshot = BuildObjectiveSnapshot();
            if (!ObjectiveSystem.IsComplete(def, snapshot)) return false;

            var current = CurrentResources();
            var capped = GameEconomy.AddCapped(current, def.reward, economy.storageCaps);
            long grantedCrystal = capped.crystal - current.crystal;

            Data.gold = capped.gold;
            Data.wood = capped.wood;
            Data.stone = capped.stone;
            Data.crystal = capped.crystal;
            claimed.Add(def.id);
            TrackCrystalEarned(grantedCrystal);
            Save();
            return true;
        }

        /// <summary>True when the objective is fully complete and not yet claimed.</summary>
        public static bool IsObjectiveClaimable(ObjectiveDefinition def, bool isAchievement)
        {
            if (def == null || Data == null) return false;
            var claimed = isAchievement ? Data.claimedAchievements : Data.claimedMissions;
            if (claimed != null && claimed.Contains(def.id)) return false;
            var snapshot = BuildObjectiveSnapshot();
            return ObjectiveSystem.IsComplete(def, snapshot);
        }

        /// <summary>Number of missions and achievements reachable to claim right now.</summary>
        public static (int MissionsToClaim, int AchievementsToClaim) ClaimableObjectives(MissionCatalogue missions, AchievementCatalogue achievements)
        {
            int m = 0, a = 0;
            if (missions != null && achievements != null)
            {
                foreach (var def in missions.missions) if (IsObjectiveClaimable(def, false)) m++;
                foreach (var def in achievements.achievements) if (IsObjectiveClaimable(def, true)) a++;
            }
            return (m, a);
        }

        // ---- Campaign ------------------------------------------------------------

        public static bool StageCompleted(string stageId)
        {
            return Data?.completedStages?.Contains(stageId) == true;
        }

        /// <summary>Marks a stage complete and grants its rewards.</summary>
        public static bool CompleteStage(StageDefinition stage, EconomyConfig economy)
        {
            if (stage == null || Data == null) return false;
            if (StageCompleted(stage.id)) return false; // never double-reward

            var current = CurrentResources();
            var capped = GameEconomy.AddCapped(current, stage.rewards, economy?.storageCaps);
            long grantedCrystal = capped.crystal - current.crystal;
            Data.gold = capped.gold; Data.wood = capped.wood; Data.stone = capped.stone; Data.crystal = capped.crystal;
            TrackCrystalEarned(grantedCrystal);
            Data.completedStages.Add(stage.id);
            Save();
            return true;
        }
    }
}
