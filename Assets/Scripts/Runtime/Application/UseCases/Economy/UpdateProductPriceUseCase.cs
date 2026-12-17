using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Economy
{
    public class UpdateProductPriceUseCase
    {
        private readonly IPricingRepository _pricingRepository;
        private readonly IDomainEventBus _eventBus;

        public UpdateProductPriceUseCase(IPricingRepository pricingRepository, IDomainEventBus eventBus = null)
        {
            _pricingRepository = pricingRepository;
            _eventBus = eventBus;
        }

        public Result Execute(string productId, decimal newPrice)
        {
            var pricingMatrix = _pricingRepository.GetPricingMatrix();
            if (pricingMatrix == null)
                return Result.Failure("Pricing matrix instance not found.");

            var result = pricingMatrix.SetPrice(productId, newPrice);
            if (result.IsFailure)
                return result;

            _pricingRepository.SavePricingMatrix(pricingMatrix);

            foreach (var ev in pricingMatrix.DomainEvents)
            {
                _eventBus?.Publish(ev);
            }
            pricingMatrix.ClearDomainEvents();

            return Result.Success();
        }

        public Result ExecutePreset(string productId, PricePreset preset)
        {
            var pricingMatrix = _pricingRepository.GetPricingMatrix();
            if (pricingMatrix == null)
                return Result.Failure("Pricing matrix instance not found.");

            var result = pricingMatrix.ApplyPreset(productId, preset);
            if (result.IsFailure)
                return result;

            _pricingRepository.SavePricingMatrix(pricingMatrix);

            foreach (var ev in pricingMatrix.DomainEvents)
            {
                _eventBus?.Publish(ev);
            }
            pricingMatrix.ClearDomainEvents();

            return Result.Success();
        }
    }
}

