using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Application.UseCases.Economy
{
    public class ProcessSaleTransactionRequest
    {
        public decimal SaleAmount { get; set; }
        public decimal TipAmount { get; set; }
        public decimal ImpulseAmount { get; set; }
        public decimal UltrasonicSurchargeAmount { get; set; }
        public TransactionType TransactionType { get; set; }
        public string ItemDescription { get; set; }
        public bool IsSuperDeal { get; set; }
        public bool IsPerfectFit { get; set; }
        public bool IsAcceptedMarkup { get; set; }
        public bool IsRepairSale { get; set; }
        public RepairTaskType RepairTaskType { get; set; }
        public bool IsFirstAttemptPerfectRepair { get; set; }
        public bool HasActiveGraffiti { get; set; }
        public bool IsCardPayment { get; set; }
        public bool SuppressCompletionAudio { get; set; }
        public DayPhase? CurrentPhase { get; set; }
        /// <summary>Explicit XP award for non-sale transaction types (e.g. EyeExam). Ignored for sale/repair types.</summary>
        public int XpAmount { get; set; }
    }

    public class ProcessSaleTransactionResult
    {
        public bool Success { get; set; }
        public decimal TotalCollected { get; set; }
        public decimal CoreServiceRevenue { get; set; }
        public decimal AncillaryRevenue { get; set; }
        public decimal NewBalance { get; set; }
        public decimal OutstandingCreditDebt { get; set; }
        public int NewReputationLevel { get; set; }
        public int PendingReputationLevel { get; set; }
        public int CurrentXP { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class ProcessSaleTransactionUseCase
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IShopProgressionRepository _progressionRepository;

        public ProcessSaleTransactionUseCase(
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null,
            IDayCycleRepository dayCycleRepository = null,
            IShopProgressionRepository progressionRepository = null)
        {
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
            _dayCycleRepository = dayCycleRepository;
            _progressionRepository = progressionRepository;
        }

        public Result<ProcessSaleTransactionResult> Execute(ProcessSaleTransactionRequest request)
        {
            if (request == null)
                return Result<ProcessSaleTransactionResult>.Failure("Request cannot be null.");

            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();

            if (wallet == null || reputation == null)
                return Result<ProcessSaleTransactionResult>.Failure("Wallet or Reputation aggregate not found.");

            // GDD §3 & §6: Accepted Markup disables cash tips while preserving +15 XP technical Perfect Fit reward.
            decimal coreAmount = Math.Max(0m, request.SaleAmount);
            decimal impulseAmount = Math.Max(0m, request.ImpulseAmount);
            decimal ultrasonicAmount = Math.Max(0m, request.UltrasonicSurchargeAmount);
            decimal effectiveTip = request.IsAcceptedMarkup ? 0m : Math.Max(0m, request.TipAmount);

            decimal totalAmount = coreAmount + impulseAmount + ultrasonicAmount + effectiveTip;
            decimal coreRevenue = EconomicBalanceModel.IsCoreServiceTransaction(request.TransactionType)
                ? coreAmount
                : 0m;
            decimal ancillaryRevenue = impulseAmount + ultrasonicAmount + effectiveTip;

            // 1. Credit wallet by distinct revenue line so Core Service Revenue excludes tips, impulse, and Ultrasonic.
            if (coreAmount > 0m || (impulseAmount == 0m && ultrasonicAmount == 0m && effectiveTip == 0m))
            {
                var coreCredit = wallet.Credit(coreAmount, request.TransactionType, request.ItemDescription ?? "Service sale");
                if (coreCredit.IsFailure)
                    return Result<ProcessSaleTransactionResult>.Failure(coreCredit.Error);
            }

            if (impulseAmount > 0m)
            {
                var impulseCredit = wallet.Credit(impulseAmount, TransactionType.SaleAccessory, $"{request.ItemDescription} (Impulse)");
                if (impulseCredit.IsFailure)
                    return Result<ProcessSaleTransactionResult>.Failure(impulseCredit.Error);
            }

            if (ultrasonicAmount > 0m)
            {
                var ultrasonicCredit = wallet.Credit(ultrasonicAmount, TransactionType.UltrasonicSurcharge, $"{request.ItemDescription} (Ultrasonic Deep Clean)");
                if (ultrasonicCredit.IsFailure)
                    return Result<ProcessSaleTransactionResult>.Failure(ultrasonicCredit.Error);
            }

            if (effectiveTip > 0m)
            {
                var tipCredit = wallet.Credit(effectiveTip, TransactionType.TipPerfectFit, $"{request.ItemDescription} (Tip)");
                if (tipCredit.IsFailure)
                    return Result<ProcessSaleTransactionResult>.Failure(tipCredit.Error);
            }

            // 2. Award Reputation XP per GDD Section 3 (deferring level-ups during Open Shop Phase).
            DayPhase phase = request.CurrentPhase ?? _dayCycleRepository?.GetDayCycle()?.CurrentPhase ?? DayPhase.Night;
            if (request.IsRepairSale || request.TransactionType == TransactionType.RepairFee)
            {
                reputation.RecordRepairJob(
                    request.RepairTaskType,
                    success: true,
                    isFirstAttemptPerfect: request.IsFirstAttemptPerfectRepair,
                    hadGraffitiActive: request.HasActiveGraffiti,
                    currentPhase: phase);
            }
            else if (request.TransactionType is TransactionType.SaleFrame or TransactionType.SaleLens or TransactionType.SaleAccessory)
            {
                reputation.RecordSuccessfulSale(request.IsSuperDeal, request.IsPerfectFit, request.HasActiveGraffiti, phase);

                if (request.IsPerfectFit && !request.IsRepairSale && _progressionRepository != null)
                {
                    var progression = _progressionRepository.GetProgression();
                    if (progression != null)
                    {
                        progression.IncrementPerfectFitCount();
                        _progressionRepository.SaveProgression(progression);
                    }
                }
            }
            else if (request.XpAmount != 0)
            {
                reputation.AddXP(request.XpAmount, $"{request.TransactionType} {request.ItemDescription}", phase);
            }

            // 3. Persist aggregates
            _walletRepository.SaveWallet(wallet);
            _reputationRepository.SaveReputationEngine(reputation);

            // 4. Publish domain events
            foreach (var ev in wallet.DomainEvents) _eventBus?.Publish(ev);
            wallet.ClearDomainEvents();

            foreach (var ev in reputation.DomainEvents) _eventBus?.Publish(ev);
            reputation.ClearDomainEvents();

            // 5. Play acoustic tactile feedback
            if (!request.SuppressCompletionAudio)
            {
                if (request.IsCardPayment)
                {
                    _audioPort?.PlayCue(SoundCueId.POSBeep);
                }
                else
                {
                    _audioPort?.PlayCue(SoundCueId.CashDrawerKaChing);
                    _audioPort?.PlayCue(SoundCueId.ReceiptPrint);
                }
            }

            return Result<ProcessSaleTransactionResult>.Success(new ProcessSaleTransactionResult
            {
                Success = true,
                TotalCollected = totalAmount,
                CoreServiceRevenue = coreRevenue,
                AncillaryRevenue = ancillaryRevenue,
                NewBalance = wallet.Balance,
                OutstandingCreditDebt = wallet.OutstandingCreditDebt,
                NewReputationLevel = reputation.CurrentLevel,
                PendingReputationLevel = reputation.PendingLevel,
                CurrentXP = reputation.CurrentXP
            });
        }
    }
}
