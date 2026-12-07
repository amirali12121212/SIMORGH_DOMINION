# STORE CATALOGUE — SIMORGH DOMINION

This is the importable catalogue for the Persian RTL store.

**Truth in advertising:** nothing in this document is a registered, priced or
testable product yet. The product IDs are proposed identifiers only and **must
be registered manually in the Bazaar developer console** before they can be
sold. The SDK returns `price` and `title` from the console — the game reads
them from `GetSkuDetails` and never invents them.

**Currency & pricing:** prices are NOT stored in this file. The current
pricing limits and price currency are specified by Bazaar — verify them in
your Bazaar panel (*Products → Pricing*, and the Bazaar IAP documentation)
**before** registering any product. Bazaar's current pricing currency and limits
are outside this project's knowledge; do not copy or invent amounts.

---

## 1. Crystal packs (all consumable)

| Product ID | Contents | Type | Status |
|---|---|---|---|
| `crystal_10000` | 10,000 crystals | consumable | **unregistered** |
| `crystal_20000` | 20,000 crystals | consumable | **unregistered** |
| `crystal_35000` | 35,000 crystals | consumable | **unregistered** |
| `crystal_50000` | 50,000 crystals | consumable | **unregistered** |
| `crystal_75000` | 75,000 crystals | consumable | **unregistered** |
| `crystal_100000` | 100,000 crystals | consumable | **unregistered** |
| `crystal_150000` | 150,000 crystals | consumable | **unregistered** |
| `crystal_200000` | 200,000 crystals | consumable | **unregistered** |
| `crystal_250000` | 250,000 crystals | consumable | **unregistered** |
| `crystal_350000` | 350,000 crystals | consumable | **unregistered** |
| `crystal_450000` | 450,000 crystals | consumable | **unregistered** |
| `crystal_500000` | 500,000 crystals | consumable | **unregistered** |
| `crystal_600000` | 600,000 crystals | consumable | **unregistered** |
| `crystal_700000` | 700,000 crystals | consumable | **unregistered** |
| `crystal_800000` | 800,000 crystals | consumable | **unregistered** |

Importable CSV (see `docs/catalogue/store_products.csv`) — designed so you can
paste it into a spreadsheet or into Bazaar's product import tool.

## 2. Future categories (draft — do NOT ship until registered)

| Category | Draft Product IDs (unregistered) | Type |
|---|---|---|
| Resource Packs | `res_wheat_5000`, `res_iron_5000`, `res_coin_10000` | consumable |
| Builder Packs | `builder_tier1`, `builder_tier2`, `builder_tier3` | permanent |
| Hero Cosmetics | `hero_simorgh_armor`, `hero_simorgh_cape` | permanent |
| Kingdom Skins | `skin_emerald_meadow`, `skin_ashen_fortress`, `skin_golden_crown` | permanent |
| Permanent Unlocks | `unlock_city_expansion`, `unlock_extra_hero`, `unlock_10th_hero` | permanent |
| Special Bundles | `bundle_starter`, `bundle_legends`, `bundle_founders` | consumable or permanent (decide per SKU) |

> All ids above (`res_*`, `builder_*`, `hero_*`, `skin_*`, `unlock_*`, `bundle_*`)
> are **drafts only**. They do not exist in Bazaar, have no prices, and must
> never be purchased or displayed as purchasable until registered in the console.

## 3. Manual registration checklist (Bazaar developer console)

- [ ] Create the app in the Bazaar developer panel.
- [ ] Fetch the **RSA public key** from the app panel. Paste it into
      `Assets/Scripts/IAP/BazaarIapManager.cs` (`RSA_PUBLIC_KEY`).
- [ ] Confirm Bazaar's **current price currency and limits** in the console
      (do not copy or invent).
- [ ] Create all 15 crystal packs from §1 as **consumable** products with their
      ids as written above. **Do not** register prices until you verify
      the console's current price limits.
- [ ] Leave `res_*`, `builder_*`, `hero_*`, `skin_*`, `unlock_*`, `bundle_*`
      drafts unregistered / hidden. They exist only as future-direction
      placeholders for the catalogue.
- [ ] After registering, fetch **real prices** in-game through
      `payment.GetSkuDetails(...)`. The store UI must display the real price —
      never the proposed id string or a hardcoded amount.
- [ ] Run in Unity:
      `Simorgh Dominion ▸ Register Crystal Packs (only after Bazaar confirms)`
      to mark the products registered in the local save (deployment flow).
- [ ] Do **not** register "discounts", "countdown timers", or limited-time
      offers without real in-console support. This store displays only honest
      pricing from the SDK.
- [ ] Price in a currency consistent with Bazaar (the console's currency).
- [ ] After registration, confirm each product's **state** (active / disabled / draft)
      before shipping.
- [ ] Run `Simorgh Dominion ▸ Register Crystal Packs` — **only** after the
      products are confirmed (console + SDK `isAvailable == true`). This marks
      the products registered in the local save and, per the catalogue
      semantics, moves each from "draft/placeholder" to purchasable. See §2
      of this file for the unchanged draft rules — future categories stay
      unavailable until the same flow confirms them.

## 4. What the game does NOT do

- It never stores prices in the catalogue.
- It never shows fake urgency, limited offers, or purchase countdowns.
- It never shows a product as purchasable that isn't registered and available
  in the console. The SDK's `GetSkuDetails` returns `isAvailable: false`
  for unavailable products — the UI hides the buy button in that case.
