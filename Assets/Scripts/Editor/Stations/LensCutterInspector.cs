using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.LensCutter;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(LensCutterStation))]
    public class LensCutterInspector : StationInspector
    {
        private const float BarHeight = 8f;

        protected override void DrawStationSpecificDetails(StationComponent station, GameObject npc)
        {
            var lc = (LensCutterStation)station;
            var session = lc.ActiveSession;

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("LENS CUTTER", EditorStyles.miniLabel);

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.Toggle("Frame loaded", lc.HasFrame);
            EditorGUILayout.Toggle("Lens loaded", lc.HasLens);
            EditorGUILayout.Toggle("Ticket loaded", lc.HasTicket);
            EditorGUILayout.Toggle("Finished product on tray", lc.HasFinishedProduct);
            EditorGUILayout.Toggle("Auto-Feed Clamp", lc.HasAutoFeedClamp);
            if (lc.InstalledHead != null)
            {
                EditorGUILayout.TextField("Installed Head", $"{lc.InstalledHead.Type} ({lc.InstalledHead.CutsRemaining}/{lc.InstalledHead.MaxCuts}) [{lc.CurrentLedColor}]");
            }
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();

            if (session != null && session.IsActive)
            {
                GUILayout.Space(4f);
                EditorGUILayout.LabelField($"CUTTING PROGRESS ({session.Stage} / T{session.MaterialTier})", EditorStyles.miniLabel);

                float progressPct = Mathf.Clamp01(session.NormalizedProgress);
                DrawBar(progressPct, new Color(0.3f, 0.75f, 0.4f), $"Progress: {session.CurrentProgress:F0}%");

                if (session.HasStressBar)
                {
                    float stressPct = Mathf.Clamp01(session.NormalizedStress);
                    Color stressColor = stressPct > 0.75f ? new(0.8f, 0.2f, 0.25f) : new(0.85f, 0.65f, 0.15f);
                    DrawBar(stressPct, stressColor, $"Stress: {session.CurrentStress:F0}% (hazard > 75%)");
                }

                GUILayout.Space(2f);
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.Toggle("Braking (Space held)", session.IsBraking);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();
            }
            else if (lc.HasFinishedProduct)
            {
                GUILayout.Space(4f);
                EditorGUILayout.HelpBox("Assembled glasses on output tray — ready for pickup", MessageType.Info);
            }
        }

        private void DrawBar(float progress, Color color, string labelText)
        {
            var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * Mathf.Clamp01(progress), BarHeight), color);

            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
            EditorGUILayout.LabelField(labelText, labelStyle);
        }
    }
}

