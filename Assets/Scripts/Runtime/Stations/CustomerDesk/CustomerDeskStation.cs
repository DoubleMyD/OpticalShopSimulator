using System.Collections;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.Queue;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>
    /// CustomerDeskStation — manages the desk surface (BowlComponent), player interaction,
    /// and NPC check-in flow. Queue management is fully delegated to <see cref="CustomerQueue"/>,
    /// which is a separate component referenced via a serialized field.
    ///
    /// When the desk finishes serving a customer it calls <see cref="CustomerQueue.NotifyDeskFree"/>.
    /// The queue then fires <see cref="IQueueSlot.OnTurnReady"/> on the first waiting slot.
    /// The NPC's own state machine listens to that event and self-transitions — this class
    /// never reaches into AI components.
    /// </summary>
    public class CustomerDeskStation : InteractableStationComponent, IQueueableStation
    {
        [Header("Settings")]
        [SerializeField] private float dispatch_delay = 2f;
        [SerializeField] private float autocomplete_delay = 1f;

        [Header("Queue")]
        [Tooltip("The CustomerQueue that manages waiting customers for this desk. Can be on a separate GameObject.")]
        [SerializeField] private CustomerQueue m_queue;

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

        // ─── IQueueableStation ───────────────────────────────────────────────────────

        public CustomerQueue Queue => m_queue;

        public IQueueSlot JoinQueue(GameObject npc) => m_queue != null ? m_queue.Enqueue(npc) : null;

        public void LeaveQueue(GameObject npc) => m_queue?.Remove(npc);

        // ─── Bowl ────────────────────────────────────────────────────────────────────

        public BowlComponent Bowl
        {
            get
            {
                if (bowlField == null) bowlField = GetComponentInChildren<BowlComponent>();
                if (!m_bowlWired && bowlField != null) WireBowlEvents();
                return bowlField;
            }
        }

        private void Awake()
        {
            if (m_queue == null) m_queue = GetComponent<CustomerQueue>();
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

        private IEnumerator AutoCompleteAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Bowl != null && Bowl.GetActiveNPC() != null) Bowl.ProcessAutoComplete();
        }

        private void OnBowlCheckIn(Customers.CustomerStateMachine fsm, CustomerRequest req)
            => fsm.gameObject.GetComponent<Customers.NPCDispatchHandler>()?.AutoDispatch();

        // ─── Station Interactions (Player-facing) ─────────────────────────────────────

        protected override bool OnCanBeFocused(GameObject interactor) => Bowl != null && Bowl.IsBusy;
        protected override bool OnCanInteract(GameObject interactor) => Bowl != null && Bowl.IsBusy;

        public override string InteractionPromptText
            => (Bowl == null || !Bowl.IsBusy) ? "Waiting for Customer" : "Check Items";

        protected override void OnInteract(GameObject interactor)
        {
            Debug.Log($"[CustomerDeskStation.OnInteract] Interacted with desk by '{interactor.name}'. IsBusy={Bowl?.IsBusy}");

            if (Bowl == null) return;

            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup != null && pickup.HeldItem != null)
            {
                Bowl.Interact(interactor);
                return;
            }

            if (Bowl.GetActiveNPC() != null) Bowl.ProcessCheckIn(Bowl.GetActiveNPC());
        }

        public void SetActiveRequest(CustomerRequest request) => Bowl?.SetActiveRequest(request);

        // ─── NPC Lifecycle ────────────────────────────────────────────────────────────

        /// <summary>
        /// Called when the current NPC finishes (departs satisfied or angry).
        /// Clears the bowl, plays the departure sound, then tells the queue the desk is free.
        /// The queue will handle dispatching the next NPC via slot events — we do not touch AI here.
        /// </summary>
        public override void ReleaseStation()
        {
            bool hadActiveNPC = Bowl != null && Bowl.GetActiveNPC() != null;
            if (hadActiveNPC) m_lastDepartedNPCTransform = Bowl.GetActiveNPC().transform;

            Bowl?.ClearRequest();
            m_currentCustomer = null;
            IsReserved = false;

            if (hadActiveNPC) PlayDepartureSound();

            // Only drop the reservation if the queue is empty.
            // If someone is queued, keep it reserved so the spawner ignores this desk during the delay.
            if (m_queue != null && m_queue.Count > 0)
            {
                IsReserved = true;
                StartCoroutine(NotifyQueueAfterDelay(dispatch_delay));
            }
            else
            {
                IsReserved = false;
            }
        }

        private IEnumerator NotifyQueueAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            CoreDirector.RequestAudio(customerArrivesSound).WithPosition(soundSource.position).Play();
            // The queue fires OnTurnReady on the first slot. The NPC self-transitions.
            m_queue.NotifyDeskFree(this);
        }

        private void PlayDepartureSound()
        {
            var soundToPlay = Bowl.WasLastCustomerSatisfied
                ? customerDepartsSatisfiedSound
                : customerDepartsUnsatisfiedSound;
            CoreDirector.RequestAudio(soundToPlay).AttachedTo(m_lastDepartedNPCTransform).Play();
            Bowl.ClearSatisfactionFlag();
        }

        public override void NotifyCustomerArrived(GameObject customer)
        {
            // Guard: bowl has an active NPC. Bowl.IsBusy (not IsReserved) is the correct check —
            // routing in CustomerManager already set IsReserved before navigation, so it's always true
            // for legitimate arrivals; only a physical presence in the bowl means the desk is taken.
            if (Bowl != null && Bowl.IsBusy)
            {
                Debug.LogWarning($"[CustomerDeskStation.NotifyCustomerArrived] Desk busy, ignoring customer '{customer.name}'.");
                return;
            }

            m_currentCustomer = customer;
            IsReserved = true;

            var fsm = customer.GetComponent<Customers.CustomerStateMachine>();
            if (fsm != null)
            {
                Bowl?.SetActiveRequest(fsm.Request);
                Bowl?.SetActiveNPC(customer);
            }
        }

        public override bool IsOccupiedBy(GameObject customer)
            => base.IsOccupiedBy(customer) || (Bowl != null && Bowl.GetActiveNPC() == customer);

        public bool IsDeskBusy() => (Bowl != null && Bowl.IsBusy) || IsReserved;

        public Transform GetDeskWaitPoint()
            => deskWaitPoint != null ? deskWaitPoint : (Bowl != null ? Bowl.transform : transform);

        // ─── StationComponent API Overrides ───────────────────────────────────────────

        public override Transform GetApproachPoint() => GetDeskWaitPoint();
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => Bowl != null ? Bowl.transform : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;
    }
}
