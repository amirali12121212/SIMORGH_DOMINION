#if SIMORGH_BAZAAR_IAP
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimorghDominion.Core;
using SimorghDominion.Data;

namespace SimorghDominion.Tests
{
    /// <summary>
    /// EditMode tests for the store system. These verify pure logic only —
    /// NO Bazaar calls happen in tests. They require Unity Editor/PlayMode
    /// to run (no test runner here).
    /// </summary>
    public class StoreSystemTests
    {
        private static string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "simorgh-test-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_tempDir);

            // Redirect save/journal to the temp dir for isolation.
            SaveSystem.FilePathOverride = Path.Combine(_tempDir, "save_local.json");
            PurchaseJournal.FilePathOverride = Path.Combine(_tempDir, "purchase_journal.json");

            // Fresh in-memory state from the (fresh) temp file.
            SaveSystem.Load();
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.FilePathOverride = null;
            PurchaseJournal.FilePathOverride = null;

            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); }
            catch { /* best-effort cleanup */ }
        }

        // ---- Catalogue -----------------------------------------------------

        [Test]
        public void CrystalPacks_CountIsFifteen()
        {
            Assert.AreEqual(15, ProductCatalogue.GetCrystalPacks().Count);
        }

        [Test]
        public void CrystalPacks_MatchProposedAmounts()
        {
            var expected = new Dictionary<string, long>
            {
                { "crystal_10000", 10_000 },
                { "crystal_20000", 20_000 },
                { "crystal_35000", 35_000 },
                { "crystal_50000", 50_000 },
                { "crystal_75000", 75_000 },
                { "crystal_100000", 100_000 },
                { "crystal_150000", 150_000 },
                { "crystal_200000", 200_000 },
                { "crystal_250000", 250_000 },
                { "crystal_350000", 350_000 },
                { "crystal_450000", 450_000 },
                { "crystal_500000", 500_000 },
                { "crystal_600000", 600_000 },
                { "crystal_700000", 700_000 },
                { "crystal_800000", 800_000 },
            };

            foreach (var def in ProductCatalogue.GetCrystalPacks())
            {
                Assert.IsTrue(expected.ContainsKey(def.Id), $"Missing expected id {def.Id}");
                Assert.AreEqual(expected[def.Id], def.CrystalAmount, $"Amount mismatch for {def.Id}");
                Assert.False(def.IsDraft, $"{def.Id} must not be draft");
            }
        }

        [Test]
        public void AllIds_AreUniqueAndMatchCsv()
        {
            var ids = ProductCatalogue.GetAllIds();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(StringComparer.Ordinal),
                "Duplicate product ids found");

            // Cross-check against the importable CSV
            var csvPath = Path.Combine(Application.dataPath, "..", "docs", "catalogue", "store_products.csv");
            if (!File.Exists(csvPath))
            {
                Assert.Fail($"CSV not found: {csvPath}");
                return;
            }

            var csvIds = File.ReadAllLines(csvPath)
                .Where(l => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("#"))
                .Where(l => !l.TrimStart().StartsWith("product_id"))
                .Select(l => l.Split(',').FirstOrDefault()?.Trim().Trim('"'))
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToList();

            var csvSet = new HashSet<string>(csvIds, StringComparer.Ordinal);
            var csSet = new HashSet<string>(ids, StringComparer.Ordinal);

            CollectionAssert.AreEquivalent(csvSet.ToList(), csSet.ToList(),
                "C# catalogue and CSV disagree on product ids");
        }

        [Test]
        public void DraftProducts_AreNeverPurchasable()
        {
            foreach (var def in ProductCatalogue.GetAll().Where(p => p.IsDraft))
            {
                Assert.False(def.IsPurchasable, $"Draft product {def.Id} became purchasable");
                Assert.False(def.IsRegistered, $"Draft product {def.Id} claims to be registered");
            }
        }

        // ---- Save -----------------------------------------------------------

        [Test]
        public void GrantCrystals_AddsAmounts()
        {
            SaveSystem.Load();
            SaveSystem.GrantCrystals(10_000);
            SaveSystem.GrantCrystals(20_000);

            // Reload from disk to prove persistence
            SaveSystem.Load();
            Assert.AreEqual(30_000L, SaveSystem.Data.Crystals);
        }

        [Test]
        public void GrantPermanentOwnership_IsIdempotent()
        {
            SaveSystem.Load();
            SaveSystem.GrantPermanentOwnership("skin_golden_crown");
            SaveSystem.GrantPermanentOwnership("skin_golden_crown"); // duplicate call

            Assert.AreEqual(1, SaveSystem.Data.PermanentOwnership.Count(
                s => s == "skin_golden_crown"));
        }

        [Test]
        public void RegisterProducts_PersistsAndSyncCatalogue()
        {
            SaveSystem.Load();
            SaveSystem.RegisterProducts(new List<string> { "crystal_10000", "crystal_800000" });

            SaveSystem.Load(); // re-read from disk
            Assert.IsTrue(SaveSystem.Data.RegisteredProducts.Contains("crystal_10000"));
            Assert.IsTrue(SaveSystem.Data.RegisteredProducts.Contains("crystal_800000"));

            // Catalogue static in-memory set synced
            Assert.IsTrue(ProductCatalogue.GetById("crystal_10000").IsRegistered);
            Assert.IsTrue(ProductCatalogue.GetById("crystal_10000").IsPurchasable);
        }

        [Test]
        public void GrantCrystals_ThenReload_BalancesSurvive()
        {
            SaveSystem.Load();
            SaveSystem.GrantCrystals(150_000);
            SaveSystem.Load(); // simulate app restart
            Assert.AreEqual(150_000L, SaveSystem.Data.Crystals);
        }

        // ---- Journal --------------------------------------------------------

        [Test]
        public void Journal_RecordIsIdempotent()
        {
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-123", "token-abc", "crystal_10000");
            var entryAgain = PurchaseJournal.Record(journal, "order-123", "token-abc", "crystal_10000");

            Assert.AreEqual("order-123", entry.OrderId);
            Assert.AreEqual("order-123", entryAgain.OrderId);
            Assert.AreEqual(1, journal.Entries.Count);
        }

        [Test]
        public void Journal_GrantIsSingleTime()
        {
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-1", "token-1", "crystal_10000");

            bool first = PurchaseJournal.MarkGranted(journal, entry);
            bool second = PurchaseJournal.MarkGranted(journal, entry);

            Assert.IsTrue(first);
            Assert.IsFalse(second, "Grant must not occur twice");
            Assert.AreEqual("Granted", entry.State);
        }

        [Test]
        public void Journal_Consume_IsIdempotent()
        {
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-2", "token-2", "crystal_10000");
            PurchaseJournal.MarkGranted(journal, entry);

            PurchaseJournal.MarkConsumed(journal, entry);
            PurchaseJournal.MarkConsumed(journal, entry); // duplicate call

            Assert.AreEqual("Consumed", entry.State);
        }

        [Test]
        public void Journal_UnconsumedReturnsOnlyOutstanding()
        {
            var journal = PurchaseJournal.Load();
            var a = PurchaseJournal.Record(journal, "order-a", "token-a", "crystal_10000");
            PurchaseJournal.MarkGranted(journal, a);
            var b = PurchaseJournal.Record(journal, "order-b", "token-b", "crystal_20000");
            PurchaseJournal.MarkGranted(journal, b);
            PurchaseJournal.MarkConsumed(journal, b);

            var outstanding = PurchaseJournal.GetUnconsumed(journal);

            Assert.AreEqual(1, outstanding.Count);
            Assert.AreEqual("order-a", outstanding[0].OrderId);
        }

        // ---- Catalogue vs save ----------------------------------------------

        [Test]
        public void RegisteredCrystalPack_BecomesPurchasable()
        {
            SaveSystem.ClearRegistered();
            ProductCatalogue.ClearRegistered();
            SaveSystem.Load();
            Assert.False(ProductCatalogue.GetById("crystal_10000").IsPurchasable);

            SaveSystem.Load();
            SaveSystem.RegisterProducts(new List<string> { "crystal_10000" });
            Assert.True(ProductCatalogue.GetById("crystal_10000").IsPurchasable);
        }

    }
}

#endif
