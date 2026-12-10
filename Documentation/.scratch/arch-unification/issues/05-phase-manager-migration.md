# 05 — PhaseManager migration: legacy phase logic → DayCycle aggregate

Type: grilling
Status: resolved
Blocked by: 02, 19
Assignee: Claude (2026-12-09)

## Question

`PhaseManager` (Blocks.Gameplay.Stations, 28 `.Instance` refs across 7 files: DoorSignStation 8, OfficeBedStation 6, ClockPhaseBridge 6, + static-event subscribers OnPhaseChanged/OnDayChanged spread further). Clean side has `DayCycle` aggregate + OpenShop/TickOperationalClock/AdvanceDay use cases (test-scene-only).

Decide:

1. Which legacy phase logic has no clean equivalent? (DoorSign flip = Open trigger; OfficeBed sleep = AdvanceDay + save; ClockPhaseBridge/ClockController = Unity clock → static events.)
2. Bridge design: does `ClockPhaseBridge` become a subscriber to `PhaseChangedDomainEvent` instead of a raise-site? Does `DoorSignStation` call `OpenShopUseCase` directly or publish an intent event?
3. Migration path per caller: which files move first (lowest coupling), which stay dual-wired until 17?
4. Does `DayCycle` need anything the old doc's 480s/60s model lacks (per old doc: openDuration configurable, legacy uses 600f)?

## Answer

<!-- resolution recorded here -->

## Resolution (2026-12-09, grilling — user confirmed all)

Facts verified first: GDD Section 2 (480s + 60s grace + `[T]` Early Close + 540s forced walkout); clean `DayCycle` matches GDD (480/60/grace/`DayAdvancedDomainEvent`/`LoadState`); legacy `PhaseManager` is behind (600s flat, no grace, no early close, dev scene openDuration=180); main scene `OpticalShop.unity` has the PhaseManager component + `InventoryManager`/`DeliverySpawner`, zero clean wiring. 02's retire decision (DoorSign→OpenShop, OfficeBed→Save+AdvanceDay, ClockPhaseBridge→PhaseChanged subscriber) stands — this ticket is the migration checklist.

### Decisions

1. **Station phase-gating reads deferred to subsystem tickets.** RepairWorkbenchStation:66/74 (→07), SnellenTestStation:132/135 (→07), CustomerWorkflowController:298-300 grace coroutine (→10) keep their `if (PhaseManager.Instance != null)` guards — null → gating inert until their ticket migrates them. 05 rewires only DoorSignStation, OfficeBedStation, ClockPhaseBridge.
2. **Read surface = new `DayCycleStateCache`** (Adapters MonoBehaviour): subscribes PhaseChangedDomainEvent/OperationalClockTickedDomainEvent/DayAdvancedDomainEvent from the bus, caches phase/day/timer/progress; legacy code reads it or the repository directly. **Main scene only** — no TestScene wiring (DayCycleTestRunner + FpsHud already prove the clean stack there).
3. **Main-scene wiring:** GameCompositionRoot component added to the existing manager GameObject (PhaseManager's GameObject — zero new scene objects); **no PhaseManager component** in the main scene after 05. DoorSign/OfficeBed/ClockPhaseBridge read the clean repository/DayCycle + DayPhase enum; ClockPhaseBridge becomes a PhaseChangedDomainEvent subscriber (02's design) and drops its per-frame Update poll in favor of the cache.
4. **OfficeBed sleep = DayCycleInteractable:82-102 pattern** (test-scene proof): `SaveGameUseCase.Execute("save_slot_01")` then `AdvanceDayUseCase.Execute()`. Legacy save path (EconomyManager.SavePricing/LoadWalletBalance) stays out of 05 — that's the 09 save-split-brain fog.
5. **Morning deliveries → 08 inventory ticket.** Real trigger (one box per boxed catalog item) lands in 08 via the PhysicalStockAdapter PhaseChanged→Morning stub; Day 1's scripted 3 boxes are inventory content (08). 05 only retires the PhaseManager trigger (`InventoryManager.ProcessMorningDeliveries` + `DeliverySpawner` stay until 08).
6. **Audio rewired in 05** (the two sites in files 05 touches): DoorSign flip → `SoundCueId.DoorBellChime` (same cue OpenShopUseCase plays); OfficeBed sleep → `SoundCueId.SleepSnore` (DB default clip = placeholder `Player_Footstep_01.wav`, flagged per 19). Both via `GameCompositionRoot.Instance.AudioPort.PlayCue`. `flipSoundDef`/`sleepSoundDef` serialized fields die with the migration.
7. **openDuration = 480 (GDD)** on the main-scene DayCycle; no GCR inspector knob (DayCycle default is the knob). Legacy 180 dies with quarantine.
8. **PhaseManager.cs + Phase.cs quarantined** after 05 (quarantine policy — never deleted). OnDayChanged retires with zero subscribers (02). OnPhaseChanged static event becomes a no-op (no raiser); last consumer CustomerManager retires it in 10.
9. **GameEvent fields** (`onPhaseStart`/`onTimerUpdated`) stay wired in the scene, inert until 18 quarantines the assets. No inspector churn in 05.
10. **`[T]` Early Close: no ticket.** DayCycle.Tick already auto-closes when grace expires or all customers leave (graceRemaining ≤ 0 OR activeCustomerCount ≤ 0 → Night). The HUD prompt ("All daily customers cleared — Press [T] to Close Shop Early") is UI scope → noted in 13's fog; any CloseShopEarlyUseCase rides there.

### 05 checklist (execution order)

1. Add `DayCycleStateCache` (Adapters) — bus subscriber, phase/day/timer/progress cache.
2. `OpticalShop.unity`: add GameCompositionRoot + DayCycleStateCache components to the manager GameObject; remove the PhaseManager component (move PhaseManager.cs + Phase.cs to quarantine).
3. `DoorSignStation`: OnCanInteract/prompt/interact → repository DayCycle + DayPhase; OnInteract → OpenShopUseCase; audio → DoorBellChime; OnPhaseChanged static subscribe → bus (or drop — repository read suffices for visuals).
4. `OfficeBedStation`: prompt/interact → Night gate via repository; OnInteract → SaveGameUseCase + AdvanceDayUseCase (DayCycleInteractable pattern); audio → SleepSnore.
5. `ClockPhaseBridge`: static-event subscribe → PhaseChangedDomainEvent subscriber; per-frame Update → read DayCycleStateCache (or repository) progress.
6. Quarantine PhaseManager.cs + Phase.cs (archive folder, excluded from runtime asmdefs — path per 18).
7. Verify: dotnet build clean; TestScenes_DayCycle still passes (untouched — DayCycleInteractable pattern); main scene opens with no missing scripts.