# 05 — PhaseManager migration: legacy phase logic → DayCycle aggregate

Type: grilling
Status: open
Blocked by: 02, 19

## Question

`PhaseManager` (Blocks.Gameplay.Stations, 28 `.Instance` refs across 7 files: DoorSignStation 8, OfficeBedStation 6, ClockPhaseBridge 6, + static-event subscribers OnPhaseChanged/OnDayChanged spread further). Clean side has `DayCycle` aggregate + OpenShop/TickOperationalClock/AdvanceDay use cases (test-scene-only).

Decide:

1. Which legacy phase logic has no clean equivalent? (DoorSign flip = Open trigger; OfficeBed sleep = AdvanceDay + save; ClockPhaseBridge/ClockController = Unity clock → static events.)
2. Bridge design: does `ClockPhaseBridge` become a subscriber to `PhaseChangedDomainEvent` instead of a raise-site? Does `DoorSignStation` call `OpenShopUseCase` directly or publish an intent event?
3. Migration path per caller: which files move first (lowest coupling), which stay dual-wired until 17?
4. Does `DayCycle` need anything the old doc's 480s/60s model lacks (per old doc: openDuration configurable, legacy uses 600f)?

## Answer

<!-- resolution recorded here -->