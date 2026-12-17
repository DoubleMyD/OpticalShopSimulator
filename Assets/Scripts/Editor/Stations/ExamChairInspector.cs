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
            var snellenStation = station as SnellenTestStation;
            var session = snellenStation != null ? snellenStation.ActiveSession : null;

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("EYE TEST", EditorStyles.miniLabel);

            if (session != null && session.Data != null && session.IsActive)
            {
                var step = session.CurrentStep;
                var targetStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperLeft };
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.LabelField($"Phase: {step.StepLabel}", targetStyle);
                EditorGUILayout.LabelField($"Target: {step.TargetValue:F2}", targetStyle);
                EditorGUILayout.LabelField($"Dial: {step.CurrentValue:F2}", targetStyle);
                EditorGUI.EndDisabledGroup();

                float distance = Mathf.Abs(step.CurrentValue - step.TargetValue);
                bool inBand = distance <= step.PerfectTolerance + 0.0001f;
                var statusColor = inBand ? new Color(0.3f, 0.85f, 0.4f) : new Color(0.75f, 0.6f, 0.15f);
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.LabelField(inBand ? "Band: Perfect Fit" : "Band: Sloppy Fit", targetStyle);
                EditorGUI.EndDisabledGroup();

                float distPct = Mathf.InverseLerp(6f, 0f, distance);
                var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * distPct, BarHeight), statusColor);

                var pctStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
                EditorGUILayout.LabelField($"Distance: {distance:F2}", pctStyle);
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
