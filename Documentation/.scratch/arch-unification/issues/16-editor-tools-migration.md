# 16 — Editor tools migration: port or retire per tool

Type: task
Status: open
Blocked by: 08, 09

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

<!-- resolution recorded here -->