using Blocks.Gameplay.Customers;
using OpticalShop.Adapters.Composition;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.SnellenTest;
using UnityEditor;
using UnityEngine;

namespace Blocks.Editor
{
    [CustomEditor(typeof(CustomerDeskStation))]
    public class CustomerDeskInspector : StationInspector
    {
        private const float BarHeight = 8f;
        private const int StepBoxWidth = 110;
        private static readonly Color StateGreen = new(0.25f, 0.75f, 0.35f);
        private static readonly Color StateYellow = new(0.85f, 0.65f, 0.15f);
        private static readonly Color StateRed = new(0.8f, 0.2f, 0.25f);

        protected override void DrawStationSpecificDetails(StationComponent station, GameObject npc)
        {
            var desk = (CustomerDeskStation)station;

            // Queue section
            GUILayout.Space(4f);
            EditorGUILayout.LabelField("DESK QUEUE", EditorStyles.miniLabel);

            var queue = desk.Queue;
            int queueCount = queue == null ? 0 : queue.Count;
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

                    var fsm = queuedNPC.GetComponent<CustomerStateMachine>();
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

            // Desk / Transaction / Bowl section
            GUILayout.Space(6f);
            EditorGUILayout.LabelField("DESK STATUS", EditorStyles.miniLabel);

            var transactionManager = desk.GetComponent<DeskTransactionManager>();
            var bowl = desk.Bowl;

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.Toggle("Busy", desk.IsDeskBusy);
            EditorGUILayout.EnumPopup("Desk Mode", desk.CurrentMode);
            if (transactionManager != null)
            {
                EditorGUILayout.Toggle("Smart Register Owned", transactionManager.HasSmartRegister);
                EditorGUILayout.Toggle("Order Tablet Owned", transactionManager.HasOrderTablet);
            }
            if (bowl != null)
            {
                EditorGUILayout.Toggle("Delivery Tray Full", bowl.IsFull);
            }
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();

            if (transactionManager != null && transactionManager.HasActiveCheckoutSession)
            {
                var reg = transactionManager.ActiveCheckoutSession;
                GUILayout.Space(4f);
                EditorGUILayout.LabelField("ACTIVE CASH REGISTER SESSION", EditorStyles.miniLabel);
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.EnumPopup("Payment Channel", reg.Channel);
                EditorGUILayout.LabelField($"Core: ${reg.CoreServiceAmount:F2} | Impulse: ${reg.ImpulseAmount:F2} | Tip: ${reg.TipAmount:F2}");
                EditorGUILayout.LabelField($"Total Due: ${reg.TotalDue:F2} | Tendered: ${reg.CashTenderedByCustomer:F2} | Change Due: ${reg.ChangeDue:F2}");
                EditorGUILayout.LabelField($"Assembled Change: ${reg.AssembledChange:F2} | Drawer Open: {reg.IsDrawerOpen}");
                EditorGUI.EndDisabledGroup();
            }

            if (transactionManager != null && transactionManager.HasActiveRequest)
            {
                var activeRequest = transactionManager.ActiveRequest;

                GUILayout.Space(2f);
                EditorGUILayout.LabelField("ACTIVE REQUEST", EditorStyles.miniLabel);
                string reqType = activeRequest.Type.ToString().Replace("Job", "").Replace("Purchase", "");
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.SelectableLabel(reqType, EditorStyles.miniLabel);
                GUI.enabled = true;
                EditorGUI.EndDisabledGroup();

                if (activeRequest.Type == RequestType.SnellenTest)
                    DrawEyeExamDetail(desk, activeRequest);
                else if (activeRequest.Type == RequestType.FrameSale)
                    DrawFrameSalePrescription(activeRequest);

                // Stock check
                var stockColor = activeRequest.HasAllStock ? new Color(0.3f, 0.75f, 0.4f) : new Color(0.8f, 0.2f, 0.25f);
                GUILayout.Space(2f);
                var dotRect = EditorGUILayout.GetControlRect(false, 12f);
                EditorGUI.DrawRect(new Rect(dotRect.xMin + 8f, dotRect.yMax - 6f, 8f, 8f), stockColor);
                EditorGUI.LabelField(new Rect(dotRect.xMin + 20f, dotRect.yMin, 200f, 12f),
                    activeRequest.HasAllStock ? "All stock available" : "Missing items", EditorStyles.miniLabel);

                // Flow path step indicator
                GameObject activeNPC = desk.CurrentCustomer;
                CustomerStateMachine customerFSM = null;
                if (activeNPC != null)
                    customerFSM = activeNPC.GetComponent<CustomerStateMachine>();
                if (customerFSM != null && customerFSM.CurrentState != null)
                    DrawFlowPathSection(activeRequest.Type, customerFSM.CurrentState);
                else
                    DrawFlowPathStaticSteps(activeRequest.Type);

                // Collected items progress
                GUILayout.Space(4f);
                EditorGUILayout.LabelField("ITEMS COLLECTED", EditorStyles.miniLabel);
                int collected = bowl != null ? bowl.CollectedItems.Count : 0;
                float collectPct = collected > 0 ? Mathf.Clamp01(collected / 2f) : 0f; // FrameSale = 2 items max
                var colBarRect = EditorGUILayout.GetControlRect(false, BarHeight);
                EditorGUI.DrawRect(new Rect(colBarRect.x, colBarRect.y, colBarRect.width, BarHeight), new(0.2f, 0.2f, 0.2f));
                EditorGUI.DrawRect(new Rect(colBarRect.x, colBarRect.y, colBarRect.width * collectPct, BarHeight), stockColor);
                var pctStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 9 };
                EditorGUILayout.LabelField($"Items: {collected}", pctStyle);
            }
            else
            {
                if (transactionManager == null || !transactionManager.HasActiveRequest)
                {
                    EditorGUILayout.HelpBox("Desk idle — no active request", MessageType.Info);
                }
            }

            if (bowl == null)
            {
                EditorGUILayout.HelpBox("No bowl component on this desk", MessageType.Warning);
            }
        }

        // ── Flow Path helpers ──────────────────────────────────────────────

        private static string[] GetRequestSteps(RequestType type) => type switch
        {
            RequestType.SnellenTest => new[] { "Desk", "ExamChair", "ExitSatisfied" },
            RequestType.FrameSale => new[] { "Desk", "ExamChair", "WaitingForGlasses", "ExitSatisfied" },
            RequestType.RepairJob => new[] { "Desk", "RepairBench", "BackToDesk", "ExitSatisfied" },
            RequestType.AccessoryPurchase => new[] { "Desk", "ExitSatisfied" },
            _ => System.Array.Empty<string>()
        };

        private static int GetCurrentStepIndex(RequestType type, CustomerState currentState)
        {
            if (currentState == null) return 0; // default to Desk
            var stateName = currentState.GetType().Name;
            string[] steps = GetRequestSteps(type);
            int currentIdx;

            switch (stateName)
            {
                case "ExitSatisfiedState":
                case "ExitAngryState":
                    currentIdx = steps.Length - 1;
                    break;
                case "WaitingForGlassesState":
                    currentIdx = System.Array.IndexOf(steps, "WaitingForGlasses");
                    return currentIdx >= 0 ? currentIdx : 0;
                case "QueueAtDeskState":
                    if (type == RequestType.RepairJob)
                    {
                        int idx = System.Array.IndexOf(steps, "BackToDesk");
                        return idx >= 0 ? idx : 0;
                    }
                    return 0;
                case "WaitMinigameEndState":
                case "RepairWorkbenchMinigameState":
                case "SnellenTestMinigameState":
                    var fsm = currentState.FSM;
                    if (fsm == null) return 0;
                    var station = fsm.AssignedStation;
                    if (station is SnellenTestStation)
                    {
                        int idx = System.Array.IndexOf(steps, "ExamChair");
                        return idx >= 0 ? idx : 0;
                    }
                    if (station != null)
                    {
                        int idx = System.Array.IndexOf(steps, "RepairBench");
                        return idx >= 0 ? idx : 0;
                    }
                    return 0;
                case "NavigateToStationState":
                    var navFsm = currentState.FSM;
                    if (navFsm == null) return -1;
                    var navStation = navFsm.AssignedStation;
                    if (navStation is SnellenTestStation)
                        return System.Array.IndexOf(steps, "ExamChair") >= 0 ? System.Array.IndexOf(steps, "ExamChair") : -1;
                    if (navStation != null)
                    {
                        int idx = System.Array.IndexOf(steps, "RepairBench");
                        return idx >= 0 ? idx : -1;
                    }
                    return -1;
                case "WaitAtStationState":
                    var waitFsm = currentState.FSM;
                    if (waitFsm == null) return -1;
                    var waitStation = waitFsm.AssignedStation;
                    if (waitStation is SnellenTestStation)
                        return System.Array.IndexOf(steps, "ExamChair") >= 0 ? System.Array.IndexOf(steps, "ExamChair") : -1;
                    int repairIdx = System.Array.IndexOf(steps, "RepairBench");
                    return repairIdx >= 0 ? repairIdx : -1;
                default:
                    currentIdx = 0;
                    break;
            }

            if (currentIdx < 0) currentIdx = 0;
            return currentIdx;
        }

        private static int GetCurrentStepIndexStatic(string[] steps)
        {
            // No FSM — all steps pending, highlight first step
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] == "Desk") return 0;
            }
            return 0;
        }

        private static bool[] GetCompletedSteps(string[] steps, int currentIdx)
        {
            var result = new bool[steps.Length];
            for (int i = 0; i < currentIdx; i++)
                result[i] = true;
            return result;
        }

        private static Color GetFlowColor(RequestType type) => type switch
        {
            RequestType.SnellenTest => new(0.4f, 0.75f, 0.85f),
            RequestType.FrameSale => new(0.85f, 0.6f, 0.2f),
            RequestType.RepairJob => new(0.6f, 0.4f, 0.85f),
            RequestType.AccessoryPurchase => StateGreen,
            _ => Color.gray
        };

        private void DrawFlowPathSection(RequestType type, CustomerState currentState)
        {
            string[] steps = GetRequestSteps(type);
            int currentStep = GetCurrentStepIndex(type, currentState);
            if (currentStep < 0) currentStep = 0;
            bool[] completed = GetCompletedSteps(steps, currentStep);
            Color color = GetFlowColor(type);

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("FLOW PATH", EditorStyles.miniLabel);

            GUILayout.BeginHorizontal();
            GUILayout.Space(4f);
            for (int i = 0; i < steps.Length; i++)
            {
                DrawFlowStep(steps[i], i, completed[i], i == currentStep, color);
                if (i < steps.Length - 1)
                    GUILayout.Label("→", EditorStyles.miniLabel);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawFlowPathStaticSteps(RequestType type)
        {
            string[] steps = GetRequestSteps(type);
            int currentStep = GetCurrentStepIndexStatic(steps);
            Color color = GetFlowColor(type);

            GUILayout.Space(4f);
            EditorGUILayout.LabelField("FLOW PATH (pending state resolution)", EditorStyles.miniLabel);

            GUILayout.BeginHorizontal();
            GUILayout.Space(4f);
            for (int i = 0; i < steps.Length; i++)
            {
                DrawFlowStep(steps[i], i, false, i == currentStep, color);
                if (i < steps.Length - 1)
                    GUILayout.Label("→", EditorStyles.miniLabel);
            }
            GUILayout.EndHorizontal();
        }

        private static void DrawFlowStep(string label, int index, bool completed, bool current, Color color)
        {
            var rect = EditorGUILayout.GetControlRect(false, StepBoxWidth);

            float bgAlpha = current ? 0.5f : completed ? 0.35f : 0.15f;
            GUI.color = new Color(color.r, color.g, color.b, bgAlpha);
            GUI.DrawTexture(rect, EditorGUIUtility.whiteTexture);
            GUI.color = Color.white;

            GUI.backgroundColor = current ? color : completed ? StateGreen * 1.2f : new(0.35f, 0.35f, 0.4f);
            var borderRect = new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2);
            EditorGUI.DrawRect(borderRect, GUI.backgroundColor);
            GUI.backgroundColor = Color.white;

            var style = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 9,
                normal = new() { textColor = current ? color : completed ? Color.white : new(0.6f, 0.6f, 0.7f) }
            };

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

        private void DrawEyeExamDetail(CustomerDeskStation desk, CustomerRequest req)
        {
            GUILayout.Space(1f);

            // Active exam phase if a session is running on this station
            var examChair = desk.GetComponent<SnellenTestStation>();
            var examData = examChair?.GetCurrentExamData();

            EditorGUILayout.LabelField("  Target OD", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOD, "OD target");

            EditorGUILayout.LabelField("  Target OS", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOS, "OS target");

            if (req.RequiresAstigmatism)
                EditorGUILayout.HelpBox("  Astigmatism test required (CYL + AXIS)", MessageType.Warning);

            if (examData != null)
            {
                GUILayout.Space(2f);
                EditorGUILayout.LabelField("  EXAM RESULTS", EditorStyles.miniLabel);

                DrawMeasuredRow("OD", examData.MeasuredOD, examData.TargetOD, req.RequiresAstigmatism);
                DrawMeasuredRow("OS", examData.MeasuredOS, examData.TargetOS, req.RequiresAstigmatism);
            }
        }

        private static void DrawMeasurementDetail(EyeMeasurement m, string label)
        {
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(
                $"{m.Sphere:+0.00;-0.00;0.00} / CYL {m.Cylinder:+0.00;-0.00;+0.00} / AXIS {m.Axis:0}°",
                EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }

        private static void DrawFrameSalePrescription(CustomerRequest req)
        {
            GUILayout.Space(1f);
            EditorGUILayout.LabelField("  TARGET OD", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOD, "OD target");

            EditorGUILayout.LabelField("  TARGET OS", EditorStyles.miniLabel);
            DrawMeasurementDetail(req.TargetOS, "OS target");

            // Measured results (available after exam completes at the exam chair station)
            if (req.MeasuredOD.Sphere != 0f || req.MeasuredOD.Cylinder != 0f || req.MeasuredOS.Sphere != 0f || req.MeasuredOS.Cylinder != 0f)
            {
                GUILayout.Space(2f);
                EditorGUILayout.LabelField("  MEASURED", EditorStyles.miniLabel);

                DrawMeasuredRow("OD", req.MeasuredOD, req.TargetOD, req.RequiresAstigmatism);
                DrawMeasuredRow("OS", req.MeasuredOS, req.TargetOS, req.RequiresAstigmatism);
            }
        }

        private static void DrawMeasuredRow(string eye, EyeMeasurement measured, EyeMeasurement target, bool hasAstigmatism)
        {
            var rep = GameCompositionRoot.Instance?.ReputationRepository?.GetReputationEngine()?.CurrentLevel ?? 1;
            bool spherePerfect = Mathf.Abs(measured.Sphere - target.Sphere) <= 0.01f;
            bool cylPerfect = !hasAstigmatism || Mathf.Abs(measured.Cylinder - target.Cylinder) <= 0.01f;
            string status = (spherePerfect && cylPerfect) ? "PERFECT FIT" : "SLOPPY FIT";

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.SelectableLabel(
                $"{eye} Measured: {measured.Sphere:+0.00;-0.00;0.00}  Target: {target.Sphere:+0.00;-0.00;0.00}  (Lv.{rep}) [{status}]",
                EditorStyles.miniLabel);
            GUI.enabled = true;
            EditorGUI.EndDisabledGroup();
        }
    }
}
