using System;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// Instance-scoped StationComponent for the Repair Bench (Master GDD §§3, 6, 7.3, 15, 17 D4, 20.5).
    /// Delegates two-strike tolerance, tiered fees ($20/$25/$35), 1st-attempt bullseye bonuses,
    /// T2 Ultrasonic Deep Clean (+$10), and Checkout Register routing to Domain/Application services
    /// with zero direct bench cash/XP payout.
    /// </summary>
    public class RepairWorkbenchStation : InteractableStationComponent
    {
        [Header("Configuration")]
        [SerializeField] private RepairWorkbenchConfig config;

        [Range(1, 2)]
        [SerializeField] private int stationTier = 1;

        [Header("Anchors & Transforms")]
        [SerializeField] private Transform approachPoint;
        [SerializeField] private Transform customerWaitPoint;
        [SerializeField] private Transform workbenchCenter;

        [Header("Testing & Debug")]
        [SerializeField] private bool testModeWithoutCustomer = false;

        private RepairWorkbenchSession m_activeSession;
        private IAudioPort m_audioPortOverride;
        private IRandomProvider m_randomProviderOverride;
        private IShopProgressionRepository m_progressionRepoOverride;
        private ICustomerRepository m_customerRepoOverride;

        public event Action<RepairWorkbenchSession> OnSessionStarted;
        public event Action<DomainRepairSession, CompletedRepairResult> OnRepairCompleted;
        public event Action<DomainRepairSession> OnRepairFailed;
        public event Action OnSessionCancelled;

        public RepairWorkbenchSession ActiveSession => m_activeSession;
        public DomainRepairSession ActiveDomainSession => m_activeSession != null ? m_activeSession.DomainSession : null;
        public bool HasActiveSession => m_activeSession != null && m_activeSession.IsActive;
        public CompletedRepairResult LastCompletedRepairTicket { get; private set; }
        public DomainRepairSession LastCompletedDomainSession { get; private set; }

        public bool HasRepairBenchT2
        {
            get
            {
                var progression = ResolveProgressionRepository()?.GetProgression();
                if (progression != null && progression.HasUpgrade(ShopUpgradeCatalog.RepairBenchT2Id))
                    return true;
                return stationTier >= 2;
            }
        }

        public int EffectiveStationTier => HasRepairBenchT2 ? 2 : 1;
        public int StationTier => EffectiveStationTier;

        public int CurrentRepLevel =>
            GameCompositionRoot.Instance?.ReputationRepository?.GetReputationEngine()?.CurrentLevel ?? 1;

        public bool IsTaskUnlockedAtCurrentLevel(DomainRepairTaskType taskType)
        {
            return CurrentRepLevel >= DomainRepairSession.GetRequiredRepLevel(taskType);
        }

        public void SetAudioPort(IAudioPort audioPort) => m_audioPortOverride = audioPort;
        public void SetRandomProvider(IRandomProvider randomProvider) => m_randomProviderOverride = randomProvider;
        public void SetProgressionRepository(IShopProgressionRepository repo) => m_progressionRepoOverride = repo;
        public void SetCustomerRepository(ICustomerRepository repo) => m_customerRepoOverride = repo;

        public void SetStationTier(int tier)
        {
            stationTier = Mathf.Clamp(tier, 1, 2);
        }

        public override string InteractionPromptText
        {
            get
            {
                if (HasActiveSession)
                    return UiStringKeys.PromptRepairInProgress;

                if (testModeWithoutCustomer || m_currentCustomer != null)
                    return UiStringKeys.PromptRepairStart;

                return UiStringKeys.PromptRepairWaitingForCustomer;
            }
        }

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            var cache = FindAnyObjectByType<DayCycleStateCache>();
            if (cache != null && cache.CurrentPhase != DayPhase.Open)
                return false;

            return !HasActiveSession && (testModeWithoutCustomer || m_currentCustomer != null);
        }

        protected override bool OnCanInteract(GameObject interactor)
        {
            var cache = FindAnyObjectByType<DayCycleStateCache>();
            if (cache != null && cache.CurrentPhase != DayPhase.Open)
                return false;

            return !HasActiveSession && (testModeWithoutCustomer || m_currentCustomer != null);
        }

        protected override void OnInteract(GameObject interactor)
        {
            StartRepairSession();
        }

        public RepairWorkbenchSession StartRepairSession(
            DomainRepairTaskType? forcedTask = null,
            bool includeUltrasonicIfT2 = true,
            TempleArmSide? forcedArmSide = null,
            TempleArmColor? forcedArmColor = null)
        {
            if (HasActiveSession)
            {
                Debug.LogWarning("[RepairWorkbenchStation] A repair session is already in progress.");
                return m_activeSession;
            }

            DomainCustomer domainCustomer = ResolveCurrentDomainCustomer();
            DomainRepairTaskType selectedTask = ResolveTaskType(forcedTask, domainCustomer);
            IRandomProvider rng = ResolveRandomProvider();
            IAudioPort audio = ResolveAudioPort();
            ExecuteRepairMinigameUseCase useCase = ResolveRepairUseCase(audio);
            IDayCycleRepository dayCycleRepo = GameCompositionRoot.Instance?.DayCycleRepository;

            var sessionGo = new GameObject("RepairWorkbenchSession");
            sessionGo.transform.SetParent(transform, worldPositionStays: false);
            var session = sessionGo.AddComponent<RepairWorkbenchSession>();
            session.Initialize(
                selectedTask,
                config,
                HasRepairBenchT2,
                useCase,
                audio,
                rng,
                domainCustomer,
                includeUltrasonicIfT2,
                forcedArmSide,
                forcedArmColor,
                dayCycleRepo);

            BindSessionEvents(session);
            m_activeSession = session;

            session.StartSession();
            FireMinigameStarted();
            OnSessionStarted?.Invoke(session);
            return session;
        }

        public void CancelActiveSession()
        {
            m_activeSession?.CancelSession(immediate: false);
        }

        public void CancelActiveSessionForSafety()
        {
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
                m_activeSession.CancelSession(immediate: true);
                m_activeSession = null;
            }

            if (LifecycleState != StationLifecycleState.Available)
            {
                base.ReleaseStation();
            }
            m_currentCustomer = null;
        }

        public void ResetState()
        {
            CancelActiveSessionForSafety();
            LastCompletedRepairTicket = null;
            LastCompletedDomainSession = null;
        }

        private void HandleRepairFinished(DomainRepairSession domainSession, MinigameOutcome outcome)
        {
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
                m_activeSession = null;
            }

            LastCompletedDomainSession = domainSession;

            if (domainSession != null && domainSession.IsSuccess)
            {
                CompletedRepairResult ticket = domainSession.ToCompletedTicket();
                LastCompletedRepairTicket = ticket;
                SyncCompletedTicketToSceneCustomer(ticket);

                CompleteInteraction(true);
                if (m_currentCustomerFSM != null && !(m_currentCustomerFSM.CurrentState is CheckoutCashRegisterState))
                {
                    m_currentCustomerFSM.RouteRepairCustomerToCheckout();
                }

                if (m_currentCustomer != null)
                {
                    base.ReleaseStation();
                }

                OnRepairCompleted?.Invoke(domainSession, ticket);
            }
            else
            {
                LastCompletedRepairTicket = null;
                CompleteInteraction(false);
                if (m_currentCustomerFSM != null && !(m_currentCustomerFSM.CurrentState is ExitAngryState))
                {
                    m_currentCustomerFSM.CompleteRepairFailure();
                }

                if (m_currentCustomer != null)
                {
                    base.ReleaseStation();
                }

                OnRepairFailed?.Invoke(domainSession);
            }
        }

        private void HandleSessionCancelled()
        {
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
                m_activeSession = null;
            }

            // Voluntary bench exit restores station to Occupied (customer remains waiting) or Available without penalty.
            if (m_currentCustomer != null)
            {
                SetLifecycleState(StationLifecycleState.Occupied, m_currentCustomer);
            }
            else if (LifecycleState != StationLifecycleState.Available)
            {
                base.ReleaseStation();
            }

            OnSessionCancelled?.Invoke();
        }

        private void SyncCompletedTicketToSceneCustomer(CompletedRepairResult ticket)
        {
            if (m_currentCustomerFSM == null || ticket == null)
                return;

            CustomerRequest req = m_currentCustomerFSM.HasRequest
                ? m_currentCustomerFSM.Request
                : CustomerRequest.CreateRepairJob(ticket.TaskType);

            req.Type = RequestType.RepairJob;
            req.RepairTaskType = ticket.TaskType;
            req.HasRepairTaskAssigned = true;
            req.RepairCompleted = true;
            req.IsFirstAttemptPerfectRepair = ticket.IsFirstAttemptBullseye;
            req.HasUltrasonicDeepClean = ticket.HasUltrasonicDeepClean;
            req.RepairBaseFee = (float)ticket.BaseFee;
            req.RepairPerfectTip = (float)ticket.PerfectTip;
            req.RepairUltrasonicSurcharge = (float)ticket.UltrasonicSurcharge;
            req.ExpectedRevenue = (float)ticket.TotalCheckoutSubtotal;
            m_currentCustomerFSM.SetRequest(req);
        }

        private DomainRepairTaskType ResolveTaskType(DomainRepairTaskType? forcedTask, DomainCustomer domainCustomer)
        {
            if (forcedTask.HasValue)
                return forcedTask.Value;

            if (domainCustomer != null && domainCustomer.OrderRequest.IsRepair)
            {
                var task = domainCustomer.OrderRequest.RepairTask;
                return IsTaskUnlockedAtCurrentLevel(task) ? task : DomainRepairTaskType.LooseScrew;
            }

            if (m_currentCustomerFSM != null && m_currentCustomerFSM.HasRequest)
            {
                var req = m_currentCustomerFSM.Request;
                if (req.Type == RequestType.RepairJob && req.HasRepairTaskAssigned)
                {
                    return IsTaskUnlockedAtCurrentLevel(req.RepairTaskType)
                        ? req.RepairTaskType
                        : DomainRepairTaskType.LooseScrew;
                }
            }

            int maxExclusive = CurrentRepLevel >= 2 ? 3 : 2;
            return (DomainRepairTaskType)ResolveRandomProvider().Next(0, maxExclusive);
        }

        private DomainCustomer ResolveCurrentDomainCustomer()
        {
            if (m_currentCustomerFSM == null)
                return null;

            return ResolveCustomerRepository()?.GetCustomerById(m_currentCustomerFSM.CustomerId);
        }

        private IAudioPort ResolveAudioPort() => m_audioPortOverride ?? GameCompositionRoot.Instance?.AudioPort;

        private IRandomProvider ResolveRandomProvider() =>
            m_randomProviderOverride ?? GameCompositionRoot.Instance?.RandomProvider ?? new DefaultRandomProvider();

        private IShopProgressionRepository ResolveProgressionRepository() =>
            m_progressionRepoOverride ?? GameCompositionRoot.Instance?.ShopProgressionRepository;

        private ICustomerRepository ResolveCustomerRepository() =>
            m_customerRepoOverride ?? GameCompositionRoot.Instance?.CustomerRepository;

        private ExecuteRepairMinigameUseCase ResolveRepairUseCase(IAudioPort audio)
        {
            var gcr = GameCompositionRoot.Instance;
            if (m_audioPortOverride != null)
            {
                return new ExecuteRepairMinigameUseCase(
                    gcr?.WalletRepository,
                    gcr?.ReputationRepository,
                    gcr?.EventBus,
                    m_audioPortOverride,
                    gcr?.DayCycleRepository);
            }

            if (gcr?.RepairMinigameUseCase != null)
                return gcr.RepairMinigameUseCase;

            return new ExecuteRepairMinigameUseCase(
                gcr?.WalletRepository,
                gcr?.ReputationRepository,
                gcr?.EventBus,
                audio,
                gcr?.DayCycleRepository);
        }

        private void BindSessionEvents(RepairWorkbenchSession session)
        {
            if (session == null) return;
            session.OnRepairFinished += HandleRepairFinished;
            session.OnSessionCancelled += HandleSessionCancelled;
        }

        private void UnbindSessionEvents(RepairWorkbenchSession session)
        {
            if (session == null) return;
            session.OnRepairFinished -= HandleRepairFinished;
            session.OnSessionCancelled -= HandleSessionCancelled;
        }

        private void OnDestroy()
        {
            GameCompositionRoot.Instance?.StationQuery?.Unregister(this);
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
            }
        }

        #region Customer API Implementation

        public override Transform GetApproachPoint() => approachPoint != null ? approachPoint : transform;
        public override StationPose WaitPose => StationPose.Sitting;
        public override Transform GetWaitMinigamePoint() => customerWaitPoint != null ? customerWaitPoint : transform;
        public override StationPose WaitMinigamePose => StationPose.Sitting;

        public override void NotifyCustomerArrived(GameObject customer)
        {
            base.NotifyCustomerArrived(customer);
        }

        public override void ReleaseStation()
        {
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
                m_activeSession.CancelSession(immediate: true);
                m_activeSession = null;
            }

            base.ReleaseStation();
            m_currentCustomer = null;
        }

        #endregion
    }
}
