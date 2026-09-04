using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Pickup;
using UnityEngine;
using UnityEngine.AI;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>CustomerDeskStation — the StationComponent that owns a BowlComponent drop zone, handles desk queue logic, and auto-registers to StationRegistry.</summary>
    public class CustomerDeskStation : StationComponent
    {
        [Header("Settings")]
        [SerializeField] private float dispatch_delay = 2f;
        [SerializeField] private float autocomplete_delay = 1f;

        [Header("Bowl")]
        [SerializeField] BowlComponent bowlField;

        [Header("Queue Marker")]
        [SerializeField] Transform queueMarker; // Where waiting customers stand when desk is busy

        [Header("Desk Wait Point")]
        [SerializeField] Transform deskWaitPoint; // Standing position for NPC at the desk (dispatched from queue)

        [Header("Queue")]
        [SerializeField] float queueSpacing = 1.5f;

        [Header("Sounds")]
        [SerializeField] private SoundDef customerArrivesSound;
        [SerializeField] private SoundDef customerDepartsSatisfiedSound;
        [SerializeField] private SoundDef customerDepartsUnsatisfiedSound;
        [Header("Sound Source")]
        [SerializeField] private Transform soundSource;

        private Transform m_lastDepartedNPCTransform;
        private bool m_bowlWired;
        private Coroutine m_completionCoroutine;
        private readonly Queue<GameObject> m_npcQueue = new();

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
        public event System.Action<GameObject> OnDeskAvailableForQueuedNPC;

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


        #region NPC Queue Management

        public int EnqueueNPC(GameObject npcObj)
        {
            m_npcQueue.Enqueue(npcObj);
            return m_npcQueue.Count;
        }

        public GameObject TryDequeueNext()
        {
            while (m_npcQueue.Count > 0)
            {
                var next = m_npcQueue.Dequeue();
                if (next != null && next.activeInHierarchy) return next;
            }
            return null;
        }

        public void RemoveFromQueue(GameObject npcObj)
        {
            var filtered = m_npcQueue.Where(x => x != npcObj).ToList();
            m_npcQueue.Clear();
            foreach (var x in filtered) m_npcQueue.Enqueue(x);
        }

        public int GetQueuePosition(GameObject npcObj)
        {
            int pos = 1;
            foreach (var npc in m_npcQueue)
            {
                if (npc == npcObj) return pos;
                pos++;
            }
            return -1;
        }

        public bool IsNPCInQueue(GameObject npcObj) => m_npcQueue.Contains(npcObj);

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

            OnDeskAvailableForQueuedNPC?.Invoke(npc);
            ShiftQueue();
        }

        public void ReserveForCustomer(GameObject customer) => IncomingCustomer = customer;
        public bool IsDeskBusy() => IncomingCustomer != null || (Bowl != null && Bowl.IsBusy);

        public Transform GetQueueMarker()
        {
            if (queueMarker == null)
            {
                var go = new GameObject("DeskQueueMarker");
                go.transform.SetParent(transform);
                go.transform.localPosition = -Vector3.forward * queueSpacing;
                queueMarker = go.transform;
            }
            return queueMarker;
        }

        public Vector3 ComputeQueuePositionForIndex(int targetIndex)
        {
            Vector3 startPos = GetQueueMarker().position;
            if (targetIndex <= 0) return startPos;

            Vector3 queueDir = CalculateLineDirection(startPos);
            Vector3 currentPos = startPos;

            for (int i = 1; i <= targetIndex; i++)
            {
                currentPos = FindWalkableQueuePosition(currentPos, queueDir);
            }

            return currentPos;
        }

        private Vector3 CalculateLineDirection(Vector3 startPos)
        {
            Vector3 queueDir = startPos - GetDeskWaitPoint().position;
            queueDir.y = 0f;
            return queueDir.sqrMagnitude < 0.001f ? -transform.forward : queueDir.normalized;
        }

        private Vector3 FindWalkableQueuePosition(Vector3 currentPos, Vector3 queueDir)
        {
            Vector3 straightBehind = currentPos + queueDir * queueSpacing;
            if (IsPositionWalkable(straightBehind)) return straightBehind;

            Vector3 rightDir = Quaternion.Euler(0, 90, 0) * queueDir;
            Vector3 toRight = currentPos + rightDir * queueSpacing;
            if (IsPositionWalkable(toRight)) return toRight;

            Vector3 toLeft = currentPos - rightDir * queueSpacing;
            if (IsPositionWalkable(toLeft)) return toLeft;

            return straightBehind; // Fallback
        }

        public Vector3 ComputeNextQueuePosition() => ComputeQueuePositionForIndex(Mathf.Max(0, m_npcQueue.Count - 1));

        private bool IsPositionWalkable(Vector3 position) => NavMesh.SamplePosition(position, out _, 0.5f, NavMesh.AllAreas);

        public void ShiftQueue() => OnDeskAvailableForQueuedNPC?.Invoke(null);
        public void ClearQueue() => m_npcQueue.Clear();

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
