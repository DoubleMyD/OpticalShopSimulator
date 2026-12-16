# Optical Shop Simulator — Wayfinder Map

## Destination
Bring the existing Optical Shop Simulator codebase to a state that is architecturally understandable, reproducible, automatically testable and reliable, while preserving working systems and avoiding unnecessary rewrites.

## Notes
- The Master GDD (`docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md`) is authoritative for intended game behavior and tuning values.
- Follow `AGENTS.md`, `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md`, `docs/project/OPTICAL_SHOP_TEST_PROFILE.md`, and `docs/wayfinder/WAYFINDER_TRACKER.md`.
- This map is for decisions and investigations only; do not implement code changes or resolve more than one non-research ticket per session.
- Use descriptive ticket titles in prose and links; never cite bare ticket IDs without their title.

## Decisions so far
- [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](tickets/WF-001-dual-architecture-unification-strategy.md): Use incremental strangler delegation from `OpticalShop.unity` MonoBehaviours to pure C# `Domain`/`Application` classes (retiring unused `*StationBridge` duplicates per station), eliminate `Type.GetType` reflection via compile-time asmdef wiring, and make `OpticalShop.unity` the primary enabled scene.
- [WF-002 — Establish single source of truth for catalog, pricing, and unlocks](tickets/WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md): Use `SItemCatalog` SOs aligned to GDD §§4 & 13 exact costs/whole-dollar `P_sug`/unlocks (non-erasing merge with `testina_*`/`buyout_deed`), keep 2 visual frame variants per tier, fix `lens_bluecat` -> `lens_bluecut`, and drive `UnlockMatrix` from item metadata.
- [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](tickets/WF-003-economy-reputation-and-rival-balance-reconciliation.md): Align Wallet (`$250`, shortfall `1.2x` debt), ReputationEngine (no de-leveling, Night-deferred level-up, `-25 XP` patrol, `+5/+8/+5` repair XP), Price Gate (`<=0.90` SuperDeal, `-15` units Markup, exclude impulse), Snellen exam (`$0` direct payout), Rival (`LuxOptic Corp`, catalog-derived `R_target`, D26 sabotage, cooldown/weights) strictly to Master GDD v5.1/v5.2.
- [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](tickets/WF-004-core-loop-and-station-mechanics-fidelity.md): Adopt full GDD v5.1 rules for Baseline Roster (`5..16`), `4->6->8` StoreCap, mandatory Snellen exam + Sloppy Fit at Checkout, `TestinaHead` + T2/T3 stress cutter, 2-strike `$20/$25/$35` repair bench, and Cash Register + impulse checkout.
- [WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery](tickets/WF-005-persistence-format-save-boundary-and-recovery.md): Use `[Serializable]` public-field DTOs for `JsonUtility`, save to `persistentDataPath/save_slot_01.json` with `.tmp` -> `File.Replace` + `.bak` recovery, persist full GDD §12 Schema v1 state, and implement real `WorkbenchSafetyAdapter` + bedtime box sweep.
- [WF-006 — Establish deterministic random streams and controllable simulation time](tickets/WF-006-determinism-and-controllable-time-randomness.md): Move `IRandomProvider` to `OpticalShop.Domain.Common` (single seeded provider for all gameplay rules), drive all gameplay timers via explicit `Tick(deltaTime)` (removing gameplay `WaitForSeconds` coroutines and `Application.targetFrameRate = 10`), and isolate `CatalogRegistry` / station sessions from mutable static state.
- [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](tickets/WF-007-test-infrastructure-and-execution-workflow.md): Adopt a three-tier test layout (`OpticalShop.Tests` pure C# EditMode, `OpticalShop.Adapters.Tests` Unity EditMode, `OpticalShop.PlayMode.Tests`), keep only `OpticalShop.unity` in `EditorBuildSettings` (loading `TestScene_*.unity` via `EditorSceneManager` and retiring `*TestDriver` scripts), and verify locally while deferring cloud CI.
- [WF-009 — Sequence missing MVP subsystems and main-scene cutover](tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md): Scope this effort to Core Loop & Architectural Stabilization in `OpticalShop.unity` via a 3-phase bottom-up cutover (EditMode foundation/rules/persistence -> Laptop Hub/Limited Mode/Early Close/Pause/NavMesh placement/30-cue Audio port -> Snellen/Cutter/Repair/Register/Roster PlayMode cutover) with centralized English string keys; defer new 3D Night Stealth/Guard, 3D Graffiti/Promoter scenes, Onboarding/Ending UI, EN/IT Localization, Settings/Accessibility UI, and art/music authoring to follow-on milestones.
- [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](tickets/WF-008-level-4-balance-and-catalog-simulation.md): Verified GDD §20.16 across 75,000 simulated days/level (Lv4 `50.9%`, Lv5 `58.1%` vs `65–80%` target due to `25.5%` Acetate share) and quantified tuning candidates; keep GDD §20.2 weights + `F=0.90` during code stabilization (locked by `EconomyBalanceSimulationTests`) and defer parameter retuning to post-stabilization prototype playtests.

## Not yet specified
- **Concrete implementation roadmap (`docs/roadmap/IMPLEMENTATION_ROADMAP.md`):** All 9 Wayfinder tickets are resolved; ordered task breakdown with dependencies, acceptance criteria, and verification steps is ready to be generated upon user prompt (`AGENTS.md`).

## Out of scope
- Changing or overriding Master GDD constants, formulas, or design rules merely to make existing outdated tests pass (`AGENTS.md`).
- Broad architectural rewrites or deleting existing scenes/assets/systems without explicit user approval.
- Post-MVP features explicitly excluded by Master GDD Sections 20.10 and 20.13 (gamepad controls, multi-slot save management UI, rent/wage expenses, additional competitors beyond LuxOptic Corp, post-buyout progression beyond Free Play).
- Cleanup, format-sweeping, or refactoring of third-party assets (`Assets/OthersAssets/**`, `Assets/Plugins/**`) and quarantined artifacts (`Assets/_Quarantine~/**`) unless explicitly requested.
- Cloud CI pipeline setup (GitHub Actions / runner licensing), deferred beyond this local stabilization effort per [WF-007 — Define test assembly layout, EditMode/PlayMode boundaries, and execution workflow](tickets/WF-007-test-infrastructure-and-execution-workflow.md).
- Follow-on MVP feature and content milestones deferred beyond architectural stabilization per [WF-009 — Sequence missing MVP subsystems and main-scene cutover](tickets/WF-009-missing-mvp-subsystems-scoping-and-cutover.md): 3D exterior Night Stealth / Security Guard patrol & Sabotage Nodes, physical 3D Graffiti decals/Sponge & Sidewalk Promoter NPC scenes, Day 1 diegetic UI onboarding & Buyout ending/Free Play UI, EN/IT Localization string-table package, full Settings & Accessibility UI panels, music stem layers, and 12×3 NPC model/DoF shader/bark/SFX asset authoring.
- Post-stabilization Level 4–5 SKU/archetype weight retuning (candidate profiles documented in [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](tickets/WF-008-level-4-balance-and-catalog-simulation.md)), deferred until prototype playtests per Master GDD Addendum v5.2.

## Open tickets

### Frontier (unblocked, open, unclaimed)
_None. All 9 Wayfinder tickets are resolved and closed._

### Blocked (waiting on upstream tickets)
_None._
