using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(SnellenTestStation))]
    public class ExamChairInspector : StationInspector
    {
        private const float BarHeight = 8f;

        protected override void DrawStationSpecificDetails(StationComponent station, GameObject npc)
        {
            var session = SnellenTestSession.Active;

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("EYE TEST", EditorStyles.miniLabel);

            if (session != null && session.Data != null)
            {
                // Target prescription
                var targetStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperLeft };
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.LabelField($"Target: {session.Data.TargetPrescriptionValue:F1} D", targetStyle);
                EditorGUILayout.LabelField($"Dial: {session.CurrentValue:F1} D", targetStyle);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                // Perfect fit status
                var perfectColor = session.Data.IsPerfectFit ? new Color(0.3f, 0.85f, 0.4f) : new Color(0.75f, 0.6f, 0.15f);
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.LabelField(session.Data.IsPerfectFit ? "Status: Perfect fit possible" : "Status: Within tolerance range", targetStyle);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                // Distance bar from target
                float distance = Mathf.Abs(session.CurrentValue - session.Data.TargetPrescriptionValue);
                float distPct = Mathf.InverseLerp(6f, 0f, distance);
                var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * distPct, BarHeight), perfectColor);

                var pctStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
                EditorGUILayout.LabelField($"Distance: {distance:F2} D", pctStyle);
            }
            else if (npc == null)
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.Toggle("Session active", session != null);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                EditorGUILayout.HelpBox("No customer seated — no eye test possible", MessageType.Info);
            }
            else
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.Toggle("Session active", session != null);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                EditorGUILayout.HelpBox("No active eye test — customer waiting at chair", MessageType.Info);
            }
        }
    }
}
