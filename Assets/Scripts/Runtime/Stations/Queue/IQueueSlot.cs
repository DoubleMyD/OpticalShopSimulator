using System;
using Blocks.Gameplay.Customers.Animations;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Queue
{
    /// <summary>
    /// Represents a single position in a logical customer queue.
    /// A slot is a pure C# object allocated at runtime — it is NOT a MonoBehaviour and does
    /// not live in the scene. Implementations determine the physical wait position and pose
    /// (standing line spot vs. seated lobby chair).
    ///
    /// When the desk becomes free and this slot is first in line, the queue calls
    /// <see cref="NotifyTurnReady"/>. The NPC that owns this slot listens to
    /// <see cref="OnTurnReady"/> and self-transitions — the desk never touches the AI.
    /// </summary>
    public interface IQueueSlot
    {
        /// <summary>Where the NPC should navigate while waiting in this slot.</summary>
        Vector3 GetWaitPosition();

        /// <summary>Pose the NPC should adopt while occupying this slot.</summary>
        StationPose GetWaitPose();

        /// <summary>
        /// Fired by <see cref="CustomerQueue"/> when this slot moves to the front and the
        /// desk is free. The argument is the desk the NPC should walk to next.
        /// </summary>
        event Action<StationComponent> OnTurnReady;

        /// <summary>Called by the queue to promote this slot to the front.</summary>
        void NotifyTurnReady(StationComponent desk);

        /// <summary>
        /// Called when the NPC's position in the queue changes (someone ahead left).
        /// Allows the slot to recalculate its physical wait position.
        /// </summary>
        void UpdateQueueIndex(int newIndex);

        /// <summary>Called when the NPC leaves the queue (angry, or dispatched).</summary>
        void ReleaseSlot();
    }
}
