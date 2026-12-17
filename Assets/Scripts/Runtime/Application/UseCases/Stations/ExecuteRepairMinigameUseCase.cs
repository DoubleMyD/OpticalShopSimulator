using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Application.UseCases.Stations
{
    public class ExecuteRepairMinigameUseCase
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;
        private readonly IDayCycleRepository _dayCycleRepository;

        public ExecuteRepairMinigameUseCase(
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null,
            IDayCycleRepository dayCycleRepository = null)
        {
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
            _dayCycleRepository = dayCycleRepository;
        }

        public Result<MinigameOutcome> Execute(
            RepairBenchSession session,
            float normalizedInput,
            Customer customer = null,
            bool routeToCheckout = true,
            DayPhase? currentPhase = null)
        {
            if (session == null)
                return Result<MinigameOutcome>.Failure("Session cannot be null.");

            var outcome = session.AttemptTask(normalizedInput);
            return FinalizeOutcome(session, outcome, customer, routeToCheckout, currentPhase);
        }

        public Result<MinigameOutcome> ExecuteBentFrame(
            RepairBenchSession session,
            float needleAngleDegrees,
            Customer customer = null,
            bool routeToCheckout = true,
            DayPhase? currentPhase = null)
        {
            if (session == null)
                return Result<MinigameOutcome>.Failure("Session cannot be null.");

            var outcome = session.AttemptBentFrame(needleAngleDegrees);
            return FinalizeOutcome(session, outcome, customer, routeToCheckout, currentPhase);
        }

        public Result<MinigameOutcome> ExecuteBrokenArm(
            RepairBenchSession session,
            TempleArmSide selectedSide,
            TempleArmColor selectedColor,
            Customer customer = null,
            bool routeToCheckout = true,
            DayPhase? currentPhase = null)
        {
            if (session == null)
                return Result<MinigameOutcome>.Failure("Session cannot be null.");

            var outcome = session.AttemptBrokenArm(selectedSide, selectedColor);
            return FinalizeOutcome(session, outcome, customer, routeToCheckout, currentPhase);
        }

        private Result<MinigameOutcome> FinalizeOutcome(
            RepairBenchSession session,
            MinigameOutcome outcome,
            Customer customer,
            bool routeToCheckout,
            DayPhase? currentPhase)
        {
            if (session.IsActive)
            {
                if (session.LastAttemptWasFirstStrikeSlip)
                {
                    _audioPort?.PlayCue(SoundCueId.RepairSlip);
                }
                return Result<MinigameOutcome>.Success(outcome);
            }

            DayPhase phase = currentPhase ?? _dayCycleRepository?.GetDayCycle()?.CurrentPhase ?? DayPhase.Night;
            var reputation = _reputationRepository?.GetReputationEngine();

            if (session.IsFailed)
            {
                _audioPort?.PlayCue(SoundCueId.RepairSlip);

                if (reputation != null)
                {
                    reputation.RecordRepairJob(
                        session.TaskType,
                        success: false,
                        isFirstAttemptPerfect: false,
                        hadGraffitiActive: false,
                        currentPhase: phase);
                    _reputationRepository.SaveReputationEngine(reputation);
                    PublishReputationEvents(reputation);
                }

                customer?.ExitFailedRepair("Failed repair (2nd strike)");
                return Result<MinigameOutcome>.Success(outcome);
            }

            if (session.IsSuccess)
            {
                _audioPort?.PlayCue(SoundCueId.RepairComplete);

                if (routeToCheckout)
                {
                    // Payment, Ultrasonic surcharge, impulse roll, graffiti -5 XP, and repair XP finalize at Cash Register checkout.
                    customer?.RecordCompletedRepair(session);
                    return Result<MinigameOutcome>.Success(outcome);
                }

                if (reputation != null)
                {
                    reputation.RecordRepairJob(
                        session.TaskType,
                        success: true,
                        isFirstAttemptPerfect: session.IsPerfectRepair,
                        hadGraffitiActive: false,
                        currentPhase: phase);
                    _reputationRepository.SaveReputationEngine(reputation);
                    PublishReputationEvents(reputation);
                }

                var wallet = _walletRepository?.GetWallet();
                if (wallet != null)
                {
                    if (session.BaseFeeEarned > 0m)
                        wallet.Credit(session.BaseFeeEarned, TransactionType.RepairFee, $"Repair fee ({session.TaskType})");
                    if (session.UltrasonicSurchargeEarned > 0m)
                        wallet.Credit(session.UltrasonicSurchargeEarned, TransactionType.UltrasonicSurcharge, "Ultrasonic Deep Clean surcharge");
                    if (session.PerfectTipEarned > 0m)
                        wallet.Credit(session.PerfectTipEarned, TransactionType.TipPerfectFit, "1st-attempt Perfect Repair tip");

                    _walletRepository.SaveWallet(wallet);
                    PublishWalletEvents(wallet);
                }
            }

            return Result<MinigameOutcome>.Success(outcome);
        }

        private void PublishReputationEvents(ReputationEngine reputation)
        {
            foreach (var ev in reputation.DomainEvents)
                _eventBus?.Publish(ev);
            reputation.ClearDomainEvents();
        }

        private void PublishWalletEvents(Wallet wallet)
        {
            foreach (var ev in wallet.DomainEvents)
                _eventBus?.Publish(ev);
            wallet.ClearDomainEvents();
        }
    }
}
