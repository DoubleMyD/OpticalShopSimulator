using Blocks.Gameplay.Customers.Animations;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LobbyChair
{
    /// <summary>
    /// StationComponent for lobby chairs and waiting benches placed in the optical boutique (GDD Section 5 & 6).
    /// Provides waiting nodes that reduce customer patience decay rate to standard 1.0x (seated)
    /// compared to 2.0x (standing in queue/aisle).
    /// </summary>
    public class LobbyChairStation : StationComponent
    {
        [Header("Chair Transforms")]
        [Tooltip("Transform anchor where the customer sits.")]
        [SerializeField] private Transform sitPoint;

        public override Transform GetApproachPoint() => sitPoint != null ? sitPoint : transform;
        public override StationPose WaitPose => StationPose.Sitting;
        public override Transform GetWaitMinigamePoint() => sitPoint != null ? sitPoint : transform;
        public override StationPose WaitMinigamePose => StationPose.Sitting;



        public override void NotifyCustomerArrived(GameObject customer)
        {
            base.NotifyCustomerArrived(customer);
            Debug.Log($"[LobbyChairStation] Customer '{customer.name}' sat down in chair.");
        }

    }
}
