using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Economy
{
    public class ProcessSaleTransactionRequest
    {
        public decimal SaleAmount { get; set; }
        public decimal TipAmount { get; set; }
        public TransactionType TransactionType { get; set; }
        public string ItemDescription { get; set; }
        public bool IsSuperDeal { get; set; }
        public bool IsPerfectFit { get; set; }
        public bool HasActiveGraffiti { get; set; }
        public bool IsCardPayment { get; set; }
        /// <summary>Explicit XP award for non-sale transaction types (e.g. EyeExam). Ignored for sale types, which use RecordSuccessfulSale.</summary>
        public int XpAmount { get; set; }
    }

    public class ProcessSaleTransactionResult
    {
        public bool Success { get; set; }
        public decimal TotalCollected { get; set; }
        public decimal NewBalance { get; set; }
        public int NewReputationLevel { get; set; }
        public int CurrentXP { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class ProcessSaleTransactionUseCase
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;

        public ProcessSaleTransactionUseCase(
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null)
        {
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
        }

        public Result<ProcessSaleTransactionResult> Execute(ProcessSaleTransactionRequest request)
        {
            if (request == null)
                return Result<ProcessSaleTransactionResult>.Failure("Request cannot be null.");

            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();

            if (wallet == null || reputation == null)
                return Result<ProcessSaleTransactionResult>.Failure("Wallet or Reputation aggregate not found.");

            decimal totalAmount = request.SaleAmount + request.TipAmount;

            // 1. Credit wallet
            var creditResult = wallet.Credit(totalAmount, request.TransactionType,
                $"{request.ItemDescription} (Tip: ${request.TipAmount:F2})");

            if (creditResult.IsFailure)
                return Result<ProcessSaleTransactionResult>.Failure(creditResult.Error);

            // 2. Award Reputation XP per GDD Section 3.
            // Sale-type transactions use the explicit op; others (EyeExam, 09) use their own XP amount.
            if (request.TransactionType is TransactionType.SaleFrame or TransactionType.SaleLens or TransactionType.SaleAccessory)
                reputation.RecordSuccessfulSale(request.IsSuperDeal, request.IsPerfectFit, request.HasActiveGraffiti);
            else if (request.XpAmount != 0)
                reputation.AddXP(request.XpAmount, $"{request.TransactionType} {request.ItemDescription}");

            // 3. Persist aggregates
            _walletRepository.SaveWallet(wallet);
            _reputationRepository.SaveReputationEngine(reputation);

            // 4. Publish domain events
            foreach (var ev in wallet.DomainEvents) _eventBus?.Publish(ev);
            wallet.ClearDomainEvents();

            foreach (var ev in reputation.DomainEvents) _eventBus?.Publish(ev);
            reputation.ClearDomainEvents();

            // 5. Play acoustic tactile feedback
            if (request.IsCardPayment)
            {
                _audioPort?.PlayCue(SoundCueId.POSBeep);
            }
            else
            {
                _audioPort?.PlayCue(SoundCueId.CashDrawerKaChing);
                _audioPort?.PlayCue(SoundCueId.ReceiptPrint);
            }

            return Result<ProcessSaleTransactionResult>.Success(new ProcessSaleTransactionResult
            {
                Success = true,
                TotalCollected = totalAmount,
                NewBalance = wallet.Balance,
                NewReputationLevel = reputation.CurrentLevel,
                CurrentXP = reputation.CurrentXP
            });
        }
    }
}

