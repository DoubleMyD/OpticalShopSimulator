# 08 — InventoryManager migration: inventory aggregate + unbox/shelf flows

Type: grilling
Status: open
Blocked by: 02, 19

## Question

`InventoryManager` (Blocks.Gameplay.Inventory, 42 `.Instance` refs in 11 files: StockShopController 9, DeliverySpawner 8, ShopPCStation 8, DeliveryBoxUnboxProvider 3, BoxInterfaceController 3). Clean side: `PhysicalStockAdapter` (event-driven shelf updates, subscribes to EventBus) exists, but NO inventory aggregate, NO IInventoryRepository, NO use cases.

Decide:

1. Inventory aggregate shape: boxed / in-transit / on-shelf states — what is the aggregate boundary (one aggregate per item? per box? per shelf?), and what does IInventoryRepository look like?
2. Unbox flow: `BoxInterfaceController` (Assets/UI) + `DeliveryBox` + `DeliveryBoxUnboxProvider` — does unbox become `UnboxDeliveryUseCase` + clean presenter, or a bridge over the legacy UI?
3. Shelf placement flow: `TryStockShelf` / `ConsumeFromShelf` / `HasStockOnShelf` — clean use cases or legacy calls during migration?
4. Delivery ordering: `OrderItems` + `DeliverySpawner` (8 refs) — does ordering stay Unity-side (spawn) with clean use case for the transaction, or fully clean?

## Answer

<!-- resolution recorded here -->