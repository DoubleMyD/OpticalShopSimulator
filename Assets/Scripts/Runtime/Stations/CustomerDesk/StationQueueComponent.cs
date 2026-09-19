using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>
    /// Component responsible for managing customer queue data and line spatial positioning calculations.
    /// Can be attached to customer stations (such as CustomerDeskStation).
    /// </summary>
    public class StationQueueComponent : MonoBehaviour
    {
        [Header("Queue Positioning")]
        [SerializeField] private Transform queueMarker;
        [SerializeField] private float queueSpacing = 1.5f;
        [SerializeField] private Transform deskWaitPoint;

        private readonly Queue<GameObject> m_npcQueue = new();

        /// <summary>Event raised when desk availability changes or queue shifts for waiting NPCs.</summary>
        public event System.Action<GameObject> OnDeskAvailableForQueuedNPC;

        public int QueueCount => m_npcQueue.Count;

        /// <summary>Returns queue members in order (for editor debugging only).</summary>
        public System.Collections.Generic.IEnumerable<GameObject> QueuedNPCs => m_npcQueue;

        public int EnqueueNPC(GameObject npcObj)
        {
            if (npcObj != null)
            {
                m_npcQueue.Enqueue(npcObj);
            }
            return m_npcQueue.Count;
        }

        public GameObject TryDequeueNext()
        {
            while (m_npcQueue.Count > 0)
            {
                var next = m_npcQueue.Dequeue();
                if (next != null && next.activeInHierarchy)
                {
                    return next;
                }
            }
            return null;
        }

        public void RemoveFromQueue(GameObject npcObj)
        {
            if (npcObj == null || m_npcQueue.Count == 0) return;

            int originalCount = m_npcQueue.Count;
            var filtered = m_npcQueue.Where(x => x != npcObj).ToList();
            m_npcQueue.Clear();
            foreach (var x in filtered)
            {
                m_npcQueue.Enqueue(x);
            }

            if (m_npcQueue.Count < originalCount)
            {
                ShiftQueue();
            }
        }

        public int GetQueuePosition(GameObject npcObj)
        {
            if (npcObj == null) return -1;

            int pos = 1;
            foreach (var npc in m_npcQueue)
            {
                if (npc == npcObj) return pos;
                pos++;
            }
            return -1;
        }

        public bool IsNPCInQueue(GameObject npcObj)
        {
            return npcObj != null && m_npcQueue.Contains(npcObj);
        }

        public void ClearQueue()
        {
            m_npcQueue.Clear();
        }

        public void ShiftQueue()
        {
            OnDeskAvailableForQueuedNPC?.Invoke(null);
        }

        public void NotifyDeskAvailable(GameObject npc)
        {
            OnDeskAvailableForQueuedNPC?.Invoke(npc);
        }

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

        public Transform GetDeskWaitPoint(Transform fallbackTransform = null)
        {
            if (deskWaitPoint != null) return deskWaitPoint;
            return fallbackTransform != null ? fallbackTransform : transform;
        }

        public void SetDeskWaitPoint(Transform waitPoint)
        {
            deskWaitPoint = waitPoint;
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

        public Vector3 ComputeNextQueuePosition()
        {
            return ComputeQueuePositionForIndex(Mathf.Max(0, m_npcQueue.Count - 1));
        }

        private Vector3 CalculateLineDirection(Vector3 startPos)
        {
            Vector3 waitPointPos = GetDeskWaitPoint().position;
            Vector3 queueDir = startPos - waitPointPos;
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

        private bool IsPositionWalkable(Vector3 position)
        {
            return NavMesh.SamplePosition(position, out _, 0.5f, NavMesh.AllAreas);
        }
    }
}
