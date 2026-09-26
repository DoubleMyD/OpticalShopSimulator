using System;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations.LobbyChair;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Queue
{
    /// <summary>
    /// A queue slot backed by a <see cref="LobbyChairStation"/> that was reserved at runtime.
    /// The NPC navigates to the chair's sit-point and sits while waiting.
    /// When <see cref="NotifyTurnReady"/> is called, the NPC gets up and walks to the desk.
    ///
    /// On <see cref="ReleaseSlot"/>, the chair is freed so another NPC can use it.
    /// </summary>
    public sealed class SeatedQueueSlot : IQueueSlot
    {
        public event Action<StationComponent> OnTurnReady;

        private readonly LobbyChairStation m_chair;

        public SeatedQueueSlot(LobbyChairStation chair)
        {
            m_chair = chair;
        }

        /// <summary>Returns the chair's approach/sit point.</summary>
        public Vector3 GetWaitPosition()
            => m_chair != null ? m_chair.GetApproachPoint().position : Vector3.zero;

        public StationPose GetWaitPose() => StationPose.Sitting;

        public void NotifyTurnReady(StationComponent desk)
        {
            OnTurnReady?.Invoke(desk);
        }

        /// <summary>
        /// Seated slots ignore index changes — the physical chair position never shifts.
        /// </summary>
        public void UpdateQueueIndex(int newIndex) { }

        public void ReleaseSlot()
        {
            OnTurnReady = null;
            m_chair?.ReleaseStation();
        }

        /// <summary>Exposes the underlying chair so the NPC can call NotifyCustomerArrived.</summary>
        public LobbyChairStation Chair => m_chair;
    }
}
