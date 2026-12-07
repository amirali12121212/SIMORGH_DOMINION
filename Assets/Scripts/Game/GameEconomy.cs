using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Pure, stateless economy functions. No UI, no I/O — fully testable.
    /// Balance is defined in Assets/Resources/Game/Content/economy.json.
    /// </summary>
    public static class GameEconomy
    {
        /// <summary>True when `have` covers every field of `cost`.</summary>
        public static bool CanAfford(ResourceAmount have, ResourceAmount cost)
        {
            if (cost == null) return true;
            have = have ?? ResourceAmount.Zero();
            return have.gold >= cost.gold && have.wood >= cost.wood &&
                   have.stone >= cost.stone && have.crystal >= cost.crystal;
        }

        /// <summary>Subtracts a cost from `have`. Result is clamped at zero.</summary>
        public static ResourceAmount Pay(ResourceAmount have, ResourceAmount cost)
        {
            if (have == null) have = ResourceAmount.Zero();
            if (cost == null) return have;
            var result = new ResourceAmount { gold = have.gold, wood = have.wood, stone = have.stone, crystal = have.crystal };
            result.gold -= cost.gold;
            result.wood -= cost.wood;
            result.stone -= cost.stone;
            result.crystal -= cost.crystal;
            if (result.gold < 0) result.gold = 0;
            if (result.wood < 0) result.wood = 0;
            if (result.stone < 0) result.stone = 0;
            if (result.crystal < 0) result.crystal = 0;
            return result;
        }

        /// <summary>Adds `amount` capped by `caps` (no inflation). Never exceeds caps.</summary>
        public static ResourceAmount AddCapped(ResourceAmount current, ResourceAmount amount, ResourceAmount caps)
        {
            if (current == null) current = ResourceAmount.Zero();
            if (amount == null) return current;
            if (caps == null) caps = ResourceAmount.Zero();
            return new ResourceAmount
            {
                gold = Clamp(current.gold + amount.gold, caps.gold),
                wood = Clamp(current.wood + amount.wood, caps.wood),
                stone = Clamp(current.stone + amount.stone, caps.stone),
                crystal = Clamp(current.crystal + amount.crystal, caps.crystal)
            };
        }

        private static long Clamp(long value, long max) => value > max ? max : (value < 0 ? 0 : value);

        /// <summary>Sums per-level production of a building for its current level.</summary>
        public static ResourceAmount ProductionFor(BuildingDefinition def, int level, EconomyConfig economy)
        {
            if (def == null || level < 1) return ResourceAmount.Zero();
            var lv = def.Level(level);
            if (lv == null || lv.production == null) return ResourceAmount.Zero();
            float scale = economy != null ? economy.ScaleFor(level) : 1f;
            var scaled = lv.production.Copy();
            scaled.gold = (long)(scaled.gold * scale);
            scaled.wood = (long)(scaled.wood * scale);
            scaled.stone = (long)(scaled.stone * scale);
            scaled.crystal = (long)(scaled.crystal * scale);
            return scaled;
        }

        /// <summary>Builds the starting resource pack for a fresh game.</summary>
        public static ResourceAmount StartingPack(EconomyConfig economy)
        {
            if (economy == null || economy.startingResources == null) return ResourceAmount.Zero();
            return economy.startingResources.Copy();
        }
    }
}
