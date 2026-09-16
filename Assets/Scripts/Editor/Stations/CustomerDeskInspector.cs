using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(CustomerDeskStation))]
    public class CustomerDeskInspector : StationInspector
    {
        private const float BarHeight = 8f;

        protected override void DrawStationSpecificDetails(StationComponent station, GameObject npc)
        {
            var desk = (CustomerDeskStation)station;

            // Queue section
            GUILayout.Space(4f);
            EditorGUILayout.LabelField("DESK QUEUE", EditorStyles.miniLabel);

            var queue = desk.QueueComponent;
            int queueCount = queue?.QueueCount ?? 0;
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.Toggle($"Queue count ({queueCount})", true);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();

            if (queue != null && queueCount > 0)
            {
                int slotIndex = 1;
                foreach (var queuedNPC in queue.QueuedNPCs)
                {
                    if (queuedNPC == null) continue;

                    GUILayout.Space(2f);
                    EditorGUILayout.LabelField($"  Slot #{slotIndex}", EditorStyles.miniLabel);
                    var slotRect = EditorGUILayout.GetControlRect(false, 18f);
                    EditorGUI.ObjectField(new Rect(slotRect.x, slotRect.y - 2f, slotRect.width - 60f, 18f), "NPC", queuedNPC, typeof(GameObject), false);
                    if (GUI.Button(new Rect(slotRect.xMax - 56f, slotRect.y - 2f, 52f, 18f), "Select", EditorStyles.miniButton))
                        Selection.activeGameObject = queuedNPC;

                    var fsm = queuedNPC.GetComponent<Blocks.Gameplay.Customers.CustomerStateMachine>();
                    if (fsm != null && fsm.HasRequest)
                    {
                        string reqLabel = fsm.Request.Type.ToString().Replace("Job", "").Replace("Purchase", "");
                        EditorGUI.BeginDisabledGroup(true);
                        EditorGUILayout.LabelField($"  Request: {reqLabel}", EditorStyles.miniLabel);
                        GUI.enabled = true;
                        EditorGUI.EndDisabledGroup();
                    }

                    slotIndex++;
                }
            }

            // Bowl section
            GUILayout.Space(6f);
            EditorGUILayout.LabelField("BOWL", EditorStyles.miniLabel);

            var bowl = desk.Bowl;
            if (bowl != null)
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.Toggle("Busy", bowl.IsBusy);
                EditorGUILayout.Toggle("Full", bowl.IsFull);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                if (bowl.HasActiveRequest)
                {
                    GUILayout.Space(2f);
                    EditorGUILayout.LabelField("ACTIVE REQUEST", EditorStyles.miniLabel);
                    string reqType = bowl.ActiveRequest.Type.ToString().Replace("Job", "").Replace("Purchase", "");
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.SelectableLabel(reqType, EditorStyles.miniLabel);
                    GUI.enabled = true;
                    EditorGUI.EndDisabledGroup();

                    // Stock check
                    var stockColor = bowl.ActiveRequest.HasAllStock ? new Color(0.3f, 0.75f, 0.4f) : new Color(0.8f, 0.2f, 0.25f);
                    GUILayout.Space(2f);
                    var dotRect = EditorGUILayout.GetControlRect(false, 12f);
                    EditorGUI.DrawRect(new Rect(dotRect.xMin + 8f, dotRect.yMax - 6f, 8f, 8f), stockColor);
                    EditorGUI.LabelField(new Rect(dotRect.xMin + 20f, dotRect.yMin, 200f, 12f),
                        bowl.ActiveRequest.HasAllStock ? "All stock available" : "Missing items", EditorStyles.miniLabel);

                    // Collected items progress
                    GUILayout.Space(4f);
                    EditorGUILayout.LabelField("ITEMS COLLECTED", EditorStyles.miniLabel);
                    int collected = bowl.CollectedCount;
                    float collectPct = collected > 0 ? Mathf.Clamp01(collected / 2f) : 0f; // FrameSale = 2 items max
                    var colBarRect = EditorGUILayout.GetControlRect(false, BarHeight);
                    EditorGUI.DrawRect(new Rect(colBarRect.x, colBarRect.y, colBarRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));
                    EditorGUI.DrawRect(new Rect(colBarRect.x, colBarRect.y, colBarRect.width * collectPct, BarHeight), stockColor);
                    var pctStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
                    EditorGUILayout.LabelField($"Items: {collected}", pctStyle);
                }

                if (!bowl.HasActiveRequest && !bowl.IsBusy)
                {
                    EditorGUILayout.HelpBox("Bowl idle — no active request", MessageType.Info);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("No bowl component on this desk", MessageType.Warning);
            }
        }
    }
}
