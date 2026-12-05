using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations;

namespace OpticalShop.Application.UseCases.Stations
{
    public class FinalizeCashRegisterCheckoutUseCase
    {
        private readonly ProcessSaleTransactionUseCase _processSaleUseCase;
        private readonly ICustomerRepository _customerRepository;
        private readonly IAudioPort _audioPort;
        private readonly IDomainEventBus _eventBus;

        public FinalizeCashRegisterCheckoutUseCase(
            ProcessSaleTransactionUseCase processSaleUseCase,
            ICustomerRepository customerRepository,
            IAudioPort audioPort = null,
            IDomainEventBus eventBus = null)
        {
            _processSaleUseCase = processSaleUseCase;
            _customerRepository = customerRepository;
            _audioPort = audioPort;
            _eventBus = eventBus;
        }

        public Result<ProcessSaleTransactionResult> Execute(
            CashRegisterSession session,
            Guid customerId,
            bool hasActiveGraffiti)
        {
            if (session == null)
                return Result<ProcessSaleTransactionResult>.Failure("Session cannot be null.");

            var printResult = session.PrintReceipt();
            if (printResult.IsFailure)
                return Result<ProcessSaleTransactionResult>.Failure(printResult.Error);

            var customer = _customerRepository.GetCustomerById(customerId);
            bool isSuperDeal = customer?.EvaluatedPriceSensitivity == PriceSensitivityCategory.SuperDeal;
            bool isPerfectFit = customer?.Prescription?.IsPerfectFit ?? false;

            var saleRequest = new ProcessSaleTransactionRequest
            {
                SaleAmount = session.TotalSaleAmount,
                TipAmount = session.TipAmount,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = $"Glasses sale #{customerId.ToString().Substring(0, 6)}",
                IsSuperDeal = isSuperDeal,
                IsPerfectFit = isPerfectFit,
                HasActiveGraffiti = hasActiveGraffiti,
                IsCardPayment = session.Channel == PaymentChannel.ContactlessPOS
            };

            var saleResult = _processSaleUseCase.Execute(saleRequest);
            if (saleResult.IsFailure)
                return saleResult;

            // Transition customer to ExitSatisfied
            customer?.TransitionTo(CustomerStateId.ExitSatisfied);

            _eventBus?.Publish(new SaleCompletedDomainEvent(
                customerId,
                session.TotalSaleAmount,
                session.TipAmount,
                saleResult.Value.TotalCollected,
                session.Channel));

            return saleResult;
        }
    }
}
