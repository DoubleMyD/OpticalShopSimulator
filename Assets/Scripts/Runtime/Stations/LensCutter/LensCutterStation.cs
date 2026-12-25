using System;
using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.Placement;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;
using DomainCutterSession = OpticalShop.Domain.Stations.Cutter.LensCutterSession;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Optical Lab Workbench StationComponent representing the Lens Cutter Machine (Master GDD §§7.2, 10, 14.3, 15, 17 D5/D14/D19, 20.4).
    /// Delegates cutting rules, TestinaHead wear, magnetic rack swaps, stress brake, auto-reserved order tray loading,
    /// spare-lens retry / ExitNeutral cancellation, and patience freeze signaling to Domain/Application services.
    /// </summary>
    public class LensCutterStation : InteractableStationComponent
    {
        private sealed class ActiveOrderTrayEntry
        {
            public string OrderId;
            public Guid CustomerId;
            public string FrameItemId;
            public string LensItemId;
            public float PrescriptionValue;
            public bool IsPerfectFit;
            public bool IsSloppyFit;
            public bool IsBackedByInventoryReservation;
            public CustomerStateMachine LinkedCustomerFsm;
        }

        [Header("Configuration")]
        [SerializeField] private LensCutterConfig config;
        [SerializeField] private int machineTier = 1;

        [Header("Item Slots & Anchors")]
        [Tooltip("Transform anchor where the inserted frame sits in the machine.")]
        [SerializeField] private Transform frameSlotAnchor;

        [Tooltip("Transform anchor where the inserted uncut lens sits in the machine.")]
        [SerializeField] private Transform lensSlotAnchor;

        [Tooltip("Transform anchor where the inserted prescription ticket sits in the machine.")]
        [SerializeField] private Transform ticketSlotAnchor;

        [Tooltip("Transform anchor where the assembled finished glasses appear.")]
        [SerializeField] private Transform outputSlotAnchor;

        [Tooltip("Optional player stance position during cutting minigame.")]
        [SerializeField] private Transform playerMinigameStance;

        [Header("Spindle, LEDs & Magnetic Rack")]
        [SerializeField] private Transform spindleTransform;
        [SerializeField] private Light ledGreen;
        [SerializeField] private Light ledYellow;
        [SerializeField] private Light ledRed;
        [SerializeField] private Transform magneticRackAnchor;

        [Header("Prefabs & Visuals")]
        [Tooltip("Prefab instantiated when assembling the finished glasses.")]
        [SerializeField] private GameObject defaultGlassesPrefab;

        [Tooltip("Particle system emitting thermal smoke/steam based on cutting stress.")]
        [SerializeField] private ParticleSystem thermalSmokeParticleSystem;

        [Header("Input System Events")]
        [SerializeField] private GameEvent onSwitchToMinigameInputMap;
        [SerializeField] private GameEvent onSwitchToPlayerInputMap;
        [SerializeField] private GameEvent onMinigameSecondaryActionPressed;
        [SerializeField] private GameEvent onMinigameSecondaryActionReleased;
        [SerializeField] private GameEvent onMinigameCancelPressed;

        private GameObject m_loadedFrameObj;
        private string m_loadedFrameItemId;

        private GameObject m_loadedLensObj;
        private string m_loadedLensItemId;

        private GameObject m_loadedTicketObj;
        private PrescriptionTicket? m_loadedTicketData;

        private GameObject m_finishedGlassesObj;
        private ActiveOrderTrayEntry m_activeOrderEntry;

        private LensCutterSession m_activeSession;
        private DomainCutterSession m_lastDomainSession;
        private TestinaHead m_fallbackHead = new TestinaHead(TestinaType.Steel);
        private readonly List<TestinaHead> m_fallbackSpareHeads = new List<TestinaHead>();
        private bool m_manualWorkbenchActive;

        private IAudioPort m_audioPortOverride;
        private IRandomProvider m_randomProviderOverride;
        private IInventoryService m_inventoryServiceOverride;
        private IShopProgressionRepository m_progressionRepoOverride;
        private ICatalogProvider m_catalogProviderOverride;

        public event Action<LensCutterSession> OnSessionStarted;
        public event Action<bool, string> OnShatterResolved;
        public event Action<TestinaHead> OnHeadChanged;
        public event Action<bool> OnCutterOperationStateChanged;

        public LensCutterSession ActiveSession => m_activeSession;
        public DomainCutterSession ActiveDomainSession => m_activeSession != null ? m_activeSession.DomainSession : m_lastDomainSession;
        public bool HasActiveSession => m_activeSession != null && m_activeSession.IsActive;
        public bool IsOperatingCutter => m_manualWorkbenchActive || HasActiveSession;

        public GlassesItemData? LastAssembledGlassesData { get; private set; }
        public GlassesItem LastFinishedGlassesItem { get; private set; }
        public bool LastShatterRetriedWithSpare { get; private set; }
        public bool LastShatterCancelledOrder { get; private set; }
        public string ActiveOrderId => m_activeOrderEntry?.OrderId;
        public Guid ActiveCustomerId => m_activeOrderEntry?.CustomerId ?? Guid.Empty;
        public bool HasReservedOrderLoaded => m_activeOrderEntry != null;

        public TestinaHead InstalledHead
        {
            get
            {
                var progression = ResolveProgressionRepository()?.GetProgression();
                return progression != null ? progression.InstalledCutterHead : m_fallbackHead;
            }
        }

        public IReadOnlyList<TestinaHead> SpareRackHeads
        {
            get
            {
                var progression = ResolveProgressionRepository()?.GetProgression();
                return progression != null ? progression.SpareCutterHeads : m_fallbackSpareHeads;
            }
        }

        public SpindleLedColor CurrentLedColor => InstalledHead?.LedIndicator ?? SpindleLedColor.Red;

        public int EffectiveMachineTier
        {
            get
            {
                var progression = ResolveProgressionRepository()?.GetProgression();
                if (progression != null)
                {
                    if (progression.HasUpgrade(ShopUpgradeCatalog.CutterT3DiamondId)) return 3;
                    if (progression.HasUpgrade(ShopUpgradeCatalog.CutterT2CarbideId)) return 2;
                }
                return Mathf.Clamp(machineTier, 1, 3);
            }
        }

        public bool HasAutoFeedClamp =>
            ResolveProgressionRepository()?.GetProgression()?.HasUpgrade(ShopUpgradeCatalog.AutoFeedClampId) ?? false;

        public bool HasFrame
        {
            get
            {
                Transform expectedParent = frameSlotAnchor != null ? frameSlotAnchor : transform;
                if (m_loadedFrameObj != null && m_loadedFrameObj.transform.parent != expectedParent)
                {
                    m_loadedFrameObj = null;
                    if (m_activeOrderEntry == null)
                        m_loadedFrameItemId = null;
                }
                return m_loadedFrameObj != null || !string.IsNullOrEmpty(m_loadedFrameItemId);
            }
        }

        public bool HasLens
        {
            get
            {
                Transform expectedParent = lensSlotAnchor != null ? lensSlotAnchor : transform;
                if (m_loadedLensObj != null && m_loadedLensObj.transform.parent != expectedParent)
                {
                    m_loadedLensObj = null;
                    if (m_activeOrderEntry == null)
                        m_loadedLensItemId = null;
                }
                return m_loadedLensObj != null || !string.IsNullOrEmpty(m_loadedLensItemId);
            }
        }

        public bool HasTicket
        {
            get
            {
                Transform expectedParent = ticketSlotAnchor != null ? ticketSlotAnchor : transform;
                if (m_loadedTicketObj != null && m_loadedTicketObj.transform.parent != expectedParent)
                {
                    m_loadedTicketObj = null;
                    if (m_activeOrderEntry == null)
                        m_loadedTicketData = null;
                }
                return m_loadedTicketObj != null || m_loadedTicketData.HasValue || m_activeOrderEntry != null;
            }
        }

        public bool HasFinishedProduct => m_finishedGlassesObj != null;
        public bool IsMachineReady => HasFrame && HasLens && (HasTicket || m_activeOrderEntry != null) && !HasFinishedProduct && !HasActiveSession;
        public int MachineTier => EffectiveMachineTier;

        public void SetAudioPort(IAudioPort audioPort) => m_audioPortOverride = audioPort;
        public void SetRandomProvider(IRandomProvider randomProvider) => m_randomProviderOverride = randomProvider;
        public void SetInventoryService(IInventoryService inventoryService) => m_inventoryServiceOverride = inventoryService;
        public void SetProgressionRepository(IShopProgressionRepository progressionRepository)
        {
            m_progressionRepoOverride = progressionRepository;
            SyncLedIndicators();
        }
        public void SetCatalogProvider(ICatalogProvider catalogProvider) => m_catalogProviderOverride = catalogProvider;

        /// <summary>Upgrades the machine tier (1..3).</summary>
        public void SetMachineTier(int tier)
        {
            machineTier = Mathf.Clamp(tier, 1, 3);
        }

        private void Awake()
        {
            SyncLedIndicators();
        }

        private void OnDestroy()
        {
            GameCompositionRoot.Instance?.StationQuery?.Unregister(this);
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
            }
            m_manualWorkbenchActive = false;
            SyncOperatingStateToCompositionRoot(false);
        }

        public void ResetState()
        {
            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
                m_activeSession.CancelSession();
                m_activeSession = null;
            }

            m_lastDomainSession = null;
            m_manualWorkbenchActive = false;
            m_activeOrderEntry = null;
            LastAssembledGlassesData = null;
            LastFinishedGlassesItem = null;
            LastShatterRetriedWithSpare = false;
            LastShatterCancelledOrder = false;

            DestroySafetyObject(m_loadedFrameObj);
            DestroySafetyObject(m_loadedLensObj);
            DestroySafetyObject(m_loadedTicketObj);
            DestroySafetyObject(m_finishedGlassesObj);

            m_loadedFrameObj = null;
            m_loadedFrameItemId = null;
            m_loadedLensObj = null;
            m_loadedLensItemId = null;
            m_loadedTicketObj = null;
            m_loadedTicketData = null;
            m_finishedGlassesObj = null;

            SyncOperatingStateToCompositionRoot(false);
            SyncLedIndicators();
            ReleaseStation();
        }

        public void EnterCutterInteraction()
        {
            m_manualWorkbenchActive = true;
            UpdateCutterOperatingState();
        }

        public void ExitCutterInteraction()
        {
            m_manualWorkbenchActive = false;
            UpdateCutterOperatingState();
        }

        public void CancelActiveSession()
        {
            if (m_activeSession != null && m_activeSession.IsActive)
            {
                m_activeSession.CancelSession();
            }
        }

        #region Magnetic Rack & LED Wear Indicators

        public Result<TestinaHead> SwapHeadFromRack(int rackSlotIndex)
        {
            if (HasActiveSession && m_activeSession.DomainSession != null && m_activeSession.DomainSession.IsCutting)
            {
                return Result.Failure<TestinaHead>("Cannot swap cutter head while a cut is in progress.");
            }

            var progressionRepo = ResolveProgressionRepository();
            var progression = progressionRepo?.GetProgression();
            TestinaHead newHead;

            if (progression != null)
            {
                var swapResult = progression.SwapInstalledCutterHeadWithRackSlot(rackSlotIndex);
                if (swapResult.IsFailure)
                    return swapResult;

                newHead = swapResult.Value;
                progressionRepo.SaveProgression(progression);
            }
            else
            {
                if (rackSlotIndex < 0 || rackSlotIndex >= m_fallbackSpareHeads.Count)
                    return Result.Failure<TestinaHead>($"Invalid magnetic rack slot index {rackSlotIndex}.");

                newHead = m_fallbackSpareHeads[rackSlotIndex];
                if (m_fallbackHead != null && !m_fallbackHead.IsExhausted)
                    m_fallbackSpareHeads[rackSlotIndex] = m_fallbackHead;
                else
                    m_fallbackSpareHeads.RemoveAt(rackSlotIndex);

                m_fallbackHead = newHead;
            }

            var useCase = new ProcessLensCutProgressUseCase(ResolveAudioPort());
            var equipRes = useCase.EquipHead(m_activeSession?.DomainSession, newHead);
            if (equipRes.IsFailure)
                return Result.Failure<TestinaHead>(equipRes.Error);

            SyncLedIndicators();
            OnHeadChanged?.Invoke(newHead);
            return Result.Success(newHead);
        }

        public bool TryAddHeadToRack(TestinaHead head)
        {
            if (head == null) return false;

            var progressionRepo = ResolveProgressionRepository();
            var progression = progressionRepo?.GetProgression();
            if (progression != null)
            {
                if (!progression.TryAddSpareCutterHead(head))
                    return false;
                progressionRepo.SaveProgression(progression);
            }
            else
            {
                if (m_fallbackSpareHeads.Count >= ShopProgressionState.MAX_CUTTER_HEAD_RACK_SLOTS)
                    return false;
                m_fallbackSpareHeads.Add(head);
            }

            OnHeadChanged?.Invoke(InstalledHead);
            return true;
        }

        public bool TryUnpackCutterHeadBoxToRack(DeliveryBox box)
        {
            if (box == null || box.IsEmpty || !InventoryPoolRules.IsCutterHeadItem(box.ContainedItemId))
                return false;

            var progressionRepo = ResolveProgressionRepository();
            var progression = progressionRepo?.GetProgression();
            var inventory = ResolveInventoryService();

            bool added = false;
            if (progression != null && inventory != null && box.IsTrackedInInventoryBoxedPool)
            {
                added = inventory.TryUnpackCutterHeadToRack(box.ContainedItemId, progression);
                if (added)
                {
                    progressionRepo.SaveProgression(progression);
                }
            }
            else
            {
                if (TryMapHeadType(box.ContainedItemId, out var headType))
                {
                    added = TryAddHeadToRack(new TestinaHead(headType));
                }
            }

            if (!added)
                return false;

            box.TryConsumeUnit(1);
            if (box.IsEmpty)
            {
                DestroySafetyObject(box.gameObject);
            }

            ResolveAudioPort()?.PlayCue(SoundCueId.CutterHeadSnap);
            OnHeadChanged?.Invoke(InstalledHead);
            return true;
        }

        public void SyncLedIndicators()
        {
            var head = InstalledHead;
            SpindleLedColor led = head != null ? head.LedIndicator : SpindleLedColor.Red;

            if (ledGreen != null) ledGreen.enabled = led == SpindleLedColor.Green;
            if (ledYellow != null) ledYellow.enabled = led == SpindleLedColor.Yellow;
            if (ledRed != null) ledRed.enabled = led == SpindleLedColor.Red;
        }

        private void PersistInstalledHeadState()
        {
            var progressionRepo = ResolveProgressionRepository();
            var progression = progressionRepo?.GetProgression();
            if (progression != null && m_activeSession?.DomainSession?.ActiveHead != null)
            {
                progression.SetInstalledCutterHead(m_activeSession.DomainSession.ActiveHead);
                progressionRepo.SaveProgression(progression);
            }
        }

        #endregion

        #region Auto-Reserved Order Tray Loading (IInventoryService)

        public bool TryLoadReservedOrder(
            string orderId,
            Guid customerId = default,
            float prescriptionValue = 0f,
            bool isPerfectFit = false,
            bool isSloppyFit = false,
            CustomerStateMachine customerFsm = null)
        {
            if (HasActiveSession || HasFinishedProduct || string.IsNullOrWhiteSpace(orderId))
                return false;

            var inventory = ResolveInventoryService();
            if (inventory == null || !inventory.TryGetReservedOrder(orderId, out var reserved))
                return false;

            ClearManualVisualObjects();

            m_activeOrderEntry = new ActiveOrderTrayEntry
            {
                OrderId = reserved.OrderId,
                CustomerId = customerId,
                FrameItemId = reserved.FrameItemId,
                LensItemId = reserved.LensItemId,
                PrescriptionValue = prescriptionValue,
                IsPerfectFit = isPerfectFit,
                IsSloppyFit = isSloppyFit,
                IsBackedByInventoryReservation = true,
                LinkedCustomerFsm = customerFsm
            };

            m_loadedFrameItemId = reserved.FrameItemId;
            m_loadedLensItemId = reserved.LensItemId;
            m_loadedTicketData = new PrescriptionTicket
            {
                MyopiaValue = prescriptionValue,
                MeasuredOD = new EyeMeasurement(prescriptionValue),
                MeasuredOS = new EyeMeasurement(prescriptionValue),
                PerfectFit = isPerfectFit,
                SloppyFit = !isPerfectFit && isSloppyFit,
                Quality = isPerfectFit ? SnellenExamQuality.PerfectFit : SnellenExamQuality.SloppyFit,
                Success = true
            };

            return true;
        }

        public bool TryAutoLoadNextReservedOrder()
        {
            if (HasReservedOrderLoaded || HasActiveSession || HasFinishedProduct)
                return false;

            var inventory = ResolveInventoryService();
            var reservedOrders = inventory?.GetReservedOrders();
            if (reservedOrders == null || reservedOrders.Count == 0)
                return false;

            ReservedOrderStock selected = null;
            foreach (var kvp in reservedOrders)
            {
                if (kvp.Value != null && !kvp.Value.IsFrameConsumed && !kvp.Value.IsLensConsumed)
                {
                    selected = kvp.Value;
                    break;
                }
            }

            if (selected == null)
                return false;

            Guid customerId = Guid.Empty;
            float rxValue = 0f;
            bool isPerfectFit = false;
            bool isSloppyFit = false;
            CustomerStateMachine linkedFsm = null;

            var gcr = GameCompositionRoot.Instance;
            var activeCustomers = gcr?.CustomerRepository?.GetActiveCustomers();
            if (activeCustomers != null)
            {
                for (int i = 0; i < activeCustomers.Count; i++)
                {
                    var cust = activeCustomers[i];
                    if (cust == null || cust.IsFinished) continue;

                    bool idMatches = string.Equals(cust.Id.ToString(), selected.OrderId, StringComparison.Ordinal);
                    bool skuMatches = cust.CurrentState == CustomerStateId.WaitingForGlasses
                        && string.Equals(cust.OrderRequest?.FrameItemId, selected.FrameItemId, StringComparison.Ordinal)
                        && string.Equals(cust.OrderRequest?.LensItemId, selected.LensItemId, StringComparison.Ordinal);

                    if (idMatches || skuMatches)
                    {
                        customerId = cust.Id;
                        if (cust.Prescription != null)
                        {
                            rxValue = cust.Prescription.SphereOD;
                            isPerfectFit = cust.Prescription.IsPerfectFit;
                            isSloppyFit = cust.Prescription.IsSloppyFit;
                        }
                        break;
                    }
                }
            }

            if (customerId != Guid.Empty)
            {
                var fsms = FindObjectsByType<CustomerStateMachine>(FindObjectsInactive.Include);
                for (int i = 0; i < fsms.Length; i++)
                {
                    if (fsms[i] != null && fsms[i].CustomerId == customerId)
                    {
                        linkedFsm = fsms[i];
                        break;
                    }
                }
            }

            return TryLoadReservedOrder(selected.OrderId, customerId, rxValue, isPerfectFit, isSloppyFit, linkedFsm);
        }

        private bool HasPendingReservedOrderInInventory()
        {
            var reserved = ResolveInventoryService()?.GetReservedOrders();
            return reserved != null && reserved.Count > 0;
        }

        #endregion

        #region Workbench Safety Rule (GDD §12)

        /// <summary>
        /// Ejects any non-reserved manually inserted frames, raw lenses, prescription tickets, or assembled glasses
        /// remaining in cutter slots back to storage before saving (GDD §12 Workbench Safety Rule).
        /// Reserved orders still tracked in <see cref="IInventoryService"/> are cleared visually without double-counting
        /// because <see cref="OpticalShop.Adapters.Services.WorkbenchSafetyAdapter"/> releases ReservedOrders right after.
        /// </summary>
        public (List<string> ejectedFrameIds, List<string> ejectedLensIds) EjectAllLoadedItemsForSafety()
        {
            var ejectedFrames = new List<string>();
            var ejectedLenses = new List<string>();

            if (m_activeSession != null)
            {
                UnbindSessionEvents(m_activeSession);
                m_activeSession.CancelSession();
                m_activeSession = null;
            }
            m_manualWorkbenchActive = false;
            UpdateCutterOperatingState();

            var inventory = ResolveInventoryService();
            bool reservedStillInInventory = m_activeOrderEntry != null
                && m_activeOrderEntry.IsBackedByInventoryReservation
                && inventory != null
                && inventory.TryGetReservedOrder(m_activeOrderEntry.OrderId, out _);

            if (HasFrame || m_loadedFrameObj != null || !string.IsNullOrEmpty(m_loadedFrameItemId))
            {
                string frameId = m_loadedFrameItemId;
                if (string.IsNullOrEmpty(frameId) && m_loadedFrameObj != null)
                {
                    frameId = ItemReceptacle.GetItemIdFromObject(m_loadedFrameObj).itemId;
                }
                if (!reservedStillInInventory && !string.IsNullOrEmpty(frameId))
                    ejectedFrames.Add(frameId);

                DestroySafetyObject(m_loadedFrameObj);
                m_loadedFrameObj = null;
                m_loadedFrameItemId = null;
            }

            if (HasLens || m_loadedLensObj != null || !string.IsNullOrEmpty(m_loadedLensItemId))
            {
                string lensId = m_loadedLensItemId;
                if (string.IsNullOrEmpty(lensId) && m_loadedLensObj != null)
                {
                    lensId = ItemReceptacle.GetItemIdFromObject(m_loadedLensObj).itemId;
                }
                if (!reservedStillInInventory && !string.IsNullOrEmpty(lensId))
                    ejectedLenses.Add(lensId);

                DestroySafetyObject(m_loadedLensObj);
                m_loadedLensObj = null;
                m_loadedLensItemId = null;
            }

            if (HasTicket || m_loadedTicketObj != null || m_loadedTicketData.HasValue)
            {
                DestroySafetyObject(m_loadedTicketObj);
                m_loadedTicketObj = null;
                m_loadedTicketData = null;
            }

            m_activeOrderEntry = null;

            if (m_finishedGlassesObj != null)
            {
                var glasses = m_finishedGlassesObj.GetComponent<GlassesItem>();
                if (glasses != null)
                {
                    if (!string.IsNullOrEmpty(glasses.Data.FrameItemId))
                        ejectedFrames.Add(glasses.Data.FrameItemId);
                    if (!string.IsNullOrEmpty(glasses.Data.LensItemId))
                        ejectedLenses.Add(glasses.Data.LensItemId);
                }

                DestroySafetyObject(m_finishedGlassesObj);
                m_finishedGlassesObj = null;
            }

            return (ejectedFrames, ejectedLenses);
        }

        private static void DestroySafetyObject(GameObject obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        #endregion

        #region StationComponent & IInteractable Overrides

        protected override bool OnCanBeFocused(GameObject interactor) => true;

        protected override bool OnCanInteract(GameObject interactor)
        {
            if (HasActiveSession) return false;
            if (HasFinishedProduct) return true;

            var pickup = interactor != null ? interactor.GetComponent<PickupAddon>() : null;
            if (pickup != null && pickup.HeldItem != null)
            {
                GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
                if (heldObj != null)
                {
                    var box = heldObj.GetComponent<DeliveryBox>();
                    if (box != null && InventoryPoolRules.IsCutterHeadItem(box.ContainedItemId))
                        return true;

                    var (itemId, _) = ItemReceptacle.GetItemIdFromObject(heldObj);
                    if (!string.IsNullOrEmpty(itemId))
                    {
                        if (IsFrameItem(itemId) && !HasFrame) return true;
                        if (IsLensItem(itemId) && !HasLens) return true;
                    }

                    if (IsTicketItem(heldObj, out _) && !HasTicket) return true;
                }
            }

            return IsMachineReady || HasPendingReservedOrderInInventory();
        }

        public override string InteractionPromptText
        {
            get
            {
                if (HasFinishedProduct)
                    return UiStringKeys.PromptCutterTakeGlasses;

                if (IsMachineReady)
                {
                    int tier = ResolveCurrentMaterialTier();
                    return tier >= 2
                        ? UiStringKeys.PromptCutterStartCutWithBrake
                        : UiStringKeys.PromptCutterStartCut;
                }

                if (HasPendingReservedOrderInInventory())
                    return UiStringKeys.PromptCutterLoadReservedOrder;

                if (!HasFrame && !HasLens && !HasTicket)
                    return UiStringKeys.PromptCutterWaitingForOrder;

                if (!HasFrame)
                    return UiStringKeys.PromptCutterInsertFrame;

                if (!HasLens)
                    return UiStringKeys.PromptCutterInsertLens;

                if (!HasTicket)
                    return UiStringKeys.PromptCutterInsertTicket;

                return string.IsNullOrEmpty(promptText) ? UiStringKeys.PromptCutterStartCut : promptText;
            }
        }

        protected override void OnInteract(GameObject interactor)
        {
            if (HasFinishedProduct)
            {
                var pickup = interactor != null ? interactor.GetComponent<PickupAddon>() : null;
                var pickable = m_finishedGlassesObj.GetComponent<IPickableItem>();
                if (pickup != null && pickable != null)
                {
                    pickup.TryPickUp(pickable);
                    m_finishedGlassesObj = null;
                }
                return;
            }

            var pickupAddon = interactor != null ? interactor.GetComponent<PickupAddon>() : null;
            if (pickupAddon != null && pickupAddon.HeldItem != null)
            {
                GameObject heldObj = (pickupAddon.HeldItem as MonoBehaviour)?.gameObject;
                if (heldObj != null)
                {
                    var box = heldObj.GetComponent<DeliveryBox>();
                    if (box != null && InventoryPoolRules.IsCutterHeadItem(box.ContainedItemId))
                    {
                        if (TryUnpackCutterHeadBoxToRack(box))
                        {
                            pickupAddon.TransferItem();
                        }
                        return;
                    }

                    var (itemId, rootObj) = ItemReceptacle.GetItemIdFromObject(heldObj);
                    if (!string.IsNullOrEmpty(itemId))
                    {
                        if (IsFrameItem(itemId) && !HasFrame)
                        {
                            InsertFrame(rootObj != null ? rootObj : heldObj, itemId, pickupAddon);
                            return;
                        }

                        if (IsLensItem(itemId) && !HasLens)
                        {
                            InsertLens(rootObj != null ? rootObj : heldObj, itemId, pickupAddon);
                            return;
                        }
                    }

                    if (IsTicketItem(heldObj, out var ticketData) && !HasTicket)
                    {
                        InsertTicket(rootObj != null ? rootObj : heldObj, ticketData, pickupAddon);
                        return;
                    }
                }
            }

            if (!IsMachineReady && HasPendingReservedOrderInInventory())
            {
                TryAutoLoadNextReservedOrder();
            }

            if (IsMachineReady)
            {
                StartCuttingSession();
            }
        }

        #endregion

        #region Material Loading (Fallback Manual Slots)

        private void ClearManualVisualObjects()
        {
            DestroySafetyObject(m_loadedFrameObj);
            DestroySafetyObject(m_loadedLensObj);
            DestroySafetyObject(m_loadedTicketObj);
            m_loadedFrameObj = null;
            m_loadedLensObj = null;
            m_loadedTicketObj = null;
        }

        private void InsertFrame(GameObject frameObj, string frameId, PickupAddon pickup)
        {
            pickup.TransferItem();
            m_loadedFrameObj = frameObj;
            m_loadedFrameItemId = frameId;

            frameObj.transform.SetParent(frameSlotAnchor != null ? frameSlotAnchor : transform);
            frameObj.transform.localPosition = Vector3.zero;
            frameObj.transform.localRotation = Quaternion.identity;

            if (frameObj.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;
            if (frameObj.TryGetComponent<Collider>(out var col)) col.enabled = true;
        }

        private void InsertLens(GameObject lensObj, string lensId, PickupAddon pickup)
        {
            pickup.TransferItem();
            m_loadedLensObj = lensObj;
            m_loadedLensItemId = lensId;

            lensObj.transform.SetParent(lensSlotAnchor != null ? lensSlotAnchor : transform);
            lensObj.transform.localPosition = Vector3.zero;
            lensObj.transform.localRotation = Quaternion.identity;

            if (lensObj.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;
            if (lensObj.TryGetComponent<Collider>(out var col)) col.enabled = true;
        }

        private void InsertTicket(GameObject ticketObj, PrescriptionTicket ticketData, PickupAddon pickup)
        {
            pickup.TransferItem();
            m_loadedTicketObj = ticketObj;
            m_loadedTicketData = ticketData;

            ticketObj.transform.SetParent(ticketSlotAnchor != null ? ticketSlotAnchor : transform);
            ticketObj.transform.localPosition = Vector3.zero;
            ticketObj.transform.localRotation = Quaternion.identity;

            if (ticketObj.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;
            if (ticketObj.TryGetComponent<Collider>(out var col)) col.enabled = true;
        }

        private static bool IsTicketItem(GameObject obj, out PrescriptionTicket ticketData)
        {
            ticketData = default;
            if (obj == null) return false;
            var ticketComponent = obj.GetComponentInChildren<SnellenTest.PrescriptionTicketItem>();
            if (ticketComponent != null)
            {
                ticketData = ticketComponent.Data;
                return true;
            }
            return false;
        }

        private static bool IsFrameItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();
            if (id.StartsWith("glasses_") || id == "glasses_assembled") return false;
            return id.Contains("frame") || id.Contains("plastic") || id.Contains("metal") || id.Contains("acetate");
        }

        private static bool IsLensItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();
            if (id.StartsWith("glasses_") || id == "glasses_assembled") return false;
            return id.Contains("lens") || id.Contains("clear") || id.Contains("blue") || id.Contains("photochromic");
        }

        #endregion

        #region Minigame Session Management

        private void Update()
        {
            float spinRate = config != null ? config.spindleSpinDegreesPerSecond : 720f;
            float maxSmoke = config != null ? config.maxThermalSmokeEmissionRate : 40f;

            if (spindleTransform != null && HasActiveSession && m_activeSession.Stage == CutterExecutionStage.Cutting)
            {
                spindleTransform.Rotate(Vector3.forward, spinRate * Time.deltaTime);
            }

            if (thermalSmokeParticleSystem != null)
            {
                var emission = thermalSmokeParticleSystem.emission;
                emission.rateOverTime = HasActiveSession
                    ? Mathf.Lerp(0f, maxSmoke, m_activeSession.NormalizedStress)
                    : 0f;
            }
        }

        public bool StartCuttingSession()
        {
            if (!IsMachineReady)
                return false;

            LastShatterRetriedWithSpare = false;
            LastShatterCancelledOrder = false;

            int materialTier = ResolveCurrentMaterialTier();
            var activeHead = InstalledHead;
            var progressionRepo = ResolveProgressionRepository();
            var progression = progressionRepo?.GetProgression();
            if (progression != null && progression.InstalledCutterHead == null)
            {
                progression.SetInstalledCutterHead(activeHead);
            }

            var domainSession = new DomainCutterSession(
                activeHead,
                ResolveRandomProvider(),
                HasAutoFeedClamp);

            var loadRes = domainSession.LoadMaterials(m_loadedFrameItemId, m_loadedLensItemId, materialTier);
            if (loadRes.IsFailure)
            {
                Debug.LogWarning($"[LensCutterStation] Failed to load domain cutter materials: {loadRes.Error}");
                return false;
            }

            m_lastDomainSession = domainSession;
            var audioPort = ResolveAudioPort();
            var useCase = new ProcessLensCutProgressUseCase(audioPort, GameCompositionRoot.Instance?.EventBus);

            var sessionObj = new GameObject("ActiveLensCutterSession");
            var session = sessionObj.AddComponent<LensCutterSession>();

            float prescriptionVal = m_activeOrderEntry != null
                ? m_activeOrderEntry.PrescriptionValue
                : (m_loadedTicketData.HasValue ? m_loadedTicketData.Value.MyopiaValue : 0f);
            bool isPerfect = m_activeOrderEntry != null
                ? m_activeOrderEntry.IsPerfectFit
                : (m_loadedTicketData.HasValue && m_loadedTicketData.Value.PerfectFit);
            bool isSloppy = m_activeOrderEntry != null
                ? m_activeOrderEntry.IsSloppyFit
                : (m_loadedTicketData.HasValue && m_loadedTicketData.Value.SloppyFit);

            session.Initialize(
                config,
                domainSession,
                useCase,
                m_loadedFrameItemId,
                m_loadedLensItemId,
                prescriptionVal,
                isPerfect,
                isSloppy,
                m_activeOrderEntry?.OrderId,
                m_activeOrderEntry != null && m_activeOrderEntry.CustomerId != Guid.Empty ? m_activeOrderEntry.CustomerId.ToString() : null,
                onSwitchToMinigameInputMap,
                onSwitchToPlayerInputMap,
                onMinigameSecondaryActionPressed,
                onMinigameSecondaryActionReleased,
                onMinigameCancelPressed);

            m_activeSession = session;
            BindSessionEvents(session);

            UpdateCutterOperatingState();
            FireMinigameStarted();
            OnSessionStarted?.Invoke(session);
            session.StartSession();
            return true;
        }

        private void BindSessionEvents(LensCutterSession session)
        {
            if (session == null) return;
            session.OnCuttingCompleted += HandleCuttingCompleted;
            session.OnLensShattered += HandleLensShattered;
            session.OnSessionCancelled += HandleSessionCancelled;
        }

        private void UnbindSessionEvents(LensCutterSession session)
        {
            if (session == null) return;
            session.OnCuttingCompleted -= HandleCuttingCompleted;
            session.OnLensShattered -= HandleLensShattered;
            session.OnSessionCancelled -= HandleSessionCancelled;
        }

        private void HandleCuttingCompleted(GlassesItemData glassesData)
        {
            var finishedSession = m_activeSession;
            PersistInstalledHeadState();
            SyncLedIndicators();

            if (m_activeOrderEntry != null && m_activeOrderEntry.IsBackedByInventoryReservation)
            {
                ResolveInventoryService()?.CompleteReservedOrder(m_activeOrderEntry.OrderId);
            }

            UnbindSessionEvents(finishedSession);
            m_activeSession = null;

            DestroySafetyObject(m_loadedFrameObj);
            DestroySafetyObject(m_loadedLensObj);
            DestroySafetyObject(m_loadedTicketObj);

            m_loadedFrameObj = null;
            m_loadedFrameItemId = null;
            m_loadedLensObj = null;
            m_loadedLensItemId = null;
            m_loadedTicketObj = null;
            m_loadedTicketData = null;
            m_activeOrderEntry = null;

            Transform spawnAnchor = outputSlotAnchor != null ? outputSlotAnchor : transform;
            if (defaultGlassesPrefab != null)
            {
                m_finishedGlassesObj = Instantiate(defaultGlassesPrefab, spawnAnchor.position, spawnAnchor.rotation);
            }
            else
            {
                m_finishedGlassesObj = new GameObject($"Glasses_{glassesData.FrameItemId}_{glassesData.LensItemId}_{glassesData.PrescriptionValue}");
                m_finishedGlassesObj.transform.SetPositionAndRotation(spawnAnchor.position, spawnAnchor.rotation);
            }

            var glassesItem = m_finishedGlassesObj.GetComponent<GlassesItem>();
            if (glassesItem == null)
            {
                glassesItem = m_finishedGlassesObj.AddComponent<GlassesItem>();
            }
            glassesItem.Initialize(glassesData);

            LastAssembledGlassesData = glassesData;
            LastFinishedGlassesItem = glassesItem;

            UpdateCutterOperatingState();
            CompleteInteraction(true);
        }

        private void HandleLensShattered()
        {
            var shatteredSession = m_activeSession;
            var domainSession = shatteredSession != null ? shatteredSession.DomainSession : m_lastDomainSession;

            PersistInstalledHeadState();
            SyncLedIndicators();

            UnbindSessionEvents(shatteredSession);
            m_activeSession = null;

            // Raw lens is destroyed upon shatter; frame stays undamaged in tray.
            DestroySafetyObject(m_loadedLensObj);
            m_loadedLensObj = null;
            string brokenLensId = m_loadedLensItemId;
            m_loadedLensItemId = null;

            var inventory = ResolveInventoryService();
            bool hasSpareLens = false;

            if (m_activeOrderEntry != null && m_activeOrderEntry.IsBackedByInventoryReservation && inventory != null)
            {
                var drawResult = inventory.TryDrawSpareLensForShatter(m_activeOrderEntry.OrderId);
                hasSpareLens = drawResult.IsSuccess;
            }
            else if (inventory != null && !string.IsNullOrEmpty(brokenLensId))
            {
                hasSpareLens = inventory.ConsumeFromShelf(brokenLensId) || inventory.TryConsumeFromBackroom(brokenLensId, 1);
            }

            var gcr = GameCompositionRoot.Instance;
            var domainCustomer = (m_activeOrderEntry != null && m_activeOrderEntry.CustomerId != Guid.Empty)
                ? gcr?.CustomerRepository?.GetCustomerById(m_activeOrderEntry.CustomerId)
                : null;

            var useCase = new ProcessLensCutProgressUseCase(ResolveAudioPort(), gcr?.EventBus);
            var resolution = useCase.ResolveShatter(domainSession, hasSpareLens, domainCustomer, brokenLensId);

            if (resolution.IsSuccess && resolution.Value.RetriedWithSpareLens)
            {
                m_loadedLensItemId = brokenLensId;
                LastShatterRetriedWithSpare = true;
                LastShatterCancelledOrder = false;

                UpdateCutterOperatingState();
                OnShatterResolved?.Invoke(true, UiStringKeys.StationCutterShatterRetry);
                CompleteInteraction(false);
                return;
            }

            // Decision D19: No spare lens exists -> cancel order, return frame to storage, and ExitNeutralState (0 XP).
            if (m_activeOrderEntry != null && m_activeOrderEntry.IsBackedByInventoryReservation && inventory != null)
            {
                inventory.CancelReservedOrder(m_activeOrderEntry.OrderId, lensAlreadyDestroyed: true);
            }
            else if (inventory != null && !string.IsNullOrEmpty(m_loadedFrameItemId))
            {
                inventory.AddToBackroom(m_loadedFrameItemId, 1);
            }

            if (domainCustomer != null && gcr?.EventBus != null)
            {
                gcr.EventBus.PublishAll(domainCustomer.DomainEvents);
                domainCustomer.ClearDomainEvents();
            }

            var linkedFsm = m_activeOrderEntry?.LinkedCustomerFsm;
            if (linkedFsm != null)
            {
                linkedFsm.TransitionTo<ExitNeutralState>();
            }

            DestroySafetyObject(m_loadedFrameObj);
            DestroySafetyObject(m_loadedTicketObj);
            m_loadedFrameObj = null;
            m_loadedFrameItemId = null;
            m_loadedTicketObj = null;
            m_loadedTicketData = null;
            m_activeOrderEntry = null;

            LastShatterRetriedWithSpare = false;
            LastShatterCancelledOrder = true;

            UpdateCutterOperatingState();
            OnShatterResolved?.Invoke(false, UiStringKeys.StationCutterShatterCancelled);
            CompleteInteraction(false);
        }

        private void HandleSessionCancelled()
        {
            UnbindSessionEvents(m_activeSession);
            m_activeSession = null;
            UpdateCutterOperatingState();
            CompleteInteraction(false);
        }

        #endregion

        #region Helpers

        private int ResolveCurrentMaterialTier()
        {
            var catalogProvider = ResolveCatalogProvider();
            if (config != null)
                return config.ResolveMaterialTier(m_loadedFrameItemId, m_loadedLensItemId, catalogProvider);

            int frameTier = ResolveFallbackItemTier(m_loadedFrameItemId, catalogProvider);
            int lensTier = ResolveFallbackItemTier(m_loadedLensItemId, catalogProvider);
            return Math.Max(1, Math.Max(frameTier, lensTier));
        }

        private static int ResolveFallbackItemTier(string itemId, ICatalogProvider catalogProvider)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return 1;

            var effectiveCatalog = catalogProvider ?? GameCompositionRoot.Instance?.CatalogProvider;
            bool found = effectiveCatalog != null
                ? effectiveCatalog.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);
            if (found && item != null)
                return Math.Max(1, item.Tier);

            string lower = itemId.ToLowerInvariant();
            if (lower.Contains("acetate") || lower.Contains("photochromic")) return 3;
            if (lower.Contains("metal") || lower.Contains("blue")) return 2;
            return 1;
        }

        private static bool TryMapHeadType(string itemId, out TestinaType headType)
        {
            if (string.Equals(itemId, "testina_steel", StringComparison.OrdinalIgnoreCase))
            {
                headType = TestinaType.Steel;
                return true;
            }
            if (string.Equals(itemId, "testina_carbide", StringComparison.OrdinalIgnoreCase))
            {
                headType = TestinaType.Carbide;
                return true;
            }
            if (string.Equals(itemId, "testina_diamond", StringComparison.OrdinalIgnoreCase))
            {
                headType = TestinaType.Diamond;
                return true;
            }

            headType = TestinaType.Steel;
            return false;
        }

        private void UpdateCutterOperatingState()
        {
            SyncOperatingStateToCompositionRoot(IsOperatingCutter);
        }

        private void SyncOperatingStateToCompositionRoot(bool operating)
        {
            GameCompositionRoot.Instance?.SetLensCutterOperating(operating);
            OnCutterOperationStateChanged?.Invoke(operating);
        }

        private IAudioPort ResolveAudioPort() => m_audioPortOverride ?? GameCompositionRoot.Instance?.AudioPort;
        private IRandomProvider ResolveRandomProvider() => m_randomProviderOverride ?? GameCompositionRoot.Instance?.RandomProvider ?? new DefaultRandomProvider();
        private IInventoryService ResolveInventoryService() => m_inventoryServiceOverride ?? GameCompositionRoot.Instance?.InventoryPort;
        private IShopProgressionRepository ResolveProgressionRepository() => m_progressionRepoOverride ?? GameCompositionRoot.Instance?.ShopProgressionRepository;
        private ICatalogProvider ResolveCatalogProvider() => m_catalogProviderOverride ?? GameCompositionRoot.Instance?.CatalogProvider;

        #endregion
    }
}

