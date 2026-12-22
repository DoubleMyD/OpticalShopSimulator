using System;
using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.Placement;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>
    /// Instance-scoped Desk &amp; Checkout coordinator (Master GDD §§3, 6, 7.1 D16, 7.4, 10, 15, 20.9).
    /// Replaces legacy 1.5x Frame+Lens multipliers and Bowl autocomplete with Pre-Service Price Gate evaluation,
    /// CashRegisterSession, FinalizeCashRegisterCheckoutUseCase, POS 2s Tick(dt), Impulse Rack deduction, and Smart Register.
    /// </summary>
    public class DeskTransactionManager : MonoBehaviour
    {
        [Header("Testing")]
        [SerializeField] private bool allowFreePlacementForTesting = false;

        private const string ASSEMBLED_GLASSES_ID = "glasses_assembled";

        private BowlComponent m_bowl;
        private readonly CustomerRequestFilter m_requestFilter = new();
        private CustomerRequest m_activeRequestData;

        private bool m_hasActiveRequest;
        private bool m_checkoutReadyFired;

        // Injectable overrides for PlayMode / unit testing
        private IAudioPort m_audioPortOverride;
        private IRandomProvider m_randomProviderOverride;
        private IInventoryService m_inventoryServiceOverride;
        private IShopProgressionRepository m_progressionRepoOverride;
        private ICustomerRepository m_customerRepoOverride;
        private IPricingRepository m_pricingRepoOverride;
        private ICatalogProvider m_catalogProviderOverride;
        private IWalletRepository m_walletRepoOverride;
        private IReputationRepository m_reputationRepoOverride;
        private IRivalShopRepository m_rivalRepoOverride;
        private IDayCycleRepository m_dayCycleRepoOverride;
        private IDomainEventBus m_eventBusOverride;
        private FinalizeCashRegisterCheckoutUseCase m_checkoutUseCaseOverride;
        private EvaluateCustomerPriceUseCase m_evaluatePriceUseCaseOverride;

        public bool HasActiveRequest => m_hasActiveRequest;
        public CustomerRequest ActiveRequest => m_activeRequestData;
        public Guid ActiveCustomerId { get; private set; }
        public CashRegisterSession ActiveCheckoutSession { get; private set; }
        public bool HasActiveCheckoutSession => ActiveCheckoutSession != null && ActiveCheckoutSession.IsActive;
        public bool IsCheckoutViewOpen { get; private set; }
        public bool IsDeliveryTrayReadyForCheckout { get; private set; }

        public PriceSensitivityCategory? LastEvaluatedPriceSensitivity { get; private set; }
        public ProcessSaleTransactionResult LastCheckoutResult { get; private set; }
        public CashRegisterSession LastCompletedCheckoutSession { get; private set; }

        public bool HasSmartRegister =>
            ResolveProgressionRepository()?.GetProgression()?.HasUpgrade(ShopUpgradeCatalog.SmartRegisterId) ?? false;

        public bool HasOrderTablet =>
            ResolveProgressionRepository()?.GetProgression()?.HasUpgrade(ShopUpgradeCatalog.OrderTabletId) ?? false;

        public event Action<CustomerRequest> OnRequestActiveChanged;
        public event Action OnCheckoutReady;
        public event Action<PriceSensitivityCategory> OnFrontDeskPriceEvaluated;
        public event Action<CashRegisterSession> OnCheckoutSessionStarted;
        public event Action<CashRegisterSession> OnCheckoutSessionUpdated;
        public event Action<bool> OnCheckoutViewVisibilityChanged;
        public event Action<ProcessSaleTransactionResult, CashRegisterSession> OnCheckoutCompleted;
        public event Action OnCheckoutCancelled;

        public void SetAudioPort(IAudioPort audioPort) => m_audioPortOverride = audioPort;
        public void SetRandomProvider(IRandomProvider randomProvider) => m_randomProviderOverride = randomProvider;
        public void SetInventoryService(IInventoryService inventoryService) => m_inventoryServiceOverride = inventoryService;
        public void SetProgressionRepository(IShopProgressionRepository repo) => m_progressionRepoOverride = repo;
        public void SetCustomerRepository(ICustomerRepository repo) => m_customerRepoOverride = repo;
        public void SetPricingRepository(IPricingRepository repo) => m_pricingRepoOverride = repo;
        public void SetCatalogProvider(ICatalogProvider catalogProvider) => m_catalogProviderOverride = catalogProvider;
        public void SetWalletRepository(IWalletRepository repo) => m_walletRepoOverride = repo;
        public void SetReputationRepository(IReputationRepository repo) => m_reputationRepoOverride = repo;
        public void SetRivalRepository(IRivalShopRepository repo) => m_rivalRepoOverride = repo;
        public void SetDayCycleRepository(IDayCycleRepository repo) => m_dayCycleRepoOverride = repo;
        public void SetEventBus(IDomainEventBus eventBus) => m_eventBusOverride = eventBus;
        public void SetCheckoutUseCase(FinalizeCashRegisterCheckoutUseCase useCase) => m_checkoutUseCaseOverride = useCase;
        public void SetEvaluatePriceUseCase(EvaluateCustomerPriceUseCase useCase) => m_evaluatePriceUseCaseOverride = useCase;

        public void Initialize(BowlComponent bowl)
        {
            if (m_bowl != null)
            {
                m_bowl.OnItemCollectionChanged -= HandleItemChanged;
            }

            m_bowl = bowl;
            if (m_bowl != null)
            {
                m_bowl.OnItemCollectionChanged += HandleItemChanged;
                if (m_bowl.Receptacle != null)
                {
                    if (allowFreePlacementForTesting)
                        m_bowl.Receptacle.SetFilter(new OpenPlacementFilter());
                    else
                        m_bowl.Receptacle.SetFilter(m_requestFilter);
                }
            }
        }

        private void OnDestroy()
        {
            if (m_bowl != null)
            {
                m_bowl.OnItemCollectionChanged -= HandleItemChanged;
            }
        }

        private void Update()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr != null && gcr.IsPaused)
                return;

            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Explicit simulation tick driving contactless POS 2s completion without WaitForSeconds coroutines.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!HasActiveCheckoutSession || deltaTime <= 0f)
                return;

            if (ActiveCheckoutSession.Channel == PaymentChannel.ContactlessPOS && ActiveCheckoutSession.IsPosProcessing)
            {
                bool approvedThisTick = ActiveCheckoutSession.TickPosApproval(deltaTime);
                OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
                if (approvedThisTick)
                {
                    FinalizeCheckout();
                }
            }
        }

        public void SetActiveRequest(CustomerRequest request, Guid? customerId = null)
        {
            m_activeRequestData = request;
            m_hasActiveRequest = !request.IsEmpty;
            ActiveCustomerId = customerId ?? ActiveCustomerId;
            m_checkoutReadyFired = false;
            IsDeliveryTrayReadyForCheckout = false;
            OnRequestActiveChanged?.Invoke(m_activeRequestData);

            if (m_bowl != null && m_bowl.Receptacle != null && !allowFreePlacementForTesting)
            {
                m_requestFilter.SetActiveRequest(request);
                m_bowl.Receptacle.SetFilter(m_requestFilter);
            }

            if (m_bowl != null)
            {
                SyncFilterWithExistingBowlItems();
            }

            CheckDeliveryTrayReady();
        }

        public void ClearRequest()
        {
            m_hasActiveRequest = false;
            m_activeRequestData = default;
            ActiveCustomerId = Guid.Empty;
            m_checkoutReadyFired = false;
            IsDeliveryTrayReadyForCheckout = false;
            LastEvaluatedPriceSensitivity = null;
            m_requestFilter.ClearRequest();
            OnRequestActiveChanged?.Invoke(m_activeRequestData);
        }

        public void ResetState()
        {
            CancelActiveCheckoutForSafety();
            ClearRequest();
            LastCheckoutResult = null;
            LastCompletedCheckoutSession = null;
        }

        /// <summary>
        /// Executes the Front Desk Pre-Service Price Sensitivity Gate (GDD §§3, 6).
        /// Locks the price sensitivity category before exam/cut; repair jobs bypass the gate.
        /// </summary>
        public Result<PriceSensitivityCategory> EvaluateFrontDeskOrder(
            CustomerStateMachine fsm,
            DomainCustomer domainCustomer = null)
        {
            if (fsm != null && fsm.HasRequest)
            {
                m_activeRequestData = fsm.Request;
                m_hasActiveRequest = true;
                ActiveCustomerId = fsm.CustomerId;
            }

            if (m_activeRequestData.Type == RequestType.RepairJob || (domainCustomer != null && domainCustomer.IsRepairCustomer))
            {
                LastEvaluatedPriceSensitivity = PriceSensitivityCategory.FairPrice;
                OnFrontDeskPriceEvaluated?.Invoke(PriceSensitivityCategory.FairPrice);
                return Result<PriceSensitivityCategory>.Success(PriceSensitivityCategory.FairPrice);
            }

            DomainCustomer resolvedCustomer = ResolveOrCreateDomainCustomer(fsm, domainCustomer);
            if (resolvedCustomer == null)
                return Result<PriceSensitivityCategory>.Failure("No optical customer available for Front Desk price gate.");

            ActiveCustomerId = resolvedCustomer.Id;
            var evaluateUseCase = ResolveEvaluatePriceUseCase();
            if (evaluateUseCase == null)
                return Result<PriceSensitivityCategory>.Failure("EvaluateCustomerPriceUseCase is unavailable.");

            var result = evaluateUseCase.Execute(resolvedCustomer.Id);
            if (result.IsFailure)
                return result;

            LastEvaluatedPriceSensitivity = result.Value;

            // Mirror patience adjustment onto the scene CustomerPatience component if present
            if (fsm?.Patience != null)
            {
                if (result.Value == PriceSensitivityCategory.SuperDeal)
                    fsm.Patience.ModifyPatience(15f);
                else if (result.Value == PriceSensitivityCategory.AcceptedMarkup)
                    fsm.Patience.ModifyPatience(-15f);
            }

            OnFrontDeskPriceEvaluated?.Invoke(result.Value);
            return result;
        }

        public Result<CashRegisterSession> BeginOpticalCheckout(
            DomainCustomer domainCustomer,
            CustomerRequest request,
            GlassesItemData? glassesData = null,
            ImpulseOverrideMode? impulseOverride = null,
            ForcedPaymentMethod? forcedPayment = null)
        {
            if (HasActiveCheckoutSession)
                return Result<CashRegisterSession>.Success(ActiveCheckoutSession);

            if (domainCustomer == null && ActiveCustomerId != Guid.Empty)
            {
                domainCustomer = ResolveCustomerRepository()?.GetCustomerById(ActiveCustomerId);
            }

            string frameId = !string.IsNullOrEmpty(glassesData?.FrameItemId)
                ? glassesData.Value.FrameItemId
                : (!string.IsNullOrEmpty(request.FrameItemId) ? request.FrameItemId : domainCustomer?.OrderRequest.FrameItemId);
            string lensId = !string.IsNullOrEmpty(glassesData?.LensItemId)
                ? glassesData.Value.LensItemId
                : (!string.IsNullOrEmpty(request.LensItemId) ? request.LensItemId : domainCustomer?.OrderRequest.LensItemId);

            if (string.IsNullOrEmpty(frameId) || string.IsNullOrEmpty(lensId))
                return Result<CashRegisterSession>.Failure("Frame and lens SKUs are required to start optical checkout.");

            var pricing = ResolvePricingRepository()?.GetPricingMatrix();
            var catalog = ResolveCatalogProvider();

            decimal pSug = 0m;
            decimal pWholesale = 0m;
            if (TryGetCatalogItem(frameId, catalog, out var frameItem))
            {
                pSug += frameItem.SuggestedRetail;
                pWholesale += frameItem.BaseCost;
            }
            if (TryGetCatalogItem(lensId, catalog, out var lensItem))
            {
                pSug += lensItem.SuggestedRetail;
                pWholesale += lensItem.BaseCost;
            }

            decimal configuredPrice = pricing != null
                ? pricing.GetPrice(frameId) + pricing.GetPrice(lensId)
                : (glassesData.HasValue && glassesData.Value.CalculatedRetailPrice > 0f
                    ? (decimal)glassesData.Value.CalculatedRetailPrice
                    : pSug);

            if (domainCustomer != null && domainCustomer.OrderRequest.ForceFairPrice)
            {
                configuredPrice = pSug;
            }

            bool isSloppyFit = (domainCustomer?.Prescription?.IsSloppyFit ?? false)
                            || (glassesData?.IsSloppyFit ?? false)
                            || request.IsSloppyFit;
            bool isPerfectFit = !isSloppyFit && ((domainCustomer?.Prescription?.IsPerfectFit ?? false)
                                               || (glassesData?.IsPerfectFit ?? false)
                                               || request.IsPerfectFit);

            PriceSensitivityCategory sensitivity = domainCustomer?.EvaluatedPriceSensitivity
                                                 ?? LastEvaluatedPriceSensitivity
                                                 ?? (configuredPrice <= 0.90m * pSug
                                                     ? PriceSensitivityCategory.SuperDeal
                                                     : (configuredPrice <= pSug
                                                         ? PriceSensitivityCategory.FairPrice
                                                         : PriceSensitivityCategory.AcceptedMarkup));

            bool isSuperDeal = sensitivity == PriceSensitivityCategory.SuperDeal;
            bool isAcceptedMarkup = sensitivity == PriceSensitivityCategory.AcceptedMarkup;
            bool isTipEligible = domainCustomer != null ? domainCustomer.IsTipEligible : !isAcceptedMarkup;

            ImpulseOverrideMode resolvedImpulseOverride = impulseOverride
                ?? domainCustomer?.OrderRequest.ImpulseOverride
                ?? ImpulseOverrideMode.Normal;
            ForcedPaymentMethod resolvedForcedPayment = forcedPayment
                ?? domainCustomer?.OrderRequest.ForcedPayment
                ?? ForcedPaymentMethod.None;

            if (isAcceptedMarkup)
                resolvedImpulseOverride = ImpulseOverrideMode.Disabled;

            var stockedImpulse = GetStockedImpulseProducts(catalog);
            var session = CashRegisterSession.CreateForOpticalCheckout(
                configuredFrameAndLensPrice: configuredPrice,
                suggestedFrameAndLensPrice: pSug,
                wholesaleFrameAndLensCost: pWholesale,
                isSloppyFit: isSloppyFit,
                isPerfectFit: isPerfectFit,
                isTipEligible: isTipEligible,
                isAcceptedMarkup: isAcceptedMarkup,
                impulseOverride: resolvedImpulseOverride,
                forcedPayment: resolvedForcedPayment,
                stockedImpulseSlots: stockedImpulse,
                randomProvider: ResolveRandomProvider(),
                hasSmartRegister: HasSmartRegister,
                isSuperDeal: isSuperDeal);

            if (domainCustomer != null)
            {
                ActiveCustomerId = domainCustomer.Id;
            }

            ActivateCheckoutSession(session);
            return Result<CashRegisterSession>.Success(session);
        }

        public Result<CashRegisterSession> BeginRepairCheckout(
            CompletedRepairResult repairTicket,
            DomainCustomer domainCustomer = null,
            ImpulseOverrideMode? impulseOverride = null,
            ForcedPaymentMethod? forcedPayment = null)
        {
            if (HasActiveCheckoutSession)
                return Result<CashRegisterSession>.Success(ActiveCheckoutSession);

            if (domainCustomer == null && ActiveCustomerId != Guid.Empty)
            {
                domainCustomer = ResolveCustomerRepository()?.GetCustomerById(ActiveCustomerId);
            }

            CompletedRepairResult resolvedTicket = repairTicket ?? domainCustomer?.CompletedRepair;
            if (resolvedTicket == null && m_hasActiveRequest && m_activeRequestData.Type == RequestType.RepairJob)
            {
                resolvedTicket = CreateCompletedRepairFromRequest(m_activeRequestData);
            }

            if (resolvedTicket == null)
                return Result<CashRegisterSession>.Failure("CompletedRepairResult ticket is required for repair checkout.");

            ImpulseOverrideMode resolvedImpulseOverride = impulseOverride
                ?? domainCustomer?.OrderRequest.ImpulseOverride
                ?? ImpulseOverrideMode.Normal;
            ForcedPaymentMethod resolvedForcedPayment = forcedPayment
                ?? domainCustomer?.OrderRequest.ForcedPayment
                ?? ForcedPaymentMethod.None;

            var stockedImpulse = GetStockedImpulseProducts(ResolveCatalogProvider());
            var session = CashRegisterSession.CreateForRepairCheckout(
                repairTicket: resolvedTicket,
                impulseOverride: resolvedImpulseOverride,
                forcedPayment: resolvedForcedPayment,
                stockedImpulseSlots: stockedImpulse,
                randomProvider: ResolveRandomProvider(),
                hasSmartRegister: HasSmartRegister);

            if (domainCustomer != null)
            {
                ActiveCustomerId = domainCustomer.Id;
            }

            ActivateCheckoutSession(session);
            return Result<CashRegisterSession>.Success(session);
        }

        public static CompletedRepairResult CreateCompletedRepairFromRequest(CustomerRequest request)
        {
            decimal baseFee = request.RepairBaseFee > 0f
                ? Math.Round((decimal)request.RepairBaseFee, 2, MidpointRounding.AwayFromZero)
                : RepairBenchSession.GetBaseFee(request.RepairTaskType);
            decimal perfectTip = request.IsFirstAttemptPerfectRepair
                ? (request.RepairPerfectTip > 0f
                    ? Math.Round((decimal)request.RepairPerfectTip, 2, MidpointRounding.AwayFromZero)
                    : Math.Round(baseFee * RepairBenchSession.PERFECT_TIP_RATE, 2, MidpointRounding.AwayFromZero))
                : 0m;
            decimal ultrasonic = request.HasUltrasonicDeepClean
                ? (request.RepairUltrasonicSurcharge > 0f
                    ? Math.Round((decimal)request.RepairUltrasonicSurcharge, 2, MidpointRounding.AwayFromZero)
                    : RepairBenchSession.T2_ULTRASONIC_SURCHARGE)
                : 0m;
            int xpDelta = RepairBenchSession.GetBaseSuccessXp(request.RepairTaskType)
                        + (request.IsFirstAttemptPerfectRepair ? RepairBenchSession.XP_PERFECT_BONUS : 0);

            return new CompletedRepairResult(
                request.RepairTaskType,
                request.IsFirstAttemptPerfectRepair,
                request.HasUltrasonicDeepClean,
                request.HasUltrasonicDeepClean,
                baseFee,
                perfectTip,
                ultrasonic,
                baseFee + ultrasonic,
                baseFee + ultrasonic + perfectTip,
                xpDelta);
        }

        private void ActivateCheckoutSession(CashRegisterSession session)
        {
            ActiveCheckoutSession = session;
            IsCheckoutViewOpen = true;

            var audio = ResolveAudioPort();
            if (!string.IsNullOrEmpty(session.ImpulseItemId))
            {
                audio?.PlayCue(SoundCueId.ImpulsePick);
            }

            if (session.Channel == PaymentChannel.Cash)
            {
                audio?.PlayCue(SoundCueId.CashDrop);
            }

            OnCheckoutSessionStarted?.Invoke(session);
            OnCheckoutViewVisibilityChanged?.Invoke(true);
        }

        public void OpenCashDrawer()
        {
            if (!HasActiveCheckoutSession || ActiveCheckoutSession.Channel != PaymentChannel.Cash)
                return;

            bool wasOpen = ActiveCheckoutSession.IsDrawerOpen;
            ActiveCheckoutSession.OpenCashDrawer();
            if (!wasOpen && ActiveCheckoutSession.IsDrawerOpen)
            {
                ResolveAudioPort()?.PlayCue(SoundCueId.CashDrawerKaChing);
            }

            OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
        }

        public void AddChangeDenomination(decimal denomination)
        {
            if (!HasActiveCheckoutSession || ActiveCheckoutSession.Channel != PaymentChannel.Cash)
                return;

            if (!ActiveCheckoutSession.IsDrawerOpen)
                return;

            decimal before = ActiveCheckoutSession.AssembledChange;
            ActiveCheckoutSession.AddChange(denomination);
            if (ActiveCheckoutSession.AssembledChange > before)
            {
                ResolveAudioPort()?.PlayCue(denomination < 1.00m ? SoundCueId.CoinPick : SoundCueId.BillPick);
                OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
            }
        }

        /// <summary>
        /// GDD §5 [RMB] behavior: removes the last assembled bill/coin while non-empty; exits register view if empty.
        /// Returns true if the register view was exited.
        /// </summary>
        public bool HandleRightClick()
        {
            if (!HasActiveCheckoutSession)
            {
                ExitCheckoutView(preserveTray: false);
                return true;
            }

            if (ActiveCheckoutSession.Channel == PaymentChannel.Cash
                && ActiveCheckoutSession.IsDrawerOpen
                && ActiveCheckoutSession.TryRemoveLastChange(out decimal removed))
            {
                ResolveAudioPort()?.PlayCue(removed < 1.00m ? SoundCueId.CoinPick : SoundCueId.BillPick);
                OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
                return false;
            }

            ExitCheckoutView(preserveTray: true);
            return true;
        }

        /// <summary>
        /// GDD §5 [Q] behavior: exits the register camera/UI while keeping the assembled change tray intact.
        /// </summary>
        public void ExitCheckoutView(bool preserveTray = true)
        {
            if (!preserveTray && ActiveCheckoutSession != null && ActiveCheckoutSession.IsActive)
            {
                ActiveCheckoutSession.TerminateSession();
                ActiveCheckoutSession = null;
            }

            if (IsCheckoutViewOpen)
            {
                IsCheckoutViewOpen = false;
                OnCheckoutViewVisibilityChanged?.Invoke(false);
            }
        }

        public void ResumeCheckoutView()
        {
            if (!HasActiveCheckoutSession)
                return;

            IsCheckoutViewOpen = true;
            OnCheckoutViewVisibilityChanged?.Invoke(true);
            OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
        }

        public Result TriggerSmartRegisterExactChange()
        {
            if (!HasActiveCheckoutSession)
                return Result.Failure("No active checkout session.");

            bool wasOpen = ActiveCheckoutSession.IsDrawerOpen;
            var res = ActiveCheckoutSession.ApplySmartRegisterExactChange();
            if (res.IsFailure)
                return res;

            var audio = ResolveAudioPort();
            if (!wasOpen && ActiveCheckoutSession.IsDrawerOpen)
            {
                audio?.PlayCue(SoundCueId.CashDrawerKaChing);
            }

            if (ActiveCheckoutSession.AssembledChange > 0m)
            {
                bool hasAnyBill = false;
                var denoms = ActiveCheckoutSession.AssembledDenominations;
                for (int i = 0; i < denoms.Count; i++)
                {
                    if (denoms[i] >= 1.00m)
                    {
                        hasAnyBill = true;
                        break;
                    }
                }
                audio?.PlayCue(hasAnyBill ? SoundCueId.BillPick : SoundCueId.CoinPick);
            }

            OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
            return Result.Success();
        }

        public Result StartPosTapCard()
        {
            if (!HasActiveCheckoutSession)
                return Result.Failure("No active checkout session.");

            var res = ActiveCheckoutSession.StartPosApproval();
            if (res.IsFailure)
                return res;

            ResolveAudioPort()?.PlayCue(SoundCueId.POSBeep);
            OnCheckoutSessionUpdated?.Invoke(ActiveCheckoutSession);
            return Result.Success();
        }

        public Result<ProcessSaleTransactionResult> FinalizeCheckout(
            bool? hasActiveGraffitiOverride = null,
            DayPhase? currentPhaseOverride = null)
        {
            if (!HasActiveCheckoutSession)
                return Result<ProcessSaleTransactionResult>.Failure("No active checkout session to finalize.");

            var checkoutUseCase = ResolveCheckoutUseCase();
            if (checkoutUseCase == null)
                return Result<ProcessSaleTransactionResult>.Failure("FinalizeCashRegisterCheckoutUseCase is unavailable.");

            bool hasGraffiti = hasActiveGraffitiOverride
                ?? (ResolveRivalRepository()?.GetRivalShop()?.Attacks?.HasGraffiti ?? false);
            DayPhase? phase = currentPhaseOverride ?? ResolveDayCycleRepository()?.GetDayCycle()?.CurrentPhase;

            var session = ActiveCheckoutSession;
            var result = checkoutUseCase.Execute(
                session,
                ActiveCustomerId,
                hasGraffiti,
                phase,
                suppressSaleCompletionAudio: true);

            if (result.IsFailure)
                return result;

            ConsumeDeliveredBowlItems();
            LastCheckoutResult = result.Value;
            LastCompletedCheckoutSession = session;
            ActiveCheckoutSession = null;
            IsCheckoutViewOpen = false;
            IsDeliveryTrayReadyForCheckout = false;

            OnCheckoutViewVisibilityChanged?.Invoke(false);
            OnCheckoutCompleted?.Invoke(result.Value, session);
            return result;
        }

        public void CancelActiveCheckoutForSafety()
        {
            if (ActiveCheckoutSession != null)
            {
                ActiveCheckoutSession.TerminateSession();
                ActiveCheckoutSession = null;
            }

            bool wasOpen = IsCheckoutViewOpen;
            IsCheckoutViewOpen = false;
            if (wasOpen)
            {
                OnCheckoutViewVisibilityChanged?.Invoke(false);
            }

            OnCheckoutCancelled?.Invoke();
        }

        public bool HasFinishedGlassesForRequest(CustomerRequest request)
        {
            if (m_bowl == null || request.Type != RequestType.FrameSale)
                return false;

            string expectedId = $"glasses_{request.FrameItemId}_{request.LensItemId}";
            if (!m_bowl.CollectedItems.ContainsKey(expectedId) && !m_bowl.CollectedItems.ContainsKey(ASSEMBLED_GLASSES_ID))
                return false;

            var glasses = FindPlacedGlasses();
            float expectedPrescription = request.ExpectedPrescriptionValue;
            if (glasses != null && expectedPrescription != 0f && Mathf.Abs(glasses.Data.PrescriptionValue - expectedPrescription) > 0.1f)
                return false;

            return true;
        }

        public GlassesItem FindPlacedGlasses()
        {
            if (m_bowl == null || m_bowl.Receptacle == null)
                return null;

            foreach (var slot in m_bowl.Receptacle.Slots)
            {
                if (slot.IsOccupied && slot.PlacedObject != null)
                {
                    var glasses = slot.PlacedObject.GetComponent<GlassesItem>();
                    if (glasses == null)
                        glasses = slot.PlacedObject.GetComponentInChildren<GlassesItem>();

                    if (glasses != null)
                        return glasses;
                }
            }
            return null;
        }

        public IReadOnlyList<ProductItem> GetStockedImpulseProducts(ICatalogProvider catalogOverride = null)
        {
            var list = new List<ProductItem>();
            var inventory = ResolveInventoryService();
            if (inventory == null)
                return list;

            var catalog = catalogOverride ?? ResolveCatalogProvider();
            var slots = inventory.GetImpulseRackSlots();
            if (slots == null)
                return list;

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.Quantity <= 0 || string.IsNullOrEmpty(slot.ItemId))
                    continue;

                if (TryGetCatalogItem(slot.ItemId, catalog, out var product))
                    list.Add(product);
            }

            return list;
        }

        private void HandleItemChanged(string itemId, bool added)
        {
            if (!allowFreePlacementForTesting)
            {
                if (added) m_requestFilter.MarkItemCollected(itemId);
                else m_requestFilter.UnmarkItemCollected(itemId);
            }
            CheckDeliveryTrayReady();
        }

        private void SyncFilterWithExistingBowlItems()
        {
            if (m_bowl == null) return;

            foreach (var kvp in m_bowl.CollectedItems)
            {
                if (!allowFreePlacementForTesting)
                {
                    for (int i = 0; i < kvp.Value; i++)
                        m_requestFilter.MarkItemCollected(kvp.Key);
                }
            }
        }

        private void CheckDeliveryTrayReady()
        {
            if (!m_hasActiveRequest || m_activeRequestData.Type != RequestType.FrameSale)
                return;

            bool complete = HasFinishedGlassesForRequest(m_activeRequestData);
            IsDeliveryTrayReadyForCheckout = complete;

            if (complete && !m_checkoutReadyFired)
            {
                m_checkoutReadyFired = true;
                OnCheckoutReady?.Invoke();
            }
        }

        private void ConsumeDeliveredBowlItems()
        {
            if (m_bowl == null || m_bowl.Receptacle == null)
                return;

            foreach (var slot in m_bowl.Receptacle.Slots)
            {
                if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId))
                    continue;

                string id = slot.ItemId;
                if (id == ASSEMBLED_GLASSES_ID || id.StartsWith("glasses_", StringComparison.Ordinal))
                {
                    m_bowl.DestroyItemInSlot(slot);
                }
            }

            m_bowl.ResyncCollectedItems();
        }

        private DomainCustomer ResolveOrCreateDomainCustomer(CustomerStateMachine fsm, DomainCustomer explicitCustomer)
        {
            if (explicitCustomer != null)
                return explicitCustomer;

            var repo = ResolveCustomerRepository();
            if (fsm != null && repo != null)
            {
                var existing = repo.GetCustomerById(fsm.CustomerId);
                if (existing != null)
                    return existing;

                if (fsm.HasRequest && fsm.Request.Type == RequestType.FrameSale)
                {
                    var orderReq = new CustomerOrderRequest(
                        CustomerRequestType.PrescriptionGlasses,
                        fsm.Request.FrameItemId,
                        fsm.Request.LensItemId);
                    var created = new DomainCustomer(fsm.CustomerId, CustomerArchetype.Standard, orderReq);
                    repo.AddCustomer(created);
                    return created;
                }
            }

            return null;
        }

        private static bool TryGetCatalogItem(string itemId, ICatalogProvider catalog, out ProductItem item)
        {
            return catalog != null
                ? catalog.TryGetItem(itemId, out item)
                : CatalogRegistry.TryGetItem(itemId, out item);
        }

        private bool HasAnyCustomDependencyOverride =>
            m_audioPortOverride != null
            || m_inventoryServiceOverride != null
            || m_customerRepoOverride != null
            || m_walletRepoOverride != null
            || m_reputationRepoOverride != null
            || m_dayCycleRepoOverride != null
            || m_eventBusOverride != null
            || m_pricingRepoOverride != null
            || m_catalogProviderOverride != null;

        private IAudioPort ResolveAudioPort() => m_audioPortOverride ?? GameCompositionRoot.Instance?.AudioPort;

        private IRandomProvider ResolveRandomProvider() =>
            m_randomProviderOverride ?? GameCompositionRoot.Instance?.RandomProvider ?? new DefaultRandomProvider();

        private IInventoryService ResolveInventoryService() =>
            m_inventoryServiceOverride ?? GameCompositionRoot.Instance?.InventoryPort;

        private IShopProgressionRepository ResolveProgressionRepository() =>
            m_progressionRepoOverride ?? GameCompositionRoot.Instance?.ShopProgressionRepository;

        private ICustomerRepository ResolveCustomerRepository() =>
            m_customerRepoOverride ?? GameCompositionRoot.Instance?.CustomerRepository;

        private IPricingRepository ResolvePricingRepository() =>
            m_pricingRepoOverride ?? GameCompositionRoot.Instance?.PricingRepository;

        private ICatalogProvider ResolveCatalogProvider() =>
            m_catalogProviderOverride ?? GameCompositionRoot.Instance?.CatalogProvider;

        private IWalletRepository ResolveWalletRepository() =>
            m_walletRepoOverride ?? GameCompositionRoot.Instance?.WalletRepository;

        private IReputationRepository ResolveReputationRepository() =>
            m_reputationRepoOverride ?? GameCompositionRoot.Instance?.ReputationRepository;

        private IRivalShopRepository ResolveRivalRepository() =>
            m_rivalRepoOverride ?? GameCompositionRoot.Instance?.RivalRepository;

        private IDayCycleRepository ResolveDayCycleRepository() =>
            m_dayCycleRepoOverride ?? GameCompositionRoot.Instance?.DayCycleRepository;

        private IDomainEventBus ResolveEventBus() =>
            m_eventBusOverride ?? GameCompositionRoot.Instance?.EventBus;

        private EvaluateCustomerPriceUseCase ResolveEvaluatePriceUseCase()
        {
            if (m_evaluatePriceUseCaseOverride != null)
                return m_evaluatePriceUseCaseOverride;

            if (!HasAnyCustomDependencyOverride && GameCompositionRoot.Instance?.EvaluatePriceUseCase != null)
                return GameCompositionRoot.Instance.EvaluatePriceUseCase;

            return new EvaluateCustomerPriceUseCase(
                ResolveCustomerRepository(),
                ResolvePricingRepository(),
                ResolveReputationRepository(),
                ResolveEventBus(),
                ResolveCatalogProvider());
        }

        private FinalizeCashRegisterCheckoutUseCase ResolveCheckoutUseCase()
        {
            if (m_checkoutUseCaseOverride != null)
                return m_checkoutUseCaseOverride;

            if (!HasAnyCustomDependencyOverride && GameCompositionRoot.Instance?.CheckoutUseCase != null)
                return GameCompositionRoot.Instance.CheckoutUseCase;

            var walletRepo = ResolveWalletRepository();
            var repRepo = ResolveReputationRepository();
            var eventBus = ResolveEventBus();
            var audio = ResolveAudioPort();
            var dayCycleRepo = ResolveDayCycleRepository();
            var saleUseCase = new ProcessSaleTransactionUseCase(walletRepo, repRepo, eventBus, audio, dayCycleRepo, ResolveProgressionRepository());

            var rivalRepo = ResolveRivalRepository();
            var dismissBouncer = rivalRepo != null && walletRepo != null
                ? new DismissBouncerUseCase(rivalRepo, walletRepo, eventBus, audio)
                : GameCompositionRoot.Instance?.DismissBouncerUseCase;

            return new FinalizeCashRegisterCheckoutUseCase(
                saleUseCase,
                ResolveCustomerRepository(),
                audio,
                eventBus,
                dayCycleRepo,
                ResolveInventoryService(),
                dismissBouncer);
        }
    }
}
