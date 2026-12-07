using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Resolves a full game-session state: economy, buildings, army, heroes,
    /// stages — loaded from the JSON content packs at runtime.
    /// Mirrors the data files but keeps them as the single source of truth for
    /// balance. Pure logic, no UI.
    /// </summary>
    public class GameRuntime
    {
        public ResourceCatalogue Resources { get; private set; }
        public BuildingCatalogue Buildings { get; private set; }
        public UnitCatalogue Units { get; private set; }
        public HeroCatalogue Heroes { get; private set; }
        public StageCatalogue Stages { get; private set; }
        public EconomyConfig Economy { get; private set; }
        public MissionCatalogue Missions { get; private set; }
        public AchievementCatalogue Achievements { get; private set; }

        public void LoadOrReset()
        {
            // Content-pack manifest check first — never run with corrupted packs.
            if (!ContentPackManager.LoadAndValidate())
            {
                Debug.LogError("[GameRuntime] Content pack invalid — refusing to continue.");
                return;
            }

            Resources = ContentLoader.LoadResources();
            Buildings = ContentLoader.LoadBuildings();
            Units = ContentLoader.LoadUnits();
            Heroes = ContentLoader.LoadHeroes();
            Stages = ContentLoader.LoadStages();
            Economy = ContentLoader.LoadEconomy();
            Missions = ContentLoader.LoadMissions();
            Achievements = ContentLoader.LoadAchievements();

            if (Resources == null || Buildings == null || Units == null ||
                Heroes == null || Stages == null || Economy == null ||
                Missions == null || Achievements == null)
            {
                Debug.LogError("[GameRuntime] One or more content packs failed to load — game cannot continue safely.");
                return;
            }

            foreach (var b in Buildings.buildings)
            {
                foreach (var lv in b.levels)
                {
                    if (lv.production != null && (lv.production.gold < 0 || lv.production.wood < 0 || lv.production.stone < 0 || lv.production.crystal < 0))
                        Debug.LogWarning($"[GameRuntime] building '{b.id}' level {lv.level} has negative production");
                }
            }

            // Validate stages reference existing units
            var unitIds = new HashSet<string>(Units.units.Select(u => u.id));
            foreach (var s in Stages.stages)
            {
                foreach (var enemy in s.enemies)
                {
                    if (!unitIds.Contains(enemy.unitId))
                        Debug.LogWarning($"[GameRuntime] stage '{s.id}' references unknown unit '{enemy.unitId}'");
                }
            }
        }

        public bool IsContentValid => Resources != null && Buildings != null && Units != null &&
                                      Heroes != null && Stages != null && Economy != null &&
                                      Missions != null && Achievements != null;

        /// <summary>
        /// Test hook: sets all content packs directly, bypassing the Resources
        /// loader and manifest check. Used by EditMode tests. Never called in production.
        /// </summary>
        internal void SetForTest(ResourceCatalogue resources, BuildingCatalogue buildings, UnitCatalogue units,
                                 HeroCatalogue heroes, StageCatalogue stages, EconomyConfig economy)
        {
            Resources = resources;
            Buildings = buildings;
            Units = units;
            Heroes = heroes;
            Stages = stages;
            Economy = economy;
            Missions = new MissionCatalogue();
            Achievements = new AchievementCatalogue();
        }

        /// <summary>Test hook including missions/achievements. Never called in production.</summary>
        internal void SetForTest(ResourceCatalogue resources, BuildingCatalogue buildings, UnitCatalogue units,
                                 HeroCatalogue heroes, StageCatalogue stages, EconomyConfig economy,
                                 MissionCatalogue missions, AchievementCatalogue achievements)
        {
            Resources = resources;
            Buildings = buildings;
            Units = units;
            Heroes = heroes;
            Stages = stages;
            Economy = economy;
            Missions = missions;
            Achievements = achievements;
        }

        /// <summary>Produces the next 10-second resource tick from buildings.</summary>
        public ResourceAmount TickProduction()
        {
            if (Buildings == null || Economy == null || GameState.Data == null) return ResourceAmount.Zero();
            var total = ResourceAmount.Zero();
            foreach (var b in Buildings.buildings)
            {
                var instance = GameState.GetBuildingInstance(b.id);
                if (instance == null || !instance.unlocked || instance.level < 1) continue;
                var produced = GameEconomy.ProductionFor(b, instance.level, Economy);
                total.gold += produced.gold;
                total.wood += produced.wood;
                total.stone += produced.stone;
                total.crystal += produced.crystal;
            }
            if (total.IsZero()) return ResourceAmount.Zero();
            // Cap total production by the caps (no inflation)
            return GameEconomy.AddCapped(ResourceAmount.Zero(), total, Economy.storageCaps);
        }

        /// <summary>
        /// Applies the offline production catch-up: sum production for ticks
        /// elapsed since GameState.Data.lastTickUnixSeconds, capped by
        /// maxOfflineTicks/maxOfflineSec (economy.json), and caps the total by
        /// storage (no inflation). Updates lastTickUnixSeconds and saves.
        /// Returns the resources that were actually granted.
        /// </summary>
        public ResourceAmount ApplyOfflineTicks(long nowUnixSeconds)
        {
            if (Buildings == null || Economy == null || GameState.Data == null) return ResourceAmount.Zero();

            long last = GameState.Data.lastTickUnixSeconds;
            if (last <= 0) last = nowUnixSeconds; // nothing to catch up on

            long elapsed = nowUnixSeconds - last;
            if (elapsed <= 0) return ResourceAmount.Zero();

            int tickSec = Math.Max(1, Economy.productionTickSec);
            long ticks = elapsed / tickSec;
            long capByTime = Economy.maxOfflineSec > 0 ? Math.Max(0, Economy.maxOfflineSec / tickSec) : long.MaxValue;
            long capByTicks = Economy.maxOfflineTicks > 0 ? Economy.maxOfflineTicks : long.MaxValue;
            ticks = Math.Min(ticks, Math.Min(capByTime, capByTicks));
            if (ticks <= 0) return ResourceAmount.Zero();

            var perTick = TickProduction();
            if (perTick.IsZero()) return ResourceAmount.Zero();

            var raw = ResourceAmount.Zero();
            raw.gold = perTick.gold * ticks;
            raw.wood = perTick.wood * ticks;
            raw.stone = perTick.stone * ticks;
            raw.crystal = perTick.crystal * ticks;

            var before = GameState.CurrentResources();
            var capped = GameEconomy.AddCapped(before, raw, Economy.storageCaps);

            var granted = ResourceAmount.Zero();
            granted.gold = capped.gold - before.gold;
            granted.wood = capped.wood - before.wood;
            granted.stone = capped.stone - before.stone;
            granted.crystal = capped.crystal - before.crystal;

            GameState.Data.gold = capped.gold;
            GameState.Data.wood = capped.wood;
            GameState.Data.stone = capped.stone;
            GameState.Data.crystal = capped.crystal;
            GameState.TrackCrystalEarned(granted.crystal);
            GameState.Data.lastTickUnixSeconds = nowUnixSeconds;
            GameState.Save();
            return granted;
        }

        /// <summary>Resolves the enemy strength of a stage vs the player's army.</summary>
        public float EnemyPowerFor(string stageId)
        {
            var stage = ContentLoader.GetStage(Stages, stageId);
            if (stage == null || Units == null) return 0f;
            float power = 0f;
            foreach (var enemy in stage.enemies)
            {
                var unit = ContentLoader.GetUnit(Units, enemy.unitId);
                if (unit == null) continue;
                var lv = unit.Level(Mathf.Min(enemy.level, unit.levels.Count));
                if (lv == null) continue;
                power += enemy.count * (lv.health / 10f + lv.attack * 2f);
            }
            return power * stage.enemyStrength;
        }
    }
}
