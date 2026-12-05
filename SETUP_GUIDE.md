# SETUP GUIDE — SIMORGH DOMINION

Full setup & deployment walkthrough. Read it end-to-end before shipping.

> Everything in this document runs on a machine with Unity. The build
> sandbox that produced this repository does **not** ship Unity or an
> Android SDK — no compilation or device testing has happened. See
> `TEST_REPORT.md`.

---

## 1. Prerequisites

- Unity **6000.0.28f1** (matches the file `ProjectSettings/ProjectVersion.txt`
  and the official Poolakey sample version).
- Android build support (Unity Hub: add "Android Build Support" + SDK/NDK).
- A Cafe Bazaar developer console account (yours, legally — see §7).
- Git, plus an Android device for testing.

## 2. Open the project

1. Open the folder in Unity 6000.0.28f1.
2. Wait for the first import to finish. Unity will generate `.meta` files
   next to the artwork and scene files — do **not** commit or edit those.

## 3. Install packages

### 3.1 Google External Dependency Manager
- Import from the official docs: <https://github.com/googlesamples/unity-jar-resolver>
- Keep "Enable Android Auto-resolution" enabled.

### 3.2 Text Mesh Pro
- `Package Manager` ▸ `Unity Registry` ▸ search `TextMeshPro` ▸ install (comes with Unity 6 by default).

### 3.3 RTL TextMeshPro (Persian RTL)
- Required for the Persian store UI: <https://github.com/pnarimani/RTLTMPro>
- Drag the provided `.unitypackage` into Unity.

### 3.4 Poolakey Unity SDK (v2.1.1) — **Unity 6**
- Download `PoolakeyEssentialsWithExternalDependencyManagerUnity6_unitypackage`
  from the official releases page:
  https://github.com/cafebazaar/PoolakeyUnitySdk/releases/tag/2.1.1
- Drag the `.unitypackage` into Unity's Project window.
- Resolve dependencies: `Window ▸ External Dependency Manager ▸ Resolve`
  (or `Force Resolve` if the package does not auto-resolve).
- **Do not** use `PoolakeyPackageWithDemoUnity6.unitypackage` in the
  production project — it ships the demo scene and demo UI.

## 4. Android configuration

- Target: Android — minSdk 21, targetSdk 34, compileSdk 34 (matches the official sample).
- Set your own `applicationId`/build identifier in
  `File ▸ Build Settings ▸ Player Settings ▸ Android`. **Do not** reuse the
  SDK's sample package name.
- Development builds are unblockable from a local IP per the official docs
  — if Gradle resolution fails, check connectivity/regulation.

## 5. Configure the RSA key

1. In the Bazaar developer console, find your app's **RSA public key**.
2. Open `Assets/Scripts/IAP/BazaarIapManager.cs`.
3. Replace the `RSA_PUBLIC_KEY` constant with the real key.
   - The key ships in the client by design — do not commit anything other
     than the real key, never invent one, and never commit a private/secret key.
4. The game refuses to purchase while the placeholder is present. This is
   intentional.

## 6. Register the crystal products

1. In Bazaar console ▸ products, create all 15 crystal packs from
   `STORE_CATALOGUE.md` (ids are proposed; confirm current pricing/currency
   in the console first).
2. After confirmation, run in Unity:
   `Simorgh Dominion ▸ Register Crystal Packs (only after Bazaar confirms)`.
   This writes the registered ids into the local save. Never do this step
   before the products exist in the console.

## 7. Build the store scene & prefabs

1. Run in Unity:
   `Simorgh Dominion ▸ Build Shop Scene & Prefabs`.
   This creates `Assets/Scenes/ShopScene.unity` and the `ProductCard` /
   `CategoryTab` prefabs, wires the IAP components, and saves the scene.
2. Open `ShopScene.unity`.
3. Confirm the following are in the scene (the builder creates them):
   - `ShopManager` with `BazaarIapManager`, `PurchaseExecutor`,
     `StoreController`, `StoreScreenView`
   - `ShopCanvas` (Screen-space overlay, Scale With Screen Size 1920×1080)
   - `Background`, `TopBar` (Title + BalanceChip), `CategoryTabs`,
     `CardsScroll` (Viewport + Content), `ToastPanel` (hidden)
4. Verify the store opens in Play Mode. Purchases remain gated by:
   - the placeholder RSA key (`SecurityCheck.Enable` is never bypassed),
   - the registered-products save (`isRegistered` flag),
   - the SDK availability flag (`GetSkuDetails`).

## 8. Build the APK

1. `File ▸ Build Settings ▸ Android`.
2. `Player Settings ▸ Android`: package name, version, minSdk 21, targetSdk 34.
3. Build an APK. Do not build signed releases yet — use debug test builds first
   and exercise the **Bazaar test flow** on a test device.

## 9. Test (manual, official)

Follow the checklist in `TEST_REPORT.md`. No real financial transactions
during development. Bazaar testing apps / test accounts only.

## 10. What this guide does NOT cover

- Bazaar developer registration and payout setup — the legally responsible
  account owner handles these privately in the official Bazaar console.
- Private key management, distribution through Google Play, or "more" IAP
  side-channels — not used here.
