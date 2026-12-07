#if SIMORGH_BAZAAR_IAP
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bazaar.Data;
using Bazaar.Poolakey;
using Bazaar.Poolakey.Data;
using UnityEngine;

namespace SimorghDominion.IAP
{
    /// <summary>
    /// Low-level wrapper around the official Cafe Bazaar Poolakey SDK.
    /// Contains no purchase-granting logic — only SDK calls + safety gates.
    ///
    /// SECURITY: never bypass SecurityCheck. See BAZAAR_IAP_SETUP.md.
    /// Implements <see cref="IBazaarBridge"/> so the purchase flow can be
    /// unit-tested with an isolated test double.
    /// </summary>
    public class BazaarIapManager : MonoBehaviour, IBazaarBridge
    {
        /// <summary>
        /// RSA PUBLIC key of the app, obtained from the Bazaar developer panel.
        /// NOT a secret — this is designed to ship in the client.
        /// REPLACE the placeholder before shipping. The game refuses to purchase otherwise.
        /// </summary>
        public const string RSA_PUBLIC_KEY = "YOUR_RSA_PUBLIC_KEY_FROM_BAZAAR_PANEL";

        /// <summary>Used as the purchase payload — opaque support/verification id.</summary>
        public const string PAYLOAD = "simorgh-dominion";

        /// <summary>Raised when the SDK purchases flow has started (not finished).</summary>
        public event Action OnPurchaseStarted;

        private Payment _payment;
        private bool _initialized;

        /// <summary>True only when the SDK is initialised and has connected.</summary>
        public bool IsConnected { get; private set; }

        /// <summary>True when the key is a legitimate (non-placeholder) key.</summary>
        public bool IsConfigured =>
            !string.IsNullOrEmpty(RSA_PUBLIC_KEY) &&
            RSA_PUBLIC_KEY != "YOUR_RSA_PUBLIC_KEY_FROM_BAZAAR_PANEL";

        /// <summary>True on Android platforms (the only supported platform).</summary>
        public bool IsMobilePlatform => Application.platform == RuntimePlatform.Android;

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogWarning(
                    "[IAP] RSA_PUBLIC_KEY is still the placeholder. " +
                    "Bazaar purchases are disabled by design. Fill in the real key " +
                    "from your Bazaar developer panel before shipping.");
                return;
            }

            try
            {
                var securityCheck = SecurityCheck.Enable(RSA_PUBLIC_KEY);
                var paymentConfiguration = new PaymentConfiguration(securityCheck);
                _payment = new Payment(paymentConfiguration);
                _initialized = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[IAP] Initialisation failed: {e.Message}");
                _payment = null;
                _initialized = false;
            }
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        /// <summary>Connects to the Bazaar billing service. Returns the SDK result.</summary>
        public async Task<Result<bool>> ConnectAsync()
        {
            if (!_initialized || _payment == null)
            {
                return Fail<bool>("IAP is not initialised. Check RSA_PUBLIC_KEY and platform.");
            }

            if (!IsMobilePlatform)
            {
                // The SDK only supports Android. Return a synthetic failure so
                // callers handle it the same as a real Connect failure.
                return Fail<bool>("Bazaar plugins only support Android platform!");
            }

            var result = await _payment.Connect();
            IsConnected = result.status == Status.Success;
            if (result.status != Status.Success)
                Debug.LogWarning($"[IAP] Connect failed: status={result.status}, msg={result.message}");
            return result;
        }

        public void Disconnect()
        {
            try
            {
                _payment?.Disconnect();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAP] Disconnect failed: {e.Message}");
            }
            IsConnected = false;
        }

        /// <summary>
        /// Fetches real SKU details for the given comma-separated product ids.
        /// </summary>
        public async Task<Result<List<SKUDetails>>> GetSkuDetailsAsync(string productIds)
        {
            if (!_initialized || _payment == null)
                return Fail<List<SKUDetails>>("IAP not initialised.");
            if (string.IsNullOrWhiteSpace(productIds))
                return Fail<List<SKUDetails>>("No product ids provided.");

            try
            {
                return await _payment.GetSkuDetails(productIds);
            }
            catch (Exception e)
            {
                return Fail<List<SKUDetails>>(e.Message);
            }
        }

        /// <summary>
        /// Initiates a purchase. The SDK returns when the purchase flow finishes
        /// (or fails/cancels). The onStart event fires when the flow has started.
        /// </summary>
        public async Task<Result<PurchaseInfo>> PurchaseAsync(string productId)
        {
            if (!_initialized || _payment == null)
                return Fail<PurchaseInfo>("IAP not initialised.");
            if (string.IsNullOrEmpty(productId))
                return Fail<PurchaseInfo>("Missing productId.");

            try
            {
                return await _payment.Purchase(
                    productId,
                    SKUDetails.Type.inApp,
                    onStart: _ => OnPurchaseStarted?.Invoke(),
                    payload: PAYLOAD);
            }
            catch (Exception e)
            {
                return Fail<PurchaseInfo>(e.Message);
            }
        }

        /// <summary>Consumes a consumable purchase by token.</summary>
        public async Task<Result<bool>> ConsumeAsync(string purchaseToken)
        {
            if (!_initialized || _payment == null)
                return Fail<bool>("IAP not initialised.");
            if (string.IsNullOrEmpty(purchaseToken))
                return Fail<bool>("Missing purchase token.");

            try
            {
                return await _payment.Consume(purchaseToken);
            }
            catch (Exception e)
            {
                return Fail<bool>(e.Message);
            }
        }

        /// <summary>
        /// Fetches all products the player has purchased.
        /// </summary>
        public async Task<Result<List<PurchaseInfo>>> GetPurchasesAsync()
        {
            if (!_initialized || _payment == null)
                return Fail<List<PurchaseInfo>>("IAP not initialised.");

            try
            {
                return await _payment.GetPurchases(SKUDetails.Type.all);
            }
            catch (Exception e)
            {
                return Fail<List<PurchaseInfo>>(e.Message);
            }
        }

        // ---- Helpers ----------------------------------------------------

        private static Result<T> Fail<T>(string message)
        {
            return new Result<T>(Status.Failure, message);
        }
    }
}

#endif
