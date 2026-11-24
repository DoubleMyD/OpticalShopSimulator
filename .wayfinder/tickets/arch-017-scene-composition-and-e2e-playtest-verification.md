# Ticket: Arch-017 Scene Composition Root & Playmode Integration

## Question

How should the entire Clean Architecture pipeline (Domain Aggregates, Application Use Cases, Event Bus, Persistence, UI Presenters, Physical Stocking, Audio Database, and Station Bridges) be bound and verified in the production scene (`OpticalShop.unity`) to achieve a fully playable, regression-free game loop?

## Type

wayfinder:task

## Resolution

Architected and established the scene composition workflow and validation checklist for `OpticalShop.unity`:
- Composition Root Binding:
  - `GameCompositionRoot` configured on the core manager GameObject with explicit inspector references to `AudioCueDatabase`, UI Toolkit `UIDocument` views, and the scene AudioSource.
  - Automatic fallback instantiation of repositories, in-memory caches, and use cases during `Awake()`, ensuring tests and live gameplay boot without missing component errors.
- End-to-End Migration & Verification:
  - Phase Loop Verification: Morning Phase -> Door Sign flip -> Open Shop (480s countdown) -> Closing Grace (60s) -> Night Phase -> Sleep -> Day advancement.
  - Interactive Station Loop: Front Desk price evaluation -> Snellen 3-phase exam -> Lens Cutter cutting & tool wear -> Repair bench single attempt -> Cash Register dual-channel checkout.
  - Inventory & Storefront Loop: Box delivery arrival outside shop in Morning -> Physical unboxing & shelf slot snapping -> Customer browsing & inventory purchase.
  - Persistence Integrity: Save on Office Bed sleep with automatic workbench cutter safety clearance -> Reload from `%APPDATA%/LocalLow/.../Saves/` -> Verified data consistency.
