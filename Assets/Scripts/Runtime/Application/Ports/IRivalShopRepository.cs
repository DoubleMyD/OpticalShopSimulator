using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.Ports
{
    public interface IRivalShopRepository
    {
        RivalShop GetRivalShop();
        void SaveRivalShop(RivalShop rivalShop);
    }
}
