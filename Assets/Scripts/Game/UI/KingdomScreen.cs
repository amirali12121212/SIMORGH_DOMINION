using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>One building's display/action state.</summary>
    public class BuildingViewModel
    {
        public string Id;
        public string NameFa;
        public string NameEn;
        public string Category;
        public string Image;
        public string Description;
        public int Level;
        public int MaxLevel;
        public bool Unlocked;
        public bool MaxedOut;
        public string HealthLabel;
        public long ProductionPerTick;
        public string CostNextLabel;
        public bool CanAffordNext;
        public string CostNextGold;
        public string CostNextWood;
        public string CostNextStone;
        public bool ProductionPositive;
    }

    /// <summary>
    /// Pure logic for the Kingdom (building) screen. No rendering.
    /// </summary>
    public class KingdomScreen : IGameScreenController
    {
        private readonly GameRuntime _runtime;

        public KingdomScreen(GameRuntime runtime)
        {
            _runtime = runtime;
        }

        public GameScreen Screen => GameScreen.Kingdom;

        public IReadOnlyList<BuildingViewModel> BuildAll()
        {
            var list = new List<BuildingViewModel>();
            if (_runtime == null || _runtime.Buildings == null) return list;

            foreach (var def in _runtime.Buildings.buildings)
            {
                var instance = GameState.GetBuildingInstance(def.id);
                var level = instance?.level ?? 0;
                var unlocked = instance?.unlocked == true;
                var lv = def.Level(Math.Max(1, level));
                var next = def.NextLevel(level);

                var produced = level >= 1 ? GameEconomy.ProductionFor(def, level, _runtime.Economy) : ResourceAmount.Zero();
                long producedTotal = produced.gold + produced.wood + produced.stone + produced.crystal;

                var cost = next?.cost;
                var canAfford = next != null && GameEconomy.CanAfford(GameState.CurrentResources(), cost);

                list.Add(new BuildingViewModel
                {
                    Id = def.id,
                    NameFa = def.nameFa,
                    NameEn = def.nameEn,
                    Category = def.category,
                    Image = def.image,
                    Description = def.description,
                    Level = level,
                    MaxLevel = def.maxLevel,
                    Unlocked = unlocked,
                    MaxedOut = level >= def.maxLevel,
                    HealthLabel = level >= 1 ? $"{lv?.health ?? 0:n0}" : "0",
                    ProductionPerTick = producedTotal,
                    CostNextLabel = cost != null ? FormatCost(cost) : "-",
                    CanAffordNext = canAfford,
                    CostNextGold = cost?.gold.ToString() ?? "0",
                    CostNextWood = cost?.wood.ToString() ?? "0",
                    CostNextStone = cost?.stone.ToString() ?? "0",
                    ProductionPositive = producedTotal > 0
                });
            }
            return list;
        }

        /// <summary>True if a unit/level defined in the definition exists.</summary>
        public BuildingDefinition GetDefinition(string id)
        {
            return _runtime?.Buildings?.buildings?.FirstOrDefault(b => b.id == id);
        }

        public bool CanBuild(string id)
        {
            var def = GetDefinition(id);
            return def != null && !GameState.IsBuildingUnlocked(id)
                   && GameEconomy.CanAfford(GameState.CurrentResources(), def.Level(1)?.cost);
        }

        public bool Build(string id)
        {
            var def = GetDefinition(id);
            if (def == null) return false;
            return GameState.TryBuildBuilding(def, _runtime?.Economy);
        }

        public bool CanUpgrade(string id, int targetLevel)
        {
            var def = GetDefinition(id);
            var inst = GameState.GetBuildingInstance(id);
            if (def == null || inst == null || !inst.unlocked) return false;
            if (targetLevel <= inst.level || targetLevel > def.maxLevel) return false;
            var lv = def.Level(targetLevel);
            return lv != null && GameEconomy.CanAfford(GameState.CurrentResources(), lv.cost);
        }

        public bool Upgrade(string id, int targetLevel)
        {
            var def = GetDefinition(id);
            if (def == null) return false;
            return GameState.TryUpgradeBuilding(def, targetLevel);
        }

        private static string FormatCost(ResourceAmount cost)
        {
            if (cost == null) return "-";
            var parts = new List<string>();
            if (cost.gold > 0) parts.Add($"{cost.gold:n0} طلا");
            if (cost.wood > 0) parts.Add($"{cost.wood:n0} چوب");
            if (cost.stone > 0) parts.Add($"{cost.stone:n0} سنگ");
            if (cost.crystal > 0) parts.Add($"{cost.crystal:n0} کریستال");
            return parts.Count == 0 ? "-" : string.Join(" • ", parts);
        }
    }
}
