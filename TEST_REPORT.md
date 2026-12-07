# TEST REPORT — SIMORGH DOMINION

**Date:** 2026-12-05 (updated) — mission/achievement/tutorial systems added
**Branch:** `arena/781cb1a9-simorgh-dominion`
**Verdict: NOT TESTED ON DEVICE — do not ship until the checklist below is completed on real hardware.**

This report is honest and explicit: this session had **no Unity editor, no
Android SDK, no Bazaar console access, and no test device**. Everything below
that is marked ⚠️ is *not yet verified*.

---

## 1. What was actually executed in this session

| Check | Tool | Result |
|---|---|---|
| Catalogue consistency (CSV vs C# catalogue) | `python3 tools/check_catalogue.py` | ✅ **PASS** — 15 crystal packs, amounts match, all marked unregistered |
| Brace/paren balance of every C# file | custom scanner | ✅ **PASS** — 37 C# files, all balanced (not a compile) |
| Art manifest (`tools/scan_art.py`) | run | ✅ **PASS** — 27 assets scanned; manifest in `ART_PIPELINE.md` is fresh |
| Game content packs (buildings/resources/units/heroes/stages/economy/missions/achievements) | `python3 tools/validate_content.py` | ✅ **PASS** — 8 JSON packs validated: ids, levels, resources, art references, stage progression, objective kinds/thresholds/rewards |
| Content manifest validation | `python3 tools/check_manifest.py` | ✅ **PASS** — v2 manifest, 8 sections, sha256 checksums match |
| Content manifest re-sync tool | `python3 tools/update_content_manifest.py` | ✅ **PASS** — regenerated after JSON edits; checksums re-verified |
| Art wiring (buildings/units → art) | content rewired + revalidated | ✅ **PASS** — woodmill→lumber mill, quarry→iron mine, goldvault→gold mine, heroshrine→temple, foot→spearman, knight→heavy guard |
| CI content-gate (`.github/workflows/validate_content.yml`) | file present, runs `validate_content.py` + `check_manifest.py` | ✅ **PRESENT** — not run in this sandbox |
| Editor script, runtime views, tests | (static review only) | ⚠️ **NOT RUN** — Unity unavailable |
| Game state save/load (v3 migration) | (static review only) | ⚠️ **NOT RUN** — needs Unity Test Runner |
| EditMode tests (84 total: 13 logic + 17 screens + 26 purchase + 13 store + **15 objectives**) | (static review only) | ⚠️ **NOT RUN** — needs Unity Test Runner |

## 2. What is NOT done / NOT verified (honest list)

| Item | Status | Why |
|---|---|---|
| Unity compile (all 37 C# files) | ⚠️ Not compiled | No Unity editor in this sandbox |
| Game content packs actually loaded in-engine | ⚠️ Not run | Needs Unity Resources path + scene |
| Content loaded by ContentPackManager at boot | ⚠️ Not run | Needs Unity |
| 84 EditMode tests run (incl. 15 objective tests: snapshot math, one-time claims, storage-capped rewards, v2→v3/v1→v3 migration, tutorial derivation, screen claims) | ⚠️ Not run | Needs Unity Test Runner |
| GameScene built by GameSceneBuilder (nav now 9-cell, dynamic cell sizing) | ⚠️ **NOT RUN** | Needs Unity Editor |
| Launcher scenes built by GameLauncherSceneBuilder | ⚠️ **NOT RUN** | Needs Unity Editor; **not built yet** |
| Prefabs built by GamePrefabFactory | ⚠️ **NOT RUN** | Needs Unity Editor; **not built yet** |
| Missions/Achievements/Tutorial views wired (only placeholder shells in panels) | ⚠️ **NOT RUN** | Placeholder shells exist in the builder; full UGUI bindings remain in-engine work |
| IAP hardening pass | ⚠️ **NOT RUN** | Static review only; no Unity; no SDK compile |
| Real Bazaar purchase (valid/cancelled/failed) | ❌ **Not attempted** — by design, never during development | Financial transactions must not be run in dev |
| APK build | ⚠️ Not built | No Android toolchain in sandbox |
| RTL/Persian rendering | ⚠️ Not verified in-engine | No editor |
| Art: hero portraits for sengir/mina (2 of 3 heroes share the simorgh portrait) | ❌ **NOT GENERATED** | generation budget exhausted; wiring documented |
| Art: remaining environment/interface/effects art | ❌ **PARTIAL** | 27 original PNGs ship; the planned side-art set is not complete |
| Scenes/prefabs materialized (MainMenu/GameScene/ShopScene/ArmyScene/MapScene + prefabs) | ❌ **NOT BUILT** | No scene/prefab files exist — all builders are code only |

## 3. Planned — required before shipping (on a real device)

Run in a real Unity 6000 project against a **test Bazaar app** (and the official
Bazaar testing flow — `https://github.com/cafebazaar/PoolakeyUnitySdk` wiki).
No real financial transactions: use the Bazaar **test app** and a Bazaar
testing account (never a real wallet).

- [ ] Connect: `await Connect()` → expect `Status.Success`.
- [ ] SKU details: 15 crystal products → expect real `price` (`isAvailable`
      is NOT parsed by the SDK — displayed as `true`, not a verified signal).
- [ ] Purchase (test/sandbox): expect grant + journal + Consume. Confirm
      **no double grant** on callback duplication.
- [ ] Cancelled purchase: user cancels → no grant; card stays purchasable.
- [ ] Failed purchase (e.g. offline): SDK Failure → no grant; UI shows message.
- [ ] Duplicate callback attempt: inject/idempotent — journal prevents duplicate grant.
- [ ] Consumable handling: after grant → Consume → journal marked Consumed.
- [ ] Permanent ownership: (future category) → survive app restart.
- [ ] Restart: journal re-loads; outstanding consumables retry Consume.
- [ ] Offline gameplay: game works without Bazaar; purchase button shows
      "not connected" state.
- [ ] Restoration: `GetPurchases()` on startup restores permanent ownership;
      consumable crystals are **not** re-granted (they're consumed).
- [ ] Disconnect handling on `OnApplicationQuit`.
- [ ] Persistence after app restart — crystal balance preserved.
- [ ] Confirm: no card/CVV/PIN/OTP/bank password requests anywhere; the only
      payment UI is Bazaar's official one.

## 4a. IAP status after the hardening pass (updated 2026-12-05)

**What is built (code, not executed):**
- The official SDK 2.1.1 surface is wrapped by `BazaarIapManager`
  (implements the internal `IBazaarBridge` seam for isolated unit tests).
- The purchase flow routes every SDK call through that seam.
- Atomic-ish writes for save + journal (`SafeAtomicFile`): temp file +
  `File.Move` rename (best-effort atomic on the target platform) with a
  `File.Copy` fallback that is **best-effort, not guaranteed atomic**;
  corrupt-file recovery at load time.
- `GrantCrystalsIfNotGranted` with `LastGrantedOrderId` — the save-level
  crash-window guard for crystal grants.
- No double-consume: the consume branch skips already-consumed entries.
- **Build-time registration** — `ProductCatalogue.BuildTimeConfirmedProductIds`
  ships in the APK; the local save registration path is dev/test-only and is
  never relied on for shipping. After a clean install with an empty local
  save, no product is purchasable — nothing is fabricated.
- **Single shared connection** — `PurchaseExecutor.EnsureConnectionAsync()`
  memoizes one in-flight SDK connect per executor instance; purchase,
  price refresh, and restore all share it. Failure resets the task so the
  next caller retries. No parallel duplicate connections.
- **Lifecycle ordering** — connect → connection status must be `Success` →
  restore → SKU details fetched (prices). UI renders immediately and stays
  usable offline; store ops never touch the bridge without a successful
  connection.
- **Strict purchase-result validation** — SDK result `Success` +
  `purchaseState == Purchased` (purchase path) + `productId` == requested +
  `orderId` non-empty + `purchaseToken` non-empty +
  `packageName == Application.identifier`. Any failure → no grant, no
  journal write; restore path applies the same checks with the state check
  skipped (the SDK 2.1.1 never parses `purchaseState` on GetPurchases).
- **Restore safety** — `RestorePurchasesAsync()` checks the actual
  `ConnectAsync` result status before any query; `GetPurchasesAsync`
  exceptions and non-success results are handled; outstanding journal entries
  are preserved for safe retry (never dropped).
- **Idempotency** — journal per orderId, single grant, PermanentOwnership
  idempotent; restore-path grants use the order-id guard and are never
  duplicated; failed consumes are retried without double-grant.

**What is NOT done (the honest list):**
- The SDK is not imported in this repo. Nothing compiles; the game must never
  be shipped until the SDK package is installed and the purchase flow is
  exercised on-device (see §3).
- `PurchaseFlowTests.cs` (26 tests, including 13 new isolation tests) /
  `StoreSystemTests.cs` (14) are authored but have never run — they require
  Unity + the SDK.
- `SKUDetails` construction cannot be simulated in isolation tests (the SDK's
  `SKUDetails` has no parameterless ctor); the SKU/refresh tests assert
  call-counts and ordering, not price-rendering. Price display remains
  unverified until the SDK is imported.
- The build-time confirmed product list ships **empty** (nothing is confirmed
  in Bazaar yet) — the store must display every pack as unavailable until a
  developer confirms ids and adds them to
  `ProductCatalogue.BuildTimeConfirmedProductIds`.

## 4. Known limitations (by design)

- **Consumable crystal packs cannot be restored after local data is erased.**
  The SDK reports consumed purchases as `Consumed`; balances live in local
  JSON. See `PURCHASE_FLOW.md` §4.
- **Draft products** (`res_*`, `builder_*`, `hero_*`, `skin_*`, `unlock_*`,
  `bundle_*`) cannot be purchased by design — they are catalogue direction
  only until registered.
- **Prices** are fetched live from the SDK (`GetSkuDetails`). They are not
  stored in the game or this repository. (Never invent a price.)
- **The RSA public key** is a documented placeholder. Until it is filled in
  from the Bazaar developer panel, purchases are refused and Connect is
  reported as unconfigured. This is intentional, not a bug.
- **No APK** was produced. The build must happen on a machine with Unity and
  an Android SDK.

## 5. Security notes

- No bank card numbers, CVV2, PINs, OTPs or banking passwords are requested or
  stored anywhere in this project. No custom credit-card form exists.
- `SecurityCheck.Enable()` is the only accepted configuration path.
  `SecurityCheck.Disable()` is not used (it is reserved for Bazaar's REST API,
  which this project does not use).
- RSA public key: designed to ship in the client (public). It is not in this
  repository — the placeholder must not be shipped.
