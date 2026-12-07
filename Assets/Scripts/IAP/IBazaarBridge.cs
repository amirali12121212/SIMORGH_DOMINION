#if SIMORGH_BAZAAR_IAP
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bazaar.Data;
using Bazaar.Poolakey.Data;

namespace SimorghDominion.IAP
{
    /// <summary>
    /// Thin abstraction over the Cafe Bazaar Poolakey SDK surface used by the
    /// purchase flow. Production implementation: <see cref="BazaarIapManager"/>
    /// (which delegates to the official <c>Bazaar.Poolakey.Payment</c> class).
    ///
    /// Isolated unit tests substitute a small test-only double that implements
    /// this interface — nothing here pretends to be the SDK. It is a seam that
    /// lets the flow logic be exercised without a device or a real Bazaar account.
    /// </summary>
    public interface IBazaarBridge
    {
        /// <summary>True when the RSA key is real (not the placeholder).</summary>
        bool IsConfigured { get; }

        /// <summary>True on Android (the only supported platform).</summary>
        bool IsMobilePlatform { get; }

        /// <summary>Raised when the SDK purchase flow has started (not finished).</summary>
        event Action OnPurchaseStarted;

        /// <summary>Connects to the Bazaar billing service.</summary>
        Task<Result<bool>> ConnectAsync();

        /// <summary>Fetches SKU title/price/availability for the given comma-separated ids.</summary>
        Task<Result<List<SKUDetails>>> GetSkuDetailsAsync(string productIds);

        /// <summary>Initiates a purchase.</summary>
        Task<Result<PurchaseInfo>> PurchaseAsync(string productId);

        /// <summary>Consumes a consumable purchase token.</summary>
        Task<Result<bool>> ConsumeAsync(string purchaseToken);

        /// <summary>Fetches all purchases recorded by the SDK.</summary>
        Task<Result<List<PurchaseInfo>>> GetPurchasesAsync();
    }
}

#endif
