#if SIMORGH_BAZAAR_IAP
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Bazaar.Data;
using Bazaar.Poolakey.Data;
using NUnit.Framework;
using SimorghDominion.Core;
using SimorghDominion.Data;
using SimorghDominion.IAP;
using UnityEngine;

namespace SimorghDominion.Tests
{
    /// <summary>
    /// Isolated tests for the purchase flow using a test-only double (an
    /// <see cref="IBazaarBridge"/> implementation). These tests never touch the
    /// official SDK, a device, or a real Bazaar account. The mock answers the
    /// same call shape the production bridge answers — nothing more.
    ///
    /// IMPORTANT: these tests require the Unity + Bazaar SDK to be imported in
    /// order to compile (they reference Bazaar.Data types). They are not run
    /// in the build sandbox.
    /// </summary>
    public class PurchaseFlowTests
    {
        private static string _tempDir;
        private readonly List<GameObject> _created = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "simorgh-flow-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_tempDir);

            SaveSystem.FilePathOverride = Path.Combine(_tempDir, "save_local.json");
            PurchaseJournal.FilePathOverride = Path.Combine(_tempDir, "purchase_journal.json");

            // Ship-default build-time catalogue (empty in this repository).
            ProductCatalogue.SetBuildTimeForTest(ProductCatalogue.BuildTimeConfirmedProductIds);

            SaveSystem.Load();
            SaveSystem.RegisterProducts(ProductCatalogue.GetCrystalPacks().Select(p => p.Id));
        }

        [TearDown]
        public void TearDown()
        {
            // Clear registration state BEFORE resetting the path override,
            // so writes land in the throwaway temp dir.
            ProductCatalogue.SetBuildTimeForTest(ProductCatalogue.BuildTimeConfirmedProductIds);
            SaveSystem.ClearRegistered();
            SaveSystem.FilePathOverride = null;
            PurchaseJournal.FilePathOverride = null;

            foreach (var go in _created)
            {
                try { UnityEngine.Object.DestroyImmediate(go); }
                catch { }
            }
            _created.Clear();

            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); }
            catch { }
        }

        // ---- Test double --------------------------------------------------

        private class MockBridge : IBazaarBridge
        {
            public bool IsConfigured { get; set; } = true;
            public bool IsMobilePlatform => true;

            public event Action OnPurchaseStarted;

            public Func<Result<bool>> OnConnect = () => NewSuccessfulConnect();
            public Func<string, Result<PurchaseInfo>> OnPurchase = _ => null;
            public Func<string, Result<bool>> OnConsume = _ => MockBridge.NewSuccessfulConsume();
            public Func<Result<List<PurchaseInfo>>> OnGetPurchases = () => NewSuccessfulPurchases();

            public int ConnectCallCount;
            public int PurchaseCallCount;
            public int ConsumeCallCount;
            public int GetPurchasesCallCount;
            public int GetSkuDetailsCallCount;
            public List<string> GetSkuDetailsQueryIds = new List<string>();

            /// <summary>When set, PurchaseAsync waits on this task before answering.</summary>
            public Task BlockingPurchase;

            public Task<Result<bool>> ConnectAsync()
            {
                ConnectCallCount++;
                var r = OnConnect();
                return Task.FromResult(r);
            }

            public Func<string, Result<List<SKUDetails>>> OnGetSkuDetails = _ => NewEmptySkuList();

            public Task<Result<List<SKUDetails>>> GetSkuDetailsAsync(string productIds)
            {
                GetSkuDetailsCallCount++;
                GetSkuDetailsQueryIds.Add(productIds);
                return Task.FromResult(OnGetSkuDetails(productIds));
            }

            public async Task<Result<PurchaseInfo>> PurchaseAsync(string productId)
            {
                PurchaseCallCount++;
                if (BlockingPurchase != null)
                    await BlockingPurchase;
                OnPurchaseStarted?.Invoke();
                return OnPurchase(productId);
            }

            public Task<Result<bool>> ConsumeAsync(string purchaseToken)
            {
                ConsumeCallCount++;
                return Task.FromResult(OnConsume(purchaseToken));
            }

            public Task<Result<List<PurchaseInfo>>> GetPurchasesAsync()
            {
                GetPurchasesCallCount++;
                return Task.FromResult(OnGetPurchases());
            }

            internal static Result<bool> NewSuccessfulConnect()
            {
                return new Result<bool>(Status.Success, "connected") { data = true };
            }

            internal static Result<bool> NewSuccessfulConsume()
            {
                return new Result<bool>(Status.Success, "consumed") { data = true };
            }

            private static Result<List<PurchaseInfo>> NewSuccessfulPurchases()
            {
                return new Result<List<PurchaseInfo>>(Status.Success, "purchases") { data = new List<PurchaseInfo>() };
            }

            private static Result<List<SKUDetails>> NewEmptySkuList()
            {
                return new Result<List<SKUDetails>>(Status.Success, "sku ok") { data = new List<SKUDetails>() };
            }

            /// <summary>Builds a PurchaseInfo as the SDK would.</summary>
            public static PurchaseInfo MakePurchase(string orderId, string token, string productId,
                PurchaseInfo.State state = PurchaseInfo.State.Purchased,
                string packageName = null)
            {
                return new PurchaseInfo
                {
                    orderId = orderId,
                    purchaseToken = token,
                    productId = productId,
                    purchaseState = state,
                    // Mirrors the SDK default (the SDK always populates packageName).
                    packageName = packageName ?? Application.identifier
                };
            }
        }

        private static Result<PurchaseInfo> SuccessResult(PurchaseInfo purchase)
        {
            return new Result<PurchaseInfo>(Status.Success, "purchase ok") { data = purchase };
        }

        private PurchaseExecutor CreateExecutor(MockBridge bridge)
        {
            var go = new GameObject("FlowTestExecutor");
            _created.Add(go);
            var executor = go.AddComponent<PurchaseExecutor>();
            executor.SetBridgeForTest(bridge);
            return executor;
        }

        // ---- Tests ---------------------------------------------------------

        [Test]
        public async Task PurchaseSuccess_GrantsCrystalsExactlyOnce()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-1", "tok-1", "crystal_10000"))
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");
            await WaitForConsume(executor);

            Assert.AreEqual(PurchaseOutcome.Success, outcome);
            var save = SaveSystem.Data;
            Assert.AreEqual(10_000L, save.Crystals);
            Assert.AreEqual("order-1", save.LastGrantedOrderId);

            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.FindByOrderId(journal, "order-1");
            Assert.IsNotNull(entry);
            Assert.IsTrue(entry.GrantedToSave);
            Assert.AreEqual("Consumed", entry.State, "Consume must complete for consumable");
        }

        [Test]
        public async Task DuplicatePurchaseCallback_NeverGrantsTwice()
        {
            var calls = 0;
            var bridge = new MockBridge
            {
                OnPurchase = id =>
                {
                    calls++;
                    // Same order recorded twice from the SDK callback path.
                    return SuccessResult(MockBridge.MakePurchase("order-1", "tok-1", "crystal_10000"));
                }
            };
            var executor = CreateExecutor(bridge);

            // Simulate a duplicate SDK callback on the same order.
            var outcome = await executor.RequestPurchaseAsync("crystal_10000");
            await WaitForConsume(executor);
            var outcomeAgain = await executor.RequestPurchaseAsync("crystal_10000");

            // Second call must NOT double-grant (journal guard).
            Assert.AreEqual(PurchaseOutcome.Success, outcome);
            Assert.AreEqual(10_000L, SaveSystem.Data.Crystals, "no duplicate grant");
            Assert.GreaterOrEqual(calls, 2, "both calls should have reached the SDK");

            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.FindByOrderId(journal, "order-1");
            Assert.IsNotNull(entry);
            Assert.AreEqual(1, journal.Entries.Count);
        }

        [Test]
        public async Task ConcurrentPurchase_SecondCallIsRefused()
        {
            // Block the first flow for real so the second call observes the lock.
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var bridge = new MockBridge
            {
                BlockingPurchase = gate.Task,
                OnPurchase = id => NewPendingPurchase() // never completed before gate
            };
            var executor = CreateExecutor(bridge);

            var first = executor.RequestPurchaseAsync("crystal_10000");
            // Give the first flow a moment to reach the purchase call.
            await Task.Delay(100);

            var second = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.Refused, second);

            gate.SetResult(true);
            await Task.WhenAll(first);
        }

        [Test]
        public async Task Cancellation_GrantsNothing()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => new Result<PurchaseInfo>(Status.Canceled, "cancelled")
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.Cancelled, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);
            var journal = PurchaseJournal.Load();
            Assert.AreEqual(0, journal.Entries.Count, "no journal entry for a cancelled purchase");
        }

        [Test]
        public async Task Failure_GrantsNothing()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => new Result<PurchaseInfo>(Status.Failure, "offline")
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.Failed, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);
        }

        [Test]
        public async Task RefundedPurchase_NeverGrants()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-r", "tok-r", "crystal_10000", PurchaseInfo.State.Refunded))
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");
            await WaitForConsume(executor);

            Assert.AreEqual(PurchaseOutcome.RefundOrFinalized, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals, "refunded purchase never grants");
            var journal = PurchaseJournal.Load();
            Assert.IsNull(PurchaseJournal.FindByOrderId(journal, "order-r"));
        }

        [Test]
        public async Task ConsumeFailure_GrantPersistsAndCanRetry()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-c", "tok-c", "crystal_10000")),
                OnConsume = _ => new Result<bool>(Status.Failure, "consume failed")
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");
            await WaitForConsume(executor);

            Assert.AreEqual(PurchaseOutcome.Success, outcome);
            Assert.AreEqual(10_000L, SaveSystem.Data.Crystals, "grant survives a consume failure");

            // Journal must record the purchase as granted but NOT consumed.
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.FindByOrderId(journal, "order-c");
            Assert.IsNotNull(entry);
            Assert.IsTrue(entry.GrantedToSave);
            Assert.AreNotEqual("Consumed", entry.State);

            // Restore pass retries the consume — this is the crash-safe retry path.
            bridge.OnConsume = _ => new Result<bool>(Status.Success, "consumed") { data = true };
            bridge.OnGetPurchases = () => NewPurchasesResult(MockBridge.MakePurchase("order-c", "tok-c", "crystal_10000"));
            // Consume retry path — GetPurchases only enumerates SDK purchases;
            // for the retry test we trigger the unconsumed-retry logic directly:
            await executor.RestorePurchasesAsync();

            journal = PurchaseJournal.Load();
            entry = PurchaseJournal.FindByOrderId(journal, "order-c");
            Assert.AreEqual("Consumed", entry.State);
        }

        [Test]
        public async Task PermanentPurchase_GrantsOwnershipAndSkipsConsume()
        {
            // Draft permanent products are never registered — use a runtime loaned
            // registered permanent substitute? No: permanents are drafts only in this
            // catalogue. So we exercise the permanent branch directly using a mocked
            // bridge and a registered-by-test permanent id.
            // (This test documents the permanent path exists in the executor.)
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-p", "tok-p", "skin_golden_crown"))
            };
            var executor = CreateExecutor(bridge);

            // Force-register a permanent draft just for this isolated test.
            SaveSystem.RegisterProducts(new List<string> { "skin_golden_crown" });
            ProductCatalogue.MarkRegistered("skin_golden_crown", true);

            var outcome = await executor.RequestPurchaseAsync("skin_golden_crown");
            await WaitForConsume(executor);

            Assert.AreEqual(PurchaseOutcome.Success, outcome);
            Assert.IsTrue(SaveSystem.HasPermanentOwnership("skin_golden_crown"));
            Assert.AreEqual(0, bridge.ConsumeCallCount, "permanent purchases never consume");
        }

        [Test]
        public async Task UnknownProductId_Refused()
        {
            var bridge = new MockBridge { OnPurchase = _ => null };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("definitely_not_a_product");

            Assert.AreEqual(PurchaseOutcome.Refused, outcome);
            Assert.AreEqual(0, bridge.PurchaseCallCount, "unknown product never reaches the SDK");
        }

        [Test]
        public async Task UnregisteredProduct_Refused()
        {
            // "crystal_10000" is registered in SetUp; drop every registration so
            // "crystal_800000" is unpurchasable.
            SaveSystem.ClearRegistered();
            ProductCatalogue.ClearRegistered();

            var bridge = new MockBridge { OnPurchase = _ => null };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_800000");

            Assert.AreEqual(PurchaseOutcome.Refused, outcome);
            Assert.AreEqual(0, bridge.PurchaseCallCount);
        }

        [Test]
        public async Task NotConfigured_Refused()
        {
            var bridge = new MockBridge { IsConfigured = false };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.IapNotReady, outcome);
            Assert.AreEqual(0, bridge.ConnectCallCount, "no network call when unconfigured");
        }

        [Test]
        public async Task RestorePermanentOwnership_MergesWithoutDuplicates()
        {
            var bridge = new MockBridge();
            bridge.OnGetPurchases = () => NewPurchasesResult(
                MockBridge.MakePurchase("order-p1", "tok-p1", "skin_golden_crown"),
                MockBridge.MakePurchase("order-p2", "tok-p2", "skin_emerald_meadow"));

            var executor = CreateExecutor(bridge);
            await executor.RestorePurchasesAsync();

            Assert.IsTrue(SaveSystem.HasPermanentOwnership("skin_golden_crown"));
            Assert.IsTrue(SaveSystem.HasPermanentOwnership("skin_emerald_meadow"));

            // Second restore — ownership merged, not duplicated.
            await executor.RestorePurchasesAsync();
            Assert.AreEqual(1, SaveSystem.Data.PermanentOwnership.Count(id => id == "skin_golden_crown"));
            Assert.AreEqual(1, SaveSystem.Data.PermanentOwnership.Count(id => id == "skin_emerald_meadow"));
        }

        [Test]
        public async Task Restore_OutstandingConsumableRetry_ReGrantsNothingAndMarksConsumed()
        {
            // Simulate a crash: grant happened, consume never ran (journal
            // says Granted, save already has the crystals).
            SaveSystem.GrantCrystalsIfNotGranted(10_000L, "order-crash");
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-crash", "tok-crash", "crystal_10000");
            PurchaseJournal.MarkGranted(journal, entry);

            var bridge = new MockBridge();
            bridge.OnGetPurchases = () => NewPurchasesResult(
                MockBridge.MakePurchase("order-crash", "tok-crash", "crystal_10000"));
            var executor = CreateExecutor(bridge);

            await executor.RestorePurchasesAsync();

            // No re-grant (guarded path + journal), consume retried and marked.
            Assert.AreEqual(10_000L, SaveSystem.Data.Crystals, "no double grant after crash");
            journal = PurchaseJournal.Load();
            entry = PurchaseJournal.FindByOrderId(journal, "order-crash");
            Assert.AreEqual("Consumed", entry.State);
        }

        // ---- Hardening tests: registration, connection order, validation ----

        [Test]
        public void CleanInstall_EmptyLocalRegistrations_NothingPurchasable()
        {
            // Fresh install: save contains no registrations, build-time list is empty
            // (repository default). A player must never see a purchasable crystal pack.
            SaveSystem.ClearRegistered();
            ProductCatalogue.ClearRegistered();
            ProductCatalogue.SetBuildTimeForTest(new string[0]);

            Assert.IsFalse(ProductCatalogue.IsRegistered("crystal_10000"));
            var def = ProductCatalogue.GetById("crystal_10000");
            Assert.IsNotNull(def);
            Assert.IsFalse(def.IsPurchasable, "clean install never offers purchases");
            Assert.IsFalse(def.IsDraft, "crystal packs are not drafts; they are simply unregistered");
            Assert.AreEqual(0, ProductCatalogue.GetPurchasable().Count);
        }

        [Test]
        public void BuildTimeConfiguration_IsShippedRegistration_NotLocalSave()
        {
            // Build-time registration ships with the APK — it must NOT depend on
            // the developer's local persistentDataPath.
            SaveSystem.ClearRegistered();
            ProductCatalogue.ClearRegistered();
            ProductCatalogue.SetBuildTimeForTest(new[] { "crystal_10000" });

            Assert.IsTrue(ProductCatalogue.IsRegistered("crystal_10000"));
            Assert.IsTrue(ProductCatalogue.GetById("crystal_10000").IsPurchasable);
            Assert.IsFalse(ProductCatalogue.IsRegistered("crystal_20000"),
                "build-time registration must not widen to unconfirmed ids");
            Assert.IsFalse(ProductCatalogue.GetById("crystal_20000").IsPurchasable);
        }

        [Test]
        public async Task ConnectionFailure_PurchaseSkipsPurchaseAndNeverGrants()
        {
            var bridge = new MockBridge
            {
                OnConnect = () => new Result<bool>(Status.Failure, "no connection")
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.IapNotReady, outcome);
            Assert.AreEqual(0, bridge.PurchaseCallCount, "no purchase call without a successful connection");
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);
        }

        [Test]
        public async Task ConnectionFailure_RestoreSkipsGetPurchasesAndPreservesJournal()
        {
            // Simulate a crash after grant: journal says Granted, order not consumed yet.
            SaveSystem.GrantCrystalsIfNotGranted(10_000L, "order-crash");
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-crash", "tok-crash", "crystal_10000");
            PurchaseJournal.MarkGranted(journal, entry);

            var bridge = new MockBridge
            {
                OnConnect = () => new Result<bool>(Status.Failure, "no connection")
            };
            var executor = CreateExecutor(bridge);

            await executor.RestorePurchasesAsync();

            Assert.AreEqual(0, bridge.GetPurchasesCallCount, "GetPurchases must not run without a successful connection");

            // Journal entries are preserved — safe retry next launch.
            journal = PurchaseJournal.Load();
            var persisted = PurchaseJournal.FindByOrderId(journal, "order-crash");
            Assert.IsNotNull(persisted);
            Assert.IsTrue(persisted.GrantedToSave);
            Assert.AreEqual("Granted", persisted.State);
        }

        [Test]
        public async Task GetPurchasesException_PreservesJournalEntriesForRetry()
        {
            // Grant already happened — the SDK call throws. Nothing is lost.
            SaveSystem.GrantCrystalsIfNotGranted(10_000L, "order-crash2");
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-crash2", "tok-crash2", "crystal_10000");
            PurchaseJournal.MarkGranted(journal, entry);

            var bridge = new MockBridge
            {
                OnGetPurchases = () => throw new InvalidOperationException("sdk exploded")
            };
            var executor = CreateExecutor(bridge);

            // Must not throw, must not destroy the journal.
            await executor.RestorePurchasesAsync();

            journal = PurchaseJournal.Load();
            var persisted = PurchaseJournal.FindByOrderId(journal, "order-crash2");
            Assert.IsNotNull(persisted, "journal entry survives an exception in GetPurchasesAsync");
            Assert.IsTrue(persisted.GrantedToSave);
        }

        [Test]
        public async Task Purchase_UsesSingleSharedConnection_AcrossCalls()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-s", "tok-s", "crystal_10000"))
            };
            var executor = CreateExecutor(bridge);

            await executor.RequestPurchaseAsync("crystal_10000");
            await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(1, bridge.ConnectCallCount,
                "a single shared connection must be established per executor lifetime");
        }

        [Test]
        public async Task ConnectionFailure_ResetsSharedTask_AllowsRetry()
        {
            var calls = 0;
            var bridge = new MockBridge
            {
                OnConnect = () =>
                {
                    calls++;
                    return calls == 1
                        ? new Result<bool>(Status.Failure, "offline")
                        : MockBridge.NewSuccessfulConnect();
                },
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-retry", "tok-retry", "crystal_10000"))
            };
            var executor = CreateExecutor(bridge);

            var first = await executor.RequestPurchaseAsync("crystal_10000");
            Assert.AreEqual(PurchaseOutcome.IapNotReady, first);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);

            // Connection failure resets the shared task — retry must reconnect.
            var second = await executor.RequestPurchaseAsync("crystal_10000");
            Assert.AreEqual(PurchaseOutcome.Success, second);
            Assert.AreEqual(2, calls, "failure must reset the shared task so the next caller retries");
        }

        [Test]
        public async Task SKUDetails_RequestedOnlyAfterConnection()
        {
            // Offline: RefreshPricesAsync never queries the SDK.
            var offlineBridge = new MockBridge
            {
                OnConnect = () => new Result<bool>(Status.Failure, "offline")
            };
            var offlineExecutor = CreateExecutor(offlineBridge);
            var offlineController = CreateController(offlineExecutor);

            await offlineController.RefreshPricesAsync();

            Assert.AreEqual(0, offlineBridge.GetSkuDetailsCallCount,
                "SKU details must not be requested before a successful connection");

            // Online: exactly one SKU request per refresh.
            // NOTE (honesty): the mock cannot construct SKUDetails (the SDK's
            // SKUDetails has no parameterless ctor) — only call-counts are asserted
            // here. Price-update handling stays unverified until the SDK is imported.
            var onlineBridge = new MockBridge
            {
                OnConnect = () => MockBridge.NewSuccessfulConnect()
            };
            var onlineExecutor = CreateExecutor(onlineBridge);
            var onlineController = CreateController(onlineExecutor);
            onlineController.SelectCategory(0);

            await onlineController.RefreshPricesAsync();

            Assert.AreEqual(1, onlineBridge.GetSkuDetailsCallCount);
            Assert.AreEqual(1, onlineBridge.ConnectCallCount);

            // Second refresh: SKU queried again, but the shared connection is reused.
            await onlineController.RefreshPricesAsync();

            Assert.AreEqual(2, onlineBridge.GetSkuDetailsCallCount);
            Assert.AreEqual(1, onlineBridge.ConnectCallCount, "connection is shared, not per-call");
        }

        [Test]
        public async Task ProductIdMismatch_NeverGrants()
        {
            // The SDK reports a purchase of a DIFFERENT product than requested.
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-m", "tok-m", "crystal_20000"))
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000"); // asked for 10000

            Assert.AreEqual(PurchaseOutcome.Failed, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals, "mismatched purchase must never grant");

            var journal = PurchaseJournal.Load();
            Assert.IsNull(PurchaseJournal.FindByOrderId(journal, "order-m"));
        }

        [Test]
        public async Task MissingOrderId_NeverGrants()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("", "tok-o", "crystal_10000"))
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.Failed, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);
            Assert.AreEqual(0, PurchaseJournal.Load().Entries.Count);
        }

        [Test]
        public async Task MissingPurchaseToken_NeverGrants()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase("order-t", "", "crystal_10000"))
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.Failed, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);
            Assert.AreEqual(0, PurchaseJournal.Load().Entries.Count);
        }

        [Test]
        public async Task WrongPackageName_NeverGrants()
        {
            var bridge = new MockBridge
            {
                OnPurchase = id => SuccessResult(MockBridge.MakePurchase(
                    "order-p", "tok-p", "crystal_10000",
                    packageName: "com.attacker.fake"))
            };
            var executor = CreateExecutor(bridge);

            var outcome = await executor.RequestPurchaseAsync("crystal_10000");

            Assert.AreEqual(PurchaseOutcome.Failed, outcome);
            Assert.AreEqual(0L, SaveSystem.Data.Crystals);
        }

        [Test]
        public async Task ConsumeFailureRetriedOnRestore_NoDoubleGrant()
        {
            // Grant happened; consume failed. Restore must retry the consume
            // without double-granting.
            SaveSystem.GrantCrystalsIfNotGranted(10_000L, "order-retry-consume");
            var journal = PurchaseJournal.Load();
            var entry = PurchaseJournal.Record(journal, "order-retry-consume", "tok-retry-consume", "crystal_10000");
            PurchaseJournal.MarkGranted(journal, entry);

            var bridge = new MockBridge
            {
                OnConsume = _ => new Result<bool>(Status.Failure, "consume failed"),
                OnGetPurchases = () => NewPurchasesResult(
                    MockBridge.MakePurchase("order-retry-consume", "tok-retry-consume", "crystal_10000"))
            };
            var executor = CreateExecutor(bridge);

            await executor.RestorePurchasesAsync();

            Assert.AreEqual(10_000L, SaveSystem.Data.Crystals, "grant survives; never double-grant");
            journal = PurchaseJournal.Load();
            entry = PurchaseJournal.FindByOrderId(journal, "order-retry-consume");
            Assert.AreEqual("Granted", entry.State, "consume failed — journal must stay unconsumed");

            // Retry with a working consume — journal flips to Consumed.
            bridge.OnConsume = _ => MockBridge.NewSuccessfulConsume();
            await executor.RestorePurchasesAsync();

            journal = PurchaseJournal.Load();
            entry = PurchaseJournal.FindByOrderId(journal, "order-retry-consume");
            Assert.AreEqual("Consumed", entry.State);
            Assert.AreEqual(10_000L, SaveSystem.Data.Crystals, "still exactly one grant");
        }

        // ---- Helpers -------------------------------------------------------

        private SimorghDominion.Store.StoreController CreateController(PurchaseExecutor executor)
        {
            var go = new GameObject("FlowTestController");
            _created.Add(go);
            var controller = go.AddComponent<SimorghDominion.Store.StoreController>();
            // Inject the executor — no Inspector wiring in tests.
            controller.SetExecutorForTest(executor);
            return controller;
        }

        private static Result<PurchaseInfo> NewPendingPurchase()
        {
            // Simulates the SDK having started the flow but not completed it.
            return new Result<PurchaseInfo>(Status.Started, "started");
        }

        private static Result<List<PurchaseInfo>> NewPurchasesResult(params PurchaseInfo[] purchases)
        {
            return new Result<List<PurchaseInfo>>(Status.Success, "purchases")
            {
                data = new List<PurchaseInfo>(purchases)
            };
        }

        private async Task WaitForConsume(PurchaseExecutor executor)
        {
            // The consume is fire-and-forget in production; the test awaits it.
            var pending = executor.WaitForPendingConsumeAsync();
            if (pending != null && !pending.IsCompleted)
                await pending;
        }
    }
}

#endif
