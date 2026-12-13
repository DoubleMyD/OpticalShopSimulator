# 02 — Event bus migration strategy: which events become IDomainEvent, what stays SO

Type: grilling
Status: resolved
Assignee: Claude (main session, 2026-12-09)

## Question

Three event mechanisms coexist:
1. **GameEvent ScriptableObject bus** (11 classes, 36 assets, 64 serialized fields across 16 scripts, 76 Register/Unregister sites, ~33 Raise sites) — includes Input events (22 assets wired into `CPlayerCapsule.prefab` + main scene, raised by `CInputHandler`) and UI events (cursor focus, minigame confirm/cancel).
2. **Static C# events** (~20 declarations: PhaseManager.OnPhaseChanged/OnDayChanged, LensCutterSession, RepairWorkbenchSession/Station, SnellenTestSession).
3. **UnityDomainEventBus** (clean, typed IDomainEvent, test-scene-only usage so far).

Decide:

1. Is `UnityDomainEventBus` the sole surviving bus? What is the target for static C# events (domain events via bus, or stay as pure-C# events)?
2. Do input events (`GameEvents/Input`, raised by CInputHandler from Unity Input System) become IDomainEvents, or stay SO-based (Unity-input-specific, arguably infrastructure)? Same question for UI events (cursor focus, minigame input).
3. What is the migration order — events that gate other tickets first (PhaseManager static events gate 05; EconomyManager.OnWalletChanged gates 09/13)?
4. Do GameEvent assets referenced in scenes/prefabs need inspector re-wiring during migration, or does the bus replace them at runtime (dual-fire bridge)?

## Resolution (2026-12-09, grilling — user confirmed all)

Standing preference applied: polished solutions over minimum-diff.

1. **Sole bus** — `UnityDomainEventBus` is the sole surviving mechanism. All static C# events (PhaseManager.OnPhaseChanged/OnDayChanged, LensCutterSession, RepairWorkbenchSession/Station, SnellenTestSession, etc.) become `IDomainEvent` types on the bus. No single-consumer-local exceptions unless provably zero external consumers (see 9).

2. **Input/UI events** — raw Unity Input System / UI stay adapter-side. CInputHandler raises clean-side domain events (`InteractRequestedDomainEvent`, etc.) on the bus; the SO asset layer dies. UI events (cursor focus, minigame confirm/cancel) same treatment. Consumers subscribe typed, never ScriptableObjects.

3. **Migration order** — (a) PhaseManager static events → bus (gates 05), (b) EconomyManager.OnWalletChanged → bus (gates 09/13), (c) remaining static events, (d) GameEvent input/UI assets last (biggest rewire surface, touches 17).

4. **No bridge** — incremental per-subsystem migration. Each subsystem switches subscriber + raiser to the bus in the same move. No dual-fire bridge; assets deleted when last raiser/subscriber migrates (quarantine per policy).

5. **Station session events** — new IDomainEvents per station domain (Domain/Stations/{Cutter,Repair,Snellen} dirs exist). Session objects stay pure-C# but their notifications go on the bus so adapters (UI, audio) subscribe typed. Pattern = DayCycleEvents.cs. All 23 needed domain events already exist clean-side (incl. WalletBalanceChangedDomainEvent, CustomerStateChangedDomainEvent, LensCut* per Domain/Stations/Cutter).

6. **PhaseManager retirement** — retire it. Legacy raise-sites republish via clean use cases (DoorSign→OpenShopUseCase, OfficeBed sleep→AdvanceDay, ClockPhaseBridge→PhaseChangedDomainEvent subscriber). 05 becomes a migration checklist, not a design debate.

7. **Execution scope** — event migration rides inside subsystem tickets (05, 07, 08, 09, 10, 11, 12 each move their own events). No separate AFK task ticket. Revisit only if findings show static-event count exceeding subsystem-ticket absorption.

8. **Quarantine uniform** — GameEvent .asset files AND the 11 GameEvent classes are quarantined (moved to archive folder, excluded from runtime asmdefs), never deleted. 18 decides the archive path.

9. **Static event retirement** — a static C# event retires only when zero consumers remain (legacy OR clean); retirement rides inside the ticket moving the last consumer. No re-export shims — dual mechanism forbidden.

10. **Findings** — inventory subagent report fills the section below (facts only; decisions above stand regardless).

## Findings (AFK research — 2026-12-09, inventory agent)

Facts only. Namespace correction: GameEvent classes live in `Blocks.Gameplay.Core` (`Assets/Scripts/Runtime/GameEvents/`), not `Blocks.Gameplay.*`.

### GameEvent assets — 36 total, all under `Assets/GameEvents/`

- 32 live-ish assets (subscribers and/or raisers in code). Full inventory in agent report; key ones:
  - Input/Player set (14): CInputHandler raises, CPlayerController/CCameraController/PickupAddon/InteractionAddon/WheelDetentInput/BoxInterfaceController subscribe. All wired in CPlayerCapsule.prefab + OpticalShop.unity.
  - Input/Minigame set (5): DragManager, LensCutterSession/Station subscribe; CInputHandler raises.
  - Input map switch (3): OnSwitchToMinigame/Player/UIInputMap — raised by LensCutterSession:108/226, SnellenTestSession:156/240, LaptopNavigationController:46/57; subscribed by CInputHandler:88-90 + GameHUDPresenter:45-46.
  - UI (2): OnCursorFocusEnter/Exit — InteractionAddon raises, GameHUDPresenter/StationHighlight subscribe.
- **9 orphan assets, zero code references**: OnMicPressed, OnMicReleased, OnNextWeaponPressed, OnPreviousWeaponPressed, OnReloadPressed, OnReloadStarted, OnSessionToggle, OnMoneyChanged, OnReputationChanged (the last two serialized in scene/prefab only, never raised/subscribed). OnJumpPerformed/OnJumpCanceled: prefab-referenced but code never wires them (CInputHandler uses onJumpPressed/onJumpReleased fields, different GUIDs).
- Serialization surface: 64 active field declarations across **17 scripts** (map's "16" was off by one; 69/18 incl. commented-out OLDFrameworkReference fields). CInputHandler alone holds 22.

### Static C# events

| Event | Subscribers | Raisers |
|---|---|---|
| PhaseManager.OnPhaseChanged | CustomerManager:69/80, ClockPhaseBridge:22/28, DoorSignStation:52/57 | PhaseManager:205 |
| PhaseManager.OnDayChanged | **none** | PhaseManager:172 |
| LensCutterSession (5 events) | LensCutterStation:381-383, LensCutterPresenter:30-34 | Session:111,128,157,166,179,204,217 |
| RepairWorkbenchSession (6 events) | RepairWorkbenchStation:105-165, RepairWorkbenchPresenter:30-35 | Session:157,161,209,244,301,318 |
| RepairWorkbenchStation (2 events) | **none found** | Station:112,156 |
| SnellenTestSession (6 events) | SnellenChartBlur:52-59, SnellenTestStation:232-346, SnellenTestPresenter:45-66 | Session:109,113-114,188,189,198,210,220 |

PhaseManager also raises GameEvents: onTimerUpdated (:115,:204), onPhaseStart (:203 → OnAnyPhaseStarted asset, wired in OpticalShop.unity only).

### Clean-side bus

- 27 IDomainEvent implementations (+ bus). Publish sites ~30 (all UseCases + PhysicalStockAdapter:73,80 direct). Subscribe sites: **only 3 files** — CustomerAnimationAdapter:46-48, DayCycleTestRunner:57-58, PhysicalStockAdapter:40.
- Bus instantiated only in GameCompositionRoot (test scenes + 2 _Recovery scenes). **OpticalShop.unity has 0 EventBus references** — main game runs legacy-only; clean stack arrives with 17-main-scene-cutover.
- All domain events needed by migration decisions already exist: PhaseChanged/DayAdvanced (DayCycleEvents.cs), WalletBalanceChanged (Wallet.cs:7), ReputationChanged (ReputationEngine.cs:7), CustomerStateChanged (CustomerDomainEvents.cs:22), SaleCompleted (CashRegisterSession.cs:16). Station-domain events (LensCut/Repair/Snellen) do NOT exist yet — 05/06/07 create them.

### Notable for downstream tickets

- 05 (PhaseManager): OnDayChanged has zero subscribers — retire without republish. OnPhaseChanged has 3 subscribers, all moving in 05.
- 07/10/11: station/customer GameEvent subscribers are the rewire surface; 9 orphan assets are pure quarantine (18).
- Clean bus has no live consumers in the main scene — dual-mechanism risk is real until 17; 02's no-bridge order (input/UI last) stands.