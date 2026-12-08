# Ticket: Arch-031 Master Scene Physical Stock, Restock Queue & Shelf Integration

- **Type:** `wayfinder:task`
- **Status:** Open
- **Assignee:** Unassigned
- **Prerequisites:** Arch-028, D-Arch-025, D-Arch-026
- **Scene Target:** `Assets/Scenes/OpticalShop.unity`

## Question

How do we wire `PhysicalStockAdapter`, `SidewalkDropZone`, `PickupAddon` on `CPlayerCapsule`, and showroom shelf `ItemReceptacle` slots in `OpticalShop.unity`, and connect Laptop Hub restock orders (`StockSuppliesTabPresenter`) to `ProcessMorningDeliveries()`?

## Scope & Findings from Arch-025 & Arch-026
- `PhysicalStockAdapter` listens for `DayPhase.Morning` (`Night -> Morning` transition) and currently spawns a hardcoded delivery box rather than reading pending orders from `StockSuppliesTabPresenter` / an order queue.
- `CPlayerCapsule` needs `PickupAddon` verified/wired alongside `PickableObject` (`DeliveryBox`) and `ItemReceptacle` (`ShelfSlot` triggers + `CSlotPreview` hologram).
- Ensure `ItemReceptacle.OnItemPlaced` invokes `PhysicalStockAdapter.RecordShelfItemPlacement` so physical shelf occupancy stays synced with domain events.
