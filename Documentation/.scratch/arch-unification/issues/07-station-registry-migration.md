# 07 — StationRegistry migration: station discovery without static registry

Type: grilling
Status: open
Blocked by: 02

## Question

`StationRegistry` (Blocks.Gameplay.Stations, 14 `.Instance` refs in 5 files: NPCDispatchHandler 6, CustomerManager 2, CustomerQueue 2, StationComponent 2, CustomerFSMInspector 2). Clean side: `StationBridgeBase<TSession>` exists but does NOT register into any repository; `IStationRepository` does NOT exist.

Decide:

1. Repository shape: `IStationRepository` keyed by StationComponent (legacy type) or by StationBridgeBase (clean type)? They are different types — can they coexist during migration, or does one absorb the other?
2. How does `NPCDispatchHandler` find stations — repository query, or injected station list? Same for `CustomerQueue` and `CustomerManager`.
3. Does `StationComponent` (with its lifecycle events OnLifecycleChanged, reservation system) stay as the station abstraction, or does the clean StationBridgeBase replace it?
4. What does `CustomerFSMInspector` (editor tool) need — it uses StationRegistry too; does it move with 16-editor-tools or get fixed here?

## Answer

<!-- resolution recorded here -->