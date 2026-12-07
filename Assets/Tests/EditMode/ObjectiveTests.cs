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
    /// EditMode tests for the missions / achievements / tutorial systems.
    /// Pure-logic coverage: one-time claims, storage-capped grants, snapshot
    /// math, tutorial step derivation and the v2→v3 save migration.
    /// </summary>
    public class ObjectiveTests
    {
        private static string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "simorgh-objective-test-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_tempDir);
            GameState.FilePathOverride = Path.Combine(_tempDir, "game_state.json");
            GameState.Load();

            // Deterministic authoring values (not shipped): tests set these explicitly.
            GameState.Data.gold = 1000;
            GameState.Data.wood = 2000;
            GameState.Data.stone = 1000;
            GameState.Data.crystal = 0;
            GameState.Save();
        }

        [TearDown]
        public void TearDown()
        {
            GameState.FilePathOverride = null;
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); }
            catch { /* best-effort cleanup */ }
        }

        private static EconomyConfig TestEconomy() => new EconomyConfig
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

        private static readonly List<BuildingDefinition> WoodMill = new List<BuildingDefinition>
        {
            new BuildingDefinition
            {
                id = "woodmill",
                category = "production",
                nameFa = "چوب‌کُشان",
                nameEn = "lumber mill",
                maxLevel = 1,
                levels = new List<BuildingLevel>
                {
                    new BuildingLevel { level = 1, cost = new ResourceAmount { wood = 100 }, production = new ResourceAmount { wood = 5 }, health = 400 }
                }
            }
        };

        private static ObjectiveDefinition FirstBuildMission() => new ObjectiveDefinition
        {
            id = "test_first_build",
            kind = ObjectiveKinds.BuildingsBuilt,
            threshold = 1,
            reward = new ResourceAmount { gold = 100, wood = 50, stone = 25, crystal = 5 },
            nameFa = "ساخت نخستین ساختمان",
            nameEn = "First building",
            description = "test"
        };

        // ---- Snapshot math -----------------------------------------------------

        [Test]
        public void Snapshot_ExcludesKeep_AndCountsBuildings()
        {
            // Fresh state: keep exists at level 1, no other buildings.
            var snapshot = GameState.BuildObjectiveSnapshot();
            Assert.AreEqual(1, snapshot.KeepLevel);
            Assert.AreEqual(0, snapshot.BuildingsBuilt, "keep must not count toward buildings_built");
            Assert.AreEqual(0, snapshot.UnitsTrained);
            Assert.AreEqual(0, snapshot.HeroesRecruited);
            Assert.AreEqual(0, snapshot.StagesWon);
        }

        [Test]
        public void Snapshot_TracksBuildingsAfterBuild()
        {
            var built = GameState.TryBuildBuilding(WoodMill[0], TestEconomy());
            Assert.True(built, "should be able to build woodmill with default rewards");
            // Build a second building to make the snapshot count unambiguous.
            var quarry = new BuildingDefinition
            {
                id = "quarry",
                category = "production",
                nameFa = "سنگ‌تراشان",
                nameEn = "quarry",
                maxLevel = 1,
                levels = new List<BuildingLevel>
                {
                    new BuildingLevel { level = 1, cost = new ResourceAmount { stone = 100 }, production = new ResourceAmount { stone = 3 }, health = 400 }
                }
            };
            Assert.True(GameState.TryBuildBuilding(quarry, TestEconomy()));
            var snapshot = GameState.BuildObjectiveSnapshot();
            Assert.AreEqual(2, snapshot.BuildingsBuilt);
            Assert.AreEqual(1, snapshot.KeepLevel, "keep is untouched by the build");
        }

        // ---- Claims ------------------------------------------------------------

        [Test]
        public void Claim_IncompleteObjective_Fails()
        {
            var mission = FirstBuildMission();
            Assert.False(GameState.ClaimObjective(mission, false, TestEconomy()),
                "incomplete mission must not grant anything");
            Assert.AreEqual(0, GameState.Data.claimedMissions.Count);
        }

        [Test]
        public void Claim_CompleteObjective_GrantsOnce()
        {
            var mission = FirstBuildMission();
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));

            Assert.True(GameState.IsObjectiveClaimable(mission, false));
            Assert.True(GameState.ClaimObjective(mission, false, TestEconomy()));

            // Rewards granted (before storage caps).
            Assert.AreEqual(1100L, GameState.Data.gold, "1000 + 100 reward");
            Assert.AreEqual(2050L, GameState.Data.wood, "2000 + 50 reward");
            Assert.AreEqual(1025L, GameState.Data.stone, "1000 + 25 reward");
            Assert.AreEqual(5L, GameState.Data.crystal, "0 + 5 reward");
            Assert.AreEqual(1, GameState.Data.claimedMissions.Count);

            // Never double-claim.
            Assert.False(GameState.ClaimObjective(mission, false, TestEconomy()));
            Assert.AreEqual(1100L, GameState.Data.gold);
            Assert.AreEqual(1, GameState.Data.claimedMissions.Count);
        }

        [Test]
        public void Claim_CapsRewardByStorageCaps()
        {
            var mission = new ObjectiveDefinition
            {
                id = "test_capped",
                kind = ObjectiveKinds.BuildingsBuilt,
                threshold = 1,
                reward = new ResourceAmount { gold = 9000, wood = 0, stone = 0, crystal = 0 },
                nameFa = "x", nameEn = "x"
            };
            // Fresh state keeps gold at 1000; woodmill costs 100 wood (no gold cost).
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            Assert.True(GameState.ClaimObjective(mission, false, TestEconomy()));
            // Cap: 5000 gold.
            Assert.AreEqual(5000L, GameState.Data.gold);
        }

        [Test]
        public void Claim_TracksCrystalPayoutForCrystalMission()
        {
            // A mission that grants crystal should also count toward crystal_earned.
            var mission = new ObjectiveDefinition
            {
                id = "test_crystal_claim",
                kind = ObjectiveKinds.BuildingsBuilt,
                threshold = 1,
                reward = new ResourceAmount { gold = 0, wood = 0, stone = 0, crystal = 20 },
                nameFa = "x", nameEn = "x"
            };
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            long before = GameState.Data.totalCrystalEarned;
            Assert.True(GameState.ClaimObjective(mission, false, TestEconomy()));
            Assert.AreEqual(before + 20L, GameState.Data.totalCrystalEarned);
        }

        [Test]
        public void Claim_MissionAndAchievementAreIndependent()
        {
            var mission = FirstBuildMission();
            var achievement = new ObjectiveDefinition
            {
                id = "test_achievement",
                kind = ObjectiveKinds.BuildingsBuilt,
                threshold = 1,
                reward = new ResourceAmount { gold = 50, wood = 0, stone = 0, crystal = 0 },
                nameFa = "x", nameEn = "x"
            };
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));

            Assert.True(GameState.ClaimObjective(mission, false, TestEconomy()));
            Assert.AreEqual(0, GameState.Data.claimedAchievements.Count, "mission claim must not touch achievements");
            Assert.True(GameState.ClaimObjective(achievement, true, TestEconomy()));
            Assert.AreEqual(1, GameState.Data.claimedAchievements.Count);
            Assert.AreEqual(1, GameState.Data.claimedMissions.Count);
        }

        [Test]
        public void Claim_RejectsNullEconomy()
        {
            var mission = FirstBuildMission();
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            Assert.False(GameState.ClaimObjective(mission, false, null), "no economy cap → never grant");
        }

        [Test]
        public void Snapshot_ReportsCrystalEarnedFromClaims()
        {
            var mission = FirstBuildMission();
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            long before = GameState.Data.totalCrystalEarned;
            Assert.True(GameState.ClaimObjective(mission, false, TestEconomy()));

            var snapshot = GameState.BuildObjectiveSnapshot();
            Assert.AreEqual(before + 5L, snapshot.TotalCrystalEarned, "claim crystal payout is tracked");
        }

        // ---- Migration v2 → v3 --------------------------------------------------

        [Test]
        public void Migration_v2_PreservesClaimsAndBaselineCrystal()
        {
            // Write a v2-shaped save: two keep levels, 10 crystal, zero claims.
            var v2Json = "{\"version\":2,\"gold\":999,\"wood\":88,\"stone\":55,\"crystal\":10," +
                         "\"buildings\":[{\"id\":\"keep\",\"level\":2,\"health\":800,\"unlocked\":true}]," +
                         "\"army\":[],\"heroes\":[],\"completedStages\":[]," +
                         "\"claimedMissions\":[],\"claimedAchievements\":[],\"totalCrystalEarned\":0," +
                         "\"settings\":{\"sfxEnabled\":true,\"musicEnabled\":true,\"masterVolume\":0.7}," +
                         "\"lastTickUnixSeconds\":123}";
            File.WriteAllText(GameState.FilePath, v2Json);

            GameState.Load();

            Assert.AreEqual(3, GameState.Data.version);
            Assert.AreEqual(999L, GameState.Data.gold, "gold preserved");
            Assert.AreEqual(2, GameState.GetBuildingInstance("keep").level, "keep level preserved");
            Assert.AreEqual(10L, GameState.Data.totalCrystalEarned, "crystal baseline = current balance");
            Assert.AreEqual(0, GameState.Data.claimedMissions.Count);
            Assert.AreEqual(0, GameState.Data.claimedAchievements.Count);
        }

        [Test]
        public void Migration_v1_Projects_To_v3_WithDefaults()
        {
            var v1Json = "{\"version\":1,\"gold\":500,\"wood\":500,\"stone\":500,\"crystal\":30," +
                         "\"buildings\":[{\"id\":\"keep\",\"level\":1,\"health\":900,\"unlocked\":true}]," +
                         "\"army\":[],\"heroes\":[],\"completedStages\":[],\"lastTickUnixSeconds\":0}";
            File.WriteAllText(GameState.FilePath, v1Json);
            GameState.Load();

            // v1 → v2 → v3. Partial defaults must all exist.
            Assert.AreEqual(3, GameState.Data.version);
            Assert.AreEqual(30L, GameState.Data.totalCrystalEarned); // baseline = 30 crystal
            Assert.NotNull(GameState.Data.claimedMissions);
            Assert.NotNull(GameState.Data.claimedAchievements);
            Assert.True(GameState.Data.lastTickUnixSeconds > 0, "v1 saves get a nonzero offline-tick baseline");
        }

        // ---- Tutorial ----------------------------------------------------------

        [Test]
        public void Tutorial_FreshState_CurrentStepIsFirstBuild()
        {
            var tutorial = new TutorialController();
            Assert.AreEqual(TutorialController.FirstBuild, StepName(tutorial, 0));
            Assert.AreEqual(0, tutorial.CurrentStepIndex());
            Assert.False(tutorial.IsComplete());
        }

        [Test]
        public void Tutorial_AdvancesAsStepsComplete()
        {
            // Build a building → step 0 done → current becomes RecruitUnit.
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            var tutorial = new TutorialController();
            Assert.AreEqual(TutorialController.RecruitUnit, StepName(tutorial, tutorial.CurrentStepIndex()));
            Assert.AreEqual(1, tutorial.CurrentStepIndex());

            // Recruit a unit → current becomes RecruitHero.
            var unit = new UnitDefinition
            {
                id = "foot",
                nameFa = "پیاده",
                nameEn = "infantry",
                levels = new List<UnitLevel>
                {
                    new UnitLevel { level = 1, health = 120, attack = 20, speed = 1.0f, cost = new ResourceAmount { gold = 30 } }
                }
            };
            Assert.True(GameState.TrainUnit(unit, 1, 2));
            var after = new TutorialController();
            Assert.AreEqual(TutorialController.RecruitHero, StepName(after, after.CurrentStepIndex()));
            Assert.AreEqual(2, after.CurrentStepIndex());
        }

        [Test]
        public void Tutorial_StepsNeverReopen()
        {
            // Build + train + a hero → first three steps done and never undone.
            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            var unit = new UnitDefinition
            {
                id = "foot",
                levels = new List<UnitLevel>
                {
                    new UnitLevel { level = 1, health = 120, attack = 20, speed = 1.0f, cost = new ResourceAmount { gold = 30 } }
                }
            };
            var hero = new HeroDefinition
            {
                id = "simorgh",
                nameFa = "سیمرغ",
                nameEn = "Simorgh",
                levels = new List<HeroLevel>
                {
                    new HeroLevel { level = 1, health = 400, attack = 40, speed = 1.0f, cost = new ResourceAmount { gold = 100 } }
                }
            };
            Assert.True(GameState.TrainUnit(unit, 1, 1));
            Assert.True(GameState.RecruitHero(hero, 1));

            var tutorial = new TutorialController();
            var steps = tutorial.BuildAll();
            Assert.True(steps[0].Done, "build step stays done");
            Assert.True(steps[1].Done, "train step stays done");
            Assert.True(steps[2].Done, "hero step stays done");
            Assert.False(steps[3].Done, "stage step not done yet");
        }

        // ---- Achievements via ObjectivesScreen ---------------------------------

        [Test]
        public void ObjectivesScreen_TracksMissionsAndAchievements()
        {
            var missions = new MissionCatalogue
            {
                missions = new List<ObjectiveDefinition>
                {
                    FirstBuildMission()
                }
            };
            var achievements = new AchievementCatalogue
            {
                achievements = new List<ObjectiveDefinition>
                {
                    new ObjectiveDefinition
                    {
                        id = "test_ach",
                        kind = ObjectiveKinds.BuildingsBuilt,
                        threshold = 1,
                        reward = new ResourceAmount { gold = 10 },
                        nameFa = "x", nameEn = "x"
                    }
                }
            };
            var runtime = new GameRuntime();
            runtime.SetForTest(null, null, null, null, null, TestEconomy(), missions, achievements);

            var missionScreen = new ObjectivesScreen(runtime, achievements: false);
            Assert.AreEqual(1, missionScreen.TotalCount);
            Assert.AreEqual(0, missionScreen.CompletedCount);
            Assert.AreEqual(0, missionScreen.ClaimableCount);

            Assert.True(GameState.TryBuildBuilding(WoodMill[0], TestEconomy()));
            Assert.AreEqual(1, missionScreen.ClaimableCount);
            Assert.True(missionScreen.Claim("test_first_build"));
            Assert.AreEqual(1, missionScreen.ClaimedCount);
            Assert.AreEqual(0, missionScreen.ClaimableCount);

            var achievementScreen = new ObjectivesScreen(runtime, achievements: true);
            Assert.AreEqual(1, achievementScreen.TotalCount);
            Assert.True(achievementScreen.Claim("test_ach"), "achievement claimable once complete");
            Assert.AreEqual(0, achievementScreen.ClaimableCount);
        }

        private static string StepName(TutorialController tutorial, int index)
        {
            return tutorial.BuildAll().FirstOrDefault(s => s.Index == index)?.Id;
        }
    }
}
