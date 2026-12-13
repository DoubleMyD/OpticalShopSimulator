# 03 — Legacy cleanup targets: verify dead-code list before clean sweep

Type: task
Status: resolved

## Question

Before the clean sweep (18), verify the dead-code list is actually dead. Confirm with evidence (grep counts, scene/prefab/asset references):

1. `IntPairEvent` / `FloatPairEvent` — claimed zero references. Verify.
2. `OLDFrameworkReference/CorePlayerManager.cs` — claimed fully commented out. Verify.
3. `Assets/_Recovery/` — 46 recovered scenes; confirm no scene/prefab references them (they are backups, not live).
4. Test drivers shipped inside runtime assemblies: `AudioTestRunner`, `DayCycleTestRunner`, 4 station `*TestDriver`, `PhysicalStockTestDriver` — confirm they are test-only and whether they should move to an Editor/Tests asmdef or be deleted.
5. `Assets/GameEvents/Input` events referenced only by `CPlayerCapsule.prefab` + main scene — confirm the prefab is the only consumer.

## Answer

Verified against `Assets/` in the Unity project. Grep counts are reference hits (GUID or symbol), excluding each item's own `.meta`.

| # | Target | Verdict | Evidence |
|---|--------|---------|----------|
| 1 | `IntPairEvent` / `FloatPairEvent` (`Scripts/Runtime/GameEvents/`) | **DEAD** | Symbol grep for `IntPairEvent\|FloatPairEvent` across all of `Assets/` returns exactly 2 files: their own definitions (`IntPairEvent.cs`, `FloatPairEvent.cs`). Zero references in any `.cs`, `.asset`, `.prefab`, `.unity`. Safe to delete. |
| 2 | `Scripts/Runtime/OLDFrameworkReference/CorePlayerManager.cs` | **DEAD** | File is 100% commented out — every one of its 444 lines begins with `//`. No live code, no type is emitted. Whole file (and `.meta`) can be deleted. |
| 3 | `Assets/_Recovery/` recovered scenes | **DEAD (count corrected)** | Folder contains **23** scenes (`0.unity` … `0 (22).unity`), **not 46** as the ticket stated. All 23 scene GUIDs grepped across `Assets/` — each resolves only to its own `.meta` inside `_Recovery/`; zero references from any live scene/prefab/asset. `EditorBuildSettings.asset` lists only `TestScene_Customers` + `OpticalShop`, no recovery scene. Backups only. |
| 4 | Test drivers in runtime asmdefs: `AudioTestRunner`, `DayCycleTestRunner`, 4 station `*TestDriver` (Snellen/RepairBench/LensCutter/CashRegister), `PhysicalStockTestDriver` | **MIXED — test-only, but alive via test scenes** | 7 classes, all `MonoBehaviour` under `Scripts/Runtime/` (Adapters + Components). Grepped all 7 script GUIDs across `Assets/`: each is referenced **only** from its matching `Assets/Scenes/TestScenes/TestScene_*.unity` (plus 2 stray hits inside `_Recovery/`). **Zero references from `OpticalShop.unity` or any non-test scene/prefab.** They are genuinely test-only; the question is not "delete as dead" but "move out of runtime assembly" — they should move to an Editor/Tests asmdef (deleting would break the test scenes). Keep, relocate. |
| 5 | `Assets/GameEvents/Input` events (29 assets across `Player/`, `Minigame/`, root) | **MIXED — nearly prefab+scene only, but one extra prefab consumer** | Grepped all 29 input-event GUIDs across `Assets/`. Consumers are: `Prefabs/Player/CPlayerCapsule.prefab` (the bulk — move/look/jump/sprint/primary/secondary/drop/menu/drag/minigame events), the main scene `OpticalShop.unity` (17 hits), and **one additional prefab**: `Prefabs/Stations/SnellenTestStation/SnellenTestSession.prefab` which references `OnMinigameScrollWheelInput` (`c590506e…`). So the ticket's claim "CPlayerCapsule.prefab + main scene only" is **not quite accurate** — `SnellenTestSession.prefab` is a third consumer. All Input events are **ALIVE** (wired into the player prefab and main scene); none are deletable. |

### Notes for the clean sweep (18)

- **Quarantine policy applies (user, 2026-12-09):** items 1-3 are not deleted, they are MOVED to a dedicated archive folder (see map Notes). Item 3's `_Recovery/` is backup data — inert, move with the archive or keep; user's call at sweep time.
- **Do NOT delete as dead:** item 4 drivers are alive through `TestScenes/*`; the right action is relocating them to an Editor/Tests asmdef, not removing them. Item 5 Input events are all wired into `CPlayerCapsule.prefab` + `OpticalShop.unity`; keep them, and note `SnellenTestSession.prefab` as an additional consumer so a sweep that assumes "player prefab only" won't orphan it.
- **Ticket count fixes:** `_Recovery` is 23 scenes not 46; input events have 3 consumers not 2.