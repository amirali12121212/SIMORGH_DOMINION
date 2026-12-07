using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimorghDominion.Game;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Tests
{
    /// <summary>
    /// EditMode tests for the gameplay data layer. Pure-logic coverage:
    /// economy math, state persistence, building/army/hero/stage rules.
    /// Run inside Unity Editor / PlayMode (no test runner here).
    /// </summary>
    public class GameLogicTests
    {
        private static string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "simorgh-game-test-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_tempDir);

            GameState.FilePathOverride = Path.Combine(_tempDir, "game_state.json");
            GameState.Load(); // fresh in-memory state from the (fresh) temp file

            // Minimal synthetic economy — deterministic, not shipped.
            var econ = new EconomyConfig
            {
                storageCaps = new ResourceAmount { gold = 5000, wood = 10000, stone = 10000, crystal = 50000 },
                startingResources = new ResourceAmount { gold = 200, wood = 500, stone = 300, crystal = 0 },
                productionTickSec = 10,
                maxOfflineSec = 120,
                productionScale = new List<ProductionTier>
                {
                    new ProductionTier { level = 1, scale = 1.0f },
                    new ProductionTier { level = 2, scale = 1.6f },
                    new ProductionTier { level = 3, scale = 2.3f }
                }
            };

            GameState.Data.gold = econ.startingResources.gold;
            GameState.Data.wood = econ.startingResources.wood;
            GameState.Data.stone = econ.startingResources.stone;
            GameState.Data.crystal = econ.startingResources.crystal;
        }

        [TearDown]
        public void TearDown()
        {
            GameState.FilePathOverride = null;
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); }
            catch { /* best-effort cleanup */ }
        }

        // ---- Economy --------------------------------------------------------

        [Test]
        public void CanAfford_ExactAndOverflow()
        {
            var have = new ResourceAmount { gold = 100, wood = 50, stone = 0, crystal = 0 };
            var cost = new ResourceAmount { gold = 100, wood = 50, stone = 0, crystal = 0 };
            Assert.True(GameEconomy.CanAfford(have, cost));

            var costOver = new ResourceAmount { gold = 101, wood = 50, stone = 0, crystal = 0 };
            Assert.False(GameEconomy.CanAfford(have, costOver));
        }

        [Test]
        public void Pay_SubtractsAndClamps()
        {
            var have = new ResourceAmount { gold = 100, wood = 50, stone = 30, crystal = 10 };
            var cost = new ResourceAmount { gold = 300, wood = 20, stone = 5, crystal = 99 };
            var result = GameEconomy.Pay(have, cost);
            Assert.AreEqual(0L, result.gold);
            Assert.AreEqual(30L, result.wood);
            Assert.AreEqual(25L, result.stone);
            Assert.AreEqual(0L, result.crystal);
        }

        [Test]
        public void AddCapped_RespectsStorageCaps()
        {
            var current = new ResourceAmount { gold = 4900, wood = 9000, stone = 300, crystal = 100 };
            var amount = new ResourceAmount { gold = 500, wood = 500, stone = 500, crystal = 500 };
            var caps = new ResourceAmount { gold = 5000, wood = 10000, stone = 10000, crystal = 50000 };
            var result = GameEconomy.AddCapped(current, amount, caps);
            Assert.AreEqual(5000L, result.gold, "gold must be capped at 5000");
            Assert.AreEqual(10000L, result.wood, "wood must be capped at 10000");
            Assert.AreEqual(800L, result.stone);
            Assert.AreEqual(600L, result.crystal);
        }

        [Test]
        public void ProductionFor_ScalesByLevel()
        {
            var def = new BuildingDefinition
            {
                id = "woodmill",
                maxLevel = 3,
                levels = new List<BuildingLevel>
                {
                    new BuildingLevel { level = 1, production = new ResourceAmount { wood = 5 }, health = 400 },
                    new BuildingLevel { level = 2, production = new ResourceAmount { wood = 12 }, health = 600 },
                    new BuildingLevel { level = 3, production = new ResourceAmount { wood = 25 }, health = 900 }
                }
            };
            var economy = new EconomyConfig
            {
                productionScale = new List<ProductionTier>
                {
                    new ProductionTier { level = 1, scale = 1.0f },
                    new ProductionTier { level = 2, scale = 1.5f },
                    new ProductionTier { level = 3, scale = 2.0f }
                }
            };
            Assert.AreEqual(5L, GameEconomy.ProductionFor(def, 1, economy).wood);
            Assert.AreEqual(18L, GameEconomy.ProductionFor(def, 2, economy).wood);
            Assert.AreEqual(50L, GameEconomy.ProductionFor(def, 3, economy).wood);
        }

        // ---- Buildings ------------------------------------------------------

        [Test]
        public void BuildBuilding_DeductsResourcesAndMarksUnlocked()
        {
            var def = new BuildingDefinition
            {
                id = "woodmill",
                maxLevel = 2,
                levels = new List<BuildingLevel>
                {
                    new BuildingLevel { level = 1, cost = new ResourceAmount { wood = 80, stone = 60 }, health = 400 },
                    new BuildingLevel { level = 2, cost = new ResourceAmount { wood = 250, stone = 150 }, health = 600 }
                }
            };

            var before = GameState.CurrentResources();
            Assert.True(GameState.TryBuildBuilding(def, null));

            var after = GameState.CurrentResources();
            Assert.AreEqual(before.wood - 80, after.wood);
            Assert.AreEqual(before.stone - 60, after.stone);
            Assert.True(GameState.IsBuildingUnlocked("woodmill"));
        }

        [Test]
        public void BuildBuilding_FailsWhenInsufficientResources()
        {
            GameState.Data.wood = 10; // too few
            GameState.Data.stone = 10;

            var def = new BuildingDefinition
            {
                id = "quarry",
                maxLevel = 1,
                levels = new List<BuildingLevel>
                {
                    new BuildingLevel { level = 1, cost = new ResourceAmount { stone = 500 }, health = 400 }
                }
            };

            Assert.False(GameState.TryBuildBuilding(def, null));
            Assert.False(GameState.IsBuildingUnlocked("quarry"));
        }

        [Test]
        public void UpgradeBuilding_OnlyForward()
        {
            var def = new BuildingDefinition
            {
                id = "goldvault",
                maxLevel = 2,
                levels = new List<BuildingLevel>
                {
                    new BuildingLevel { level = 1, cost = new ResourceAmount { gold = 40 }, health = 500 },
                    new BuildingLevel { level = 2, cost = new ResourceAmount { gold = 120, stone = 120 }, health = 750 }
                }
            };
            GameState.Data.gold = 1000;
            GameState.Data.stone = 500;
            Assert.True(GameState.TryBuildBuilding(def, null));

            // same level — no-op
            Assert.False(GameState.TryUpgradeBuilding(def, 1));
            // level 2 — should succeed
            Assert.True(GameState.TryUpgradeBuilding(def, 2));
            // already at 2 — must fail
            Assert.False(GameState.TryUpgradeBuilding(def, 2));
        }

        // ---- Save round-trip --------------------------------------------------

        [Test]
        public void Save_Reload_RoundTrips()
        {
            GameState.Data.gold = 777;
            GameState.Data.wood = 888;
            GameState.Data.buildings.Add(new GameBuildingInstance { id = "keep", level = 2, health = 1300, unlocked = true });
            GameState.Save();

            // Fresh in-memory state
            GameState.Data = new GameStateData();
            GameState.Load();

            Assert.AreEqual(777L, GameState.Data.gold);
            Assert.AreEqual(888L, GameState.Data.wood);
            Assert.AreEqual(1, GameState.Data.buildings.Count);
            Assert.AreEqual("keep", GameState.Data.buildings[0].id);
            Assert.AreEqual(2, GameState.Data.buildings[0].level);
        }

        [Test]
        public void CorruptSave_StartsFreshAndBacksUp()
        {
            File.WriteAllText(GameState.FilePath, "{ not valid json");
            GameState.Data = new GameStateData();
            GameState.Load();

            // Fresh defaults — must not throw or crash
            Assert.IsNotNull(GameState.Data);
            Assert.AreEqual(0L, GameState.Data.gold);

            // A backup file must have been written
            var corruptFiles = Directory.GetFiles(_tempDir, "game_state.json.corrupt.*");
            Assert.Greater(corruptFiles.Length, 0);
        }

        [Test]
        public void NewInstall_SeedsStartingResourcesAndKeepOnce()
        {
            GameState.Data = new GameStateData();
            var economy = new EconomyConfig
            {
                startingResources = new ResourceAmount { gold = 250, wood = 600, stone = 350, crystal = 5 }
            };

            GameState.InitializeNewGameFromEconomy(economy);

            Assert.True(GameState.Data.initialized);
            Assert.AreEqual(250L, GameState.Data.gold);
            Assert.AreEqual(600L, GameState.Data.wood);
            Assert.AreEqual(350L, GameState.Data.stone);
            Assert.AreEqual(5L, GameState.Data.crystal);
            Assert.True(GameState.IsBuildingUnlocked("keep"));
            Assert.AreEqual(1, GameState.GetBuildingInstance("keep").level);
        }

        [Test]
        public void Initialization_PreservesExistingProgressAndResources()
        {
            GameState.Data = new GameStateData
            {
                gold = 777,
                wood = 888,
                stone = 999,
                crystal = 12,
                buildings = new List<GameBuildingInstance>
                {
                    new GameBuildingInstance { id = "woodmill", level = 1, health = 400, unlocked = true }
                }
            };
            var economy = new EconomyConfig
            {
                startingResources = new ResourceAmount { gold = 200, wood = 500, stone = 300, crystal = 0 }
            };

            GameState.InitializeNewGameFromEconomy(economy);

            Assert.True(GameState.Data.initialized);
            Assert.AreEqual(777L, GameState.Data.gold);
            Assert.AreEqual(888L, GameState.Data.wood);
            Assert.AreEqual(999L, GameState.Data.stone);
            Assert.AreEqual(12L, GameState.Data.crystal);
            Assert.True(GameState.IsBuildingUnlocked("keep"));
            Assert.True(GameState.IsBuildingUnlocked("woodmill"));
        }

        // ---- Campaign ----------------------------------------------------------

        [Test]
        public void StageCompletion_GrantsOneTimeRewardOnly()
        {
            var stage = new StageDefinition
            {
                id = "stage_1",
                difficulty = 1,
                rewards = new ResourceAmount { gold = 100, wood = 50, stone = 25, crystal = 10 },
                enemies = new List<EnemyProfile>()
            };

            GameState.Data.gold = 100; // plenty for both
            GameState.Data.wood = 100;
            GameState.Data.stone = 100;
            GameState.Data.crystal = 0;

            Assert.True(GameState.CompleteStage(stage, null));
            var goldAfterFirst = GameState.Data.gold;
            Assert.AreEqual(200L, goldAfterFirst);

            // Second call must be idempotent — no double grant
            Assert.False(GameState.CompleteStage(stage, null));
            Assert.AreEqual(goldAfterFirst, GameState.Data.gold);

            // Stage recorded as completed
            Assert.True(GameState.StageCompleted("stage_1"));
        }

        [Test]
        public void Resources_NeverExceedCapsAfterStageReward()
        {
            var stage = new StageDefinition
            {
                id = "stage_2",
                difficulty = 2,
                rewards = new ResourceAmount { gold = 5000, wood = 5000, stone = 5000, crystal = 5000 },
                enemies = new List<EnemyProfile>()
            };
            var economy = new EconomyConfig
            {
                storageCaps = new ResourceAmount { gold = 5000, wood = 10000, stone = 10000, crystal = 50000 }
            };

            GameState.Data.gold = 4990;
            GameState.Data.wood = 9900;
            GameState.Data.stone = 9900;
            GameState.Data.crystal = 4990;

            GameState.CompleteStage(stage, economy);
            Assert.AreEqual(5000L, GameState.Data.gold);
            Assert.AreEqual(10000L, GameState.Data.wood);
            Assert.AreEqual(10000L, GameState.Data.stone);
            Assert.AreEqual(9990L, GameState.Data.crystal, "crystal cap is 50000 — only storage cap applied (5000 reward)");
        }

        // ---- Army / heroes ----------------------------------------------------

        [Test]
        public void TrainUnit_AddsAndCaps()
        {
            var unit = new UnitDefinition
            {
                id = "foot",
                levels = new List<UnitLevel>
                {
                    new UnitLevel { level = 1, health = 120, attack = 18, speed = 1.0f, cost = new ResourceAmount { gold = 30, wood = 20 } }
                }
            };

            GameState.Data.gold = 200;
            GameState.Data.wood = 500;
            Assert.True(GameState.TrainUnit(unit, 1, 2));

            // Cost applied
            Assert.AreEqual(200 - 60, GameState.Data.gold);
            Assert.AreEqual(500 - 40, GameState.Data.wood);

            // Army total updated
            Assert.AreEqual(2, GameState.ArmyTotal());
            Assert.AreEqual(2, GameState.Data.army[0].count);
        }

        [Test]
        public void RecruitHero_OnceAndOnlyUpgradesFurther()
        {
            var hero = new HeroDefinition
            {
                id = "simorgh",
                levels = new List<HeroLevel>
                {
                    new HeroLevel { level = 1, health = 400, attack = 55, speed = 1.1f, cost = new ResourceAmount { gold = 300 } },
                    new HeroLevel { level = 2, health = 600, attack = 85, speed = 1.15f, cost = new ResourceAmount { gold = 700 } }
                }
            };

            GameState.Data.gold = 1000;
            Assert.True(GameState.RecruitHero(hero, 1));
            Assert.AreEqual(700L, GameState.Data.gold);

            // Already at level 1 — same-level re-recruit must fail
            Assert.False(GameState.RecruitHero(hero, 1));

            // Level 2 — should succeed
            Assert.True(GameState.RecruitHero(hero, 2));
            Assert.AreEqual(0L, GameState.Data.gold);
        }
    }
}
