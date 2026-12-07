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

## 4. Run the game logic validators (optional, no Unity needed)

```bash
python3 tools/check_catalogue.py   # store catalogue vs CSV
python3 tools/validate_content.py  # game content packs vs resources/art
python3 tools/check_manifest.py    # content manifest checksums
python3 tools/scan_art.py          # art manifest
```

These run in GitHub Actions on every push (see `.github/workflows/`).

## 5. Android configuration

- Target: Android — minSdk 21, targetSdk 34, compileSdk 34 (matches the official sample).
- Set your own `applicationId`/build identifier in
  `File ▸ Build Settings ▸ Player Settings ▸ Android`. **Do not** reuse the
  SDK's sample package name.
- Development builds are unblockable from a local IP per the official docs
  — if Gradle resolution fails, check connectivity/regulation.

## 6. Configure the RSA key

1. In the Bazaar developer console, find your app's **RSA public key**.
2. Open `Assets/Scripts/IAP/BazaarIapManager.cs`.
3. Replace the `RSA_PUBLIC_KEY` constant with the real key.
   - The key ships in the client by design — do not commit anything other
     than the real key, never invent one, and never commit a private/secret key.
4. The game refuses to purchase while the placeholder is present. This is
   intentional.

## 7. Register the crystal products

1. In Bazaar console ▸ products, create all 15 crystal packs from
   `STORE_CATALOGUE.md` (ids are proposed; confirm current pricing/currency
   in the console first).
2. After confirmation, add each id to `ProductCatalogue.BuildTimeConfirmedProductIds`
   (`Assets/Scripts/Data/Store/ProductCatalogue.cs`) — this is the build-time
   list that ships with the APK. Never do this step before the products exist
   in the console. The editor menu item only writes the developer's local save;
   it never reaches players.

## 8. Build scenes & prefabs

> ⚠️ **Everything in this section runs inside Unity.** None of these have been run in the sandbox that produced this repository. Screenshots/verification are NOT provided.

### Order of operations — multi-scene architecture

The project now ships five scenes, built by three editor scripts:

1. `Simorgh Dominion ▸ Build Game Prefabs` — builds the 7 shared prefabs under
   `Assets/Prefabs/` (Buildings/Units/Heroes/Resources/UI/Effects).
2. `Simorgh Dominion ▸ Build Game Scene` — builds `Assets/Scenes/GameScene.unity`:
   GameRoot + GameManager + GameScreenDirector + RTL Canvas + TopBar + NavBar + 7 placeholder screens.
3. `Simorgh Dominion ▸ Build Launcher Scenes` — builds `MainMenu.unity`, `ArmyScene.unity`,
   `MapScene.unity`. Each is a thin launcher wired with `SceneBootstrapper`; launching
   GameScene navigates to the requested screen (MainMenu/Army/LevelMap).
4. `Simorgh Dominion ▸ Build Shop Scene & Prefabs` — builds `Assets/Scenes/ShopScene.unity`
   + ProductCard/CategoryTab prefabs (unchanged).

After building, add the scenes to `File ▸ Build Settings ▸ Scenes` in this order:
`MainMenu.unity` → `GameScene.unity` → `ShopScene.unity` → `ArmyScene.unity` → `MapScene.unity`,
with `MainMenu.unity` as the first (entry) scene.

### Honest status of every scene/prefab in this repository

**NONE of these scenes/prefabs exist yet.** They materialize only when the builder runs inside Unity.
All components (GameManager, GameScreenDirector, SceneBootstrapper) are written and
brace-balanced, but nothing has been compiled, imported, or played.


> ⚠️ **Both builders run inside Unity.** They have NOT been run in this session.

### Game scene (main) — details
`Simorgh Dominion ▸ Build Game Scene` builds `Assets/Scenes/GameScene.unity`
with:
- `GameRoot` + `GameManager` (bootstrap: load state, content packs, apply offline catch-up, tick production)
- `GameCanvas` (Screen Space Overlay, 1080×1920 portrait)
- `Background`, `TopBar` (Title + Balance), `NavBar` (منو | قلمرو | ارتش | قهرمانان | نقشه | فروشگاه | تنظیمات)
- `Screen_MainMenu`, `Screen_Kingdom`, `Screen_Army`, `Screen_Heroes`, `Screen_LevelMap`, `Screen_Reward`, `Screen_Settings` (placeholders, hidden except main menu)

**The wiring is NOT done by the builder** — the owner wires each view to the
`GameScreenHub` controllers and connects the nav buttons in `GameScene.unity`
after opening it. Until then, the scene opens in Play Mode with the main-menu
placeholder visible.

### Store scene
`Simorgh Dominion ▸ Build Shop Scene & Prefabs` builds `Assets/Scenes/ShopScene.unity`
and the card/tab prefabs. After running it:
1. Open `ShopScene.unity`.
2. Confirm the following are in the scene (the builder creates them):
   - `ShopManager` with `BazaarIapManager`, `PurchaseExecutor`,
     `StoreController`, `StoreScreenView`
   - `ShopCanvas` (Screen-space overlay, Scale With Screen Size 1920×1080)
   - `Background`, `TopBar` (Title + BalanceChip), `CategoryTabs`,
     `CardsScroll` (Viewport + Content), `ToastPanel` (hidden)
3. Verify the store opens in Play Mode. Purchases remain gated by:
   - the placeholder RSA key (`SecurityCheck.Enable` is never bypassed),
   - the registered-products save (`isRegistered` flag),
   - the SDK availability flag (`GetSkuDetails`).

## 9. Build the APK

1. `File ▸ Build Settings ▸ Android`.
2. `Player Settings ▸ Android`: package name, version, minSdk 21, targetSdk 34.
3. Build an APK. Do not build signed releases yet — use debug test builds first
   and exercise the **Bazaar test flow** on a test device.

## 10. Test (manual, official)

Follow the checklist in `TEST_REPORT.md`. No real financial transactions
during development. Bazaar testing apps / test accounts only.

## 11. What this guide does NOT cover

- Bazaar developer registration and payout setup — the legally responsible
  account owner handles these privately in the official Bazaar console.
- Private key management, distribution through Google Play, or "more" IAP
  side-channels — not used here.
