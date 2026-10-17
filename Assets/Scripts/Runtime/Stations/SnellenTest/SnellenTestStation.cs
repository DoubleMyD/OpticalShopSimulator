using System.Linq;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.SnellenTest;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Exam Chair + Phoropter station. Implements IInteractable via StationComponent base class.
    /// Framework calls IInteractable.CanInteract() -> OnCanInteract() for gating,
    /// IInteractable.Interact() -> OnInteract() for action. Override these two methods to customize.
    /// Locks player input during the Snellen Eye Test minigame.
    /// </summary>
    public class SnellenTestStation : InteractableStationComponent
    {
        #region Fields & Properties

        [Header("Session Configuration")]
        [SerializeField] private GameObject snellenTestSessionPrefab;
        [SerializeField] private SnellenTestConfig snellenTestConfig;
        [SerializeField] private Transform playerMinigamePosition;
        [SerializeField] private Transform phoropterTargetPosition;

        [Header("Chair Setup")]
        [SerializeField] private Transform phoropterTransform;
        [SerializeField] private Transform chairTransform;
        [SerializeField] private Transform approachPoint;
        [SerializeField] private Transform sitPoint;

        [Header("Ticket Spawn")]
        [SerializeField] private Transform ticketSpawnAnchor;
        [SerializeField] private GameObject defaultTicketPrefab;

        [Header("Phases")]
        [SerializeField] private bool morningOnly = false; // phase gating direction controlled by OnCanInteract

        [Header("Testing")]
        [SerializeField] private bool testSeatCustomer = false; // default true for station testing — set false in production when customer AI is wired

        [Header("Tolerance")]
        [SerializeField] private float perfectFitTolerance = 0.1f;

        [Header("Rewards")]
        [SerializeField] private float rewardPerfectAmount = 250f;
        [SerializeField] private float rewardSuccessAmount = 100f;
        [SerializeField] private float failRepPenalty = -5f;

        private bool isCustomerSeated;
        private SnellenTestData currentExamData;

        /// <summary>
        /// Event raised when a Snellen Eye Test begins. Payload contains phoropter + prescription data.
        /// Minigame UI subscribes to this event.
        /// </summary>
        public System.Action<SnellenTestData> OnEyeTestStarted;

        /// <summary>
        /// Event raised when the eye test completes (success or failure). No payload.
        /// </summary>
        public System.Action OnEyeTestCompleted;

        /// <summary>
        /// Event raised with a PrescriptionTicket after session completion for economy/rep effects.
        /// </summary>
        public System.Action<PrescriptionTicket> OnTicketGenerated;

        /// <summary>
        /// Event raised when an eye exam completes with a result. Payload contains outcome type, prescription value, and perfect-fit flag.
        /// </summary>
        public System.Action<ExamResultData> OnExamResult;

        public System.Action<bool> OnExamFinished;

        /// <summary>
        /// Called by your minigame controller when the exam finishes.
        /// </summary>
        public void CompleteExam(bool success)
        {
            OnExamFinished?.Invoke(success);
        }

        public bool IsCustomerSeated => isCustomerSeated;

        /// <summary>Returns the current exam data for editor inspection.</summary>
        public SnellenTestData GetCurrentExamData() => currentExamData;

        public struct ExamResultData
        {
            public ExamResultType Type;
            public float MyopiaValue;
            public bool PerfectFit;
        }

        public enum ExamResultType
        {
            Perfect,
            Success,
            Fail
        }

        #endregion

        public override void ReleaseStation()
        {
            base.ReleaseStation();
            isCustomerSeated = false;
            currentExamData = null;
            UnbindSessionEvents(); // idempotent: also safe if already unbound
        }

        #region Dynamic Prompt & Focus Logic

        public override string InteractionPromptText
        {
            get
            {
                if (testSeatCustomer || isCustomerSeated)
                {
                    return promptText; // e.g., "Start Eye Test"
                }

                return "Waiting for Customer";
            }
        }

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            if (morningOnly && PhaseManager.Instance != null && PhaseManager.Instance.CurrentPhase != Phase.Morning)
                return false;

            if (!morningOnly && PhaseManager.Instance != null && PhaseManager.Instance.CurrentPhase == Phase.Morning)
                return false;

            return isCustomerSeated;
        }

        protected override bool OnCanInteract(GameObject interactor)
        {
            return testSeatCustomer || isCustomerSeated;
        }

        private float GetCurrentSuccessTolerance()
        {
            int repLevel = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1;
            if (repLevel >= 5) return 0.5f;
            if (repLevel >= 3) return 2.0f;
            return 5.0f; // rep level 1-2
        }

        protected override void OnInteract(GameObject interactor)
        {
            if (SnellenTestSession.Active != null)
            {
                Debug.LogWarning("[ExamChairStation] Session already active!");
                return;
            }

            // Keep patience bar visible for live attention feedback
            var patienceBar = m_currentCustomer?.GetComponentInChildren<PatienceBarController>();
            patienceBar?.ShowPatienceBar();

            var customerPatience = m_currentCustomer?.GetComponent<CustomerPatience>();
            if (customerPatience != null)
            {
                // Live Attention: Unpause decay during the exam
                customerPatience.ResumeDecay();
            }

            // Read full prescription from the customer's request (generated at spawn time).
            // Falls back to a random roll only in testSeatCustomer / inspector mode.
            int repLevel = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1;

            EyeMeasurement targetOD = default;
            EyeMeasurement targetOS = default;
            bool requiresAstigmatism = false;

            bool hasRequest = false;
            if (m_currentCustomer != null)
            {
                var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
                if (fsm != null && fsm.HasRequest)
                {
                    targetOD = fsm.Request.TargetOD;
                    targetOS = fsm.Request.TargetOS;
                    requiresAstigmatism = fsm.Request.RequiresAstigmatism;
                    hasRequest = true;
                }
            }

            if (!hasRequest)
            {
                // Inspector / testSeatCustomer fallback: roll a fresh prescription
                float odSphere = Mathf.Round(UnityEngine.Random.Range(-6.0f, 4.0f) * 2f) / 2f;
                if (Mathf.Approximately(odSphere, 0f)) odSphere = -1.50f;
                float osSphere = Mathf.Round((odSphere + (UnityEngine.Random.value > 0.5f ? 0.5f : -0.5f)) * 2f) / 2f;

                requiresAstigmatism = repLevel >= 3;
                if (requiresAstigmatism)
                {
                    float cyl = -Mathf.Round(UnityEngine.Random.Range(0.5f, 2.5f) * 4f) / 4f;
                    float axis = Mathf.Round(UnityEngine.Random.Range(10f, 170f) / 5f) * 5f;
                    targetOD = new EyeMeasurement(odSphere, cyl, axis);
                    targetOS = new EyeMeasurement(osSphere, -Mathf.Round(UnityEngine.Random.Range(0.5f, 2.5f) * 4f) / 4f,
                        Mathf.Clamp(Mathf.Round((axis + UnityEngine.Random.Range(-20f, 20f)) / 5f) * 5f, 0f, 180f));
                }
                else
                {
                    targetOD = new EyeMeasurement(odSphere);
                    targetOS = new EyeMeasurement(osSphere);
                }
            }

            currentExamData = new SnellenTestData(phoropterTransform, chairTransform, targetOD, targetOS, requiresAstigmatism);

            if (snellenTestSessionPrefab == null)
            {
                Debug.LogError("[ExamChairStation] eyeTestSessionPrefab non è stato assegnato nell'Inspector!", this);
                return;
            }

            // Spawn session GameObject
            var go = Instantiate(snellenTestSessionPrefab);
            var session = go.GetComponent<SnellenTestSession>();
            if (session == null)
            {
                Debug.LogError("[ExamChairStation] Il prefab assegnato non contiene il componente EyeTestSession!", this);
                Destroy(go);
                return;
            }

            Debug.Log("[ExamChairStation] Session object created, initializing multi-axis detent minigame.");
            session.Initialize(currentExamData, snellenTestConfig, playerMinigamePosition, phoropterTargetPosition, customerPatience);

            SnellenTestSession.OnTicketGenerated += HandleTicketGenerated;
            SnellenTestSession.OnSessionCancelled += HandleSessionCancelled;
            SnellenTestSession.OnSessionAborted += HandleSessionAborted;

            session.StartMiniGame();

            FireMinigameStarted();
            OnEyeTestStarted?.Invoke(currentExamData);
        }

        protected override void OnInteractionFailed(GameObject interactor)
        {
            Debug.Log("[ExamChairStation] Cannot start exam: No customer is seated in the chair!");
        }

        #endregion

        #region EyeTest Session Callbacks

        private void HandleTicketGenerated(PrescriptionTicket ticket)
        {
            UnbindSessionEvents();

            if (!ticket.Success)
            {
                CompleteInteraction(false);
                EconomyManager.Instance?.AddReputationXP(failRepPenalty);
                OnExamResult?.Invoke(new ExamResultData { Type = ExamResultType.Fail, MyopiaValue = ticket.MyopiaValue });
                return;
            }

            // Write measured results into the customer's request so inspectors can display it after station release
            if (m_currentCustomer != null)
            {
                var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
                if (fsm?.HasRequest == true && fsm.Request.Type == RequestType.FrameSale)
                {
                    var req = fsm.Request;
                    req.MeasuredOD = ticket.MeasuredOD;
                    req.MeasuredOS = ticket.MeasuredOS;
                    fsm.SetRequest(req);
                }
            }

            ExamResultType resultType = ticket.PerfectFit ? ExamResultType.Perfect : ExamResultType.Success;

            // Spawn physical Prescription Ticket item with measured values
            SpawnPrescriptionTicketItem(ticket);

            // Award money/rep for the exam
            float rewardMoney = resultType == ExamResultType.Perfect ? rewardPerfectAmount : rewardSuccessAmount;
            float rewardRep = resultType == ExamResultType.Perfect ? rewardPerfectAmount * 0.06f : rewardSuccessAmount * 0.08f;

            EconomyManager.Instance?.AddMoney(rewardMoney, default, "EyeExam");
            EconomyManager.Instance?.AddReputationXP(rewardRep);

            OnExamResult?.Invoke(new ExamResultData
            {
                Type = resultType,
                MyopiaValue = ticket.MyopiaValue,
                PerfectFit = resultType == ExamResultType.Perfect
            });

            CompleteExam(true);
            CompleteInteraction(true);
            ReleaseStation();
        }

        private void SpawnPrescriptionTicketItem(PrescriptionTicket ticket)
        {
            Transform spawnPoint = ticketSpawnAnchor != null ? ticketSpawnAnchor : (approachPoint != null ? approachPoint : transform);
            GameObject ticketObj;
            if (defaultTicketPrefab != null)
            {
                ticketObj = Instantiate(defaultTicketPrefab, spawnPoint.position, spawnPoint.rotation);
            }
            else
            {
                ticketObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ticketObj.transform.localScale = new Vector3(0.15f, 0.01f, 0.2f);
                ticketObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            }

            var ticketItem = ticketObj.GetComponent<PrescriptionTicketItem>();
            if (ticketItem == null)
            {
                ticketItem = ticketObj.AddComponent<PrescriptionTicketItem>();
            }
            ticketItem.Initialize(ticket);
            Debug.Log($"[ExamChairStation] Spawned physical PrescriptionTicketItem (OD:{ticket.MeasuredOD.Sphere:F2}D, OS:{ticket.MeasuredOS.Sphere:F2}D, Perfect={ticket.PerfectFit}).");
        }

        private void HandleSessionCancelled()
        {
            UnbindSessionEvents();
            CompleteExam(false);
            CompleteInteraction(false);

            // Customer remains seated with 10% patience penalty
            Debug.Log("[ExamChairStation] Exam cancelled. Customer remains seated.");
        }

        private void HandleSessionAborted()
        {
            UnbindSessionEvents();
            CompleteExam(false);
            CompleteInteraction(false);
            // NOTE: do NOT call ReleaseStation here — ExitAngryState needs IsOccupiedBy to return true
            // so it can properly clear station state. Session destruction + event unbind handled above.

            Debug.LogWarning("[ExamChairStation] Customer ran out of patience during the eye exam and stormed out!");
        }

        private void UnbindSessionEvents()
        {
            SnellenTestSession.OnTicketGenerated -= HandleTicketGenerated;
            SnellenTestSession.OnSessionCancelled -= HandleSessionCancelled;
            SnellenTestSession.OnSessionAborted -= HandleSessionAborted;
        }

        /// <summary>
        /// Called by the Snellen Eye Test minigame when it completes. Restores player input.
        /// </summary>
        public void CompleteEyeTest(bool success)
        {
            var fps = FindAnyObjectByType<CPlayerController>();
            if (fps != null) fps.SetInputEnabled(true);

            // Show patience bar after test completes
            var patienceBar = m_currentCustomer?.GetComponent<PatienceBarController>();
            patienceBar?.ShowPatienceBar();

            m_currentCustomer = null;
            OnEyeTestCompleted?.Invoke();
        }

        /// <summary>
        /// Called by customer AI when a customer sits in the chair.
        /// </summary>
        public void SetCustomerSeated(bool seated)
        {
            isCustomerSeated = seated;
        }

        #endregion

        #region Customer API Implementation

        public override Transform GetApproachPoint() => approachPoint != null ? approachPoint : transform;
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => sitPoint != null ? sitPoint : transform;
        public override StationPose WaitMinigamePose => StationPose.Sitting;

        public override void NotifyCustomerArrived(GameObject customer)
        {
            m_currentCustomer = customer;
            SetCustomerSeated(true);
        }

        /// <summary>
        /// Handles incoming customer requests. Accepts EyeExam requests and starts a Snellen session
        /// using the requested target prescription. Other request types are ignored (pass-through).
        /// </summary>
        public override void HandleCustomerRequest(CustomerRequest request)
        {
            if (request.Type != RequestType.SnellenTest) return;
        }

        #endregion

        /// <summary>
        /// Resets station state (called at start of each Open Phase).
        /// </summary>
        public void ResetState()
        {
            isCustomerSeated = false;
            currentExamData = null;
            ReleaseStation();
        }
    }
}
