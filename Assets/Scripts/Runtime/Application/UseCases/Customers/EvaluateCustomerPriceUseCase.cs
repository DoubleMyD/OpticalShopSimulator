using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UseCases.Customers
{
    public class EvaluateCustomerPriceUseCase
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly IPricingRepository _pricingRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly ICatalogProvider _catalogProvider;

        public EvaluateCustomerPriceUseCase(
            ICustomerRepository customerRepository,
            IPricingRepository pricingRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus,
            ICatalogProvider catalogProvider = null)
        {
            _customerRepository = customerRepository;
            _pricingRepository = pricingRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
            _catalogProvider = catalogProvider;
        }

        public Result<PriceSensitivityCategory> Execute(Guid customerId)
        {
            var customer = _customerRepository.GetCustomerById(customerId);
            if (customer == null)
                return Result<PriceSensitivityCategory>.Failure($"Customer '{customerId}' not found.");

            var pricing = _pricingRepository.GetPricingMatrix();
            var reputation = _reputationRepository.GetReputationEngine();

            decimal framePrice = 0m;
            decimal lensPrice = 0m;

            if (!customer.OrderRequest.IsRepair)
            {
                if (!string.IsNullOrEmpty(customer.OrderRequest.FrameItemId))
                    framePrice = pricing?.GetPrice(customer.OrderRequest.FrameItemId) ?? 0m;

                if (!string.IsNullOrEmpty(customer.OrderRequest.LensItemId))
                    lensPrice = pricing?.GetPrice(customer.OrderRequest.LensItemId) ?? 0m;
            }

            // GDD §6: Front Desk BudgetMax gate evaluates Frame + Lens only (impulse accessories excluded).
            var sensitivity = customer.EvaluatePriceAtDesk(framePrice, lensPrice, 0m, _catalogProvider);

            // If over budget, record high price rejection penalty (-5 XP) per GDD Section 3 & 6
            if (sensitivity == PriceSensitivityCategory.OverBudget && reputation != null)
            {
                reputation.RecordPriceRejection();
                _reputationRepository?.SaveReputationEngine(reputation);
                foreach (var ev in reputation.DomainEvents)
                {
                    _eventBus?.Publish(ev);
                }
                reputation.ClearDomainEvents();
            }

            foreach (var ev in customer.DomainEvents)
            {
                _eventBus?.Publish(ev);
            }
            customer.ClearDomainEvents();

            return Result<PriceSensitivityCategory>.Success(sensitivity);
        }
    }
}

