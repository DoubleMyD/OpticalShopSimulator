# Map: Technical Architecture & Subsystem Decomposition (GDD v3.0 Clean Architecture)

## Destination

A complete, production-grade Clean Architecture specification, module decomposition, and migration roadmap bridging GDD v3.0 into high-cohesion, low-coupling C# domain models, use cases, and Unity adapters—eliminating legacy technical debt.

## Notes

- **Architecture Patterns:** Clean Architecture (Uncle Bob), Hexagonal Architecture (Ports & Adapters), Domain-Driven Design (DDD).
- **Core Principle:** Strict separation of pure C# domain logic (zero UnityEngine dependencies) from Unity presentation/lifecycle adapters (MonoBehaviours, NavMesh, URP, AudioMixer).
- **Primary Source of Truth:** `Documents/master_gdd_merged_v3_0.md`.
- **Legacy Context:** `assets/scripts/Runtime` (contains obsolete God singletons, tightly coupled FSMs, and missing GDD v3.0 systems).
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

## Frontier (Takeable Now)

- Live scene smoke test and editor playmode profile validation in `OpticalShop.unity`.

## Not yet specified

*(All major architectural subsystems, adapters, audio matrices, and animation bridges from GDD v3.0 are fully specified and decoupled)*

## Out of scope

- Real-time multiplayer or cloud network synchronization.
- Complex physics ragdolls or non-casual ophthalmic eye surgery simulations.
