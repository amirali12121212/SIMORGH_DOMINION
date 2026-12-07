using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Loads and validates the data-driven game content from
    /// Assets/Resources/Game/Content/*.json. Never throws — on corrupt or
    /// missing data, logs an error and returns null; the game falls back to
    /// a fresh state instead of crashing.
    /// </summary>
    public static class ContentLoader
    {
        private static bool TryLoad<T>(string assetPath, out T data) where T : class
        {
            data = null;
            TextAsset asset = null;
            try
            {
                asset = Resources.Load<TextAsset>(assetPath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Content] Failed to load '{assetPath}': {e.Message}");
                return false;
            }

            if (asset == null)
            {
                Debug.LogError($"[Content] Missing content asset: {assetPath}.json");
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<T>(asset.text);
                if (data == null)
                {
                    Debug.LogError($"[Content] Parsed '{assetPath}' returned null");
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Content] Failed to parse '{assetPath}': {e.Message}");
                return false;
            }
        }

        public static ResourceCatalogue LoadResources()
        {
            if (!TryLoad("Game/Content/resources", out ResourceCatalogue data)) return null;
            return data;
        }

        public static BuildingCatalogue LoadBuildings()
        {
            if (!TryLoad("Game/Content/buildings", out BuildingCatalogue data)) return null;
            return data;
        }

        public static UnitCatalogue LoadUnits()
        {
            if (!TryLoad("Game/Content/units", out UnitCatalogue data)) return null;
            return data;
        }

        public static HeroCatalogue LoadHeroes()
        {
            if (!TryLoad("Game/Content/heroes", out HeroCatalogue data)) return null;
            return data;
        }

        public static StageCatalogue LoadStages()
        {
            if (!TryLoad("Game/Content/stages", out StageCatalogue data)) return null;
            return data;
        }

        public static EconomyConfig LoadEconomy()
        {
            if (!TryLoad("Game/Content/economy", out EconomyCatalogue data)) return null;
            return data.economy;
        }

        public static MissionCatalogue LoadMissions()
        {
            if (!TryLoad("Game/Content/missions", out MissionCatalogue data)) return null;
            return data;
        }

        public static AchievementCatalogue LoadAchievements()
        {
            if (!TryLoad("Game/Content/achievements", out AchievementCatalogue data)) return null;
            return data;
        }

        // ---- Lookup helpers -------------------------------------------------

        public static BuildingDefinition GetBuilding(BuildingCatalogue catalogue, string id)
        {
            return catalogue?.buildings?.FirstOrDefault(b => b.id == id);
        }

        public static UnitDefinition GetUnit(UnitCatalogue catalogue, string id)
        {
            return catalogue?.units?.FirstOrDefault(u => u.id == id);
        }

        public static HeroDefinition GetHero(HeroCatalogue catalogue, string id)
        {
            return catalogue?.heroes?.FirstOrDefault(h => h.id == id);
        }

        public static StageDefinition GetStage(StageCatalogue catalogue, string id)
        {
            return catalogue?.stages?.FirstOrDefault(s => s.id == id);
        }

        public static ObjectiveDefinition GetMission(MissionCatalogue catalogue, string id)
        {
            return catalogue?.Get(id);
        }

        public static ObjectiveDefinition GetAchievement(AchievementCatalogue catalogue, string id)
        {
            return catalogue?.Get(id);
        }
    }
}
