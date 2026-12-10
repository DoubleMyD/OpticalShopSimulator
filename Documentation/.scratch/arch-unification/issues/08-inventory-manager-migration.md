# 08 — InventoryManager migration: inventory aggregate + unbox/shelf flows

Type: grilling
Status: resolved
Blocked by: 02, 19
Assignee: Claude (2026-12-09)

## Question

`InventoryManager` (Blocks.Gameplay.Inventory, 42 `.Instance` refs in 11 files: StockShopController 9, DeliverySpawner 8, ShopPCStation 8, DeliveryBoxUnboxProvider 3, BoxInterfaceController 3). Clean side: `PhysicalStockAdapter` (event-driven shelf updates, subscribes to EventBus) exists, but NO inventory aggregate, NO IInventoryRepository, NO use cases.

Decide:

1. Inventory aggregate shape: boxed / in-transit / on-shelf states — what is the aggregate boundary (one aggregate per item? per box? per shelf?), and what does IInventoryRepository look like?
2. Unbox flow: `BoxInterfaceController` (Assets/UI) + `DeliveryBox` + `DeliveryBoxUnboxProvider` — does unbox become `UnboxDeliveryUseCase` + clean presenter, or a bridge over the legacy UI?
3. Shelf placement flow: `TryStockShelf` / `ConsumeFromShelf` / `HasStockOnShelf` — clean use cases or legacy calls during migration?
4. Delivery ordering: `OrderItems` + `DeliverySpawner` (8 refs) — does ordering stay Unity-side (spawn) with clean use case for the transaction, or fully clean?

## Answer

<!-- resolution recorded here -->

## Resolution (2026-12-09, grilling — user confirmed all)

Facts verified first: InventoryManager has 12 caller files (25 `.Instance` refs), not the ticket's 5/42 — InventoryManagerEditorWindow (5), CustomerManager (1), CustomerDialogueController (3), DeskTransactionManager (1), ShopPCStation (8), DeskRequestDisplayPresenter (1), DeliverySpawner (8), BoxInterfaceController (3), StockShopController (8) + definition. Clean side: `ItemOrderedDomainEvent`/`DeliveryArrivedDomainEvent`/`ItemPlacedOnShelfDomainEvent` already exist (Domain/Economy, zero producers except PhysicalStockAdapter). `PhysicalStockAdapter` callers = `PhysicalStockTestDriver` only (test-scene) — kept for the harness. Two static events retire: `OnMorningDeliveriesProcessed` (DeliverySpawner + StockShopController) and `OnShelfStockChanged` (StockShopController only).

### Decisions

1. **One aggregate per shop, no repository.** Pools are plain quantities (Dictionary<string,int> ×3: in-transit/boxed/on-shelf) — no per-item or per-box behavior to model. No `IInventoryRepository` in 08; the service IS the repository shape (same as 07).
2. **InventoryService replaces InventoryManager.** Plain C# service in `Adapters/Inventory/`, GCR-resolved, no `.Instance` (07 pattern). Ports exactly the used surface: `HasStockOnShelf`, `TryStockShelf`, `ConsumeFromShelf`, `GetBoxedQuantity`, `GetBoxedItems`, `GetInTransitItems`, `GetTotalBoxCount`, `OrderItems`, `ProcessMorningDeliveries`, `ProcessDeliveriesImmediate`. No events — changes publish on the bus. `InventoryManager.cs` quarantined (never deleted).
3. **Service subscribes PhaseChangedDomainEvent itself** (same pattern as PhysicalStockAdapter): morning trigger = in-transit → boxed + publish `DeliveryArrivedDomainEvent`. Independent of PhaseManager — 05's quarantine of PhaseManager:191 needs no 08 edit; leave the line until 05 executes.
4. **Unbox stays legacy-side.** `BoxInterfaceController` (Assets/UI) + `DeliveryBox` (PickableObject) + `DeliveryBoxUnboxProvider` unchanged in 08 — they call the service (`GetBoxedItems`, `TryStockShelf`). Presenter/bridge work rides 12-box-interface-migration; discovery stays here.
5. **Sale fix: ShopPCStation uses ConsumeFromShelf.** `ProcessFrameSale`/`ProcessAccessoryPurchase` gate on `HasStockOnShelf` then `ConsumeFromShelf` (replaces the `TryStockShelf` mislabel — TryStockShelf moves boxed → shelf, never decrements shelf). `DeskTransactionManager` already correct, untouched.
6. **Ordering stays Unity-side.** StockShopController (laptop): wallet spend first, then service `OrderItems` (in-transit), publish `ItemOrderedDomainEvent` on the bus. No OrderItemsUseCase in 08.
7. **Static events die at zero consumers (02).** `OnMorningDeliveriesProcessed` → `DeliveryArrivedDomainEvent` on bus; `DeliverySpawner` + `StockShopController` subscribe via bus. `OnShelfStockChanged` → dropped entirely; `StockShopController.EvaluateAndNotify` refreshes by polling service queries (no new domain event — one consumer, no qty-carrying event type).

### 08 checklist (execution order)

1. Add `InventoryService` (Adapters/Inventory) — plain C#, 3 pools, 10 methods above; `ProcessMorningDeliveries` publishes `DeliveryArrivedDomainEvent`; subscribes `PhaseChangedDomainEvent` (Morning → process) + exposes `ProcessDeliveriesImmediate` (debug/hotkey).
2. `GameCompositionRoot`: instantiate + expose the service (alongside AudioPort etc.).
3. Rewire consumers `.Instance` → service: `ShopPCStation` (+ ConsumeFromShelf fix), `DeskTransactionManager`, `BoxInterfaceController`, `DeliverySpawner` (bus subscribe), `StockShopController` (order flow + bus subscribe + poll refresh), `CustomerManager`, `CustomerDialogueController`, `DeskRequestDisplayPresenter`.
4. Quarantine `InventoryManager.cs` (archive folder, excluded from runtime asmdefs).
5. Verify: dotnet build clean; TestScenes pass (PhysicalStockAdapter + driver untouched); main scene opens, morning delivery flow works end-to-end.