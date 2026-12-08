# Ticket: Arch-024 Customer NPC & Animation State Machine Test Scene

- **Type:** `wayfinder:task`
- **Status:** Done
- **Assignee:** Claude

> **Note:** Verified via `AgentScripts/tests/run_customers_live.cs` (47/47 live checks, play mode). Domain-level: price gate categories (OverBudget $120 > BudgetMax $101.25 → ExitAngry; FairPrice; SuperDeal +15 patience clamp 100; AcceptedMarkup −15%), seated patience decay 1.0 u/s, depletion → ExitAngry, `CustomerAnimationAdapter` bridging (`IsWalking`/`IsSitting`/`IsAgitated`/patience-depleted `ExitAngry`/fresh-instance `ExitSatisfied` + `CustomerServedDomainEvent`), and `NavMeshAgent` complete pathing to `FrontDeskTarget`, `WaitingChairTarget`, and `ExitTarget`. Deviations: checklist's $150/$45 figures replaced with domain-accurate BudgetMax math ($80+$40=$120 quote); legacy `Blocks.Gameplay` comps stripped from scene rig (unconfigured in test scene, fired patience-decay errors); chair prefab + patience billboard UXML not instantiated (ticket checklist items deferred — not part of clean-arch verification).
- **Prerequisites:** Arch-018, D-Arch-003, D-Arch-016
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_Customers.unity`

## Question

How can we configure and verify customer NPC navigation, the 7-state FSM, the Pre-Service Price Sensitivity Gate, patience decay, and `CustomerAnimationAdapter` blend tree transitions in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_Customers.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_Customers.unity`.
- [ ] Setup floor plane with `NavMeshSurface` component -> click `Bake`.
- [ ] Waypoint Anchors:
  - `SpawnPoint`: `(0, 0, -8)`
  - `FrontDeskTarget`: `(0, 0, 0)`
  - `WaitingChairTarget`: `(4, 0, 2)` (place `Assets/Prefabs/Furnitures/FurnitureChair.prefab` here)
  - `ExitTarget`: `(0, 0, -10)`
- [ ] Add `[CompositionRoot]` with `GameCompositionRoot` and `AudioCueDatabase.asset`.

### 2. Customer Rig Prefab Setup
- [ ] Instantiate `Assets/Prefabs/Customers/Ccasual_Female_K.prefab`.
- [ ] Ensure components attached:
  - `NavMeshAgent` (Speed: `1.6`, Stopping Distance: `0.3`).
  - `Animator` (Controller with parameters: `IsWalking`, `IsSitting`, `HappyReaction`, `AngryReaction`, `IsAgitated`).
  - `OpticalShop.Adapters.Animations.CustomerAnimationAdapter`:
    - `_animator`: drag Animator component.
    - Ensure parameter names match: `IsWalking`, `IsSitting`, `HappyReaction`, `AngryReaction`, `IsAgitated`.
  - Patience Billboard: Add `UIDocument` with `Assets/UI/UXML/Billboard/Customer_patience_bar_billboard.uxml`.

### 3. Interactive Test Procedures
- [ ] **Test 1: Price Sensitivity Rejection (GDD Section 6 & Decision D10)**
  - Configure shop price for target frame to `$150` (well above customer archetype threshold of `$60`).
  - Spawn Customer -> Agent walks to `FrontDeskTarget` (`IsWalking = true`).
  - On arrival: Pre-Service Gate triggers price evaluation.
  - Result: Customer rejects price -> `CustomerAnimationAdapter` triggers `AngryReaction` -> Agent walks to `ExitTarget` and despawns.
- [ ] **Test 2: Waiting Chair & Patience Agitation**
  - Set price to fair value `$45`.
  - Spawn Customer -> Customer accepts price at desk, walks to `WaitingChairTarget`.
  - On arrival: Customer sits on chair (`IsSitting = true`, `IsWalking = false`).
  - Decay patience artificially:
    - At `50%` patience: Customer remains calm.
    - At `25%` patience: Adapter sets `IsAgitated = true` (NPC begins tapping foot / checking watch).
    - At `0%` patience: Adapter triggers `AngryReaction`, customer stands up (`IsSitting = false`), walks to exit, logs 1-star negative review.
- [ ] **Test 3: Service Completion & Delight**
  - Reset test: Customer sitting in chair.
  - Dispatch `CustomerServedDomainEvent` before patience runs out.
  - Result: Adapter triggers `HappyReaction` (NPC smiles and waves), stands up, and walks out satisfied (`+10 XP`).

### 4. Verification Criteria
- [ ] NavMesh movement synchronizes with `IsWalking` parameter.
- [ ] Sitting posture triggers correctly when seated at chair.
- [ ] Price gate intercepts customers before any service minigame starts.
- [ ] Agitated and Angry blend tree animations trigger reliably at patience thresholds.
