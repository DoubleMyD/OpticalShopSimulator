using System.Collections;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.Queue;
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
        [SerializeField] private SoundDef customerArrivesSound;
        [SerializeField] private SoundDef customerDepartsSatisfiedSound;
        [SerializeField] private SoundDef customerDepartsUnsatisfiedSound;

        private GameObject m_activeNPC;
        private bool m_wasSatisfied;
        private Coroutine m_completionCoroutine;
        private Coroutine m_dispatchCoroutine;

        public CustomerQueue Queue => m_queue;
        public IQueueSlot JoinQueue(GameObject npc) => m_queue?.Enqueue(npc);
        public void LeaveQueue(GameObject npc) => m_queue?.Remove(npc);
        public bool IsDeskBusy => m_activeNPC != null || IsReserved;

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
            if (m_activeNPC != null && transactionManager.ProcessAutoComplete())
            {
                m_wasSatisfied = true;
                CompleteInteraction(true);
                // CompleteInteraction notifies the customer state machine (e.g. ExitSatisfiedState),
                // which releases the station. Only call ReleaseStation if the customer hasn't done so.
                if (m_activeNPC != null)
                {
                    ReleaseStation();
                }
            }
        }

        private void HandlePlayerCheckIn(GameObject interactor)
        {
            if (m_activeNPC != null) ProcessCheckIn(m_activeNPC);
        }

        public void ProcessCheckIn(GameObject npcObj)
        {
            if (m_activeNPC != npcObj) return;

            var fsm = npcObj.GetComponent<CustomerStateMachine>();
            if (fsm != null && (fsm.Request.Type == RequestType.RepairJob || fsm.Request.Type == RequestType.SnellenTest || fsm.Request.Type == RequestType.FrameSale))
            {
                npcObj.GetComponent<NPCDispatchHandler>()?.AutoDispatch();
            }
        }

        public override void NotifyCustomerArrived(GameObject customer)
        {
            if (m_activeNPC != null && m_activeNPC != customer) return;

            if (m_dispatchCoroutine != null)
            {
                StopCoroutine(m_dispatchCoroutine);
                m_dispatchCoroutine = null;
            }

            m_currentCustomer = customer;
            m_activeNPC = customer;
            IsReserved = true;
            m_wasSatisfied = false;

            var fsm = customer.GetComponent<CustomerStateMachine>();
            if (fsm != null)
                transactionManager.SetActiveRequest(fsm.Request);
        }

        public override void ReleaseStation()
        {
            // Idempotency guard: prevent duplicate release calls from launching multiple queue dispatchers
            if (m_activeNPC == null && m_currentCustomer == null) return;

            bool hadActiveNPC = m_activeNPC != null;
            Transform departedTransform = hadActiveNPC ? m_activeNPC.transform : null;

            transactionManager.ClearRequest();
            m_currentCustomer = null;
            m_activeNPC = null;

            if (hadActiveNPC)
            {
                var sound = m_wasSatisfied ? customerDepartsSatisfiedSound : customerDepartsUnsatisfiedSound;
                CoreDirector.RequestAudio(sound).AttachedTo(departedTransform).Play();
            }

            if (m_dispatchCoroutine != null)
            {
                StopCoroutine(m_dispatchCoroutine);
                m_dispatchCoroutine = null;
            }

            if (m_queue != null && m_queue.Count > 0)
            {
                IsReserved = true;
                m_dispatchCoroutine = StartCoroutine(NotifyQueueAfterDelay(dispatch_delay));
            }
            else
            {
                IsReserved = false;
            }
        }

        private IEnumerator NotifyQueueAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            m_dispatchCoroutine = null;
            CoreDirector.RequestAudio(customerArrivesSound).WithPosition(soundSource.position).Play();
            m_queue.NotifyDeskFree(this);
        }

        protected override void OnInteract(GameObject interactor) => bowlField.Interact(interactor);
        protected override bool OnCanBeFocused(GameObject interactor) => m_activeNPC != null;
        protected override bool OnCanInteract(GameObject interactor) => m_activeNPC != null;
        public override string InteractionPromptText => m_activeNPC == null ? "Waiting for Customer" : "Check Items";
        public override bool IsOccupiedBy(GameObject customer) => base.IsOccupiedBy(customer) || m_activeNPC == customer;


        public override Transform GetApproachPoint() => deskWaitPoint != null ? deskWaitPoint : transform;
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => bowlField.transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;
    }
}