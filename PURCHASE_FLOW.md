# PURCHASE FLOW — SIMORGH DOMINION

This is the end-to-end purchase lifecycle, as implemented in the code
(`Assets/Scripts/IAP/PurchaseExecutor.cs`, `LocalSave.cs`, `PurchaseJournal.cs`).
It is written from the official Poolakey SDK 2.1.1 semantics. No step here has
been executed on a device or against the Bazaar sandbox.

---

## 1. Sequence

```
Store UI
   │  tap Buy
   ▼
PurchaseExecutor.RequestPurchaseAsync(productId)
   │
   ├── (0) pending-purchase lock  ← prevents double purchase flows
   ├── (1) Bazaar connect (in Awake)
   ├── (2) Open purchase → SDK bridge (Payment.Purchase)
   │       · onStart callback → UI shows "Waiting for Bazaar..."
   │       · onComplete → result.status
   ▼
Result analysis (never treat Success as success unless status == Success)
   │
   ├── Status.Success + data.purchaseState == Purchased
   │     ├── (2b) Strict validation: productId matches the requested product,
   │     │       orderId non-empty, purchaseToken non-empty, packageName
   │     │       == Application.identifier — any failure → no grant, no journal
   │     ├── (3) Journal lookup: already recorded by orderId? → skip grant
   │     ├── (4) Grant crystals to save (idempotent)
   │     ├── (5) Journal.MarkGranted(orderId, token)
   │     ├── (6) payment.Consume(token)  [consumables only]
   │     ├── (7) Journal.MarkConsumed(orderId, token)
   │     └── (8) save save; refresh UI; toast "Added X crystals"
   │
   ├── Status.Canceled
   │     └── UI: "Purchase cancelled" — no grant, no journal mutation
   │
   ├── Status.Failure / Disconnected / LoginBazaar / UpdateBazaar / InstallBazaar
   │     └── UI: show the SDK message + action hint (e.g. install/sign in Bazaar)
   │
   └── purchaseState == Refunded
         └── UI: "Refunded purchase" — no grant; do NOT retry grant
   ▼
UI refresh (ownership status + balances)
```

---

## 2. Idempotency (duplicate-safety)

- **Journal** is a JSON file at
  `Application.persistentDataPath/purchase_journal.json` — written via
  `SafeAtomicFile`: temp file + atomic rename when the platform supports it;
  `File.Copy` fallback is best-effort, NOT guaranteed atomic.
- It records, per `orderId`: `{ orderId, purchaseToken, productId, state, granted, consumedAt }`.
- `granted` is **only flipped true once**. If the SDK callback fires twice (or
  the user double-taps), the journal skips the grant — no double-crediting.
- Crystal grants additionally pass through the guard
  `LastGrantedOrderId` in the save, written atomically **in the same file as
  the balance** — this closes the crash window between the grant and the
  journal mark.
- The journal never stores any card/PIN/CVV/OTP data — it stores only the
  order id and purchase token from the SDK result.
- On startup, any purchase recorded as `Purchased` (not yet consumed) is
  retried for `Consume` — a re-attempt is safe because Consume itself is
  idempotent (Bazaar refuses a token that was already consumed).
- The pending consume (fire-and-forget in production) is tracked internally
  and awaited deterministically in tests.

### Crash-safety order of operations

1. Record the journal entry (`Purchased`, ungranted).
2. Grant crystals/ownership (atomic-ish save; order-id guard in the same write).
3. Mark the journal Granted.
4. Consume the token (consumable only).

All four steps are journal-guarded so a crash at any point either re-grants
exactly once on restore or completes the consume — never double-grants.

Crash at step 1 → next restore re-grants once. Crash at step 2/3 → the
order-id guard prevents a double grant. Crash at step 4 → the journal keeps
the token; next startup re-consumes it.

## 3. Consumables vs non-consumables

### Consumable (crystal packs — this project today)
1. Purchase → success → grant immediately.
2. Consume the token to finalize the purchase.
3. Do **not** re-grant the same crystal pack again.

### Non-consumable (future: Builder Packs, Hero Cosmetics, Kingdom Skins, Permanent Unlocks)
1. Purchase → success → record ownership in the local save (e.g. `save.permanentOwnership[productId] = true`).
2. **No Consume call** — not applicable.
3. Ownership is restored at next app launch via `GetPurchases`, merged with
   the local save. The Bazaar server is the source of truth: a permanent
   purchase made on a second device is also restored there.

## 4. Restoration

- Restoration is wired into the **store screen at startup**, after a
  successful shared connection — `StoreController.RestorePurchasesAsync()` →
  `PurchaseExecutor.EnsureConnectionAsync()` (single shared connection) →
  `_executor.RestorePurchasesAsync()` awaited inside `InitializeStoreAsync`.
- On restore, the flow is gated and guarded:
  - Connect first via the shared connection; **check the actual
    `ConnectAsync` result status** — only a successful connection proceeds.
    Offline → restore is skipped silently and the UI stays usable.
  - `GetPurchases()` is called inside a try/catch — an exception or a
    non-success result returns without destroying the journal; outstanding
    entries are preserved for safe retry.
  - For each `purchase.productId` matching a known product:
    - If permanent → strict field validation (id/token/packageName) →
      merge into `save.permanentOwnership`. (Note: the SDK 2.1.1 never parses
      `purchaseState` on the restore path — it defaults to `Purchased` — so
      the state check is skipped there.)
    - If consumable → strict field validation → grant crystals once
      (journal-guarded + order-id guarded), then Consume.
  - Then the unconsumed journal entries are re-tried with `Consume` —
    grants are never duplicated on retry.
- Known limitation (documented from official docs): a **previously consumed**
  consumable cannot be re-granted by this app after local data has been
  erased — the SDK reports the purchase as `Consumed`, and crystal balances
  are derived locally. Users who erase local data and have consumed packs
  cannot recover those crystals. Permanent ownership is restorable via
  `GetPurchases`; consumable crystals are **not** a server-side balance
  restore.
- Projects that need server-backed crystal balance must use a backend — this
  project is offline-first and does not offer that.

## 5. What the store never does

- No bank card numbers, CVV2, PINs, OTPs or banking passwords — no custom
  credit-card form, ever. Official Bazaar purchase UI only.
- No fabricated purchase success or prices.
- No fake discounts / countdowns / limited-time offers.

## 6. Failure handling

| SDK status | UI behavior | Recovery |
|---|---|---|
| `Success` (0) | Grant | — |
| `Canceled` (-2) | Inform, no grant | User re-taps Buy |
| `Failure` (-1) | Show message | Retry after fix |
| `Disconnected` (1) | Show message | User reconnects Bazaar |
| `LoginBazaar` (3) | "Sign in to Bazaar" | User completes sign-in |
| `UpdateBazaar` (4) | "Update Bazaar" | User updates Bazaar |
| `InstallBazaar` (5) | "Install Bazaar" | User installs Bazaar |
| `Started` (11) | Loading state | Wait for onComplete |

**Payload parity:** the `payload` field passed at Purchase is logged in the
journal for support verification. Nothing else.

## 7. What is NOT implemented / not verified

- The `dynamicPriceToken` feature (price override) is intentionally **not** used
  — it is reserved for pricing experiments and would be risky to enable.
- Subscription types are not used by this catalogue.
