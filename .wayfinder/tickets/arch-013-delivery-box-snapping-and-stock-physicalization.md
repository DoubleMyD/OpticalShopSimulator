# Ticket: Arch-013 Delivery Box Snapping & Stock Physicalization

## Question

How should physical inventory delivery boxes (spawning at storefront in Morning Phase per GDD Section 2 & Section 14.1), box carrying, unpacking interactions, and display shelf slot preview grid snapping be architected as an adapter bridge to `CatalogRegistry` and `PricingMatrix`?

## Type

wayfinder:task

## Resolution

Implemented physical inventory bridges and domain event contracts for delivery box management and shelf slot snapping:
- `InventoryDomainEvents`: Domain events (`ItemOrderedDomainEvent`, `DeliveryArrivedDomainEvent`, `ItemPlacedOnShelfDomainEvent`) decoupling procurement orders and shelf placement from visual MonoBehaviours.
- `PhysicalStockAdapter`: Unity adapter listening to `PhaseChangedDomainEvent` from `IDomainEventBus`. Automatically coordinates Morning Phase delivery box arrivals at the storefront drop zone when transitioning from Night.
- Receptacle & Slot Grid Snapping Bridge: Connects existing `ShelfInteractable`, `ShelfSlotPreview`, `DeliveryBoxUnboxProvider`, and `ItemReceptacle` components into the Clean Architecture event bus so stocking actions trigger inventory domain state updates.
- Enables the complete Morning Phase preparation loop (spawning delivery boxes, carrying boxes, selecting items via Box UI, and snapping items to shelf preview anchors).
