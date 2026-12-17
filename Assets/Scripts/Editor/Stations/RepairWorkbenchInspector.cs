using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.RepairWorkbench;
using UnityEditor;
using UnityEngine;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Editor
{
    [CustomEditor(typeof(RepairWorkbenchStation))]
    public class RepairWorkbenchInspector : StationInspector
    {
        private const float BarHeight = 8f;

        protected override void DrawStationSpecificDetails(StationComponent station, GameObject npc)
        {
            var rw = (RepairWorkbenchStation)station;
            var session = rw.ActiveSession;

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("REPAIR WORKBENCH", EditorStyles.miniLabel);

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.LabelField($"Effective tier: {rw.EffectiveStationTier} (T2 Ultrasonic: {rw.HasRepairBenchT2})", EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();

            if (session != null && session.IsActive && session.DomainSession != null)
            {
                GUILayout.Space(4f);
                DrawTaskProgress(session, session.DomainSession);
            }
            else
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.Toggle("Session active", false);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                if (npc == null)
                    EditorGUILayout.HelpBox("No customer at bench — no repair session possible", MessageType.Info);
                else
                    EditorGUILayout.HelpBox("No active repair session — customer waiting or at bench", MessageType.Info);
            }
        }

        private void DrawTaskProgress(RepairWorkbenchSession session, DomainRepairSession domain)
        {
            var taskType = domain.TaskType;
            int attemptNum = Mathf.Clamp(domain.AttemptsUsed + 1, 1, DomainRepairSession.MAX_ATTEMPTS);
            EditorGUILayout.LabelField($"Task: {taskType} | Attempt {attemptNum}/{DomainRepairSession.MAX_ATTEMPTS}", EditorStyles.miniLabel);
            GUILayout.Space(2f);

            switch (taskType)
            {
                case DomainRepairTaskType.LooseScrew:
                    DrawScrewTask(domain);
                    break;
                case DomainRepairTaskType.BentFrame:
                    DrawBentFrameTask(domain);
                    break;
                case DomainRepairTaskType.BrokenArm:
                    DrawBrokenArmTask(session, domain);
                    break;
            }
        }

        private void DrawScrewTask(DomainRepairSession domain)
        {
            float fillPct = Mathf.Clamp01(domain.TorqueProgress);
            EditorGUILayout.LabelField("Loose Screw — Hold [E] to torque", EditorStyles.miniLabel);

            var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));

            Color fillColor = fillPct > domain.LooseScrewGreenMax ? new(0.8f, 0.2f, 0.25f) : new(0.3f, 0.75f, 0.4f);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * fillPct, BarHeight), fillColor);

            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
            EditorGUILayout.LabelField($"Torque: {fillPct:P0} (Green: {domain.LooseScrewGreenMin:P0}-{domain.LooseScrewGreenMax:P0})", labelStyle);
        }

        private void DrawBentFrameTask(DomainRepairSession domain)
        {
            float maxAngle = DomainRepairSession.BENT_FRAME_MAX_ANGLE_DEGREES;
            float needlePos = Mathf.Clamp01((domain.CurrentNeedleAngleDegrees / maxAngle + 1f) * 0.5f);
            EditorGUILayout.LabelField($"Bent Frame — Pass {domain.CurrentBentFramePass}/2 (Press [Space])", EditorStyles.miniLabel);

            var barRect = EditorGUILayout.GetControlRect(false, BarHeight);
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));

            float needleX = barRect.x + barRect.width * needlePos;
            EditorGUI.DrawRect(new Rect((int)needleX - 1, barRect.y, 3, BarHeight), Color.white);

            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
            EditorGUILayout.LabelField($"Needle: {domain.CurrentNeedleAngleDegrees:F1}° (Green ±{domain.BentFrameGreenHalfAngle:F1}°)", labelStyle);
        }

        private void DrawBrokenArmTask(RepairWorkbenchSession session, DomainRepairSession domain)
        {
            EditorGUILayout.LabelField($"Broken Arm — Target: {domain.RequiredArmSide} {domain.RequiredArmColor}", EditorStyles.miniLabel);
            EditorGUI.BeginDisabledGroup(true);
            var options = session.ArmCaddyOptions;
            for (int i = 0; i < options.Length; i++)
            {
                bool isMatch = options[i].Side == domain.RequiredArmSide && options[i].Color == domain.RequiredArmColor;
                string label = isMatch ? $"  [{i + 1}] {options[i].DisplayLabel} (target)" : $"  [{i + 1}] {options[i].DisplayLabel}";
                EditorGUILayout.LabelField(label, EditorStyles.miniLabel);
            }
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }
    }
}
