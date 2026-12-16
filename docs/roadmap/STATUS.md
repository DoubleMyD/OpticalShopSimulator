# Project Status — Optical Shop Simulator

**Last updated:** 2026-12-16  
**Current branch:** `Clean-Architecture-Unification`  
**Phase:** Phase 1 — Foundation, Rules & Persistence (`IMP-001` complete; awaiting authorization for `IMP-002`)

## Current State
- **Implementation Roadmap:** [`IMPLEMENTATION_ROADMAP.md`](IMPLEMENTATION_ROADMAP.md) (3 bottom-up phases, 21 tasks `IMP-001`–`IMP-021`) is approved.
- **Completed Tasks:**
  - **`IMP-001` — Unify Runtime Assembly Boundary, Remove Composition Reflection & Fix 10 FPS Cap** (`completed`, 2026-12-16):
    - Moved `OpticalShop.Adapters.asmdef` to `Assets/Scripts/Runtime/OpticalShop.Adapters.asmdef` (GUID `04521af08d79b694eb3b4f79278d15ec` preserved) and `StationHighlight.cs` to `Assets/Scripts/Presentation/StationHighlight.cs` (GUID `586ee958a29c0ab43b814ef73aacb5db` preserved) via `unity-cli` `move_asset`.
    - Added `Assets/Core/Scripts/Runtime/OpticalShop.Adapters.asmref` and `Assets/UI/Scripts/OpticalShop.Adapters.asmref` while keeping `OpticalShop.Domain.asmdef`, `OpticalShop.Application.asmdef`, and `OpticalShop.Tests.asmdef` at `noEngineReferences: true` and `OpticalShop.Adapters.asmdef` at `autoReferenced: true`.
    - Eliminated all `Type.GetType` / `Assembly-CSharp` reflection and untyped `object` casts in `GameCompositionRoot.cs` and `FpsHudViewAdapter.cs`, removed `Application.targetFrameRate = 10` from `GameCompositionRoot.cs`, resolved `ItemCategory` `CS0104` collisions with explicit global/domain aliases (preserving `LegacyItemEnums.cs`), and cleaned up redundant consumer casts across runtime, UI, and editor scripts.
    - Verified clean compilation across all assemblies via `unity command recompile` (`compilationFailed: false`, `0` compile errors, `17` compiler warnings).
- **Resolved tickets:**
  - [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](../wayfinder/tickets/WF-001-dual-architecture-unification-strategy.md) (`closed`, 2026-12-13) — Approved incremental strangler delegation, compile-time asmdef typing without reflection, and `OpticalShop.unity` as the primary build scene.
  - [WF-002 — Establish single source of truth for catalog, pricing, and unlocks](../wayfinder/tickets/WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md) (`closed`, 2026-12-13) — Approved `SItemCatalog` SOs aligned to GDD §§4 & 13, non-erasing `CatalogRegistry` merge, 2 frame variants per tier, `lens_bluecut` typo fix, and metadata-driven `UnlockMatrix`.
  - [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](../wayfinder/tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md) (`closed`, 2026-12-13) — Approved strict Master GDD v5.1/v5.2 compliance for Wallet, ReputationEngine, Price Gate, Snellen exam checkout-only payout, LuxOptic Corp, catalog-derived `R_target`, D26 sabotage, and Morning attack rules.
  - [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](../wayfinder/tickets/WF-004-core-loop-and-station-mechanics-fidelity.md) (`closed`, 2026-12-13) — Approved full GDD v5.1 alignment for Baseline Roster, `4->6->8` capacity, Snellen + Sloppy Fit, `TestinaHead` stress cutter, 2-strike `$20/$25/$35` repair bench, and Cash Register + impulse checkout.
  - [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](../wayfinder/tickets/WF-005-persistence-format-save-boundary-and-recovery.md) (`closed`, 2026-12-13) — Approved `[Serializable]` public-field DTOs for `JsonUtility`, `persistentDataPath/save_slot_01.json` + `.tmp`/`File.Replace`/`.bak` recovery, full GDD §12 Schema v1 state, and real `WorkbenchSafetyAdapter` + bedtime box sweep.
  - [WF-006 — Establish deterministic random streams and controllable simulation time](../wayfinder/tickets/WF-006-determinism-and-controllable-time-randomness.md) (`closed`, 2026-12-16) — Approved Domain-scoped `IRandomProvider`, explicit `Tick(deltaTime)` timers (removing gameplay `WaitForSeconds` coroutines and `targetFrameRate = 10`), and instance-backed `ICatalogProvider` / instance-scoped station sessions.
  - [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](../wayfinder/tickets/WF-007-test-infrastructure-and-execution-workflow.md) (`closed`, 2026-12-16) — Approved three-tier test layout (`OpticalShop.Tests`, `OpticalShop.Adapters.Tests`, `OpticalShop.PlayMode.Tests`), `OpticalShop.unity`-only Build Settings (`TestScene_*` via `EditorSceneManager`), and local-first verification with deferred cloud CI.
  - [WF-009 — Sequence missing MVP subsystems and main-scene cutover](../wayfinder/tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md) (`closed`, 2026-12-16) — Approved Core Loop & Architectural Stabilization scope boundary, 3-phase bottom-up cutover sequence in `OpticalShop.unity`, English source-key strings, and 30-cue `SoundCueId` + `AudioMixerGroup` routing (deferring new 3D stealth/content/UI authoring to follow-on milestones).
  - [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](../wayfinder/tickets/WF-008-level-4-balance-and-catalog-simulation.md) (`closed`, 2026-12-16) — Verified GDD §20.16 across 75,000 simulated days/level (`Lv4 50.9%`, `Lv5 58.1%`), documented Candidate A2 / C tuning options, and approved keeping GDD §20.2 baseline weights + `F=0.90` during code stabilization.
- **Test verification:** Baseline EditMode suite (`OpticalShop.Tests`) executed via `unity command run_tests --mode EditMode` on Unity `6000.4.3f1`: **24/24 passed, 0 failed, 0 skipped** (`5.13s`). Outdated v3.0 assertions were left unmodified per `IMP-001` and are scheduled for reconciliation in `IMP-005`, `IMP-006`, and `IMP-009`. `OpticalShop.Adapters.Tests` and `OpticalShop.PlayMode.Tests` are not yet scaffolded (`IMP-002`).

## Frontier Tickets (Available Next)
_None. All 9 Wayfinder decision and research tickets are resolved and closed._

## Next Step
Authorize execution of **`IMP-002` — Scaffold Three-Tier Test Assemblies & Local Test Execution Workflow** in [`IMPLEMENTATION_ROADMAP.md`](IMPLEMENTATION_ROADMAP.md).
