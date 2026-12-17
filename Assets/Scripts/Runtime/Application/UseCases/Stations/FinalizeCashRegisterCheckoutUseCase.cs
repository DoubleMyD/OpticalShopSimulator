using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;

namespace OpticalShop.Application.UseCases.Stations
{
    public class FinalizeCashRegisterCheckoutUseCase
    {
        private readonly ProcessSaleTransactionUseCase _processSaleUseCase;
        private readonly ICustomerRepository _customerRepository;
        private readonly IAudioPort _audioPort;
        private readonly IDomainEventBus _eventBus;
        private readonly IDayCycleRepository _dayCycleRepository;

        public FinalizeCashRegisterCheckoutUseCase(
            ProcessSaleTransactionUseCase processSaleUseCase,
            ICustomerRepository customerRepository,
            IAudioPort audioPort = null,
            IDomainEventBus eventBus = null,
            IDayCycleRepository dayCycleRepository = null)
        {
            _processSaleUseCase = processSaleUseCase;
            _customerRepository = customerRepository;
            _audioPort = audioPort;
            _eventBus = eventBus;
            _dayCycleRepository = dayCycleRepository;
        }

        public Result<ProcessSaleTransactionResult> Execute(
            CashRegisterSession session,
            Guid customerId,
            bool hasActiveGraffiti,
            DayPhase? currentPhase = null)
        {
            if (session == null)
                return Result<ProcessSaleTransactionResult>.Failure("Session cannot be null.");

            var printResult = session.PrintReceipt();
            if (printResult.IsFailure)
                return Result<ProcessSaleTransactionResult>.Failure(printResult.Error);

            var customer = _customerRepository?.GetCustomerById(customerId);
            bool isRepair = session.IsRepairCheckout || (customer?.IsRepairCustomer ?? false);
            bool isSuperDeal = !isRepair && customer?.EvaluatedPriceSensitivity == PriceSensitivityCategory.SuperDeal;
            bool isAcceptedMarkup = !isRepair && customer?.EvaluatedPriceSensitivity == PriceSensitivityCategory.AcceptedMarkup;
            bool isPerfectFit = !isRepair && (customer?.Prescription?.IsPerfectFit ?? false);
            string shortId = customerId.ToString("N").Substring(0, 6);

            var saleRequest = new ProcessSaleTransactionRequest
            {
                SaleAmount = session.CoreServiceAmount,
                TipAmount = session.TipAmount,
                ImpulseAmount = session.ImpulseAmount,
                UltrasonicSurchargeAmount = session.UltrasonicSurcharge,
                IsRepairSale = isRepair,
                RepairTaskType = session.RepairTaskType,
                IsFirstAttemptPerfectRepair = session.IsFirstAttemptPerfectRepair,
                TransactionType = isRepair ? TransactionType.RepairFee : TransactionType.SaleFrame,
                ItemDescription = isRepair ? $"Repair #{shortId}" : $"Glasses sale #{shortId}",
                IsSuperDeal = isSuperDeal,
                IsPerfectFit = isPerfectFit,
                IsAcceptedMarkup = isAcceptedMarkup,
                HasActiveGraffiti = hasActiveGraffiti,
                IsCardPayment = session.Channel == PaymentChannel.ContactlessPOS,
                CurrentPhase = currentPhase ?? _dayCycleRepository?.GetDayCycle()?.CurrentPhase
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
                session.Channel,
                session.CoreServiceAmount,
                session.AncillaryAmount));

            return saleResult;
        }
    }
}
