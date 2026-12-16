# Project Status — Optical Shop Simulator

**Last updated:** 2026-12-16  
**Current branch:** `Clean-Architecture-Unification`  
**Phase:** Implementation Roadmap generated — implementation has NOT yet begun (awaiting user review and approval)

## Current State
- **Implementation Roadmap:** Generated [`IMPLEMENTATION_ROADMAP.md`](IMPLEMENTATION_ROADMAP.md) (3 bottom-up phases, 21 autonomous tasks `IMP-001`–`IMP-021`, translating all 9 approved Wayfinder tickets `WF-001`–`WF-009` and Master GDD v5.1/v5.2). **No implementation has started**, and no code, scenes, prefabs, assets, tests, or `ProjectSettings` have been modified.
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
- **Test verification:** Existing EditMode tests remain **unexecuted** (Unity Editor `PID 31996` lock).

## Frontier Tickets (Available Next)
_None. All 9 Wayfinder decision and research tickets are resolved and closed._

## Next Step
Review and approve [`IMPLEMENTATION_ROADMAP.md`](IMPLEMENTATION_ROADMAP.md) before starting Phase 1 (`IMP-001`). Implementation has not yet begun.
