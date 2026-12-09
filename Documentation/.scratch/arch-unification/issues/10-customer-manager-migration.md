# 10 — CustomerManager migration: spawn/pool/routing without singleton

Type: grilling
Status: open
Blocked by: 02

## Question

`CustomerManager` (Blocks.Gameplay.Customers, 4 `.Instance` refs in CustomerStates). Owns: spawn coroutine (baseSpawnInterval, maxConcurrentCustomers), customer prefab pooling (ReturnToPool), routing (availableStations, departurePoint), patience settings, bouncer suppression (HasActiveBouncer).

Clean side: `SpawnCustomerUseCase` + Customer aggregate + 4 customer use cases (EvaluatePrice, SpawnCustomer, TickPatience, TransitionCustomerState) — but NO visual/navigational bridge; CustomerVisuals/NPCDispatchHandler/Navigation/Patience are all legacy.

Decide:
1. Migration path for CustomerVisuals + FSM + NPCDispatchHandler + Navigation + Patience: clean adapters over the legacy components, or port each?
2. Pooling: stays MonoBehaviour (fine as adapter) or clean adapter? (Pooling is inherently Unity — likely stays, but decide.)
3. Bouncer suppression (HasActiveBouncer): clean-side state (RivalShop aggregate has bouncer?) or legacy flag?
4. Spawn interval/timing: clean use case drives spawn (needs a tick driver) or legacy coroutine stays until 17?

## Answer

<!-- resolution recorded here -->