using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>CustomerDeskStation — the StationComponent that owns a BowlComponent drop zone, handles desk queue logic, and auto-registers to StationRegistry.</summary>
    public class CustomerDeskStation : StationComponent
    {
        [Header("Bowl")]
        [SerializeField] BowlComponent bowlField;

        [Header("Queue Marker")]
        [SerializeField] Transform queueMarker; // Where waiting customers stand when desk is busy

        [Header("Queue")]
        [SerializeField] float queueSpacing = 1.5f;

        private Transform m_lastDepartedNPCTransform;
        private bool m_bowlWired;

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
            return queueMarker ?? (queueMarker = new GameObject("DeskQueueMarker").transform);
        }

        /// <summary>Returns world position for a queue slot at 1-based index. Spaces backward along desk's forward vector.</summary>
        public Vector3 GetQueueSlotPosition(int slotIndex)
        {
            Vector3 direction = -transform.forward;
            return transform.position + direction * (slotIndex * queueSpacing);
        }

        /// <summary>Returns world position of the first customer in queue (position 0). Returns desk position if no queue.</summary>
        public Vector3 GetQueueHeadPosition()
        {
            if (m_npcQueue.Count == 0) return transform.position;
            // Find the NPC that's at the bowl (active one), then compute queue head behind it
            foreach (var npc in m_npcQueue)
            {
                if (npc != null && npc.activeSelf && Bowl?.GetActiveNPC() == npc)
                    return npc.transform.position;
            }
            return transform.position;
        }

        /// <summary>Computes the queue position for an NPC at a given queue index. Anchors to active NPC, falls back left/right if blocked.</summary>
        public Vector3 ComputeQueuePositionForIndex(int queueIndex)
        {
            // Anchor: try bowl's active NPC first, then departed NPC, then desk itself
            GameObject activeNPCObj = Bowl?.GetActiveNPC();
            Vector3 anchor;

            if (activeNPCObj != null && m_npcQueue.Count > 0)
            {
                // First queued member (index 0) goes behind the active NPC
                // Subsequent members go behind the previous queued NPC
                if (queueIndex == 0)
                    anchor = activeNPCObj.transform.position;
                else
                {
                    GameObject prevNPC = m_npcQueue.ElementAtOrDefault(queueIndex - 1);
                    anchor = prevNPC != null ? prevNPC.transform.position : activeNPCObj.transform.position;
                }
            }
            else if (m_lastDepartedNPCTransform != null)
            {
                anchor = m_lastDepartedNPCTransform.position;
            }
            else
            {
                anchor = transform.position;
            }

            // Calculate step distance (ensures subsequent positions increment correctly)

            float stepDistance = queueSpacing;

            // Try behind anchor first
            Vector3 behind = anchor - transform.forward * stepDistance;
            if (IsPositionWalkable(behind)) return behind;

            // Try left
            Vector3 left = anchor - transform.right * stepDistance;
            if (IsPositionWalkable(left)) return left;

            // Try right
            Vector3 right = anchor + transform.right * stepDistance;
            if (IsPositionWalkable(right)) return right;

            // Fallback: scale position behind desk directly by index offset
            return transform.position - transform.forward * ((queueIndex + 1) * queueSpacing);
        }

        /// <summary>Compute position for a newly arriving NPC (same as ComputeQueuePositionForIndex with current count).</summary>
        public Vector3 ComputeNextQueuePosition()
        {
            return ComputeQueuePositionForIndex(m_npcQueue.Count);
        }

        private bool IsPositionWalkable(Vector3 position)
        {
            return Physics.CheckSphere(position, 0.3f, ~0, QueryTriggerInteraction.Ignore) == false;
        }

        /// <summary>Recalculate positions for all remaining queued NPCs and notify them to move up.</summary>
        public void ShiftQueue()
        {
            OnDeskAvailableForQueuedNPC?.Invoke(null);
        }

        public void ClearQueue()
        {
            m_npcQueue.Clear();
        }

        /// <summary>When a dispatched NPC arrives at this station, walk them to the bowl.</summary>
        public override void NotifyCustomerArrived(GameObject customer)
        {
            if (Bowl != null && Bowl.GetActiveNPC() == customer)
            {
                var fsm = customer.GetComponent<CustomerStateMachine>();
                fsm?.Navigator.MoveTo(Bowl.transform.position, transform.rotation);
            }
        }

        #region StationCustomer API Overrides

        public override Transform GetApproachPoint() => GetQueueMarker();
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => Bowl != null ? Bowl.transform : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;

        #endregion
    }
}
