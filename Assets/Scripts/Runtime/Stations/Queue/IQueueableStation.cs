using Blocks.Gameplay.Stations.Queue;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Implemented by stations that have an associated <see cref="CustomerQueue"/>.
    /// Consumers call <see cref="JoinQueue"/> to allocate a slot and begin waiting.
    /// All queue internals (slot management, shifting, dispatch) are handled by
    /// <see cref="CustomerQueue"/>; callers do not manipulate the queue directly.
    /// </summary>
    public interface IQueueableStation
    {
        /// <summary>
        /// Request a slot in this station's queue.
        /// Returns the allocated <see cref="IQueueSlot"/> to the caller so they can
        /// subscribe to <see cref="IQueueSlot.OnTurnReady"/> and navigate to the wait position.
        /// </summary>
        IQueueSlot JoinQueue(UnityEngine.GameObject npc);

        /// <summary>Remove an NPC from the queue (e.g., they left angry).</summary>
        void LeaveQueue(UnityEngine.GameObject npc);

        /// <summary>The underlying queue, for optional inspection (e.g., position display).</summary>
        CustomerQueue Queue { get; }
    }
}