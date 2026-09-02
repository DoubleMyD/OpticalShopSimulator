using System;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(CustomerStateMachine))]
    public class CustomerFSMInspector : UnityEditor.Editor
    {
        private const float HeaderHeight = 42f;
        private Transform _currentDestination = null;
        private static readonly Color StateGreen = new(0.25f, 0.75f, 0.35f);
        private static readonly Color StateYellow = new(0.85f, 0.65f, 0.15f);
        private static readonly Color StateRed = new(0.8f, 0.2f, 0.25f);

        public override void OnInspectorGUI()
        {
            if (!Application.isPlaying)
            {
                base.OnInspectorGUI();
                return;
            }

            var sm = (CustomerStateMachine)target;

            // Header bar with colored state name
            var smState = sm.CurrentState;
            var stateType = smState?.GetType().Name ?? "None";
            DrawHeader(stateType, GetStateColor(stateType));

            GUILayout.Space(4f);

            // Patience section
            DrawPatienceSection(sm.Patience);

            // Station section
            DrawStationSection(sm.AssignedStation);

            // Destination section
            string destLabel;
            Transform currentDest = GetCurrentDestination(sm, out destLabel);
            _currentDestination = currentDest;
            DrawDestinationSection(destLabel, _currentDestination);

            // Movement section
            DrawMovementSection(sm.Navigator);

            // Request section
            if (sm.HasRequest)
                DrawRequestSection(sm.Request);
        }

        private void DrawHeader(string stateName, Color color)
        {
            var rect = EditorGUILayout.GetControlRect(false, HeaderHeight);

            // Background
            GUI.color = new(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f);
            GUI.DrawTexture(rect, EditorGUIUtility.whiteTexture);
            GUI.color = Color.white;

            // State name - white text on colored background
            var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 14, normal = new() { textColor = Color.white } };
            GUI.Label(rect, stateName, style);
        }

        private void DrawPatienceSection(CustomerPatience patience)
        {
            if (patience == null) return;

            GUILayout.Label("PATIENCE", EditorStyles.miniLabel);
            var progress = patience.CurrentPatience / patience.MaxPatience;
            var pctText = $"{progress:P0}";

            // Color bar
            var color = GetPatienceColor(progress);
            var barHeight = 8f;
            var barRect = EditorGUILayout.GetControlRect(false, barHeight);
            EditorGUI.DrawRect(barRect, new Color(0.2f, 0.2f, 0.2f));
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * Mathf.Clamp01(progress), barHeight), color);

            // Percentage label below bar
            var pctStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter };
            EditorGUILayout.LabelField(pctText, pctStyle);

            if (patience.IsPaused)
                EditorGUILayout.HelpBox("Decay paused", MessageType.Info);
        }

        private void DrawStationSection(StationComponent station)
        {
            GUILayout.Label("STATION", EditorStyles.miniLabel);
            var name = station != null ? station.gameObject.name : "None";
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.TextField(name, EditorStyles.textField);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }

        private void DrawMovementSection(CustomerNavigator navigator)
        {
            if (navigator == null) return;

            GUILayout.Label("MOVEMENT", EditorStyles.miniLabel);
            var walking = navigator.IsWalking;
            var dotColor = walking ? StateYellow : new(0.3f, 0.65f, 0.35f);
            var statusText = walking ? ">> Moving to destination" : "● Stationary";

            var rect = EditorGUILayout.GetControlRect(false, 14f);

            // Dot indicator
            Rect dotRect = new(rect.xMin + 8f, rect.yMax - 7f, 12f, 12f);
            EditorGUI.DrawRect(dotRect, dotColor);

            // Status text next to dot
            var statusStyle = new GUIStyle(EditorStyles.miniLabel) { fontSize = 9 };
            GUI.Label(new Rect(dotRect.xMax + 4f, rect.yMin, rect.width - 50f, 14f), statusText, statusStyle);
        }

        private Transform GetCurrentDestination(CustomerStateMachine sm, out string label)
        {
            if (sm.CurrentState == null) { label = ""; return null; }

            var type = sm.CurrentState.GetType().Name;

            if (type == "NavigateToStationState" && sm.AssignedStation != null)
            {
                label = "Approach Point";
                return sm.AssignedStation.GetApproachPoint();
            }

            if (type == "WaitMinigameEndState" && sm.AssignedStation != null)
            {
                label = "Minigame Chair";
                return sm.AssignedStation.GetWaitMinigamePoint();
            }

            if ((type == "QueueAtDeskState" || type == "QueueState") && sm.QueuePoint != null)
            {
                label = "Queue Position";
                return sm.QueuePoint;
            }

            if (type == "QueueAtDeskState")
            {
                // Queue positions are computed from desk geometry — no single Transform source
                label = "Queue Position";
                return null;
            }

            label = "";
            return null;
        }

        private void DrawDestinationSection(string destLabel, Transform dest)
        {
            GUILayout.Label("DESTINATION", EditorStyles.miniLabel);

            if (dest != null && Application.isPlaying)
            {
                // Label + ObjectField in single row
                var destRect = EditorGUILayout.GetControlRect(false, 16f);
                EditorGUI.LabelField(new Rect(destRect.x, destRect.y, 90f, 16f), destLabel, EditorStyles.miniLabel);
                EditorGUILayout.ObjectField(dest, typeof(Transform), false);
            }
        }

        private static Color GetStateColor(string stateName) => stateName switch
        {
            "ExitSatisfiedState" or "SpawnState" => StateGreen,
            "NavigateToStationState" or "WaitAtStationState" or "InteractState" or "QueueState" => StateYellow,
            "ExitAngryState" => StateRed,
            _ => new(0.45f, 0.45f, 0.45f)
        };

        private static Color GetPatienceColor(float progress) => progress switch
        {
            > 0.6f => new(0.3f, 0.75f, 0.4f),
            > 0.3f => StateYellow,
            _ => StateRed
        };

        private void DrawRequestSection(CustomerRequest req)
        {
            GUILayout.Label("REQUEST", EditorStyles.miniLabel);

            var typeLabel = req.Type.ToString().Replace("Job", "").Replace("Purchase", "");
            var labelStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 10 };
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(typeLabel, labelStyle);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();

            switch (req.Type)
            {
                case RequestType.EyeExam:
                    DrawRequestDetail($"Target prescription: {req.TargetPrescriptionValue:F1} D");
                    break;
                case RequestType.FrameSale:
                    DrawComponents(req.FrameItemId, req.LensItemId);
                    break;
                case RequestType.RepairJob:
                    DrawRequestDetail("No materials needed — service only");
                    break;
                case RequestType.AccessoryPurchase:
                    DrawRequestDetail(req.AccessoryItemId);
                    break;
            }

            var stockColor = req.HasAllStock ? new Color(0.3f, 0.75f, 0.4f) : StateRed;
            GUILayout.Space(2f);
            var dotRect = EditorGUILayout.GetControlRect(false, 12f);
            EditorGUI.DrawRect(new Rect(dotRect.xMin + 8f, dotRect.yMax - 6f, 8f, 8f), stockColor);
            EditorGUI.LabelField(new Rect(dotRect.xMin + 20f, dotRect.yMin, 200f, 12f),
                req.HasAllStock ? "All stock available" : "Missing items",
                EditorStyles.miniLabel);

            GUILayout.Space(4f);
        }

        private void DrawComponents(string itemIdA, string itemIdB)
        {
            EconomyManager econ = EconomyManager.Instance;
            var defA = econ?.GetCatalogEntry(itemIdA);
            var defB = econ?.GetCatalogEntry(itemIdB);
            var nameA = defA != null ? defA.displayName : itemIdA;
            var nameB = defB != null ? defB.displayName : itemIdB;
            DrawComponentRow(nameA, "Frame", itemIdA);
            DrawComponentRow(nameB, "Lens", itemIdB);
        }

        private void DrawComponentRow(string displayName, string category, string itemId)
        {
            GUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(true);
            GUILayout.Label(displayName, EditorStyles.miniLabel, GUILayout.Width(140f));
            GUILayout.Label($"[{category}]", EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
            GUILayout.EndHorizontal();
        }

        private void DrawRequestDetail(string text)
        {
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(text, EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }
    }
}
