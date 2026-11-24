using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Economy
{
    public class EconomicStatusDTO
    {
        public decimal WalletBalance { get; set; }
        public bool IsBankrupt { get; set; }
        public int CurrentLevel { get; set; }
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

        public GetEconomicStatusUseCase(IWalletRepository walletRepository, IReputationRepository reputationRepository)
        {
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
        }

        public EconomicStatusDTO Execute()
        {
            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();

            var levelInfo = reputation.CurrentLevelInfo;
            decimal targetGross = EconomicBalanceModel.CalculateTargetGrossRevenue(reputation.CurrentLevel);

            return new EconomicStatusDTO
            {
                WalletBalance = wallet.Balance,
                IsBankrupt = wallet.IsBankrupt,
                CurrentLevel = reputation.CurrentLevel,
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

