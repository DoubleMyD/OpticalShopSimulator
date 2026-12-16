# WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: none
- Blocks: [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](WF-004-core-loop-and-station-mechanics-fidelity.md), [WF-006 — Establish deterministic random streams and controllable simulation time](WF-006-determinism-and-controllable-time-randomness.md), [WF-009 — Sequence missing MVP subsystems and main-scene cutover](WF-009-missing-mvp-subsystems-scoping-and-cutover.md)

## Question
How should the project unify its two parallel gameplay implementations—the pure C# `OpticalShop.Domain`/`Application`/`Adapters` layer (with its `*StationBridge` classes and `GameCompositionRoot`) and the `Assembly-CSharp` `Blocks.Gameplay.*` MonoBehaviours wired in `Assets/Scenes/OpticalShop.unity`—without triggering a risky rewrite?

## Context
- `Assets/Scenes/OpticalShop.unity` currently wires `Assembly-CSharp` gameplay scripts: `CustomerManager`, `CustomerDeskStation`, `SnellenTestStation`, `LensCutterStation`, `RepairWorkbenchStation`, `ShopPCStation`, `DoorSignStation`, `OfficeBedStation`, and `DeliverySpawner`, alongside `GameCompositionRoot`, `DayCycleStateCache`, and `FpsHudViewAdapter` from `OpticalShop.Adapters`.
- `OpticalShop.Domain` and `OpticalShop.Adapters` contain a separate set of session/entity classes (`OpticalShop.Domain.Customers.Customer`, `CustomerGenerator`, `SnellenExamSession`, `LensCutterSession`, `RepairBenchSession`, `CashRegisterSession`, and `*StationBridge` / `*TestDriver` components) that are not wired into `OpticalShop.unity`.
- `GameCompositionRoot` (`Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`) currently relies on `System.Type.GetType("..., Assembly-CSharp")` reflection and `object` properties (`StationQuery`, `StationCatalog`, `CustomerManager`) because `OpticalShop.Adapters` cannot reference `Assembly-CSharp`.
- Duplicate/divergent state machines and services exist across assemblies:
  - `OpticalShop.Domain.Customers.Customer` vs `Blocks.Gameplay.Customers.CustomerStateMachine` + `CustomerWorkflowController`.
  - `OpticalShop.Domain.Stations.Cutter.LensCutterSession` vs `Blocks.Gameplay.Stations.LensCutter.LensCutterSession`.
  - `OpticalShop.Domain.Stations.Repair.RepairBenchSession` vs `Blocks.Gameplay.Stations.RepairWorkbench.RepairWorkbenchSession`.
  - `OpticalShop.Domain.Stations.Snellen.SnellenExamSession` vs `Blocks.Gameplay.Stations.SnellenTest.SnellenTestSession` + `SnellenTestStepRunner`.
  - `OpticalShop.Adapters.Inventory.PhysicalStockAdapter` vs `Blocks.Gameplay.Inventory.DeliverySpawner` + `ShelfInteractable`.
- `ProjectSettings/EditorBuildSettings.asset` currently has `Assets/Scenes/TestScenes/TestScene_Customers.unity` enabled (`enabled: 1`) and `Assets/Scenes/OpticalShop.unity` disabled (`enabled: 0`).

Decision options to evaluate with the user:
1. Incremental adapter delegation (strangler pattern): keep existing scene `MonoBehaviour` components (`SnellenTestStation`, `LensCutterStation`, `RepairWorkbenchStation`, `CustomerDeskStation`, `CustomerManager`) as thin Unity presentation/lifecycle wrappers that delegate rules to pure C# `Domain`/`Application` classes, and retire or move assembly definitions so `Assembly-CSharp` bridges without reflection.
2. Promote `StationBridgeBase<T>` bridges to replace legacy station `MonoBehaviour` components in `OpticalShop.unity`.
3. Define assembly boundary adjustments (e.g., an `OpticalShop.Gameplay` asmdef or keeping `Assembly-CSharp` as the presentation root) so compile-time dependencies replace reflection.

## Resolution
**Approved Architecture Unification Strategy (2026-12-13):**
1. **Incremental Strangler Delegation:** Keep the existing scene `MonoBehaviour` components in `Assets/Scenes/OpticalShop.unity` (`SnellenTestStation`, `LensCutterStation`, `RepairWorkbenchStation`, `CustomerDeskStation`, `CustomerManager`, `CustomerStateMachine`) as thin Unity presentation/lifecycle wrappers that delegate gameplay rules, state transitions, and payouts to pure C# `OpticalShop.Domain` and `OpticalShop.Application` classes (aligned with Master GDD v5.1). Retire the unused `*StationBridge` and `*TestDriver` duplicates incrementally as each station is cut over.
2. **Compile-Time Typed Composition Root (Zero Reflection):** Eliminate `System.Type.GetType("..., Assembly-CSharp")` reflection and `object` casts in `GameCompositionRoot` (and `FpsHudViewAdapter`) by giving the Composition Root compile-time typed access to both `OpticalShop.Adapters` and runtime gameplay (e.g., moving runtime gameplay into an `OpticalShop.Gameplay.asmdef` or placing the Composition Root assembly above `Adapters` + `Gameplay`), while preserving `noEngineReferences: true` on `OpticalShop.Domain` and `OpticalShop.Application`.
3. **Primary Scene & Build Target:** Set `Assets/Scenes/OpticalShop.unity` as the primary enabled scene in `ProjectSettings/EditorBuildSettings.asset`, keeping `Assets/Scenes/TestScenes/*.unity` strictly as development/PlayMode-test harnesses.

**Rationale:** Preserves working Unity scene wiring and prefab references in `OpticalShop.unity`, avoids high-risk scene component replacement, removes fragile runtime reflection, and enables fast EditMode testing of all gameplay rules in pure C#.

## Evidence
- `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`
- `Assets/Scripts/Runtime/Adapters/OpticalShop.Adapters.asmdef`
- `Assets/Scripts/Runtime/Domain/OpticalShop.Domain.asmdef`
- `Assets/Scripts/Runtime/Application/OpticalShop.Application.asmdef`
- `Assets/Scenes/OpticalShop.unity`
- `ProjectSettings/EditorBuildSettings.asset`
- `docs/roadmap/BASELINE_AUDIT.md`
