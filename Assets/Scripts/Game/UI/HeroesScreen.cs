using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>One hero's display/action state.</summary>
    public class HeroViewModel
    {
        public string Id;
        public string NameFa;
        public string NameEn;
        public string Image;
        public string Targeting;
        public string Ability;
        public int Level;
        public int MaxLevel;
        public bool Unlocked;
        public int Health;
        public int Attack;
        public float Speed;
        public string CostLabel;
        public bool CanRecruit;
    }

    /// <summary>Pure logic for the Heroes screen.</summary>
    public class HeroesScreen : IGameScreenController
    {
        private readonly GameRuntime _runtime;

        public HeroesScreen(GameRuntime runtime)
        {
            _runtime = runtime;
        }

        public GameScreen Screen => GameScreen.Heroes;

        public IReadOnlyList<HeroViewModel> BuildAll()
        {
            var list = new List<HeroViewModel>();
            if (_runtime == null || _runtime.Heroes == null) return list;

            foreach (var def in _runtime.Heroes.heroes)
            {
                var inst = GameState.GetHeroInstance(def.id);
                int level = inst?.level ?? 0;
                bool unlocked = inst?.unlocked == true;
                var lv = level >= 1 ? def.Level(level) : null;
                var next = level >= 1 ? def.Level(level + 1) : def.Level(1);
                var cost = next?.cost;

                list.Add(new HeroViewModel
                {
                    Id = def.id,
                    NameFa = def.nameFa,
                    NameEn = def.nameEn,
                    Image = def.image,
                    Targeting = def.targeting,
                    Ability = def.ability,
                    Level = level,
                    MaxLevel = def.levels.Count,
                    Unlocked = unlocked,
                    Health = (int)(lv?.health ?? 0),
                    Attack = lv?.attack ?? 0,
                    Speed = lv?.speed ?? 0f,
                    CostLabel = cost != null ? FormatCost(cost) : "-",
                    CanRecruit = CanRecruit(def.id, level <= 0 ? 1 : level + 1)
                });
            }
            return list;
        }

        public HeroDefinition GetDefinition(string id)
        {
            return _runtime?.Heroes?.heroes?.FirstOrDefault(h => h.id == id);
        }

        public int HeroCapacity
        {
            get
            {
                var shrine = GameState.GetBuildingInstance("heroshrine");
                if (shrine == null || !shrine.unlocked || _runtime?.Buildings == null) return 0;
                var definition = _runtime.Buildings.buildings.FirstOrDefault(b => b.id == "heroshrine");
                return definition?.Level(shrine.level)?.heroSlots ?? 0;
            }
        }

        public bool CanRecruit(string id, int targetLevel)
        {
            var def = GetDefinition(id);
            if (def == null) return false;
            var inst = GameState.GetHeroInstance(id);
            if (inst != null && inst.level >= targetLevel) return false;

            // Recruiting a new hero consumes a slot; upgrading an owned hero does not.
            bool alreadyOwned = inst != null && inst.unlocked;
            if (!alreadyOwned)
            {
                int ownedHeroes = GameState.Data?.heroes?.Count(h => h != null && h.unlocked) ?? 0;
                if (ownedHeroes >= HeroCapacity) return false;
            }

            var lv = def.Level(targetLevel);
            return lv != null && GameEconomy.CanAfford(GameState.CurrentResources(), lv.cost);
        }

        public bool Recruit(string id, int targetLevel)
        {
            var def = GetDefinition(id);
            if (def == null) return false;
            return GameState.RecruitHero(def, targetLevel);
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
