using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Customers;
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
            bool isRepair = SubscribedStation?.Type == StationType.RepairWorkbench
                         || (m_fsm != null && m_fsm.HasRequest && m_fsm.Request.Type == RequestType.RepairJob);

            if (wasSuccessful)
            {
                patience?.PauseDecay();
                if (isRepair)
                {
                    workflow?.RouteRepairCustomerToCheckout();
                }
                else
                {
                    patience?.ResetPatience();
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                }
            }
            else
            {
                if (isRepair)
                    workflow?.CompleteRepairFailure();
                else
                    m_fsm.TransitionTo<ExitAngryState>();
            }
        }
    }

    /// <summary>
    /// Customer waiting at the Checkout Counter / Cash Register after completing optical or repair service (GDD §§6, 7.3, 7.4).
    /// Patience decay stops at Checkout; arrival notifies CustomerDeskStation when reaching desk approach point.
    /// </summary>
    public class CheckoutCashRegisterState : CustomerState
    {
        private Blocks.Gameplay.Stations.CustomerDesk.CustomerDeskStation m_targetDesk;
        private bool m_notifiedDesk;

        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.AtCheckout);
            patience?.PauseDecay();
            workflow?.ReleaseAssignedStation();

            m_targetDesk = null;
            m_notifiedDesk = false;

            var stationQuery = GameCompositionRoot.Instance?.StationQuery;
            if (stationQuery != null && customerObj != null && navigator != null)
            {
                var desk = stationQuery.FindClosestAvailableStation<Blocks.Gameplay.Stations.CustomerDesk.CustomerDeskStation>(
                    customerObj.transform.position);
                var agent = customerObj.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (desk != null && agent != null && agent.isOnNavMesh)
                {
                    m_targetDesk = desk;
                    Transform approach = desk.GetApproachPoint();
                    if (approach != null)
                    {
                        visuals?.SetWalking(true);
                        navigator.MoveTo(approach.position, approach.rotation);
                        return;
                    }
                }
            }

            visuals?.SetWalking(false);
        }

        public override void Update()
        {
            if (navigator != null && navigator.HasReachedDestination())
            {
                visuals?.SetWalking(false);
                if (m_targetDesk != null && !m_notifiedDesk && !m_targetDesk.IsDeskBusy)
                {
                    m_notifiedDesk = true;
                    m_targetDesk.NotifyCustomerArrived(customerObj);
                }
            }
        }

        public override void Exit()
        {
            m_targetDesk = null;
            m_notifiedDesk = false;
            base.Exit();
        }
    }

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.DepartingSatisfied);
            workflow?.ReleaseAllStationReservations();

            // 14: served event (wayfinder 14 D1). Payment data is clean-side (test-scene-only);
            // legacy happy-exit publishes zero totals.
            GameCompositionRoot.Instance?.EventBus?.Publish(
                new CustomerServedDomainEvent(m_fsm.CustomerId, 0m, 0m, false));

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayHappyReaction();
            }

            // 10: spawn orchestrator via composition root (wayfinder 07/08 pattern)
            var manager = GameCompositionRoot.Instance?.CustomerManager;
            Transform despawn = manager != null ? manager.DespawnPoint : null;
            if (despawn != null)
            {
                navigator?.MoveTo(despawn.position);
            }
        }

        public override void Update()
        {
            if (navigator != null && !navigator.HasReachedDestination()) return;

            var manager = GameCompositionRoot.Instance?.CustomerManager;
            if (manager != null) manager.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }

    public class ExitAngryState : CustomerState
    {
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

            // 14: XP penalty stays with the cause sites only (wayfinder 14 D5) — patience
            // depletion charges −15 in CustomerWorkflowController.HandlePatienceDepleted,
            // failed repair −5 in CompleteStationInteraction. No penalty here: angry exit
            // also covers non-penalty paths (queue rejection, failed desk reserve), and a
            // state-side charge would double-charge the walkout path.

            // 10: spawn orchestrator via composition root (wayfinder 07/08 pattern)
            var manager = GameCompositionRoot.Instance?.CustomerManager;
            Transform despawn = manager != null ? manager.DespawnPoint : null;
            if (despawn != null)
            {
                navigator?.MoveTo(despawn.position);
            }
        }

        public override void Update()
        {
            if (navigator != null && !navigator.HasReachedDestination()) return;

            var manager = GameCompositionRoot.Instance?.CustomerManager;
            if (manager != null) manager.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }

    public class ExitNeutralState : CustomerState
    {
        public override void Enter()
        {
            base.Enter();
            workflow?.SetLifecycleStage(CustomerLifecycleStage.DepartingNeutral);
            workflow?.ReleaseQueueSlot();
            workflow?.ReleaseAllStationReservations();
            patience?.PauseDecay();

            if (visuals != null)
            {
                visuals.SetWalking(true);
            }

            var manager = GameCompositionRoot.Instance?.CustomerManager;
            Transform despawn = manager != null ? manager.DespawnPoint : null;
            if (despawn != null)
            {
                navigator?.MoveTo(despawn.position);
            }
        }

        public override void Update()
        {
            if (navigator != null && !navigator.HasReachedDestination()) return;

            var manager = GameCompositionRoot.Instance?.CustomerManager;
            if (manager != null) manager.ReturnToPool(customerObj);
            else GameObject.Destroy(customerObj);
        }
    }
}
