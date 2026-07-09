using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Exam Chair + Phoropter station. Triggers Snellen Eye Test minigame when player interacts
    /// with a seated customer. Locks player input during the minigame.
    /// </summary>
    public class ExamChairStation : StationComponent
    {
        [Header("Chair Setup")]
        [SerializeField] private Transform phoropterTransform;
        [SerializeField] private Transform chairTransform;

        [Header("Phases")]
        [SerializeField] private bool morningOnly = false; // exam chairs not active in Morning Phase

        [Header("Testing")]
        [SerializeField] private bool testSeatCustomer = true; // default true for station testing — set false in production when customer AI is wired

        private bool isCustomerSeated;
        private ExamChairData currentExamData;

        /// <summary>
        /// Event raised when a Snellen Eye Test begins. Payload contains phoropter + prescription data.
        /// Minigame UI subscribes to this event.
        /// </summary>
        public static System.Action<ExamChairData> OnEyeTestStarted;

        /// <summary>
        /// Event raised when the eye test completes (success or failure). No payload.
        /// </summary>
        public static System.Action OnEyeTestCompleted;

        /// <summary>
        /// Event raised with a PrescriptionTicket after session completion for economy/rep effects.
        /// </summary>
        public static System.Action<PrescriptionTicket> OnTicketGenerated;

        private void Update()
        {
            // Auto-detect customer seated via proximity to chair (triggers OnCharacterControllerHit path)
            if (!isCustomerSeated && triggerMode == InteractionTriggerMode.OnCharacterControllerHit)
            {
                // Proximity check handled by base CanInteract — if close enough, treat as seated
            }
        }

        protected override bool OnCanInteract(GameObject interactor)
        {
            Debug.Log("ExamChairStation: Chair");
            if (PhaseManager.Instance != null && PhaseManager.Instance.CurrentPhase == Phase.Morning)
            {
                Debug.Log("[ExamChairStation] CanInteract blocked: Morning Phase");
                return false;
            }

            bool allowed = testSeatCustomer || isCustomerSeated;
            if (!allowed) Debug.Log($"[ExamChairStation] CanInteract blocked: testSeatCustomer={testSeatCustomer} isCustomerSeated={isCustomerSeated}");
            return allowed;
        }

        protected override void OnInteract(GameObject interactor)
        {
            if (!isCustomerSeated) return;

            // Generate random target prescription (-6.0 to +6.0 diopters)
            float targetValue = Random.Range(-6f, 6f);
            currentExamData = new ExamChairData(phoropterTransform, chairTransform, targetValue);

            // Spawn session GameObject that triggers Start() in Awake
            var go = new GameObject("EyeTestSession");
            var session = go.AddComponent<EyeTestSession>();
            session.InitMiniGame(currentExamData);

            OnEyeTestStarted?.Invoke(currentExamData);
        }

        /// <summary>
        /// Called by the Snellen Eye Test minigame when it completes. Restores player input.
        /// </summary>
        public void CompleteEyeTest(bool success)
        {
            var fps = FindAnyObjectByType<CPlayerController>();
            if (fps != null) fps.SetInputEnabled(true);

            OnEyeTestCompleted?.Invoke();
        }

        /// <summary>
        /// Called by customer AI when a customer sits in the chair.
        /// </summary>
        public void SetCustomerSeated(bool seated)
        {
            isCustomerSeated = seated;
        }

        /// <summary>
        /// Resets station state (called at start of each Open Phase).
        /// </summary>
        public void ResetState()
        {
            isCustomerSeated = false;
            currentExamData = null;
        }
    }
}
