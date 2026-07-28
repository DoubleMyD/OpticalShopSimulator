# InventoryManager Editor Window — Design

## Purpose
Standalone editor window showing all 3 inventory pools (_inTransit, _boxed, _onShelf) in real-time during play mode. Read-only viewer for debugging and monitoring.

## Layout
- Single-column per pool (In Transit / Boxed / On Shelf)
- Each row = one item type with quantity
- Search bar at top filters across all pools
- Refresh button + auto-refresh on Play/Stop transitions
- Follows existing editor conventions in the project (Unity Editor namespace, EditorGUILayout)

## File
`Assets/Scripts/Editor/InventoryManagerEditorWindow.cs`
