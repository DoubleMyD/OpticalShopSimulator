using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Domain.Economy;

namespace Blocks.Gameplay.UI.Editor
{
    /// <summary>Standalone editor window showing all 3 inventory pools in real-time during play mode.</summary>
    public class InventoryManagerEditorWindow : EditorWindow
    {
        private string m_SearchFilter = "";
        private Vector2 m_TransitScroll, m_BoxedScroll, m_ShelFScroll;
        private bool m_IsPlaying => Application.isPlaying;

        /// <summary>Clean inventory service resolved from the composition root (16: legacy
        /// InventoryManager singleton died with 08). Null outside play mode.</summary>
        private InventoryService Inventory => GameCompositionRoot.Instance?.Inventory;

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
            EditorGUILayout.LabelField("Debug Actions:", EditorStyles.boldLabel);
            GUI.enabled = m_IsPlaying;
            if (GUILayout.Button("Force Spawn Delivery Box"))
            {
                var inv = Inventory;
                if (inv != null)
                {
                    if (inv.GetInTransitItems().Count > 0)
                        inv.ProcessDeliveriesImmediate();
                    else
                        Debug.Log("[InventoryManagerEditorWindow] No in-transit items. Purchase something first or add stock.");
                }
                else
                {
                    Debug.LogWarning("[InventoryManagerEditorWindow] No inventory service found. Manually spawning one box for testing.");
                    // Requires a prefab reference — skip if none available
                }
            }
            GUI.enabled = true;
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
            var inv = Inventory;
            if (inv == null) return new List<PoolRow>();
            return ApplyFilter(inv.GetInTransitItems());
        }

        private List<PoolRow> GetBoxedData()
        {
            var inv = Inventory;
            if (inv == null) return new List<PoolRow>();
            return ApplyFilter(inv.GetBoxedItems());
        }

        private List<PoolRow> GetOnShelfData()
        {
            var inv = Inventory;
            if (inv == null) return new List<PoolRow>();
            return ApplyFilter(inv.GetOnShelfItems());
        }

        private List<PoolRow> ApplyFilter(List<InventoryPoolStack> stacks)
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

        private List<PoolRow> ConvertToRows(List<InventoryPoolStack> stacks)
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