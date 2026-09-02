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
        [Header("Bowl")]
        [SerializeField] BowlComponent bowlField;

        [Header("Queue Marker")]
        [SerializeField] Transform queueMarker; // Where waiting customers stand when desk is busy

        [Header("Desk Wait Point")]
        [SerializeField] Transform deskWaitPoint; // Standing position for NPC at the desk (dispatched from queue)

        [Header("Queue")]
        [SerializeField] float queueSpacing = 1.5f;

        private Transform m_lastDepartedNPCTransform;
        private bool m_bowlWired;
        private Coroutine m_completionCoroutine;

        public BowlComponent Bowl
        {
            get
            {
                if (bowlField == null) bowlField = GetComponentInChildren<BowlComponent>();
                if (!m_bowlWired && bowlField != null) WireBowlEvents();
                return bowlField;
            }
        }

        private void WireBowlEvents()
        {
            m_bowlWired = true;
            Bowl.OnCheckInRequested += OnBowlCheckIn;
            Bowl.CompletePurchase += OnCompletePurchase;
        }

        private void OnCompletePurchase()
        {
            // Prevent stacking multiple coroutines if completion fires rapidly
            if (m_completionCoroutine != null)
                Bowl.StopCoroutine(m_completionCoroutine);
            m_completionCoroutine = StartCoroutine(AutoCompleteAfterDelay(1f));
        }

        private System.Collections.IEnumerator AutoCompleteAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Bowl != null && Bowl.GetActiveNPC() != null)
            {
                Bowl.ProcessAutoComplete();
            }
        }

        private void OnBowlCheckIn(CustomerStateMachine fsm, CustomerRequest req)
        {
            var handler = fsm.gameObject.GetComponent<NPCDispatchHandler>();
            handler?.AutoDispatch();
        }

        // --- NPC Queue Management ---
        private readonly Queue<GameObject> m_npcQueue = new();
        public event System.Action<GameObject> OnDeskAvailableForQueuedNPC; // fires when a queued NPC gets the desk

        public int EnqueueNPC(GameObject npcObj)
        {
            m_npcQueue.Enqueue(npcObj);
            return m_npcQueue.Count;
        }

        public GameObject TryDequeueNext()
        {
            if (m_npcQueue.Count == 0) return null;
            return m_npcQueue.Dequeue();
        }

        public void RemoveFromQueue(GameObject npcObj)
        {
            var filtered = new List<GameObject>();
            foreach (var x in m_npcQueue) if (x != npcObj) filtered.Add(x);
            m_npcQueue.Clear();
            foreach (var x in filtered) m_npcQueue.Enqueue(x);
        }

        public int GetQueuePosition(GameObject npcObj)
        {
            int pos = 0;
            foreach (var npc in m_npcQueue) { if (npc == npcObj) return pos + 1; pos++; }
            return -1;
        }

        public bool IsNPCInQueue(GameObject npcObj) => m_npcQueue.Contains(npcObj);

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            return Bowl != null && Bowl.IsBusy;
        }

        protected override bool OnCanInteract(GameObject interactor)
        {
            return Bowl != null && Bowl.IsBusy;
        }

        public override string InteractionPromptText
        {
            get
            {
                if (Bowl == null || !Bowl.IsBusy) return "Waiting for Customer";
                return "Check Items";
            }
        }

        protected override void OnInteract(GameObject interactor)
        {
            Debug.Log($"[CustomerDeskStation.OnInteract] Interacted with desk by '{interactor.name}'. IsBusy={Bowl?.IsBusy}");


            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup != null && pickup.HeldItem != null && Bowl != null)
            {
                Debug.Log($"[CustomerDeskStation.OnInteract] Player is holding an item. Forwarding interaction to BowlComponent.");
                Bowl.Interact(interactor);
                return;
            }

            // Player clicked "Check Items" on the desk. Pass to bowl for routing.
            if (Bowl != null && Bowl.GetActiveNPC() != null)
            {
                Bowl.ProcessCheckIn(Bowl.GetActiveNPC());
            }
        }

        /// <summary>Set the active request on this station's bowl.</summary>
        public void SetActiveRequest(CustomerRequest request)
        {
            Bowl?.SetActiveRequest(request);
        }

        /// <summary>Release the bowl and clear any active request (called on NPC departure). Auto-dispatches next queued NPC.</summary>
        public override void ReleaseStation()
        {
            // Preserve departing NPC's transform as queue anchor before clearing m_activeNPC
            if (Bowl != null && Bowl.GetActiveNPC() != null)
                m_lastDepartedNPCTransform = Bowl.GetActiveNPC().transform;

            Bowl?.ClearRequest();

            // Auto-dispatch next queued NPC if available
            GameObject nextNPC = TryDequeueNext();
            if (nextNPC != null)
            {
                var fsm = nextNPC.GetComponent<CustomerStateMachine>();
                IsReserved = true;
                m_currentCustomer = nextNPC;
                if (fsm != null)
                {
                    fsm.AssignedStation = this;
                    Bowl?.SetActiveRequest(fsm.Request);
                    Bowl?.SetActiveNPC(nextNPC);
                    // Mark as dispatched so Exit handler doesn't try to remove from already-cleared queue
                    fsm.SetDispatchedFromQueue();
                    fsm.TransitionTo<WaitAtStationState>();

                    // Refresh patience and freeze decay while walking to the desk
                    if (fsm.Patience != null)
                    {
                        //fsm.Patience.ResetPatience();
                        fsm.Patience.PauseDecay();
                    }
                    // Route through NavigateToStationState so decay triggers only upon reaching the desk counter
                    fsm.TransitionTo<NavigateToStationState>();
                }
            }
            else
            {
                IsReserved = false;
            }

            // Notify dispatched NPC and shift remaining queue members to recalculate positions
            OnDeskAvailableForQueuedNPC?.Invoke(nextNPC);
            ShiftQueue();
        }

        /// <summary>Check if this desk is currently busy. Used by CustomerManager for queue logic.</summary>
        public bool IsDeskBusy() => Bowl != null && Bowl.IsBusy;

        /// <summary>Get the queue marker position for waiting customers. Falls back to transform.position + offset.</summary>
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

        /// <summary>Computes the queue position for an NPC at a given 0-based queue index by stepping down the line.</summary>
        public Vector3 ComputeQueuePositionForIndex(int targetIndex)
        {
            Vector3 startPos = GetQueueMarker().position;
            if (targetIndex <= 0) return startPos;

            // Dynamically calculate queue line direction from DeskWaitPoint to QueueMarker
            Vector3 deskPos = GetDeskWaitPoint().position;
            Vector3 queueDir = startPos - deskPos;
            queueDir.y = 0f;

            if (queueDir.sqrMagnitude < 0.001f)
                queueDir = -transform.forward;
            else
                queueDir.Normalize();

            Vector3 currentPos = startPos;

            for (int i = 1; i <= targetIndex; i++)
            {
                // 1. Try straight behind along the line direction
                Vector3 straightBehind = currentPos + queueDir * queueSpacing;

                if (IsPositionWalkable(straightBehind))
                {
                    currentPos = straightBehind;
                }
                else
                {
                    // 2. Check right/left relative to the queue direction if straight path is blocked
                    Vector3 rightDir = Quaternion.Euler(0, 90, 0) * queueDir;
                    Vector3 toRight = currentPos + rightDir * queueSpacing;
                    Vector3 toLeft = currentPos - rightDir * queueSpacing;

                    if (IsPositionWalkable(toRight))
                        currentPos = toRight;
                    else if (IsPositionWalkable(toLeft))
                        currentPos = toLeft;
                    else
                        currentPos = straightBehind;
                }
            }

            return currentPos;
        }

        /// <summary>Computes position for the last enqueued NPC (0-based index).</summary>
        public Vector3 ComputeNextQueuePosition()
        {
            int queueIndex = Mathf.Max(0, m_npcQueue.Count - 1);
            return ComputeQueuePositionForIndex(queueIndex);
        }

        private bool IsPositionWalkable(Vector3 position)
        {
            // Validates point on NavMesh without false-positive collisions from floor geometry
            return NavMesh.SamplePosition(position, out _, 0.5f, NavMesh.AllAreas);
        }
        public void ShiftQueue()
        {
            OnDeskAvailableForQueuedNPC?.Invoke(null);
        }

        public void ClearQueue()
        {
            m_npcQueue.Clear();
        }

        public override void NotifyCustomerArrived(GameObject customer) => m_currentCustomer = customer;

        public override bool IsOccupiedBy(GameObject customer) => base.IsOccupiedBy(customer) || (Bowl != null && Bowl.GetActiveNPC() == customer);

        public Transform GetDeskWaitPoint() => deskWaitPoint ?? (deskWaitPoint = Bowl != null ? Bowl.transform : transform);

        #region StationCustomer API Overrides

        public override Transform GetApproachPoint() => GetDeskWaitPoint();
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => Bowl != null ? Bowl.transform : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;

        #endregion
    }
}
