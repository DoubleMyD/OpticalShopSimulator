using System.Collections.Generic;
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
                    fsm.TransitionTo<WaitAtStationState>();
                }
            }
            else
            {
                IsReserved = false;
            }

            OnDeskAvailableForQueuedNPC?.Invoke(nextNPC);
        }

        /// <summary>Check if this desk is currently busy. Used by CustomerManager for queue logic.</summary>
        public bool IsDeskBusy() => Bowl != null && Bowl.IsBusy;

        /// <summary>Get the queue marker position for waiting customers. Falls back to transform.position + offset.</summary>
        public Transform GetQueueMarker()
        {
            return queueMarker ?? (queueMarker = new GameObject("DeskQueueMarker").transform);
        }

        #region StationCustomer API Overrides

        public override Transform GetApproachPoint() => GetQueueMarker();
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => Bowl != null ? Bowl.transform : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;

        #endregion
    }
}
