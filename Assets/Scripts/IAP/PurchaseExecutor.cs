using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bazaar.Data;
using Bazaar.Poolakey;
using Bazaar.Poolakey.Data;
using SimorghDominion.Core;
using SimorghDominion.Data;
using UnityEngine;

namespace SimorghDominion.IAP
{
    /// <summary>Outcome of a purchase attempt, for the UI layer.</summary>
    public enum PurchaseOutcome
    {
        Success,
        Cancelled,
        Failed,
        Refused,          // product not purchasable / not registered yet
        IapNotReady,      // unconfigured (placeholder key) or non-Android
        RefundOrFinalized // refunded purchase — do not grant
    }

    /// <summary>High-level phase of the purchase flow (for UI loading states).</summary>
    public enum PurchasePhase
    {
        Idle,
        Connecting,
        AwaitingConfirmation,
        Done
    }

    /// <summary>
    /// Coordinates the Bazaar purchase flow:
    ///   validate → connect → purchase → grant (idempotently) → consume.
    /// Contains no direct SDK calls — delegates to <see cref="BazaarIapManager"/>.
    /// </summary>
    public class PurchaseExecutor : MonoBehaviour
    {
        [SerializeField] private BazaarIapManager _iapManager;

        /// <summary>Test-only override — null in production. All SDK calls route through <see cref="Bridge"/>.</summary>
        internal IBazaarBridge _bridgeOverride;

        /// <summary>Test seam — injects a test-only double. Never used in production.</summary>
        internal void SetBridgeForTest(IBazaarBridge bridge) => _bridgeOverride = bridge;

        /// <summary>The SDK surface this executor drives.</summary>
        public IBazaarBridge Bridge => (_bridgeOverride ?? _iapManager) as IBazaarBridge;

        private bool _pendingPurchase;   // prevents duplicate concurrent purchases
        private Task _pendingConsume;    // fire-and-forget consume, awaitable in tests

        /// <summary>Test-only seam — await the pending consume (production fire-and-forget).</summary>
        internal Task WaitForPendingConsumeAsync() => _pendingConsume ?? Task.CompletedTask;

        /// <summary>Fires on phase changes for the UI loading state.</summary>
        public event Action<PurchasePhase> OnPhaseChanged;

        private void Awake()
        {
            SaveSystem.Load();
        }

        /// <summary>Returns the SDK surface the executor uses (production: the BazaarIapManager).</summary>
        public IBazaarBridge Manager => Bridge;

        /// <summary>True while a purchase flow is in flight.</summary>
        public bool IsPending => _pendingPurchase;

        private void SetPhase(PurchasePhase phase)
        {
            try
            {
                OnPhaseChanged?.Invoke(phase);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Phase callback failed: {e.Message}");
            }
        }

        /// <summary>
        /// Validates the product and kicks off the purchase flow.
        /// Safe to call from the UI: duplicate/parallel calls are ignored.
        /// </summary>
        public async Task<PurchaseOutcome> RequestPurchaseAsync(string productId, Action<string> onStatus = null)
        {
            if (_pendingPurchase)
            {
                Debug.LogWarning("[IAP] Purchase already in progress — ignored duplicate call.");
                SetPhase(PurchasePhase.Done);
                return PurchaseOutcome.Refused;
            }

            _pendingPurchase = true;
            var outcome = PurchaseOutcome.Failed;
            SetPhase(PurchasePhase.Connecting);

            try
            {
                var definition = ProductCatalogue.GetById(productId);
                if (definition == null)
                {
                    onStatus?.Invoke("Unknown product.");
                    outcome = PurchaseOutcome.Refused;
                    SetPhase(PurchasePhase.Done);
                    return outcome;
                }

                if (!definition.IsPurchasable)
                {
                    onStatus?.Invoke("Product is not available yet.");
                    outcome = PurchaseOutcome.Refused;
                    SetPhase(PurchasePhase.Done);
                    return outcome;
                }

                var bridge = Bridge;
                if (bridge == null || !bridge.IsConfigured)
                {
                    onStatus?.Invoke("Purchases are not configured.");
                    outcome = PurchaseOutcome.IapNotReady;
                    SetPhase(PurchasePhase.Done);
                    return outcome;
                }

                onStatus?.Invoke("Connecting to Bazaar...");
                var connectResult = await bridge.ConnectAsync();
                if (connectResult.status != Status.Success)
                {
                    onStatus?.Invoke("Bazaar connection failed.");
                    outcome = PurchaseOutcome.IapNotReady;
                    SetPhase(PurchasePhase.Done);
                    return outcome;
                }

                SetPhase(PurchasePhase.AwaitingConfirmation);
                onStatus?.Invoke("Waiting for your confirmation...");

                // Register callback for UI loading state.
                bridge.OnPurchaseStarted += HandlePurchaseStarted;

                Result<PurchaseInfo> result;
                try
                {
                    result = await bridge.PurchaseAsync(productId);
                }
                finally
                {
                    bridge.OnPurchaseStarted -= HandlePurchaseStarted;
                }

                SetPhase(PurchasePhase.Done);
                outcome = ResolveResult(result, definition, onStatus);
                return outcome;
            }
            catch (Exception e)
            {
                Debug.LogError($"[IAP] Purchase flow failed: {e.Message}");
                onStatus?.Invoke("Purchase failed.");
                SetPhase(PurchasePhase.Done);
                return PurchaseOutcome.Failed;
            }
            finally
            {
                _pendingPurchase = false;
            }
        }

        private void HandlePurchaseStarted()
        {
            Debug.Log("[IAP] Purchase flow started.");
        }

        private PurchaseOutcome ResolveResult(Result<PurchaseInfo> result, ProductDefinition definition, Action<string> onStatus)
        {
            if (result == null)
            {
                onStatus?.Invoke("No result from Bazaar.");
                return PurchaseOutcome.Failed;
            }

            // Canonical success: SDK Success + state Purchased.
            if (result.status == Status.Success && result.data != null)
            {
                var data = result.data;

                if (data.purchaseState != PurchaseInfo.State.Purchased)
                {
                    onStatus?.Invoke("Purchase state is not Purchased.");
                    // Never grant anything on a refunded/consumed state.
                    return PurchaseOutcome.RefundOrFinalized;
                }

                return GrantAndConsume(data, definition, onStatus);
            }

            // Non-success: map SDK status to outcome without granting anything.
            switch (result.status)
            {
                case Status.Canceled:
                    onStatus?.Invoke("Purchase cancelled.");
                    return PurchaseOutcome.Cancelled;
                case Status.Failure:
                case Status.Disconnected:
                    onStatus?.Invoke(result.message ?? "Purchase failed.");
                    return PurchaseOutcome.Failed;
                case Status.LoginBazaar:
                    onStatus?.Invoke("Please sign in to Bazaar.");
                    return PurchaseOutcome.IapNotReady;
                case Status.UpdateBazaar:
                    onStatus?.Invoke("Bazaar needs to be updated.");
                    return PurchaseOutcome.IapNotReady;
                case Status.InstallBazaar:
                    onStatus?.Invoke("Bazaar needs to be installed.");
                    return PurchaseOutcome.IapNotReady;
                case Status.Started:
                    // On startup callback; the flow hasn't ended — treat as pending.
                    onStatus?.Invoke("Waiting for your confirmation...");
                    return PurchaseOutcome.Failed;
                default:
                    onStatus?.Invoke(result.message ?? "Purchase failed.");
                    return PurchaseOutcome.Failed;
            }
        }

        /// <summary>
        /// Grants the paid contents to the local save, records it in the
        /// journal, then consumes the token (consumables only).
        /// All steps are idempotent.
        /// </summary>
        private PurchaseOutcome GrantAndConsume(PurchaseInfo data, ProductDefinition definition, Action<string> onStatus)
        {
            // --- Journal (idempotent) ----------------------------------------
            // Record FIRST so a crash between grant and mark is self-healing on
            // next startup: the entry exists with GrantedToSave=false, and the
            // restore pass re-grants exactly once.
            var journal = PurchaseJournal.Load();
            var journalEntry = PurchaseJournal.Record(journal, data.orderId, data.purchaseToken, data.productId);

            bool alreadyGranted = journalEntry.GrantedToSave;

            // --- Grant ------------------------------------------------------
            // Crystal grants go through the order-id-guarded path so a crash
            // between the save write and the journal mark cannot double-grant.
            if (!alreadyGranted && definition.Type == ProductType.Consumable)
            {
                SaveSystem.GrantCrystalsIfNotGranted(definition.CrystalAmount, data.orderId);
                journalEntry.GrantedCrystals = definition.CrystalAmount;
                journalEntry.GrantedType = "Consumable";
                PurchaseJournal.MarkGranted(journal, journalEntry);
            }
            else if (!alreadyGranted && definition.Type == ProductType.NonConsumable)
            {
                SaveSystem.GrantPermanentOwnership(definition.Id);
                journalEntry.GrantedType = "NonConsumable";
                PurchaseJournal.MarkGranted(journal, journalEntry);
            }
            // If already granted (duplicate callback): do NOT grant again.

            if (alreadyGranted)
                onStatus?.Invoke("Already granted — nothing new.");
            else if (definition.Type == ProductType.Consumable)
                onStatus?.Invoke($"Added {definition.CrystalAmount:N0} crystals.");
            else
                onStatus?.Invoke("Permanent ownership granted.");

            // --- Consume (consumables only) ----------------------------------
            // Consumables must be consumed so Bazaar never double-grants on
            // restore. Permanent products are never consumed. An already
            // consumed token is never re-consumed.
            if (definition.Type == ProductType.Consumable &&
                journalEntry.State != "Consumed" &&
                !string.IsNullOrEmpty(journalEntry.PurchaseToken))
            {
                // Fire-and-forget consume; we do not hold up the UI. The journal
                // keeps the token for a safe retry on next app start.
                _pendingConsume = ConsumeAfterGrantAsync(journalEntry.PurchaseToken);
            }

            return PurchaseOutcome.Success;
        }

        private async Task ConsumeAfterGrantAsync(string purchaseToken)
        {
            try
            {
                var bridge = Bridge;
                if (bridge == null) return;
                var result = await bridge.ConsumeAsync(purchaseToken);
                if (result.status == Status.Success)
                {
                    var journal = PurchaseJournal.Load();
                    var entry = PurchaseJournal.FindByToken(journal, purchaseToken);
                    if (entry != null)
                    {
                        PurchaseJournal.MarkConsumed(journal, entry);
                        Debug.Log("[IAP] Consumed purchase token.");
                    }
                }
                else
                {
                    // Do NOT fail the grant — the purchase already succeeded.
                    // The token remains unconsumed and is retried on app start.
                    Debug.LogWarning($"[IAP] Consume failed: {result.status} {result.message}");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Consume failed: {e.Message}");
            }
        }

        /// <summary>
        /// Restores permanent ownership from Bazaar's server-side purchase
        /// list and re-attempts consumption of outstanding consumables.
        /// Safe to call at app start after Connect succeeds.
        /// </summary>
        public async Task RestorePurchasesAsync()
        {
            var bridge = Bridge;
            if (bridge == null || !bridge.IsConfigured)
            {
                Debug.Log("[IAP] Restore skipped — IAP not configured.");
                return;
            }

            // Always connect before roster/purchase queries (official flow).
            try
            {
                await bridge.ConnectAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Restore connect failed: {e.Message}");
                return;
            }

            var result = await bridge.GetPurchasesAsync();
            if (result.status != Status.Success || result.data == null)
            {
                Debug.Log($"[IAP] Restore failed: {result.status} {result.message}");
                return;
            }

            var journal = PurchaseJournal.Load();
            var ownedPermanents = new List<string>();

            foreach (var purchase in result.data)
            {
                if (purchase == null) continue;
                var definition = ProductCatalogue.GetById(purchase.productId);
                if (definition == null) continue;

                if (definition.Type == ProductType.NonConsumable)
                {
                    if (purchase.purchaseState == PurchaseInfo.State.Purchased)
                        ownedPermanents.Add(purchase.productId);
                    continue;
                }

                // Consumable restoration:
                if (purchase.purchaseState != PurchaseInfo.State.Purchased)
                    continue; // already consumed / refunded — do not re-grant

                var entry = PurchaseJournal.Record(journal, purchase.orderId, purchase.purchaseToken, purchase.productId);
                if (!entry.GrantedToSave)
                {
                    SaveSystem.GrantCrystalsIfNotGranted(definition.CrystalAmount, purchase.orderId);
                    entry.GrantedCrystals = definition.CrystalAmount;
                    entry.GrantedType = "Consumable";
                    PurchaseJournal.MarkGranted(journal, entry);
                }
                if (!string.IsNullOrEmpty(entry.PurchaseToken) && entry.State != "Consumed")
                {
                    await ConsumeAfterGrantAsync(entry.PurchaseToken);
                }
            }

            if (ownedPermanents.Count > 0)
            {
                SaveSystem.MergePermanentOwnership(ownedPermanents);
                Debug.Log($"[IAP] Restored {ownedPermanents.Count} permanent product(s).");
            }

            // Retry consumption of anything still outstanding.
            // Reload — the Consume calls above re-wrote the file.
            journal = PurchaseJournal.Load();
            foreach (var entry in PurchaseJournal.GetUnconsumed(journal))
            {
                if (!string.IsNullOrEmpty(entry.PurchaseToken))
                    await ConsumeAfterGrantAsync(entry.PurchaseToken);
            }
        }
    }
}
