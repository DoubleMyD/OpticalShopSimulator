using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryShopProgressionRepository : IShopProgressionRepository
    {
        private ShopProgressionState _progression = new ShopProgressionState();

        public ShopProgressionState GetProgression() => _progression;

        public void SaveProgression(ShopProgressionState state)
        {
            if (state != null)
            {
                _progression = state;
            }
        }
    }
}
