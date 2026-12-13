# 17 — Main scene cutover: progressive rewiring plan

Type: grilling
Status: resolved
Blocked by: 05, 06, 07, 08, 09, 10, 11, 12, 13, 14, 15, 16
Assignee: Claude (2026-12-10)

## Question

Main scene `OpticalShop.unity` (805KB, 121 unique GUIDs) still runs the legacy loop: PhaseManager, CoreDirector, StationRegistry, InventoryManager, EconomyManager, CustomerManager, BoxInterfaceController all wired as scene components. Legacy GameObjects/prefabs reference them.

Decide the concrete cutover sequence:
1. Which subsystem gets rewired first (likely audio/events — least gameplay risk), and what is the dual-wiring strategy per subsystem (both stacks live, bridge subscribes)?
2. When does each legacy MonoBehaviour component get removed from the scene (per-subsystem: after its last caller moves)?
3. Rollback points: what is revertible at each step (scene snapshot? git branch per subsystem?).
4. Final state: composition root + clean stack only; legacy components gone; test scenes still pass as regression net.

## Answer

### Resolution (2026-12-10, grilling — user confirmed all, 1 round)

Facts verified (scene + meta grep, 2026-12-10): main scene `OpticalShop.unity` runs legacy only — CoreDirector (line 2339), CustomerManager (3616), InventoryManager (4270), StationRegistry (5432), EconomyManager (16395), PhaseManager (16425), BoxInterfaceController (16521, Assets/UI) + DragManager GO; zero clean-stack wiring (no GCR/UnityAudioAdapter/UnityDomainEventBus GUIDs). 8/9 TestScenes wire GCR (TestScene_Customers has none — rides 04). Zero prefab refs to the 7 legacy scripts (scene-YAML-only removal). GCR: `Instance` static, creates all ports/repos/use cases in `Awake()`, `Update()` ticks clock, `OnDestroy` clears bus; `InitializeCompositionRoot()` has no CatalogRegistry.Populate (09 work).

### Decisions

1. **Dual-wiring**: GCR added to main scene on the GameManager GameObject alongside legacy components, both live. Bridge/adapter side reads legacy singletons as today; legacy components removed per-subsystem after its last caller moves (map Notes rule). No bus bridge — event work rides subsystem tickets (02 rule). GCR fields: `_audioCueDatabase` set to AudioCueDatabase asset, `_audioSource` optional (fallback GetComponent).
2. **Order (risk-ordered)**: (1) audio+events — wire GCR+UnityAudioAdapter+bus, rewire 06's 13 CoreDirector audio sites onto IAudioPort (19 already built), quarantine CoreDirector.cs + SoundSystem + Effects per 06; (2) PhaseManager — bus PhaseChangedDomainEvent + DayCycleStateCache + door-sign/office-bed/clock-bridge per 05; (3) managers — StationRegistry→StationQueryService (07), InventoryManager→InventoryService (08), EconomyManager→clean use cases (09), CustomerManager→GCR-resolved (10); (4) UI — BoxInterfaceController `.Instance`→FindFirstObjectByType (12), laptop trio quarantine + HUD swap (13), dialogue `.Instance`→FindFirstObjectByType (11), FSM event publish (14), framework sweep (15), editor rewire (16).
3. **Rollback**: single branch `Clean-Architecture-Unification` (already active), commit per subsystem. No scene snapshots.
4. **Final state**: composition root + clean stack only; legacy components gone from scene; zero legacy GUIDs in OpticalShop.unity (grep gate); TestScenes pass as regression net (exit gate).
5. **Legacy component removal**: strip component + GameObject ref from scene YAML (not disable); zero prefab refs confirmed, so no prefab cleanup needed.
6. **TestScene_Customers gap**: out of 17 scope — 04 owns adding GCR there.

### 17 checklist (execution order)

1. Add GameCompositionRoot to GameManager GameObject (scene YAML): fields `_audioCueDatabase` = AudioCueDatabase asset, `_audioSource` optional. Commit.
2. Wire UnityAudioAdapter (19) + UnityDomainEventBus into GCR init; rewire 06's 13 CoreDirector `RequestAudio` sites onto IAudioPort via existing AudioCueDatabase rows. Commit.
3. Quarantine CoreDirector.cs + Framework/SoundSystem/ + Effects/ (06 items). Commit.
4. PhaseManager: bus PhaseChangedDomainEvent + DayCycleStateCache; door sign → OpenShopUseCase + DoorBellChime; office bed → SaveGame + AdvanceDay + SleepSnore; clock phase bridge → PhaseChanged subscriber (05 items). Remove PhaseManager component. Commit.
5. StationRegistry: StationQueryService (07). Remove StationRegistry component. Commit.
6. InventoryManager: InventoryService (08). Remove InventoryManager component. Commit.
7. EconomyManager: clean use cases + CatalogRegistry (09). Remove EconomyManager component. Commit.
8. CustomerManager: GCR-resolved (10). Remove CustomerManager component. Commit.
9. BoxInterfaceController `.Instance`→FindFirstObjectByType (12); dialogue `.Instance`→FindFirstObjectByType (11); FSM publishes CustomerStateChanged/Served/PatienceDepleted (14); framework sweep (15); editor rewire (16). Remove BoxInterfaceController + DragManager components as their subsystems complete. Commit.
10. Verify: zero legacy script GUIDs in OpticalShop.unity; TestScenes pass; GCR `IsInitialized` true in play mode. Close.