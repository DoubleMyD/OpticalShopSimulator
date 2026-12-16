# WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: none
- Blocks: none

## Question
What automated test assembly architecture (Domain/Application EditMode tests vs Adapter/Integration EditMode tests vs PlayMode scene tests), static-state isolation rules, and local/CI execution workflow should be adopted so all core systems and regressions can be verified automatically?

## Context
- Currently there is only one Unity Test Framework assembly: `Assets/Tests/OpticalShop.Tests.asmdef` (Editor-only, `noEngineReferences: true`, referencing `OpticalShop.Domain` and `OpticalShop.Application`, containing 24 NUnit `[Test]` methods across 6 files).
- There are **zero** automated tests covering:
  - `OpticalShop.Adapters` (`JsonSerializerAdapter`, `LocalLowSaveStorageAdapter`, `InventoryService`, `GameCompositionRoot`, `UnityDomainEventBus`, `*StationBridge`, UI adapters/presenters beyond manual scenes).
  - `Assembly-CSharp` runtime gameplay (`CustomerManager`, `CustomerStateMachine`, `CustomerWorkflowController`, `SnellenTestStation`, `LensCutterStation`, `RepairWorkbenchStation`, `CustomerDeskStation`, `DeskTransactionManager`, `DoorSignStation`, `OfficeBedStation`).
  - PlayMode scene integration (`Assets/Scenes/OpticalShop.unity` or `Assets/Scenes/TestScenes/*.unity` — note that `TestRunner` PlayMode assembly does not exist yet, and `Assets/Scenes/TestScenes/*.unity` currently rely on manual `*TestDriver` / `*TestRunner` MonoBehaviours).
- Several existing EditMode tests assert outdated GDD v3.0 / broken rules (e.g., `TestInitialBalance` expects `$150`, `TestRepairBenchSingleAttemptRule` enforces 1 attempt, `TestRivalInitialVitalityAndStates` uses `"Luce & Visione"`, `TestWorkbenchSafetyTriggeredOnSave` mocks `IJsonSerializerPort` with a stub string).
- During this audit, running `unity test . --mode EditMode` failed with exit code 6 (`COMMAND_FAILED`) because the project is open in a running Unity Editor (`PID 31996`) without an active `com.unity.pipeline` CLI instance (`unity status` returned `STATUS_NO_INSTANCES`).

Decision items to resolve with the user:
1. Whether to add an `OpticalShop.Adapters.Tests` EditMode assembly (with UnityEngine references) to test persistence, serialization, and presenters, plus an `OpticalShop.PlayMode.Tests` assembly for scene/lifecycle smoke tests.
2. How `TestScene_*.unity` and `OpticalShop.unity` should be governed in `ProjectSettings/EditorBuildSettings.asset` and PlayMode test harnesses.
3. Local test execution workflow (Unity Editor Test Runner vs closing Editor for `unity test` CLI / enabling `com.unity.pipeline` for live Editor control) and whether CI runner configuration is desired now or deferred.

## Resolution
**Approved Test Assembly Architecture & Execution Workflow (2026-12-16):**
1. **Three-Tier Test Assembly Layout:**
   - **`OpticalShop.Tests` (EditMode, `noEngineReferences: true`):** Fast pure C# NUnit tests for `OpticalShop.Domain` and `OpticalShop.Application` rules, invariants, and deterministic multi-day balance simulations (`Given_Condition_When_Action_Then_ExpectedResult`).
   - **`OpticalShop.Adapters.Tests` (EditMode, Editor-only, `noEngineReferences: false`):** Unity-backed EditMode tests covering `JsonSerializerAdapter` real DTO round-trips, `LocalLowSaveStorageAdapter` temp-directory `.tmp`/`.bak` atomic recovery, `SItemCatalog` ScriptableObject validation against GDD invariants, and UI presenter/adapter contracts.
   - **`OpticalShop.PlayMode.Tests` (PlayMode):** Runtime integration tests for scene composition, `GameCompositionRoot` typed wiring, station/customer queue lifecycle, and day-phase/bed save smoke flows.
2. **Build Settings & TestScene Governance:** Keep `ProjectSettings/EditorBuildSettings.asset` restricted to production scene(s) (`Assets/Scenes/OpticalShop.unity` enabled per [WF-001](WF-001-dual-architecture-unification-strategy.md)). Load `Assets/Scenes/TestScenes/*.unity` in PlayMode via `EditorSceneManager.LoadSceneInPlayMode` (or lightweight programmatic fixtures) without shipping test scenes in player builds, and retire manual `*TestDriver` / `*TestRunner` MonoBehaviours as automated PlayMode tests replace them.
3. **Local-First Verification & Deferred Cloud CI:** Verify changes locally by running EditMode and targeted PlayMode suites via the Unity Editor Test Runner / live `com.unity.pipeline` connection (or `unity test` CLI when the Editor is closed). Defer cloud CI pipeline setup (GitHub Actions / runner licensing) out of this stabilization effort until license and runner hosting are chosen.

**Rationale:** Preserves sub-second pure C# Domain/simulation test feedback (`noEngineReferences: true`), closes the adapter/serializer and PlayMode blind spots identified in the baseline audit, keeps player build settings clean, and avoids premature CI runner/licensing complexity.

## Evidence
- `Assets/Tests/OpticalShop.Tests.asmdef`
- `Assets/Tests/**/*.cs` (24 `[Test]` methods)
- `ProjectSettings/EditorBuildSettings.asset`
- `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md` ("Test strategy", "CI and builds")
- `docs/roadmap/TEST_MATRIX.md`
