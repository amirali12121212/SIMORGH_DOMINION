using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Kind strings used in missions.json and achievements.json. Each kind is
    /// measured against a <see cref="ObjectiveSnapshot"/> snapshot of the live
    /// game state; the pure function <see cref="Value"/> is the single source
    /// of truth for how far a player has come.
    /// </summary>
    public static class ObjectiveKinds
    {
        public const string BuildingsBuilt = "buildings_built";
        public const string KingdomLevel = "kingdom_level";
        public const string UnitsTrained = "units_trained";
        public const string HeroesRecruited = "heroes_recruited";
        public const string CrystalEarned = "crystal_earned";
        public const string StagesWon = "stages_won";
        public const string StoneAndWoodDense = "stone_and_wood_dense";
    }

    /// <summary>A point-in-time view of every number an objective can measure.</summary>
    public struct ObjectiveSnapshot
    {
        /// <summary>Keep building level (keep is always present).</summary>
        public int KeepLevel;
        /// <summary>Unlocked non-keep buildings (keep is excluded by definition).</summary>
        public int BuildingsBuilt;
        /// <summary>Total trained soldiers (army is never destroyed, so this is monotonic).</summary>
        public int UnitsTrained;
        /// <summary>Number of unlocked heroes (heroes are never removed).</summary>
        public int HeroesRecruited;
        /// <summary>Number of completed stages.</summary>
        public int StagesWon;
        /// <summary>Cumulative crystal granted by production, offline catch-up, stage rewards, and objective claims (never consumed).</summary>
        public long TotalCrystalEarned;
        /// <summary>Current combined wood + stone stock (denseness).</summary>
        public long StoneAndWoodTotal;

        public ObjectiveSnapshot(int keepLevel, int buildingsBuilt, int unitsTrained, int heroesRecruited,
                                 int stagesWon, long totalCrystalEarned, long stoneAndWoodTotal)
        {
            KeepLevel = keepLevel;
            BuildingsBuilt = buildingsBuilt;
            UnitsTrained = unitsTrained;
            HeroesRecruited = heroesRecruited;
            StagesWon = stagesWon;
            TotalCrystalEarned = totalCrystalEarned;
            StoneAndWoodTotal = stoneAndWoodTotal;
        }
    }

    /// <summary>
    /// Pure mission/achievement progress evaluation. Never touches I/O or
    /// rendering; Callers (GameState, ObjectivesScreen) build the snapshot and
    /// pass it in. One-time reward claims live in GameState and go through
    /// <see cref="ObjectiveSystem.IsComplete"/> + <see cref="ObjectiveSystem.Value"/>.
    /// </summary>
    public static class ObjectiveSystem
    {
        /// <summary>Measures a kind against the snapshot. Unknown kinds return 0 (never free completion).</summary>
        public static long Value(string kind, ObjectiveSnapshot s)
        {
            switch (kind)
            {
                case ObjectiveKinds.BuildingsBuilt:       return s.BuildingsBuilt;
                case ObjectiveKinds.KingdomLevel:        return s.KeepLevel;
                case ObjectiveKinds.UnitsTrained:        return s.UnitsTrained;
                case ObjectiveKinds.HeroesRecruited:     return s.HeroesRecruited;
                case ObjectiveKinds.CrystalEarned:       return s.TotalCrystalEarned;
                case ObjectiveKinds.StagesWon:           return s.StagesWon;
                case ObjectiveKinds.StoneAndWoodDense:   return s.StoneAndWoodTotal;
                default:                                 return 0L;
            }
        }

        /// <summary>True when the objective's threshold is reached. A null def or unknown kind is never complete.</summary>
        public static bool IsComplete(ObjectiveDefinition def, ObjectiveSnapshot s)
        {
            if (def == null || def.threshold <= 0) return false;
            return Value(def.kind, s) >= def.threshold;
        }

        /// <summary>Formats progress as "current/threshold" for display.</summary>
        public static string ProgressLabel(ObjectiveDefinition def, ObjectiveSnapshot s)
        {
            if (def == null) return "0/0";
            return $"{Value(def.kind, s)}/{def.threshold}";
        }
    }
}
