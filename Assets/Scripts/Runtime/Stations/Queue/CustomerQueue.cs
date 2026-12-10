using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Stations.LobbyChair;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Queue
{
    /// <summary>
    /// Manages the logical customer queue for a <see cref="CustomerDesk.CustomerDeskStation"/>.
    /// Replaces the old <c>StationQueueComponent</c>.
    ///
    /// Responsibilities:
    ///   - Allocating <see cref="IQueueSlot"/> instances (seated or standing) when an NPC joins.
    ///   - Shifting remaining slots forward when a slot is vacated.
    ///   - Notifying the first slot when the desk becomes free.
    ///
    /// The desk does NOT need to know anything about how NPCs wait in line. This component
    /// is a standalone MonoBehaviour and can be placed anywhere in the scene hierarchy.
    /// The <c>CustomerDeskStation</c> holds a serialized reference to it.
    /// </summary>
    public class CustomerQueue : MonoBehaviour
    {
        [Header("Standing Queue Positioning")]
        [SerializeField] private Transform queueMarker;
        [SerializeField] private Transform deskWaitPoint;
        [SerializeField] private float queueSpacing = 1.5f;

        // Ordered list: index 0 is closest to the desk (front of line).
        private readonly List<(GameObject npc, IQueueSlot slot)> m_entries = new();

        // ─── Public API ─────────────────────────────────────────────────────────────

        public int Count => m_entries.Count;

        /// <summary>NPCs in queue order (front of line first).</summary>
        public System.Collections.Generic.IEnumerable<GameObject> QueuedNPCs
            => m_entries.Select(e => e.npc);

        /// <summary>
        /// Allocates a slot for <paramref name="npc"/> and returns it.
        /// Prefers a seated lobby-chair slot if one is available; falls back to a standing slot.
        /// </summary>
        public IQueueSlot Enqueue(GameObject npc)
        {
            if (npc == null) return null;

            IQueueSlot slot = TryAllocateSeatedSlot() ?? AllocateStandingSlot();
            m_entries.Add((npc, slot));
            return slot;
        }

        /// <summary>
        /// Removes <paramref name="npc"/> from the queue and releases their slot.
        /// Remaining standing slots are re-indexed so they shift forward.
        /// </summary>
        public void Remove(GameObject npc)
        {
            int idx = IndexOf(npc);
            if (idx < 0) return;

            m_entries[idx].slot.ReleaseSlot();
            m_entries.RemoveAt(idx);
            ReindexStandingSlots();
        }

        /// <summary>
        /// Dequeues the front NPC and returns their slot, or null if the queue is empty.
        /// Skips and removes entries whose GameObjects were destroyed.
        /// </summary>
        public (GameObject npc, IQueueSlot slot) DequeueNext()
        {
            while (m_entries.Count > 0)
            {
                var entry = m_entries[0];
                m_entries.RemoveAt(0);
                ReindexStandingSlots();

                if (entry.npc != null && entry.npc.activeInHierarchy)
                    return entry;

                // Stale entry — release slot and keep dequeuing
                entry.slot.ReleaseSlot();
            }

            return (null, null);
        }

        /// <summary>
        /// Called by the desk when it becomes free. Promotes the front slot.
        /// The NPC listening to <see cref="IQueueSlot.OnTurnReady"/> self-transitions.
        /// </summary>
        public void NotifyDeskFree(StationComponent desk)
        {
            // Clean up any stale null entries at the front first
            while (m_entries.Count > 0 && (m_entries[0].npc == null || !m_entries[0].npc.activeInHierarchy))
            {
                m_entries[0].slot.ReleaseSlot();
                m_entries.RemoveAt(0);
            }

            if (m_entries.Count == 0) return;

            var (npc, slot) = m_entries[0];
            m_entries.RemoveAt(0);
            ReindexStandingSlots();

            slot.NotifyTurnReady(desk);
            // The slot's OnTurnReady event will fire the NPC's state machine transition.
            // We release the slot AFTER notifying so the NPC can read its data one last time.
            slot.ReleaseSlot();
        }

        public bool Contains(GameObject npc) => IndexOf(npc) >= 0;

        public int GetPosition(GameObject npc)
        {
            int idx = IndexOf(npc);
            return idx >= 0 ? idx + 1 : -1; // 1-based position, -1 if not found
        }

        // ─── Private Helpers ─────────────────────────────────────────────────────────

        private IQueueSlot TryAllocateSeatedSlot()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery as StationQueryService;
            if (stationQuery == null) return null;

            var chair = stationQuery.FindClosestAvailableStation<LobbyChairStation>(transform.position);
            if (chair == null) return null;

            chair.TryReserve();
            return new SeatedQueueSlot(chair);
        }

        private IQueueSlot AllocateStandingSlot()
        {
            // Standing index = number of already-standing entries in the queue
            int standingCount = CountStandingSlots();
            return new StandingQueueSlot(GetOrCreateQueueMarker(), deskWaitPoint, standingCount, queueSpacing);
        }

        private void ReindexStandingSlots()
        {
            int standingIndex = 0;
            foreach (var (_, slot) in m_entries)
            {
                if (slot is StandingQueueSlot)
                {
                    slot.UpdateQueueIndex(standingIndex);
                    standingIndex++;
                }
            }
        }

        private int CountStandingSlots()
        {
            int count = 0;
            foreach (var (_, slot) in m_entries)
                if (slot is StandingQueueSlot) count++;
            return count;
        }

        private int IndexOf(GameObject npc)
        {
            for (int i = 0; i < m_entries.Count; i++)
                if (m_entries[i].npc == npc) return i;
            return -1;
        }

        private Transform GetOrCreateQueueMarker()
        {
            if (queueMarker != null) return queueMarker;

            var go = new GameObject("QueueMarker");
            go.transform.SetParent(transform);
            go.transform.localPosition = -Vector3.forward * queueSpacing;
            queueMarker = go.transform;
            return queueMarker;
        }
    }
}
