using System.Collections;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.Queue;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    public class CustomerDeskStation : InteractableStationComponent, IQueueableStation
    {
        [Header("Settings")]
        [SerializeField] private float dispatch_delay = 2f;
        [SerializeField] private float autocomplete_delay = 1f;

        [Header("Dependencies")]
        [SerializeField] private CustomerQueue m_queue;
        [SerializeField] private BowlComponent bowlField;
        [SerializeField] private DeskTransactionManager transactionManager;

        /**
         * <summary>
         * IS USED ONLY FOR CUSTOM EDITOR INSPECTOR, avoid using it in runtime code or the access to the bowl will become difficult to track
         * </summary>
         */
        public BowlComponent Bowl => bowlField;

        [Header("Positions")]
        [SerializeField] private Transform deskWaitPoint;
        [SerializeField] private Transform soundSource;

        [Header("Sounds")]
        [Tooltip("Legacy SoundDef refs. customerArrivesSound is dead (06: rides 10, no DB row); the two depart sounds are unused since 06 rewired onto SoundCueId (SabotageSuccess/BouncerLeave).")]
        [SerializeField] private SoundDef customerArrivesSound;
        [SerializeField] private SoundDef customerDepartsSatisfiedSound;
        [SerializeField] private SoundDef customerDepartsUnsatisfiedSound;

        private GameObject m_activeNPC => m_currentCustomer;
        private bool m_wasSatisfied;
        private Coroutine m_completionCoroutine;
        private Coroutine m_dispatchCoroutine;

        public CustomerQueue Queue => m_queue;
        public IQueueSlot JoinQueue(GameObject npc) => m_queue?.Enqueue(npc);
        public void LeaveQueue(GameObject npc) => m_queue?.Remove(npc);
        public bool IsDeskBusy => m_currentCustomer != null || IsReserved;

        private void Awake()
        {
            if (m_queue == null) m_queue = GetComponent<CustomerQueue>();
            if (soundSource == null) soundSource = transform;

            transactionManager.Initialize(bowlField);
            transactionManager.OnPurchaseReady += HandlePurchaseReady;
            bowlField.OnPlayerCheckInInteraction += HandlePlayerCheckIn;
        }

        private void OnDestroy()
        {
            if (m_completionCoroutine != null) StopCoroutine(m_completionCoroutine);
            if (m_dispatchCoroutine != null) StopCoroutine(m_dispatchCoroutine);
        }

        private void HandlePurchaseReady()
        {
            if (m_completionCoroutine != null) StopCoroutine(m_completionCoroutine);
            m_completionCoroutine = StartCoroutine(AutoCompleteAfterDelay(autocomplete_delay));
        }

        private IEnumerator AutoCompleteAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (m_currentCustomer != null && transactionManager.ProcessAutoComplete())
            {
                m_wasSatisfied = true;
                CompleteInteraction(true);
                // CompleteInteraction notifies the customer state machine (e.g. ExitSatisfiedState),
                // which releases the station. Only call ReleaseStation if the customer hasn't done so.
                if (m_currentCustomer != null)
                {
                    ReleaseStation();
                }
            }
        }

        private void HandlePlayerCheckIn(GameObject interactor)
        {
            if (m_currentCustomer != null)
            {
                var dialoguePresenter = GetComponent<Blocks.Gameplay.Customers.Dialogue.CustomerDialoguePresenter>();
                if (dialoguePresenter != null)
                {
                    dialoguePresenter.OpenDialogue();
                    return;
                }

                ProcessCheckIn(m_currentCustomer);
            }
        }

        public void ProcessCheckIn(GameObject npcObj)
        {
            if (m_currentCustomer != npcObj) return;

            m_currentCustomerFSM?.DispatchHandler?.AutoDispatch();
        }

        public override void NotifyCustomerArrived(GameObject customer)
        {
            if (m_currentCustomer != null && m_currentCustomer != customer) return;

            if (m_dispatchCoroutine != null)
            {
                StopCoroutine(m_dispatchCoroutine);
                m_dispatchCoroutine = null;
            }

            base.NotifyCustomerArrived(customer);
            m_wasSatisfied = false;

            if (m_currentCustomerFSM != null && m_currentCustomerFSM.HasRequest)
                transactionManager.SetActiveRequest(m_currentCustomerFSM.Request);
        }

        public override void ReleaseStation()
        {
            // Idempotency guard: prevent duplicate release calls from launching multiple queue dispatchers
            if (m_currentCustomer == null && !IsReserved) return;

            bool hadCustomer = m_currentCustomer != null;
            Transform departedTransform = hadCustomer ? m_currentCustomer.transform : null;

            transactionManager.ClearRequest();

            if (hadCustomer)
            {
                var cueId = m_wasSatisfied ? SoundCueId.SabotageSuccess : SoundCueId.BouncerLeave;
                GameCompositionRoot.Instance?.AudioPort.PlayCue(cueId, 1f, null, departedTransform);
            }

            if (m_dispatchCoroutine != null)
            {
                StopCoroutine(m_dispatchCoroutine);
                m_dispatchCoroutine = null;
            }

            base.ReleaseStation();

            if (m_queue != null && m_queue.Count > 0)
            {
                IsReserved = true;
                m_dispatchCoroutine = StartCoroutine(NotifyQueueAfterDelay(dispatch_delay));
            }
        }

        private IEnumerator NotifyQueueAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            m_dispatchCoroutine = null;
            // 06: customer-arrives sound has no SoundCueId/DB row — dropped here, rides ticket 10.
            m_queue.NotifyDeskFree(this);
        }

        protected override void OnInteract(GameObject interactor) => bowlField.Interact(interactor);
        protected override bool OnCanBeFocused(GameObject interactor) => m_currentCustomer != null;
        protected override bool OnCanInteract(GameObject interactor) => m_currentCustomer != null;
        public override string InteractionPromptText => m_currentCustomer == null ? "Waiting for Customer" : "Speak with Customer";
        public override bool IsOccupiedBy(GameObject customer) => base.IsOccupiedBy(customer);


        public override Transform GetApproachPoint() => deskWaitPoint != null ? deskWaitPoint : transform;
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => bowlField.transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;
    }
}