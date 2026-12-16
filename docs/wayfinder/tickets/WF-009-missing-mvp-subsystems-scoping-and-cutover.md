# WF-009 — Sequence missing MVP subsystems and main-scene cutover

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](WF-001-dual-architecture-unification-strategy.md), [WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1](WF-004-core-loop-and-station-mechanics-fidelity.md)
- Blocks: none

## Question
Which currently missing or disconnected GDD MVP subsystems belong in the immediate architectural stabilization scope versus subsequent feature milestones, and in what order should main-scene (`OpticalShop.unity`) cutover happen?

## Context
Audit of `Assets/Scripts` and `Assets/Scenes/OpticalShop.unity` found the following MVP features specified in Master GDD v5.1 either disconnected from `OpticalShop.unity` or not yet implemented:
1. **Laptop Hub scene wiring & Limited Mode:** `LaptopHubViewAdapter` is not attached in `OpticalShop.unity`, `ShopPCStation.OnInteract` is currently an inert stub (`// 13: laptop panel inert until 17`), `StockSuppliesTabPresenter.SubmitOrder` does not call `InventoryService.OrderItems`, `ShopUpgradesTabPresenter` omits the 5 efficiency upgrades / 2 seating expansions / furniture and stores purchases only in an in-memory `HashSet<string>`, and Open-phase Limited Mode (disabling price edits/purchases/upgrades while clock runs) is not enforced.
2. **Night Stealth, Guard Patrol & Incoming Rival Attacks (3D gameplay):** No District Security Guard patrol/flashlight-cone (`0.5s` LOS, 60°, 10m), no 3D exterior Sabotage Nodes (Spray Paint, Glue Entrance, Swap Display Lenses) with transient authorization flags, no Morning Exterior Graffiti decals/Sponge scrubbing, and no Sidewalk Promoter NPC (`30%` suppression + 3 Super Deal dismissal).
3. **Day 1 Onboarding & Early Close / Pause / Settings / Ending:** No Day 1 diegetic checklist or scripted first 3 customers, no `[T]` Early Close prompt, no `[Esc]` Pause menu (which freezes clock in every phase per GDD §5/§20.10) or Settings menu, and no Commercial Buyout ending/Free Play screen (GDD §20.13).
4. **Placement & Navigation Validation:** `FurniturePlacementAddon` uses `0.25m` grid and `45°` rotation (GDD §20.8: `0.5m` and `90°`), leaves economy cost as `// TODO`, and lacks `NavMeshObstacle` carving + entrance-to-destination reachability validation (GDD §6). `InteractionAddon.raycastDistance` is `5f` (GDD §5: `2.5m`).
5. **Audio Matrix & Routing (`SoundCueId`, `AudioCueDatabase.asset`, `UnityAudioAdapter`):** `SoundCueId` has 21 values vs 30 `SoundDef_*` cues in GDD §15 (missing e.g. `OccluderSlide`, `Repair_*`, `ImpulsePick`, `CashDrop`, `SignFlip`, `ClosingBell`, `GraffitiScrub`, `Sabotage_*`, `LevelUp`, `CustomerWalkout`), `AudioCueDatabase.asset` duplicates clip GUIDs across distinct cues, `UnityAudioAdapter` lacks `AudioMixerGroup` channel routing, and GDD §20.15 music layers do not exist.
6. **Localization, Accessibility & Barks:** No EN/IT string tables (codebase currently mixes Italian and English strings directly in UI adapters/presenters), no colorblind palettes or shape cues, no subtitles/sound indicators, and no 11-event bark catalog (GDD §20.11, §20.14).

## Resolution
**Approved MVP Subsystem Scope Boundary & Main-Scene Cutover Sequence (2026-12-16):**
1. **Scope Boundary (Core Loop & Architectural Stabilization vs Follow-On Feature Milestones):**
   - **In scope for this stabilization roadmap:** Pure C# Domain/Application alignment, `[Serializable]` `JsonUtility` persistence + atomic `.tmp`/`File.Replace`/`.bak` recovery, `IRandomProvider` + `Tick(deltaTime)` determinism, three-tier EditMode/PlayMode test assemblies, and full `Assets/Scenes/OpticalShop.unity` main-scene cutover of existing core systems: compile-time typed `GameCompositionRoot`, `LaptopHubViewAdapter` + `ShopPCStation` + Open-phase Limited Mode + working Stock/Upgrades/Debt/Buyout flows, finite Baseline Roster + `4->6->8` pool capacity, all 4 stations (Snellen, Lens Cutter, Repair Bench, Cash Register), `[T]` Early Close, basic `[Esc]` Pause clock-freeze, `2.5m` interaction raycast, `0.5m` / `90°` NavMesh-reachability-validated placement, and the 30-cue `SoundCueId` contract with `AudioMixerGroup` routing.
   - **Deferred to follow-on feature/content milestones (`Out of scope` for this map):** Brand-new 3D exterior Night Stealth / District Security Guard patrol & flashlight cone, 3D exterior Sabotage Nodes, physical Morning Graffiti decals/Sponge & Sidewalk Promoter NPC scenes, Day 1 diegetic UI onboarding & Buyout ending/Free Play UI screens, EN/IT Localization string-table tooling, full Settings & Accessibility UI panels, music stem layers, and 12×3 NPC model/DoF shader/bark/SFX asset authoring (keeping Domain ports and state hooks ready for them).
2. **Bottom-Up Verified Cutover Order:**
   - **Phase 1 — Foundation, Rules & Persistence (EditMode Verified):** Compile-time `.asmdef` boundary ([WF-001](WF-001-dual-architecture-unification-strategy.md)), `IRandomProvider` & `Tick(deltaTime)` determinism ([WF-006](WF-006-determinism-and-controllable-time-randomness.md)), three-tier test assemblies ([WF-007](WF-007-test-infrastructure-and-execution-workflow.md)), `SItemCatalog` / `CatalogRegistry` / `UnlockMatrix` alignment ([WF-002](WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md)), Wallet / Reputation / Price Gate / Rival Domain rules ([WF-003](WF-003-economy-reputation-and-rival-balance-reconciliation.md)), and Schema v1 atomic persistence + bedtime safety sweep ([WF-005](WF-005-persistence-format-save-boundary-and-recovery.md)).
   - **Phase 2 — Laptop Hub, Day Cycle & Placement Cutover:** Wire `LaptopHubViewAdapter` + `ShopPCStation` + Limited Mode + `InventoryService` stock ordering + persistent upgrades/expansions + `[T]` Early Close + `[Esc]` Pause clock-freeze + `2.5m` raycast + `0.5m`/`90°` NavMesh-validated placement + 30-cue `UnityAudioAdapter` mixer routing in `OpticalShop.unity`.
   - **Phase 3 — Station-by-Station & Roster Cutover (PlayMode Verified):** Strangler-migrate Snellen -> Lens Cutter -> Repair Bench -> Checkout Cash Register -> Customer Roster/Capacity ([WF-004](WF-004-core-loop-and-station-mechanics-fidelity.md)) in `OpticalShop.unity`, retiring unused `*StationBridge` and `*TestDriver` scripts as automated PlayMode smoke tests pass, and enable `OpticalShop.unity` as the sole production scene in `EditorBuildSettings.asset`.
3. **UI String & Audio Port Conventions During Stabilization:** Use English source strings (matching GDD §20.14) via centralized string keys/constants on touched presenters and UI adapters so future EN/IT table extraction requires no logic rework, and expand `SoundCueId` to all 30 GDD §15 cues with `AudioMixerGroup` channel routing and graceful null-clip fallback before final SFX asset authoring.

**Rationale:** Keeps the effort tightly aligned with the Wayfinder destination (architectural clarity, reproducibility, automated testability, and core-loop reliability without speculative scope creep), orders execution so pure C# rules and persistence are locked in EditMode before touching `OpticalShop.unity`, and leaves clean ports for subsequent 3D stealth, content, audio, and localization milestones.

## Evidence
- Master GDD Sections 2.1, 5, 6, 8, 10, 14, 15, 20.6, 20.8, 20.10–20.15
- `Assets/Scenes/OpticalShop.unity`
- `Assets/Scripts/Runtime/Stations/ShopApp/ShopPCStation.cs`
- `Assets/Scripts/Runtime/Adapters/UI/LaptopHubViewAdapter.cs`
- `Assets/Scripts/Runtime/Application/UI/Tabs/StockSuppliesTabPresenter.cs`, `ShopUpgradesTabPresenter.cs`
- `Assets/Scripts/Runtime/Framework/Addons/FurniturePlacementAddon.cs`, `InteractionAddon.cs`
- `Assets/Scripts/Runtime/Application/Ports/IAudioPort.cs`, `Assets/Audio/AudioCueDatabase.asset`, `Assets/Scripts/Runtime/Adapters/Audio/UnityAudioAdapter.cs`
