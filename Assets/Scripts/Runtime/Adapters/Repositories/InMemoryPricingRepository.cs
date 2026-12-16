using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryPricingRepository : IPricingRepository
    {
        private PricingMatrix _pricingMatrix;

        public InMemoryPricingRepository(PricingMatrix initial = null, ICatalogProvider catalogProvider = null)
        {
            _pricingMatrix = initial ?? new PricingMatrix(catalogProvider);
        }

        public PricingMatrix GetPricingMatrix() => _pricingMatrix;

        public void SavePricingMatrix(PricingMatrix pricingMatrix)
        {
            _pricingMatrix = pricingMatrix;
        }
    }
}
