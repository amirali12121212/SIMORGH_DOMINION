using System;
using System.Collections.Generic;
using System.Linq;

namespace SimorghDominion.Data
{
    /// <summary>Top-level store categories (Persian UI shows labels).</summary>
    public enum ProductCategory
    {
        CrystalPacks,
        ResourcePacks,
        BuilderPacks,
        HeroCosmetics,
        KingdomSkins,
        PermanentUnlocks,
        SpecialBundles
    }

    /// <summary>The shape of the purchase semantics with Bazaar.</summary>
    public enum ProductType
    {
        Consumable,
        NonConsumable
    }

    /// <summary>
    /// A single commercial product definition.
    /// NOTE: IDs are proposed identifiers only — see docs/catalogue/store_products.csv.
    /// They are NOT registered in Bazaar until the developer console confirms them.
    /// </summary>
    public class ProductDefinition
    {
        public string Id;
        public ProductCategory Category;
        public ProductType Type;
        /// <summary>Human-readable contents, e.g. "10000 crystals".</summary>
        public string Contents;
        /// <summary>Crystal quantity granted on success (crystal packs only).</summary>
        public long CrystalAmount;
        /// <summary>Base flag — set at catalogue construction (future-category drafts).</summary>
        private bool _isDraftBase;

        /// <summary>
        /// True while the product is a catalogue placeholder. A placeholder
        /// becomes a real product once it is explicitly registered in the
        /// Bazaar console (the deployment flow, or a test seam) — only then
        /// may it be displayed as purchasable.
        /// </summary>
        public bool IsDraft => _isDraftBase && !IsRegistered;
        /// <summary>
        /// True only after the product is confirmed registered in the
        /// Bazaar console. Never hand-flip this to true — the SDK is the
        /// source of truth. Registered ids are tracked in the catalogue.
        /// </summary>
        public bool IsRegistered => ProductCatalogue.IsRegistered(Id);

        public bool IsPurchasable => !IsDraft && IsRegistered;

        /// <summary>Catalogue-internal: marks this product as a placeholder.</summary>
        public void SetDraftFlag(bool isDraft) => _isDraftBase = isDraft;
    }

    /// <summary>
    /// Static catalogue. Crystal packs are the only registered-eligible products.
    /// Future-category products remain drafts until the developer registers them
    /// in the Bazaar developer console.
    /// </summary>
    public static class ProductCatalogue
    {
        /// <summary>
        /// EXPLICIT BUILD-TIME configuration — the ONLY list that ships with the
        /// APK, not a developer's local save on a device. Every id in this list
        /// MUST have been confirmed to exist in the Bazaar console. Add ids here
        /// (never by hand-flip) after confirming, then rebuild.
        /// EMPTY in this repository by default — nothing is confirmed yet.
        /// </summary>
        public static readonly string[] BuildTimeConfirmedProductIds = new string[]
        {
            // crystal_10000,  // add after console confirmation (see BAZAAR_IAP_SETUP.md §14)
            // crystal_20000,
            // crystal_35000,
            // crystal_50000,
            // crystal_75000,
            // crystal_100000,
            // crystal_150000,
            // crystal_200000,
            // crystal_250000,
            // crystal_350000,
            // crystal_450000,
            // crystal_500000,
            // crystal_600000,
            // crystal_700000,
            // crystal_800000,
        };

        /// <summary>Build-time ids live in a private set (mutated only by tests).</summary>
        private static readonly System.Collections.Generic.HashSet<string> BuildTimeSet =
            new System.Collections.Generic.HashSet<string>(BuildTimeConfirmedProductIds);

        /// <summary>Mutable source of truth for runtime registration (dev/test).</summary>
        private static readonly System.Collections.Generic.HashSet<string> RegisteredIds =
            new System.Collections.Generic.HashSet<string>();

        /// <summary>All proposed product IDs, in display order (crystals first).</summary>
        private static readonly IReadOnlyList<ProductDefinition> AllProducts = Build();

        /// <summary>
        /// True when the product is confirmed to exist in Bazaar — either in the
        /// shipped build-time configuration or in the dev-local save. The SDK's
        /// SKU availability is the runtime availability source; this flag only
        /// decides whether the card may be offered to the player.
        /// </summary>
        public static bool IsRegistered(string productId) =>
            !string.IsNullOrEmpty(productId) &&
            (BuildTimeSet.Contains(productId) || RegisteredIds.Contains(productId));

        /// <summary>Test-only reset of the build-time list — never called in production.</summary>
        internal static void SetBuildTimeForTest(System.Collections.Generic.IEnumerable<string> ids)
        {
            BuildTimeSet.Clear();
            if (ids == null) return;
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id)) BuildTimeSet.Add(id);
        }

        /// <summary>
        /// Marks a product as registered. Called only by the deployment flow
        /// after the product is confirmed in the Bazaar console.
        /// </summary>
        public static void MarkRegistered(string productId, bool isRegistered)
        {
            if (string.IsNullOrEmpty(productId)) return;
            if (isRegistered) RegisteredIds.Add(productId);
            else RegisteredIds.Remove(productId);
        }

        /// <summary>
        /// Syncs the in-memory registration set with the persisted save.
        /// Called once at game startup (via SaveSystem.Load) and after deployment.
        /// </summary>
        public static void SetRegisteredFromSave(System.Collections.Generic.IEnumerable<string> registeredIds)
        {
            RegisteredIds.Clear();
            if (registeredIds == null) return;
            foreach (var id in registeredIds)
            {
                if (!string.IsNullOrEmpty(id)) RegisteredIds.Add(id);
            }
        }

        /// <summary>Clears every registered id — the honest “unregistered” starting state.</summary>
        public static void ClearRegistered() => RegisteredIds.Clear();

        /// <summary>Marks every crystal pack as registered — call from the deployment flow.</summary>
        public static void MarkAllCrystalPacksRegistered(bool registered)
        {
            foreach (var p in GetCrystalPacks())
                MarkRegistered(p.Id, registered);
        }

        private static IReadOnlyList<ProductDefinition> Build()
        {
            var list = new List<ProductDefinition>();

            // --- Crystal packs (consumable) --------------------------------
            // IDs are proposed; all start as unregistered (IsRegistered = false).
            Add(list, "crystal_10000",  10_000);
            Add(list, "crystal_20000",  20_000);
            Add(list, "crystal_35000",  35_000);
            Add(list, "crystal_50000",  50_000);
            Add(list, "crystal_75000",  75_000);
            Add(list, "crystal_100000", 100_000);
            Add(list, "crystal_150000", 150_000);
            Add(list, "crystal_200000", 200_000);
            Add(list, "crystal_250000", 250_000);
            Add(list, "crystal_350000", 350_000);
            Add(list, "crystal_450000", 450_000);
            Add(list, "crystal_500000", 500_000);
            Add(list, "crystal_600000", 600_000);
            Add(list, "crystal_700000", 700_000);
            Add(list, "crystal_800000", 800_000);

            // --- Future categories (draft, unregistered) --------------------
            // These exist as direction only. The store must never present them
            // as purchasable until they are registered in Bazaar.
            list.Add(Draft("res_wheat_5000",   ProductCategory.ResourcePacks,   ProductType.Consumable,    "5000 wheat"));
            list.Add(Draft("res_iron_5000",    ProductCategory.ResourcePacks,   ProductType.Consumable,    "5000 iron"));
            list.Add(Draft("res_coin_10000",   ProductCategory.ResourcePacks,   ProductType.Consumable,    "10000 coins"));
            list.Add(Draft("builder_tier1",     ProductCategory.BuilderPacks,     ProductType.NonConsumable, "tier 1 builder pack"));
            list.Add(Draft("builder_tier2",     ProductCategory.BuilderPacks,     ProductType.NonConsumable, "tier 2 builder pack"));
            list.Add(Draft("builder_tier3",     ProductCategory.BuilderPacks,     ProductType.NonConsumable, "tier 3 builder pack"));
            list.Add(Draft("hero_simorgh_armor", ProductCategory.HeroCosmetics,  ProductType.NonConsumable, "Simorgh warrior armor"));
            list.Add(Draft("hero_simorgh_cape",  ProductCategory.HeroCosmetics,  ProductType.NonConsumable, "Simorgh warrior cape"));
            list.Add(Draft("skin_emerald_meadow", ProductCategory.KingdomSkins,  ProductType.NonConsumable, "emerald meadow kingdom skin"));
            list.Add(Draft("skin_ashen_fortress", ProductCategory.KingdomSkins,  ProductType.NonConsumable, "ashen fortress kingdom skin"));
            list.Add(Draft("skin_golden_crown",   ProductCategory.KingdomSkins,  ProductType.NonConsumable, "golden crown kingdom skin"));
            list.Add(Draft("unlock_city_expansion", ProductCategory.PermanentUnlocks, ProductType.NonConsumable, "city expansion unlock"));
            list.Add(Draft("unlock_extra_hero",     ProductCategory.PermanentUnlocks, ProductType.NonConsumable, "extra hero unlock"));
            list.Add(Draft("unlock_10th_hero",      ProductCategory.PermanentUnlocks, ProductType.NonConsumable, "10th hero unlock"));
            list.Add(Draft("bundle_starter",        ProductCategory.SpecialBundles,   ProductType.Consumable,    "starter bundle"));
            list.Add(Draft("bundle_legends",        ProductCategory.SpecialBundles,   ProductType.Consumable,    "legends bundle"));
            list.Add(Draft("bundle_founders",       ProductCategory.SpecialBundles,   ProductType.Consumable,    "founders bundle"));

            return list;
        }

        private static void Add(List<ProductDefinition> list, string id, long crystals)
        {
            var def = new ProductDefinition
            {
                Id = id,
                Category = ProductCategory.CrystalPacks,
                Type = ProductType.Consumable,
                Contents = $"{crystals:N0} crystals",
                CrystalAmount = crystals
            };
            def.SetDraftFlag(false);
            list.Add(def);
        }

        private static ProductDefinition Draft(string id, ProductCategory category, ProductType type, string contents)
        {
            var def = new ProductDefinition
            {
                Id = id,
                Category = category,
                Type = type,
                Contents = contents,
                CrystalAmount = 0
            };
            def.SetDraftFlag(true);
            return def;
        }

        /// <summary>All proposed products (Crystal packs + drafts).</summary>
        public static IReadOnlyList<ProductDefinition> GetAll() => AllProducts;

        /// <summary>All crystal packs in display order.</summary>
        public static IReadOnlyList<ProductDefinition> GetCrystalPacks()
        {
            return AllProducts
                .Where(p => p.Category == ProductCategory.CrystalPacks)
                .ToList();
        }

        /// <summary>Only products the game may offer for purchase.</summary>
        public static IReadOnlyList<ProductDefinition> GetPurchasable()
        {
            return AllProducts.Where(p => p.IsPurchasable).ToList();
        }

        /// <summary>Draft/unregistered product ids — never offered as purchasable.</summary>
        public static IReadOnlyList<string> GetDraftIds()
        {
            return AllProducts.Where(p => p.IsDraft).Select(p => p.Id).ToList();
        }

        public static ProductDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return AllProducts.FirstOrDefault(p => p.Id == id);
        }

        /// <summary>All product ids that should pass the catalogue consistency check.</summary>
        public static IReadOnlyList<string> GetAllIds()
        {
            return AllProducts.Select(p => p.Id).ToList();
        }
    }
}
