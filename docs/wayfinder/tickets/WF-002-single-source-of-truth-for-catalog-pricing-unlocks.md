# WF-002 — Establish single source of truth for catalog, pricing, and unlocks

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: none
- Blocks: [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](WF-003-economy-reputation-and-rival-balance-reconciliation.md), [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](WF-008-level-4-balance-and-catalog-simulation.md)

## Question
Which asset or code registry is the single source of truth for product catalog items, wholesale costs, suggested retail prices, SKU IDs, and unlock tiers, and how should the conflicts between `SItemCatalog.asset` ScriptableObjects, `CatalogRegistry`/`UnlockMatrix`, and Master GDD Sections 4, 7.1, 13, and 20 be resolved?

## Context
- Master GDD Section 4, 13, 18, and 20 define 9 retail SKUs (3 Frames: Plastic $15/$45 Lv1, Metal $35/$85 Lv2, Acetate $60/$160 Lv4; 3 Lenses: Clear $10/$30 Lv1, Blue-Cut $20/$55 Lv3, Photochromic $35/$95 Lv5; 3 Accessories: Cloth $2/$8 Lv1, Spray $3.50/$12 Lv2, Case $4.50/$15 Lv3) plus 3 Cutter Heads and the Buyout Deed.
- Master GDD Section 18 requires: *"all values in Section 20 should live in ScriptableObjects or a single balance configuration asset."*
- `Assets/Data/Economy/Catalog/SItemCatalog.asset` currently references 12 `SGlassesItemDefinition` assets (`Assets/Data/Economy/Catalog/Items/*.asset`) whose values differ from GDD Section 4 and 13:
  - Variant frame IDs (`frame_plastic_square`, `frame_plastic_round`, `frame_metal_square`, `frame_metal_aviator`, `frame_acetate_square`, `frame_acetate_round`) and a typo on `SLensBluecut.asset` (`itemId: lens_bluecat`).
  - Different `baseCost` and `fairPriceMin`/`fairPriceMax` ranges (e.g., `SFramePlasticSquare`: `baseCost: 10`, `fairPriceMin: 25`, `fairPriceMax: 45` -> midpoint `$35.00`; `SLensClear`: `baseCost: 8`, `fairPriceMin: 20..35` -> midpoint `$27.50`; `SAccMicrofiber`: midpoint `$7.50`; `SAccCase`: midpoint `$10.50`).
  - Different `requiredUnlock` values (`frame_acetate_*` has `requiredUnlock: 2`; `lens_photochromic` has `requiredUnlock: 4`; `acc_spray` and `acc_case` have `requiredUnlock: 0`).
- `GameCompositionRoot.InitializeCompositionRoot()` (lines 180–211) reads `SItemCatalog` via reflection, computes `SuggestedRetail = (decimal)(min + max) * 0.5m` (producing `$27.50`, `$97.50`, `$7.50`, `$10.50`, which breaks GDD Section 7.1's exact-change proof requiring whole-dollar `$0`/`$5` `P_sug`), and calls `CatalogRegistry.Populate(catalogItems)`.
- `CatalogRegistry.Populate()` (`Assets/Scripts/Runtime/Domain/Economy/CatalogRegistry.cs` L65–75) calls `_itemsById.Clear()`, which deletes `testina_steel`, `testina_carbide`, `testina_diamond`, and `buyout_deed` from `_itemsById` despite comments claiming they stay.
- `UnlockMatrix.IsStockUnlocked` (`Assets/Scripts/Runtime/Domain/Economy/UnlockMatrix.cs` L20–49) switches on hardcoded IDs (`"frame_plastic"`, `"lens_bluecut"`, etc.) and hits `default: return true;` for all 12 SO item IDs, making every SO item unlocked at Level 1.

## Resolution
**Approved Catalog, Pricing & Unlocks Single-Source-of-Truth Strategy (2026-12-13):**
1. **`SItemCatalog` ScriptableObjects as Authoritative Retail Source:** Keep `Assets/Data/Economy/Catalog/SItemCatalog.asset` and its `SGlassesItemDefinition` assets as the single authoring source of truth for retail SKUs, updated to match Master GDD §§4 & 13 exact wholesale costs, exact whole-dollar Suggested Retail (`P_sug` ending in `$0` or `$5`, replacing the `(fairPriceMin + fairPriceMax) * 0.5m` midpoint calculation to preserve GDD §7.1's exact-change proof), and unlock levels. Update `CatalogRegistry.Populate()` to merge retail SO items without erasing non-retail domain items (`testina_steel`, `testina_carbide`, `testina_diamond`, `buyout_deed`).
2. **Keep 2 Visual Frame Variants per Tier & Fix Typo:** Retain the two visual frame variants per tier (`frame_plastic_square` / `frame_plastic_round`, `frame_metal_square` / `frame_metal_aviator`, `frame_acetate_square` / `frame_acetate_round`) sharing their tier's GDD cost, `P_sug`, and unlock level. Fix the `SLensBluecut.asset` ID typo from `lens_bluecat` to `lens_bluecut`.
3. **Metadata-Driven Unlocks:** Derive stock unlock checks in `UnlockMatrix` from each item's `RequiredRepLevel` / tier metadata in the unified catalog/config rather than hardcoded SKU string `switch` statements (eliminating the `default: return true` bypass).

**Rationale:** Satisfies GDD §18's single-configuration rule, preserves existing 3D frame variant prefabs/sprites, restores GDD §7.1's exact-change invariant, and prevents `CatalogRegistry.Populate()` from breaking cutter heads, buyout deeds, and unlock gating.

## Evidence
- Master GDD Sections 4, 7.1, 13, 18, 20.1 (`docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md`)
- `Assets/Data/Economy/Catalog/SItemCatalog.asset` and `Assets/Data/Economy/Catalog/Items/*.asset`
- `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`
- `Assets/Scripts/Runtime/Domain/Economy/CatalogRegistry.cs`
- `Assets/Scripts/Runtime/Domain/Economy/UnlockMatrix.cs`
- `Assets/Scripts/Runtime/Economy/Data/SItemDefinition.cs`
