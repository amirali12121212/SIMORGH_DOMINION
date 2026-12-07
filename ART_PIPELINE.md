# ART PIPELINE — SIMORGH DOMINION

Original 2D art for an offline single-player Android kingdom game.
This document is the standard for every asset in `Assets/Art/`.

> Generated art in this repository was produced specifically for this project
> (original artwork). It is **not** a production art set — treat it as the
> structural proof-of-pipeline for the folder architecture, naming, and
> compression strategy, not as final hero-quality illustration.

---

## 1. Naming convention

All art files follow this format (lowercase, snake_case):

```
<category>_<asset_type>_<variant>_<level>.<ext>

<category> : bldg | icon | hero | soldier | env | store
<variant>  : numeric / type label (e.g. keep, archer, crystal)
<level>    : l1 | l2 | l3  (only for upgradeable buildings)
```

Examples:

| File | Meaning |
|---|---|
| `bldg_keep_l1.png` | Keep, upgrade level 1 |
| `bldg_keep_l2.png` | Keep, upgrade level 2 |
| `bldg_barracks_l2.png` | Barracks, level 2 |
| `icon_crystal.png` | UI resource icon — crystal |
| `hero_simorgh_portrait.png` | Hero portrait, Simorgh warrior |
| `soldier_infantry.png` | Soldier sprite |
| `env_ground_top.png` | Kingdom ground tile |
| `store_banner_01.png` | Store screen banner |

**Rules**
- Never use spaces, uppercase, or hyphens in art filenames.
- One file = one visible asset. No stacked isometric objects in one file.
- Art created in this repo should be placed in an `Art/<category>/` subfolder matching its tag.
- Every file gets a `.meta` file — Unity generates it on first import. Never hand-edit `.meta` files.

## 2. Folder structure

```
Assets/Art/
  Buildings/
    Keep/           bldg_keep_l1.png … l3.png
    Barracks/       bldg_barracks_l1.png … l2.png
    Treasury/       bldg_treasury_l1.png …
    Defensive/      bldg_archery_tower_l1.png, bldg_wall_l1.png
  Heroes/           hero_*.png
  Soldiers/         soldier_*.png
  Icons/           icon_*.png
  Environment/      env_*.png
  Store/           store_*.png
Assets/Materials/
Assets/Animations/  (created in Unity)
```

## 3. Per-asset specifications

### 3.1 Isometric buildings
- Canvas: **1024 × 1024 px**, transparent background (RGBA).
- Isometric 2:1 (2 width : 1 height per diamond tile-ish). Keep sprites left-aligned/bottom-aligned so buildings sit on ground tiles consistently.
- Each building gets **upgrade levels** (l1/l2/l3) — keep is 3 levels, barracks 2, others 1.
- Level progression must increase silhouette and visual detail (size grows, banners/ornaments, fewer ruins).
- Pixel art alignment: original pixel resolution ≤ 2× display size; keep the file at 1024 for the final import, Unity down-scales.
- Applied as 2D Sprite. In-world placement: scale to tile; do NOT stretch.

### 3.2 Heroes / soldiers
- **512 × 512 px** RGBA, transparent.
- Front-facing, full-body (soldier) / chest-up (hero portrait).
- Hero portraits: 512×512, imported as UI texture (4x compression / RGBA).
- Animated hero/soldier = separate frames in `Assets/Art/Soldiers/<name>_frames/`, packed into a **Sprite Atlas** (see §6), driving a `SpriteRenderer` swap.

### 3.3 UI icons
- **256 × 256 px** RGBA, transparent.
- Filenames: `icon_<name>.png`.
- All icons are generated into the UI atlas (see §6). Do not load icons as separate textures at runtime.

### 3.4 Environment
- `env_ground_top.png` — ground tile, **1024 × 1024 px**, non-tileable acceptable for out-of-clubstone (single-hero kingdom vista). If used as a repeating tile, needs to be seamless.
- `env_kingdom_bg.png` — skyline backdrop, 1920×1080, used in the store screen.
- No UI scrim/transparency effects — keep ground fully opaque.

### 3.5 Store illustrations
- `store_banner_01.png` — 1024×512, transparent/solid background, RGBA.
- One illustration per product category is the convention: `store_<category>_<index>.png`.
- Store illustrations are decorative only — **never** use illustrated frames to imply live prices or fake purchase paths. Prices and ownership in the store UI come from the SDK and local save only.

### 3.6 Particle effects
Not shipped as image files. Spec (Runtime VFX):
- Consumable purchase success: golden sparkle burst, 90 ms prewarm + 400 ms burst, 24 particles, gravity 0.3.
- Building leveled-up: dust puff + golden shimmer, 350 ms, 18 particles.
- Hero entrance: soft rising shimmer, 700 ms, 30 particles, hair-light.
- All particles: alpha-mapped textures generated from the icons folder (reuse), NOT separate production-art textures.

### 3.7 Animations
- Building idle: 2–3 frames, no loop, `1 game_second` cadence — never animate every building with its own `AnimationComponent`; use a shared `BuildingAnimator` with texture swaps.
- Hero portraits: subtle breathing scale 1.0→1.03→1.0 (0.9s loop) — store-UI only.
- Soldiers: single-frame sprite + optional 2-frame walk.
- **LOD/perf budget:** one animated sprite per visible tile maximum; all other buildings static.

## 4. Texture compression & import settings

Android-specific (weak-device aware):

| Asset type | Format | Compression | Max size |
|---|---|---|---|
| Buildings (isometric) | PNG / RGBA | **ASTC 4×4** (isotropic, high detail) | 1024 |
| Heroes / soldiers | PNG / RGBA | **ASTC 4×8** | 512 |
| UI icons | PNG / RGBA | **ASTC 4×8**, atlas-packed | 256 |
| Ground tile | PNG / RGBA or RGB | **ASTC 8×8** | 1024 |
| Skyline bg | PNG or JPG | **JPEG** (no transparency needed) | 1024×512 (downshift) |
| Store banners | PNG / RGBA | **ASTC 8×8** | 1024×512 |

General rules:
- Any texture with alpha → ASTC. No `Crunched`/`BC` on Android.
- Never import 4K textures at runtime. Max texture size of the import is **1024**.
- Disable **Generate Mip Maps** only for UI/icons without transparency and small enough (< 128 px) — for icons keep mipmaps.
- **Aniso level 1** (no anisotropic filtering) for sprites; ≤ 4 for hero portraits.
- `Filter Mode: Bilinear` for all mobile-playback textures; `Point` only for pixel-art ground that must stay crisp — keep that tiny and measure.
- `sRGB`: **on** for all color textures; **off** for any texture used as an emission or mask — none in this project.

## 5. Atlases & runtime packing

Build one **UI tint map atlas** from all `icon_*.png` files via the Unity **Sprite Atlas** tool in the import settings (create via `Window → Sprite Packer`, or use the **Sprite Atlas** preset `Icons → default`).
Keep all art tintable: images should be rendered with neutral/white materials; tint in the material/shader, never in the bake.

Buildings: keep them as **separate sprites** (no atlas) so upgrade levels remain individually addressable.

## 6. LOD & rendering optimization

- **Dynamic batching:** keep each building a single quad with a single material. All sprite shaders must use `Mobile/Diffuse` or `Sprites/Default`.
- **Static batching** for `env_*.png` ground tiles.
- **One shared material** for all buildings (`Mat_Building`). One per asset category at most. Never per-instance materials.
- **UI:** one `TextMeshProUGUI` RTL texture atlas. Pages of product cards share one TextMeshPro atlas.

## 7. Upgrade-level variations

- Keep: l1 (small stone keep), l2 (upgraded, battlements + banner), l3 (grand keep, tower cluster).
- Barracks: l1 (single hall), l2 (double hall + flag).
- Treasury / defensive: l1 only (1 level).
- Each level file must differ visibly from the prior — not a different color.

## 8. RTL considerations (Persian)

- All UI text uses **RTL TextMeshPro (RTLTMPro)** — see `BAZAAR_IAP_SETUP.md`.
- Art never encodes Persian text. Text lives in `TMP` meshes.

## 9. Current repo art manifest

The table below lists the original artwork committed in this repository.
Run `python3 tools/scan_art.py` to regenerate it.

<!-- ART_MANIFEST_START -->
- `Assets/Art/Buildings/Barracks/bldg_barracks_l1.png` — Barracks level 1 (1145 KB)
- `Assets/Art/Buildings/Barracks/bldg_barracks_l2.png` — Barracks level 2 (1683 KB)
- `Assets/Art/Buildings/Defensive/bldg_archery_tower_l1.png` — Archery tower level 1 (901 KB)
- `Assets/Art/Buildings/GoldMine/bldg_gold_mine_l1.png` — Gold mine level 1 (2140 KB)
- `Assets/Art/Buildings/GoldMine/bldg_gold_mine_l2.png` — Gold mine level 2 (1521 KB)
- `Assets/Art/Buildings/IronMine/bldg_iron_mine_l1.png` — Iron mine level 1 (1869 KB)
- `Assets/Art/Buildings/Keep/bldg_keep_l1.png` — Keep level 1 (910 KB)
- `Assets/Art/Buildings/Keep/bldg_keep_l2.png` — Keep level 2 (1263 KB)
- `Assets/Art/Buildings/Keep/bldg_keep_l3.png` — Keep level 3 (1445 KB)
- `Assets/Art/Buildings/LumberMill/bldg_lumber_mill_l1.png` — Lumber mill level 1 (2574 KB)
- `Assets/Art/Buildings/Temple/bldg_temple_l1.png` — Temple level 1 (1790 KB)
- `Assets/Art/Buildings/Treasury/bldg_treasury_l1.png` — Treasury level 1 (1029 KB)
- `Assets/Art/Buildings/Treasury/bldg_treasury_l2.png` — Treasury level 2 (upgraded) (1814 KB)
- `Assets/Art/Buildings/Warehouse/bldg_warehouse_l1.png` — Warehouse level 1 (2034 KB)
- `Assets/Art/Buildings/Workshop/bldg_workshop_l1.png` — Workshop level 1 (1991 KB)
- `Assets/Art/Environment/env_ground_top.png` — Kingdom ground tile (1308 KB)
- `Assets/Art/Environment/env_kingdom_bg.png` — Kingdom skyline background (2306 KB)
- `Assets/Art/Heroes/hero_simorgh_portrait.png` — Hero portrait: Simorgh warrior (2516 KB)
- `Assets/Art/Icons/icon_coin.png` — Coin (gold) icon (1166 KB)
- `Assets/Art/Icons/icon_crystal.png` — Crystal resource icon (1087 KB)
- `Assets/Art/Icons/icon_iron.png` — Iron resource icon (994 KB)
- `Assets/Art/Icons/icon_wheat.png` — Wheat (food) resource icon (1263 KB)
- `Assets/Art/Soldiers/soldier_archer.png` — Archer soldier (146 KB)
- `Assets/Art/Soldiers/soldier_heavy_guard_01.png` — Heavy guard soldier sprite (2004 KB)
- `Assets/Art/Soldiers/soldier_infantry.png` — Infantry soldier (786 KB)
- `Assets/Art/Soldiers/soldier_spearman_01.png` — Spearman soldier sprite (1808 KB)
- `Assets/Art/Store/store_banner_01.png` — Store banner illustration (2668 KB)
<!-- ART_MANIFEST_END -->

> The above manifest is intentionally approximate — the scan tool updates it
> automatically. If this list is empty or "missing", the generated art assets
> haven't been imported yet.
