# 07 — StationRegistry migration: station discovery without static registry

Type: grilling
Status: resolved
Blocked by: 02
Assignee: Claude (2026-12-09)

## Question

`StationRegistry` (Blocks.Gameplay.Stations, 14 `.Instance` refs in 5 files: NPCDispatchHandler 6, CustomerManager 2, CustomerQueue 2, StationComponent 2, CustomerFSMInspector 2). Clean side: `StationBridgeBase<TSession>` exists but does NOT register into any repository; `IStationRepository` does NOT exist.

Decide:

1. Repository shape: `IStationRepository` keyed by StationComponent (legacy type) or by StationBridgeBase (clean type)? They are different types — can they coexist during migration, or does one absorb the other?
2. How does `NPCDispatchHandler` find stations — repository query, or injected station list? Same for `CustomerQueue` and `CustomerManager`.
3. Does `StationComponent` (with its lifecycle events OnLifecycleChanged, reservation system) stay as the station abstraction, or does the clean StationBridgeBase replace it?
4. What does `CustomerFSMInspector` (editor tool) need — it uses StationRegistry too; does it move with 16-editor-tools or get fixed here?

## Answer

<!-- resolution recorded here -->

## Resolution (2026-12-09, grilling — user confirmed all)

Facts verified first: StationRegistry (Blocks.Gameplay.Stations) has 14 `.Instance` refs in 5 files — NPCDispatchHandler ×4 (find closest SnellenTestStation/RepairWorkbenchStation), CustomerManager ×2 (desks by type), CustomerQueue ×2 (closest LobbyChairStation), StationComponent self-register/unregister (Start/OnDestroy), CustomerFSMInspector ×2 (editor "Available:" list). Clean side: StationBridgeBase<TSession> has 4 bridges (CashRegister/LensCutter/RepairBench/Snellen) used ONLY by their TestScene test drivers + harness, zero production callers; no repository exists. No consumer uses reservation beyond the registry's `IsReserved` filter (NPCDispatchHandler, CustomerManager, CustomerQueue all call `FindClosestAvailableStation`/`GetStationsOfType`; CustomerManager uses `IsDeskBusy` on the desk, not lifecycle).

### Decisions

1. **StationQueryService replaces StationRegistry.** Plain C# service in `Adapters/Stations/` (NOT MonoBehaviour, NOT `.Instance`). StationComponent self-register (Start/OnDestroy) rewires to it. StationRegistry.cs quarantined (archive folder, excluded from runtime asmdefs — never deleted).
2. **GCR-resolved.** GameCompositionRoot exposes the service; StationComponent self-register + the 3 legacy consumers (NPCDispatchHandler, CustomerManager, CustomerQueue) resolve it via `GameCompositionRoot.Instance` (or a scene-set field where the component already holds one). No per-object scene wiring churn. No new `.Instance` — GCR is the map's one allowed singleton.
3. **Consumers stay legacy-side, discovery rewires now.** NPCDispatchHandler/CustomerQueue/CustomerManager keep their Blocks-side code but call StationQueryService instead of StationRegistry.Instance. Station types stay `StationComponent` (all 7 stations unchanged). Station migration to bridges/domain rides 10/14 with the customer subsystem — one discovery surface throughout coexistence.
4. **StationComponent stays the station abstraction.** Lifecycle/reservation (IsReserved, TryReserve, ReleaseStation, StationLifecycleState, OnLifecycleChanged) stay on StationComponent — station's own state, not discovery. Service only filters on `IsReserved` for "available" queries. Bridges untouched in 07 (they keep serving the TestScene harness + their TestDrivers).
5. **Service API = port the used queries only.** `GetStationsOfType<T>()`, `FindClosestAvailableStation<T>(pos, maxDistance)`, `GetAvailableStationsOfType<T>()` (reservation-filtered), `FindClosestValidStation(pos, maxDistance)`. No `GetActiveStationsInCurrentPhase` — that method is really an active/enabled/hierarchy filter (name lies); the inspector's "Available:" list uses the active-filter queries instead. Real phase gating (reading DayCycleStateCache from 05) rides 10, not 07 — 07 is discovery-only.
6. **CustomerFSMInspector rewired in 07** (one query, ~2 lines): `DrawAvailableStations` reads the service instead of StationRegistry.Instance, so editor tooling matches runtime after 07. 16-editor-tools handles the rest of the editor tools.
7. **No reservation service, no bus events.** 02's rule: static events retire only at zero consumers; discovery here is a query, not an event. StationQueryService is a plain query surface; nothing publishes station-registration events.

### 07 checklist (execution order)

1. Add `StationQueryService` (Adapters/Stations) — plain C#, dictionary by StationComponent type; port the 4 used queries (reservation-filtered "available" variants).
2. `GameCompositionRoot`: instantiate + expose the service (alongside AudioPort etc.).
3. `StationComponent`: Start/OnDestroy self-register → service (GCR-resolved); keep lifecycle/reservation as-is.
4. Rewire the 3 consumers: `NPCDispatchHandler` (FindExamChairStation/FindRepairWorkbenchStation), `CustomerManager` (GetAvailableDesk), `CustomerQueue` (TryAllocateSeatedSlot) — all `.Instance` → service.
5. `CustomerFSMInspector.DrawAvailableStations`: registry → service.
6. Quarantine `StationRegistry.cs` (archive folder, excluded from runtime asmdefs).
7. Verify: dotnet build clean; TestScenes still pass (bridges/test drivers untouched); main scene opens, no missing scripts.

### Execution log (2026-12-10)

- Step 1: `StationQueryService.cs` added (Runtime/Stations, legacy-side assembly) — dictionary by StationComponent type; `Register/Unregister/GetStationsOfType<T>/GetAvailableStationsOfType<T>/FindClosestAvailableStation<T>/FindClosestValidStation/GetActiveStations` (port of the 4 used queries + the inspector's active-filter list).
- Step 2: `GameCompositionRoot` exposes `public object StationQuery` — created via `Type.GetType("Blocks.Gameplay.Stations.StationQueryService, Assembly-CSharp")` + `Activator.CreateInstance` in `InitializeCompositionRoot()`.
- Step 3: `StationComponent.Start/OnDestroy` self-register via `(GCR.Instance?.StationQuery as StationQueryService)`.
- Step 4: consumers rewired (NPCDispatchHandler ×2, CustomerManager, CustomerQueue) — `.Instance` → `as StationQueryService` cast on `GCR.Instance?.StationQuery`.
- Step 5: `CustomerFSMInspector.DrawAvailableStations` → service `GetActiveStations()`.
- Step 6: `StationRegistry.cs` quarantined; StationRegistry component removed from StationManager GameObject (scene saved).
- **Assembly constraint deviation from ticket 1** ("service in Adapters/Stations"): the clean Adapters asmdef cannot reference Blocks-side `StationComponent` (Assembly-CSharp references Adapters, not the reverse), so the service lives legacy-side next to StationComponent; GCR holds it as `object` (the map's one allowed GCR singleton keeps the single-instance property). Interface/holder/bootstrap variants were tried and removed — object + cast is the working shape.
- Verification: Unity recompile clean; `dotnet build` 0 errors; scene diff = StationRegistry component removal only; play-mode check: GCR init true, `StationQuery` = StationQueryService, 7 stations self-registered, `GetStationsOfType(CustomerDeskStation)` returns 1 desk. Pre-existing console errors unchanged (GameHUDView NREs — 13/09 territory).