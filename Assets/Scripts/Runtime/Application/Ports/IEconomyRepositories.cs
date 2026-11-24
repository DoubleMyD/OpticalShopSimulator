using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.Ports
{
    public interface IWalletRepository
    {
        Wallet GetWallet();
        void SaveWallet(Wallet wallet);
    }

    public interface IPricingRepository
    {
        PricingMatrix GetPricingMatrix();
        void SavePricingMatrix(PricingMatrix pricingMatrix);
    }

    public interface IReputationRepository
    {
        ReputationEngine GetReputationEngine();
        void SaveReputationEngine(ReputationEngine reputationEngine);
    }
}

