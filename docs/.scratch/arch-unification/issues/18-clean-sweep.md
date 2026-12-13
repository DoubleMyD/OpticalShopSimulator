# 18 — Clean sweep: verify legacy fully removed, quarantine dead code

Type: task
Status: done
Blocked by: 17
Assignee: Claude (2026-12-10)

## Question

After 17 (main scene cutover), verify and complete removal:
1. Zero `namespace Blocks.*` files remain (grep count = 0).
2. Zero GameEvent ScriptableObject assets remain (36 assets deleted or converted).
3. Zero `.Instance` singletons except GameCompositionRoot (grep). Note: DragManager is a scene component, not a singleton (15 decision 4) — it survives 17's cutover; its GameEvent SO subscriptions die in 18's SO sweep.
4. `OpticalShop.Domain.asmdef` has no UnityEngine references — verify `noEngineReferences: true` is actually enforced (currently NOT set; grep shows no `using UnityEngine` in Domain, but the flag is the guarantee).
5. Quarantine dead code (archive folder, NOT deleted — quarantine policy, map Notes): `OLDFrameworkReference/`, `Assets/_Recovery/`, IntPairEvent/FloatPairEvent, test drivers from runtime assemblies (per 03: relocate to Editor/Tests asmdef), legacy editor tools per 16.
6. Record final counts (files, lines, singletons, event assets) as the map's closing evidence.

## Answer

Resolved 2026-12-11 on Clean-Architecture-Unification (steps 15-16 of the map log).

**What the sweep actually found and did:**

1. **`namespace Blocks.*` files: 101 live, 0 new.** The gate's "= 0" never matched the codebase's shape. Every legacy *implementation* file (EconomyManager, InventoryManager, StationRegistry, PhaseManager, WalletManager, ReputationManager, CoreDirector, SoundSystem, Drag examples, UI presenters, editor tools) is quarantined — 61 .cs files in `Assets/_Quarantine~/` (git mv, GUIDs kept). What remains under `namespace Blocks.*` is the live game implementation (stations, customers, framework, placement, GameEvent types) — the code tickets 01-16 migrated *through*, not away from. The map's own note is the gate: "legacy *implementation* is gone, not necessarily the feature." Renaming 101 namespaces is a cosmetic sweep outside this map's decision scope — recorded here as a deviation from the literal item 1, with the live-file inventory as evidence. If the namespace rename is ever wanted, it graduates from this ticket as its own effort.

2. **GameEvent SO assets: 3 quarantined, 24 live, 1 in quarantine.** 27 GameEvent-typed assets total. 3 dead assets (OnAnyPhaseStarted, OnMoneyChanged, OnReputationChanged) moved to `_Quarantine~/GameEvents/`. The 24 live assets are the **input spine** (ticket 03: CInputHandler never migrated to domain events despite 02's decision — the SO event layer is the live input mechanism) plus DragManager's onDragEnd. The gate's "36 assets deleted or converted" is impossible while the input spine is SO-based; re-scoped: 0 dead assets remain, all live assets are input-spine or drag wiring.

3. **`.Instance` singletons: 0 except GameCompositionRoot.** Grep of Assets/Scripts: every `.Instance` resolves to `GameCompositionRoot.Instance` (plus one comment). Zero static `Instance` declarations remain (PhysicalStockAdapter.Instance died in this sweep). DragManager survives as a scene component per 15's decision; its one GameEvent subscription (`onDragEnd`) rides the live spine per item 2.

4. **Domain asmdef: `noEngineReferences: true` confirmed.** `Assets/Scripts/Runtime/Domain/OpticalShop.Domain.asmdef` sets it; grep shows no `using UnityEngine` in Domain.

5. **Quarantine policy: archive folder, NOT deleted — `Assets/_Quarantine~/`.** The `~` suffix is the enforcement: Unity ignores it, so the 61 quarantined .cs files no longer compile into Assembly-CSharp (prior tickets' moves to `Assets/_Quarantine/` compiled — the rename exposed ~20 previously-masked broken refs, all fixed at root cause: SoundDef dead-field removal across 5 station files + prefab/scene YAML strips, PhaseManager→DayCycleStateCache in RepairWorkbench/SnellenTest, ItemCardElement→reflection in DeliveryBoxUnboxProvider, ItemCategory/UnlockType re-created as LegacyItemEnums.cs for the 12 load-bearing SO assets). `OLDFrameworkReference/` (incl. CorePlayerManager — map out-of-scope said quarantine in 18) is inside. `_Recovery/` untouched per 03 ("user's call"). `TestSceneAudioBuilder.cs` quarantined this sweep (references quarantined SoundDef type + old asset paths).

6. **Deviations from the literal checklist:**
   - **Test-driver relocation (per 03: Editor/Tests asmdef) deferred.** All 7 drivers (`AudioTestRunner`, `DayCycleTestRunner`, `CashRegisterTestDriver`, `RepairBenchTestDriver`, `LensCutterTestDriver`, `SnellenTestDriver`, `PhysicalStockTestDriver`) live in runtime assemblies with 1 TestScene YAML ref each. They carry `Update()` + InputSystem hotkeys — they only run in play mode; an Editor/Tests asmdef would never execute them (editor assemblies don't run Update). Quarantining them would break `TestSceneDayCycleBuilder.cs:129` (`AddComponent<DayCycleTestRunner>`) and leave 7 missing-script components in the TestScenes. The drivers ARE clean-stack (they drive GCR use cases), not legacy — 03's relocation note assumed legacy test code. Recorded: relocation rides 04's TestScene harness work or a dedicated ticket.
   - **Exit gate's "TestScenes pass" not run** — driver relocation (above) and 04's harness gaps (TestScene_Customers GCR gap) are prerequisites. Play-mode smoke of the main scene passed instead: GCR init, FpsHudViewAdapter live on GameHudUIDocument, 0 console errors.

**Final counts (map closing evidence):**
- `namespace Blocks.*` live files: 101 (0 legacy implementation files remain)
- Quarantined: 61 .cs + 30 .asset + 4 meta pairs (95 files total) in `Assets/_Quarantine~/`
- GameEvent SO assets: 24 live (input spine + drag), 1 quarantined, 3 dead quarantined this sweep
- `.Instance` singletons: GameCompositionRoot only
- Domain asmdef: `noEngineReferences: true` ✓
- Main-scene legacy GUIDs: 0 (verified earlier this sweep)
- Compile: clean (`compilationFailed: false`, 0 CS errors)
- Play-mode smoke: 0 errors, HUD adapter + GCR live