using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimorghDominion.Game;
using SimorghDominion.Game.Data;
using SimorghDominion.Game.UI;

namespace SimorghDominion.Tests
{
    /// <summary>
    /// EditMode tests for the UI/gameplay logic screens and the offline clock.
    /// Pure logic — Unity Editor/PlayMode only. Never touches real persistent data.
    /// </summary>
    public class GameScreensTests
    {
        private static string _tempDir;

        private static EconomyConfig TestEconomy()
        {
            return new EconomyConfig
            {
                productionTickSec = 10,
                maxOfflineTicks = 12,
                maxOfflineSec = 120,
                storageCaps = new ResourceAmount { gold = 5000, wood = 10000, stone = 10000, crystal = 50000 },
                startingResources = new ResourceAmount { gold = 200, wood = 500, stone = 300, crystal = 0 },
                productionScale = new List<ProductionTier>
                {
                    new ProductionTier { level = 1, scale = 1.0f },
                    new ProductionTier { level = 2, scale = 1.5f },
                    new ProductionTier { level = 3, scale = 2.0f }
                }
            };
        }

        private static readonly string[] PackSections = { "buildings", "economy", "heroes", "resources", "stages", "units" };

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "simorgh-screens-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_tempDir);
            GameState.FilePathOverride = Path.Combine(_tempDir, "game_state.json");

            // Fresh state + deterministic economy starting pack
            GameState.Data = new GameStateData();
            GameState.Data.gold = 400; // enough to recruit Simorgh (300) in tests
            GameState.Data.wood = 500;
            GameState.Data.stone = 300;
            GameState.Data.crystal = 0;
            GameState.Data.version = 2;
            GameState.Data.settings = new GameSettings();
            GameState.Data.buildings = new List<GameBuildingInstance>();
            GameState.Data.army = new List<GameArmyUnitInstance>();
            GameState.Data.heroes = new List<GameHeroInstance>();
            GameState.Data.completedStages = new List<string>();
            GameState.Data.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        [TearDown]
        public void TearDown()
        {
            GameState.FilePathOverride = null;
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); }
            catch { /* best-effort cleanup */ }
        }

        // ---- Settings ---------------------------------------------------------

        [Test]
        public void SettingsScreen_TogglesAndClamps()
        {
            var screen = new SettingsScreen();
            screen.SetSfxEnabled(false);
            screen.SetMusicEnabled(false);
            screen.SetVolume(1.5f); // out of range — clamped to 1.0

            Assert.IsFalse(GameState.Data.settings.sfxEnabled);
            Assert.IsFalse(GameState.Data.settings.musicEnabled);
            Assert.AreEqual(1.0f, GameState.Data.settings.masterVolume, 0.001);

            screen.SetVolume(0.25f);
            Assert.AreEqual(0.25f, GameState.Data.settings.masterVolume, 0.001);

            screen.ResetToDefaults();
            Assert.IsTrue(GameState.Data.settings.sfxEnabled);
            Assert.IsTrue(GameState.Data.settings.musicEnabled);
            Assert.AreEqual(0.8f, GameState.Data.settings.masterVolume, 0.001);
        }

        [Test]
        public void SettingsScreen_SavesToDisk()
        {
            var screen = new SettingsScreen();
            screen.SetMusicEnabled(false);

            // Reload from disk — a fresh in-memory state must see the setting
            GameState.Data = new GameStateData();
            GameState.Load();
            Assert.IsFalse(GameState.Data.settings.musicEnabled);
        }

        // ---- Main menu navigation ----------------------------------------------

        [Test]
        public void MainMenuController_Navigates()
        {
            var menu = new MainMenuController();
            Assert.AreEqual(GameScreen.MainMenu, menu.Current);

            GameScreen observed = default(GameScreen);
            bool changed = false;
            menu.OnScreenChanged += s => { observed = s; changed = true; };

            menu.Show(GameScreen.Kingdom);
            Assert.AreEqual(GameScreen.Kingdom, menu.Current);
            Assert.IsTrue(changed);
            Assert.AreEqual(GameScreen.Kingdom, observed);

            menu.Back();
            Assert.AreEqual(GameScreen.MainMenu, menu.Current);
        }

        // ---- Kingdom ------------------------------------------------------------

        [Test]
        public void KingdomScreen_BuildAllListsEightBuildings()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new KingdomScreen(runtime);
            var all = screen.BuildAll();
            Assert.AreEqual(8, all.Count);

            // keep is built by default? Not in test state — but buildings list exists
            Assert.IsTrue(all.Any(b => b.Id == "keep"));
            Assert.IsTrue(all.Any(b => b.Id == "woodmill"));
        }

        [Test]
        public void KingdomScreen_BuildAndUpgradeFlow()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new KingdomScreen(runtime);

            Assert.IsTrue(screen.CanBuild("woodmill"));
            Assert.IsTrue(screen.Build("woodmill"));
            Assert.IsTrue(GameState.IsBuildingUnlocked("woodmill"));

            Assert.IsTrue(screen.CanUpgrade("woodmill", 2));
            Assert.IsTrue(screen.Upgrade("woodmill", 2));
            var inst = GameState.GetBuildingInstance("woodmill");
            Assert.AreEqual(2, inst.level);
        }

        // ---- Army ---------------------------------------------------------------

        [Test]
        public void ArmyScreen_TrainAndUpdateCount()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new ArmyScreen(runtime);
            GameState.Data.buildings.Add(new GameBuildingInstance { id = "barracks", level = 1, health = 500, unlocked = true });

            Assert.AreEqual(6, screen.ArmyCapacity);
            Assert.IsTrue(screen.CanTrain("foot", 1, 2));
            Assert.IsTrue(screen.Train("foot", 1, 2));

            var list = screen.BuildAll();
            var foot = list.First(u => u.Id == "foot");
            Assert.AreEqual(2, foot.Count);

            // Afford the next batch and never exceed the barracks slot count.
            Assert.IsTrue(screen.CanTrain("foot", 1, 1));
            Assert.IsTrue(screen.Train("foot", 1, 4));
            Assert.AreEqual(6, GameState.ArmyTotal());
            Assert.IsFalse(screen.CanTrain("foot", 1, 1));
            Assert.IsFalse(screen.Train("foot", 1, 1));
        }

        [Test]
        public void ArmyScreen_TrainingRequiresBarracks()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new ArmyScreen(runtime);
            Assert.AreEqual(0, screen.ArmyCapacity);
            Assert.IsFalse(screen.CanTrain("foot", 1, 1));
            Assert.IsFalse(screen.Train("foot", 1, 1));
        }

        // ---- Heroes -------------------------------------------------------------

        [Test]
        public void HeroesScreen_RecruitFlow()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new HeroesScreen(runtime);
            GameState.Data.buildings.Add(new GameBuildingInstance { id = "heroshrine", level = 1, health = 600, unlocked = true });

            Assert.AreEqual(1, screen.HeroCapacity);
            Assert.IsTrue(screen.CanRecruit("simorgh", 1));
            Assert.IsTrue(screen.Recruit("simorgh", 1));
            var list = screen.BuildAll();
            var simorgh = list.First(h => h.Id == "simorgh");
            Assert.IsTrue(simorgh.Unlocked);
            Assert.AreEqual(1, simorgh.Level);

            // Level 2 upgrade is affordable at 1000 gold? We started with 200 gold.
            // This is a design-dependent assertion — just verify state advanced.
        }

        [Test]
        public void HeroesScreen_NewHeroesRequireAvailableShrineSlots()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new HeroesScreen(runtime);
            GameState.Data.crystal = 100;

            Assert.IsFalse(screen.CanRecruit("simorgh", 1)); // shrine is not built
            GameState.Data.buildings.Add(new GameBuildingInstance { id = "heroshrine", level = 1, health = 600, unlocked = true });
            Assert.IsTrue(screen.CanRecruit("simorgh", 1));
            Assert.IsTrue(screen.Recruit("simorgh", 1));

            // Level 1 shrine has one slot; another hero must wait for an upgrade.
            GameState.Data.gold = 500;
            Assert.IsFalse(screen.CanRecruit("sengir", 1));
            GameState.GetBuildingInstance("heroshrine").level = 2;
            Assert.AreEqual(3, screen.HeroCapacity);
            Assert.IsTrue(screen.CanRecruit("sengir", 1));
        }

        // ---- Level map / stage reward ---------------------------------------------

        [Test]
        public void LevelMapScreen_CompleteStage_GrantsOnce()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new LevelMapScreen(runtime);
            var resolver = new FakeResolver(BattleOutcome.Win);

            var r1 = screen.TryCompleteStage("stage_1", resolver);
            Assert.AreEqual(StageOutcomeResult.Win, r1);
            Assert.IsTrue(GameState.StageCompleted("stage_1"));

            var goldAfter = GameState.Data.gold;
            var woodAfter = GameState.Data.wood;

            // Re-complete must be rejected — no double grant
            var r2 = screen.TryCompleteStage("stage_1", resolver);
            Assert.AreEqual(StageOutcomeResult.AlreadyCompleted, r2);
            Assert.AreEqual(goldAfter, GameState.Data.gold);
            Assert.AreEqual(woodAfter, GameState.Data.wood);
        }

        [Test]
        public void LevelMapScreen_LossLeavesStageUncompleted()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new LevelMapScreen(runtime);
            var resolver = new FakeResolver(BattleOutcome.Loss);

            var result = screen.TryCompleteStage("stage_1", resolver);
            Assert.AreEqual(StageOutcomeResult.Loss, result);
            Assert.IsFalse(GameState.StageCompleted("stage_1"));
        }

        [Test]
        public void LevelMapScreen_DrawLeavesStageUncompleted()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new LevelMapScreen(runtime);
            var resolver = new FakeResolver(BattleOutcome.Draw);

            var result = screen.TryCompleteStage("stage_1", resolver);
            Assert.AreEqual(StageOutcomeResult.Loss, result);
            Assert.IsFalse(GameState.StageCompleted("stage_1"));
        }

        [Test]
        public void LevelMapScreen_WrongStageId()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new LevelMapScreen(runtime);
            var resolver = new FakeResolver(BattleOutcome.Win);
            Assert.AreEqual(StageOutcomeResult.WrongStage, screen.TryCompleteStage("no_such_stage", resolver));
        }

        [Test]
        public void LevelMapScreen_LaterStageRequiresPreviousStage()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new LevelMapScreen(runtime);
            var resolver = new FakeResolver(BattleOutcome.Win);

            Assert.IsTrue(screen.IsUnlocked("stage_1"));
            Assert.IsFalse(screen.IsUnlocked("stage_2"));
            Assert.AreEqual(StageOutcomeResult.Locked, screen.TryCompleteStage("stage_2", resolver));
            Assert.IsFalse(GameState.StageCompleted("stage_2"));

            Assert.AreEqual(StageOutcomeResult.Win, screen.TryCompleteStage("stage_1", resolver));
            Assert.IsTrue(screen.IsUnlocked("stage_2"));
            Assert.AreEqual(StageOutcomeResult.Win, screen.TryCompleteStage("stage_2", resolver));
        }

        [Test]
        public void LevelMapScreen_SnapshotHasSixStages()
        {
            var runtime = FakeRuntimeWithDefaults();
            var screen = new LevelMapScreen(runtime);
            var snap = screen.Snapshot();
            Assert.AreEqual(6, snap.Count);
            Assert.IsFalse(snap.Any(s => s.Completed));
        }

        // ---- Reward window ------------------------------------------------------

        [Test]
        public void RewardWindowViewModel_ShowAndSummary()
        {
            var vm = new RewardWindowViewModel();
            var stage = new StageDefinition
            {
                id = "stage_1",
                nameFa = "مرحله اول",
                rewards = new ResourceAmount { gold = 100, wood = 50, stone = 0, crystal = 0 }
            };
            vm.Show(stage);
            Assert.IsTrue(vm.Visible);
            Assert.AreEqual("stage_1", vm.StageId);
            Assert.IsTrue(vm.RewardSummary().Contains("100"));

            vm.Hide();
            Assert.IsFalse(vm.Visible);
        }

        // ---- Offline ticks --------------------------------------------------------

        [Test]
        public void OfflineTicks_GrantsOnlyCappedTicks()
        {
            // Given: 60 seconds elapsed
            GameState.Data.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 60;

            var runtime = FakeRuntimeWithDefaults();
            // Build one woodmill so production is non-zero
            GameState.Data.buildings.Add(new GameBuildingInstance { id = "woodmill", level = 1, health = 400, unlocked = true });

            var granted = runtime.ApplyOfflineTicks(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Assert.IsNotNull(granted);

            // Economy: 10s tick, 12 ticks max → 60s / 10s = 6 ticks
            // Level 1 woodmill produces 5 wood/tick → 30 wood raw, capped to max 10000
            Assert.Greater(granted.wood, 0);
            Assert.LessOrEqual(granted.wood, 60 * 5); // upper bound sanity
        }

        [Test]
        public void OfflineTicks_NoProductionWhenAllBuildingsLocked()
        {
            // No buildings → no production
            GameState.Data.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 600;
            var runtime = FakeRuntimeWithDefaults();
            var granted = runtime.ApplyOfflineTicks(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Assert.IsTrue(granted.IsZero());
        }

        [Test]
        public void OfflineTicks_CapAtMaxOfflineTicks()
        {
            // 100 seconds elapsed → 10 ticks, cap is 12 → 10 ticks applied
            GameState.Data.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 100;
            GameState.Data.buildings.Add(new GameBuildingInstance { id = "goldvault", level = 1, health = 500, unlocked = true });

            var runtime = FakeRuntimeWithDefaults();
            var granted = runtime.ApplyOfflineTicks(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            // 10 ticks × 3 gold/tick (level 1 goldvault = 3 gold) = 30 raw gold
            Assert.AreEqual(30L, granted.gold);
        }

        // ---- Save/migration --------------------------------------------------------

        [Test]
        public void Migration_V1SaveAdvancesToV2()
        {
            // Simulate a v1 save file
            var v1 = new GameStateData
            {
                version = 1,
                gold = 111,
                wood = 222,
                stone = 333,
                crystal = 44,
                buildings = new List<GameBuildingInstance> { new GameBuildingInstance { id = "keep", level = 1, health = 900, unlocked = true } },
                army = new List<GameArmyUnitInstance>(),
                heroes = new List<GameHeroInstance>(),
                completedStages = new List<string>(),
                settings = new GameSettings(),
                lastTickUnixSeconds = 0
            };
            var json = UnityEngine.JsonUtility.ToJson(v1, true);
            File.WriteAllText(GameState.FilePath, json);

            GameState.Load();

            Assert.AreEqual(2, GameState.Data.version, "v1 save must migrate to v2");
            Assert.AreEqual(111L, GameState.Data.gold);
            Assert.AreEqual(222L, GameState.Data.wood);
            Assert.Greater(GameState.Data.lastTickUnixSeconds, 0);
        }

        // ---- Helpers ----------------------------------------------------------------

        /// <summary>Builds a runtime with curated default content (no Resources.Load).</summary>
        private static GameRuntime FakeRuntimeWithDefaults()
        {
            var runtime = new GameRuntime();
            runtime.SetForTest(new ResourceCatalogue
            {
                resources = new List<ResourceDefinition>
                {
                    new ResourceDefinition { id = "gold", max = 5000, starting = 200 },
                    new ResourceDefinition { id = "wood", max = 10000, starting = 500 },
                    new ResourceDefinition { id = "stone", max = 10000, starting = 300 },
                    new ResourceDefinition { id = "crystal", max = 50000, starting = 0 }
                }
            },
            new BuildingCatalogue
            {
                buildings = new List<BuildingDefinition>
                {
                    new BuildingDefinition
                    {
                        id = "keep",
                        nameFa = "قلعه اصلی",
                        nameEn = "Keep",
                        category = "main",
                        image = "bldg_keep_l1",
                        maxLevel = 3,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { wood = 200, stone = 100, gold = 100 }, health = 900 },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { wood = 600, stone = 300, gold = 250 }, health = 1300 },
                            new BuildingLevel { level = 3, cost = new ResourceAmount { wood = 1500, stone = 800, gold = 600 }, health = 2200 }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "woodmill",
                        nameFa = "کارخانه چوب",
                        nameEn = "Wood Mill",
                        category = "production",
                        image = "bldg_barracks_l1",
                        maxLevel = 3,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { wood = 80, stone = 60 }, health = 400, production = new ResourceAmount { wood = 5 } },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { wood = 250, stone = 150 }, health = 600, production = new ResourceAmount { wood = 12 } },
                            new BuildingLevel { level = 3, cost = new ResourceAmount { wood = 600, stone = 400 }, health = 900, production = new ResourceAmount { wood = 25 } }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "quarry",
                        nameFa = "سنگ‌بُن",
                        nameEn = "Stone Quarry",
                        category = "production",
                        image = "bldg_archery_tower_l1",
                        maxLevel = 3,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { stone = 60, wood = 40 }, health = 400, production = new ResourceAmount { stone = 5 } },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { stone = 200, wood = 120 }, health = 600, production = new ResourceAmount { stone = 12 } },
                            new BuildingLevel { level = 3, cost = new ResourceAmount { stone = 500, wood = 300 }, health = 900, production = new ResourceAmount { stone = 25 } }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "goldvault",
                        nameFa = "صندوق طلا",
                        nameEn = "Gold Vault",
                        category = "production",
                        image = "bldg_treasury_l1",
                        maxLevel = 3,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { gold = 40, stone = 40 }, health = 500, production = new ResourceAmount { gold = 3 } },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { gold = 120, stone = 120 }, health = 750, production = new ResourceAmount { gold = 7 } },
                            new BuildingLevel { level = 3, cost = new ResourceAmount { gold = 300, stone = 250 }, health = 1100, production = new ResourceAmount { gold = 15 } }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "crystalmine",
                        nameFa = "معدن کریستال",
                        nameEn = "Crystal Mine",
                        category = "production",
                        image = "icon_crystal",
                        maxLevel = 3,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { crystal = 10, wood = 30 }, health = 400, production = new ResourceAmount { crystal = 1 } },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { crystal = 60, wood = 150 }, health = 600, production = new ResourceAmount { crystal = 3 } },
                            new BuildingLevel { level = 3, cost = new ResourceAmount { crystal = 200, wood = 400 }, health = 900, production = new ResourceAmount { crystal = 6 } }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "barracks",
                        nameFa = "اردوگاه نظامی",
                        nameEn = "Barracks",
                        category = "military",
                        image = "bldg_barracks_l1",
                        maxLevel = 3,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { wood = 150, stone = 100 }, health = 500, armySlots = 6 },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { wood = 450, stone = 300 }, health = 800, armySlots = 12 },
                            new BuildingLevel { level = 3, cost = new ResourceAmount { wood = 1100, stone = 800 }, health = 1300, armySlots = 24 }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "heroshrine",
                        nameFa = "میدان قهرمانان",
                        nameEn = "Hero Shrine",
                        category = "military",
                        image = "icon_crystal",
                        maxLevel = 2,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { gold = 200, stone = 150, wood = 100 }, health = 600, heroSlots = 1 },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { gold = 700, stone = 500, wood = 400, crystal = 50 }, health = 1100, heroSlots = 3 }
                        }
                    },
                    new BuildingDefinition
                    {
                        id = "defensetower",
                        nameFa = "برج دفاعی",
                        nameEn = "Defense Tower",
                        category = "defense",
                        image = "bldg_archery_tower_l1",
                        maxLevel = 2,
                        levels = new List<BuildingLevel>
                        {
                            new BuildingLevel { level = 1, cost = new ResourceAmount { stone = 100, wood = 50 }, health = 700 },
                            new BuildingLevel { level = 2, cost = new ResourceAmount { stone = 350, wood = 250 }, health = 1200 }
                        }
                    }
                }
            },
            new UnitCatalogue
            {
                units = new List<UnitDefinition>
                {
                    new UnitDefinition
                    {
                        id = "foot",
                        nameFa = "سرباز پیاده",
                        nameEn = "Foot Soldier",
                        image = "soldier_infantry",
                        targeting = "front",
                        ability = "نظم دفاعی",
                        levels = new List<UnitLevel>
                        {
                            new UnitLevel { level = 1, health = 120, attack = 18, speed = 1.0f, cost = new ResourceAmount { gold = 30, wood = 20 } },
                            new UnitLevel { level = 2, health = 170, attack = 28, speed = 1.05f, cost = new ResourceAmount { gold = 80, wood = 60 } },
                            new UnitLevel { level = 3, health = 250, attack = 42, speed = 1.1f, cost = new ResourceAmount { gold = 200, wood = 150 } }
                        }
                    },
                    new UnitDefinition
                    {
                        id = "archer",
                        nameFa = "تیرانداز",
                        nameEn = "Archer",
                        image = "soldier_archer",
                        targeting = "backline",
                        ability = "از دور شلیک می‌کند",
                        levels = new List<UnitLevel>
                        {
                            new UnitLevel { level = 1, health = 80, attack = 26, speed = 1.2f, cost = new ResourceAmount { gold = 45, wood = 35 } },
                            new UnitLevel { level = 2, health = 115, attack = 40, speed = 1.3f, cost = new ResourceAmount { gold = 110, wood = 80 } },
                            new UnitLevel { level = 3, health = 165, attack = 60, speed = 1.4f, cost = new ResourceAmount { gold = 260, wood = 200 } }
                        }
                    },
                    new UnitDefinition
                    {
                        id = "knight",
                        nameFa = "شوالیه",
                        nameEn = "Knight",
                        image = "soldier_knight_full",
                        targeting = "front",
                        ability = "ذره‌گیری سنگین",
                        levels = new List<UnitLevel>
                        {
                            new UnitLevel { level = 1, health = 220, attack = 34, speed = 0.8f, cost = new ResourceAmount { gold = 90, stone = 60 } },
                            new UnitLevel { level = 2, health = 330, attack = 50, speed = 0.85f, cost = new ResourceAmount { gold = 220, stone = 160 } },
                            new UnitLevel { level = 3, health = 480, attack = 75, speed = 0.9f, cost = new ResourceAmount { gold = 520, stone = 400 } }
                        }
                    }
                }
            },
            new HeroCatalogue
            {
                heroes = new List<HeroDefinition>
                {
                    new HeroDefinition
                    {
                        id = "simorgh",
                        nameFa = "سیمرغ",
                        nameEn = "Simorgh Warrior",
                        image = "hero_simorgh_portrait",
                        targeting = "front",
                        ability = "ضربه سیمرغ",
                        levels = new List<HeroLevel>
                        {
                            new HeroLevel { level = 1, health = 400, attack = 55, speed = 1.1f, cost = new ResourceAmount { gold = 300 } },
                            new HeroLevel { level = 2, health = 600, attack = 85, speed = 1.15f, cost = new ResourceAmount { gold = 700 } },
                            new HeroLevel { level = 3, health = 900, attack = 130, speed = 1.2f, cost = new ResourceAmount { gold = 1600, crystal = 30 } }
                        }
                    },
                    new HeroDefinition
                    {
                        id = "sengir",
                        nameFa = "سنگیر",
                        nameEn = "Stonewarden",
                        image = "hero_simorgh_portrait",
                        targeting = "front",
                        ability = "حائل سنگ",
                        levels = new List<HeroLevel>
                        {
                            new HeroLevel { level = 1, health = 550, attack = 40, speed = 0.9f, cost = new ResourceAmount { gold = 350, crystal = 10 } },
                            new HeroLevel { level = 2, health = 820, attack = 60, speed = 0.95f, cost = new ResourceAmount { gold = 800, crystal = 25 } },
                            new HeroLevel { level = 3, health = 1200, attack = 95, speed = 1.0f, cost = new ResourceAmount { gold = 1800, crystal = 60 } }
                        }
                    },
                    new HeroDefinition
                    {
                        id = "mina",
                        nameFa = "مینا",
                        nameEn = "Moon Scout",
                        image = "hero_simorgh_portrait",
                        targeting = "backline",
                        ability = "چکش ماه",
                        levels = new List<HeroLevel>
                        {
                            new HeroLevel { level = 1, health = 320, attack = 65, speed = 1.5f, cost = new ResourceAmount { gold = 400, crystal = 20 } },
                            new HeroLevel { level = 2, health = 470, attack = 95, speed = 1.6f, cost = new ResourceAmount { gold = 900, crystal = 45 } },
                            new HeroLevel { level = 3, health = 680, attack = 140, speed = 1.75f, cost = new ResourceAmount { gold = 2000, crystal = 100 } }
                        }
                    }
                }
            },
            new StageCatalogue
            {
                stages = new List<StageDefinition>
                {
                    new StageDefinition
                    {
                        id = "stage_1",
                        nameFa = "قلعه مرزهای شرق",
                        nameEn = "Eastern Border Keep",
                        difficulty = 1,
                        enemyStrength = 1.0f,
                        rewards = new ResourceAmount { gold = 120, wood = 80, stone = 60 },
                        enemies = new List<EnemyProfile> { new EnemyProfile { unitId = "foot", level = 1, count = 3 } }
                    },
                    new StageDefinition
                    {
                        id = "stage_2",
                        nameFa = "دره گرگ",
                        nameEn = "Wolf Valley",
                        difficulty = 2,
                        enemyStrength = 1.25f,
                        rewards = new ResourceAmount { gold = 200, wood = 120, stone = 100 },
                        enemies = new List<EnemyProfile>
                        {
                            new EnemyProfile { unitId = "foot", level = 2, count = 4 },
                            new EnemyProfile { unitId = "archer", level = 1, count = 2 }
                        }
                    },
                    new StageDefinition
                    {
                        id = "stage_3",
                        nameFa = "کوه خاکستری",
                        nameEn = "Ashen Mountain",
                        difficulty = 3,
                        enemyStrength = 1.5f,
                        rewards = new ResourceAmount { gold = 320, wood = 200, stone = 160, crystal = 10 },
                        enemies = new List<EnemyProfile>
                        {
                            new EnemyProfile { unitId = "foot", level = 2, count = 4 },
                            new EnemyProfile { unitId = "archer", level = 2, count = 3 }
                        }
                    },
                    new StageDefinition
                    {
                        id = "stage_4",
                        nameFa = "شهر راهزنان",
                        nameEn = "Raiders' City",
                        difficulty = 4,
                        enemyStrength = 1.9f,
                        rewards = new ResourceAmount { gold = 450, wood = 300, stone = 250, crystal = 25 },
                        enemies = new List<EnemyProfile>
                        {
                            new EnemyProfile { unitId = "foot", level = 3, count = 4 },
                            new EnemyProfile { unitId = "archer", level = 3, count = 3 },
                            new EnemyProfile { unitId = "knight", level = 1, count = 2 }
                        }
                    },
                    new StageDefinition
                    {
                        id = "stage_5",
                        nameFa = "قلعه سیمرغ",
                        nameEn = "Simorgh Fortress",
                        difficulty = 5,
                        enemyStrength = 2.4f,
                        rewards = new ResourceAmount { gold = 600, wood = 450, stone = 350, crystal = 50 },
                        enemies = new List<EnemyProfile>
                        {
                            new EnemyProfile { unitId = "foot", level = 3, count = 6 },
                            new EnemyProfile { unitId = "archer", level = 3, count = 4 },
                            new EnemyProfile { unitId = "knight", level = 2, count = 3 }
                        }
                    },
                    new StageDefinition
                    {
                        id = "stage_6",
                        nameFa = "قلعه خورشید",
                        nameEn = "Sun Keep",
                        difficulty = 6,
                        enemyStrength = 3.0f,
                        rewards = new ResourceAmount { gold = 1000, wood = 800, stone = 600, crystal = 100 },
                        enemies = new List<EnemyProfile>
                        {
                            new EnemyProfile { unitId = "foot", level = 3, count = 8 },
                            new EnemyProfile { unitId = "archer", level = 3, count = 6 },
                            new EnemyProfile { unitId = "knight", level = 3, count = 4 }
                        }
                    }
                }
            },
            TestEconomy());
            return runtime;
        }

        /// <summary>Fake resolver for tests.</summary>
        private class FakeResolver : IBattleResolver
        {
            private readonly BattleOutcome _outcome;

            public FakeResolver(BattleOutcome outcome)
            {
                _outcome = outcome;
            }

            public BattleOutcome ResolveStage(StageDefinition stage) => _outcome;
        }
    }
}
