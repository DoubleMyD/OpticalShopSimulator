# WF-006 — Establish deterministic random streams and controllable simulation time

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](WF-001-dual-architecture-unification-strategy.md)
- Blocks: none

## Question
How should randomness (`IRandomProvider` and seeded streams) and time/frame-rate control be standardized across Domain rules, Application use cases, and Unity adapters so automated tests and multi-day simulations are strictly deterministic?

## Context
- `OpticalShop.Application.Ports.IRandomProvider` exists and is injected into `ExecuteNightSabotageUseCase` and `ProcessOvernightRivalTurnUseCase`, with `DefaultRandomProvider` in `GameCompositionRoot`.
- However, multiple gameplay-critical classes bypass `IRandomProvider` and create unseeded static or Unity global RNG state:
  - `OpticalShop.Domain.Customers.CustomerGenerator` (`private static readonly Random _random = new Random();`)
  - `OpticalShop.Domain.Stations.Cutter.LensCutterSession` (`private static readonly Random _random = new Random();`)
  - `Blocks.Gameplay.Customers.CustomerRequestGenerator` (`UnityEngine.Random.value`, `UnityEngine.Random.Range`)
  - `Blocks.Gameplay.Stations.SnellenTestStation` (`UnityEngine.Random.Range` fallback)
  - `Blocks.Gameplay.Stations.LensCutter.LensCutterSession` (`UnityEngine.Random.value`)
  - `Blocks.Gameplay.Stations.RepairWorkbench.RepairWorkbenchStation` / `RepairWorkbenchSession` (`UnityEngine.Random.Range`)
  - `OpticalShop.Adapters.Inventory.PhysicalStockAdapter` & `Blocks.Gameplay.Inventory.DeliverySpawner` (`UnityEngine.Random.Range`)
- Time dependencies:
  - `CustomerPatience` (MonoBehaviour), `LensCutterSession` (MonoBehaviour), `RepairWorkbenchSession` (MonoBehaviour), and `GameCompositionRoot.Update` read `Time.deltaTime` directly, while `CustomerManager`, `CustomerWorkflowController`, and `CustomerDeskStation` rely on `WaitForSeconds` coroutines (making headless/EditMode simulation impossible and PlayMode tests fragile/slow).
  - `GameCompositionRoot.InitializeCompositionRoot()` (line 162) hardcodes `UnityEngine.Application.targetFrameRate = 10;`, capping runtime framerate at 10 FPS.
- `CatalogRegistry` (`Assets/Scripts/Runtime/Domain/Economy/CatalogRegistry.cs`) holds mutable static `_itemsById` state mutated at runtime by `GameCompositionRoot`, creating cross-test contamination risks if EditMode tests invoke `CatalogRegistry.Populate`.

## Resolution
**Approved Determinism, Time Control & Static-State Isolation Strategy (2026-12-16):**
1. **Domain-Scoped `IRandomProvider`:** Move `IRandomProvider` (and `DefaultRandomProvider(int? seed)`) into `OpticalShop.Domain.Common` so pure C# `Domain` services/sessions (`CustomerGenerator`, `LensCutterSession`, `CashRegisterSession`, etc.) and `Application` use cases inject a single seeded provider without static `new System.Random()` or `UnityEngine.Random` in gameplay rules. Expose an optional debug/simulation seed on `GameCompositionRoot`; restrict `UnityEngine.Random` strictly to non-gameplay cosmetic presentation (e.g., delivery-box spawn jitter and audio pitch variation).
2. **Explicit `Tick(float deltaTime)` Simulation Time & Frame-Rate Fix:** Drive all gameplay timers—daily roster spawn schedule (`t_i` in `[0, 450s]`), customer patience decay, closing grace countdown, and cutter progress/stress—via explicit `Tick(float deltaTime)` methods in `Domain`/`Application` (fed by `Time.deltaTime` at thin `MonoBehaviour` adapter edges), replacing gameplay `WaitForSeconds` coroutines in `CustomerManager` and `CustomerWorkflowController`. Remove the hardcoded `UnityEngine.Application.targetFrameRate = 10;` from `GameCompositionRoot.InitializeCompositionRoot()`.
3. **Static-State Isolation:** Provide an instance-backed `ICatalogProvider` (with a deterministic `CatalogRegistry.ResetToDefaults()` helper for transitional EditMode tests) so catalog population cannot leak across tests, and retire static `SnellenTestSession.Active`, `LensCutterSession.Active`, `RepairWorkbenchSession.Active` singletons and static events into instance-scoped station sessions during the [WF-001](WF-001-dual-architecture-unification-strategy.md) / [WF-004](WF-004-core-loop-and-station-mechanics-fidelity.md) station cutovers.

**Rationale:** Enables fast, deterministic, order-independent EditMode unit tests and multi-day balance simulations (including [WF-008](WF-008-level-4-balance-and-catalog-simulation.md)) without wall-clock `WaitForSeconds` delays, eliminates cross-test static contamination, and fixes the 10 FPS runtime cap.

## Evidence
- `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md` ("Determinism")
- `Assets/Scripts/Runtime/Application/Ports/IRandomProvider.cs`
- `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs` (L162, L173)
- `Assets/Scripts/Runtime/Domain/Customers/CustomerGenerator.cs`
- `Assets/Scripts/Runtime/Domain/Stations/Cutter/LensCutterSession.cs`
- `Assets/Scripts/Runtime/Domain/Economy/CatalogRegistry.cs`
- `Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs`
- `Assets/Scripts/Runtime/Customers/Patience/CustomerPatience.cs`
- `Assets/Scripts/Runtime/Customers/Workflow/CustomerWorkflowController.cs`
