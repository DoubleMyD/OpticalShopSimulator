using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.RepairWorkbench;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(RepairWorkbenchStation))]
    public class RepairWorkbenchInspector : StationInspector
    {
        private const float BarHeight = 8f;

        protected override void DrawStationSpecificDetails(StationComponent station, GameObject npc)
        {
            var session = RepairWorkbenchSession.Active;

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("REPAIR WORKBENCH", EditorStyles.miniLabel);

            // Station tier
            var rw = (RepairWorkbenchStation)station;
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.LabelField($"Station tier: {rw.StationTier}", EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();

            if (session != null && session.IsActive)
            {
                GUILayout.Space(4f);
                DrawTaskProgress(session);
            }
            else
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.Toggle("Session active", session != null);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                if (npc == null)
                    EditorGUILayout.HelpBox("No customer at bench — no repair session possible", MessageType.Info);
                else
                    EditorGUILayout.HelpBox("No active repair session — customer waiting or at desk", MessageType.Info);
            }
        }

        private void DrawTaskProgress(RepairWorkbenchSession session)
        {
            var taskType = session.TaskType;
            EditorGUILayout.LabelField($"Task: {taskType}", EditorStyles.miniLabel);
            GUILayout.Space(2f);

            switch (taskType)
            {
                case RepairTaskType.LooseScrew:
                    DrawScrewTask(session);
                    break;
                case RepairTaskType.BentFrame:
                    DrawBentFrameTask(session);
                    break;
                case RepairTaskType.BrokenArm:
                    DrawBrokenArmTask(session);
                    break;
            }
        }

        private void DrawScrewTask(RepairWorkbenchSession session)
        {
            float fillPct = Mathf.Clamp01(session.ScrewProgress);
            EditorGUILayout.LabelField("Loose Screw — Hold [E] to fill meter", EditorStyles.miniLabel);

            var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));

            // Green zone visualization (would need config — show fill as a single bar)
            Color fillColor = fillPct > 1f ? new(0.8f, 0.2f, 0.25f) : new(0.3f, 0.75f, 0.4f);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * fillPct, BarHeight), fillColor);

            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
            EditorGUILayout.LabelField($"Fill: {fillPct:P0}", labelStyle);
        }

        private void DrawBentFrameTask(RepairWorkbenchSession session)
        {
            float needlePos = Mathf.Clamp01((session.NeedlePosition + 1f) / 2f); // normalize -1..1 -> 0..1
            EditorGUILayout.LabelField("Bent Frame — Press [Space] when needle aligns", EditorStyles.miniLabel);

            var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));

            // Needle marker (white line at needle position)
            float needleX = barRect.x + barRect.width * needlePos;
            EditorGUI.DrawRect(new Rect((int)needleX - 1, barRect.y, 3, BarHeight), Color.white);

            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
            EditorGUILayout.LabelField($"Needle: {session.NeedlePosition:F2}", labelStyle);
        }

        private void DrawBrokenArmTask(RepairWorkbenchSession session)
        {
            EditorGUILayout.LabelField("Broken Arm — Select correct arm from tray", EditorStyles.miniLabel);
            EditorGUI.BeginDisabledGroup(true);
            for (int i = 0; i < session.ArmTrayOptions.Length; i++)
            {
                string label = i == session.CorrectArmIndex ? $"  [{i + 1}] {session.ArmTrayOptions[i]} (correct)" : $"  [{i + 1}] {session.ArmTrayOptions[i]}";
                EditorGUILayout.LabelField(label, EditorStyles.miniLabel);
            }
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }
    }
}
