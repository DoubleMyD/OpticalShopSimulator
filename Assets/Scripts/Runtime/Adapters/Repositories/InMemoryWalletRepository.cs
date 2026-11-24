using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryWalletRepository : IWalletRepository
    {
        private Wallet _wallet;

        public InMemoryWalletRepository(Wallet initial = null)
        {
            _wallet = initial ?? new Wallet(150.00m);
        }

        public Wallet GetWallet() => _wallet;

        public void SaveWallet(Wallet wallet)
        {
            _wallet = wallet;
        }
    }
}
