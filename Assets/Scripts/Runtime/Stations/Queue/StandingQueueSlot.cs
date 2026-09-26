using System;
using Blocks.Gameplay.Customers.Animations;
using UnityEngine;
using UnityEngine.AI;

namespace Blocks.Gameplay.Stations.Queue
{
    /// <summary>
    /// A queue slot for a customer standing in a physical line behind the desk.
    /// Position is computed at allocation time and recalculated via <see cref="UpdateQueueIndex"/>
    /// whenever someone ahead leaves the queue. Uses NavMesh sampling to ensure the spot is walkable.
    /// </summary>
    public sealed class StandingQueueSlot : IQueueSlot
    {
        public event Action<StationComponent> OnTurnReady;

        private readonly Transform m_queueOrigin;   // The queue marker Transform (start of the line)
        private readonly Transform m_deskWaitPoint; // Used to calculate direction the line extends away from
        private readonly float m_spacing;
        private int m_queueIndex;
        private Vector3 m_cachedPosition;

        /// <param name="queueOrigin">Transform at the head of the standing queue (directly behind the desk).</param>
        /// <param name="deskWaitPoint">The spot the customer stands at when being served. Used to orient line direction.</param>
        /// <param name="queueIndex">0-based position in the standing line (0 = closest to desk).</param>
        /// <param name="spacing">Distance between each standing slot.</param>
        public StandingQueueSlot(Transform queueOrigin, Transform deskWaitPoint, int queueIndex, float spacing)
        {
            m_queueOrigin = queueOrigin;
            m_deskWaitPoint = deskWaitPoint;
            m_spacing = spacing;
            m_queueIndex = queueIndex;
            m_cachedPosition = ComputePosition(queueIndex);
        }

        public Vector3 GetWaitPosition() => m_cachedPosition;
        public StationPose GetWaitPose() => StationPose.Standing;

        public void UpdateQueueIndex(int newIndex)
        {
            m_queueIndex = newIndex;
            m_cachedPosition = ComputePosition(newIndex);
        }

        public void NotifyTurnReady(StationComponent desk)
        {
            OnTurnReady?.Invoke(desk);
        }

        public void ReleaseSlot()
        {
            OnTurnReady = null;
        }

        // ─── Spatial Calculation ────────────────────────────────────────────────────

        private Vector3 ComputePosition(int index)
        {
            if (m_queueOrigin == null) return Vector3.zero;

            Vector3 startPos = m_queueOrigin.position;
            if (index <= 0) return startPos;

            Vector3 lineDir = CalculateLineDirection(startPos);
            Vector3 pos = startPos;
            for (int i = 1; i <= index; i++)
                pos = FindWalkablePosition(pos, lineDir);

            return pos;
        }

        private Vector3 CalculateLineDirection(Vector3 startPos)
        {
            if (m_deskWaitPoint == null) return -m_queueOrigin.forward;

            Vector3 dir = startPos - m_deskWaitPoint.position;
            dir.y = 0f;
            return dir.sqrMagnitude < 0.001f ? -m_queueOrigin.forward : dir.normalized;
        }

        private Vector3 FindWalkablePosition(Vector3 current, Vector3 dir)
        {
            Vector3 straight = current + dir * m_spacing;
            if (IsWalkable(straight)) return straight;

            Vector3 right = Quaternion.Euler(0, 90, 0) * dir;
            Vector3 toRight = current + right * m_spacing;
            if (IsWalkable(toRight)) return toRight;

            Vector3 toLeft = current - right * m_spacing;
            if (IsWalkable(toLeft)) return toLeft;

            return straight; // Fallback: use straight-line position even if not ideal
        }

        private static bool IsWalkable(Vector3 position)
            => NavMesh.SamplePosition(position, out _, 0.5f, NavMesh.AllAreas);
    }
}
