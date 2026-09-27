# InventoryManager Editor Window Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Standalone editor window showing all 3 inventory pools (_inTransit, _boxed, _onShelf) in real-time during play mode with search/filter and auto-refresh.

**Architecture:** Single EditorWindow class with MenuItem entry point. Reads data from InventoryManager via its public GetBoxedItems()/GetInTransitItems()/GetOnShelfItems() APIs. Draws 3 sections in EditorGUILayout, one per pool. Search bar filters across all pools. Auto-refreshes on Play mode transitions + manual refresh button.

**Tech Stack:** Unity Editor API (UnityEditor), C# EditorGUILayout, InventoryManager public getters.

---

### Task 1: Create InventoryManagerEditorWindow.cs

**Files:**
- Create: `Assets/Scripts/Editor/InventoryManagerEditorWindow.cs`

- [ ] **Step 1: Write the full editor window**

```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Blocks.Gameplay.Inventory;

namespace Blocks.Gameplay.UI.Editor
{
    /// <summary>Standalone editor window showing all 3 inventory pools in real-time during play mode.</summary>
    public class InventoryManagerEditorWindow : EditorWindow
    {
        private string m_SearchFilter = "";
        private Vector2 m_TransitScroll, m_BoxedScroll, m_ShelFScroll;
        private bool m_IsPlaying => Application.isPlaying;

        [MenuItem("Windows/Inventory Manager")]
        public static void ShowWindow()
        {
            GetWindow<InventoryManagerEditorWindow>("Inventory Manager");
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode || state == PlayModeStateChange.ExitingPlayMode)
                Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Inventory Manager", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            // Search bar
            m_SearchFilter = EditorGUILayout.TextField("Search", m_SearchFilter);
            EditorGUILayout.Space(2);

            // Refresh button
            if (GUILayout.Button("Refresh"))
                Repaint();

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("In Transit:", EditorStyles.boldLabel);
            DrawPoolSection(m_TransitScroll, ref m_TransitScroll, GetInTransitData());
            EditorGUILayout.Space(6);

            EditorGUILayout.LabelField("Boxed:", EditorStyles.boldLabel);
            DrawPoolSection(m_BoxedScroll, ref m_BoxedScroll, GetBoxedData());
            EditorGUILayout.Space(6);

            EditorGUILayout.LabelField("On Shelf:", EditorStyles.boldLabel);
            DrawPoolSection(m_ShelFScroll, ref m_ShelFScroll, GetOnShelfData());

            // Status bar
            GUI.enabled = m_IsPlaying;
            GUILayout.BeginHorizontal();
            if (m_IsPlaying)
                EditorGUILayout.LabelField("Playing - live data", EditorStyles.miniLabel);
            else
                EditorGUILayout.LabelField("Not playing - no data available", EditorStyles.miniLabel);
            GUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        private List<PoolRow> GetInTransitData()
        {
            var manager = InventoryManager.Instance;
            if (manager == null) return new List<PoolRow>();
            return ApplyFilter(manager.GetInTransitItems());
        }

        private List<PoolRow> GetBoxedData()
        {
            var manager = InventoryManager.Instance;
            if (manager == null) return new List<PoolRow>();
            return ApplyFilter(manager.GetBoxedItems());
        }

        private List<PoolRow> GetOnShelfData()
        {
            var manager = InventoryManager.Instance;
            if (manager == null) return new List<PoolRow>();
            return ApplyFilter(manager.GetOnShelfItems());
        }

        private List<PoolRow> ApplyFilter(List<InventoryStack> stacks)
        {
            if (string.IsNullOrEmpty(m_SearchFilter))
                return ConvertToRows(stacks);

            var filtered = new List<PoolRow>();
            string filter = m_SearchFilter.ToLower();
            foreach (var s in stacks)
            {
                if (s.ItemId.Contains(filter))
                    filtered.Add(new PoolRow(s.ItemId, s.Quantity));
            }
            return filtered;
        }

        private List<PoolRow> ConvertToRows(List<InventoryStack> stacks)
        {
            var rows = new List<PoolRow>();
            foreach (var s in stacks)
                rows.Add(new PoolRow(s.ItemId, s.Quantity));
            return rows;
        }

        private void DrawPoolSection(Vector2 scrollPos, ref Vector2 scroll, IReadOnlyList<PoolRow> data)
        {
            if (data == null || data.Count == 0)
            {
                EditorGUILayout.LabelField("  (empty)", EditorStyles.miniLabel);
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MaxHeight(120f));
            foreach (var row in data)
            {
                Rect controlRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                Rect labelRect = new Rect(controlRect.x + 4f, controlRect.y, controlRect.width - 100f, controlRect.height);
                Rect qtyRect = new Rect(controlRect.x + controlRect.width - 96f, controlRect.y, 96f, controlRect.height);

                EditorGUILayout.BeginHorizontal();
                EditorGUI.LabelField(labelRect, row.ItemId);
                EditorGUI.LabelField(qtyRect, $"Qty: {row.Quantity}");
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private struct PoolRow
        {
            public string ItemId;
            public int Quantity;
            public PoolRow(string itemId, int quantity) { ItemId = itemId; Quantity = quantity; }
        }
    }
}
```

- [ ] **Step 2: Verify in Unity Editor**

Open the window via **Windows → Inventory Manager**. Start Play mode. Buy an item from shop. Verify items appear correctly in the relevant pool sections with accurate quantities. Test search bar filters rows by ItemId. Stop Play mode — verify it shows "Not playing" status and data clears.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Editor/InventoryManagerEditorWindow.cs
git commit -m "feat: add Inventory Manager editor window for live inventory monitoring"
```
