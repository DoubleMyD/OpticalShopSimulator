using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Economy
{
    public class EconomicStatusDTO
    {
        public decimal WalletBalance { get; set; }
        public decimal OutstandingCreditDebt { get; set; }
        public bool IsBankrupt { get; set; }
        public int CurrentLevel { get; set; }
        public int PendingLevel { get; set; }
        public bool HasPendingLevelUp { get; set; }
        public string LevelTitle { get; set; }
        public int CurrentXP { get; set; }
        public int XPForNextLevel { get; set; }
        public float NormalizedXPProgress { get; set; }
        public decimal TargetGrossRevenue { get; set; }
        public decimal TargetNetRevenue { get; set; }
        public int TargetDailyTraffic { get; set; }
    }

    public class GetEconomicStatusUseCase
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly ICatalogProvider _catalogProvider;

        public GetEconomicStatusUseCase(
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            ICatalogProvider catalogProvider = null)
        {
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _catalogProvider = catalogProvider;
        }

        public EconomicStatusDTO Execute()
        {
            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();

            var levelInfo = reputation.CurrentLevelInfo;
            decimal targetGross = EconomicBalanceModel.CalculateTargetGrossRevenue(reputation.CurrentLevel, _catalogProvider);

            return new EconomicStatusDTO
            {
                WalletBalance = wallet.Balance,
                OutstandingCreditDebt = wallet.OutstandingCreditDebt,
                IsBankrupt = wallet.IsBankrupt,
                CurrentLevel = reputation.CurrentLevel,
                PendingLevel = reputation.PendingLevel,
                HasPendingLevelUp = reputation.HasPendingLevelUp,
                LevelTitle = levelInfo.Title,
                CurrentXP = reputation.CurrentXP,
                XPForNextLevel = reputation.XPForNextLevel,
                NormalizedXPProgress = reputation.NormalizedLevelProgress,
                TargetGrossRevenue = targetGross,
                TargetNetRevenue = levelInfo.DailyNetTarget,
                TargetDailyTraffic = levelInfo.TargetDailyTraffic
            };
        }
    }
}

