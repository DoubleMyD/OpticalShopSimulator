using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// StationComponent for the Service Bench / Repair Workbench (GDD Section 7 & Decision D5).
    /// Handles walk-in customer repairs, launches randomized micro-tasks (Loose Screw, Bent Frame, Broken Arm),
    /// and manages payout ($25 base fee) and reputation (+5 XP on success, -5 XP on failure).
    /// </summary>
    public class RepairWorkbenchStation : InteractableStationComponent
    {
        [Header("Configuration")]
        [Tooltip("ScriptableObject containing task parameters, tolerances, and reward values.")]
        [SerializeField] private RepairWorkbenchConfig config;

        [Tooltip("Station upgrade tier (Tier 1 default, Tier 2 unlocked at Rep Level 4 for $1,000).")]
        [Range(1, 2)]
        [SerializeField] private int stationTier = 1;

        [Header("Anchors & Transforms")]
        [Tooltip("NavMesh destination point where walk-in customers walk to.")]
        [SerializeField] private Transform approachPoint;

        [Tooltip("Customer standing/waiting transform during the active repair minigame.")]
        [SerializeField] private Transform customerWaitPoint;

        [Tooltip("Workbench center transform.")]
        [SerializeField] private Transform workbenchCenter;

        [Header("Testing & Debug")]
        [Tooltip("When true, allows the player to interact and play the minigame without an NPC customer present.")]
        [SerializeField] private bool testModeWithoutCustomer = false;

        #region Public Events

        /// <summary>Fired when a repair minigame begins at this workbench.</summary>
        public static event Action<RepairTaskType, int> OnRepairStationStarted;

        /// <summary>Fired when a repair minigame finishes at this workbench: (success, taskType, feeEarned, repDelta).</summary>
        public static event Action<bool, RepairTaskType, float, float> OnRepairStationFinished;

        #endregion

        #region Prompt & Focus Gating

        public override string InteractionPromptText
        {
            get
            {
                if (testModeWithoutCustomer || m_currentCustomer != null)
                {
                    return string.IsNullOrEmpty(promptText) ? "Repair Glasses (Start Task)" : promptText;
                }

                return "Waiting for Repair Customer";
            }
        }

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            // Repair bench only operates during the Open Shop phase (GDD Section 2)
            // 05/10: phase read via DayCycleStateCache — PhaseManager is retired.
            var cache = FindAnyObjectByType<DayCycleStateCache>();
            if (cache != null && cache.CurrentPhase != DayPhase.Open)
                return false;

            return testModeWithoutCustomer || m_currentCustomer != null;
        }

        protected override bool OnCanInteract(GameObject interactor)
        {
            var cache = FindAnyObjectByType<DayCycleStateCache>();
            if (cache != null && cache.CurrentPhase != DayPhase.Open)
                return false;

            return testModeWithoutCustomer || m_currentCustomer != null;
        }

        #endregion

        #region Interaction & Minigame Lifecycle

        /// <summary>
        /// Starts the repair minigame when the player interacts with the workbench.
        /// </summary>
        protected override void OnInteract(GameObject interactor)
        {
            if (RepairWorkbenchSession.Active != null)
            {
                Debug.LogWarning("[RepairWorkbenchStation] A repair session is already in progress!");
                return;
            }

            // Pick randomized repair micro-task (GDD Section 7: Loose Screw, Bent Frame, Broken Arm)
            RepairTaskType selectedTask = (RepairTaskType)UnityEngine.Random.Range(0, 3);

            // Instantiate active session
            GameObject sessionGo = new GameObject("RepairWorkbenchSession");
            RepairWorkbenchSession session = sessionGo.AddComponent<RepairWorkbenchSession>();

            session.Initialize(selectedTask, config, stationTier);

            // Subscribe to session outcome events
            RepairWorkbenchSession.OnRepairFinished += HandleRepairFinished;
            RepairWorkbenchSession.OnSessionCancelled += HandleSessionCancelled;

            session.StartSession();

            // Notify NPC customer to pause patience and enter minigame wait state
            FireMinigameStarted();
            OnRepairStationStarted?.Invoke(selectedTask, stationTier);
        }

        /// <summary>
        /// Handles the outcome of a completed repair minigame session.
        /// </summary>
        private void HandleRepairFinished(bool success, RepairTaskType taskType)
        {
            RepairWorkbenchSession.OnRepairFinished -= HandleRepairFinished;
            RepairWorkbenchSession.OnSessionCancelled -= HandleSessionCancelled;

            float fee = config != null ? config.baseRepairFee : 25.00f;
            float repDelta = 0f;

            // 09: repair XP/money ride the clean reputation engine + wallet repo directly — the
            // clean ExecuteRepairMinigameUseCase is test-harness-only (legacy RepairWorkbenchSession
            // drives this station, and it is not the clean RepairBenchSession).
            var gcr = GameCompositionRoot.Instance;

            if (success)
            {
                // GDD Section 3 & 7: Successful repair awards service fee and +5 XP
                repDelta = config != null ? config.successReputationXP : 5.0f;

                if (gcr != null)
                {
                    gcr.WalletRepository.GetWallet().Credit((decimal)fee, TransactionType.RepairFee, "RepairService");
                    gcr.ReputationRepository.GetReputationEngine().AddXP(Mathf.RoundToInt(repDelta), "Completed repair");
                }

                Debug.Log($"[RepairWorkbenchStation] Repair SUCCESS ({taskType}): Awarded ${fee:F2} and +{repDelta} XP.");
                CompleteInteraction(true);
                TransitionCustomerToSatisfied();
            }
            else
            {
                // GDD Section 7 & Decision D5: Failed repair returns frame unrepaired, $0 fee, -5 XP penalty
                repDelta = config != null ? config.failReputationXP : -5.0f;

                if (gcr != null)
                {
                    gcr.ReputationRepository.GetReputationEngine().AddXP(Mathf.RoundToInt(repDelta), "Failed repair job");
                }

                Debug.Log($"[RepairWorkbenchStation] Repair FAILED ({taskType}): $0 payment and {repDelta} XP penalty.");
                CompleteInteraction(false);
                TransitionCustomerToAngry();
            }

            OnRepairStationFinished?.Invoke(success, taskType, success ? fee : 0f, repDelta);
        }

        /// <summary>
        /// Handles cancellation of the repair session.
        /// </summary>
        private void HandleSessionCancelled()
        {
            RepairWorkbenchSession.OnRepairFinished -= HandleRepairFinished;
            RepairWorkbenchSession.OnSessionCancelled -= HandleSessionCancelled;

            Debug.Log("[RepairWorkbenchStation] Repair session cancelled by player.");
            CompleteInteraction(false);
            TransitionCustomerToAngry();
        }

        private void TransitionCustomerToSatisfied()
        {
            if (m_currentCustomer == null) return;
            var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
            fsm?.CompleteStationInteraction(success: true);
        }

        private void TransitionCustomerToAngry()
        {
            if (m_currentCustomer == null) return;
            var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
            fsm?.CompleteStationInteraction(success: false);
        }

        #endregion

        #region Customer API Implementation

        public override Transform GetApproachPoint() => approachPoint != null ? approachPoint : transform;
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => customerWaitPoint != null ? customerWaitPoint : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;

        public override void NotifyCustomerArrived(GameObject customer)
        {
            base.NotifyCustomerArrived(customer);
            Debug.Log($"[RepairWorkbenchStation] Customer '{customer.name}' arrived at repair bench.");
        }

        public override void ReleaseStation()
        {
            // Cancel any mid-flight session (e.g., NPC stormed out during a task)
            if (RepairWorkbenchSession.Active != null)
                RepairWorkbenchSession.Active.CancelSession();
            base.ReleaseStation();
            m_currentCustomer = null;
        }

        /// <summary>
        /// Sets the station upgrade tier (1 or 2).
        /// </summary>
        public void SetStationTier(int tier)
        {
            stationTier = Mathf.Clamp(tier, 1, 2);
            Debug.Log($"[RepairWorkbenchStation] Station tier updated to Tier {stationTier}.");
        }

        public int StationTier => stationTier;

        #endregion
    }
}
