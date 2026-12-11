using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public class SpawnState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.Spawned);
            visuals?.SetWalking(false);
            patience?.PauseDecay();

            if (m_fsm.AssignedStation != null)
                m_fsm.TransitionTo<NavigateToStationState>();
            else
                m_fsm.TransitionTo<ExitAngryState>();
        }
    }

    public class NavigateToStationState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.NavigatingToStation);
            visuals?.SetWalking(true);
            patience?.PauseDecay();

            if (m_fsm.AssignedStation != null)
            {
                Transform approachPoint = m_fsm.AssignedStation.GetApproachPoint();
                navigator?.MoveTo(approachPoint.position, approachPoint.rotation);
            }
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        public override void Update()
        {
            if (navigator != null && navigator.HasReachedDestination())
            {
                visuals?.SetWalking(false);
                patience?.ResumeDecay();
                m_fsm.TransitionTo<WaitAtStationState>();
            }
        }
    }

    public class WaitAtStationState : StationCustomerState
    {
        protected override void OnStationBound(StationComponent station)
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.AtStation);
            patience?.StartDecay();
            visuals?.SetPose(station.WaitPose);

            bool isSeated = station.WaitPose == StationPose.Sitting;
            patience?.SetPosture(isSeated);

            station.NotifyCustomerArrived(customerObj);
        }

        protected override void OnMinigameStarted()
        {
            SubscribedStation.HandleCustomerRequest(m_fsm.Request);
            patience?.PauseDecay();

            switch (SubscribedStation.Type)
            {
                case StationType.SnellenTest:
                    m_fsm.TransitionTo<SnellenTestMinigameState>();
                    break;
                default:
                    m_fsm.TransitionTo<RepairWorkbenchMinigameState>();
                    break;
            }
        }

        protected override void OnInteractionFinished(bool wasSuccessful)
        {
            if (wasSuccessful)
            {
                patience?.PauseDecay();
                patience?.ResetPatience();
                m_fsm.TransitionTo<ExitSatisfiedState>();
            }
            else
            {
                m_fsm.TransitionTo<ExitAngryState>();
            }
        }
    }

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.DepartingSatisfied);
            workflow?.ReleaseAllStationReservations();

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayHappyReaction();
            }

            // 10: spawn orchestrator via composition root (wayfinder 07/08 pattern)
            var manager = GameCompositionRoot.Instance?.CustomerManager as CustomerManager;
            Transform despawn = manager != null ? manager.DespawnPoint : null;
            if (despawn != null)
            {
                navigator?.MoveTo(despawn.position);
            }
        }

        public override void Update()
        {
            if (navigator != null && !navigator.HasReachedDestination()) return;

            var manager = GameCompositionRoot.Instance?.CustomerManager as CustomerManager;
            if (manager != null) manager.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }

    public class ExitAngryState : CustomerState
    {
        private const float ANGRY_EXIT_XP_PENALTY = -15f; // GDD Section 3 & 6 (-15 XP on angry walkout)

        public override void Enter()
        {
            base.Enter();
            workflow?.SetLifecycleStage(CustomerLifecycleStage.DepartingAngry);
            workflow?.ReleaseQueueSlot();
            workflow?.ReleaseAllStationReservations();

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayAngryReaction();
            }

            // 09: angry walkout via clean reputation engine (RecordAngryWalkout op)
            GameCompositionRoot.Instance?.ReputationRepository.GetReputationEngine()
                .RecordAngryWalkout("ExitAngryState");

            // 10: spawn orchestrator via composition root (wayfinder 07/08 pattern)
            var manager = GameCompositionRoot.Instance?.CustomerManager as CustomerManager;
            Transform despawn = manager != null ? manager.DespawnPoint : null;
            if (despawn != null)
            {
                navigator?.MoveTo(despawn.position);
            }
        }

        public override void Update()
        {
            if (navigator != null && !navigator.HasReachedDestination()) return;

            var manager = GameCompositionRoot.Instance?.CustomerManager as CustomerManager;
            if (manager != null) manager.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }
}
