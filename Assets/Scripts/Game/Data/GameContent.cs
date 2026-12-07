using System;
using System.Collections.Generic;
using UnityEngine;

namespace SimorghDominion.Game.Data
{
    /// <summary>
    /// Fixed 4-resource amount class used for costs, production and rewards.
    /// JsonUtility cannot deserialize dictionaries, so all amount payloads are
    /// this simple structure.
    /// </summary>
    [Serializable]
    public class ResourceAmount
    {
        public long gold;
        public long wood;
        public long stone;
        public long crystal;

        public long Total() => gold + wood + stone + crystal;

        public bool IsZero() => gold == 0 && wood == 0 && stone == 0 && crystal == 0;

        public ResourceAmount Copy() => new ResourceAmount
        {
            gold = gold, wood = wood, stone = stone, crystal = crystal
        };

        public static ResourceAmount Zero() => new ResourceAmount();

        public bool IsPositive() => gold > 0 || wood > 0 || stone > 0 || crystal > 0;
    }

    [Serializable]
    public class ResourceDefinition
    {
        public string id;
        public string nameFa;
        public string nameEn;
        public string icon;
        public long max;
        public long starting;
        public string description;
        public long price; // optional: base price in-game currency (UI only, never invented in shop)
    }

    [Serializable]
    public class ResourceCatalogue
    {
        public List<ResourceDefinition> resources = new List<ResourceDefinition>();
    }

    // ---- Buildings ----------------------------------------------------------

    [Serializable]
    public class BuildingLevel
    {
        public int level;
        public ResourceAmount cost = new ResourceAmount();
        public ResourceAmount production = new ResourceAmount();
        public long health;
        public int upgradeTimeSec;
        public int armySlots;
        public int heroSlots;
        public float defenseBonus;
    }

    [Serializable]
    public class BuildingDefinition
    {
        public string id;
        public string category;
        public string nameFa;
        public string nameEn;
        public string image;
        public int maxLevel;
        public string description;
        public List<BuildingLevel> levels = new List<BuildingLevel>();
        public List<string> requiresResources = new List<string>();

        /// <summary>Returns the level definition or null if out of range.</summary>
        public BuildingLevel Level(int level)
        {
            if (level < 1 || level > levels.Count) return null;
            foreach (var l in levels) if (l.level == level) return l;
            return null;
        }

        /// <summary>Returns the next level (level+1), or null if maxed.</summary>
        public BuildingLevel NextLevel(int currentLevel)
        {
            return Level(currentLevel + 1);
        }
    }

    [Serializable]
    public class BuildingCatalogue
    {
        public List<BuildingDefinition> buildings = new List<BuildingDefinition>();
    }

    // ---- Units --------------------------------------------------------------

    [Serializable]
    public class UnitLevel
    {
        public int level;
        public long health;
        public int attack;
        public float speed;
        public ResourceAmount cost = new ResourceAmount();
    }

    [Serializable]
    public class UnitDefinition
    {
        public string id;
        public string nameFa;
        public string nameEn;
        public string image;
        public string targeting;
        public string ability;
        public List<UnitLevel> levels = new List<UnitLevel>();

        public UnitLevel Level(int level)
        {
            foreach (var l in levels) if (l.level == level) return l;
            return null;
        }
    }

    [Serializable]
    public class UnitCatalogue
    {
        public List<UnitDefinition> units = new List<UnitDefinition>();
    }

    // ---- Heroes --------------------------------------------------------------

    [Serializable]
    public class HeroLevel
    {
        public int level;
        public long health;
        public int attack;
        public float speed;
        public ResourceAmount cost = new ResourceAmount();
    }

    [Serializable]
    public class HeroDefinition
    {
        public string id;
        public string nameFa;
        public string nameEn;
        public string image;
        public string targeting;
        public string ability;
        public List<HeroLevel> levels = new List<HeroLevel>();

        public HeroLevel Level(int level)
        {
            foreach (var l in levels) if (l.level == level) return l;
            return null;
        }
    }

    [Serializable]
    public class HeroCatalogue
    {
        public List<HeroDefinition> heroes = new List<HeroDefinition>();
    }

    // ---- Stages --------------------------------------------------------------

    [Serializable]
    public class EnemyProfile
    {
        public string unitId;
        public int level;
        public int count;
    }

    [Serializable]
    public class StageDefinition
    {
        public string id;
        public string nameFa;
        public string nameEn;
        public int difficulty;
        public float enemyStrength;
        public ResourceAmount rewards = new ResourceAmount();
        public List<EnemyProfile> enemies = new List<EnemyProfile>();
        public string description;
    }

    [Serializable]
    public class StageCatalogue
    {
        public List<StageDefinition> stages = new List<StageDefinition>();
    }

    // ---- Objectives (missions & achievements) -------------------------------

    [Serializable]
    public class ObjectiveDefinition
    {
        public string id;
        public string kind;          // see ObjectiveKinds — drives how progress is measured
        public int threshold;        // progress required to complete (never 0)
        public ResourceAmount reward = new ResourceAmount();
        public string nameFa;
        public string nameEn;
        public string description;
    }

    [Serializable]
    public class MissionCatalogue
    {
        public List<ObjectiveDefinition> missions = new List<ObjectiveDefinition>();

        public ObjectiveDefinition Get(string id)
        {
            if (id == null) return null;
            foreach (var m in missions) if (m.id == id) return m;
            return null;
        }
    }

    [Serializable]
    public class AchievementCatalogue
    {
        public List<ObjectiveDefinition> achievements = new List<ObjectiveDefinition>();

        public ObjectiveDefinition Get(string id)
        {
            if (id == null) return null;
            foreach (var a in achievements) if (a.id == id) return a;
            return null;
        }
    }

    // ---- Economy -------------------------------------------------------------

    [Serializable]
    public class ProductionTier
    {
        public int level;
        public float scale;
    }

    [Serializable]
    public class EconomyConfig
    {
        public int productionTickSec = 10;
        public int maxOfflineTicks = 12;
        public int maxOfflineSec = 120;
        public bool noInflation = true;
        public ResourceAmount storageCaps = new ResourceAmount();
        public ResourceAmount startingResources = new ResourceAmount();
        public List<ProductionTier> productionScale = new List<ProductionTier>();
        public bool freeProgress = true;
        public string notes;

        public float ScaleFor(int level)
        {
            foreach (var t in productionScale)
                if (t.level == level) return t.scale;
            return 1f;
        }
    }

    [Serializable]
    public class EconomyCatalogue
    {
        public EconomyConfig economy = new EconomyConfig();
    }

    // ---- Content packs -------------------------------------------------------

    [Serializable]
    [Serializable]
    public class ChecksumEntry
    {
        public string section;
        public string sha256;
    }

    [Serializable]
    public class ContentPackManifest
    {
        public int version;
        public string minGameVersion;
        public List<string> sections = new List<string>();
        public List<ChecksumEntry> checksums = new List<ChecksumEntry>();
        public string description;

        /// <summary>Lookup helper for checksums.</summary>
        public string GetChecksum(string section)
        {
            foreach (var e in checksums)
                if (e.section == section) return e.sha256;
            return null;
        }
    }
}
