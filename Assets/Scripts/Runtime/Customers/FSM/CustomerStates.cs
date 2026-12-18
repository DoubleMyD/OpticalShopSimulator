using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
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
            patience?.ResumeDecay();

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
                m_fsm.TransitionTo<WaitAtStationState>();
            }
        }
    }

    public class WaitAtStationState : StationCustomerState
    {
        protected override void OnStationBound(StationComponent station)
        {
            bool isRepairBench = station is RepairWorkbenchStation || station.Type == StationType.RepairWorkbench;
            bool isExamChair = station is SnellenTestStation || station.Type == StationType.SnellenTest;

            if (isRepairBench)
            {
                workflow?.SetLifecycleStage(CustomerLifecycleStage.WaitingForRepair);
                patience?.SetPosture(true); // 1.0 u/s seated (never frozen)
            }
            else if (isExamChair)
            {
                workflow?.SetLifecycleStage(CustomerLifecycleStage.AtStation);
                patience?.SetPosture(true); // 1.0 u/s seated (never frozen)
            }
            else
            {
                workflow?.SetLifecycleStage(CustomerLifecycleStage.AtStation);
                patience?.SetPosture(station.WaitPose == StationPose.Sitting);
            }

            patience?.StartDecay();
            visuals?.SetPose(station.WaitPose);
            station.NotifyCustomerArrived(customerObj);
        }

        protected override void OnMinigameStarted()
        {
            SubscribedStation.HandleCustomerRequest(m_fsm.Request);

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
                if (isRepair)
                {
                    workflow?.RouteRepairCustomerToCheckout();
                }
                else
                {
                    patience?.PauseDecay();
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
        private bool m_isMovingToDesk;
        private bool m_notifiedDesk;

        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.AtCheckout);
            patience?.PauseDecay();
            workflow?.ReleaseAssignedStation();

            m_targetDesk = null;
            m_isMovingToDesk = false;
            m_notifiedDesk = false;

            visuals?.SetPose(StationPose.Standing);
            EnsureAgentOnNavMesh();

            if (!TryAcquireAndMoveToDesk())
            {
                visuals?.SetWalking(false);
            }
        }

        public override void Update()
        {
            if (m_targetDesk == null)
            {
                TryAcquireAndMoveToDesk();
                return;
            }

            if (m_isMovingToDesk && navigator != null && navigator.HasReachedDestination())
            {
                m_isMovingToDesk = false;
                visuals?.SetWalking(false);

                if (!m_notifiedDesk)
                {
                    m_notifiedDesk = true;
                    m_targetDesk.NotifyCustomerArrived(customerObj);
                }
            }
        }

        public override void Exit()
        {
            if (m_targetDesk != null)
            {
                m_targetDesk.OnLifecycleChanged -= HandleDeskLifecycleChanged;
                m_targetDesk = null;
            }

            m_isMovingToDesk = false;
            m_notifiedDesk = false;
            base.Exit();
        }

        private void HandleDeskLifecycleChanged(StationLifecycleEventArgs args)
        {
            if (args.Customer != null && args.Customer != customerObj)
                return;

            if (args.NewState == StationLifecycleState.Completed)
            {
                if (args.Success)
                    m_fsm.TransitionTo<ExitSatisfiedState>();
                else
                    m_fsm.TransitionTo<ExitAngryState>();
            }
        }

        private void EnsureAgentOnNavMesh()
        {
            if (customerObj == null || navigator == null)
                return;

            navigator.SetEnabled(true);
            var agent = customerObj.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null && !agent.isOnNavMesh)
            {
                if (UnityEngine.AI.NavMesh.SamplePosition(
                        customerObj.transform.position,
                        out UnityEngine.AI.NavMeshHit hit,
                        2.5f,
                        UnityEngine.AI.NavMesh.AllAreas))
                {
                    navigator.WarpTo(hit.position, customerObj.transform.rotation);
                }
            }
        }

        private bool TryAcquireAndMoveToDesk()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery;
            if (stationQuery == null || customerObj == null || navigator == null)
                return false;

            var desk = stationQuery.FindClosestAvailableStation<Blocks.Gameplay.Stations.CustomerDesk.CustomerDeskStation>(
                customerObj.transform.position);
            if (desk == null || desk.IsDeskBusy)
                return false;

            var agent = customerObj.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent == null || !agent.isOnNavMesh)
                return false;

            Transform approach = desk.GetApproachPoint();
            if (approach == null)
                return false;

            if (!desk.IsOccupiedBy(customerObj) && !desk.TryReserve(customerObj))
                return false;

            m_targetDesk = desk;
            m_targetDesk.OnLifecycleChanged += HandleDeskLifecycleChanged;
            workflow?.SetAssignedStation(desk);
            m_isMovingToDesk = true;
            visuals?.SetWalking(true);
            navigator.MoveTo(approach.position, approach.rotation);
            return true;
        }
    }

    public class ExitSatisfiedState : CustomerState
    {
        public override void Enter()
        {
            workflow?.SetLifecycleStage(CustomerLifecycleStage.DepartingSatisfied);
            workflow?.ReleaseQueueSlot();
            workflow?.ReleaseAllStationReservations();

            var gcr = GameCompositionRoot.Instance;
            if (m_fsm.DomainCustomer == null)
            {
                gcr?.EventBus?.Publish(new CustomerServedDomainEvent(m_fsm.CustomerId, 0m, 0m, false));
            }
            gcr?.CustomerManager?.NotifyCustomerExited(customerObj);

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayHappyReaction();
            }

            var manager = gcr?.CustomerManager;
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

            var gcr = GameCompositionRoot.Instance;
            gcr?.CustomerManager?.NotifyCustomerExited(customerObj);

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayAngryReaction();
            }

            var manager = gcr?.CustomerManager;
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

            var gcr = GameCompositionRoot.Instance;
            gcr?.CustomerManager?.NotifyCustomerExited(customerObj);

            if (visuals != null)
            {
                visuals.SetWalking(true);
            }

            var manager = gcr?.CustomerManager;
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

    /// <summary>
    /// Patience walkout or 540s forced close exit state (GDD §§3, 6, 15).
    /// Applies -15 XP at most once, plays SoundCueId.CustomerWalkout at most once, and notifies CustomerManager.
    /// </summary>
    public class ExitWalkoutState : CustomerState
    {
        public override void Enter()
        {
            base.Enter();
            workflow?.SetLifecycleStage(CustomerLifecycleStage.DepartingWalkout);
            workflow?.ReleaseQueueSlot();
            workflow?.ReleaseAllStationReservations();

            var gcr = GameCompositionRoot.Instance;
            var domainCustomer = m_fsm.DomainCustomer;

            if (domainCustomer != null)
            {
                if (domainCustomer.TryMarkWalkoutPenaltyApplied())
                {
                    var rep = gcr?.ReputationRepository?.GetReputationEngine();
                    if (rep != null)
                    {
                        var phase = gcr.DayCycleRepository?.GetDayCycle()?.CurrentPhase ?? DayPhase.Open;
                        rep.RecordAngryWalkout("Patience depleted", phase);
                        gcr.ReputationRepository.SaveReputationEngine(rep);
                    }
                }
            }
            else if (workflow != null && workflow.TryMarkStandaloneWalkoutPenaltyApplied())
            {
                var rep = gcr?.ReputationRepository?.GetReputationEngine();
                if (rep != null)
                {
                    var phase = gcr.DayCycleRepository?.GetDayCycle()?.CurrentPhase ?? DayPhase.Open;
                    rep.RecordAngryWalkout("Patience depleted", phase);
                    gcr.ReputationRepository.SaveReputationEngine(rep);
                }
            }

            if (m_fsm.TryMarkWalkoutAudioPlayed())
            {
                gcr?.CustomerManager?.PlayCustomerCue(SoundCueId.CustomerWalkout);
            }

            gcr?.CustomerManager?.NotifyCustomerExited(customerObj);

            if (visuals != null)
            {
                visuals.SetWalking(true);
                visuals.PlayAngryReaction();
            }

            var manager = gcr?.CustomerManager;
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
