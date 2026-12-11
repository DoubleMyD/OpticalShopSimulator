# 12 — BoxInterface migration: unbox UI without singleton

Type: grilling
Status: resolved (executed 2026-12-11 — 17 step 10; checklist verified; compile clean + play-mode smoke, zero new errors)
Assignee: Claude (main session, 2026-12-09)
Blocked by: 02, 19

## Question

`BoxInterfaceController` (Blocks.Gameplay.UI.BoxInterface, Assets/UI, 7 refs: DeliveryBoxUnboxProvider 5, DeliveryBox 2). API: OpenBoxInterface(DeliveryBox), CloseBoxInterface, RefreshUI, SelectStockItem, ConsumeSelectedItem, SelectedItemId. Uses InventoryManager (3 refs) + EconomyManager?

Depends on 08 (inventory unbox flow) — this ticket decides the UI side of unbox.

Decide:

1. Unbox UI → clean presenter + `UnboxDeliveryUseCase` (missing, likely born in 08) or bridge over legacy BoxInterfaceController?
2. `DeliveryBox` (Inventory) + `DeliveryBoxUnboxProvider` (Framework/Placement) — do they move to Adapters or stay legacy until 17?
3. Item selection + consumption flow: who owns SelectedItemId state — UI controller (legacy) or clean use case?
4. Does BoxInterface survive as a Unity UI panel (fine) with a clean presenter driving it (clean), or full port?

## Resolution (2026-12-09, grilling — user confirmed all)

Facts verified first: `BoxInterfaceController` `.Instance` has 4 consumer sites — `DeliveryBox` :14/:23 (OpenBoxInterface on pickup, CloseBoxInterface on destroy), `DeliveryBoxUnboxProvider` :40/:56/:73 (HasSelectedBoxItem, SelectedItemId read, ConsumeSelectedItem). Controller uses `InventoryManager.Instance` ×3 (`GetBoxedItems` RefreshUI, `TryStockShelf` ConsumeSelectedItem). No EconomyManager refs in controller; `EconomyManager.Instance.GetCatalogEntry(itemId).previewPrefab` lives in `DeliveryBoxUnboxProvider` :78 (SGlassesItemDefinition, quarantined by 09). Chain: `RaycastSlotTargeter` :122 → `TryUnboxToSlot` (shelf slot interact while holding box) — placement framework. `UnboxDeliveryUseCase` does NOT exist; 08 decided unbox stays legacy-side with presenter work riding 12. Controller serialized once in OpticalShop.unity; `onPlayerScrollWheel` is a `Vector2Event` GameEvent asset (scene + CPlayerCapsule.prefab). Clean `ProductItem` (CatalogRegistry) has NO previewPrefab field — asset-only.

### Decisions

1. **No clean presenter, no UnboxDeliveryUseCase.** 08 settled unbox as legacy-side; 12 = kill `.Instance`, keep `BoxInterfaceController` as legacy UI panel (the panel IS the presenter). No use case born.

2. **`.Instance` dies via FindFirstObjectByType.** `DeliveryBox` + `DeliveryBoxUnboxProvider` resolve controller at use sites (same pattern as 11's presenter); zero scene wiring. `Instance` property + Awake assignment removed.

3. **SelectedItemId stays UI-local state.** Scroll index + selection are transient UI state — no domain event, no clean use case. Controller keeps property + `ConsumeSelectedItem` (rewires to `InventoryService.TryStockShelf` when 08 lands).

4. **Placement chain untouched.** `RaycastSlotTargeter` + `DeliveryBoxUnboxProvider` + `ShelfInteractable` + `DeliveryBox` (PickupAddon flow) stay legacy until 14/17 — 12 changes only the controller + resolution sites.

5. **previewPrefab = fog, not 12.** Unbox provider's `EconomyManager.Instance.GetCatalogEntry` previewPrefab spawn breaks when 09 quarantines EconomyManager; clean `ProductItem` lacks previewPrefab. Flagged as map fog — needs a home in clean catalog (ProductItem extension or SItemCatalog passthrough); provider rewires when 09 lands.

6. **No quarantines in 12.** All box-interface files survive (controller = live UI panel; DeliveryBox/UnboxProvider/RaycastSlotTargeter = live placement flow). Quarantine happens in 18 clean sweep.

7. **`onPlayerScrollWheel` GameEvent field stays.** Wired scene + prefab; input SO layer dies in 02's last phase (game events / 17). 12 leaves field as-is.

8. **Debug noise removed.** Controller `Debug.Log` sites (:98/:122/:130) deleted — file touched anyway.

### 12 checklist (execution order)

1. `BoxInterfaceController`: remove `static Instance` + Awake assignment; delete Debug.Log calls; keep everything else (scroll, RefreshUI, SelectStockItem, ConsumeSelectedItem) untouched.
2. `DeliveryBox` :14/:23 + `DeliveryBoxUnboxProvider` :40/:56/:73: `.Instance` → `FindFirstObjectByType<BoxInterfaceController>()` (null-guarded).
3. InventoryManager → InventoryService rewires ride 08 (controller ×3 calls); EconomyManager previewPrefab lookup rides 09 + fog fix.
4. Verify: dotnet build clean; main scene: pick up box → UI opens → scroll selects → slot unbox works.