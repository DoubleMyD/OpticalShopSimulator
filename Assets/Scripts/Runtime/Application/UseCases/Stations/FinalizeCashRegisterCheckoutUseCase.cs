using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Rival;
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
        private readonly IInventoryService _inventoryService;
        private readonly DismissBouncerUseCase _dismissBouncerUseCase;

        public FinalizeCashRegisterCheckoutUseCase(
            ProcessSaleTransactionUseCase processSaleUseCase,
            ICustomerRepository customerRepository,
            IAudioPort audioPort = null,
            IDomainEventBus eventBus = null,
            IDayCycleRepository dayCycleRepository = null,
            IInventoryService inventoryService = null,
            DismissBouncerUseCase dismissBouncerUseCase = null)
        {
            _processSaleUseCase = processSaleUseCase;
            _customerRepository = customerRepository;
            _audioPort = audioPort;
            _eventBus = eventBus;
            _dayCycleRepository = dayCycleRepository;
            _inventoryService = inventoryService;
            _dismissBouncerUseCase = dismissBouncerUseCase;
        }

        public Result<ProcessSaleTransactionResult> Execute(
            CashRegisterSession session,
            Guid customerId,
            bool hasActiveGraffiti,
            DayPhase? currentPhase = null,
            bool suppressSaleCompletionAudio = false)
        {
            if (session == null)
                return Result<ProcessSaleTransactionResult>.Failure("Session cannot be null.");

            var printResult = session.PrintReceipt();
            if (printResult.IsFailure)
                return Result<ProcessSaleTransactionResult>.Failure(printResult.Error);

            var customer = _customerRepository?.GetCustomerById(customerId);
            bool isRepair = session.IsRepairCheckout || (customer?.IsRepairCustomer ?? false);
            bool isSuperDeal = !isRepair && ((customer?.EvaluatedPriceSensitivity == PriceSensitivityCategory.SuperDeal) || session.IsSuperDealOptical);
            bool isAcceptedMarkup = !isRepair && ((customer?.EvaluatedPriceSensitivity == PriceSensitivityCategory.AcceptedMarkup) || session.IsAcceptedMarkupOptical);
            bool isPerfectFit = !isRepair && ((customer?.Prescription != null ? customer.Prescription.IsPerfectFit : session.IsPerfectFitOptical) && !session.IsSloppyFitOptical);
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
                SuppressCompletionAudio = suppressSaleCompletionAudio,
                CurrentPhase = currentPhase ?? _dayCycleRepository?.GetDayCycle()?.CurrentPhase
            };

            var saleResult = _processSaleUseCase.Execute(saleRequest);
            if (saleResult.IsFailure)
                return saleResult;

            // Deduct impulse rack slot stock once on checkout finalization (GDD §7.4)
            if (!string.IsNullOrEmpty(session.ImpulseItemId) && !session.IsImpulseStockDeducted && _inventoryService != null)
            {
                _inventoryService.TryConsumeImpulseAccessory(session.ImpulseItemId);
                session.MarkImpulseStockDeducted();
            }

            // GDD §8: 3 Super Deal checkouts dismiss an active Sidewalk Promoter
            if (isSuperDeal && _dismissBouncerUseCase != null)
            {
                _dismissBouncerUseCase.RecordSuperDealCheckout();
            }

            if (suppressSaleCompletionAudio && session.Channel == PaymentChannel.Cash)
            {
                _audioPort?.PlayCue(SoundCueId.ReceiptPrint);
            }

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
