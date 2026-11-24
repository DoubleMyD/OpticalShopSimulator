using OpticalShop.Application.Ports;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryRivalShopRepository : IRivalShopRepository
    {
        private RivalShop _rivalShop;

        public InMemoryRivalShopRepository(RivalShop initial = null)
        {
            _rivalShop = initial ?? new RivalShop();
        }

        public RivalShop GetRivalShop() => _rivalShop;

        public void SaveRivalShop(RivalShop rivalShop)
        {
            _rivalShop = rivalShop;
        }
    }
}
