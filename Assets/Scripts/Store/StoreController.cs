#if SIMORGH_BAZAAR_IAP
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bazaar.Data;
using Bazaar.Poolakey.Data;
using SimorghDominion.Core;
using SimorghDominion.Data;
using SimorghDominion.IAP;
using UnityEngine;

namespace SimorghDominion.Store
{
    /// <summary>View-model for one product card in the store UI.</summary>
    [Serializable]
    public class ProductViewModel
    {
        public string ProductId;
        public string Name;
        public string Contents;
        /// <summary>Actual price fetched from the SDK, or a placeholder message.</summary>
        public string Price;
        public bool Owned;
        public bool Purchasable;      // draft/unregistered products are never purchasable
        public bool AvailableInBazaar; // isAvailable flag from GetSkuDetails
    }

    /// <summary>Persian display label for a store category.</summary>
    public class StoreCategory
    {
        public ProductCategory Category;
        public string TitlePerso;
        public string TitleEn;

        public StoreCategory(ProductCategory category, string titlePerso, string titleEn)
        {
            Category = category;
            TitlePerso = titlePerso;
            TitleEn = titleEn;
        }
    }

    /// <summary>
    /// Product/category state for the Persian RTL store.
    /// The shop's actual UI (UGUI prefabs) binds to this controller — it
    /// contains the business rules and the data, not the scene graph.
    /// </summary>
    public class StoreController : MonoBehaviour
    {
        [SerializeField] private PurchaseExecutor _executor;

        /// <summary>Test seam — injects the executor without Unity SerializeField wiring.</summary>
        internal void SetExecutorForTest(PurchaseExecutor executor) => _executor = executor;

        /// <summary>Persian categories in display order.</summary>
        public static readonly IReadOnlyList<StoreCategory> Categories = new[]
        {
            new StoreCategory(ProductCategory.CrystalPacks,   "پک کریستال‌ها",  "Crystal Packs"),
            new StoreCategory(ProductCategory.ResourcePacks,  "پک منابع",        "Resource Packs"),
            new StoreCategory(ProductCategory.BuilderPacks,   "پک بسازندگان",    "Builder Packs"),
            new StoreCategory(ProductCategory.HeroCosmetics, "زیورقهرمانان",     "Hero Cosmetics"),
            new StoreCategory(ProductCategory.KingdomSkins,  "پوسته‌های پادشاهی","Kingdom Skins"),
            new StoreCategory(ProductCategory.PermanentUnlocks,"بازگشایی‌های دائمی","Permanent Unlocks"),
            new StoreCategory(ProductCategory.SpecialBundles,  "بسته‌های ویژه",   "Special Bundles"),
        };

        public event Action<List<ProductViewModel>> OnProductsChanged;
        public event Action<string, PurchaseOutcome> OnPurchaseResult;

        private int _selectedCategory = 0;
        private List<ProductViewModel> _currentProducts = new List<ProductViewModel>();

        /// <summary>The IAP executor this controller drives (may be null before scene wiring).</summary>
        public PurchaseExecutor Executor => _executor;

        public int SelectedCategory => _selectedCategory;
        public IReadOnlyList<ProductViewModel> CurrentProducts => _currentProducts;

        private void Awake()
        {
            if (SaveSystem.Data == null) SaveSystem.Load();
        }

        // ---- Categories --------------------------------------------------

        public void SelectCategory(int index)
        {
            if (index < 0 || index >= Categories.Count) return;
            _selectedCategory = index;
            RebuildCards();
        }

        // ---- Card data ----------------------------------------------------

        private void RebuildCards()
        {
            var category = Categories[_selectedCategory];
            _currentProducts = BuildCards(category);
            OnProductsChanged?.Invoke(_currentProducts);
        }

        private List<ProductViewModel> BuildCards(StoreCategory category)
        {
            // Only crystal packs are genuine purchasable candidates right now.
            // Draft/unregistered products are visible for direction but
            // always shown as unavailable.
            var list = new List<ProductViewModel>();

            foreach (var def in ProductCatalogue.GetAll())
            {
                if (def.Category != category.Category) continue;

                var owned = def.Type == ProductType.NonConsumable
                            && SaveSystem.Data.PermanentOwnership.Contains(def.Id);

                list.Add(new ProductViewModel
                {
                    ProductId = def.Id,
                    Name = PersianContents(def),
                    Contents = PersianContents(def),
                    Price = "…", // filled in by RefreshPricesAsync once SDK responds
                    Owned = owned,
                    Purchasable = def.IsPurchasable,
                    AvailableInBazaar = false
                });
            }
            return list;
        }

        /// <summary>
        /// Fetches real SKU details for the currently visible products and
        /// updates the card price + availability. Real prices, nothing invented.
        /// </summary>
        public async Task RefreshPricesAsync()
        {
            if (_executor == null || _executor.Manager == null)
            {
                Debug.LogWarning("[Store] No IAP manager — prices unavailable.");
                return;
            }

            // SKU details are only fetched after a successful connection.
            // Offline is a healthy state — the cards stay usable with no prices.
            var connect = await _executor.EnsureConnectionAsync();
            if (connect == null || connect.status != Status.Success)
            {
                Debug.LogWarning("[Store] Connection not successful — prices unavailable.");
                return;
            }

            // Only request SKU details for genuine, purchasable crystal packs.
            // Draft/future-category products are not registered in Bazaar and
            // must never be sent to the SDK as purchase targets.
            var ids = _currentProducts
                .Select(p => p.ProductId)
                .Where(id =>
                {
                    if (string.IsNullOrEmpty(id)) return false;
                    var def = ProductCatalogue.GetById(id);
                    return def != null && def.Category == ProductCategory.CrystalPacks;
                })
                .ToArray();

            if (ids.Length == 0) return;

            var result = await _executor.Manager.GetSkuDetailsAsync(string.Join(",", ids));
            if (result.status != Status.Success || result.data == null)
            {
                Debug.LogWarning($"[Store] GetSkuDetails failed: {result.status} {result.message}");
                return;
            }

            foreach (var product in _currentProducts)
            {
                var sku = result.data.FirstOrDefault(s => s.sku == product.ProductId);
                if (sku == null) continue;
                product.Price = string.IsNullOrWhiteSpace(sku.price) ? "—" : sku.price;
                product.AvailableInBazaar = sku.isAvailable;
            }
            OnProductsChanged?.Invoke(_currentProducts);
        }

        private static string PersianContents(ProductDefinition def)
        {
            // Use Persian numerals for display. English contents strings are the
            // source of truth in the catalogue; only the display format changes.
            if (def.Category == ProductCategory.CrystalPacks && def.CrystalAmount > 0)
                return $"{Persian.Number(def.CrystalAmount)} کریستال";
            if (def.Category == ProductCategory.ResourcePacks)
                return Persian.Digits(def.Contents);
            return Persian.Digits(def.Contents);
        }

        /// <summary>
        /// Restores permanent ownership and retries outstanding consumables.
        /// Only runs after a successful shared connection — restore never
        /// bypasses the connection gate. Shared connection == single in-flight.
        /// </summary>
        public async Task RestorePurchasesAsync()
        {
            if (_executor == null)
            {
                Debug.LogWarning("[Store] No executor — restore skipped.");
                return;
            }

            // Restore only after a successful connection.
            var connect = await _executor.EnsureConnectionAsync();
            if (connect == null || connect.status != Status.Success)
            {
                Debug.Log("[Store] Restore skipped — connection not successful.");
                return;
            }

            await _executor.RestorePurchasesAsync();
            RebuildCards(); // reflect restored ownership
        }

        // ---- Purchase ----------------------------------------------------

        public async Task<PurchaseOutcome> Purchase(string productId, Action<string> onStatus = null)
        {
            if (_executor == null)
            {
                onStatus?.Invoke("IAP not ready.");
                return PurchaseOutcome.IapNotReady;
            }

            var outcome = await _executor.RequestPurchaseAsync(productId, onStatus);

            if (outcome == PurchaseOutcome.Success)
            {
                RebuildCards(); // refresh ownership/balances
            }
            OnPurchaseResult?.Invoke(productId, outcome);
            return outcome;
        }
    }
}

#endif
