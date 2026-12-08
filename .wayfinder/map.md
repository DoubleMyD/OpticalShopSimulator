# Map: Technical Architecture & Subsystem Decomposition (GDD v3.0 Clean Architecture)

## Destination

A complete, production-grade Clean Architecture specification, modular test scene suite, and unified production game loop in `OpticalShop.unity`, verifying all GDD v3.0 core gameplay, station minigames, audio matrix, UI Toolkit presenters, and physical interactions.

## Notes

- **Architecture Patterns:** Clean Architecture (Uncle Bob), Hexagonal Architecture (Ports & Adapters), Domain-Driven Design (DDD).
- **Core Principle:** Strict separation of pure C# domain logic (zero UnityEngine dependencies) from Unity presentation/lifecycle adapters (MonoBehaviours, NavMesh, URP, AudioMixer).
- **Modular Test Strategy:** Every modular subsystem is proven and verified in its own dedicated Unity test scene (`Assets/Scenes/TestScenes/`) with minimal visual clutter and direct debug test harnesses before final integration into `OpticalShop.unity`.
- **Primary Source of Truth:** `Documents/master_gdd_merged_v3_0.md`.
- **Skills to consult:** `architecture-patterns`, `wayfinder`.

## Decisions so far

- [D-Arch-001: Architectural Baseline](tickets/arch-001-clean-core-decoupling.md): Adopt 4-layer Clean Architecture with pure C# Domain Aggregates, explicit Ports, and compile-time isolation (`noEngineReferences: true`).
- [D-Arch-002: Macro Loop Orchestration](tickets/arch-002-macro-loop-and-phase-orchestration.md): Pure C# `DayCycle` aggregate with 480s Open timer, 60s Closing Grace window, and decoupled transition use cases.
- [D-Arch-003: Customer AI & Perception Engine](tickets/arch-003-customer-ai-fsm-and-perception.md): Pure C# `Customer` aggregate with 7-state FSM, Pre-Service Price Sensitivity Gate, Archetypes, and Environmental Patience Sensors.
- [D-Arch-004: Station Minigame Sessions](tickets/arch-004-station-minigame-framework.md): Pure C# `IStationSession` framework across Snellen (3-phase, sloppy fit), Lens Cutter (wear & shatter), Repair Bench (3 tasks, single attempt), and Cash Register (dual-channel POS/Cash).
- [D-Arch-005: Economy & Progression Engine](tickets/arch-005-economy-pricing-progression.md): Pure C# `Wallet` with bankruptcy protection, `PricingMatrix` with sensitivity evaluation, `ReputationEngine` (Levels 1-6) with GDD v3.0 XP rules, and `UnlockMatrix`.
- [D-Arch-006: Sabotage & Rival Systems](tickets/arch-006-sabotage-and-rival-systems.md): Pure C# `RivalShop` aggregate (100% to 0% Vitality, 4 states), 4 sabotage operations with patrol detection/bribes ($0 balance citation), and overnight attack generation (graffiti/bouncer).
- [D-Arch-007: Persistence & Workbench Safety](tickets/arch-007-persistence-and-serialization.md): Atomic JSON persistence with `.tmp` swap semantics, multi-subsystem `GameStateSaveData` DTOs, and automatic Lens Cutter slot clearance on bed sleep.
- [D-Arch-008: UI Toolkit MVP (Laptop Hub & HUD)](tickets/arch-008-ui-toolkit-laptop-and-hud-mvp.md): Model-View-Presenter (MVP) architecture decoupling UXML/USS visual layout from domain state across FPS HUD and all 5 Laptop Hub tabs.
- [D-Arch-009: Unity Adapters & Composition Root](tickets/arch-009-unity-adapters-and-composition-root.md): Scene-level `GameCompositionRoot` wiring pure C# domain, repositories, event bus, and storage ports into the Unity lifecycle.
- [D-Arch-010: UI Toolkit View Adapters](tickets/arch-010-ui-toolkit-view-adapters.md): Unity 6 UI Toolkit `UIDocument` adapters implementing passive views for FPS HUD and all 5 Laptop Hub management tabs.
- [D-Arch-011: Station MonoBehaviour Bridges](tickets/arch-011-station-monobehaviour-bridges.md): Station interaction bridges connecting physical 3D scene GameObjects to pure C# `IStationSession` instances.
- [D-Arch-012: Legacy Deprecation & Scene Migration](tickets/arch-012-legacy-deprecation-and-scene-migration.md): Non-breaking migration roadmap using `GameCompositionRoot` with backward-compatible facades for `PhaseManager`, `CoreDirector`, and `StationRegistry`.
- [D-Arch-013: Delivery Box Snapping & Stock Physicalization](tickets/arch-013-delivery-box-snapping-and-stock-physicalization.md): Physical delivery boxes spawning outside shop during Morning Phase, unpacking flow, and shelf slot preview grid snapping via `PhysicalStockAdapter`.
- [D-Arch-014: Automated Domain Test Harness](tickets/arch-014-automated-domain-test-harness.md): Headless pure C# automated test harness validating 100% of domain invariants across Day Cycle, Economy, Customer AI, Minigames, Rival Sabotage, and Persistence.
- [D-Arch-015: Audio Matrix & SoundDef System](tickets/arch-015-audio-matrix-and-sounddef-system.md): ScriptableObject audio database (`AudioCueDatabase`) mapping `SoundCueId` to clips with volume and pitch modulation, routing all 17 GDD Section 15 cues through Unity AudioMixer channels.
- [D-Arch-016: Visual Animation Blend Trees & Station Mechanics](tickets/arch-016-visual-animation-blend-trees-and-station-mechanics.md): Reactive `CustomerAnimationAdapter` translating domain FSM states and patience into Animator parameters (`IsWalking`, `IsSitting`, `HappyReaction`, `AngryReaction`, `IsAgitated`) and station mechanical feedback.
- [D-Arch-017: Scene Composition Root & Playmode Integration](tickets/arch-017-scene-composition-and-e2e-playtest-verification.md): Scene binding workflow wiring `GameCompositionRoot`, `UIDocument` views, station bridges, and physical stock spawner in `OpticalShop.unity`.
- [D-Arch-018: Audio Cue Database & Audio Test Scene](tickets/arch-018-test-scene-audio-cue-database.md): Created and populated `AudioCueDatabase.asset` with all 17 GDD Section 15 cues, and established live-verified `TestScene_Audio.unity` with AudioMixer SFX routing and `AudioTestRunner`.
- [D-Arch-019: Day Cycle & Macro Loop Test Scene](tickets/arch-019-test-scene-day-cycle-macro-loop.md): Verified full Morning -> Open (480s) -> Closing Grace (60s) -> Night -> Bed Atomic Save & Day 2 transition in `TestScene_DayCycle.unity` with `FpsHudViewAdapter`.
- [D-Arch-020: Snellen Eye Exam Station Test Scene](tickets/arch-020-test-scene-snellen-exam-station.md): Verified 3-phase exam, 10° detent axis dial, Sloppy Fit (added `IsSloppyFit` to `Prescription`, tolerance eval in `FinalizePrescription()`; D4 bonus waiver enforced downstream via `IsPerfectFit`; domain tests assert sloppy + perfect flags).
- [D-Arch-021: Lens Cutter Station Test Scene](tickets/arch-021-test-scene-lens-cutter-station.md): Verified spindle spin, Green/Yellow/Red wear LEDs (100/33/0%), 75% shatter risk on exhausted head, tool swap reset in `TestScene_LensCutter.unity`.
- [D-Arch-022: Cash Register & Checkout Counter Test Scene](tickets/arch-022-test-scene-cash-register-checkout.md): Verified dual-channel checkout (POS 1-tap, cash exact-change drawer), `SaleCompletedDomainEvent` on bus, `"Resto non corrisponde all'importo dovuto"` negative validation, wallet +$135/+$65 credit in `TestScene_CashRegister.unity` (24/24 live checks).
- [D-Arch-023: Repair Bench Station Test Scene](tickets/arch-023-test-scene-repair-bench-station.md): Verified 3 repair micro-tasks (LooseScrew 0.40–0.60, BentFrame 0.45–0.55, BrokenArm ≥ 0.85), strict Single Attempt Rule (no double credit/penalty), wallet +$25 & reputation ±5 XP per outcome in `TestScene_RepairBench.unity` (23/23 live checks).
- [D-Arch-024: Customer NPC & Animation State Machine Test Scene](tickets/arch-024-test-scene-customer-npc-animations.md): Verified Pre-Service Price Sensitivity Gate (OverBudget $120 > BudgetMax $101.25 → ExitAngry; FairPrice/SuperDeal/AcceptedMarkup categories), seated patience decay 1.0 u/s + depletion → ExitAngry, `CustomerAnimationAdapter` animator param bridging (`IsWalking`/`IsSitting`/`IsAgitated`/`ExitAngry`/`ExitSatisfied`), and NavMesh pathing to all waypoints in `TestScene_Customers.unity` (47/47 live checks).
- [D-Arch-025: Physical Stock & Shelf Slot Grid Snapping Test Scene](tickets/arch-025-test-scene-physical-stock-shelf-snapping.md): Verified Night → Morning delivery box spawn at `SidewalkDropZone`, `PickupAddon` pickup & unbox into 4-slot `DisplayShelf` `ItemReceptacle`, kinematic frame snapping, `PhysicalStockAdapter` per-slot occupancy tracking (1–4), and 4-slot capacity enforcement in `TestScene_PhysicalStock.unity` (16/16 live checks).
- [D-Arch-026: Laptop Hub UI Toolkit Test Scene](tickets/arch-026-test-scene-laptop-hub-ui-toolkit.md): Created `Assets/UI/UXML/Laptop/LaptopHub.uxml`, added `[Tab]`/`[Esc]` toggle to `LaptopHubViewAdapter`, built `TestScene_LaptopHub.unity`, and verified all 5 MVP tabs (Price Matrix, Stock & Supplies, Financial Reports, Rival Intel, Shop Upgrades) in Play mode (34/34 live checks).
- [D-Arch-028: Master Scene Composition Root & Legacy Coexistence](tickets/arch-028-master-scene-composition-root.md): Wired `[CompositionRoot]` (`GameCompositionRoot` + `AudioCueDatabase.asset` + `AudioSource`) in `OpticalShop.unity` coexisting cleanly with `CoreDirector` and `PhaseManager` (16/16 Play-mode checks).

## Frontier (Takeable Now: Master Scene Integration Pieces)
- [Arch-029: Customer Domain-to-Scene Bridge, Agitation & Animator Wiring](tickets/arch-029-master-scene-customer-bridge-and-agitation.md): Bind `CustomerAnimationAdapter` to scene customers, wire 25% patience agitation + `City F Animator.controller` `IsAgitated` transitions + patience billboard, and strip conflicting `Blocks.Gameplay` patience comps.
- [Arch-030: Master Scene Station Bridges & Audio Routing](tickets/arch-030-master-scene-station-bridges.md): Attach & wire Snellen, Lens Cutter, Repair Bench, and Cash Register bridges + SFX audio routing onto existing `OpticalShop.unity` stations.
- [Arch-031: Master Scene Physical Stock, Restock Queue & Shelf Integration](tickets/arch-031-master-scene-physical-stock-integration.md): Wire `PhysicalStockAdapter`, `SidewalkDropZone`, `PickupAddon` on `CPlayerCapsule`, shelf `ItemReceptacle` slots, and connect `StockSuppliesTabPresenter` orders to morning deliveries.
- [Arch-032: Master Scene UI Toolkit HUD & Laptop Hub Integration](tickets/arch-032-master-scene-ui-toolkit-integration.md): Bind `FpsHudViewAdapter` and `LaptopHubViewAdapter` (`LaptopHub.uxml`), handle cursor/input locking on `[Tab]`/`[Esc]`, and fix locale-safe price parsing.

## Blocked (Pending Prerequisites)
- [Arch-027: Master Scene OpticalShop Integration & E2E Loop](tickets/arch-027-master-scene-opticalshop-integration.md) *(blocked by Arch-029..032)*: Wire Door Sign (`Morning -> Open`), `OfficeBed` sleep (`Night -> Day 2 Morning` + atomic `.tmp` save + cutter safety clear), and run full Day 1 → Day 2 E2E playtest.

## Not yet specified

*(All major architectural subsystems, adapters, audio matrices, station bridges, and modular test scenes are now fully specified)*

## Out of scope

- Real-time multiplayer or cloud network synchronization.
- Complex physics ragdolls or non-casual ophthalmic eye surgery simulations.
