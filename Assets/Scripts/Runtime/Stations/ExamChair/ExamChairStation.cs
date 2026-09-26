using System.Linq;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.ExamChair;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Exam Chair + Phoropter station. Implements IInteractable via StationComponent base class.
    /// Framework calls IInteractable.CanInteract() -> OnCanInteract() for gating,
    /// IInteractable.Interact() -> OnInteract() for action. Override these two methods to customize.
    /// Locks player input during the Snellen Eye Test minigame.
    /// </summary>
    public class ExamChairStation : InteractableStationComponent
    {
        #region Fields & Properties

        [Header("Session Configuration")]
        [SerializeField] private EyeTestConfig eyeTestConfig;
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
        private ExamChairData currentExamData;

        /// <summary>
        /// Event raised when a Snellen Eye Test begins. Payload contains phoropter + prescription data.
        /// Minigame UI subscribes to this event.
        /// </summary>
        public System.Action<ExamChairData> OnEyeTestStarted;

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
            if (EyeTestSession.Active != null)
            {
                Debug.LogWarning("[ExamChairStation] Session already active!");
                return;
            }
            // isCustomerSeated guaranteed true by CanInteract guard above

            // Hide patience bar for this NPC during minigame
            var patienceBar = m_currentCustomer?.GetComponentInChildren<PatienceBarController>();
            patienceBar?.HidePatienceBar();

            // Use customer's target prescription if they have one, otherwise fallback to random
            float targetValue = 0f;
            if (m_currentCustomer != null)
            {
                var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
                if (fsm != null && fsm.HasRequest)
                {
                    targetValue = fsm.Request.TargetPrescriptionValue;
                }
            }

            if (targetValue == 0f)
            {
                targetValue = Random.Range(-15f, 15f);
            }

            currentExamData = new ExamChairData(phoropterTransform, chairTransform, targetValue);

            // Spawn session GameObject that triggers Start() in Awake
            var go = new GameObject("EyeTestSession");
            var session = go.AddComponent<EyeTestSession>();
            Debug.Log("[ExamChairStation] Session object created, calling InitMiniGame.");
            session.Initialize(currentExamData, eyeTestConfig, playerMinigamePosition, phoropterTargetPosition);
            session.SetTolerances(GetCurrentSuccessTolerance(), perfectFitTolerance);

            EyeTestSession.OnTicketGenerated += HandleTicketGenerated;
            EyeTestSession.OnSessionCancelled += HandleSessionCancelled;

            session.StartMiniGame();

            // Signal NPCs that the minigame has started — they transition to WaitMinigameEndState (patience paused)
            FireMinigameStarted();
            OnEyeTestStarted?.Invoke(currentExamData);
        }

        protected override void OnInteractionFailed(GameObject interactor)
        {
            Debug.Log("[ExamChairStation] Cannot start exam: No customer is seated in the chair!");
            // Optional: Play a "station unavailable" audio clip or show a quick banner
        }

        #endregion

        #region EyeTest Session Callbacks

        private void HandleTicketGenerated(PrescriptionTicket ticket)
        {
            EyeTestSession.OnTicketGenerated -= HandleTicketGenerated;
            EyeTestSession.OnSessionCancelled -= HandleSessionCancelled;

            if (!ticket.Success)
            {
                CompleteInteraction(false);
                EconomyManager.Instance?.AddReputationXP(failRepPenalty);
                OnExamResult?.Invoke(new ExamResultData { Type = ExamResultType.Fail, MyopiaValue = ticket.MyopiaValue });
                return;
            }

            float distance = Mathf.Abs(ticket.MyopiaValue - currentExamData.TargetPrescriptionValue);
            ExamResultType resultType = distance <= perfectFitTolerance ? ExamResultType.Perfect : ExamResultType.Success;

            // Spawn physical Prescription Ticket item
            SpawnPrescriptionTicketItem(ticket);

            // Award money/rep for the exam itself
            float rewardMoney = resultType == ExamResultType.Perfect ? rewardPerfectAmount : rewardSuccessAmount;
            float rewardRep = resultType == ExamResultType.Perfect ? rewardPerfectAmount * 0.06f : rewardSuccessAmount * 0.08f;

            EconomyManager.Instance?.AddMoney(rewardMoney, default, "EyeExam");
            EconomyManager.Instance?.AddReputationXP(rewardRep);

            // Fire the result event (The CustomerStateMachine will listen to this or CompleteInteraction to decide its next state)
            OnExamResult?.Invoke(new ExamResultData
            {
                Type = resultType,
                MyopiaValue = ticket.MyopiaValue,
                PerfectFit = resultType == ExamResultType.Perfect
            });

            // DUMB STATION: Just finish the interaction and let the chair go. 
            // The NPC's Brain will handle what to do next based on receiving a ticket.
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
                // Procedural fallback if no prefab assigned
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
            Debug.Log($"[ExamChairStation] Spawned physical PrescriptionTicketItem ({ticket.MyopiaValue:F2}D, Perfect={ticket.PerfectFit}).");
        }

        private void HandleSessionCancelled()
        {
            EyeTestSession.OnTicketGenerated -= HandleTicketGenerated;
            EyeTestSession.OnSessionCancelled -= HandleSessionCancelled;
            CompleteExam(false);
            CompleteInteraction(false);

            // Apply 10% patience penalty to customer, but keep them seated so player can resume exam
            if (m_currentCustomer != null)
            {
                var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
                if (fsm != null && fsm.Patience != null)
                {
                    fsm.Patience.ModifyPatience(-fsm.Patience.MaxPatience * 0.10f);
                    Debug.Log("[ExamChairStation] Exam cancelled. Customer patience reduced by 10%; customer remains seated.");
                }
            }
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
            if (request.Type != RequestType.EyeExam) return;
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
