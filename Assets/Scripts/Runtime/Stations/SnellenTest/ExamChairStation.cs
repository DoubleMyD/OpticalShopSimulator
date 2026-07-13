using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Exam Chair + Phoropter station. Implements IInteractable via StationComponent base class.
    /// Framework calls IInteractable.CanInteract() -> OnCanInteract() for gating,
    /// IInteractable.Interact() -> OnInteract() for action. Override these two methods to customize.
    /// Locks player input during the Snellen Eye Test minigame.
    /// </summary>
    public class ExamChairStation : StationComponent
    {
        [Header("Session Configuration")]
        [SerializeField] private EyeTestConfig eyeTestConfig;
        [SerializeField] private Transform playerMinigamePosition;
        [SerializeField] private Transform phoropterTargetPosition;

        [Header("Chair Setup")]
        [SerializeField] private Transform phoropterTransform;
        [SerializeField] private Transform chairTransform;

        [Header("Phases")]
        [SerializeField] private bool morningOnly = false; // phase gating direction controlled by OnCanInteract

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

        protected override bool OnCanInteract(GameObject interactor)
        {
            // Phase gating: use morningOnly field to control phase restriction
            if (morningOnly && PhaseManager.Instance != null && PhaseManager.Instance.CurrentPhase != Phase.Morning)
                return false;

            if (!morningOnly && PhaseManager.Instance != null && PhaseManager.Instance.CurrentPhase == Phase.Morning)
                return false;

            return testSeatCustomer || isCustomerSeated;
        }

        protected override void OnInteract(GameObject interactor)
        {
            Debug.Log("[ExamChairStation] OnInteract triggered.");
            if (EyeTestSession.Active != null)
            {
                Debug.LogWarning("[ExamChairStation] Session already active!");
                return;
            }
            // isCustomerSeated guaranteed true by CanInteract guard above

            // Generate random target prescription (-6.0 to +6.0 diopters)
            float targetValue = Random.Range(-6f, 6f);
            currentExamData = new ExamChairData(phoropterTransform, chairTransform, targetValue);

            // Spawn session GameObject that triggers Start() in Awake
            var go = new GameObject("EyeTestSession");
            var session = go.AddComponent<EyeTestSession>();
            Debug.Log("[ExamChairStation] Session object created, calling InitMiniGame.");
            session.Initialize(currentExamData, eyeTestConfig, playerMinigamePosition, phoropterTargetPosition);

            session.StartMiniGame();

            var dial = FindAnyObjectByType<PhoropterDial>();
            Debug.Log($"[ExamChairStation] PhoropterDial found={dial != null}. Dial parent={phoropterTransform != null}");
            if (dial != null)
            {
                var dh = dial.gameObject.GetComponent<DiopterHandler>();
                Debug.Log($"[ExamChairStation] DiopterHandler on dial: found={dh != null}, isEnabled={dh?.IsEnabled}");
            }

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
