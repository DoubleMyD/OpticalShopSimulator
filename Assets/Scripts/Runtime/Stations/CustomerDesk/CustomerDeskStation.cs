using System;
using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.Queue;
using Blocks.Gameplay.Stations.Shelves;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    public enum DeskInteractionMode
    {
        Idle = 0,
        FrontDeskOrder = 1,
        WaitingForGlasses = 2,
        CheckoutRegister = 3
    }

    /// <summary>
    /// Front Desk &amp; Checkout Counter StationComponent in OpticalShop.unity (Master GDD §§3, 5, 6, 7.1 D16, 7.4, 10, 15, 20.9).
    /// Replaces legacy Bowl autocomplete &amp; WaitForSeconds coroutines with Pre-Service Price Gate evaluation,
    /// DeskTransactionManager delegation, Countertop Impulse Rack binding, and CashRegisterSession checkout.
    /// </summary>
    public class CustomerDeskStation : InteractableStationComponent, IQueueableStation
    {
        [Header("Settings")]
        [SerializeField] private float dispatch_delay = 2f;

        [Header("Dependencies")]
        [SerializeField] private CustomerQueue m_queue;
        [SerializeField] private BowlComponent bowlField;
        [SerializeField] private DeskTransactionManager transactionManager;
        [SerializeField] private ShelfInteractable countertopImpulseRack;

        /// <summary>
        /// Exposed for CustomerDeskInspector and WorkbenchSafetyAdapter.
        /// </summary>
        public BowlComponent Bowl => bowlField;
        public DeskTransactionManager TransactionManager => transactionManager;
        public ShelfInteractable CountertopImpulseRack => countertopImpulseRack;

        [Header("Positions")]
        [SerializeField] private Transform deskWaitPoint;
        [SerializeField] private Transform soundSource;

        private float m_dispatchCooldownRemaining;
        private bool m_pendingQueueDispatch;
        private DeskInteractionMode m_mode = DeskInteractionMode.Idle;

        public CustomerQueue Queue => m_queue;
        public IQueueSlot JoinQueue(GameObject npc) => m_queue?.Enqueue(npc);
        public void LeaveQueue(GameObject npc) => m_queue?.Remove(npc);
        public bool IsDeskBusy => m_currentCustomer != null || IsReserved;
        public DeskInteractionMode CurrentMode => m_mode;
        public bool IsOrderPreFilledByTablet { get; private set; }
        public bool HasActiveCheckoutSession => transactionManager != null && transactionManager.HasActiveCheckoutSession;

        public void SetAudioPort(IAudioPort audioPort) => transactionManager?.SetAudioPort(audioPort);
        public void SetRandomProvider(IRandomProvider randomProvider) => transactionManager?.SetRandomProvider(randomProvider);
        public void SetInventoryService(IInventoryService inventoryService) => transactionManager?.SetInventoryService(inventoryService);
        public void SetProgressionRepository(IShopProgressionRepository repo) => transactionManager?.SetProgressionRepository(repo);
        public void SetCustomerRepository(ICustomerRepository repo) => transactionManager?.SetCustomerRepository(repo);
        public void SetPricingRepository(IPricingRepository repo) => transactionManager?.SetPricingRepository(repo);
        public void SetCatalogProvider(ICatalogProvider catalogProvider) => transactionManager?.SetCatalogProvider(catalogProvider);
        public void SetRivalRepository(IRivalShopRepository repo) => transactionManager?.SetRivalRepository(repo);
        public void SetCountertopImpulseRack(ShelfInteractable rack) => countertopImpulseRack = rack;

        private void Awake()
        {
            if (m_queue == null) m_queue = GetComponent<CustomerQueue>();
            if (transactionManager == null) transactionManager = GetComponent<DeskTransactionManager>();
            if (bowlField == null) bowlField = GetComponentInChildren<BowlComponent>(includeInactive: true);
            if (soundSource == null) soundSource = transform;

            if (transactionManager != null)
            {
                if (bowlField != null)
                {
                    transactionManager.Initialize(bowlField);
                }
                transactionManager.OnCheckoutReady += HandleCheckoutReady;
                transactionManager.OnCheckoutCompleted += HandleCheckoutCompleted;
            }

            if (bowlField != null)
            {
                bowlField.OnPlayerCheckInInteraction += HandlePlayerCheckIn;
            }
        }

        private void OnDestroy()
        {
            if (transactionManager != null)
            {
                transactionManager.OnCheckoutReady -= HandleCheckoutReady;
                transactionManager.OnCheckoutCompleted -= HandleCheckoutCompleted;
            }

            if (bowlField != null)
            {
                bowlField.OnPlayerCheckInInteraction -= HandlePlayerCheckIn;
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
        /// Explicit simulation tick replacing legacy WaitForSeconds queue dispatch coroutines.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!m_pendingQueueDispatch || deltaTime <= 0f)
                return;

            m_dispatchCooldownRemaining -= deltaTime;
            if (m_dispatchCooldownRemaining <= 0f)
            {
                m_pendingQueueDispatch = false;
                m_dispatchCooldownRemaining = 0f;
                m_queue?.NotifyDeskFree(this);
            }
        }

        private void HandleCheckoutReady()
        {
            if (m_currentCustomer != null)
            {
                m_mode = DeskInteractionMode.CheckoutRegister;
            }
        }

        private void HandleCheckoutCompleted(ProcessSaleTransactionResult result, CashRegisterSession session)
        {
            if (m_currentCustomer != null)
            {
                CompleteInteraction(true);
                if (m_currentCustomer != null)
                {
                    ReleaseStation();
                }
            }
        }

        private void HandlePlayerCheckIn(GameObject interactor)
        {
            if (m_currentCustomer == null)
                return;

            if (m_mode == DeskInteractionMode.CheckoutRegister || HasActiveCheckoutSession)
            {
                OpenCheckoutRegister();
                return;
            }

            if (m_mode != DeskInteractionMode.FrontDeskOrder)
                return;

            var dialoguePresenter = GetComponent<Blocks.Gameplay.Customers.Dialogue.CustomerDialoguePresenter>();
            if (dialoguePresenter != null)
            {
                dialoguePresenter.OpenDialogue();
                return;
            }

            ConfirmFrontDeskOrder();
        }

        /// <summary>
        /// Runs the Front Desk Pre-Service Price Gate and dispatches the customer on acceptance (or ExitAngryState on OverBudget).
        /// </summary>
        public Result<PriceSensitivityCategory> ConfirmFrontDeskOrder(DomainCustomer domainCustomerOverride = null)
        {
            if (m_currentCustomer == null || transactionManager == null)
                return Result<PriceSensitivityCategory>.Failure("No customer waiting at Front Desk.");

            var evalResult = transactionManager.EvaluateFrontDeskOrder(m_currentCustomerFSM, domainCustomerOverride);
            if (evalResult.IsFailure)
                return evalResult;

            if (evalResult.Value == PriceSensitivityCategory.OverBudget)
            {
                CompleteInteraction(false);
                if (m_currentCustomerFSM != null && !(m_currentCustomerFSM.CurrentState is ExitAngryState))
                {
                    m_currentCustomerFSM.TransitionTo<ExitAngryState>();
                }
                if (m_currentCustomer != null)
                {
                    ReleaseStation();
                }
                return evalResult;
            }

            ProcessCheckIn(m_currentCustomer);
            return evalResult;
        }

        public Result<CashRegisterSession> OpenCheckoutRegister(
            DomainCustomer domainCustomerOverride = null,
            ImpulseOverrideMode? impulseOverride = null,
            ForcedPaymentMethod? forcedPayment = null)
        {
            if (transactionManager == null)
                return Result<CashRegisterSession>.Failure("DeskTransactionManager is missing.");

            if (transactionManager.HasActiveCheckoutSession)
            {
                transactionManager.ResumeCheckoutView();
                SetLifecycleState(StationLifecycleState.InService, m_currentCustomer);
                return Result<CashRegisterSession>.Success(transactionManager.ActiveCheckoutSession);
            }

            DomainCustomer domainCustomer = domainCustomerOverride ?? ResolveCurrentDomainCustomer();
            CustomerRequest req = m_currentCustomerFSM != null && m_currentCustomerFSM.HasRequest
                ? m_currentCustomerFSM.Request
                : transactionManager.ActiveRequest;

            bool isRepairCheckout = (domainCustomer != null && domainCustomer.IsRepairCustomer && domainCustomer.CompletedRepair != null)
                                 || req.Type == RequestType.RepairJob
                                 || req.RepairCompleted;

            Result<CashRegisterSession> startRes;
            if (isRepairCheckout)
            {
                CompletedRepairResult repairTicket = domainCustomer?.CompletedRepair;
                if (repairTicket == null && req.RepairCompleted)
                {
                    repairTicket = DeskTransactionManager.CreateCompletedRepairFromRequest(req);
                }

                startRes = transactionManager.BeginRepairCheckout(
                    repairTicket,
                    domainCustomer,
                    impulseOverride,
                    forcedPayment);
            }
            else
            {
                var placedGlasses = transactionManager.FindPlacedGlasses();
                GlassesItemData? glassesData = placedGlasses != null ? placedGlasses.Data : (GlassesItemData?)null;
                startRes = transactionManager.BeginOpticalCheckout(
                    domainCustomer,
                    req,
                    glassesData,
                    impulseOverride,
                    forcedPayment);
            }

            if (startRes.IsSuccess)
            {
                m_mode = DeskInteractionMode.CheckoutRegister;
                if (m_currentCustomer != null)
                {
                    SetLifecycleState(StationLifecycleState.InService, m_currentCustomer);
                }
            }

            return startRes;
        }

        public void ProcessCheckIn(GameObject npcObj)
        {
            if (m_currentCustomer != npcObj) return;

            m_currentCustomerFSM?.DispatchHandler?.AutoDispatch();
        }

        public void ResyncCollectedItems() => bowlField?.ResyncCollectedItems();

        /// <summary>
        /// Ejects any items remaining in the customer desk bowl back to storage before saving (GDD §12).
        /// </summary>
        public List<string> EjectBowlItemsForSafety()
        {
            transactionManager?.CancelActiveCheckoutForSafety();

            var ejectedIds = new List<string>();
            if (bowlField == null || bowlField.Receptacle == null)
                return ejectedIds;

            var slots = bowlField.Receptacle.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || !slot.IsOccupied)
                    continue;

                GameObject obj = slot.PlacedObject;
                var glasses = obj != null ? obj.GetComponent<GlassesItem>() : null;
                if (glasses != null)
                {
                    if (!string.IsNullOrEmpty(glasses.Data.FrameItemId))
                        ejectedIds.Add(glasses.Data.FrameItemId);
                    if (!string.IsNullOrEmpty(glasses.Data.LensItemId))
                        ejectedIds.Add(glasses.Data.LensItemId);
                }
                else if (!string.IsNullOrEmpty(slot.ItemId))
                {
                    ejectedIds.Add(slot.ItemId);
                }

                slot.Clear();
                if (obj != null)
                {
                    if (Application.isPlaying)
                        Destroy(obj);
                    else
                        DestroyImmediate(obj);
                }
            }

            bowlField.ResyncCollectedItems();
            return ejectedIds;
        }

        public override void NotifyCustomerArrived(GameObject customer)
        {
            if (m_currentCustomer != null && m_currentCustomer != customer) return;

            m_pendingQueueDispatch = false;
            m_dispatchCooldownRemaining = 0f;

            base.NotifyCustomerArrived(customer);

            DetermineArrivalMode();

            if (m_mode == DeskInteractionMode.FrontDeskOrder && !TryProcessFrontDeskOrderGeneration(customer))
            {
                return;
            }

            if (m_currentCustomerFSM != null && m_currentCustomerFSM.HasRequest && transactionManager != null)
            {
                transactionManager.SetActiveRequest(m_currentCustomerFSM.Request, m_currentCustomerFSM.CustomerId);
            }

            DetermineArrivalMode();
        }

        /// <summary>
        /// Generates an optical order from unlocked in-stock SKUs when entering FrontDeskOrderState (GDD §§6, 20.2, D9).
        /// Transitions the customer to ExitNeutralState (0 XP, Lost Sale) if no eligible frame or lens is in stock.
        /// </summary>
        public bool TryProcessFrontDeskOrderGeneration(GameObject customer)
        {
            if (customer == null || m_currentCustomerFSM == null)
                return true;

            var domainCustomer = ResolveCurrentDomainCustomer();
            if (domainCustomer == null
                || domainCustomer.IsRepairCustomer
                || domainCustomer.IsFinished
                || domainCustomer.OrderRequest.HasGeneratedOpticalOrder)
            {
                return true;
            }

            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || gcr.TransitionCustomerUseCase == null)
                return true;

            var dayCycle = gcr.DayCycleRepository?.GetDayCycle();
            int repLevel = dayCycle != null && dayCycle.SnapshottedOpenRepLevel > 0
                ? dayCycle.SnapshottedOpenRepLevel
                : (gcr.ReputationRepository?.GetReputationEngine()?.CurrentLevel ?? 1);
            var phase = dayCycle?.CurrentPhase ?? OpticalShop.Domain.DayCycle.DayPhase.Open;

            var inventory = gcr.InventoryPort;
            Func<string, int> stockLookup = inventory != null
                ? (Func<string, int>)(id => inventory.GetOnHandQuantity(id))
                : null;

            var enterRes = gcr.TransitionCustomerUseCase.ExecuteEnterFrontDesk(
                domainCustomer.Id,
                repLevel,
                gcr.RandomProvider ?? new DefaultRandomProvider(),
                stockLookup,
                phase);

            if (enterRes.IsSuccess && !enterRes.Value && domainCustomer.CurrentState == CustomerStateId.ExitNeutral)
            {
                var fsm = m_currentCustomerFSM;
                transactionManager?.ClearRequest();
                fsm.TransitionTo<ExitNeutralState>();
                if (m_currentCustomer != null || IsReserved)
                {
                    ReleaseStation();
                }
                return false;
            }

            if (enterRes.IsSuccess && enterRes.Value)
            {
                var pricing = gcr.PricingRepository?.GetPricingMatrix();
                var generatedRequest = CustomerRequestGenerator.CreateFromDomainCustomer(
                    domainCustomer,
                    pricing,
                    inventory,
                    gcr.CatalogProvider);
                m_currentCustomerFSM.SetRequest(generatedRequest);
            }

            return true;
        }

        public override void ReleaseStation()
        {
            if (m_currentCustomer == null && !IsReserved) return;

            transactionManager?.CancelActiveCheckoutForSafety();
            transactionManager?.ClearRequest();
            m_mode = DeskInteractionMode.Idle;
            IsOrderPreFilledByTablet = false;

            m_pendingQueueDispatch = false;
            m_dispatchCooldownRemaining = 0f;

            base.ReleaseStation();

            if (m_queue != null && m_queue.Count > 0)
            {
                IsReserved = true;
                m_pendingQueueDispatch = true;
                m_dispatchCooldownRemaining = Mathf.Max(0f, dispatch_delay);
            }
        }

        public void ResetState()
        {
            transactionManager?.ResetState();
            EjectBowlItemsForSafety();
            m_pendingQueueDispatch = false;
            m_dispatchCooldownRemaining = 0f;
            m_mode = DeskInteractionMode.Idle;
            IsOrderPreFilledByTablet = false;
            if (LifecycleState != StationLifecycleState.Available)
            {
                base.ReleaseStation();
            }
        }

        private void DetermineArrivalMode()
        {
            IsOrderPreFilledByTablet = false;
            if (m_currentCustomerFSM == null)
            {
                m_mode = DeskInteractionMode.FrontDeskOrder;
                return;
            }

            var domainCustomer = ResolveCurrentDomainCustomer();
            bool isRepairCheckout = m_currentCustomerFSM.CurrentState is CheckoutCashRegisterState
                                 || (domainCustomer != null && domainCustomer.CurrentState == CustomerStateId.AtCheckoutRegister)
                                 || (m_currentCustomerFSM.HasRequest && m_currentCustomerFSM.Request.RepairCompleted);

            if (isRepairCheckout)
            {
                m_mode = DeskInteractionMode.CheckoutRegister;
                return;
            }

            if (m_currentCustomerFSM.CurrentState is WaitingForGlassesState)
            {
                bool trayReady = m_currentCustomerFSM.HasRequest
                              && transactionManager != null
                              && transactionManager.HasFinishedGlassesForRequest(m_currentCustomerFSM.Request);
                m_mode = trayReady ? DeskInteractionMode.CheckoutRegister : DeskInteractionMode.WaitingForGlasses;
                return;
            }

            m_mode = DeskInteractionMode.FrontDeskOrder;
            IsOrderPreFilledByTablet = transactionManager != null && transactionManager.HasOrderTablet;
        }

        private DomainCustomer ResolveCurrentDomainCustomer()
        {
            if (m_currentCustomerFSM == null)
                return null;

            return GameCompositionRoot.Instance?.CustomerRepository?.GetCustomerById(m_currentCustomerFSM.CustomerId);
        }

        protected override void OnInteract(GameObject interactor)
        {
            if (interactor != null && bowlField != null && bowlField.Receptacle != null)
            {
                var pickup = interactor.GetComponent<PickupAddon>();
                GlassesItem heldGlasses = pickup?.HeldItem as GlassesItem
                    ?? (pickup?.HeldItem as MonoBehaviour)?.GetComponent<GlassesItem>();

                if (heldGlasses != null && bowlField.Receptacle.TryPlaceItem(heldGlasses.gameObject, -1, allowWrongItemPlacement: false))
                {
                    pickup.TransferItem();
                    DetermineArrivalMode();
                    return;
                }
            }

            HandlePlayerCheckIn(interactor);
        }

        protected override bool OnCanBeFocused(GameObject interactor) =>
            m_currentCustomer != null || HasActiveCheckoutSession;

        protected override bool OnCanInteract(GameObject interactor) =>
            m_currentCustomer != null || HasActiveCheckoutSession;

        public override string InteractionPromptText
        {
            get
            {
                if (HasActiveCheckoutSession)
                    return UiStringKeys.PromptDeskResumeCheckout;

                if (m_currentCustomer == null)
                    return UiStringKeys.PromptDeskWaitingForCustomer;

                switch (m_mode)
                {
                    case DeskInteractionMode.CheckoutRegister:
                        return UiStringKeys.PromptDeskOpenCheckout;
                    case DeskInteractionMode.WaitingForGlasses:
                        return UiStringKeys.PromptDeskDropGlasses;
                    default:
                        return UiStringKeys.PromptDeskConfirmOrder;
                }
            }
        }

        public override bool IsOccupiedBy(GameObject customer) => base.IsOccupiedBy(customer);
        public override Transform GetApproachPoint() => deskWaitPoint != null ? deskWaitPoint : transform;
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => bowlField != null ? bowlField.transform : transform;
        public override StationPose WaitMinigamePose => StationPose.Standing;
    }
}
