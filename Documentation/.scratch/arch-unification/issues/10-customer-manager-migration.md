# 10 — CustomerManager migration: spawn/pool/routing without singleton

Type: grilling
Status: resolved (executed 2026-12-11 — 17 step 8; checklist below verified complete, play-mode smoke passed)
Blocked by: 02
Assignee: Claude (2026-12-09)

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

### Round 1 (2026-12-09, grilling — frontier)

❓ **Q1** — **CustomerManager stays, singleton dies**: 07/08 pattern — CustomerManager stays a legacy MonoBehaviour (spawn coroutine, pooling, routing, patience config all stay), `.Instance` removed, GCR-resolved instead. Its 4 external refs (CustomerStates :111/:146/:122/:157 — despawn point + ReturnToPool) and its own 2 economy reads (:98 spawn interval, :194 request gen — rep-level reads riding 10 per Q38) rewire now. No service layer, no port: this is a manager, not a registry. CustomerManager.cs stays (NOT quarantined).

➡️ Yes — 07/08 pattern, keep class, kill singleton.

---

❓ **Q2** — **Phase trigger → bus (02)**: `Start()` + `HandlePhaseChanged` subscribe `PhaseManager.OnPhaseChanged` static (dies with 05). Swap: CustomerManager subscribes `PhaseChangedDomainEvent` on the bus — spawn coroutine starts on Open, stops otherwise. `DayCycleStateCache` (05) unnecessary for spawn — direct bus event suffices.

➡️ Yes — bus subscribe, no cache.

---

❓ **Q3** — **Spawn cap → clean aggregate**: legacy `maxConcurrentCustomers = 5` (serialized) vs clean `DayCycle.STORE_CUSTOMER_CAP = 4` (GDD Section 6 hard cap, SpawnCustomerUseCase already enforces via `ICustomerRepository.ActiveCount`). GDD wins → cap = 4. Two options:
  - (a) legacy coroutine keeps its own counter (m_activeCount, pool-coupled); cap check stays Unity-side.
  - (b) legacy coroutine calls `SpawnCustomerUseCase` per spawn — clean repo tracks active customers, cap enforced there; pool stays legacy (Unity-side Instantiate/pooling), clean `Customer` aggregate is test-harness-only.
  
  Recommendation: (a) — counter already exists, pool-coupled, zero cross-asmdef churn; hard cap value 4 set on the serialized field. `SpawnCustomerUseCase` stays test-scene-only (04 territory), no GCR wiring.

➡️ (a) — legacy counter, cap field = 4 (GDD).

### Round 2 (2026-12-09, grilling — frontier)

❓ **Q4** — **Customer subsystem stays legacy-side (14/11 territory)**: CustomerVisuals / FSM (CustomerStates + CustomerStateMachine) / CustomerNavigator / CustomerPatience (MonoBehaviour) stay legacy — they're the visual layer. Clean `Customer` aggregate (7-state FSM, `CustomerPatience` value object) + `CustomerGenerator` stay test-scene-only (proven by the 4 use cases in GCR). Only wiring change in 10: CustomerStates' 4 CustomerManager refs (despawn point + ReturnToPool) rewire to the GCR-resolved manager. No bridge, no clean adapter for these.

➡️ Yes — subsystem stays, 4 refs rewire, clean side test-harness-only.

---

❓ **Q5** — **CustomerRequestGenerator → CatalogRegistry (09 catalog)**: 11 EconomyManager refs (9 catalog reads :20/:28/:35 + 2 price reads :213/:236). Static class, legacy-side, stays (Unity-side generator). Rewire: `GetItemsByCategory` reads → clean `CatalogRegistry` (SO-backed, 09) with legacy category → clean ItemCategory mapping; `EstimateSalePrice` → PricingRepository via GCR. `CustomerRequest` struct stays legacy. Rep-level input (from manager :194) stays a parameter.

➡️ Yes — generator stays, catalog reads → CatalogRegistry, price reads → PricingRepository.

---

❓ **Q6** — **Grace window → 05 DayCycleStateCache**: `CustomerWorkflowController:298-300` `PhaseManager.Instance` guard (05: inert until 10) + own `CLOSING_GRACE_WINDOW_SECONDS` constant. 10 rewires the monitor to the 05 `DayCycleStateCache` (Open + timer → 60s grace → accelerate patience for WaitingForGlasses). The own constant stays (cache has no grace-length knob; 05 didn't add one).

➡️ Yes — monitor reads DayCycleStateCache, constant stays.

---

❓ **Q7** — **Bouncer flag → dead**: legacy `CustomerManager.hasActiveBouncer` serialized + setter never called (zero writers — rival deploy path doesn't touch it). Clean `RivalShop.Attacks.HasRivalBouncer` + `RivalIntelTabPresenter` already own bouncer state; bouncer spawn-suppression (interval ×2) is content the GDD Section 8 rival flow doesn't wire. Flag + property die; suppression stays unwired.

➡️ Yes — flag dies, no wiring.

---

Answer 4-7. Next: GCR wiring specifics + FSM state XP sites (angry walkout -15, repair fail -5) for the economy-mutation rule.

### Round 3 (2026-12-09, grilling — frontier)

❓ **Q8** — **XP sites → 09 pattern**: all three legacy XP sites confirmed — `CustomerStates:144` (ExitAngryState -15), `CustomerWorkflowController:269` (failed repair -5), `:325` (HandlePatienceDepleted -15; live via FSM :73/:182 + SnellenTestMinigameState:58). None use clean `RecordAngryWalkout`/`RecordRepairJob`. 09's rule already settled these: angry walkout → `ReputationEngine.RecordAngryWalkout` (-15, GDD Section 3/6); repair fail → `ExecuteRepairMinigameUseCase` RecordRepairJob false path (owns its XP — own penalty dies); patience walkout → generic `AddXP(-15, "angry_walkout")`. 10 rewires the 3 sites to repo-resolved engine calls; constants (-15/-5) stay.

➡️ Yes — 09 pattern, engine ops, constants stay.

---

❓ **Q9** — **GCR wiring specifics**: `GameCompositionRoot` exposes CustomerManager as a scene-set field (main-scene component, GCR resolves it at Initialize — 07/08 pattern). Consumer access via `GameCompositionRoot.Instance.CustomerManager`. No new GCR logic (spawn coroutine self-drives off bus events). CustomerManager's own GCR reference used for its PricingRepository/StationQueryService/InventoryService reads (Q5 + 08).

➡️ Yes — scene-set field + GCR-resolved.

---

Answer 8-9. Next: `m_activeCount`/`ActiveCount` relationship (Q3 follow-up) + any remaining fog.

### Round 4 (2026-12-09, grilling — frontier)

❓ **Q10** — **m_activeCount stays, clean repo untouched (Q3 follow-up)**: `m_activeCount` (manager-private, pool-coupled — ReturnToPool decrements) is the source of truth for the Unity-side cap check (Q3a). `ICustomerRepository.ActiveCount` stays for the clean use cases + TestScene harness only; no repo write on Unity-side spawns (they don't create clean Customer aggregates — pool reuses GameObjects). `m_activeCount` renamed `ActiveCount` (public) for CustomerStates reads? No — states don't read it; keep private.

➡️ Yes — private counter stays, clean repo untouched.

---

❓ **Q11** — **Fog check — remaining**: (1) CustomerFSMInspector/CustomerDeskInspector editor refs ride 16 (no 10 edit). (2) `PlacedFurniture:16` CustomerManager mention = comment-only TODO (rides 15, no action). (3) CustomerManager.cs NOT quarantined — it's the surviving spawn orchestrator. (4) StationQueryService (07) already rewired CustomerManager's GetAvailableDesk — 10 does NOT re-touch it (07 decision 3).

➡️ Yes — no extra 10 work; fog closed.

---

Answer 10-11. Then record resolution (Q1-Q11).

## Resolution (2026-12-09, grilling — user confirmed all, 4 rounds)

Facts verified first: CustomerManager has 4 external `.Instance` refs, all in `CustomerStates` (:111/:146 despawn point, :122/:157 ReturnToPool); `PlacedFurniture:16` mention is comment-only TODO; zero CustomerManager refs in Editor. Own economy reads: :98 (spawn interval, rep-level), :194 (request gen, rep-level) — ride 10 per 09 Q38; :205-206 InventoryManager + GetSalePrice enrich reads (08 rewired inv; pricing via 09 catalog). Spawn trigger: `PhaseManager.OnPhaseChanged` static in Start/HandlePhaseChanged. Clean side: `SpawnCustomerUseCase` (rep via IReputationRepository, cap via ICustomerRepository.ActiveCount = STORE_CUSTOMER_CAP 4) + `CustomerGenerator.GenerateCustomer(repLevel)` — GCR-wired, zero production callers; `InMemoryCustomerRepository` exists (Dictionary, Add/Remove/ActiveCount). Patience: legacy `CustomerPatience` (MonoBehaviour, UnityEvent, decay 2.0) vs clean `CustomerPatience` (domain value object). Bouncer: clean `RivalShop.Attacks.HasRivalBouncer` + `RivalIntelTabPresenter` own state; legacy `hasActiveBouncer` setter never called. Grace: `CustomerWorkflowController:298-300` PhaseManager guard (05 inert) + own `CLOSING_GRACE_WINDOW_SECONDS = 60`. XP sites: `CustomerStates:144` (-15 angry walkout), `Workflow:269` (-5 repair fail), `:325` (-15 patience walkout; live via FSM :73/:182 + SnellenTestMinigameState:58) — all `AddReputationXP`, none use clean ops.

### Decisions

1. **CustomerManager stays, singleton dies** (07/08 pattern). Legacy MonoBehaviour (spawn coroutine, pooling, routing, patience config all stay); `.Instance` removed, GCR-resolved. CustomerManager.cs stays — NOT quarantined (surviving spawn orchestrator). No service layer, no port.
2. **Phase trigger → bus (02).** Start + HandlePhaseChanged subscribe `PhaseChangedDomainEvent` on the bus — spawn coroutine starts on Open, stops otherwise. `DayCycleStateCache` unnecessary for spawn — direct bus event suffices.
3. **Spawn cap = 4 (GDD hard cap).** `maxConcurrentCustomers` serialized field value 5 → 4 (`DayCycle.STORE_CUSTOMER_CAP`). Legacy coroutine keeps its own `m_activeCount` (private, pool-coupled — ReturnToPool decrements); cap check Unity-side. `SpawnCustomerUseCase` stays test-scene-only (04 territory), no GCR wiring; `ICustomerRepository.ActiveCount` untouched.
4. **Customer subsystem stays legacy-side** (14/11 territory): CustomerVisuals / FSM / CustomerNavigator / CustomerPatience (MonoBehaviour) stay; clean `Customer` aggregate + `CustomerGenerator` stay test-scene-only. Only 10 change: CustomerStates' 4 CustomerManager refs rewire to the GCR-resolved manager.
5. **CustomerRequestGenerator → CatalogRegistry** (09): stays legacy-side static. 9 catalog reads → clean `CatalogRegistry` (SO-backed) with legacy→clean category mapping; 2 price reads (:213/:236) → `PricingRepository` via GCR. `CustomerRequest` struct stays. Rep-level input stays a parameter.
6. **Grace window → 05 DayCycleStateCache.** `CustomerWorkflowController:298-300` monitor rewires: cache Open + timer → 60s grace → accelerate patience for WaitingForGlasses. `CLOSING_GRACE_WINDOW_SECONDS = 60` own constant stays (cache has no grace-length knob).
7. **Bouncer flag dies.** `CustomerManager.hasActiveBouncer` + property removed — zero writers, rival deploy path never touches it; clean `RivalShop.Attacks.HasRivalBouncer` + RivalIntelTabPresenter already own bouncer state. Spawn-suppression (interval ×2) stays unwired (GDD Section 8 rival flow doesn't wire it).
8. **XP sites → 09 pattern:** `CustomerStates:144` angry walkout → `ReputationEngine.RecordAngryWalkout` (-15); `Workflow:269` repair fail → `ExecuteRepairMinigameUseCase` RecordRepairJob false path owns XP (own penalty dies); `Workflow:325` patience walkout → `AddXP(-15, "angry_walkout")`. Constants (-15/-5) stay. All via repo-resolved engine (GCR).
9. **GCR wiring:** CustomerManager exposed as scene-set field on GCR (main-scene component, resolved at Initialize — 07/08 pattern); consumers via `GameCompositionRoot.Instance.CustomerManager`. No new GCR logic — spawn coroutine self-drives off bus events. CustomerManager's own GCR reference for PricingRepository/StationQueryService/InventoryService reads.

### 10 checklist (execution order)

1. `CustomerManager`: `.Instance` → GCR-resolved; subscribe `PhaseChangedDomainEvent` (bus) for spawn start/stop; remove `PhaseManager` static event usage.
2. `maxConcurrentCustomers` field value 5 → 4 (GDD STORE_CUSTOMER_CAP). Remove `hasActiveBouncer` field + property + interval ×2 suppression.
3. `:98/:194` rep reads → `IReputationRepository` via GCR (rep level from clean engine).
4. `CustomerRequestGenerator`: catalog reads → `CatalogRegistry` (09, legacy→clean category mapping); price reads → `PricingRepository` via GCR.
5. `CustomerWorkflowController`: grace monitor reads `DayCycleStateCache` (05); :269/:325 XP → clean engine ops per Q8; :298-300 PhaseManager guard removed.
6. `CustomerStates`: 4 refs (:111/:146 despawn, :122/:157 ReturnToPool) → GCR-resolved manager; :144 AddReputationXP → RecordAngryWalkout.
7. Ride-along (no 10 edit): editor tools ride 16; StationQueryService rewire done in 07; PlacedFurniture TODO rides 15.
8. Verify: dotnet build clean; TestScenes pass; main scene opens, customers spawn on Open phase, walk to desks, exit satisfied/angry, pool reuse works.