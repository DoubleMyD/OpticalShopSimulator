# Implementation Roadmap — Optical Shop Simulator

**Last updated:** 2026-12-16  
**Current branch:** `Clean-Architecture-Unification`  
**Implementation status:** Not Started (Pending User Review & Approval)  
**Authoritative specification:** `docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md` (Master GDD v5.1 + Persona & Consistency Audit Addendum v5.2)  
**Decision baseline:** All 9 Wayfinder tickets (`WF-001` through `WF-009`) resolved and closed in [`docs/wayfinder/MAP.md`](../wayfinder/MAP.md) and [`docs/roadmap/DECISIONS.md`](DECISIONS.md).  
**Core objective:** Progressively deliver a genuinely functional, playable, deterministic, and automatically verified core shop loop in `Assets/Scenes/OpticalShop.unity` via a 3-phase bottom-up cutover, avoiding big-bang rewrites.

---

## 1. Session Execution Protocol (For Independent Future AI Sessions)

Future AI sessions executing this roadmap—even without prior conversation context—must follow this protocol strictly:

1. **Orient before acting:** Read `AGENTS.md`, `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md`, `docs/roadmap/STATUS.md`, `docs/roadmap/TEST_MATRIX.md`, the target `IMP-XXX` task section in this document, its cited Master GDD sections, and its linked Wayfinder ticket(s).
2. **Inspect Git state:** Run `git status` before making changes and preserve all unrelated working tree changes (e.g., `Assets/Resources/Fonts & Materials/Kenney_Future_SDF.asset`, `docs/**`, `.agents/skills/wayfinder/`).
3. **One bounded task per session:** Execute **at most one `IMP-XXX` task per session** (or an explicitly user-authorized slice). Before editing, state the task ID, scope, and intended files.
4. **Preserve clean assembly boundaries:** Keep `Assets/Scripts/Runtime/Domain/OpticalShop.Domain.asmdef`, `Assets/Scripts/Runtime/Application/OpticalShop.Application.asmdef`, and `Assets/Tests/OpticalShop.Tests.asmdef` strictly at `noEngineReferences: true`.
5. **Enforce `unity-cli` vs. raw YAML & `.meta` GUID preservation (`AGENTS.md`, `UNITY_DEVELOPMENT_WORKFLOW.md`):**
   - **Direct text edits allowed ONLY on:** `.cs`, `.asmdef`/`.asmref` (JSON), `.md`, and `.json`.
   - **Never hand-edit raw Unity YAML:** Inspect and modify `.unity` scenes, `.prefab` files, `.asset` ScriptableObjects/databases (`SItemCatalog`, `SGlassesItemDefinition` items, `AudioCueDatabase`, etc.), and `ProjectSettings/*.asset` (`EditorBuildSettings.asset`) exclusively via `unity-cli` (live `com.unity.pipeline` connection or Editor API scripts such as `AssetDatabase` / `EditorSceneManager` / `EditorBuildSettings`).
   - **Preserve `.meta` GUIDs:** Move, rename, or create Unity files/folders via `unity-cli` / `AssetDatabase.MoveAsset` whenever available so `.meta` GUIDs stay intact.
6. **Respect GDD authority:** Never alter Master GDD constants, formulas, or design rules merely to make outdated tests pass (`AGENTS.md`). Where existing tests assert obsolete GDD v3.0 or prototype rules, update those tests to assert Master GDD v5.1/v5.2 rules per the approved Wayfinder decisions.
7. **Pre-flight `unity status`, Editor lock protocol & honest verification:** Always run `unity status` before executing Unity commands, asset edits, compile checks, or tests:
   - **Connected live Editor (`state: ready`):** Drive inspection, scene/asset edits, compile checks, and EditMode/PlayMode tests directly against the connected `com.unity.pipeline` instance.
   - **Editor closed (no lock):** Run `unity test . --mode EditMode` / `PlayMode` in batch mode.
   - **Lock conflict (`STATUS_NO_INSTANCES` + exit code `6` while Editor is open):** Stop immediately—do **not** retry batch commands in a loop and **never** force-kill a running Unity Editor process. Check `unity pipeline list` for Safe Mode if needed, report the exact blocker, and ask the user either to connect/refresh the Pipeline instance in the open Editor or to close the Editor for batch execution.
   - Never claim tests or builds passed unless actually executed after your final edit; if blocked, document exact blockers and manual steps.
8. **Update tracking docs:** Upon completing a task, update `docs/roadmap/STATUS.md` and `docs/roadmap/TEST_MATRIX.md` with observed results, and report all items required by `AGENTS.md` (files inspected/changed, assumptions, unresolved questions, tests run with exact results, tests not run and why, risks, and next step).

---

## 2. Wayfinder Decision Traceability Matrix

| Approved Wayfinder Ticket | Core Decision Summary | Implementing Tasks | Primary Verification Layer |
|---|---|---|---|
| [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md) | Incremental strangler delegation from `OpticalShop.unity` MonoBehaviours to pure C# Domain/Application; compile-time asmdef boundary eliminating `Type.GetType` reflection; `OpticalShop.unity` primary build scene | `IMP-001`, `IMP-016`, `IMP-017`, `IMP-018`, `IMP-019`, `IMP-020`, `IMP-021` | Compile check + `OpticalShop.PlayMode.Tests` |
| [WF-002 — Establish single source of truth for catalog, pricing, and unlocks](../wayfinder/tickets/WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md) | `SItemCatalog` SOs updated to GDD §§4 & 13 exact costs, whole-dollar `P_sug` (`$0`/`$5`), and unlocks; 2 visual frame variants/tier; `lens_bluecut` typo fix; non-erasing `CatalogRegistry.Populate` merge; metadata-driven `UnlockMatrix` | `IMP-004`, `IMP-011` | `OpticalShop.Tests` + `OpticalShop.Adapters.Tests` |
| [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md) | Wallet `$250` + `1.2x` shortfall `OutstandingCreditDebt`; Reputation no de-leveling, Night-deferred level-ups, `-25 XP` patrol, `+5/+8/+5` repair XP; `<=0.90` Super Deal, `-15` units markup, impulse excluded from `BudgetMax`; `$0` exam payout; `LuxOptic Corp`, catalog-derived `R_target`, D26 sabotage, cooldown/weights | `IMP-005`, `IMP-006`, `IMP-012`, `IMP-016`, `IMP-019` | `OpticalShop.Tests` + `OpticalShop.PlayMode.Tests` |
| [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md) | Baseline Roster (`5..16` in `[0,450s]`), `4->6->8` `StoreCap`, Day 1 scripted 3 customers, `ExitWalkout`/`ExitNeutral`/`ExitAngry`; Snellen 3-phase + Sloppy Fit; Cutter `TestinaHead` + T2/T3 stress + spare retry; Repair 2-strike `$20/$25/$35` + T2; Cash Register `$50..10¢` + impulse | `IMP-007`, `IMP-009`, `IMP-011`, `IMP-013`, `IMP-016`, `IMP-017`, `IMP-018`, `IMP-019`, `IMP-020` | `OpticalShop.Tests` + `OpticalShop.PlayMode.Tests` |
| [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](../wayfinder/tickets/WF-005-persistence-format-save-boundary-and-recovery.md) | `[Serializable]` public-field DTOs for `JsonUtility`; `persistentDataPath/save_slot_01.json` + `.tmp`/`File.Replace`/`.bak` recovery; full GDD §12 Schema v1 payload; real `WorkbenchSafetyAdapter` + bedtime box sweep | `IMP-010`, `IMP-011`, `IMP-012`, `IMP-013` | `OpticalShop.Tests` + `OpticalShop.Adapters.Tests` |
| [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md) | `IRandomProvider` in `OpticalShop.Domain.Common` injected across rules; explicit `Tick(float deltaTime)` timers (removing gameplay `WaitForSeconds` coroutines and `targetFrameRate = 10`); `ICatalogProvider` + instance-scoped station sessions | `IMP-001`, `IMP-003`, `IMP-007`, `IMP-008`, `IMP-009`, `IMP-016`, `IMP-017`, `IMP-018`, `IMP-020` | `OpticalShop.Tests` + `OpticalShop.PlayMode.Tests` |
| [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md) | Three-tier layout (`OpticalShop.Tests`, `OpticalShop.Adapters.Tests`, `OpticalShop.PlayMode.Tests`); `OpticalShop.unity` only in `EditorBuildSettings` (`TestScene_*` via `EditorSceneManager`); retire `*TestDriver` scripts; local-first verification, cloud CI deferred | `IMP-002`, `IMP-016`, `IMP-017`, `IMP-018`, `IMP-019`, `IMP-021` | All 3 test assemblies |
| [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](../wayfinder/tickets/WF-008-level-4-balance-and-catalog-simulation.md) | Verified GDD §20.16 (`Lv4 50.9%`, `Lv5 58.1%`); keep GDD §20.2 baseline weights + `F=0.90` locked by `EconomyBalanceSimulationTests` during stabilization; defer Candidate A2/C retuning to post-stabilization playtests | `IMP-006`, `IMP-007`, `IMP-008` | `OpticalShop.Tests` (`EconomyBalanceSimulationTests`) |
| [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md) | Scope boundary (Core Loop & Stabilization vs deferred 3D stealth/UI/localization/content); 3-phase bottom-up cutover in `OpticalShop.unity`; Laptop Hub + Limited Mode; `[T]` Early Close + `[Esc]` Pause; `2.5m` raycast + `0.5m`/`90°` NavMesh placement; English `UiStringKeys`; 30-cue `SoundCueId` + `AudioMixerGroup` | `IMP-001`–`IMP-021` (Phase 1 -> Phase 2 -> Phase 3 structure) | `OpticalShop.Adapters.Tests` + `OpticalShop.PlayMode.Tests` |

---

## 3. Bottom-Up Dependency Graph & Playable Milestones

```text
PHASE 1 — Foundation, Rules & Persistence (EditMode Verified)
  IMP-001 (Asmdef boundary, remove reflection, remove 10 FPS cap)
     └── IMP-002 (3-tier test assemblies: Tests / Adapters.Tests / PlayMode.Tests)
            └── IMP-003 (Domain IRandomProvider, Tick(dt) primitives, ICatalogProvider)
                   └── IMP-004 (SItemCatalog SOs, lens_bluecut fix, CatalogRegistry merge, UnlockMatrix)
                          └── IMP-005 (Wallet $250/debt, Reputation rules, Price Gate)
                                 ├── IMP-006 (LuxOptic Corp, catalog R_target, D26 sabotage, Buyout)
                                 └── IMP-007 (Customer weights, Roster Scheduler, 4->6->8 Cap, Patience)
                                        ├── IMP-008 (EconomyBalanceSimulationTests locking GDD §20.16)
                                        └── IMP-009 (Domain Snellen, Cutter, Repair, Cash Register)
                                               └── IMP-010 (Schema v1 JsonUtility DTOs, atomic .tmp/.bak, safety sweep)

  >>> CHECKPOINT A: All Domain/Application rules, simulation, and real JsonUtility atomic persistence green in EditMode <<<

PHASE 2 — Laptop Hub, Day Cycle, Placement & Audio Cutover (EditMode + PlayMode Verified)
  IMP-004 + IMP-010 ──► IMP-011 (Unified inventory pools, impulse auto-refill, cutter tray, UiStringKeys)
  IMP-005 + IMP-006 + IMP-010 + IMP-011 ──► IMP-012 (ShopPCStation + LaptopHubViewAdapter + Limited Mode + Debt/Upgrades)
  IMP-006 + IMP-007 + IMP-010 + IMP-012 ──► IMP-013 ([T] Early Close, 540s forced cleanup, [Esc] Pause, Bed save/rival)
  IMP-001 + IMP-012 ──► IMP-014 (2.5m raycast, 0.5m/90° grid snap + NavMeshObstacle reachability)
  IMP-001 + IMP-002 ──► IMP-015 (30 SoundCueId cues + AudioMixerGroup routing + AudioCueDatabase cleanup)

  >>> CHECKPOINT B: Management loop, day-phase lifecycle, placement, and audio functional in OpticalShop.unity <<<

PHASE 3 — Station-by-Station & Roster Main-Scene Cutover (PlayMode Verified)
  IMP-009 + IMP-012 + IMP-015 ──► IMP-016 (Snellen Eye Exam cutover + $0 exam payout; retire Snellen bridge/driver)
  IMP-009 + IMP-011 + IMP-012 + IMP-015 + IMP-016 ──► IMP-017 (Lens Cutter cutover + TestinaHead; retire Cutter bridge/driver)
  IMP-009 + IMP-012 + IMP-015 + IMP-017 ──► IMP-018 (Repair Bench cutover + 2-strike + register route; retire Repair bridge/driver)
  IMP-009 + IMP-011 + IMP-012 + IMP-015..018 ──► IMP-019 (Cash Register + Impulse cutover, replace Bowl; retire Register bridge/driver)
  IMP-007 + IMP-013 + IMP-016..019 ──► IMP-020 (Customer Roster, 4->6->8 Cap, Day 1 scripted 3, Tick FSM cutover)
  IMP-013 + IMP-014 + IMP-015 + IMP-020 ──► IMP-021 (OpticalShop.unity sole build scene, retire TestDrivers, full PlayMode E2E)

  >>> CHECKPOINT C: End-to-end playable core loop in OpticalShop.unity verified across all 3 test tiers <<<
```

### Progressive Playability Checkpoints
- **Checkpoint A (End of Phase 1, `IMP-001`–`IMP-010`):** Zero runtime reflection, no 10 FPS frame-rate lock, three-tier test infrastructure operational, and every Master GDD v5.1/v5.2 economy, progression, catalog, rival, customer, station, and persistence rule verified deterministically in EditMode.
- **Checkpoint B (End of Phase 2, `IMP-011`–`IMP-015`):** Players can open `ShopPCStation` / Laptop Hub (`[Tab]`), manage prices, order stock into next-morning deliveries, buy persistent upgrades/expansions, repay credit debt, place furniture on a NavMesh-validated `0.5m` grid, pause with `[Esc]`, trigger `[T]` Early Close, and save atomically at the Office Bed.
- **Checkpoint C (End of Phase 3, `IMP-016`–`IMP-021`):** Complete playable Day 1 and multi-day core loop in `Assets/Scenes/OpticalShop.unity`: Morning starter boxes → Flip Door Sign → Day 1 scripted 3 customers + finite `5..16` roster → Front Desk Price Gate → Snellen 3-phase exam → Lens Cutter `TestinaHead` & T2/T3 stress → Repair Bench 2-strike → Cash Register / POS & Impulse Checkout → Early Close or 540s Grace → Night Laptop & Bed atomic save/reload.

---

## 4. Phase 1 — Foundation, Rules & Persistence (EditMode Verified)

### `IMP-001` — Unify Runtime Assembly Boundary, Remove Composition Reflection & Fix 10 FPS Cap

- **Objective:** Eliminate `Type.GetType("..., Assembly-CSharp")` reflection and untyped `object` casts in `GameCompositionRoot` and `FpsHudViewAdapter` by establishing a clean compile-time assembly boundary, while removing the hardcoded `Application.targetFrameRate = 10`.
- **Source Decisions & GDD Citations:**
  - [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md)
  - [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md)
  - Master GDD §18 (baseline technical quality)
- **Affected Files & Systems:**
  - Move `Assets/Scripts/Runtime/Adapters/OpticalShop.Adapters.asmdef` → `Assets/Scripts/Runtime/OpticalShop.Adapters.asmdef` via `unity-cli` / `AssetDatabase.MoveAsset` (preserving `OpticalShop.Adapters.asmdef.meta` and all `.cs.meta` GUIDs; keep `OpticalShop.Domain.asmdef` and `OpticalShop.Application.asmdef` unchanged at `noEngineReferences: true`)
  - Create `Assets/Core/Scripts/Runtime/OpticalShop.Adapters.asmref` (`{ "reference": "OpticalShop.Adapters" }`)
  - Create `Assets/UI/Scripts/OpticalShop.Adapters.asmref` (`{ "reference": "OpticalShop.Adapters" }`)
  - Move `Assets/Scripts/Runtime/Stations/StationHighlight.cs` → `Assets/Scripts/Presentation/StationHighlight.cs` (remaining in `Assembly-CSharp` alongside `QuickOutline`, moved via `unity-cli` / `AssetDatabase.MoveAsset` to preserve `StationHighlight.cs.meta` GUID)
  - `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`
  - `Assets/Scripts/Runtime/Adapters/UI/FpsHudViewAdapter.cs`
  - `Assets/Scripts/Runtime/Framework/UI/CursorPromptBridge.cs`
  - `Assets/Scripts/Runtime/Economy/Data/LegacyItemEnums.cs`, `StationCatalog.cs`
  - `Assets/Scripts/Runtime/Stations/StationQueryService.cs`
  - `Assets/Scripts/Runtime/Customers/CustomerManager.cs`, `FSM/CustomerStateMachine.cs`
  - `Assets/Scripts/Runtime/Stations/Queue/CustomerQueue.cs`, `Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs`
  - `Assets/Scripts/Editor/Customers/CustomerFSMInspector.cs`
- **Dependencies:** `None` (entry task).
- **Implementation Specifications & Pitfalls:**
  1. **Mandatory Pre-Step (Assembly Dependency Verification):** Before moving `OpticalShop.Adapters.asmdef`, verify every `.cs` file in folders entering `OpticalShop.Adapters` for references to types remaining in `Assembly-CSharp` or unreferenced `.asmdef` assemblies (named `.asmdef` assemblies cannot reference `Assembly-CSharp`).
  2. **Codebase-Verified Findings (2026-12-16) & Required Fixes:**
     - `Assets/Scripts/Runtime/Components/CInputHandler.cs` (L5–6, 60, 76) implements `Blocks.Gameplay.Core.GameplayInputSystem_Actions`, which lives in `Assets/Core/Scripts/Runtime/Framework/GameplayKitInputSystem_Actions.cs` (`Assembly-CSharp`). **Resolution:** Add `Assets/Core/Scripts/Runtime/OpticalShop.Adapters.asmref` referencing `OpticalShop.Adapters`.
     - `Assets/Scripts/Runtime/Customers/CustomerManager.cs` (L4, 152), `Stations/SnellenTest/SnellenTestStation.cs` (L4, 177, 375), `Framework/Placement/DeliveryBoxUnboxProvider.cs` (L3, 26, 34, 151), `Inventory/CatalogItem.cs` (L2), `Inventory/DeliveryBox.cs` (L3, 14, 23), and `Stations/CustomerDesk/CustomerDeskStation.cs` (L86) reference UI scripts (`CustomerBillboardRoot`, `PatienceBarController`, `BoxInterfaceController`, `CustomerDialoguePresenter`) under `Assets/UI/Scripts/**` (`Assembly-CSharp`, which already depends on `Blocks.Gameplay.*` and `OpticalShop.Adapters.Composition` and uses no third-party UI libraries). **Resolution:** Add `Assets/UI/Scripts/OpticalShop.Adapters.asmref` referencing `OpticalShop.Adapters`.
     - `Assets/Scripts/Runtime/Stations/StationHighlight.cs` (L12, 15, 23, 60–69) references `Outline` from third-party `Assets/OthersAssets/QuickOutline/Scripts/Outline.cs` (`Assembly-CSharp`, out of scope to modify), and has **zero** incoming C# references in `Assets/Scripts/` or `Assets/UI/Scripts/`. **Resolution:** Move `StationHighlight.cs` out of `Assets/Scripts/Runtime/` (e.g., to `Assets/Scripts/Presentation/StationHighlight.cs`) via `unity-cli` / `AssetDatabase.MoveAsset` so it stays in `Assembly-CSharp` with its `.meta` GUID preserved and `Assets/OthersAssets/**` untouched.
     - Verified package references across `Assets/Scripts/Runtime/**`, `Assets/Core/Scripts/Runtime/**`, and `Assets/UI/Scripts/**`: only `Unity.InputSystem` is needed in `OpticalShop.Adapters.asmdef` (zero runtime `Cinemachine`, `TMPro`, `DOTween`, or `UnityEngine.UI` dependencies; `PhysicalStockTestDriver.cs` L178 wraps `UnityEditor.AssetDatabase` in `#if UNITY_EDITOR`; `UnityEngine.AI` and `UnityEngine.UIElements` are built-in).
  3. **`.meta` GUID Preservation:** Move `OpticalShop.Adapters.asmdef` from `Assets/Scripts/Runtime/Adapters/` to `Assets/Scripts/Runtime/` (and `StationHighlight.cs`) via `unity-cli` / `AssetDatabase.MoveAsset` so `.meta` GUIDs are preserved; because station/customer `.cs` files remain in place, all `m_Script` GUIDs in `OpticalShop.unity` and prefabs stay intact.
  4. **Critical Naming Collision Pitfall:** `Assets/Scripts/Runtime/Economy/Data/LegacyItemEnums.cs` defines global `enum ItemCategory`, which collides (`CS0104`) with `OpticalShop.Domain.Economy.ItemCategory` in any file with `using OpticalShop.Domain.Economy;`. Do **not** rename or delete the serialized global `ItemCategory` enum (its integer values are baked into `Assets/Data/Economy/Catalog/Items/*.asset`). Disambiguate explicitly using namespace aliases (e.g., `using DomainItemCategory = OpticalShop.Domain.Economy.ItemCategory;`).
  5. Replace `_itemCatalog` (`UnityEngine.Object`) with typed `SItemCatalog`, `StationCatalog` (`object`) with `Blocks.Gameplay.Economy.StationCatalog`, `StationQuery` (`object`) with `StationQueryService`, `_customerManager` (`MonoBehaviour`) with `CustomerManager`, and reflection inside `BindCustomerAnimationAdapter` with direct `CustomerStateMachine` component access.
  6. Replace `Type.GetType("CursorPromptBridge...")` reflection in `FpsHudViewAdapter.cs` with direct compile-time event subscription on `CursorPromptBridge`.
  7. Remove `UnityEngine.Application.targetFrameRate = 10;` from `GameCompositionRoot.InitializeCompositionRoot()` (line 162).
- **Acceptance Criteria:**
  - `OpticalShop.Domain` and `OpticalShop.Application` still have `"noEngineReferences": true`.
  - Zero occurrences of `Type.GetType` or `Assembly-CSharp` string lookups remain in `GameCompositionRoot.cs` or `FpsHudViewAdapter.cs`.
  - `Application.targetFrameRate = 10` is removed.
  - Project compiles cleanly in Unity Editor and Editor scripts (`Assembly-CSharp-Editor`) with zero errors.
- **Required Tests (EditMode / PlayMode):**
  - Build/compile check across runtime and editor assemblies.
  - Execute existing 24 tests in `Assets/Tests/` (`OpticalShop.Tests`, EditMode) and record baseline pass/fail counts in `docs/roadmap/TEST_MATRIX.md` (expected failures on outdated v3.0 assertions will be reconciled in `IMP-005`/`IMP-006`/`IMP-009`).
- **Conditions for Completion:**
  - Zero reflection in `GameCompositionRoot` and `FpsHudViewAdapter`, clean compilation, baseline EditMode test run executed and logged, `STATUS.md` and `TEST_MATRIX.md` updated.

---

### `IMP-002` — Scaffold Three-Tier Test Assemblies & Local Test Execution Workflow

- **Objective:** Create the missing `OpticalShop.Adapters.Tests` (Unity-backed EditMode) and `OpticalShop.PlayMode.Tests` (PlayMode) test assemblies alongside `OpticalShop.Tests` so adapter, serialization, ScriptableObject, and runtime scene tests can execute locally.
- **Source Decisions & GDD Citations:**
  - [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md)
  - `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md` ("Test strategy")
- **Affected Files & Systems:**
  - Verify `Assets/Tests/OpticalShop.Tests.asmdef` (`Editor` only, `noEngineReferences: true`, references `OpticalShop.Domain`, `OpticalShop.Application`, `nunit.framework.dll`)
  - Create `Assets/Tests/Adapters/OpticalShop.Adapters.Tests.asmdef` (`Editor` only, `noEngineReferences: false`, references `OpticalShop.Domain`, `OpticalShop.Application`, `OpticalShop.Adapters`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll`)
  - Create `Assets/Tests/PlayMode/OpticalShop.PlayMode.Tests.asmdef` (PlayMode — empty `includePlatforms`, `noEngineReferences: false`, references `OpticalShop.Domain`, `OpticalShop.Application`, `OpticalShop.Adapters`, `UnityEngine.TestRunner`, `nunit.framework.dll`)
  - Create `Assets/Tests/Adapters/AdapterAssemblySmokeTests.cs`
  - Create `Assets/Tests/PlayMode/PlayModeAssemblySmokeTests.cs`
- **Dependencies:** `IMP-001`.
- **Implementation Specifications & Pitfalls:**
  1. Match `defineConstraints: ["UNITY_TESTS_FRAMEWORK"]` and `versionDefines` on `com.unity.test-framework` consistent with `Assets/Tests/OpticalShop.Tests.asmdef`.
  2. Do **not** add `Assets/Scenes/TestScenes/*.unity` to `ProjectSettings/EditorBuildSettings.asset`; PlayMode tests must load test scenes via `EditorSceneManager.LoadSceneInPlayMode` or construct lightweight programmatic fixtures (`WF-007`).
  3. Keep cloud CI pipeline setup out of scope (`WF-007`).
- **Acceptance Criteria:**
  - All three `.asmdef` assemblies compile without cyclic or missing reference errors.
  - Smoke tests in both new assemblies execute and pass via Unity Test Runner / `unity test`.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Adapters.Tests`: `AdapterAssemblySmokeTests.Given_AdaptersAssembly_When_TypesReferenced_Then_ResolvesCompileTimeTypes` (EditMode).
  - `OpticalShop.PlayMode.Tests`: `PlayModeAssemblySmokeTests.Given_GameObjectWithCompositionRoot_When_AwakeCompletes_Then_InitializesWithoutTenFpsCap` (PlayMode `[UnityTest]`).
- **Conditions for Completion:**
  - Both new test assemblies compile and pass their EditMode and PlayMode smoke tests locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-003` — Deterministic Randomness (`Domain.Common.IRandomProvider`), Explicit `Tick(float)` Primitives & `ICatalogProvider` Isolation

- **Objective:** Move `IRandomProvider` into `OpticalShop.Domain.Common`, eliminate hidden static `System.Random` instances in Domain, introduce an instance-backed `ICatalogProvider` (plus `CatalogRegistry.ResetToDefaults()`), and standardize explicit `Tick(float deltaTime)` contracts for simulation determinism.
- **Source Decisions & GDD Citations:**
  - [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md)
  - `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md` ("Determinism")
- **Affected Files & Systems:**
  - Create `Assets/Scripts/Runtime/Domain/Common/IRandomProvider.cs` and `Assets/Scripts/Runtime/Domain/Common/DefaultRandomProvider.cs`
  - Remove or forward `Assets/Scripts/Runtime/Application/Ports/IRandomProvider.cs` (update `Application` & `Adapters` namespaces cleanly to `OpticalShop.Domain.Common`)
  - Create `Assets/Scripts/Runtime/Domain/Economy/ICatalogProvider.cs` and `InMemoryCatalogProvider.cs`
  - `Assets/Scripts/Runtime/Domain/Economy/CatalogRegistry.cs` (add `ResetToDefaults()`)
  - `Assets/Scripts/Runtime/Domain/Customers/CustomerGenerator.cs` (remove `private static readonly Random _random = new Random();`)
  - `Assets/Scripts/Runtime/Domain/Stations/Cutter/LensCutterSession.cs` (remove `private static readonly Random _random = new Random();`)
  - `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs` (expose optional `_useFixedSeed` / `_debugSeed` serialized fields; inject single seeded `DefaultRandomProvider` and `ICatalogProvider`)
  - Create `Assets/Tests/Common/DeterminismTests.cs`
- **Dependencies:** `IMP-001`, `IMP-002`.
- **Implementation Specifications & Pitfalls:**
  1. `IRandomProvider` in `OpticalShop.Domain.Common` must provide `int Next(int minInclusive, int maxExclusive)`, `double NextDouble()`, and `float Range(float minInclusive, float maxInclusive)` (pure C#, `noEngineReferences: true`). `DefaultRandomProvider(int? seed = null)` wraps `System.Random`.
  2. Do **not** leave duplicate `IRandomProvider` interfaces in both `Domain.Common` and `Application.Ports` (cleanly consolidate into `OpticalShop.Domain.Common`).
  3. Restrict `UnityEngine.Random` exclusively to cosmetic presentation (audio pitch jitter in `UnityAudioAdapter`, physical delivery-box drop scatter).
  4. `ICatalogProvider` abstracts SKU lookup (`TryGetItem`, `AllItems`, `GetItemsByCategoryAndMaxLevel`) so balance models and tests never depend on static `CatalogRegistry` mutation; keep `CatalogRegistry.ResetToDefaults()` for transitional callers during Phases 1–2.
- **Acceptance Criteria:**
  - Zero `new System.Random()` static fields remain in `OpticalShop.Domain`.
  - `CustomerGenerator` and `LensCutterSession` accept `IRandomProvider` via constructor/method injection.
  - `CatalogRegistry.ResetToDefaults()` restores clean default state between tests.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `DeterminismTests`:
    - `Given_IdenticalSeed_When_DefaultRandomProviderSampled_Then_ProducesIdenticalSequence`
    - `Given_CustomCatalogPopulated_When_ResetToDefaultsCalled_Then_NoCrossTestContaminationOccurs`
- **Conditions for Completion:**
  - All `OpticalShop.Tests` and `OpticalShop.Adapters.Tests` compile and `DeterminismTests` pass locally.

---

### `IMP-004` — Single Source of Truth for Catalog (`SItemCatalog` SOs), `lens_bluecut` Fix, Non-Erasing `CatalogRegistry` Merge & Metadata-Driven `UnlockMatrix`

- **Objective:** Reconcile `SItemCatalog.asset` and its 12 `SGlassesItemDefinition` assets with Master GDD §§4 & 13 exact wholesale costs, whole-dollar `P_sug` (`$0`/`$5`), tiers, and unlock levels; fix the `lens_bluecat` typo; merge retail items into `CatalogRegistry` without erasing `testina_*` or `buyout_deed`; and make `UnlockMatrix` metadata-driven.
- **Source Decisions & GDD Citations:**
  - [WF-002 — Establish single source of truth for catalog, pricing, and unlocks](../wayfinder/tickets/WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md)
  - Master GDD §§4, 7.1 (exact-change proof), 13, 18, 20.1
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Economy/Data/SGlassesItemDefinition.cs` (add `suggestedRetail`, `tier`, `requiredRepLevel` fields alongside existing fields)
  - All 12 `.asset` files in `Assets/Data/Economy/Catalog/Items/*.asset` and `Assets/Data/Economy/Catalog/SItemCatalog.asset`
  - `Assets/Scripts/Runtime/Domain/Economy/ProductItem.cs` (carry `RequiredRepLevel`), `CatalogRegistry.cs`, `UnlockMatrix.cs`, `PricingMatrix.cs`, `InMemoryCatalogProvider.cs`
  - `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`
  - Create `Assets/Tests/Economy/CatalogAndUnlockConsistencyTests.cs` (`OpticalShop.Tests`) and `Assets/Tests/Adapters/SItemCatalogAssetValidationTests.cs` (`OpticalShop.Adapters.Tests`)
- **Dependencies:** `IMP-001`, `IMP-002`, `IMP-003`.
- **Implementation Specifications & Pitfalls:**
  1. Update all 12 `SGlassesItemDefinition` assets strictly to Master GDD §§4 & 13 (keeping the 2 visual frame variants per tier):
     - `SFramePlasticSquare` (`frame_plastic_square`) & `SFramePlasticRound` (`frame_plastic_round`): Tier 1, `baseCost = 15`, `suggestedRetail = 45`, `requiredRepLevel = 1`
     - `SFrameMetalSquare` (`frame_metal_square`) & `SFrameMetalAviator` (`frame_metal_aviator`): Tier 2, `baseCost = 35`, `suggestedRetail = 85`, `requiredRepLevel = 2`
     - `SFrameAcetateSquare` (`frame_acetate_square`) & `SFrameAcetateRound` (`frame_acetate_round`): Tier 3, `baseCost = 60`, `suggestedRetail = 160`, `requiredRepLevel = 4`
     - `SLensClear` (`lens_clear`): Tier 1, `baseCost = 10`, `suggestedRetail = 30`, `requiredRepLevel = 1`
     - `SLensBluecut` (`lens_bluecut` — **fix typo from `lens_bluecat`**): Tier 2, `baseCost = 20`, `suggestedRetail = 55`, `requiredRepLevel = 3`
     - `SLensPhotochromic` (`lens_photochromic`): Tier 3, `baseCost = 35`, `suggestedRetail = 95`, `requiredRepLevel = 5`
     - `SAccMicrofiber` (`acc_microfiber`): Tier 1, `baseCost = 2`, `suggestedRetail = 8`, `requiredRepLevel = 1`
     - `SAccSpray` (`acc_spray`): Tier 2, `baseCost = 3.5`, `suggestedRetail = 12`, `requiredRepLevel = 2`
     - `SAccCase` (`acc_case`): Tier 3, `baseCost = 4.5`, `suggestedRetail = 15`, `requiredRepLevel = 3`
  2. **Verified Serialized Types Pitfall (`SGlassesItemDefinition.cs`):** `SGlassesItemDefinition` currently declares `public float baseCost;`, `public float fairPriceMin;`, and `public float fairPriceMax;` (Unity does not serialize `decimal`). Because `acc_spray` costs `$3.50` and `acc_case` costs `$4.50`, retain `public float baseCost;` for `.asset` compatibility and convert to `decimal` in `GameCompositionRoot` strictly via `Math.Round((decimal)def.baseCost, 2, MidpointRounding.AwayFromZero)` (never bare `(decimal)float` casts) to avoid binary float representation drift. Add `public int suggestedRetail;`, `public int tier;`, and `public int requiredRepLevel;` (converting `suggestedRetail` cleanly via `(decimal)def.suggestedRetail`), enforcing GDD §7.1's whole-dollar `$0`/`$5` invariant at the serialized field level and replacing `(fairPriceMin + fairPriceMax) * 0.5m`. Keep `fairPriceMin`/`fairPriceMax` consistent if any UI displays them without breaking `.asset` deserialization.
  3. **Unity-CLI / Editor API Asset Editing Rule:** Do **not** hand-edit raw YAML in `Assets/Data/Economy/Catalog/SItemCatalog.asset` or the 12 `Assets/Data/Economy/Catalog/Items/*.asset` files. Apply all `.asset` updates through `unity-cli` / Unity Editor API (`AssetDatabase.LoadAssetAtPath`, `EditorUtility.SetDirty`, `AssetDatabase.SaveAssets()`).
  4. Update `CatalogRegistry.Populate(IEnumerable<ProductItem> retailItems)` to preserve non-retail domain items (`testina_steel` `$15`, `testina_carbide` `$35`, `testina_diamond` `$65`, `buyout_deed` `$10,000`) by merging rather than wiping `_itemsById`. Use English display names (`"Steel Cutter Head"`, `"Carbide Cutter Head"`, `"Diamond Cutter Head"`, etc. per WF-009).
  5. Replace hardcoded `switch` statements in `UnlockMatrix.IsStockUnlocked(string itemId, int repLevel)` with metadata lookup (`item.RequiredRepLevel <= repLevel`) and return `false` for unknown IDs (removing the `default: return true` bypass). Note that `testina_steel` unlocks at Rep 1, `testina_carbide` at Rep 2, `testina_diamond` at Rep 3, and `buyout_deed` at Rep 6 (plus `RivalVitality == 0`).
  6. Update default fallback items in `CatalogRegistry` (used in pure C# unit tests without SO loading) to align IDs (`acc_microfiber`, frame variants or compatible IDs) and exact GDD prices/levels.
- **Acceptance Criteria:**
  - All 12 `SGlassesItemDefinition` assets match GDD §§4 & 13 exact costs, whole-dollar `P_sug`, tiers, and unlock levels; `SLensBluecut.asset` has `itemId: lens_bluecut`.
  - Every frame and lens `P_sug` is a whole dollar ending in `$0` or `$5`.
  - `CatalogRegistry.Populate()` preserves `testina_steel`, `testina_carbide`, `testina_diamond`, and `buyout_deed`.
  - `UnlockMatrix` gates every SO SKU strictly by `RequiredRepLevel` and returns `false` on unknown IDs.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `CatalogAndUnlockConsistencyTests`:
    - `Given_DefaultCatalog_When_PopulatedWithRetailItems_Then_TestinaAndBuyoutItemsRemainPresent`
    - `Given_AllFramesAndLenses_When_SuggestedRetailChecked_Then_AllAreWholeDollarsEndingIn0Or5`
    - `Given_UnlockMatrix_When_QueriedAtLevels1To6_Then_MatchesGddSection13AndRejectsUnknownIds`
  - `OpticalShop.Adapters.Tests` (EditMode): `SItemCatalogAssetValidationTests`:
    - `Given_SItemCatalogAsset_When_ValidatedAgainstGdd_Then_All12ItemsMatchExactCostsPricesTiersAndUnlocks`
- **Conditions for Completion:**
  - Both `CatalogAndUnlockConsistencyTests` and `SItemCatalogAssetValidationTests` pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-005` — Economy & Progression Rules Alignment (`Wallet`, `ReputationEngine`, `PricingMatrix`, Price Gate)

- **Objective:** Reconcile `Wallet`, `ReputationEngine`, `PricingMatrix`/`ProductPrice`, and Customer Front Desk Price Gate rules strictly with Master GDD v5.1 §§3, 6, 7.1, 7.3, 10, 11, 13, and 20.1.
- **Source Decisions & GDD Citations:**
  - [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md)
  - Master GDD §§3, 6, 7.1, 7.3, 10, 11, 13, 17 (D8, D14, D16), 20.1
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Domain/Economy/Wallet.cs`, `WalletTransaction.cs`
  - `Assets/Scripts/Runtime/Domain/Economy/ReputationEngine.cs`, `ReputationLevel.cs`
  - `Assets/Scripts/Runtime/Domain/Economy/ProductPrice.cs`, `PricingMatrix.cs`
  - `Assets/Scripts/Runtime/Domain/Customers/Customer.cs` (Front Desk price gate)
  - `Assets/Scripts/Runtime/Application/UseCases/Economy/{ProcessSaleTransactionUseCase,UpdateProductPriceUseCase,GetEconomicStatusUseCase}.cs`
  - `Assets/Scripts/Runtime/Adapters/Repositories/InMemoryWalletRepository.cs`
  - `Assets/Tests/Economy/WalletAndPricingDomainTests.cs`, `Assets/Tests/Customers/CustomerFsmAndPriceSensitivityTests.cs`
- **Dependencies:** `IMP-003`, `IMP-004`.
- **Implementation Specifications & Pitfalls:**
  1. **`Wallet` (GDD §§3, 20.1):**
     - Starting balance = `$250.00` (update `Wallet` default constructor and `InMemoryWalletRepository`).
     - Maintain separate `OutstandingCreditDebt` (`decimal`, starts `0m`).
     - Implement `ProcureEmergencyOnCredit(string itemId, decimal totalCost, string description)`: allowed **only** for Tier 1 emergency stock (Plastic Frames / Clear Lenses). Apply current `Wallet.Balance` at face value first; compute `shortfall = Math.Max(0m, totalCost - Balance)`; debit `Balance` down to `$0.00`; add `shortfall * 1.2m` to `OutstandingCreditDebt` (no silent wallet negative balance; bankruptcy floor `$0.00`).
     - Implement `RepayCreditDebt(decimal amount)` deducting from `Balance` and reducing `OutstandingCreditDebt` (no interest in MVP).
  2. **`ReputationEngine` (GDD §§3, 7.3, 11, 13, D8):**
     - Level table: Lv1 (`0 XP`, Traffic `5`), Lv2 (`300 XP`, Traffic `7`), Lv3 (`800 XP`, Traffic `9`), Lv4 (`1,600 XP`, Traffic `11`), Lv5 (`3,000 XP`, Traffic `13`), Lv6 (`5,000 XP`, Traffic `16`).
     - **No de-leveling:** negative XP deltas clamp `CurrentXP = Math.Max(CurrentLevelMinXP, CurrentXP + delta)`.
     - **Night-deferred level-ups:** during `DayPhase.Open`, `AddXP` accumulates `CurrentXP` up to next threshold(s) and records `PendingLevel` without changing `CurrentLevel`; `ApplyDeferredLevelUp()` advances `CurrentLevel` at Night start so level-dependent rules stay snapshotted for the entire Open phase.
     - Explicit XP methods matching GDD §3 ledger: Optical sale `+10 XP`, Perfect Fit `+15 XP` (awarded even on Accepted Markup), Super Deal `+5 XP`, Repair (`+5` Loose Screw/Bent Frame, `+8` Broken Arm, `+5` 1st-attempt Perfect Repair), Over Budget `-5 XP`, Failed Repair `-5 XP`, Out of Stock `0 XP`, Graffiti checkout `-5 XP`, Walkout `-15 XP`, `$0` Patrol fallback `-25 XP`.
  3. **`ProductPrice` & `PricingMatrix` (GDD §§3, 6, 10):**
     - Enforce whole-dollar `$1.00` price steps (`decimal.Truncate` / integer validation) on frames and lenses; keep impulse accessories fixed at `P_sug`.
     - Super Deal check: `configuredTotal <= 0.90m * suggestedTotal` (change `<` to `<=`).
     - Presets: `-10% Super Deal` computes largest integer dollar price `<= 0.90m * P_sug`; `+15% Margin` computes `Math.Floor(1.15m * P_sug)` per SKU so combined frame + lens never exceeds `1.15m * (P_sug_frame + P_sug_lens)`.
  4. **Front Desk Price Gate & Tip Rule (GDD §§3, 6):**
     - `Customer.EvaluatePriceAtDesk` uses ONLY Frame + Lens `P` and `P_sug` (excluding any impulse accessory from `BudgetMax`).
     - `SuperDeal`: `+15` patience units (capped at `100`).
     - `AcceptedMarkup` (`1.00 * P_sug < P <= BudgetMax`): `-15` patience units (floored at `0`, replacing `-15%`); disables Cash Tips and impulse purchases (`ImpulseChance = 0%`), does NOT remove `+15 XP` technical Perfect Fit reward.
     - `OverBudget` (`P > BudgetMax`): immediate `ExitAngryState` (`-5 XP`).
- **Acceptance Criteria:**
  - All `Wallet`, `ReputationEngine`, `PricingMatrix`, and Front Desk Price Gate formulas match GDD §§3, 6, 10, 11, 13, 20.1 exactly.
  - Existing outdated v3.0 tests in `WalletAndPricingDomainTests` and `CustomerFsmAndPriceSensitivityTests` are updated to assert GDD v5.1 rules.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `WalletAndPricingDomainTests` & `CustomerFsmAndPriceSensitivityTests`:
    - `Given_NewWallet_When_Initialized_Then_BalanceIs250AndDebtIsZero`
    - `Given_PartialCash_When_EmergencyT1StockBoughtOnCredit_Then_CashUsedFirstAndShortfallMarkedUp1_2x`
    - `Given_NonT1Item_When_EmergencyCreditAttempted_Then_Fails`
    - `Given_NegativeXp_When_Applied_Then_FloorsAtCurrentLevelThresholdWithoutDeLeveling`
    - `Given_OpenShopPhase_When_XpCrossesNextThreshold_Then_LevelUpDefersUntilNightStart`
    - `Given_PriceAtExact90Percent_When_Evaluated_Then_ClassifiedAsSuperDeal`
    - `Given_AcceptedMarkup_When_Evaluated_Then_AppliesMinus15PatienceUnitsAndZeroTip`
    - `Given_OrderPlusImpulse_When_BudgetMaxEvaluated_Then_ImpulseExcluded`
- **Conditions for Completion:**
  - All tests in `WalletAndPricingDomainTests` and `CustomerFsmAndPriceSensitivityTests` (pricing gate suite) pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-006` — Rival Shop (`LuxOptic Corp`), Catalog-Derived `R_target`, Decision D26 Sabotage Lifecycle & Morning Attack Rules

- **Objective:** Align `RivalShop`, `EconomicBalanceModel`, sabotage authorization/completion/catch penalties (Decision D26), Morning attack cooldown/weights, and Commercial Buyout gating strictly with Master GDD §§8, 9, 11, 17, 20.6, and 20.13.
- **Source Decisions & GDD Citations:**
  - [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md)
  - [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](../wayfinder/tickets/WF-008-level-4-balance-and-catalog-simulation.md)
  - Master GDD §§8, 9, 11, 17 (D2, D15, D21, D26), 20.6, 20.13
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Domain/Economy/EconomicBalanceModel.cs`
  - `Assets/Scripts/Runtime/Domain/Rival/{RivalShop,RivalVitalityState,SabotageOperation,IncomingAttack,RivalDomainEvents}.cs`
  - `Assets/Scripts/Runtime/Application/UseCases/Rival/{ExecuteNightSabotageUseCase,ProcessOvernightRivalTurnUseCase,DismissBouncerUseCase,CleanGraffitiUseCase}.cs` (split/add `AuthorizeNightSabotageUseCase`, `CompleteNightSabotageUseCase`, `HandleGuardCatchUseCase`, `PurchaseBuyoutDeedUseCase` as needed)
  - `Assets/Tests/Rival/RivalAndSabotageDomainTests.cs`
- **Dependencies:** `IMP-003`, `IMP-004`, `IMP-005`.
- **Implementation Specifications & Pitfalls:**
  1. **Naming & States:** Rival name = `"LuxOptic Corp"`. Vitality states: `Thriving` (`100–51%`), `Struggling` (`50–26%`), `Failing` (`25–1%`), `Bankrupt` (`0%`). Sabotage operations:
     - Spray Paint Facade: Rep 2, `$25`, `-10%` Vitality, `10%` catch risk.
     - Glue / Block Entrance: Rep 3, `$50`, `-20%` Vitality, `25%` catch risk.
     - Swap Display Lenses (replacing `LabMachineTampering`): Rep 5, `$120`, `-35%` Vitality, `45%` catch risk.
  2. **Catalog-Derived `R_target` (`EconomicBalanceModel`, GDD §11):**
     - Remove `150 * 1.45^(L-1)`. Compute using `ICatalogProvider`, snapshotted level `L`, and actual spawned `N_optical` and `N_repair`:
       - `A_optical(L) = mean(unlocked frame P_sug at L) + mean(unlocked lens P_sug at L)`
       - `A_repair(L) = mean(unlocked base repair fees at L)` (`$22.50` at Lv1; `$26.67` at Lv2+)
       - `R_expected = N_optical * A_optical + N_repair * A_repair`
       - `R_target = TargetFactor * R_expected`, where `TargetFactor F = 0.90m`.
     - Verify GDD §11 baseline table values for baseline rosters: `$290.25, $537.00, $725.25, $1,175.25, $1,482.00, $1,905.00`.
     - Ensure only **Core Service Revenue** (configured/Sloppy-adjusted Frame + Lens revenue + base Repair fees) counts toward `R_target`; tips, impulse accessories, and Ultrasonic `+$10` surcharges are excluded.
  3. **Decision D26 Sabotage Lifecycle:**
     - `Authorize`: sets transient in-memory `SabotageAuthorizedTonight[id] = true` if Rep unlocked, `!SabotageCompleted[id]`, `Vitality > 0`, and `!BuyoutComplete`. **Does NOT debit cash or persist to save.**
     - `Complete`: verifies `SabotageAuthorizedTonight[id]` and `Wallet.Balance >= cost` at commit moment (if insufficient cash, fails cleanly with no charge/state change); debits cash, sets `SabotageCompleted[id] = true`, sets `SabotageCompletedToday = true`, reduces `Vitality` immediately (clamped `0..100`).
     - `GuardCatch`: `fine = min(wallet.Balance, clamp(0.20m * wallet.Balance, 30m, 250m))`. If `wallet.Balance == 0m`, deduct `-25 XP` instead. Cancels attempt; `SabotageCompleted[id]` remains `false` (retryable).
  4. **Daily Rival Resolution (at Bed, after Night Sabotage):**
     - If `CoreServiceRevenue >= R_target`: `-5%` Vitality (stacks with sabotage).
     - Else if `!SabotageCompletedToday && Vitality > 0`: `+5%` recovery (capped at `100%`).
     - `Vitality == 0%` is terminal (`Bankrupt`) and never recovers.
  5. **Morning Incoming Attacks (GDD §§8, 9, 20.6):**
     - Initialize `LastIncomingAttackDay = 0`. Day 1 protected (`CurrentDay >= 2`). Requires `!BuyoutComplete`, `Vitality > 25%`, and `CurrentDay - LastIncomingAttackDay >= 2`.
     - Single `40%` roll at Morning start: if triggered, `Thriving` rolls `60%` Graffiti / `40%` Promoter; `Struggling` selects `100%` Graffiti; sets `LastIncomingAttackDay = CurrentDay` only on trigger.
     - Shady Contact dismissal = `$100.00` (or 3 Super Deal checkouts while Promoter is active).
  6. **Commercial Buyout Deed (`$10,000.00`):** Requires `RepLevel == 6 && Vitality == 0 && !BuyoutComplete`; debits `$10,000`, sets `BuyoutComplete = true`, disabling all rival attacks/pressure/sabotage thereafter.
- **Acceptance Criteria:**
  - `EconomicBalanceModel` produces exact GDD §11 `R_target` values across Levels 1–6.
  - D26 authorization, abort/retry, insufficient-cash commit guard, catch fines, Morning attack cooldown/weights, Shady Contact/3-Super-Deal dismissal, and Buyout gating match GDD §§8–11.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `RivalAndSabotageDomainTests`:
    - `Given_BaselineRostersLv1To6_When_RTargetComputed_Then_MatchesGddSection11ExactTotals`
    - `Given_AuthorizedSabotage_When_AbortedOrCaught_Then_CashUnchargedAndCompletedRemainsFalse`
    - `Given_WalletZeroOr500Or5000_When_CaughtByGuard_Then_AppliesClamped20PercentFineOrMinus25XpFallback`
    - `Given_Day1OrCooldownUnder2Days_When_MorningTurnRuns_Then_NoIncomingAttackOccurs`
    - `Given_RivalAt0VitalityAndRep6_When_BuyoutPurchased_Then_SetsBuyoutCompleteAndDisablesRival`
- **Conditions for Completion:**
  - All `RivalAndSabotageDomainTests` pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-007` — Domain Customer Archetypes, Roster Scheduler, Pool Capacity (`4→6→8`), Patience Stack & Exit States

- **Objective:** Align pure C# `OpticalShop.Domain.Customers` and Application customer use cases with Master GDD v5.1 finite Baseline Roster (`5..16` in `[0,450s]`), Day 1 scripted 3 customers, `4→6→8` pool capacity + exclusive station occupancy, §20.2 archetype/SKU weights, stock-checked order generation, patience modifier stack, and distinct exit states.
- **Source Decisions & GDD Citations:**
  - [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md)
  - [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md)
  - [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](../wayfinder/tickets/WF-008-level-4-balance-and-catalog-simulation.md)
  - Master GDD §§2.1, 6, 7.3, 8, 11, 17 (D7, D9–D11, D18), 20.2
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Domain/Customers/{Customer,CustomerArchetype,CustomerGenerator,CustomerOrderRequest,CustomerPatience,CustomerDomainEvents}.cs`
  - Create `Assets/Scripts/Runtime/Domain/Customers/DailyRosterScheduler.cs` and `Assets/Scripts/Runtime/Domain/Customers/ShopCapacityTracker.cs`
  - `Assets/Scripts/Runtime/Application/UseCases/Customers/{SpawnCustomerUseCase,EvaluateCustomerPriceUseCase,TickCustomerPatienceUseCase,TransitionCustomerStateUseCase}.cs`
  - `Assets/Tests/Customers/CustomerFsmAndPriceSensitivityTests.cs` and new `Assets/Tests/Customers/RosterSchedulerAndCapacityTests.cs`
- **Dependencies:** `IMP-003`, `IMP-004`, `IMP-005`, `IMP-006`.
- **Implementation Specifications & Pitfalls:**
  1. **Baseline Roster & Scheduler (`DailyRosterScheduler`):**
     - Generated once at Open Shop start using snapshotted level `L`: `N_base = {5, 7, 9, 11, 13, 16}`, `N_repair_base = (int)Math.Round(N_base * 0.20, MidpointRounding.AwayFromZero)`, `N_optical_base = N_base - N_repair_base`.
     - Timestamps `t_i = (i + U(0.1, 0.9)) * 450f / N_base`, clamped to `<= 450f` with `>= 6s` minimum gap between consecutive entries. Driven strictly via `Tick(float deltaTime)` (no `WaitForSeconds`).
     - **Day 1 Scripted First 3 Customers (GDD §§2.1, 20.2):** C1 Standard Repair (Loose Screw, **no impulse**) at `10s`; C2 Standard Optical (Sphere only, forced Fair Price & Cash, **no impulse**) when C1 enters `WaitingForRepairState` or `90s`; C3 Standard Optical (forced Fair Price, guaranteed 1 impulse pickup, forced Card/POS) when C2 enters `WaitingForGlassesState` or `180s`; C4–C5 scheduled normally in `[240s, 450s]`. Disabling impulse on both C1 and C2 ensures the single starter Microfiber Cloth stays reserved for C3.
     - **Promoter Suppression (D11):** while active, keep `round(0.70 * remaining_optical_entries)` evenly spaced; repair entries never suppressed; dismissal restores future optical entries.
     - **1-Active-Repair Cap (D18):** due repair entry waits until zero repair customers are in `LobbyQueue..CheckoutCashRegister`; dropped at `480s` with no penalty and excluded from actual spawned `N_repair` in `R_target`.
  2. **Archetype & SKU Selection (GDD §20.2):**
     - Spawn weights by level (`Budget / Standard / Professional`: Lv1 `50/50/0`, Lv2 `45/45/10`, Lv3 `40/45/15`, Lv4 `35/45/20`, Lv5 `30/45/25`, Lv6 `25/45/30`).
     - Optical order generated when entering `FrontDeskOrderState`: draw from unlocked SKUs with `>= 1` unit on hand (renormalize weights over in-stock unlocked tiers; Professional lens always picks highest in-stock unlocked lens tier). If either frame or lens has 0 in-stock unlocked SKUs → transition to `ExitNeutralState` (`0 XP`, Lost Sale).
     - Retire `SnellenTest`-only, standalone `AccessoryPurchase`, and `IsFashionFrame` exam-skip requests; all optical customers go through `SnellenExamState`.
  3. **Capacity (`ShopCapacityTracker`, GDD §6 D10):**
     - `StoreCap = 4 + 2 * purchasedSeatingExpansions` (`4 -> 6 -> 8`). Tracks interior pool slots plus exclusive resources (1 Counter, 1 Exam Chair, `2 + 2*expansions` Waiting Seats). Excess spawned customers wait in exterior `LobbyQueueState` until an interior slot opens; interior customers blocked on an occupied exclusive resource stand aside in interior `LobbyQueueState`.
  4. **Patience & Exit States:**
     - Spawn at `100` units. Standing (`LobbyQueue`, `FrontDesk`) = archetype rate (`1.4 / 2.0 / 2.8 u/s`); Seated (`SnellenExam`, `WaitingForRepair`, `WaitingForGlasses`) = `1.0 u/s`; `CheckoutCashRegister` = `0`.
     - Multiplicative modifiers: Graffiti `×1.25`, Blocked Lanes `×1.20`, Closing Grace `×2.00`. Cutter active interaction overrides decay to `0` for `WaitingForGlassesState` customers only.
     - Distinct exit states: `ExitWalkout` (`-15 XP`, once per customer), `ExitNeutral` (`0 XP`), `ExitAngry` (`-5 XP`), `ExitSatisfied`.
- **Acceptance Criteria:**
  - All roster counts, `[0,450s]` scheduling, Day 1 scripted sequence, Promoter suppression, 1-active-repair cap, `4->6->8` capacity, §20.2 weights, patience multipliers, and 4 exit states pass deterministic EditMode tests.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `CustomerFsmAndPriceSensitivityTests` & `RosterSchedulerAndCapacityTests`:
    - `Given_RepLevel1To6_When_RosterGenerated_Then_TotalAndRepairCountsMatchGddWithin450s`
    - `Given_Day1_When_ClockAdvances_Then_ScriptedFirst3CustomersFollowTriggers`
    - `Given_PromoterActive_When_RosterTicked_Then_Keeps70PercentOpticalAndAllRepairs`
    - `Given_ActiveRepairCustomer_When_NextRepairDue_Then_HeldUntilCompleteOrDroppedAt480s`
    - `Given_ZeroInStockLenses_When_CustomerEntersFrontDesk_Then_ExitsNeutralWithZeroXp`
    - `Given_GraffitiAndGraceActive_When_WaitingForGlassesAndCutterActive_Then_FreezeOverridesToZero`
- **Conditions for Completion:**
  - All customer and roster EditMode tests pass locally with explicit seeds; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-008` — Deterministic Economy Balance Simulation Suite (`EconomyBalanceSimulationTests`)

- **Objective:** Lock the verified Master GDD §20.16 catalog-derived multi-seed simulation inside `OpticalShop.Tests` using the actual Domain `EconomicBalanceModel` and `CustomerGenerator` rules while keeping GDD §20.2 baseline weights and `F = 0.90` unchanged during stabilization.
- **Source Decisions & GDD Citations:**
  - [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](../wayfinder/tickets/WF-008-level-4-balance-and-catalog-simulation.md)
  - Master GDD §§11, 18, 20.2, 20.16; `docs/project/OPTICAL_SHOP_TEST_PROFILE.md` ("Simulation evidence")
- **Affected Files & Systems:**
  - Create `Assets/Tests/Economy/EconomyBalanceSimulationTests.cs` (`OpticalShop.Tests`, pure C# EditMode)
- **Dependencies:** `IMP-006`, `IMP-007`.
- **Implementation Specifications & Pitfalls:**
  1. Run against fixed seed set `{ 42, 1337, 2026, 9001, 31415 }` (`DefaultRandomProvider(seed + level * 100)`) and GDD §20.2 weights + `F = 0.90` (`P_configured = P_sug`, `95%` served + `20%` Sloppy Fit scenario).
  2. Assert ticket/expected ratios (`~1.000, 1.001, 1.021, 0.969, 0.993, 1.019`) and hit rates (`Lv1 ~80.7%`, `Lv2 ~65.1%`, `Lv3 ~70.1%`, `Lv4 ~50.9%`, `Lv5 ~58.1%`, `Lv6 ~67.3%`) within documented Monte Carlo bounds, plus bit-identical repeatability on re-run.
  3. **Guardrail:** Do **not** apply Candidate A2 or Candidate C retuning in this task; parameter retuning is explicitly deferred until post-stabilization prototype playtests per WF-008. Keep runtime fast enough for local EditMode runs (e.g., 2,000 days/seed in standard `[Test]` and optional full 15,000 days/seed method tagged `[Category("Simulation")]`).
- **Acceptance Criteria:**
  - Simulation test uses real `Domain` classes (`EconomicBalanceModel`, `CustomerGenerator`, `CatalogRegistry` / `InMemoryCatalogProvider`, `DefaultRandomProvider`), not duplicated formulas.
  - Reproduces GDD §20.16 and WF-008 baseline figures deterministically.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `EconomyBalanceSimulationTests`:
    - `Given_GddBaselineWeightsAndF090_When_MultiSeedSimulationRuns_Then_ReproducesGdd2016TicketRatiosAndHitRates`
    - `Given_SameSeeds_When_SimulationExecutedTwice_Then_ResultsAreBitIdentical`
- **Conditions for Completion:**
  - `EconomyBalanceSimulationTests` passes locally; `TEST_MATRIX.md` updated with seed set, run count, revision, and observed metrics.

---

### `IMP-009` — Domain Station Session Rules Alignment (Snellen, Lens Cutter, Repair Bench, Cash Register)

- **Objective:** Align all four pure C# station sessions (`SnellenExamSession`, `LensCutterSession` + `TestinaHead`, `RepairBenchSession`, `CashRegisterSession`) and their Application use cases with Master GDD v5.1 §§7.1–7.4, 20.3–20.5, and 20.9.
- **Source Decisions & GDD Citations:**
  - [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md)
  - [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md)
  - Master GDD §§3, 7.1–7.4, 10, 17 (D3–D6, D14, D16, D19, D20), 20.3–20.5, 20.9
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Domain/Stations/Snellen/SnellenExamSession.cs`
  - `Assets/Scripts/Runtime/Domain/Stations/Cutter/{LensCutterSession,TestinaHead}.cs`
  - `Assets/Scripts/Runtime/Domain/Stations/Repair/{RepairBenchSession,RepairTaskType}.cs`
  - `Assets/Scripts/Runtime/Domain/Stations/CashRegister/CashRegisterSession.cs`
  - `Assets/Scripts/Runtime/Application/UseCases/Stations/{ProcessLensCutProgressUseCase,ExecuteRepairMinigameUseCase,FinalizeCashRegisterCheckoutUseCase}.cs`
  - `Assets/Tests/Stations/StationSessionsDomainTests.cs`
- **Dependencies:** `IMP-003`, `IMP-004`, `IMP-005`, `IMP-007`.
- **Implementation Specifications & Pitfalls:**
  1. **Snellen (`SnellenExamSession`, GDD §§7.1, 20.3):**
     - Target prescription via `IRandomProvider`: Sphere `0.50–2.00 D` (Lv1–2) / `0.50–3.00 D` (Lv3+) in `0.50 D` steps, 50/50 sign, never 0, `|OD - OS| <= 1.50 D`; Cyl (Lv3+) 50% `0` else `-0.50..-2.00 D` in `0.25 D` steps; Axis `10°..180°` in `10°` steps mod `180°`.
     - Perfect Fit: Sphere **exact step**, Cyl `±0.25 D` (`0` target requires `None`), Axis `±5°` shortest angular distance mod `180°` (`180° ≡ 0°`), across BOTH eyes and all phases unlocked at snapshotted level.
     - Sloppy Fit never fails the exam; calculate exact checkout price per GDD §7.1 D16 (`P_configured <= P_sug` → `max(P_wholesale, P_configured - 0.10 * P_sug)`; `P_configured > P_sug` → `max(P_wholesale, 0.90 * P_configured)`).
     - Efficiency pre-sets: `Auto-Phoropter` (Cyl 2 steps `0.50 D`, Axis 2 steps `20°` from target; 1 step Axis if Cyl `0`); `Digital Refractor` (Sphere 1 step `0.50 D` from target).
  2. **Lens Cutter (`LensCutterSession`, `TestinaHead`, GDD §§7.2, 20.4):**
     - `TestinaHead` integer uses: Steel `15`, Carbide `12`, Diamond `10`; LED thresholds `50%`, `<20%` (`×0.6` speed). Material tier = `max(frameTier, lensTier)`.
     - `Tick(float deltaTime, bool isBraking)`: T1 `4s` no stress; T2 `6s` `+15%/s` stress; T3 `8s` `+20%/s` stress. Brake: `-10%/s` stress, `×0.5` cut speed.
     - `Stress >= 100%` → immediate shatter. End-of-cut hazard roll via `IRandomProvider`: `75%` shatter if stress ever exceeded `75%`, head at `0` uses, or head tier < material tier; else `0%`.
     - **Critical Fix:** Consume 1 `TestinaHead` use on **every** cut attempt, including shatter. Track spare-lens retry vs cancel-to-stock (`ExitNeutralState` D19) and `Auto-Feed Clamp` load/unload speed.
  3. **Repair Bench (`RepairBenchSession`, GDD §§7.3, 20.5):**
     - Two-Strike Tolerance (2 complete attempts; Bent Frame = 2 alignment passes within 1 attempt, 2nd pass `15%` faster).
     - Fees & XP: Loose Screw `$20` (`+5 XP`), Bent Frame `$25` (`+5 XP`), Broken Arm `$35` (`+8 XP`, Rep 2+). 1st-attempt bullseye → `+25%` base tip + `+5 XP`. 2nd-attempt miss → `ExitAngryState` (`$0`, `-5 XP`).
     - Repair Bench T2: `+30%` wider green/bullseye zones (Screw `32.5%`/`13%`, Bent `±10.4°`/`±3.9°`) + `+$10` Ultrasonic Deep Clean surcharge (excluded from `+25%` tip and `R_target`).
  4. **Cash Register (`CashRegisterSession`, GDD §§7.4, 20.9):**
     - Denominations: `$50, $20, $10, $5, $1, 50¢, 25¢, 10¢`.
     - Cash offer via `IRandomProvider`: `A = (floor(T / step) + 1) * step` (`step ∈ {$10(50%), $20(25%), $50(15%), $100(10%)}`); `30%` POS / `70%` Cash (overridable for Day 1 scripted C2/C3).
     - Impulse roll: `0%` if Accepted Markup or empty rack; `45%` base; `65%` Perfect Fit optical; uniform pick among stocked slots.
     - `Smart Register` one-click exact change builder.
- **Acceptance Criteria:**
  - All 4 station sessions implement GDD v5.1 rules deterministically without static singletons or static `Random`.
  - Obsolete `TestRepairBenchSingleAttemptRule` replaced by Two-Strike + Bullseye + T2 tests; all exact-change invariants hold.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `StationSessionsDomainTests`:
    - `Given_SnellenTargetAndMeasured_When_Axis180Vs10_Then_ShortestMod180ErrorIs10`
    - `Given_SloppyFitFairAndMarkup_When_FinalPriceComputed_Then_ExactChangeAlwaysRepresentableWithoutNickels`
    - `Given_Tier2And3Cuts_When_Ticked_Then_BrakePrevents100PercentShatterAndEveryAttemptConsumes1Durability`
    - `Given_RepairBench_When_1stMissesAnd2ndSucceeds_Then_SucceedsWithBaseFeeNoBullseyeBonus`
    - `Given_RepairBenchT2_When_1stAttemptBullseye_Then_Adds10SurchargeExcludedFrom25PercentTip`
    - `Given_CashRegister_When_CashOfferRolled_Then_OfferExceedsTotalAndAssemblesExactChange`
- **Conditions for Completion:**
  - All `StationSessionsDomainTests` pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-010` — Schema v1 `[Serializable]` `JsonUtility` Persistence, Atomic `.tmp`→`File.Replace`+`.bak` Recovery & Real `WorkbenchSafetyAdapter` + Bedtime Box Sweep

- **Objective:** Eliminate total save-data loss by refactoring `GameStateSaveData` to `[Serializable]` public-field DTOs compatible with `UnityEngine.JsonUtility`, saving atomically to `persistentDataPath/save_slot_01.json` with `.tmp` → `File.Replace` + `.bak` recovery, persisting the full GDD §12 Schema v1 state, and implementing real `WorkbenchSafetyAdapter` item ejection + bedtime box unpacking.
- **Source Decisions & GDD Citations:**
  - [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](../wayfinder/tickets/WF-005-persistence-format-save-boundary-and-recovery.md)
  - Master GDD §§2, 12, 16, 20.10
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Domain/Persistence/GameStateSaveData.cs` (and nested `[Serializable]` public-field DTO classes; `decimal` stored as invariant-culture string or integer cents; `DateTime` as ISO-8601 string)
  - Create `Assets/Scripts/Runtime/Domain/Economy/ShopProgressionState.cs` + `Assets/Scripts/Runtime/Application/Ports/IShopProgressionRepository.cs` + `Assets/Scripts/Runtime/Adapters/Repositories/InMemoryShopProgressionRepository.cs` (holds purchased upgrades, seating expansions, Day 1 tutorial flags, `BuyoutComplete`, financial report history, installed/spare `TestinaHead` durabilities, placed furniture layout)
  - `Assets/Scripts/Runtime/Application/UseCases/Persistence/{SaveGameUseCase,LoadGameUseCase}.cs`
  - `Assets/Scripts/Runtime/Adapters/Persistence/{JsonSerializerAdapter,LocalLowSaveStorageAdapter}.cs`
  - `Assets/Scripts/Runtime/Adapters/Services/WorkbenchSafetyAdapter.cs`
  - `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`
  - `Assets/Tests/Persistence/PersistenceAndSafetyTests.cs` (`OpticalShop.Tests`) and new `Assets/Tests/Adapters/PersistenceAdapterTests.cs` (`OpticalShop.Adapters.Tests`)
- **Dependencies:** `IMP-004`, `IMP-005`, `IMP-006`, `IMP-007`, `IMP-009`.
- **Implementation Specifications & Pitfalls:**
  1. **Critical DTO Pitfall:** `UnityEngine.JsonUtility` ignores C# properties (`{ get; set; }`), `Dictionary<K,V>`, `decimal`, and `DateTime`. Every field in `GameStateSaveData` and nested DTOs MUST be a `[Serializable]` `public` field using `int`/`float`/`bool`/`string` or `List<EntryDto>` key-value structs.
  2. **Save Path & Atomic Swap:** Save directly to `Path.Combine(basePath, "save_slot_01.json")` (default `Application.persistentDataPath`, **not** `Saves/save_slot_01.json`; support constructor injection of `basePath` for tests). Write to `.tmp` with `FileStream.Flush(true)`, then `File.Replace(tmpPath, targetPath, backupPath)` when `targetPath` exists (or `File.Move(tmpPath, targetPath)` on initial creation). Remove `File.Delete(targetPath)`.
  3. **Backup Recovery:** On load, if primary `save_slot_01.json` is missing, unreadable, empty, or fails deserialization/schema check, attempt recovery from `save_slot_01.json.bak` and report structured `Result` diagnostics; if both fail, return failure without throwing.
  4. **Complete Schema v1 Payload (GDD §12):** `SchemaVersion = 1`, `DayCycle`, `Wallet` (`Balance`, `OutstandingCreditDebt`, `Transactions`), `Reputation`, `Pricing`, `UnlockedUpgrades` & `SeatingExpansions`, `Inventory` (shelf slots, backroom, impulse rack, pending next-morning orders), installed & spare `TestinaHead` integer uses, `RivalShop` (`Vitality`, `LastIncomingAttackDay`, `ActiveGraffitiCount`, `SabotageCompleted` flags — **never** transient `SabotageAuthorizedTonight`), `BuyoutComplete`, `Day1TutorialFlags`, `FinancialReportHistory`, `PlacedFurnitureLayout`.
  5. **Real `WorkbenchSafetyAdapter`:** Return any items remaining in `LensCutterStation` / `CustomerDeskStation` slots to storage and sweep unpacked floor delivery boxes into backroom storage.
- **Acceptance Criteria:**
  - `JsonSerializerAdapter.Serialize(GameStateSaveData)` produces full, non-empty JSON and round-trips every Schema v1 field accurately.
  - `LocalLowSaveStorageAdapter` writes to `save_slot_01.json` directly under `persistentDataPath`, creates `.bak`, leaves zero `.tmp`, and recovers cleanly when primary is corrupted.
  - Transient `SabotageAuthorizedTonight` is excluded from saved files.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `PersistenceAndSafetyTests` (full Schema v1 save/load orchestration, safety ejection + bedtime box sweep invoked, transient sabotage not persisted).
  - `OpticalShop.Adapters.Tests` (EditMode): `PersistenceAdapterTests`:
    - `Given_FullSchemaV1SaveData_When_SerializedWithRealJsonUtility_Then_RoundTripsAllFieldsIncludingDecimalsAndLists`
    - `Given_ExistingSave_When_AtomicSaveSucceeds_Then_UpdatesTargetCreatesBackupAndRemovesTmp`
    - `Given_CorruptedPrimarySaveAndValidBackup_When_Loaded_Then_RecoversFromBackup`
    - `Given_CorruptedPrimaryAndBackup_When_Loaded_Then_ReturnsFailureWithoutThrowing`
- **Conditions for Completion:**
  - **Checkpoint A reached:** Both `PersistenceAndSafetyTests` and `PersistenceAdapterTests` pass locally, and all Phase 1 EditMode suites (`OpticalShop.Tests` + `OpticalShop.Adapters.Tests`) are green; `TEST_MATRIX.md` and `STATUS.md` updated.

---

## 5. Phase 2 — Laptop Hub, Day Cycle, Placement & Audio Cutover (EditMode + PlayMode Verified)

### `IMP-011` — Unified Inventory Pools (Shelves, Backroom, Impulse Rack Auto-Refill, Cutter Tray Reservation) & Centralized English UI String Keys

- **Objective:** Upgrade `InventoryService` (backed by a pure C# `IInventoryService` port) to model all GDD §4 & §20.1 stock pools—including on-demand shelf/backroom reservation into the Lens Cutter tray, Morning Impulse Rack auto-refill, and bedtime box sweep—and create centralized English UI string constants (`UiStringKeys`) for touched presenters/adapters.
- **Source Decisions & GDD Citations:**
  - [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md)
  - [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](../wayfinder/tickets/WF-005-persistence-format-save-boundary-and-recovery.md)
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§2.1, 4, 7.2, 12, 17 (D17, D19), 20.1, 20.14
- **Affected Files & Systems:**
  - Create `Assets/Scripts/Runtime/Application/Ports/IInventoryService.cs`
  - Create `Assets/Scripts/Runtime/Application/UI/UiStringKeys.cs` (centralized English source strings per WF-009)
  - `Assets/Scripts/Runtime/Adapters/Inventory/InventoryService.cs` (implement `IInventoryService`; add `Backroom`, `ImpulseRack`, `ReservedInCutterTray` pools + Day 1 starter box initialization + Morning impulse refill)
  - `Assets/Scripts/Runtime/Inventory/{DeliverySpawner,DeliveryBox}.cs`, `Assets/Scripts/Runtime/Stations/Shelves/ShelfInteractable.cs`
- **Dependencies:** `IMP-004`, `IMP-010`.
- **Implementation Specifications & Pitfalls:**
  1. Model pools cleanly: `InTransit` (max 50 units/SKU/night), `Boxed` (up to 10 units/box; cutter heads 1-unit boxes mounting on 6-slot magnetic rack), `OnShelf` (6 slots/unit, 10 units/slot), `Backroom` (unlimited), `ImpulseRack` (3 slots, 10 units/slot), `ReservedOrders` (frame + lens per active order).
  2. On-hand stock = `OnShelf + Backroom`. Confirming Front Desk order reserves frame + lens (`OnShelf` first, then `Backroom`) into Cutter Tray; lens shatter draws spare same-SKU lens the same way; cancellation releases unconsumed items back to storage.
  3. Morning transition promotes `InTransit` to `Boxed` AND automatically refills `ImpulseRack` from `Backroom` up to 10 units/slot (D17). Day 1 initializes prepaid starter boxes: 5 Plastic Frames, 5 Clear Lenses, 1 Microfiber Cloth (`GDD §2.1`).
  4. Bedtime sweep unpacks any remaining floor/boxed units into `Backroom` (`GDD §12.3`).
- **Acceptance Criteria:**
  - Shelf-first reservation, spare-lens draw, cancel-to-stock release, Morning impulse auto-refill, and bedtime box sweep work deterministically and integrate with `GameStateSaveData`.
  - `UiStringKeys` provides English constants for Laptop Hub, HUD, and station prompts.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Adapters.Tests` (EditMode): `InventoryPoolFlowTests`:
    - `Given_StockOnShelfAndBackroom_When_OrderReserved_Then_ConsumesShelfBeforeBackroom`
    - `Given_ShatterWithSpareInBackroom_When_SpareDrawn_Then_SucceedsAndDecrementsBackroom`
    - `Given_ShatterWithNoSpare_When_OrderCancelled_Then_FrameReturnedToStorage`
    - `Given_BackroomAccessories_When_MorningStarts_Then_ImpulseRackAutoRefillsUpTo10PerSlot`
    - `Given_UnpackedFloorBoxes_When_BedtimeSweepRuns_Then_AllUnitsTransferredToBackroom`
- **Conditions for Completion:**
  - All `InventoryPoolFlowTests` pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-012` — Laptop Hub Cutover in `OpticalShop.unity` (`ShopPCStation`, `LaptopHubViewAdapter`, Limited Mode, Stock/Upgrades/Debt/Buyout)

- **Objective:** Wire `LaptopHubViewAdapter` and `ShopPCStation` into `Assets/Scenes/OpticalShop.unity`, enforce Open-phase Limited Mode, and connect all 5 Laptop tabs (`Price Matrix`, `Stock & Supplies`, `Financial Reports`, `Rival Intel & Sabotage`, `Shop Upgrades`) to real Domain/Application state and persistent `IShopProgressionRepository`.
- **Source Decisions & GDD Citations:**
  - [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md)
  - [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](../wayfinder/tickets/WF-005-persistence-format-save-boundary-and-recovery.md)
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§2, 3, 7.2, 8, 9, 10, 13, 20.1, 20.14
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Stations/ShopApp/ShopPCStation.cs` (open `LaptopHubViewAdapter` on `OnInteract`; remove inert stub and dead legacy `ProcessFrameSale`/`ProcessAccessoryPurchase` paths)
  - `Assets/Scripts/Runtime/Application/UI/{LaptopHubPresenter,ILaptopHubView,ViewModels}.cs`
  - `Assets/Scripts/Runtime/Application/UI/Tabs/{PriceMatrixTabPresenter,StockSuppliesTabPresenter,FinancialReportsTabPresenter,RivalIntelTabPresenter,ShopUpgradesTabPresenter}.cs`
  - `Assets/Scripts/Runtime/Adapters/UI/{LaptopHubViewAdapter,FpsHudViewAdapter}.cs` and `Assets/Scripts/Runtime/Adapters/UI/Tabs/*TabViewAdapter.cs`
  - `Assets/Scenes/OpticalShop.unity` (attach/wire `LaptopHubViewAdapter` UIDocument & `ShopPCStation` reference)
  - Create `Assets/Tests/UI/LaptopHubPresenterTests.cs` (`OpticalShop.Tests`) and `Assets/Tests/PlayMode/LaptopHubIntegrationTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-005`, `IMP-006`, `IMP-010`, `IMP-011`.
- **Implementation Specifications & Pitfalls:**
  1. **Open-Phase Limited Mode (D12):** When `DayPhase == Open`, Laptop opens without pausing clock/patience; disable Price edits, Stock orders, Debt repayment, Upgrade purchases, and Sabotage authorization; allow read-only inspection and Rival Intel `$100` Shady Contact Promoter dismissal.
  2. **`StockSuppliesTabPresenter`:** Fix `SubmitOrder` to call `IInventoryService.OrderItems` (displaying combined `OnShelf + Backroom` counts, enforcing 50-unit/SKU/night cap and Cutter T2/T3 prerequisite for Carbide/Diamond replacement heads), support emergency credit shortfall (`1.2x` Plastic/Clear only), and wire manual `OutstandingCreditDebt` repayment.
  3. **`ShopUpgradesTabPresenter`:** Replace in-memory `HashSet<string>` with `IShopProgressionRepository`. Include ALL GDD §§10, 13, 20.1 items: Cutter T2 (`$450`, Rep 2, grants 1 Carbide head), Cutter T3 (`$680`, Rep 3, grants 1 Diamond head), Repair Bench T2 (`$1,000`, Rep 4), 5 efficiency upgrades (`Auto-Phoropter $400 Rep 3`, `Smart Register $300 Rep 3`, `Auto-Feed Clamp $500 Rep 4`, `Digital Refractor $900 Rep 5 req Auto-Phoropter`, `Order Tablet $600 Rep 5`), seating expansions (`Lounge +2 seats $600 Rep 3`, `Luxury Sofa +2 seats $1,200 Rep 5 req Lounge`), extra shelf (`$120`, max 6 total), and 6 decorative fixtures (`$20–$150`).
  4. **`PriceMatrixTabPresenter`, `RivalIntelTabPresenter`, `FinancialReportsTabPresenter`:** Whole-dollar `$1` edits + `-10% Super Deal` / `+15% Margin` floor-rounded presets (impulse read-only at `P_sug`); D26 transient Authorize + `$100` Shady Contact + `$10,000` Buyout Deed (Rep 6 + 0% Vitality); Core Service Revenue vs Ancillary breakdown + `R_target` + XP history.
  5. Replace all mixed Italian strings on touched presenters and view adapters (`"CASSA:"`, `"Il carrello è vuoto"`, etc.) with English `UiStringKeys`.
  6. **Unity-CLI Scene Wiring:** Inspect and wire `LaptopHubViewAdapter`, its `UIDocument` references, and `ShopPCStation` in `Assets/Scenes/OpticalShop.unity` exclusively via `unity-cli` / Editor APIs (no manual raw `.unity` YAML edits).
- **Acceptance Criteria:**
  - Interacting with `ShopPCStation` or pressing `[Tab]` opens `LaptopHubViewAdapter` in `OpticalShop.unity`.
  - Limited Mode strictly blocks mutations during `DayPhase.Open` while keeping clock running.
  - Ordering stock enqueues `InTransit` deliveries arriving next Morning; upgrades persist across save/load and update `StoreCap`/station capabilities.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `LaptopHubPresenterTests`:
    - `Given_OpenPhase_When_LaptopOpened_Then_LimitedModeDisablesEditsAndAllowsShadyContact`
    - `Given_CartWithStock_When_Submitted_Then_DebitsWalletAndCallsInventoryOrderItems`
    - `Given_SeatingExpansionsPurchased_When_Queried_Then_PersistedAndStoreCapIncreases4To6To8`
    - `Given_Plus15MarginPreset_When_Applied_Then_RoundedDownSoBudgetConsciousNeverOverBudget`
  - `OpticalShop.PlayMode.Tests` (PlayMode): `LaptopHubIntegrationTests`:
    - `Given_OpticalShopScene_When_TabPressedOrShopPCInteracted_Then_LaptopHubOpensAndClosesCleanly`
- **Conditions for Completion:**
  - `LaptopHubPresenterTests` and `LaptopHubIntegrationTests` pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-013` — Day Cycle Controls (`[T]` Early Close, 540s Forced Cleanup, Basic `[Esc]` Pause Clock-Freeze & Bed Save/Rival Resolution)

- **Objective:** Implement `[T]` Early Close when all daily customers are cleared, 540s forced close cleanup (walkouts applied once + unfinished station items returned), basic `[Esc]` Pause menu freezing the clock in every phase, and full Night Bed sequence (Rival Resolution → box/workbench safety sweep → AdvanceDay/Morning attacks → Atomic Save).
- **Source Decisions & GDD Citations:**
  - [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md)
  - [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](../wayfinder/tickets/WF-005-persistence-format-save-boundary-and-recovery.md)
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§2, 5, 9, 12, 17 (D1, D15, D24), 20.10
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Domain/DayCycle/{DayCycle,DayCycleEvents}.cs`
  - `Assets/Scripts/Runtime/Application/UseCases/DayCycle/{OpenShopUseCase,TickOperationalClockUseCase,AdvanceDayUseCase}.cs` + create `TriggerEarlyCloseUseCase.cs` and `SleepAndAdvanceDayUseCase.cs`
  - `Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs` (Pause flag freezing `TickClockUseCase` and simulation ticks on `[Esc]`; `[T]` Early Close key handling)
  - `Assets/Scripts/Runtime/Adapters/UI/FpsHudViewAdapter.cs` (`"All daily customers cleared — Press [T] to Close Shop Early"` HUD prompt + basic `[Esc]` Pause overlay with Resume and Quit-with-unsaved-day confirmation)
  - `Assets/Scripts/Runtime/Stations/OfficeBed/OfficeBedStation.cs`, `DoorSign/DoorSignStation.cs`
  - `Assets/Tests/DayCycle/DayCycleDomainTests.cs` + new `Assets/Tests/PlayMode/DayCycleAndBedSavePlayModeTests.cs`
- **Dependencies:** `IMP-006`, `IMP-007`, `IMP-010`, `IMP-012`.
- **Implementation Specifications & Pitfalls:**
  1. **`[T]` Early Close:** Allowed only when `DayPhase == Open`, full Baseline Roster (minus Promoter-suppressed entries) has spawned, zero customers remain inside or in exterior queue, and no station interaction is active. Triggers immediate transition to `Night`, applies deferred level-ups, and plays `SoundCueId.ClosingBell`.
  2. **540s Forced Close:** At `480s`, stop spawns and begin 60s Grace Window (`ClosingBell`, `2x` patience). At `540s`, force all remaining interior/exterior customers to `ExitWalkoutState` (`-15 XP` once each), cancel unfinished station jobs returning unconsumed items to storage, close stations/register, apply deferred level-ups, and enter `Night`.
  3. **`[Esc]` Pause (D24):** Freezes operational clock, patience decay, and station timers in **every** phase (Morning, Open, Night). Shows Resume and Quit (with confirmation dialog warning that today's unsaved progress will be lost). Full Settings/Accessibility sub-panels remain deferred per WF-009.
  4. **Office Bed (`OfficeBedStation`) Sequence:** In `Night` phase: (1) Daily Rival Resolution (`ProcessOvernightRivalTurnUseCase` using snapshotted level + actual spawned counts + `SabotageCompletedToday`), (2) Bedtime floor-box sweep + `WorkbenchSafetyAdapter` station ejection, (3) `AdvanceDayUseCase` + Morning attack roll + Impulse Rack auto-refill, (4) Atomic `SaveGameUseCase` writing `save_slot_01.json` (so reloading resumes at Morning of the next saved day per GDD §20.10).
  5. **Graffiti / Incoming Rival Attack Stabilization Gate (`WF-009` Alignment):** Codebase inspection confirms `CleanGraffitiUseCase` exists on `GameCompositionRoot` and `FpsHudViewAdapter` displays `_graffitiAlert`, but zero scene interactables or UI buttons currently invoke `CleanGraffitiUseCase.Execute(...)` because 3D Graffiti decals, the 3D Sponge & Bucket, and the 3D Sidewalk Promoter NPC are deferred to a follow-on milestone per `WF-009` (Section 7). To prevent players from suffering permanent, unremovable `1.25x` patience decay and `-5 XP` checkout penalties from Day 2+ without inventing an out-of-scope UI button, gate **live** Morning incoming rival attack spawning in `OpticalShop.unity` behind a serialized `GameCompositionRoot` flag (`_enableLiveIncomingRivalAttacks = false` during Core Loop Stabilization). Keep `ProcessOvernightRivalTurnUseCase`, `CleanGraffitiUseCase`, `DismissBouncerUseCase`, and all Graffiti/Promoter domain rules 100% intact and verified in EditMode (and PlayMode-testable when toggled on).
- **Acceptance Criteria:**
  - `[T]` Early Close prompt appears only when eligible and skips cleanly to Night.
  - `[Esc]` freezes clock in all phases; Laptop Hub never freezes Open Shop clock.
  - Sleeping in Office Bed executes Rival Resolution, sweeps boxes/stations, advances day, and writes atomic save.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Tests` (EditMode): `DayCycleDomainTests`:
    - `Given_AllRosterClearedBefore480s_When_EarlyCloseTriggered_Then_TransitionsToNightImmediately`
    - `Given_540sElapsedWithRemainingCustomers_When_ForcedCloseRuns_Then_WalkoutsAppliedOnceAndItemsReturned`
    - `Given_GamePaused_When_UpdateTicks_Then_ClockAndPatienceDoNotAdvance`
  - `OpticalShop.PlayMode.Tests` (PlayMode): `DayCycleAndBedSavePlayModeTests`:
    - `Given_NightPhase_When_OfficeBedInteracted_Then_RivalResolvedDayAdvancedAndSaveFileWrittenAtomically`
- **Conditions for Completion:**
  - All `DayCycleDomainTests` and `DayCycleAndBedSavePlayModeTests` pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-014` — Interaction Raycast (`2.5m`) & Grid Placement (`0.5m` / `90°`, Economy Cost & `NavMeshObstacle` Reachability Validation)

- **Objective:** Align FPS interaction raycast distance to `2.5m` and upgrade `FurniturePlacementAddon` to `0.5m` grid snap, `90°` rotation, fixed-anchor protection, economy cost deduction, and `NavMeshObstacle` + reachability validation from entrance to all customer destinations.
- **Source Decisions & GDD Citations:**
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§5, 6, 17 (D13), 20.1, 20.8
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Framework/Addons/InteractionAddon.cs` (`raycastDistance = 2.5f`)
  - `Assets/Scripts/Runtime/Framework/Addons/FurniturePlacementAddon.cs` (`gridSize = 0.5f`, `90f` rotation steps, wallet debit replacing `// TODO`, `NavMeshObstacle` carving + `NavMesh.CalculatePath` reachability check, Night-phase placement guard, fixed-anchor exclusion)
  - `Assets/Scripts/Runtime/Framework/Placement/GridPlacement/FurnitureGhost.cs`
  - `Assets/Scenes/OpticalShop.unity` (verify Player prefab `InteractionAddon.raycastDistance` override and NavMesh destination markers)
  - Create `Assets/Tests/Adapters/GridSnapMathTests.cs` (`OpticalShop.Adapters.Tests`) and `Assets/Tests/PlayMode/PlacementNavMeshValidationTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-001`, `IMP-012`.
- **Implementation Specifications & Pitfalls:**
  1. Verify serialized prefab/scene field overrides on `InteractionAddon` in `OpticalShop.unity` (changing code default from `5f` to `2.5f` does not overwrite an existing serialized scene override). Perform all `.unity` scene and `.prefab` inspection/edits exclusively via `unity-cli` / Editor APIs (no manual raw YAML edits).
  2. `FurniturePlacementAddon`: snap floor X/Z to `0.5m` cells and Y rotation in `90°` increments; keep fixed anchors (Front Desk/Checkout Counter, Exam Chair, Lens Cutter, Repair Bench, Laptop, Office Bed) immovable.
  3. Validate placement with AABB overlap check + `NavMeshObstacle` reachability test (`NavMesh.CalculatePath` from shop entrance to counter, exam chair, waiting seats, and exterior queue point with `NavMeshPathStatus.PathComplete`, respecting `1.0m` clear corridor). Reject invalid placements with ghost red feedback and no wallet charge.
  4. On valid placement confirmation, debit wallet cost (`$120` extra shelf up to 6 max, or `$20–$150` decorative fixtures) and record placement coordinates/rotation in `IShopProgressionRepository` for persistence (`IMP-010`).
- **Acceptance Criteria:**
  - Player raycast range is `2.5m` in `OpticalShop.unity`.
  - Placement snaps to `0.5m` / `90°`, rejects path-blocking placements, debits cost on confirm, and saves layout state.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Adapters.Tests` (EditMode): `GridSnapMathTests.Given_WorldPosition_When_Snapped_Then_AlignsTo0_5mGridAnd90DegreeSteps`.
  - `OpticalShop.PlayMode.Tests` (PlayMode): `PlacementNavMeshValidationTests`:
    - `Given_ObstacleBlockingExamChairCorridor_When_PlacementValidated_Then_RejectedWithoutCharge`
    - `Given_ValidOpenCell_When_PlacementConfirmed_Then_DebitsWalletAndPersistsLayout`
- **Conditions for Completion:**
  - Both placement test suites pass locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-015` — Audio Contract Expansion (All 30 GDD §15 Cues, `AudioMixerGroup` Routing & Deduplicated `AudioCueDatabase`)

- **Objective:** Expand `SoundCueId` to all 30 Master GDD §15 `SoundDef_*` cues, add `AudioMixerGroup` channel routing to `AudioCueDatabase` and `UnityAudioAdapter`, clean up duplicate clip GUID entries in `AudioCueDatabase.asset`, and guarantee graceful fallback for unauthored clips.
- **Source Decisions & GDD Citations:**
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §15
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Application/Ports/IAudioPort.cs` (30 GDD §15 cues + existing auxiliary cues `Footstep`/`Eliminated`/`ExamCompletedChime`/`SleepSnore` preserved cleanly without breaking callers)
  - `Assets/Scripts/Runtime/Adapters/Audio/{AudioCueDatabase,UnityAudioAdapter}.cs` (`AudioMixerGroup` field per entry/channel routing onto playback `AudioSource`)
  - `Assets/Audio/AudioCueDatabase.asset` (deduplicate unintended duplicate clip bindings; wire mixer groups)
  - Create `Assets/Tests/Adapters/AudioDatabaseCompletenessTests.cs` (`OpticalShop.Adapters.Tests`)
- **Dependencies:** `IMP-001`, `IMP-002`.
- **Implementation Specifications & Pitfalls:**
  1. Ensure `SoundCueId` explicitly covers all 30 GDD §15 cues: `OccluderSlide`, `TrialLensInsert`, `AxisDialDetent`, `FocusPerfectTone`, `CutterHeadSnap`, `CutterHumOptimal`, `CutterScreechWorn`, `CutterShatter`, `RepairScrewDriver`, `RepairBendCreak`, `RepairPartSnap`, `RepairSlip`, `RepairComplete`, `DoorBellChime`, `ImpulsePick`, `CashDrop`, `CashDrawerKaChing`, `CoinPick`, `BillPick`, `POSBeep`, `ReceiptPrint`, `SecurityWhistle`, `SignFlip`, `ClosingBell`, `GraffitiScrub`, `SabotageSpray`, `SabotageGlue`, `SabotageLabelSwap`, `LevelUp`, `CustomerWalkout` (map/keep existing enum names such as `PatrolWhistle`/`GraffitiSpray` cleanly or alias without breaking existing `.asset` integer enum serialization!). **Check enum integer values in `AudioCueDatabase.asset` before adding new values—always append new enum members at the end or assign explicit integers so existing serialized `.asset` entries do not shift!**
  2. Route playback `AudioSource.outputAudioMixerGroup` using the entry's `AudioMixerGroup` (matching GDD §15 channels: `SFX_Stations/Snellen`, `Cutter`, `Repair`, `CashRegister`, `Maintenance`, `SFX_Ambience`, `SFX_Ambience/Exterior`, `SFX_UI`).
  3. Music stem layers (`GDD §20.15`) and authoring missing `.wav` SFX clips remain deferred per WF-009; `UnityAudioAdapter.PlayCue` must never throw on unmapped/null clips.
  4. **Unity-CLI Asset Rule:** Inspect and update `Assets/Audio/AudioCueDatabase.asset` (deduplicating clip bindings and assigning `AudioMixerGroup` references) exclusively via `unity-cli` / Editor APIs (no manual raw `.asset` YAML edits).
- **Acceptance Criteria:**
  - All 30 GDD §15 cues exist in `SoundCueId` without shifting existing serialized enum indices in `AudioCueDatabase.asset`.
  - `UnityAudioAdapter` routes cues through configured `AudioMixerGroup` and handles null clips gracefully.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.Adapters.Tests` (EditMode): `AudioDatabaseCompletenessTests`:
    - `Given_SoundCueIdEnum_When_CheckedAgainstGddSection15_Then_All30RequiredCuesPresent`
    - `Given_UnmappedOrNullClipCue_When_PlayCueCalled_Then_DoesNotThrow`
    - `Given_AudioCueEntryWithMixerGroup_When_Played_Then_RoutesThroughAssignedMixerGroup`
- **Conditions for Completion:**
  - **Checkpoint B reached:** `AudioDatabaseCompletenessTests` passes locally and all Phase 2 tests are green; `TEST_MATRIX.md` and `STATUS.md` updated.

---

## 6. Phase 3 — Station-by-Station & Roster Main-Scene Cutover (PlayMode Verified)

### `IMP-016` — Snellen Eye Exam Cutover in `OpticalShop.unity` (Strangler Delegation & Remove Direct Exam Payout)

- **Objective:** Refactor `SnellenTestStation` and its step/session wrappers in `OpticalShop.unity` to delegate rules to instance-scoped `OpticalShop.Domain.Stations.Snellen.SnellenExamSession`, enforce GDD §20.3 tolerances and Sloppy Fit rules, and remove the erroneous `$250`/`$100` exam-chair direct cash/XP payout.
- **Source Decisions & GDD Citations:**
  - [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md)
  - [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md)
  - [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md)
  - [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md)
  - [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md)
  - Master GDD §§3, 7.1, 10, 20.3
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Stations/SnellenTest/{SnellenTestStation,SnellenTestData,Session/SnellenTestSession,Session/SnellenTestStepRunner,Session/WheelDetentInput,Data/SnellenTestConfig}.cs`
  - `Assets/Scenes/OpticalShop.unity` (verify `SnellenTestStation` & `SnellenTestConfig` references)
  - Retire `Assets/Scripts/Runtime/Adapters/Stations/{SnellenStationBridge,SnellenTestDriver}.cs` (only after PlayMode tests pass; note explicit approval gate in `AGENTS.md` if deleting `.cs` files)
  - Create `Assets/Tests/PlayMode/SnellenStationPlayModeTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-009`, `IMP-012`, `IMP-015`.
- **Implementation Specifications & Pitfalls:**
  1. **Critical WF-003 Fix:** Remove `ProcessSaleUseCase.Execute(..., TransactionType.EyeExam)` (`$250`/`$100`) and direct XP grant from `SnellenTestStation.HandleTicketGenerated`. Exam awards `$0` at the chair and attaches `ExamResult` (`PerfectFit` / `SloppyFit`, measured Rx) to the customer's order for Checkout.
  2. Delegate target Rx generation, Sphere/Cyl/Axis step progression, mod-180° axis math, `Auto-Phoropter` / `Digital Refractor` pre-sets, and Perfect/Sloppy evaluation to instance-scoped `SnellenExamSession` (eliminating static `SnellenTestSession.Active` singleton and static events per WF-006, and replacing legacy `1.50 D` / `5°` / fail-on-miss config).
  3. Trigger `SoundCueId.OccluderSlide`, `TrialLensInsert`, `AxisDialDetent`, and `FocusPerfectTone` via `IAudioPort`.
  4. **Unity-CLI Asset Rule:** Inspect and update `SnellenTestStation` / `SnellenTestConfig` references in `Assets/Scenes/OpticalShop.unity` (and any `.asset`/`.prefab`) exclusively via `unity-cli` / Editor APIs (no raw YAML edits).
- **Acceptance Criteria:**
  - Completing Snellen exam awards `$0` and `0 XP` at the exam chair, never fails on Sloppy Fit, and passes `ExamQuality` forward to Cutter/Checkout.
  - `SnellenTestSession.Active` static singleton is retired.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.PlayMode.Tests` (PlayMode): `SnellenStationPlayModeTests`:
    - `Given_CustomerInExamChair_When_PerfectExamCompleted_Then_WalletAndXpUnchangedAtChairAndTicketMarkedPerfectFit`
    - `Given_CustomerInExamChair_When_SloppyExamCompleted_Then_ExamSucceedsAndMarksSloppyFit`
- **Conditions for Completion:**
  - `SnellenStationPlayModeTests` passes locally; `SnellenStationBridge`/`SnellenTestDriver` retired cleanly; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-017` — Lens Cutter Cutover in `OpticalShop.unity` (`TestinaHead`, Stress Brake, Auto-Reserved Tray & Spare Retry)

- **Objective:** Strangler-migrate `LensCutterStation` in `OpticalShop.unity` to delegate to instance-scoped `OpticalShop.Domain.Stations.Cutter.LensCutterSession` with `TestinaHead` (`15/12/10`), magnetic rack swaps, T2/T3 `[Space]` stress brake, auto-reserved tray loading, spare-lens retry / `ExitNeutral` fallback, and patience freeze signaling.
- **Source Decisions & GDD Citations:**
  - [WF-001](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md), [WF-004](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md), [WF-006](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md), [WF-007](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md), [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§4, 6, 7.2, 10, 17 (D5, D14, D19), 20.4
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Stations/LensCutter/{LensCutterStation,LensCutterSession,LensCutterConfig,GlassesItemData}.cs`
  - `Assets/Scenes/OpticalShop.unity` (verify `LensCutterStation` & magnetic head rack references)
  - Retire `Assets/Scripts/Runtime/Adapters/Stations/{LensCutterStationBridge,LensCutterTestDriver}.cs` after PlayMode verification (obtain explicit user approval per `AGENTS.md` before deleting `.cs` files)
  - Create `Assets/Tests/PlayMode/LensCutterStationPlayModeTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-009`, `IMP-011`, `IMP-012`, `IMP-015`, `IMP-016`.
- **Implementation Specifications & Pitfalls:**
  1. Remove static `LensCutterSession.Active`, legacy `dS/dt` thermal model, tier `1..2` clamp, and erroneous `1.5x` Perfect Fit multiplier in legacy `LensCutterSession.cs`.
  2. Auto-load the customer's reserved Frame + Lens from `IInventoryService` order tray (respecting `Auto-Feed Clamp` load/unload speed) rather than requiring manual box/part pickup insertion.
  3. Wire 6-slot magnetic head rack (`TestinaHead` Steel/Carbide/Diamond), yellow/red wear LEDs (`50%`/`<20%`), `CutterHeadSnap`, `CutterHumOptimal`, `CutterScreechWorn`, and `CutterShatter`.
  4. On shatter: draw spare same-SKU lens automatically from `IInventoryService`; if none on hand, return undamaged frame to stock and transition customer to `ExitNeutralState` (`0 XP`).
  5. Broadcast cutter-interaction active/inactive state so all `WaitingForGlassesState` customers freeze patience (`0 u/s`) while cutting and resume (`1.0 u/s`) on exit.
  6. **Unity-CLI Asset Rule:** Inspect and update `LensCutterStation` / `LensCutterConfig` / magnetic rack wiring in `Assets/Scenes/OpticalShop.unity` (and `.asset`/`.prefab`) exclusively via `unity-cli` / Editor APIs (no raw YAML edits).
- **Acceptance Criteria:**
  - Cutter consumes 1 `TestinaHead` use per cut (including shatters), handles T2/T3 stress & `[Space]` brake, freezes waiting-for-glasses patience during active interaction, and retries/cancels cleanly on shatter.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.PlayMode.Tests` (PlayMode): `LensCutterStationPlayModeTests`:
    - `Given_ReservedTrayOrder_When_CutCompletes_Then_HeadDurabilityDecrementsAndGlassesReadyForCheckout`
    - `Given_WaitingForGlassesCustomer_When_PlayerEntersCutter_Then_PatienceFrozenUntilExit`
    - `Given_ShatterWithoutSpareLens_When_CutFails_Then_FrameReturnedAndCustomerExitsNeutral`
- **Conditions for Completion:**
  - `LensCutterStationPlayModeTests` passes locally; `LensCutterStationBridge`/`LensCutterTestDriver` retired; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-018` — Repair Bench Cutover in `OpticalShop.unity` (Two-Strike Tolerance, Tiered Fees, T2 Ultrasonic & Register Routing)

- **Objective:** Strangler-migrate `RepairWorkbenchStation` in `OpticalShop.unity` to instance-scoped `OpticalShop.Domain.Stations.Repair.RepairBenchSession`, enforcing Two-Strike Tolerance, `$20/$25/$35` tiered fees, 1st-attempt bullseye bonuses, T2 `+30%` zones + `+$10` Ultrasonic surcharge, and routing completed repair customers to Checkout Register instead of paying at the bench.
- **Source Decisions & GDD Citations:**
  - [WF-001](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md), [WF-004](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md), [WF-006](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md), [WF-007](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md), [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§3, 7.3, 17 (D4), 20.5
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Stations/RepairWorkbench/{RepairWorkbenchStation,RepairWorkbenchSession,RepairWorkbenchConfig,RepairTaskType}.cs`
  - `Assets/Scenes/OpticalShop.unity` (verify `RepairWorkbenchStation` references)
  - Retire `Assets/Scripts/Runtime/Adapters/Stations/{RepairBenchStationBridge,RepairBenchTestDriver}.cs` after PlayMode verification (obtain explicit user approval per `AGENTS.md` before deleting `.cs` files)
  - Create `Assets/Tests/PlayMode/RepairBenchStationPlayModeTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-009`, `IMP-012`, `IMP-015`, `IMP-017`.
- **Implementation Specifications & Pitfalls:**
  1. Retire static `RepairWorkbenchSession.Active` and Single Attempt Rule.
  2. Support all 3 GDD §7.3 minigames: Loose Screw (`[E]` hold torque), Bent Frame (`[Space]` 2 passes per attempt, 2nd pass `15%` faster), Broken Arm (Rep 2+, 6-arm Bench Caddy selection + `[E]` pin).
  3. **Critical WF-004 Fix:** Remove direct wallet credit from `RepairWorkbenchStation`; on 1st or 2nd attempt success, attach repair outcome (`TaskType`, `IsFirstAttemptBullseye`, `HasUltrasonicT2`) to the customer and transition them to `[CheckoutCashRegisterState]`. On 2nd-attempt miss, transition to `[ExitAngryState]` (`$0`, `-5 XP`).
  4. Play `RepairScrewDriver`, `RepairBendCreak`, `RepairPartSnap`, `RepairSlip`, and `RepairComplete` cues.
  5. **Unity-CLI Asset Rule:** Inspect and update `RepairWorkbenchStation` / `RepairWorkbenchConfig` references in `Assets/Scenes/OpticalShop.unity` (and `.asset`/`.prefab`) exclusively via `unity-cli` / Editor APIs (no raw YAML edits).
- **Acceptance Criteria:**
  - 1st-attempt miss triggers `RepairSlip` and allows immediate 2nd attempt; 2nd-attempt miss exits angry (`-5 XP`).
  - Successful repairs route to Checkout Register with correct `$20/$25/$35`, 1st-attempt bullseye, and T2 Ultrasonic flags.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.PlayMode.Tests` (PlayMode): `RepairBenchStationPlayModeTests`:
    - `Given_RepairCustomer_When_FirstMissesAndSecondSucceeds_Then_RoutesToCheckoutWithBaseFee`
    - `Given_RepairCustomer_When_SecondAttemptMisses_Then_TransitionsToExitAngryWithMinus5Xp`
- **Conditions for Completion:**
  - `RepairBenchStationPlayModeTests` passes locally; `RepairBenchStationBridge`/`RepairBenchTestDriver` retired; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-019` — Checkout Counter & Cash Register Cutover in `OpticalShop.unity` (Replace `BowlComponent` Autocomplete)

- **Objective:** Replace `BowlComponent` autocomplete and `DeskTransactionManager`'s legacy `1.5x` multiplier in `OpticalShop.unity` with `CashRegisterSession` + `FinalizeCashRegisterCheckoutUseCase` (dual-channel Cash/POS, `$50..10¢` tactile drawer + `Smart Register`, `45%/65%` impulse add-on, Sloppy Fit discount, and single Checkout Wallet/XP authority).
- **Source Decisions & GDD Citations:**
  - [WF-001](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md), [WF-003](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md), [WF-004](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md), [WF-007](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md), [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§3, 5, 7.1, 7.4, 10, 17 (D6, D16, D20), 20.9
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Stations/CustomerDesk/{CustomerDeskStation,DeskTransactionManager,BowlComponent}.cs`
  - `Assets/Scripts/Runtime/Application/UseCases/Stations/FinalizeCashRegisterCheckoutUseCase.cs`
  - `Assets/Scenes/OpticalShop.unity` (wire Cash Register controls/UI & Countertop Impulse Rack binding on `CustomerDeskStation`)
  - Retire `Assets/Scripts/Runtime/Adapters/Stations/{CashRegisterStationBridge,CashRegisterTestDriver}.cs` after PlayMode verification (obtain explicit user approval per `AGENTS.md` before deleting `.cs` files)
  - Create `Assets/Tests/PlayMode/CashRegisterCheckoutPlayModeTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-009`, `IMP-011`, `IMP-012`, `IMP-015`, `IMP-016`, `IMP-017`, `IMP-018`.
- **Implementation Specifications & Pitfalls:**
  1. Remove `BowlComponent` instant-autocomplete payment and `DeskTransactionManager` `1.5x` Perfect Fit multiplier.
  2. Wire Front Desk order confirmation (including `Order Tablet` efficiency upgrade pre-fill) and Checkout Cash Register:
     - `30%` Card/POS (`POSBeep`, 2s completion) / `70%` Cash (`CashDrop`, `CashDrawerKaChing`, `$50..10¢` bills/coins, `CoinPick`/`BillPick`, `[RMB]` remove last bill/coin or exit if empty, `[Q]` exit preserving tray, `[E]` Print Receipt `ReceiptPrint`, `Smart Register` one-click exact change).
     - Impulse roll (`45%` base / `65%` Perfect Fit / `0%` Accepted Markup or empty rack; decrement `IInventoryService` Impulse Rack on pickup + `ImpulsePick`).
     - Apply Sloppy Fit discount (GDD §7.1 D16), `+50%` Perfect Fit tip (eligible prices only), `+25%` 1st-attempt Perfect Repair tip, and `+$10` Ultrasonic surcharge (excluded from tips and `CoreServiceRevenue`).
     - Record Core Service Revenue vs Ancillary Revenue, Graffiti `-5 XP` checkout penalty (if active), Super Deal checkout count (for 3-Super-Deal Promoter dismissal), and credit Wallet + Reputation XP strictly here.
  3. **Unity-CLI Asset Rule:** Inspect and update `CustomerDeskStation` / Cash Register / Impulse Rack wiring in `Assets/Scenes/OpticalShop.unity` (and `.prefab`) exclusively via `unity-cli` / Editor APIs (no raw YAML edits).
- **Acceptance Criteria:**
  - Checkout is the single authority for optical & repair Wallet revenue, tips, impulse sales, and service XP.
  - Exact change can always be assembled; `[RMB]` and `[Q]` behave per GDD §5.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.PlayMode.Tests` (PlayMode): `CashRegisterCheckoutPlayModeTests`:
    - `Given_PerfectFitFairPriceOpticalOrder_When_CheckedOutWithCash_Then_CreditsBasePlus50PercentTipAnd25Xp`
    - `Given_SloppyFitOrder_When_CheckedOut_Then_AppliesD16DiscountAndZeroTip`
    - `Given_RepairWithT2Ultrasonic_When_CheckedOut_Then_Adds10SurchargeExcludedFromTipAndCoreRevenue`
    - `Given_SmartRegisterOwned_When_Triggered_Then_AssemblesExactChangeInOneClick`
- **Conditions for Completion:**
  - `CashRegisterCheckoutPlayModeTests` passes locally; `CashRegisterStationBridge`/`CashRegisterTestDriver` retired; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-020` — Customer Roster, Dynamic Pool Capacity (`4→6→8`), Day 1 Scripted 3 Customers & Tick-Driven FSM Cutover in `OpticalShop.unity`

- **Objective:** Replace `CustomerManager`'s infinite `WaitForSeconds` spawn loop and `CustomerWorkflowController`'s legacy rules in `OpticalShop.unity` with `DailyRosterScheduler.Tick(deltaTime)`, `ShopCapacityTracker` (`4→6→8`), Day 1 scripted 3 customers, and `OpticalShop.Domain.Customers.Customer` delegation.
- **Source Decisions & GDD Citations:**
  - [WF-001](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md), [WF-004](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md), [WF-006](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md), [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - Master GDD §§2, 2.1, 6, 7.3, 8, 17 (D7, D9–D11, D18), 20.2
- **Affected Files & Systems:**
  - `Assets/Scripts/Runtime/Customers/{CustomerManager,CustomerWorkflowController,NPCDispatchHandler}.cs`
  - `Assets/Scripts/Runtime/Customers/Data/{CustomerRequest,CustomerRequestGenerator}.cs`
  - `Assets/Scripts/Runtime/Customers/Patience/CustomerPatience.cs`, `Domain/Services/PatienceDecayCalculator.cs`
  - `Assets/Scripts/Runtime/Customers/FSM/{CustomerStateMachine,CustomerStates,QueueAtLobbyChairState,WaitingForGlassesState}.cs`
  - `Assets/Scripts/Runtime/Stations/LobbyChair/LobbyChairStation.cs`, `Queue/CustomerQueue.cs`
  - `Assets/Scenes/OpticalShop.unity` (verify exterior queue point, 2 starter waiting seats, and +2 Lounge / +2 Luxury Sofa anchor slots)
  - Create `Assets/Tests/PlayMode/CustomerRosterAndCapacityPlayModeTests.cs` (`OpticalShop.PlayMode.Tests`)
- **Dependencies:** `IMP-007`, `IMP-013`, `IMP-016`, `IMP-017`, `IMP-018`, `IMP-019`.
- **Implementation Specifications & Pitfalls:**
  1. Remove `CustomerManager.SpawnRoutine()` infinite `WaitForSeconds` loop and fixed `maxConcurrentCustomers = 4`; drive spawning from `DailyRosterScheduler.Tick(Time.deltaTime)` inside `OpenShop` phase.
  2. Delegate `CustomerRequestGenerator` and `CustomerStateMachine` transitions to `CustomerGenerator` and `Domain.Customers.Customer` (retiring `RequestType.SnellenTest`, standalone `AccessoryPurchase`, and `IsFashionFrame`; fixing `2.0x` standing and `1.5x` graffiti legacy multipliers to `1.4/2.0/2.8` standing, `1.0` seated, `1.25x` graffiti, `1.20x` blocked lanes, `2.0x` closing grace).
  3. Wire `ShopCapacityTracker` (`StoreCap = 4 -> 6 -> 8` from `IShopProgressionRepository` seating expansions) and exterior queue overflow + interior stand-aside waiting.
  4. Wire `ExitWalkout` (`-15 XP` + `SoundCueId.CustomerWalkout`), `ExitNeutral` (`0 XP`), `ExitAngry` (`-5 XP`), `ExitSatisfied`, and Day 1 scripted first 3 customers (C1 Loose Screw repair, **no impulse**; C2 Sphere-only Fair Price Cash, **no impulse**; C3 Fair Price + guaranteed Microfiber Cloth impulse + Card/POS).
  5. **Unity-CLI Asset Rule:** Inspect and update exterior queue point, starter waiting seats, and +2 Lounge / +2 Luxury Sofa anchor slots in `Assets/Scenes/OpticalShop.unity` (and `.prefab`) exclusively via `unity-cli` / Editor APIs (no raw YAML edits).
- **Acceptance Criteria:**
  - Zero infinite `WaitForSeconds` spawn loops or `UnityEngine.Random` gameplay decisions remain in `CustomerManager` / `CustomerRequestGenerator`.
  - Day 1 spawns scripted 3 customers + 2 normal customers (`5` total); capacity expands to `6` and `8` only when Lounge / Luxury Sofa are purchased.
- **Required Tests (EditMode / PlayMode):**
  - `OpticalShop.PlayMode.Tests` (PlayMode): `CustomerRosterAndCapacityPlayModeTests`:
    - `Given_Day1OpenShop_When_SimulatedClockTicks_Then_SpawnsScripted3Then2MoreWithin450s`
    - `Given_StoreCap4_When_5CustomersArrive_Then_5thWaitsInExteriorQueueUntilSlotOpens`
    - `Given_LoungePurchased_When_OpenShopStarts_Then_InteriorCapacityIncreasesTo6`
    - `Given_OutOfStockFrames_When_CustomerEntersFrontDesk_Then_TransitionsToExitNeutralWithZeroXp`
- **Conditions for Completion:**
  - `CustomerRosterAndCapacityPlayModeTests` passes locally; `TEST_MATRIX.md` and `STATUS.md` updated.

---

### `IMP-021` — Main-Scene Cutover (`EditorBuildSettings.asset`), Unused TestDriver Retirement & End-to-End Core Loop PlayMode Verification

- **Objective:** Promote `Assets/Scenes/OpticalShop.unity` as the sole enabled scene in `ProjectSettings/EditorBuildSettings.asset`, retire remaining manual `*TestDriver` / `*TestRunner` MonoBehaviours superseded by automated tests, and execute full end-to-end PlayMode verification across the entire core loop.
- **Source Decisions & GDD Citations:**
  - [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md)
  - [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md)
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md)
  - `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md`
- **Affected Files & Systems:**
  - `ProjectSettings/EditorBuildSettings.asset` (`Assets/Scenes/OpticalShop.unity` `enabled: 1`; `Assets/Scenes/TestScenes/TestScene_Customers.unity` `enabled: 0`)
  - Retire manual test drivers replaced by automated PlayMode tests (`Assets/Scripts/Runtime/Adapters/Audio/AudioTestRunner.cs`, `DayCycle/DayCycleTestRunner.cs`, `Components/PhysicalStockTestDriver.cs` — confirm explicit user approval before deleting any scene/asset per `AGENTS.md`)
  - Create `Assets/Tests/PlayMode/FullDayCoreLoopSmokeTests.cs` (`OpticalShop.PlayMode.Tests`)
  - Update `docs/roadmap/TEST_MATRIX.md` and `docs/roadmap/STATUS.md`
- **Dependencies:** `IMP-013`, `IMP-014`, `IMP-015`, `IMP-020`.
- **Implementation Specifications & Pitfalls:**
  1. **Unity-CLI Build Settings Rule:** Update `ProjectSettings/EditorBuildSettings.asset` exclusively via `unity-cli` / Editor API (`EditorBuildSettings.scenes`) so `Assets/Scenes/OpticalShop.unity` is the sole enabled scene. Keep `Assets/Scenes/TestScenes/*.unity` disabled/absent from `EditorBuildSettings.asset` (`WF-007`); do not delete scenes or `.cs` drivers without explicit user approval (`AGENTS.md`).
  2. `FullDayCoreLoopSmokeTests` loads `Assets/Scenes/OpticalShop.unity` in PlayMode with a fixed `GameCompositionRoot` seed and verifies an end-to-end Day 1 cycle: Morning starter boxes → Door Sign `OPEN` → Customer 1 Repair (`$20` + Register) → Customer 2 Optical (Snellen Sphere + Steel Cutter + Cash Register) → Customer 3 Optical (Snellen + Cutter + POS + Microfiber Impulse) → `[T]` Early Close (or remaining customers + `[T]`) → Night Laptop inspection → Office Bed atomic save (`save_slot_01.json`) → clean reload into Day 2 Morning with preserved cash, XP, and stock.
  3. Confirm zero missing script references, zero console errors/exceptions, and frame rate uncapped (`targetFrameRate != 10`).
- **Acceptance Criteria:**
  - `OpticalShop.unity` is the sole enabled production scene in `EditorBuildSettings.asset`.
  - All 3 test tiers (`OpticalShop.Tests`, `OpticalShop.Adapters.Tests`, `OpticalShop.PlayMode.Tests`) execute and pass 100% locally after final edits.
- **Required Tests (EditMode / PlayMode):**
  - Full run of `OpticalShop.Tests` (EditMode)
  - Full run of `OpticalShop.Adapters.Tests` (EditMode)
  - Full run of `OpticalShop.PlayMode.Tests` (PlayMode), including `FullDayCoreLoopSmokeTests.Given_OpticalShopScene_When_FullDay1CoreLoopExecutedAndSaved_Then_ReloadsDay2MorningWithPreservedState`
- **Conditions for Completion:**
  - **Checkpoint C reached:** All three test suites green locally, `TEST_MATRIX.md` updated with observed pass counts across every row, `STATUS.md` marked Core Loop Stabilization complete.

---

## 7. Explicitly Deferred / Out-of-Scope Milestones (Post-Stabilization)

The following items are **strictly out of scope** for this roadmap (`IMP-001`–`IMP-021`) per `WF-007`, `WF-008`, `WF-009`, and Master GDD §§20.10 & 20.13. Future sessions must **not** implement them while executing `IMP-001`–`IMP-021`:

| Deferred Area | Source Decision / GDD | Readiness Left by This Roadmap |
|---|---|---|
| **3D Night Stealth, Guard Patrol & Sabotage Nodes** (flashlight cone `0.5s`/`60°`/`10m`, 3D exterior Spray/Glue/LabelSwap nodes) | [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md); GDD §§8, 20.6 | Domain D26 authorization/completion/catch rules & `SabotageCompleted` persistence ready (`IMP-006`, `IMP-010`) |
| **3D Morning Graffiti Decals/Sponge & Sidewalk Promoter NPC** | [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md); GDD §§8, 20.6 | Domain graffiti `1.25x`/`-5 XP`, Promoter `30%` suppression, `$100` Shady Contact & 3-Super-Deal dismissal ready (`IMP-006`, `IMP-007`); live Morning attack spawning gated off via `_enableLiveIncomingRivalAttacks = false` during stabilization (`IMP-013`) |
| **Day 1 Diegetic Checklist UI, Progressive Onboarding Popups & Buyout Ending / Free Play Screen** | [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md); GDD §§2.1, 20.12, 20.13 | Day 1 scripted 3 customers, `Day1TutorialFlags`, and `BuyoutComplete` save flag & free-play rival disable ready (`IMP-006`, `IMP-010`, `IMP-020`) |
| **EN/IT Localization Tooling & Full Settings / Accessibility UI Panels** | [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md); GDD §§20.10, 20.11, 20.14 | Centralized English `UiStringKeys` ready for table extraction (`IMP-011`, `IMP-012`); basic `[Esc]` Pause implemented (`IMP-013`) |
| **Music Stem Layers, Final SFX `.wav` Authoring & 12×3 NPC / DoF / 11-Event Bark Art Content** | [WF-009](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md); GDD §§15, 20.14, 20.15 | 30-cue `SoundCueId` + `AudioMixerGroup` contract with null-clip fallback ready (`IMP-015`) |
| **Level 4–5 SKU/Archetype Weight Retuning (Candidate A2 / Candidate C)** | [WF-008](../wayfinder/tickets/WF-008-level-4-balance-and-catalog-simulation.md); GDD §20.16, Addendum v5.2 | `EconomyBalanceSimulationTests` locks baseline GDD §20.16 first; retuning awaits prototype playtests |
| **Cloud CI Pipeline (GitHub Actions / Unity Runner Licensing)** | [WF-007](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md) | Local-first verification across all 3 test tiers established (`IMP-002`, `IMP-021`) |
| **Post-MVP Exclusions & Third-Party/Quarantined Folders** (gamepad, multi-slot saves, rent/wages, `Assets/OthersAssets/**`, `Assets/Plugins/**`, `Assets/_Quarantine~/**`) | `WF-001`–`WF-009`; GDD §§20.10, 20.13 | Untouched |
