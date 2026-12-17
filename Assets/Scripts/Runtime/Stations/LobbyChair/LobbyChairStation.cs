using Blocks.Gameplay.Customers.Animations;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LobbyChair
{
    /// <summary>
    /// StationComponent for lobby chairs and waiting seats in the optical boutique (Master GDD §§6, 20.8).
    /// Seated customers decay at 1.0 u/s instead of their standing archetype base rate.
    /// Registers/unregisters on OnEnable/OnDisable so Lounge (+2) and Luxury Sofa (+2) seating expansions
    /// update StationQueryService immediately when activated.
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

        private void OnEnable()
        {
            GameCompositionRoot.Instance?.StationQuery?.Register(this);
        }

        private void OnDisable()
        {
            if (LifecycleState != StationLifecycleState.Available)
            {
                ReleaseStation();
            }
            GameCompositionRoot.Instance?.StationQuery?.Unregister(this);
        }

        public override void NotifyCustomerArrived(GameObject customer)
        {
            base.NotifyCustomerArrived(customer);
        }
    }
}
