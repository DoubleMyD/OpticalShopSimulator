using System;
using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(CustomerStateMachine))]
    public class CustomerFSMInspector : UnityEditor.Editor
    {
        private const float HeaderHeight = 42f;
        private const int StepBoxWidth = 110;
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
            {
                DrawRequestSection(sm, sm.Request);
                DrawFlowPathSection(sm);
            }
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

            if ((type == "WaitMinigameEndState" || type == "RepairWorkbenchMinigameState" || type == "SnellenTestMinigameState") && sm.AssignedStation != null)
            {
                label = "Minigame Chair";
                return sm.AssignedStation.GetWaitMinigamePoint();
            }

            if ((type == "QueueAtDeskState" || type == "QueueState" || type == "JoinQueueState" || type == "StandingQueueState" || type == "SeatedQueueState" || type == "QueueAtLobbyChairState" || type == "QueueAtStationState") && sm.ActiveQueueSlot != null)
            {
                label = "Queue Position";
                Vector3 pos = sm.ActiveQueueSlot.GetWaitPosition();
                // Return a dummy transform at the queue position; InspectorObjectField handles GameObject via Selection below
                // For display purposes, use the queued NPC's transform as the destination
                return null; // queue position is computed, not a single Transform object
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

        private void DrawRequestSection(CustomerStateMachine sm, CustomerRequest req)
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
                case RequestType.SnellenTest:
                    DrawEyeExamRequest(req);
                    break;
                case RequestType.FrameSale:
                    DrawComponents(req.FrameItemId, req.LensItemId);
                    DrawFrameSalePrescription(sm, req);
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
            var catalog = GameCompositionRoot.Instance?.StationCatalog;  // 09: catalog via GCR (EconomyManager died)
            var defA = catalog?.GetEntry(itemIdA);
            var defB = catalog?.GetEntry(itemIdB);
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

        private void DrawEyeExamRequest(CustomerRequest req)
        {
            GUILayout.Space(1f);

            // Target right eye (OD)
            EditorGUILayout.LabelField("  Target OD", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOD, "OD target");

            // Target left eye (OS)
            EditorGUILayout.LabelField("  Target OS", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOS, "OS target");

            if (req.RequiresAstigmatism)
            {
                var astColor = new Color(0.85f, 0.6f, 0.15f);
                EditorGUILayout.HelpBox("  Astigmatism test required (CYL + AXIS)", MessageType.Warning);
            }

            // Exam results if station is occupied
            DrawExamResults(req);
        }

        private void DrawMeasurementDetail(EyeMeasurement m, string label)
        {
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(
                $"{m.Sphere:+0.00;-0.00;0.00} / CYL {m.Cylinder:+0.00;-0.00;+0.00} / AXIS {m.Axis:0}°",
                EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }

        private void DrawExamResults(CustomerRequest req)
        {
            var station = ((CustomerStateMachine)target).AssignedStation;
            if (station is not SnellenTestStation ecs) return;

            var examData = ecs.GetCurrentExamData();
            if (examData == null) return;

            GUILayout.Space(2f);
            EditorGUILayout.LabelField("  EXAM RESULTS", EditorStyles.miniLabel);

            // Measured OD
            DrawMeasuredRow("OD", examData.MeasuredOD, examData.TargetOD, req.RequiresAstigmatism);

            // Measured OS
            DrawMeasuredRow("OS", examData.MeasuredOS, examData.TargetOS, req.RequiresAstigmatism);
        }

        private void DrawMeasuredRow(string eye, EyeMeasurement measured, EyeMeasurement target, bool hasAstigmatism)
        {
            string status = "—";
            Color statusColor = Color.gray;

            // Sphere pass/fail — use tolerance from economy manager (approximate for inspector display)
            float sphereTol = GetInspectorSphereTolerance();
            if (Mathf.Abs(measured.Sphere - target.Sphere) <= sphereTol)
            {
                status = "PASS";
                bool perfect = Mathf.Abs(measured.Sphere - target.Sphere) <= 0.25f;
                status = perfect ? "PERFECT" : "PASS";
                statusColor = perfect ? new Color(0.3f, 0.8f, 0.4f) : new Color(0.3f, 0.65f, 0.85f);
            }
            else
            {
                status = "MISSED";
                statusColor = new Color(0.85f, 0.3f, 0.25f);
            }

            // Cylinder pass/fail if astigmatism was tested
            if (hasAstigmatism)
            {
                float cylTol = 0.5f;
                if (Mathf.Abs(measured.Cylinder - target.Cylinder) <= cylTol)
                    status += "/CYL PASS";
                else
                    status += "/CYL MISSED";
            }

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(
                $"{eye} Measured: {measured.Sphere:+0.00;-0.00;0.00}  Target: {target.Sphere:+0.00;-0.00;0.00}  [{status}]",
                EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }

        private float GetInspectorSphereTolerance()
        {
            int rep = GameCompositionRoot.Instance?.ReputationRepository.GetReputationEngine().CurrentLevel ?? 1;  // 09: rep via clean repo
            return rep >= 5 ? 0.5f : rep >= 3 ? 0.75f : 1.5f;
        }

        private void DrawRequestDetail(string text)
        {
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(text, EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }

        // ── Flow Path Section ──────────────────────────────────────────────

        private void DrawFlowPathSection(CustomerStateMachine sm)
        {
            GUILayout.Space(6f);
            EditorGUILayout.LabelField("FLOW PATH", EditorStyles.miniLabel);

            string[] steps = GetRequestSteps(sm.Request.Type);
            bool[] completed = GetCompletedSteps(steps, sm);
            int currentStep = GetCurrentStepIndex(steps, sm);

            // Step row with horizontal layout
            float totalWidth = steps.Length * (StepBoxWidth + 12f) - 12f;
            GUILayout.BeginHorizontal();
            GUILayout.Space(4f);
            for (int i = 0; i < steps.Length; i++)
            {
                DrawFlowStep(steps[i], i, completed[i], i == currentStep, GetFlowColor(sm.Request.Type));
                if (i < steps.Length - 1)
                    GUILayout.Label("→", EditorStyles.miniLabel);
            }
            GUILayout.EndHorizontal();

            // Available stations for each step
            GUILayout.Space(4f);
            if (currentStep >= 0 && currentStep < steps.Length)
                DrawAvailableStations(steps[currentStep], sm);

            // Special info: lens cutter status for FrameSale
            if (sm.Request.Type == RequestType.FrameSale)
                DrawLensCutterStatus();
        }

        private string[] GetRequestSteps(RequestType type) => type switch
        {
            RequestType.SnellenTest => new[] { "Desk", "ExamChair", "ExitSatisfied" },
            RequestType.FrameSale => new[] { "Desk", "ExamChair", "WaitingForGlasses", "ExitSatisfied" },
            RequestType.RepairJob => new[] { "Desk", "RepairBench", "BackToDesk", "ExitSatisfied" },
            RequestType.AccessoryPurchase => new[] { "Desk", "ExitSatisfied" },
            _ => System.Array.Empty<string>()
        };

        private int GetCurrentStepIndex(string[] steps, CustomerStateMachine sm)
        {
            if (sm.CurrentState == null) return -1;
            var state = sm.CurrentState.GetType().Name;

            // ExitSatisfied/ExitAngry → final step completed
            if (state == "ExitSatisfiedState" || state == "ExitAngryState")
                return steps.Length - 1;

            // WaitingForGlasses → step 3 (index 2) for FrameSale
            if (state == "WaitingForGlassesState")
            {
                int idx = Array.FindIndex(steps, s => s == "WaitingForGlasses");
                return idx >= 0 ? idx : -1;
            }

            // QueueAtDeskState → back to desk (RepairJob) or initial desk
            if (state == "QueueAtDeskState")
            {
                if (sm.Request.Type == RequestType.RepairJob)
                    return Array.FindIndex(steps, s => s == "BackToDesk");
                return 0; // Desk
            }

            // WaitMinigameEndState / RepairWorkbenchMinigameState / SnellenTestMinigameState → exam chair or repair bench in progress
            if (state == "WaitMinigameEndState" || state == "RepairWorkbenchMinigameState" || state == "SnellenTestMinigameState")
            {
                var station = sm.AssignedStation;
                if (station is SnellenTestStation)
                    return Array.FindIndex(steps, s => s == "ExamChair");
                if (station != null)
                    return Array.FindIndex(steps, s => s == "RepairBench");
                return -1;
            }

            // NavigateToStationState → moving to next step
            if (state == "NavigateToStationState")
            {
                var station = sm.AssignedStation;
                int idx;
                if (station is SnellenTestStation)
                    idx = Array.FindIndex(steps, s => s == "ExamChair");
                else if (station != null && !(station is CustomerDeskStation))
                    idx = Array.FindIndex(steps, s => s == "RepairBench");
                else
                    return -1;
                // If we're navigating TO this step, it's the current one (not yet completed)
                return idx >= 0 ? idx : -1;
            }

            // WaitAtStationState → at station waiting for minigame
            if (state == "WaitAtStationState")
            {
                var station = sm.AssignedStation;
                int idx;
                if (station is SnellenTestStation)
                    idx = Array.FindIndex(steps, s => s == "ExamChair");
                else
                    idx = Array.FindIndex(steps, s => s == "RepairBench");
                return idx >= 0 ? idx : -1;
            }

            // Desk initial step
            return Array.FindIndex(steps, s => s == "Desk");
        }

        private bool[] GetCompletedSteps(string[] steps, CustomerStateMachine sm)
        {
            bool[] result = new bool[steps.Length];
            int currentIdx = GetCurrentStepIndex(steps, sm);
            for (int i = 0; i < currentIdx; i++)
                result[i] = true;
            return result;
        }

        private Color GetFlowColor(RequestType type) => type switch
        {
            RequestType.SnellenTest => new(0.4f, 0.75f, 0.85f),
            RequestType.FrameSale => new(0.85f, 0.6f, 0.2f),
            RequestType.RepairJob => new(0.6f, 0.4f, 0.85f),
            RequestType.AccessoryPurchase => StateGreen,
            _ => Color.gray
        };

        private void DrawFlowStep(string label, int index, bool completed, bool current, Color color)
        {
            var rect = EditorGUILayout.GetControlRect(false, StepBoxWidth);

            // Background
            float bgAlpha = current ? 0.5f : completed ? 0.35f : 0.15f;
            GUI.color = new Color(color.r, color.g, color.b, bgAlpha);
            GUI.DrawTexture(rect, EditorGUIUtility.whiteTexture);
            GUI.color = Color.white;

            // Border
            GUI.backgroundColor = current ? color : completed ? StateGreen * 1.2f : new(0.35f, 0.35f, 0.4f);
            var borderRect = new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2);
            EditorGUI.DrawRect(borderRect, GUI.backgroundColor);
            GUI.backgroundColor = Color.white;

            // Label
            var style = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 9,
                normal = new() { textColor = current ? color : completed ? Color.white : new(0.6f, 0.6f, 0.7f) }
            };

            // Checkmark or number
            string displayText;
            if (completed)
                displayText = $"✓ {label}";
            else if (current)
                displayText = $"> {label}";
            else
                displayText = $"{index + 1}. {label}";

            var labelRect = new Rect(rect.x, rect.yMax - 18f, rect.width, 16f);
            GUI.Label(labelRect, displayText, style);
        }

        private void DrawAvailableStations(string stepName, CustomerStateMachine sm)
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery;
            if (stationQuery == null) return;

            string stationType = stepName switch
            {
                "ExamChair" => "ExamChairStation",
                "RepairBench" => "RepairWorkbenchStation",
                "Desk" => "CustomerDeskStation",
                "WaitingForGlasses" => "LensCutterStation",
                _ => null
            };

            if (string.IsNullOrEmpty(stationType)) return;

            GUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(true);
            GUILayout.Label("  Available:", EditorStyles.miniLabel, GUILayout.Width(70f));

            var stations = stationQuery.GetActiveStations();
            foreach (var s in stations)
            {
                if (s.GetType().Name == stationType && !s.IsReserved)
                    GUILayout.Label($"  ● {s.gameObject.name}", EditorStyles.miniLabel);
            }

            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
            GUILayout.EndHorizontal();
        }

        private void DrawPrescriptionInfo(CustomerStateMachine sm, float targetValue)
        {
            if (!sm.HasRequest) return;

            string[] steps = GetRequestSteps(sm.Request.Type);
            int currentIdx = GetCurrentStepIndex(steps, sm);
            int examChairIdx = System.Array.IndexOf(steps, "ExamChair");

            bool done = currentIdx >= 0 && currentIdx >= examChairIdx;

            string statusLabel;
            if (targetValue == 0f)
                statusLabel = "No prescription needed (0 D)";
            else if (done)
                statusLabel = $"Evaluated — target: {targetValue:+0.0;-0.0} D";
            else
                statusLabel = $"Needed — {targetValue:+0.0;-0.0} D (not yet evaluated)";

            DrawRequestDetail(statusLabel);
        }

        private void DrawFrameSalePrescription(CustomerStateMachine sm, CustomerRequest req)
        {
            // Target prescription (always available)
            GUILayout.Space(1f);
            EditorGUILayout.LabelField("  Target OD", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOD, "OD target");

            EditorGUILayout.LabelField("  Target OS", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOS, "OS target");

            // Measured results (available after exam completes)
            if (req.MeasuredOD.Sphere != 0f || req.MeasuredOD.Cylinder != 0f || req.MeasuredOS.Sphere != 0f || req.MeasuredOS.Cylinder != 0f)
            {
                GUILayout.Space(2f);
                EditorGUILayout.LabelField("  MEASURED", EditorStyles.miniLabel);

                DrawMeasuredRow("OD", req.MeasuredOD, req.TargetOD, req.RequiresAstigmatism);
                DrawMeasuredRow("OS", req.MeasuredOS, req.TargetOS, req.RequiresAstigmatism);
            }
        }

        private void DrawLensCutterStatus()
        {
            var station = UnityEngine.Object.FindAnyObjectByType<LensCutterStation>(FindObjectsInactive.Include);
            var session = station != null ? station.ActiveSession : null;
            if (session != null && session.IsActive)
            {
                GUILayout.BeginHorizontal();
                EditorGUI.BeginDisabledGroup(true);
                GUILayout.Label("  Lab:", EditorStyles.miniLabel, GUILayout.Width(70f));
                GUILayout.Label($"● Cutting ({session.Stage}) — {session.CurrentProgress:F0}% progress, {session.CurrentStress:F0}% stress", EditorStyles.miniLabel);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();
                GUILayout.EndHorizontal();
            }
        }
    }
}
