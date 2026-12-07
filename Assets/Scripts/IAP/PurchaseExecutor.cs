#if SIMORGH_BAZAAR_IAP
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

        /// <summary>Memoized successful connection result — offline retry stays allowed.</summary>
        private Result<bool> _successfulConnectionResult;

        /// <summary>The in-flight connect — concurrent callers share this one task.</summary>
        private Task<Result<bool>> _inflightConnectionTask;

        /// <summary>
        /// Establishes the Bazaar connection at most once per lifetime. Concurrent
        /// callers share one in-flight task. On success the result is memoized and
        /// reused; on failure the memos are cleared so the next caller retries.
        /// Offline is a healthy state — this returns the SDK result without throwing.
        /// </summary>
        public async Task<Result<bool>> EnsureConnectionAsync()
        {
            if (_successfulConnectionResult != null)
                return _successfulConnectionResult;

            if (_inflightConnectionTask != null)
                return await _inflightConnectionTask;

            var task = ConnectCoreAsync();
            _inflightConnectionTask = task;
            try
            {
                var result = await task;
                if (result != null && result.status == Status.Success)
                    _successfulConnectionResult = result; // memoized — retry-safe
                return result ?? new Result<bool>(Status.Failure, "No connection result.");
            }
            finally
            {
                _inflightConnectionTask = null; // in-flight marker cleared;
                                                 // a later retry re-connects.
            }
        }

        private async Task<Result<bool>> ConnectCoreAsync()
        {
            var bridge = Bridge;
            if (bridge == null || !bridge.IsConfigured)
            {
                return new Result<bool>(Status.Failure, "IAP not configured.");
            }
            try
            {
                var result = await bridge.ConnectAsync();
                if (result == null || result.status != Status.Success)
                    Debug.LogWarning($"[IAP] Connect result not successful: {(result == null ? "no result" : result.status.ToString())}");
                return result ?? new Result<bool>(Status.Failure, "No connection result.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Connection attempt failed: {e.Message}");
                return new Result<bool>(Status.Failure, e.Message);
            }
        }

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
                var connectResult = await EnsureConnectionAsync();
                if (connectResult == null || connectResult.status != Status.Success)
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
                outcome = ResolveResult(result, definition, productId, onStatus);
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

        /// <summary>
        /// Validates SDK-returned purchase data BEFORE anything is granted.
        /// Returns null when the data is valid, otherwise a human-readable reason.
        /// </summary>
        /// <remarks>
        /// Purchase path (live callback): purchaseState is parsed by the SDK and is
        /// verified. Restore path: the SDK 2.1.1 never parses purchaseState on
        /// GetPurchases (it defaults to Purchased=0), so the state check is skipped
        /// there — the other fields are still required.
        /// </remarks>
        private static string ValidatePurchaseData(PurchaseInfo data, string requestedProductId, bool verifyState)
        {
            if (data == null) return "No purchase data.";
            if (verifyState && data.purchaseState != PurchaseInfo.State.Purchased)
                return "Purchase state is not Purchased.";
            if (string.IsNullOrEmpty(data.orderId))
                return "Purchase orderId is empty.";
            if (string.IsNullOrEmpty(data.purchaseToken))
                return "Purchase token is empty.";
            if (data.productId != requestedProductId)
                return $"Purchased product '{data.productId}' does not match requested '{requestedProductId}'.";
            // packageName verification — only meaningful when the platform exposes the identifier.
            if (!string.IsNullOrEmpty(Application.identifier) && data.packageName != Application.identifier)
                return $"Package name '{data.packageName}' does not match this app.";
            return null;
        }

        private PurchaseOutcome ResolveResult(Result<PurchaseInfo> result, ProductDefinition definition, string requestedProductId, Action<string> onStatus)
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

                // purchaseState mismatch: already refunded / consumed — the grant must never happen.
                if (data.purchaseState != PurchaseInfo.State.Purchased)
                {
                    onStatus?.Invoke("Purchase state is not Purchased.");
                    return PurchaseOutcome.RefundOrFinalized;
                }

                // Strict validation — mismatch/empty fields are never granted.
                var validationError = ValidatePurchaseData(data, requestedProductId, verifyState: true);
                if (validationError != null)
                {
                    Debug.LogWarning($"[IAP] Rejected purchase: {validationError}");
                    onStatus?.Invoke(validationError);
                    return PurchaseOutcome.Failed;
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
        /// Safe to call at app start. Never clears or rewrites the journal on
        /// failure — outstanding entries are preserved for safe retry.
        /// </summary>
        public async Task RestorePurchasesAsync()
        {
            var bridge = Bridge;
            if (bridge == null || !bridge.IsConfigured)
            {
                Debug.Log("[IAP] Restore skipped — IAP not configured.");
                return;
            }

            // Single shared connect — the same task used by purchase and refresh.
            // Only a successful connection proceeds to GetPurchasesAsync.
            Result<bool> connectResult;
            try
            {
                connectResult = await EnsureConnectionAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Restore connect failed: {e.Message}");
                return;
            }
            if (connectResult == null || connectResult.status != Status.Success)
            {
                Debug.Log($"[IAP] Restore skipped — connection not successful ({(connectResult == null ? "no result" : connectResult.status.ToString())}).");
                return;
            }

            Result<List<PurchaseInfo>> result;
            try
            {
                result = await bridge.GetPurchasesAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Restore failed — GetPurchasesAsync threw: {e.Message}");
                return; // journal entries untouched — safe retry next launch
            }
            if (result == null || result.status != Status.Success || result.data == null)
            {
                Debug.Log($"[IAP] Restore failed: {(result == null ? "no result" : result.status.ToString())}");
                return;
            }

            var ownedPermanents = new List<string>();

            foreach (var purchase in result.data)
            {
                try
                {
                    if (purchase == null) continue;
                    var definition = ProductCatalogue.GetById(purchase.productId);
                    if (definition == null) continue;

                    if (definition.Type == ProductType.NonConsumable)
                    {
                        // Skip state check on restore (unparseable — defaults to Purchased=0);
                        // id/token/packageName are still required for a permanent grant.
                        var permanentError = ValidatePurchaseData(purchase, purchase.productId, verifyState: false);
                        if (permanentError != null)
                        {
                            Debug.LogWarning($"[IAP] Skipped unverifiable permanent purchase: {permanentError}");
                            continue;
                        }
                        ownedPermanents.Add(purchase.productId);
                        continue;
                    }

                    // Consumable restoration: strict validation BEFORE any grant.
                    // (purchaseState is not parsed on restore — it defaults to Purchased —
                    //  but guard against an explicit non-Purchased state anyway.)
                    if (purchase.purchaseState != PurchaseInfo.State.Purchased)
                        continue; // already consumed / refunded — do not re-grant

                    var validationError = ValidatePurchaseData(purchase, purchase.productId, verifyState: false);
                    if (validationError != null)
                    {
                        Debug.LogWarning($"[IAP] Skipped unverifiable consumable purchase: {validationError}");
                        continue; // do not grant, do not journal-mark
                    }

                    var journal = PurchaseJournal.Load();
                    var entry = PurchaseJournal.Record(journal, purchase.orderId, purchase.purchaseToken, purchase.productId);
                    if (!entry.GrantedToSave)
                    {
                        SaveSystem.GrantCrystalsIfNotGranted(definition.CrystalAmount, purchase.orderId);
                        entry.GrantedCrystals = definition.CrystalAmount;
                        entry.GrantedType = "Consumable";
                        PurchaseJournal.MarkGranted(journal, entry);
                    }
                    // Re-load (the grant writes may have replaced the file) and re-check.
                    journal = PurchaseJournal.Load();
                    entry = PurchaseJournal.FindByOrderId(journal, purchase.orderId);
                    if (entry != null && !string.IsNullOrEmpty(entry.PurchaseToken) && entry.State != "Consumed")
                    {
                        await ConsumeAfterGrantAsync(entry.PurchaseToken);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[IAP] Restore entry skipped: {e.Message}");
                }
            }

            if (ownedPermanents.Count > 0)
            {
                try
                {
                    SaveSystem.MergePermanentOwnership(ownedPermanents);
                    Debug.Log($"[IAP] Restored {ownedPermanents.Count} permanent product(s).");
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[IAP] Restore failed to merge ownership: {e.Message}");
                }
            }

            // Retry consumption of anything still outstanding.
            // Reload — the Consume calls above re-wrote the file.
            try
            {
                var journal = PurchaseJournal.Load();
                foreach (var entry in PurchaseJournal.GetUnconsumed(journal))
                {
                    if (!string.IsNullOrEmpty(entry.PurchaseToken))
                        await ConsumeAfterGrantAsync(entry.PurchaseToken);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Unconsumed-entry retry failed: {e.Message}");
            }
        }
    }
}

#endif
