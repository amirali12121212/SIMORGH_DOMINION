using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>One unit's display/action state.</summary>
    public class UnitViewModel
    {
        public string Id;
        public string NameFa;
        public string NameEn;
        public string Image;
        public int Level;
        public int Count;
        public int MaxLevel;
        public int Health;
        public int Attack;
        public float Speed;
        public string Targeting;
        public string Ability;
        public string CostPerUnit;
        public bool CanTrain;
        public int RecommendedCount;
        public int CapacityRemaining;
    }

    /// <summary>Pure logic for the Army screen.</summary>
    public class ArmyScreen : IGameScreenController
    {
        private readonly GameRuntime _runtime;

        public ArmyScreen(GameRuntime runtime)
        {
            _runtime = runtime;
        }

        public GameScreen Screen => GameScreen.Army;

        public IReadOnlyList<UnitViewModel> BuildAll()
        {
            var list = new List<UnitViewModel>();
            if (_runtime == null || _runtime.Units == null) return list;

            foreach (var def in _runtime.Units.units)
            {
                var inst = GameState.Data?.army?.FirstOrDefault(a => a.unitId == def.id);
                int level = inst?.level ?? 1;
                int count = inst?.count ?? 0;
                var lv = def.Level(level);

                // recommended count: how many can be afforded at this level
                long gold = GameState.Data?.gold ?? 0;
                long wood = GameState.Data?.wood ?? 0;
                long stone = GameState.Data?.stone ?? 0;
                var cost = lv?.cost ?? ResourceAmount.Zero();
                int remainingCapacity = Math.Max(0, ArmyCapacity - GameState.ArmyTotal());
                long affordable = 0;
                if (cost != null)
                {
                    if (cost.gold > 0) affordable = gold / cost.gold;
                    if (cost.wood > 0) affordable = Math.Min(affordable, wood / Math.Max(1, cost.wood));
                    if (cost.stone > 0) affordable = Math.Min(affordable, stone / Math.Max(1, cost.stone));
                }
                affordable = Math.Max(0, affordable);

                list.Add(new UnitViewModel
                {
                    Id = def.id,
                    NameFa = def.nameFa,
                    NameEn = def.nameEn,
                    Image = def.image,
                    Level = level,
                    Count = count,
                    MaxLevel = def.levels.Count,
                    Health = (int)(lv?.health ?? 0),
                    Attack = lv?.attack ?? 0,
                    Speed = lv?.speed ?? 0f,
                    Targeting = def.targeting,
                    Ability = def.ability,
                    CostPerUnit = FormatCost(cost),
                    CanTrain = CanTrain(def.id, level, 1),
                    RecommendedCount = (int)Math.Min(Math.Min(affordable, 20), remainingCapacity),
                    CapacityRemaining = remainingCapacity
                });
            }
            return list;
        }

        public int ArmyCapacity
        {
            get
            {
                var barracks = GameState.GetBuildingInstance("barracks");
                if (barracks == null || !barracks.unlocked || _runtime?.Buildings == null) return 0;
                var definition = _runtime.Buildings.buildings.FirstOrDefault(b => b.id == "barracks");
                return definition?.Level(barracks.level)?.armySlots ?? 0;
            }
        }

        public UnitDefinition GetDefinition(string id)
        {
            return _runtime?.Units?.units?.FirstOrDefault(u => u.id == id);
        }

        public bool CanTrain(string id, int level, int count)
        {
            var def = GetDefinition(id);
            if (def == null || count < 1 || ArmyCapacity <= 0) return false;
            if (GameState.ArmyTotal() + count > ArmyCapacity) return false;
            var lv = def.Level(level);
            if (lv == null) return false;
            var cost = lv.cost.Copy();
            cost.gold *= count; cost.wood *= count; cost.stone *= count; cost.crystal *= count;
            return GameEconomy.CanAfford(GameState.CurrentResources(), cost);
        }

        public bool Train(string id, int level, int count)
        {
            var def = GetDefinition(id);
            if (def == null || !CanTrain(id, level, count)) return false;
            return GameState.TrainUnit(def, level, count);
        }

        private static string FormatCost(ResourceAmount cost)
        {
            if (cost == null || cost.IsZero()) return "-";
            var parts = new List<string>();
            if (cost.gold > 0) parts.Add($"{cost.gold:n0} طلا");
            if (cost.wood > 0) parts.Add($"{cost.wood:n0} چوب");
            if (cost.stone > 0) parts.Add($"{cost.stone:n0} سنگ");
            if (cost.crystal > 0) parts.Add($"{cost.crystal:n0} کریستال");
            return string.Join(" • ", parts);
        }
    }
}
