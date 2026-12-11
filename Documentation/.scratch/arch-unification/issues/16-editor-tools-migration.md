# 16 — Editor tools migration: port or retire per tool

Type: task
Status: resolved + implemented (17 step 14, 2026-12-11)
Blocked by: 08, 09
Assignee: Claude (2026-12-10)

## Question

14 editor scripts (Assets/Scripts/Editor) touch legacy:
- InventoryManagerEditorWindow (6 InventoryManager.Instance refs)
- CustomerFSMInspector (2+2 StationRegistry refs)
- CustomerDeskInspector (1)
- DeliverySpawnerEditor
- SoundDefEditor (legacy SoundDef asset editor)
- ModularInteractableEditor
- AnimatorMotionLogger
- TestSceneAudioBuilder / TestSceneDayCycleBuilder (build test scenes — these wire the CLEAN stack, keep)
- Attributes/, Customers/, Stations/ subfolders

Decide per tool: port to clean types (e.g., InventoryManagerEditorWindow → clean inventory repo inspector), retire (no longer needed), or keep legacy (fine if it only edits legacy assets until 17)? Note: SoundDefEditor dies with SoundDef (06/15).

## Answer

### Resolution (2026-12-10, grilling — user confirmed all, 2 rounds)

Facts verified first (explore agent, 2026-12-10): 13 editor scripts, no Editor asmdef (Assembly-CSharp-Editor). Breaks/stales after 08/09: `InventoryManagerEditorWindow` (6 `.Instance` refs), `CustomerFSMInspector` (:237 GetCatalogEntry, :347-349 ReputationLevel, :526/:543 StationRegistry `GetActiveStationsInCurrentPhase`), `CustomerDeskInspector` (:380-382 EconomyManager.ReputationLevel), `DeliverySpawnerEditor` (target's `ForceSpawnDeliveryBox` uses InventoryManager internally — stale, still compiles). Keep unaffected: `StationInspector` + LensCutter/RepairWorkbench/ExamChair subclasses, `ModularInteractableEditor`, `DescriptionDrawer`, `AnimatorMotionLogger`, `TestSceneAudioBuilder` (fully clean), `TestSceneDayCycleBuilder` (clean except CoreDirector block :95-99 = 06 item — both greps confirmed single hit). `SoundDefEditor` preview path (SoundMixer/SoundEmitter/SoundGameObject) breaks when 06 quarantines SoundSystem — redundant with AudioCueDatabase/IAudioPort.

### Decisions

1. **InventoryManagerEditorWindow rewritten against InventoryService** (08) — swap 6 refs, same pools/search/debug UI. Window kept (only inspection surface for the service).
2. **CustomerFSMInspector rewired ×4**: `:237` GetCatalogEntry → `CatalogRegistry` (Domain); `:347-349` ReputationLevel → `IReputationRepository` via GCR; `:526/:543` `GetActiveStationsInCurrentPhase` → `StationQueryService` real queries (07: name lies; verify :543 too); `LensCutterSession` :599 stays (Blocks gameplay).
3. **CustomerDeskInspector :380-382 → `IReputationRepository` via GCR** (09 pattern), behavior kept.
4. **DeliverySpawnerEditor debug button → InventoryService** when 08 lands (rides 16 execution).
5. **SoundDefEditor quarantined** (06's "stays" superseded — preview path breaks with SoundSystem quarantine; AudioCueDatabase/IAudioPort already cover).
6. **Keep set: zero 16 edits** — StationInspector family, ModularInteractableEditor, DescriptionDrawer, AnimatorMotionLogger, TestSceneAudioBuilder; TestSceneDayCycleBuilder keeps minus CoreDirector block (06 item, verify done).
7. **No Editor asmdef work** — Assembly-CSharp-Editor stays; 03's test-driver relocation rides 18, not these 13 tools.
8. **Quarantine scope: `SoundDefEditor.cs` only.**

### 16 checklist (execution order)

1. `InventoryManagerEditorWindow`: 6 refs → `InventoryService` via GCR.
2. `CustomerFSMInspector`: :237 → CatalogRegistry; :347-349 → IReputationRepository; :526/:543 → StationQueryService.
3. `CustomerDeskInspector`: :380-382 → IReputationRepository.
4. `DeliverySpawnerEditor`: debug button → InventoryService (after 08).
5. Quarantine `SoundDefEditor.cs` (archive folder, path per 18).
6. `TestSceneDayCycleBuilder.cs:95-99`: remove `AddComponent<CoreDirector>()` + `FindProperty("unityAudioMixer")` wiring (06 item — verify already done).
7. Verify: dotnet build clean; editors open on StationComponent/CustomerStateMachine/DeliverySpawner without errors; TestScenes still build.
   - **Executed 2026-12-11 (17 step 14):** (1) `InventoryManagerEditorWindow` rewritten: 6 `InventoryManager.Instance` refs → `GameCompositionRoot.Instance?.Inventory` (InventoryService, 08); pools/search/Force-Spawn UI unchanged, pool rows = `InventoryService.InventoryPoolStack`. (2) `CustomerFSMInspector` :237/:347-349/:526/:543 already rewired by 07/09 sessions — no-op, verified. (3) `CustomerDeskInspector` :380-382 already rewired by 09 — no-op, verified. (4) `DeliverySpawner.ForceSpawnDeliveryBox` already InventoryService-based (08) — editor button works, no-op. (5) `SoundDefEditor.cs` git mv → `Assets/_Quarantine/` (file + .meta, GUID kept) — per decision 5, preview path broken by 06's SoundSystem quarantine; AudioCueDatabase/IAudioPort cover. (6) TestSceneDayCycleBuilder CoreDirector block removed by 06 — no-op, verified. Verified: dotnet 0 errors baseline; Unity recompile clean (consoleErrors 0, 12 pre-existing CS0618 warns); eval probes: `DeliverySpawnerEditor` resolves on DeliverySpawner inspector, `InventoryManagerEditorWindow` type loads. SoundDefEditor live-domain absence NOT verified — Editor's compiled domain still serves the pre-quarantine Assembly-CSharp.dll despite recompile attempts (user deferred this check).