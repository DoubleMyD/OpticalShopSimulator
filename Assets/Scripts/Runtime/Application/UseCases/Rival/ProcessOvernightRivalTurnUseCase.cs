using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    public class MorningAttackTurnResult
    {
        public IncomingAttackType? TriggeredAttack { get; }
        public bool GraffitiSpawned => TriggeredAttack == IncomingAttackType.Graffiti;
        public bool PromoterSpawned => TriggeredAttack == IncomingAttackType.SidewalkPromoter;
        public int LastIncomingAttackDay { get; }

        public MorningAttackTurnResult(IncomingAttackType? triggeredAttack, int lastIncomingAttackDay)
        {
            TriggeredAttack = triggeredAttack;
            LastIncomingAttackDay = lastIncomingAttackDay;
        }
    }

    public class OvernightRivalTurnResult
    {
        public float RivalVitalityAfterResolution { get; }
        public float RivalVitalityAfterRecovery => RivalVitalityAfterResolution;
        public bool TargetMet { get; }
        public float VitalityDelta { get; }
        public bool GraffitiSpawned { get; }
        public bool PromoterSpawned { get; }
        public bool BouncerSpawned => PromoterSpawned;
        public int LastIncomingAttackDay { get; }

        public OvernightRivalTurnResult(
            float rivalVitalityAfterResolution,
            bool targetMet,
            float vitalityDelta,
            bool graffitiSpawned,
            bool promoterSpawned,
            int lastIncomingAttackDay)
        {
            RivalVitalityAfterResolution = rivalVitalityAfterResolution;
            TargetMet = targetMet;
            VitalityDelta = vitalityDelta;
            GraffitiSpawned = graffitiSpawned;
            PromoterSpawned = promoterSpawned;
            LastIncomingAttackDay = lastIncomingAttackDay;
        }
    }

    /// <summary>
    /// Orchestrates Daily Rival Resolution at Bed (after Night sabotage) and Morning Incoming Attacks
    /// per Master GDD Sections 8, 9, 11, 17 (D15), and 20.6.
    /// </summary>
    public class ProcessOvernightRivalTurnUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IRandomProvider _randomProvider;
        private readonly IDomainEventBus _eventBus;
        private readonly ICatalogProvider _catalogProvider;

        public ProcessOvernightRivalTurnUseCase(
            IRivalShopRepository rivalRepository,
            IRandomProvider randomProvider,
            IDomainEventBus eventBus,
            ICatalogProvider catalogProvider = null)
        {
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _randomProvider = randomProvider ?? throw new ArgumentNullException(nameof(randomProvider));
            _eventBus = eventBus;
            _catalogProvider = catalogProvider;
        }

        /// <summary>
        /// Runs Daily Rival Resolution at the Office Bed using snapshotted Reputation level and
        /// actual spawned optical/repair counts to compute catalog-derived R_target.
        /// </summary>
        public Result<DailyRivalResolutionResult> ResolveEndOfDay(
            decimal coreServiceRevenue,
            int snapshottedRepLevel,
            int actualOpticalCount,
            int actualRepairCount,
            bool resetDailyTransientFlags = true)
        {
            decimal target = EconomicBalanceModel.CalculateTargetGrossRevenue(
                snapshottedRepLevel,
                actualOpticalCount,
                actualRepairCount,
                _catalogProvider);

            return ResolveEndOfDay(coreServiceRevenue, target, resetDailyTransientFlags);
        }

        /// <summary>
        /// Runs Daily Rival Resolution at the Office Bed against an explicit R_target value.
        /// </summary>
        public Result<DailyRivalResolutionResult> ResolveEndOfDay(
            decimal coreServiceRevenue,
            decimal targetGrossRevenue,
            bool resetDailyTransientFlags = true)
        {
            var rival = _rivalRepository.GetRivalShop();
            if (rival == null)
                return Result.Failure<DailyRivalResolutionResult>("Rival shop aggregate not found.");

            var resolution = rival.ResolveDailyPerformance(coreServiceRevenue, targetGrossRevenue);
            if (resetDailyTransientFlags)
            {
                rival.ResetDailyTransientState();
            }

            _rivalRepository.SaveRivalShop(rival);
            _eventBus?.PublishAll(rival.DomainEvents);
            rival.ClearDomainEvents();

            return Result.Success(resolution);
        }

        /// <summary>
        /// Runs the Morning incoming attack probability check (Day 1 protected, 2-day cooldown,
        /// Vitality &gt; 25%, single 40% roll, Thriving 60/40 Graffiti/Promoter, Struggling 100% Graffiti).
        /// </summary>
        public Result<MorningAttackTurnResult> ProcessMorningTurn(int currentDay)
        {
            var rival = _rivalRepository.GetRivalShop();
            if (rival == null)
                return Result.Failure<MorningAttackTurnResult>("Rival shop aggregate not found.");

            IncomingAttackType? triggered = rival.TryRollMorningIncomingAttack(currentDay, _randomProvider);

            _rivalRepository.SaveRivalShop(rival);
            _eventBus?.PublishAll(rival.DomainEvents);
            rival.ClearDomainEvents();

            return Result.Success(new MorningAttackTurnResult(triggered, rival.LastIncomingAttackDay));
        }

        /// <summary>
        /// Combined Bed-to-Morning transition: resolves daily R_target pressure/recovery,
        /// resets daily transient sabotage flags, and rolls Morning incoming attacks for nextMorningDay.
        /// </summary>
        public Result<OvernightRivalTurnResult> Execute(
            decimal coreServiceRevenue,
            int snapshottedRepLevel,
            int actualOpticalCount,
            int actualRepairCount,
            int nextMorningDay)
        {
            decimal target = EconomicBalanceModel.CalculateTargetGrossRevenue(
                snapshottedRepLevel,
                actualOpticalCount,
                actualRepairCount,
                _catalogProvider);

            return Execute(coreServiceRevenue, target, nextMorningDay);
        }

        public Result<OvernightRivalTurnResult> Execute(
            decimal coreServiceRevenue,
            decimal targetGrossRevenue,
            int nextMorningDay)
        {
            var rival = _rivalRepository.GetRivalShop();
            if (rival == null)
                return Result.Failure<OvernightRivalTurnResult>("Rival shop aggregate not found.");

            var resolution = rival.ResolveDailyPerformance(coreServiceRevenue, targetGrossRevenue);
            rival.ResetDailyTransientState();
            IncomingAttackType? triggered = rival.TryRollMorningIncomingAttack(nextMorningDay, _randomProvider);

            _rivalRepository.SaveRivalShop(rival);
            _eventBus?.PublishAll(rival.DomainEvents);
            rival.ClearDomainEvents();

            return Result.Success(new OvernightRivalTurnResult(
                rival.Vitality,
                resolution.TargetMet,
                resolution.VitalityDelta,
                triggered == IncomingAttackType.Graffiti,
                triggered == IncomingAttackType.SidewalkPromoter,
                rival.LastIncomingAttackDay));
        }

        /// <summary>
        /// Legacy no-argument helper preserved for compatibility. Treats daily target as unmet
        /// and evaluates Morning turn as Day 2.
        /// </summary>
        public Result<OvernightRivalTurnResult> Execute()
        {
            return Execute(0m, decimal.MaxValue, RivalShop.EARLIEST_INCOMING_ATTACK_DAY);
        }
    }
}
