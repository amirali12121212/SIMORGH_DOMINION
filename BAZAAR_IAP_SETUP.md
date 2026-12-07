# BAZAAR IAP SETUP — SIMORGH DOMINION

> ## 2026-12 deferral notice
> **IAP is strictly deferred in this phase.** No Poolakey SDK is wired up, no
> Bazaar integration is enabled, and no payment configuration is active.
> The store UI displays the Persian notice
> **«خرید درون‌برنامه‌ای در به‌روزرسانی آینده فعال خواهد شد.»**
> The game is fully playable without paid crystals; nothing about the current
> build makes or simulates a purchase. All IAP source code and this document
> are preserved **unmodified** for the future phase.

In-app purchases via **Cafe Bazaar Poolakey Unity SDK, v2.1.1**
(official releases page: [cafebazaar/PoolakeyUnitySdk](https://github.com/cafebazaar/PoolakeyUnitySdk/releases/tag/2.1.1)).

> This sandbox does **not** have a Unity editor, Android toolchain, or a Bazaar
> developer account. Everything below is the exact, verified setup path
> (out-of-sandbox steps marked clearly). Nothing in this document has been
> run or tested against the SDK.

---

## 1. Target SDK facts (official, verified 2026-12-05)

- **Repository:** https://github.com/cafebazaar/PoolakeyUnitySdk
- **Latest official release:** `2.1.1` (Jan 1, 2025)
- **Supported Unity:** Unity 2020 and above. The 2.1.1 release ships
  **two package sets**:
  - **Unity 6 and above** (this project): `PoolakeyEssentialsWithExternalDependencyManagerUnity6_unitypackage`
  - **Unity 2020–2023**: `PoolakeyEssentialsWithExternalDependencyManagerUnity2020_2023_unitypackage`
- **Packages (pick one):**
  - `PoolakeyEssentialsWithExternalDependencyManagerUnity6_unitypackage` — SDK + External Dependency Manager (recommended production import; see §4)
  - `PoolakeyEssentialsWithoutExternalDependencyManagerUnity6_unitypackage` — SDK only (user must resolve Android deps manually)
  - `PoolakeyPackageWithDemoUnity6.unitypackage` — SDK + full demo sample (reference only, not for the production project — it ships the demo UI and demo scene)
- **Sample in the SDK:** Unity 6 sample, `m_EditorVersion: 6000.0.28f1`, Android `compileSdkVersion 34`, `minSdkVersion 21`, `targetSdkVersion 34`.
- **Packages needed alongside the SDK (from the official wiki):**
  1. **Google External Dependency Manager** — <https://github.com/googlesamples/unity-jar-resolver> (for Android Gradle resolution)
  2. **Text Mesh Pro** — standard Unity package manager package
  3. **RTL TextMeshPro (RTLTMPro)** — <https://github.com/pnarimani/RTLTMPro> — required for the Persian right-to-left store UI
- **Platform:** Android only. On non-Android platforms the SDK returns `Status.Failure` (`"Bazaar plugins only support Android platform!"`).
- **Import:** drag the `.unitypackage` into Unity's `Project` window.

## 2. Correct package choice for this project

| Project | Package |
|---|---|
| This project (Unity 6000.0.28f1, Android) | **`PoolakeyEssentialsWithExternalDependencyManagerUnity6_unitypackage`** |
| Fallback (2020–2023) | `PoolakeyEssentialsWithExternalDependencyManagerUnity2020_2023_unitypackage` |

Never use the demo package in the production project. Never edit the SDK source in `Assets/Bazaar/`.

## 3. Android resolution (Gradle / External Dependency Manager)

1. Import the essentials package with External Dependency Manager.
2. Install **Google External Dependency Manager** (via Package Manager or from the GitHub repo).
3. In Unity: `Window → External Dependency Manager → Resolve` (or `Force Resolve`). Keep the **auto-resolution** setting enabled; the SDK resolves the `poolakey` Android library from the Bazaar Maven repository.
4. Keep `AndroidProject / gradle.properties` clean. The wiki notes that packages can fail to resolve from restricted IP locations; if `Resolve` errors, check connectivity/regulation for your region and use `Force Resolve`, or fall back to the package without EDM and add the dependency manually (see §9).
5. AndroidManifest / Gradle: keep `minSdkVersion 21`, `targetSdkVersion 34`, `compileSdkVersion 34` — match the official sample. Do **not** copy the sample's package id or gradle files; only their versions.

## 4. SecurityCheck (required, non-bypassable)

```csharp
var securityCheck = SecurityCheck.Enable("<YOUR_RSA_PUBLIC_KEY_FROM_BAZAAR_PANEL>");
var paymentConfiguration = new PaymentConfiguration(securityCheck);
payment = new Payment(paymentConfiguration);
```

- The **RSA public key** is obtained from your Bazaar developer panel — once, from the app, exactly once. See `STORE_CATALOGUE.md` for the full setup checklist.
- In this repo the key is intentionally **not** stored — it is a `<placeholder>`.
- Never use `SecurityCheck.Disable()`. The SDK only permits Disable for Bazaar's **REST API**, which this project does **not** use.
- Do not commit the real RSA key as a "secret" — it is designed to be shipped in the client (it's a public key). The rule is: never *invent* one, and never commit anything that is **not** your real key.

**Where the placeholder lives:** [`Assets/Scripts/IAP/BazaarIapManager.cs`](Assets/Scripts/IAP/BazaarIapManager.cs) — see `RSA_PUBLIC_KEY`.

## 5. Public API surface (verified from the SDK source, v2.1.1)

Namespace: `Bazaar.Poolakey` (C#), methods return `async Task<Result<T>>` **or** accept a callback:

| Method | Purpose | Return |
|---|---|---|
| `Connect(Action<Result<bool>> onComplete = null)` | Connect to Bazaar billing | `Result<bool>` |
| `Disconnect()` | Disconnect on app quit | `void` |
| `GetSkuDetails(string ids, SKUDetails.Type type = all, …)` **or** `GetSkuDetails(IEnumerable<string> ids, …)` | Fetch 1..N products (comma-separated) | `Result<List<SKUDetails>>` |
| `GetPurchases(SKUDetails.Type type = all, …)` | Fetch player's purchases/subscriptions | `Result<List<PurchaseInfo>>` |
| `Purchase(string productId, SKUDetails.Type type = inApp, Action<Result<PurchaseInfo>> onStart = null, Action<Result<PurchaseInfo>> onComplete = null, string payload = "", string dynamicPriceToken = null)` | Initiate purchase | `Result<PurchaseInfo>` |
| `Consume(string purchaseToken, Action<Result<bool>> onComplete = null)` | Consume a consumable purchase | `Result<bool>` |

- `Result<T>`: `status: Status`, `message: string`, `stackTrace: string`, `data: T`.
- `Status` enum: `Success = 0`, `Failure = -1`, `Canceled = -2`, `Disconnected = 1`, `LoginBazaar = 3`, `UpdateBazaar = 4`, `InstallBazaar = 5`, `Started = 11`, `Unknown = -10`.
- `SKUDetails` fields: `type`, `sku`, `title`, `price`, `description`, `isAvailable`, `subscriptionExpireDate`.
- `PurchaseInfo` fields: `orderId`, `purchaseToken`, `payload`, `packageName`, `productId`, `originalJson`, `dataSignature`, `purchaseState` (`Purchased = 0`, `Refunded = 1`, `Consumed = 2`), `purchaseTime`.
- `Purchase` defaults to `SKUDetails.Type.inApp` (not subscription) — use the subscription type only for trial/subscription products.

## 6. Connection & lifecycle

1. **Awake / Start:** create `Payment`; the flow establishes the connection
   once via a **single shared, single-flight connection task**
   (`PurchaseExecutor.EnsureConnectionAsync`). Concurrent callers (restore,
   price refresh, purchase) share one in-flight SDK connection.
2. **Order of operations:** connect → connection status must be `Success` →
   restoration runs → SKU details are fetched (prices). Restore and price
   refresh never run against an unconnected bridge.
3. **App quit:** `payment.Disconnect()` (hook `OnApplicationQuit` or `OnDestroy`).
4. **Non-Android:** `Connect()` resolves immediately with `Status.Failure` (`"Bazaar plugins only support Android platform!"`) — code must handle this without crashing.
5. **Offline is a healthy state:** the store UI renders from local data and
   stays usable offline. Only store operations (restore, refresh, purchase,
   consume) require Bazaar.
6. **Purchases that depend on network state:** `Connect()` may fail due to disconnected/login states. Surface those messages to the user (e.g. "Install Bazaar", "Sign in to Bazaar") — never simulate a success.
7. **Failure resets the shared task** — a failed connection does not poison
   the retry path; the next caller re-attempts the SDK connection.

## 7. What the RSA key is for

The public RSA key is used by Bazaar's server-side verification of purchase data for **your** app. It identifies the app to the SDK and lets Bazaar verify the purchase payload signature. It is public by design (it is in every built client); you must obtain the real key from your Bazaar developer panel. **There is no key in this repository and there must never be a fabricated one.**

## 8. RSA key placeholder file

`Assets/Scripts/IAP/BazaarIapManager.cs` contains:

```csharp
public const string RSA_PUBLIC_KEY = "YOUR_RSA_PUBLIC_KEY_FROM_BAZAAR_PANEL";
```

Replace it with your real key from the Bazaar developer panel. If the placeholder is left in place, the game refuses to purchase (by design) and Connect/Purchase report clear errors — do **not** ship this.

## 11. Scene / Prefab build & product registration (Editor menu)

In Unity, run these menu items (Editor):

- `Simorgh Dominion ▸ Build Shop Scene & Prefabs`
  — creates `Assets/Scenes/ShopScene.unity`, `ProductCard.prefab` and
  `CategoryTab.prefab`, and wires the IAP/UI components automatically.
- `Simorgh Dominion ▸ Confirm Crystal Packs (manual, no code write)`
  — prints the proposed product ids as a printed checklist and points at
  `ProductCatalogue.BuildTimeConfirmedProductIds`. **It does not write any
  registration to the player's save.** Shipped registrations are build-time:
  add the id to that list (after Bazaar confirms the product in the console)
  and rebuild the APK. The local save registration path is dev/test only and
  must not be relied on for a shipped APK.

## 9. Android-side configuration

- Keep the official sample values: `compileSdkVersion 34`, `minSdkVersion 21`, `targetSdkVersion 34`.
- Keep your own `applicationId` — do **not** reuse the SDK sample id (`com.sample.android.trivialdrivesample`).
- The SDK ships a stub Android plugin; External Dependency Manager resolves the actual native library. Do not check the SDK binary into your repo.
- **Do not** hardcode API URLs. Connect only through the SDK.

## 10. What's not documented here

- Android `strings.xml` or `AndroidManifest.xml` — the SDK injects the bridge class automatically via EDM; the sample needs no manual manifest edits beyond package id and `minSdkVersion 21`.

## 12. SDK verification record (2.1.1)

The signatures in §5 were verified directly against the official 2.1.1 source
(`poolakeyunitysdk-unity/Assets/Bazaar/Poolakey/Scripts/Payment.cs`,
`PaymentConfiguration.cs`, `SecurityCheck.cs`, `Data/Result.cs`,
`Data/SKUDetails.cs`, `Data/PurchaseInfo.cs`, `Callbacks/PaymentCallbackProxy.cs`
— all fetched via the official GitHub repository and release tag), not from
documentation. Notably verified:

- `Connect` on non-Android resolves with `Result.GetDefault()` (Failure —
  "Bazaar plugins only support Android platform!"), without calling the bridge.
- `Purchase` is `Purchase(string productId, SKUDetails.Type type = inApp, Action<Result<PurchaseInfo>> onStart = null, Action<Result<PurchaseInfo>> onComplete = null, string payload = "", string dynamicPriceToken = null)`.
- `SKUDetails` defaults `isAvailable = true` and the SDK never parses it —
  availability shown in the store comes from `GetSkuDetails` output, and is
  displayed with that caveat (never fabricated; never trusted as server-side
  verification).
- `PurchaseInfo` has `purchaseState` (`Purchased = 0`, `Refunded = 1`,
  `Consumed = 2`) — all grants require `Purchased`.
- `Consume(string token)` never accepts a product id — only the token.
- `Result<T>` exposes `status`, `message`, `stackTrace`, `data`.
- `SecurityCheck.Enable(key)` + `PaymentConfiguration(securityCheck)` +
  `new Payment(config)` is the exact official construction pattern.
- `SecurityCheck.Disable()` exists only for Bazaar's REST API — never used.
- On the **purchase** path (`PaymentCallbackProxy.onSuccess`), the SDK parses
  `purchaseState` (`(PurchaseInfo.State)purchaseState`), `orderId`,
  `purchaseToken`, `payload`, `packageName`, `productId`, `purchaseTime`,
  `originalJson`, `dataSignature` — `purchaseState` is meaningful.
- On the **restore** path (`PurchasesCallbackProxy` →
  `new PurchaseInfo(entity)`), the SDK parses only `orderId`,
  `purchaseToken`, `payload`, `packageName`, `productId`, `originalJson`,
  `dataSignature`, `purchaseTime` — `purchaseState` is **NOT parsed** and
  defaults to `Purchased = 0`. Restore code must not rely on it.
- `SKUDetails.isAvailable` defaults to `true` and is never parsed by the SDK —
  treat SKU availability from `GetSkuDetails` as the intended runtime source
  of truth with that caveat; never invent availability.
- `GetSkuDetails` auto-invokes `checkTrialSubscriptionState` when a
  `trial_subscription` SKU appears in the result — this project never requests
  subscription or trial ids.

## 13. Crash-safety + restore (this project)

- Both `save_local.json` and `purchase_journal.json` are written by
  `SafeAtomicFile.ReplaceAtomic`: a temp file is written and then
  `File.Move(tmp, path, overwrite: true)` (or `File.Replace`) is attempted —
  an atomic rename on the same filesystem. On platforms where the
  overwrite-capable move is unavailable, the helper falls back to
  `File.Copy(tmp, path, true)`, which is **best-effort only and NOT guaranteed
  atomic** — the resulting file is validated at load time and a corrupted
  file falls back to a fresh start. Never assume the fallback is atomic.
- Crystal grants are guarded by `LastGrantedOrderId` written **atomically in
  the same save write as the balance** — this closes the classic crash window
  (grant persisted, journal mark not yet persisted).
- The journal records `{ orderId, purchaseToken, productId, state, granted,
  grantedAtUtc, consumedAtUtc }` — no financial or personal data.
- On every store-screen launch (and after any purchase),
  `RestorePurchasesAsync()` connects → `GetPurchases()` → re-grants anything
  granted-but-not-consumed (guarded) and re-consumes outstanding tokens.
- Permanent ownership is restored from `GetPurchases()` and merged.

**Known failure window (documented, not hidden):** a crash *after* the
crystal-balance save is replaced but *before* the journal is written leaves
the journal claiming `GrantedToSave=false` for a grant that did persist. The
order-id guard in the save protects this exact case. A crash at any other
moment (e.g. mid-journal-write) leaves the journal entry absent — in which
case the purchase is re-granted on restore (crystals granted but the token is
also consumed — the net effect is correct: one grant, one consume).

**What cannot be recovered locally:** consumable crystals after local save
deletion. The SDK reports consumed purchases as `Consumed`; there is no
server-side crystal balance endpoint. The app is offline-first by design and
does not pretend otherwise. Permanent ownership is restorable via
`GetPurchases()`.

## 14. Manual Bazaar setup checklist (developer)

- [ ] Create the app in the Bazaar developer panel.
- [ ] Fetch the **RSA public key** from the app panel; paste it into
      `Assets/Scripts/IAP/BazaarIapManager.cs` (`RSA_PUBLIC_KEY`).
- [ ] Import the official Unity package:
      `PoolakeyEssentialsWithExternalDependencyManagerUnity6_unitypackage`
      (see §2) — NOT the demo package.
- [ ] Install Google External Dependency Manager + Text Mesh Pro + RTLTMPro.
- [ ] Resolve Android deps (`Window → External Dependency Manager → Resolve`)
      — do not skip for a production build.
- [ ] Verify the real key, not the placeholder (app refuses purchases while
      the placeholder is present — by design).
- [ ] Register the 15 crystal packs as **consumable** products in the console
      (see STORE_CATALOGUE.md §3); keep future-category products draft.
- [ ] Do NOT invent prices / currencies — confirm them in the console.
- [ ] **Build-time registration (ships with the APK):** add each confirmed
      id to `ProductCatalogue.BuildTimeConfirmedProductIds`
      (`Assets/Scripts/Data/Store/ProductCatalogue.cs`), then rebuild the APK.
      The local-save `RegisterCrystalPacksAfterConsole` menu item does NOT
      reach players — never rely on it for shipping.
- [ ] Run the store scene and confirm: real prices, buy buttons,
      availability badges, and the toast messages work end to end.
- [ ] Test a cancellation and a failure in the Bazaar test flow — nothing
      should be granted in either path.


## 15. Purchase-result validation (this project)

Before any reward (crystal balance, permanent ownership) is granted, the
SDK result must pass **strict validation** (`PurchaseExecutor.ResolveResult` /
`ValidatePurchaseData`):

- SDK result status == `Success` (never assume on any other path).
- SDK `PurchaseInfo.purchaseState` == `Purchased` **on the purchase path**
  (restore path cannot verify this — see §12).
- returned `productId` == the requested product.
- `orderId` non-empty.
- `purchaseToken` non-empty.
- `packageName` == `Application.identifier` (when the identifier is set).

Any failure → no grant, no journal write, UI shows the reason. The check is
applied identically on the live-purchase path and (with the state check
skipped) on the restore path.
