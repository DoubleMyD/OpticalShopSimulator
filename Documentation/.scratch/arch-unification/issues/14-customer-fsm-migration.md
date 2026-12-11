# 14 — Customer FSM migration: states → domain events

Type: grilling
Status: resolved + implemented (17 step 12, commit b22eae8)
Blocked by: 10, 11
Assignee: Claude (2026-12-10)

## Question

Legacy FSM (Customers/FSM: CustomerStateMachine + 6 states incl. SnellenTestMinigameState, QueueAtLobbyChairState, WaitingForGlassesState) + Workflow controller (CustomerWorkflowController: lifecycle stages, station assignment, desk reservation) + NPCDispatchHandler + Patience (CustomerPatience, decay rate 2.0/s).

Clean side: `CustomerStateId` enum + `TransitionCustomerStateUseCase` + Customer aggregate with domain events (CustomerStateChangedDomainEvent, CustomerPatienceDepletedDomainEvent, CustomerServedDomainEvent).

Decide:
1. FSM states → domain events mapping: which FSM transitions become TransitionCustomerStateUseCase calls, which stay visual (animation-driven)?
2. Who drives transitions: legacy FSM code, or clean use cases with FSM as subscriber? (Likely clean drives, FSM adapts — decide.)
3. Patience: clean CustomerPatience aggregate + TickCustomerPatienceUseCase exist — legacy Patience/ decay stays or migrates?
4. NPCDispatchHandler: station routing (depends on 07) — migrate with 07 or here?

## Answer

### Resolution (2026-12-10, grilling — user confirmed all, 3 rounds)

Facts verified first (explore agents, 2026-12-10): legacy FSM = `Runtime/Customers/FSM/` — `CustomerStateMachine` (dict Type→state, `TransitionTo<T>` :84-97) + `CustomerStates.cs` (Spawn/NavigateToStation/WaitAtStation/ExitSatisfied/ExitAngry) + `QueueAtLobbyChairState.cs` (Join/SeatedQueue/StandingQueue + 3 inspector aliases) + `WaitingForGlassesState` + `SnellenTest/SnellenTestMinigameState.cs` (Base/Snellen/Repair + 1 alias). Driven by FSM states, `CustomerWorkflowController` (lifecycle stages, dispatch, grace coroutine :295-314, XP :269/:325), dialogue ExecuteChoice, `CustomerDeskStation.ProcessCheckIn`, `CustomerManager.RouteCustomerToDesk`. Patience: `CustomerPatience` MonoBehaviour (decay 2.0, posture/graffiti/bouncer/closing multipliers via `PatienceDecayCalculator`), depletion → `OnPatienceDepleted` UnityEvent → FSM :73. `NPCDispatchHandler` already rewired onto StationQueryService (07). Clean side: `CustomerStateId` (8 states) + aggregate + `CustomerStateChangedDomainEvent`/`PatienceDepleted`/`Served`; `TransitionCustomerStateUseCase`/`TickCustomerPatienceUseCase`/`SpawnCustomerUseCase`/`EvaluateCustomerPriceUseCase` all GCR-wired but **zero callers** (test-harness-only); only subscriber = `CustomerAnimationAdapter` (also unwired — no `BindCustomer` caller). `CustomerServedDomainEvent` published by nobody. **Bug: patience depletion fires −15 XP twice** (workflow:325 then ExitAngryState:144).

### Decisions

1. **FSM states mirror 1:1 onto domain events (publish side).** FSM publishes `CustomerStateChangedDomainEvent` per transition (state map: Spawned, LobbyQueuing=JoinQueueState, AtFrontDesk=SeatedQueueState, AtSnellenExam=SnellenTestMinigameState, WaitingForGlasses, AtCheckoutRegister=?, ExitSatisfied=ExitSatisfiedState, ExitAngry=ExitAngryState); `ExitSatisfied` → `CustomerServedDomainEvent`; patience depletion → `CustomerPatienceDepletedDomainEvent` (FSM :73 path). Clean aggregate stays test-scene-only (10 Q4).
2. **Legacy FSM stays the driver.** States/workflow/dialogue/desk keep calling `TransitionTo`; clean use cases stay test-scene-only until the clean stack goes live (10 Q4 precedent). FSM adapts — publishes domain events as side-effect.
3. **Patience: legacy MonoBehaviour stays.** Clean `CustomerPatience` VO + `TickCustomerPatienceUseCase` stay test-scene-only. Legacy depletion fires the domain event on the bus so the clean side can observe. No VO adoption, no tick migration.
4. **NPCDispatchHandler: nothing in 14.** 07 already rewired it onto StationQueryService; rest is FSM plumbing (10 Q4). No clean port, no migration.
5. **XP double-charge fixed.** `CustomerWorkflowController:325` keeps −15 (`AddXP(-15, "angry_walkout")` per 10 Q8); `CustomerStates.cs:144` state-side penalty dies — ExitAngryState becomes plain transition, no XP.
6. **CustomerAnimationAdapter wired in 14.** Scene-set field / GCR-exposed; `BindCustomer` called from FSM spawn (per-customer). Adapter becomes first live subscriber of the new domain events — no new code inside the adapter itself.
7. **State aliases stay until 16.** 4 inspector-backward-compat aliases (`QueueState`, `QueueAtLobbyChairState`, `QueueAtStationState`, `WaitMinigameEndState`) untouched in 14; CustomerFSMInspector may reference them — 16 decides. `CustomerState`/`StationCustomerState` bases are live, untouched.
8. **GDD gate: no gap in FSM territory.** Spawn routing, queue seated/standing, exam→crafting→wait chain, minigames, patience multipliers, closing grace, exit states all implemented. GDD-side gaps (D9 stock gate, early-close prompt) already fog in 11/13 — not 14's work.
9. **Quarantine: none.** All FSM files live; no new clean classes, no ports, no quarantines.

### 14 checklist (execution order)

1. FSM publishes `CustomerStateChangedDomainEvent` on every `TransitionTo<T>` (CustomerStateMachine.cs:84-97 hook) — state map per D1; `ExitSatisfied` → `CustomerServedDomainEvent`.
2. Patience depletion → `CustomerPatienceDepletedDomainEvent` on bus (FSM :73 `OnPatienceDepleted` path).
3. XP fix: delete `CustomerStates.cs:144` `AddReputationXP(-15)`; workflow:325 keeps `AddXP(-15, "angry_walkout")` (10 Q8).
4. Wire `CustomerAnimationAdapter` in scene (GCR-exposed), `BindCustomer` on FSM spawn.
5. Verify: dotnet build clean; TestScenes unaffected (clean use cases still zero-caller); main scene: customer spawn → queue → exam → craft → wait → exit, animation adapter reacts to state changes.