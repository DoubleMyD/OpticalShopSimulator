using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(StationComponent))]
    public class StationInspector : UnityEditor.Editor
    {
        private static readonly Color OccupiedColor = new(0.85f, 0.65f, 0.15f);
        private static readonly Color FreeColor = new(0.3f, 0.7f, 0.35f);

        public override void OnInspectorGUI()
        {
            if (!Application.isPlaying)
            {
                base.OnInspectorGUI();
                return;
            }

            var station = (StationComponent)target;
            var npc = station.CurrentCustomer;

            // Header bar
            DrawHeader(station.gameObject.name, npc != null);

            GUILayout.Space(6f);

            // Active NPC section
            if (npc != null)
            {
                EditorGUILayout.LabelField("ACTIVE NPC", EditorStyles.miniLabel);
                var rect = EditorGUILayout.GetControlRect(false, 18f);
                EditorGUI.ObjectField(new Rect(rect.x, rect.y, rect.width - 60f, 18f), "NPC", npc, typeof(GameObject), false);
                if (GUI.Button(new Rect(rect.xMax - 56f, rect.y, 52f, 18f), "Select", EditorStyles.miniButton))
                    Selection.activeGameObject = npc;

                var fsm = npc.GetComponent<CustomerStateMachine>();
                if (fsm != null)
                {
                    DrawNPCStateSection(fsm);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("No active customer", MessageType.Info);
            }

            // Station-specific details
            DrawStationSpecificDetails(station, npc);
        }

        private void DrawHeader(string name, bool occupied)
        {
            var rect = EditorGUILayout.GetControlRect(false, 36f);
            GUI.color = occupied ? OccupiedColor * 0.35f : FreeColor * 0.35f;
            GUI.DrawTexture(rect, EditorGUIUtility.whiteTexture);
            GUI.color = Color.white;

            var style = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                normal = new() { textColor = occupied ? OccupiedColor : FreeColor }
            };
            var label = $"{name} — {(occupied ? "Occupied" : "Free")}";
            GUI.Label(rect, label, style);
        }

        private void DrawNPCStateSection(CustomerStateMachine fsm)
        {
            GUILayout.Space(4f);
            EditorGUILayout.LabelField("NPC STATE", EditorStyles.miniLabel);

            var stateName = fsm.CurrentState?.GetType().Name ?? "None";
            var stateColor = GetStateColor(stateName);
            var barHeight = 8f;
            var barRect = EditorGUILayout.GetControlRect(false, barHeight);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * Mathf.Clamp01(fsm.Patience?.CurrentPatience / Mathf.Max(1f, fsm.Patience.MaxPatience) ?? 1f), barHeight), stateColor);

            var label = $"{stateName} — {fsm.Patience?.CurrentPatience:F0}/{fsm.Patience?.MaxPatience:F0} patience";
            var miniStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
            EditorGUILayout.LabelField(label, miniStyle);

            if (fsm.HasRequest)
            {
                GUILayout.Space(2f);
                EditorGUILayout.LabelField("REQUEST", EditorStyles.miniLabel);
                var reqType = fsm.Request.Type.ToString().Replace("Job", "").Replace("Purchase", "");
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.SelectableLabel(reqType, EditorStyles.miniLabel);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                GUILayout.Space(4f);
            }
        }

        private static Color GetStateColor(string stateName) => stateName switch
        {
            "ExitSatisfiedState" or "SpawnState" => new(0.25f, 0.75f, 0.35f),
            "NavigateToStationState" or "WaitAtStationState" or "WaitMinigameEndState" => new(0.85f, 0.65f, 0.15f),
            "ExitAngryState" => new(0.8f, 0.2f, 0.25f),
            _ => new(0.45f, 0.45f, 0.45f)
        };

        protected virtual void DrawStationSpecificDetails(StationComponent station, GameObject npc) { }
    }
}
