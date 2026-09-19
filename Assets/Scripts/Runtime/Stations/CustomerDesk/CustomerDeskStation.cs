using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Pickup;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>CustomerDeskStation — the StationComponent that owns a BowlComponent drop zone, manages station interactions, and coordinates with StationQueueComponent.</summary>
    [RequireComponent(typeof(StationQueueComponent))]
    public class CustomerDeskStation : StationComponent, IQueueableStation
    {
        [Header("Settings")]
        [SerializeField] private float dispatch_delay = 2f;
        [SerializeField] private float autocomplete_delay = 1f;

        [Header("Bowl")]
        [SerializeField] private BowlComponent bowlField;

        [Header("Desk Wait Point")]
        [SerializeField] private Transform deskWaitPoint;

        [Header("Sounds")]
        [SerializeField] private SoundDef customerArrivesSound;
        [SerializeField] private SoundDef customerDepartsSatisfiedSound;
        [SerializeField] private SoundDef customerDepartsUnsatisfiedSound;
        [Header("Sound Source")]
        [SerializeField] private Transform soundSource;

        private Transform m_lastDepartedNPCTransform;
        private bool m_bowlWired;
        private Coroutine m_completionCoroutine;
        private StationQueueComponent m_queueComponent;

        public StationQueueComponent QueueComponent
        {
            get
            {
                if (m_queueComponent == null)
                {
                    m_queueComponent = GetComponent<StationQueueComponent>();
                }
                return m_queueComponent;
            }
        }

        public BowlComponent Bowl
        {
            get
            {
                if (bowlField == null) bowlField = GetComponentInChildren<BowlComponent>();
                if (!m_bowlWired && bowlField != null) WireBowlEvents();
                return bowlField;
            }
        }

        public GameObject IncomingCustomer { get; private set; }

        public event System.Action<GameObject> OnStationAvailableForQueuedNPC
        {
            add => QueueComponent.OnDeskAvailableForQueuedNPC += value;
            remove => QueueComponent.OnDeskAvailableForQueuedNPC -= value;
        }

        private void Awake()
        {
            m_queueComponent = GetComponent<StationQueueComponent>();
        }

        private void WireBowlEvents()
        {
            m_bowlWired = true;
            Bowl.OnCheckInRequested += OnBowlCheckIn;
            Bowl.CompletePurchase += OnCompletePurchase;
            if (soundSource == null) soundSource = transform;
        }

        private void OnCompletePurchase()
        {
            if (m_completionCoroutine != null) Bowl.StopCoroutine(m_completionCoroutine);
            m_completionCoroutine = StartCoroutine(AutoCompleteAfterDelay(autocomplete_delay));
        }

        private System.Collections.IEnumerator AutoCompleteAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Bowl != null && Bowl.GetActiveNPC() != null) Bowl.ProcessAutoComplete();
        }

        private void OnBowlCheckIn(CustomerStateMachine fsm, CustomerRequest req) => fsm.gameObject.GetComponent<NPCDispatchHandler>()?.AutoDispatch();

        #region NPC Queue Delegation

        public int EnqueueNPC(GameObject npcObj) => QueueComponent.EnqueueNPC(npcObj);
        public GameObject TryDequeueNext() => QueueComponent.TryDequeueNext();
        public void RemoveFromQueue(GameObject npcObj) => QueueComponent.RemoveFromQueue(npcObj);
        public int GetQueuePosition(GameObject npcObj) => QueueComponent.GetQueuePosition(npcObj);
        public bool IsNPCInQueue(GameObject npcObj) => QueueComponent.IsNPCInQueue(npcObj);
        public Vector3 ComputeQueuePositionForIndex(int targetIndex) => QueueComponent.ComputeQueuePositionForIndex(targetIndex);
        public Vector3 ComputeNextQueuePosition() => QueueComponent.ComputeNextQueuePosition();
        public Transform GetQueueMarker() => QueueComponent.GetQueueMarker();
        public void ShiftQueue() => QueueComponent.ShiftQueue();
        public void ClearQueue() => QueueComponent.ClearQueue();

        #endregion

        #region Station Interactions

        protected override bool OnCanBeFocused(GameObject interactor) => Bowl != null && Bowl.IsBusy;
        protected override bool OnCanInteract(GameObject interactor) => Bowl != null && Bowl.IsBusy;

        public override string InteractionPromptText => (Bowl == null || !Bowl.IsBusy) ? "Waiting for Customer" : "Check Items";

        protected override void OnInteract(GameObject interactor)
        {
            Debug.Log($"[CustomerDeskStation.OnInteract] Interacted with desk by '{interactor.name}'. IsBusy={Bowl?.IsBusy}");

            if (Bowl == null) return;

            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup != null && pickup.HeldItem != null)
            {
                Debug.Log($"[CustomerDeskStation.OnInteract] Player is holding an item. Forwarding interaction to BowlComponent.");
                Bowl.Interact(interactor);
                return;
            }

            if (Bowl.GetActiveNPC() != null) Bowl.ProcessCheckIn(Bowl.GetActiveNPC());
        }

        public void SetActiveRequest(CustomerRequest request) => Bowl?.SetActiveRequest(request);

        /// <summary>Release the bowl and clear any active request (called on NPC departure). Auto-dispatches next queued NPC.</summary>
        public override void ReleaseStation()
        {
            bool hadActiveNPC = Bowl != null && Bowl.GetActiveNPC() != null;
            if (hadActiveNPC) m_lastDepartedNPCTransform = Bowl.GetActiveNPC().transform;

            Bowl?.ClearRequest();

            if (hadActiveNPC) PlayDepartureSound();

            GameObject nextNPC = TryDequeueNext();
            if (nextNPC != null)
            {
                nextNPC.GetComponent<CustomerStateMachine>()?.SetDispatchedFromQueue();
                ReserveForCustomer(nextNPC);
                ShiftQueue();
                StartCoroutine(DelayedDispatch(nextNPC, dispatch_delay));
            }
        }

        private void PlayDepartureSound()
        {
            var soundToPlay = Bowl.WasLastCustomerSatisfied ? customerDepartsSatisfiedSound : customerDepartsUnsatisfiedSound;
            CoreDirector.RequestAudio(soundToPlay).AttachedTo(m_lastDepartedNPCTransform).Play();
            Bowl.ClearSatisfactionFlag();
        }

        private System.Collections.IEnumerator DelayedDispatch(GameObject npc, float delay)
        {
            yield return new WaitForSeconds(delay);

            // Guard against NPC being destroyed or returned to pool during the delay
            if (npc == null || !npc.activeInHierarchy) yield break;

            var fsm = npc.GetComponent<CustomerStateMachine>();
            CoreDirector.RequestAudio(customerArrivesSound).WithPosition(soundSource.position).Play();

            IsReserved = true;
            m_currentCustomer = npc;

            if (fsm != null)
            {
                fsm.AssignedStation = this;
                if (fsm.Patience != null)
                {
                    fsm.Patience.ResetPatience();
                    fsm.Patience.PauseDecay();
                }
                fsm.TransitionTo<NavigateToStationState>();
            }

            QueueComponent.NotifyDeskAvailable(npc);
        }

        public void ReserveForCustomer(GameObject customer) => IncomingCustomer = customer;
        public bool IsDeskBusy() => IncomingCustomer != null || (Bowl != null && Bowl.IsBusy);

        public override void NotifyCustomerArrived(GameObject customer)
        {
            m_currentCustomer = customer;
            if (IncomingCustomer == customer) IncomingCustomer = null;

            var fsm = customer.GetComponent<CustomerStateMachine>();
            if (fsm != null)
            {
                Bowl?.SetActiveRequest(fsm.Request);
                Bowl?.SetActiveNPC(customer);
            }
        }

        public override bool IsOccupiedBy(GameObject customer) => base.IsOccupiedBy(customer) || (Bowl != null && Bowl.GetActiveNPC() == customer);
        public Transform GetDeskWaitPoint() => deskWaitPoint ?? (deskWaitPoint = Bowl != null ? Bowl.transform : transform);

        #endregion

        #region StationCustomer API Overrides
        public override Transform GetApproachPoint() => GetDeskWaitPoint();
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => Bowl != null ? Bowl.transform : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;
        #endregion
    }
}

