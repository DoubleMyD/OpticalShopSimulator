using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;

namespace OpticalShop.Application.UseCases.Customers
{
    public class TransitionCustomerStateUseCase
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly IDomainEventBus _eventBus;

        public TransitionCustomerStateUseCase(ICustomerRepository customerRepository, IDomainEventBus eventBus)
        {
            _customerRepository = customerRepository;
            _eventBus = eventBus;
        }

        public Result Execute(Guid customerId, CustomerStateId nextState)
        {
            var customer = _customerRepository.GetCustomerById(customerId);
            if (customer == null)
                return Result.Failure($"Customer '{customerId}' not found.");

            var result = customer.TransitionTo(nextState);
            if (result.IsFailure)
                return result;

            foreach (var ev in customer.DomainEvents)
            {
                _eventBus?.Publish(ev);
            }
            customer.ClearDomainEvents();

            return Result.Success();
        }
    }
}

