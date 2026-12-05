# BAZAAR IAP SETUP — SIMORGH DOMINION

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
| `GetSkuDetails(string ids, SKUDetails.Type type = all, …)` | Fetch 1..N products (comma-separated) | `Result<List<SKUDetails>>` |
| `GetPurchases(SKUDetails.Type type = all, …)` | Fetch player's purchases/subscriptions | `Result<List<PurchaseInfo>>` |
| `Purchase(string productId, SKUDetails.Type type = inApp, Action onStart = null, Action<Result<PurchaseInfo>> onComplete = null, string payload = "", string dynamicPriceToken = null)` | Initiate purchase | `Result<PurchaseInfo>` |
| `Consume(string purchaseToken, Action<Result<bool>> onComplete = null)` | Consume a consumable purchase | `Result<bool>` |

- `Result<T>`: `status: Status`, `message: string`, `stackTrace: string`, `data: T`.
- `Status` enum: `Success = 0`, `Failure = -1`, `Canceled = -2`, `Disconnected = 1`, `LoginBazaar = 3`, `UpdateBazaar = 4`, `InstallBazaar = 5`, `Started = 11`, `Unknown = -10`.
- `SKUDetails` fields: `type`, `sku`, `title`, `price`, `description`, `isAvailable`, `subscriptionExpireDate`.
- `PurchaseInfo` fields: `orderId`, `purchaseToken`, `payload`, `packageName`, `productId`, `originalJson`, `dataSignature`, `purchaseState` (`Purchased = 0`, `Refunded = 1`, `Consumed = 2`), `purchaseTime`.
- `Purchase` defaults to `SKUDetails.Type.inApp` (not subscription) — use the subscription type only for trial/subscription products.

## 6. Connection & lifecycle

1. **Awake / Start:** create `Payment`, call `await payment.Connect()`.
2. **App quit:** `payment.Disconnect()` (hook `OnApplicationQuit` or `OnDestroy`).
3. **Non-Android:** `Connect()` resolves immediately with `Status.Failure` (`"Bazaar plugins only support Android platform!"`) — code must handle this without crashing.
4. **Purchases that depend on network state:** `Connect()` may fail due to disconnected/login states. Surface those messages to the user (e.g. "Install Bazaar", "Sign in to Bazaar") — never simulate a success.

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
- `Simorgh Dominion ▸ Register Crystal Packs (only after Bazaar confirms)`
  — registers all 15 crystal packs in the local save (deployment flow).
  Only run this AFTER the products are confirmed in the Bazaar console.

## 9. Android-side configuration

- Keep the official sample values: `compileSdkVersion 34`, `minSdkVersion 21`, `targetSdkVersion 34`.
- Keep your own `applicationId` — do **not** reuse the SDK sample id (`com.sample.android.trivialdrivesample`).
- The SDK ships a stub Android plugin; External Dependency Manager resolves the actual native library. Do not check the SDK binary into your repo.
- **Do not** hardcode API URLs. Connect only through the SDK.

## 10. What's not documented here

- Android `strings.xml` or `AndroidManifest.xml` — the SDK injects the bridge class automatically via EDM; the sample needs no manual manifest edits beyond package id and `minSdkVersion 21`.
