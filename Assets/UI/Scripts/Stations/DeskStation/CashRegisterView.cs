using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.CustomerDesk.UI
{
    /// <summary>
    /// UI Toolkit View for Checkout Counter &amp; Cash Register (Master GDD §§7.4, 14.4, 20.9).
    /// Binds CashRegisterOverlay.uxml using centralized English <see cref="UiStringKeys"/>.
    /// </summary>
    public class CashRegisterView : MonoBehaviour
    {
        private static readonly (string buttonName, decimal denomination)[] DenominationButtons =
        {
            ("denomBtn_5000", 50.00m),
            ("denomBtn_2000", 20.00m),
            ("denomBtn_1000", 10.00m),
            ("denomBtn_500", 5.00m),
            ("denomBtn_100", 1.00m),
            ("denomBtn_50", 0.50m),
            ("denomBtn_25", 0.25m),
            ("denomBtn_10", 0.10m)
        };

        [SerializeField] private UIDocument m_uiDocument;

        private VisualElement m_mainPanel;
        private Label m_titleLabel;
        private Label m_qualityBadgeLabel;

        // Green LED display
        private Label m_orderLineLabel;
        private Label m_impulseLineLabel;
        private Label m_ultrasonicLineLabel;
        private Label m_tipLineLabel;
        private Label m_totalDueLabel;
        private Label m_receivedLabel;
        private Label m_changeDueLabel;
        private Label m_assembledChangeLabel;

        // Cash controls
        private VisualElement m_cashPanel;
        private Button m_openDrawerButton;
        private readonly Button[] m_denomButtons = new Button[DenominationButtons.Length];
        private readonly Action[] m_denomHandlers = new Action[DenominationButtons.Length];
        private Button m_smartRegisterButton;
        private Button m_printReceiptButton;

        // POS controls
        private VisualElement m_posPanel;
        private Label m_posAmountLabel;
        private Button m_posTapButton;
        private VisualElement m_posProgressBarFill;
        private Label m_posStatusLabel;

        // Impulse Rack display
        private Label m_impulseRackHeaderLabel;
        private Label m_impulseSlot0Label;
        private Label m_impulseSlot1Label;
        private Label m_impulseSlot2Label;
        private readonly Image[] m_impulseSlotIcons = new Image[InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT];
        private Label m_impulseBarkLabel;
        private UiItemIconResolver m_iconResolverOverride;

        // Status & Footer
        private Label m_statusBannerLabel;
        private Button m_exitButton;
        private Label m_controlsHintLabel;

        public bool IsVisible => m_mainPanel != null && !m_mainPanel.ClassListContains(UIConstants.InvisibleClass);

        public void SetIconResolver(UiItemIconResolver iconResolver)
        {
            m_iconResolverOverride = iconResolver;
        }

        public event Action OnOpenDrawerClicked;
        public event Action<decimal> OnDenominationClicked;
        public event Action OnSmartRegisterClicked;
        public event Action OnPrintReceiptClicked;
        public event Action OnPosTapClicked;
        public event Action OnExitClicked;

        private void Awake()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            InitializeHandlers();
            BindElements();
            SetVisible(false);
        }

        private void OnEnable()
        {
            InitializeHandlers();
            BindElements();
            BindClickCallbacks();
        }

        private void OnDisable()
        {
            UnbindClickCallbacks();
        }

        private void InitializeHandlers()
        {
            for (int i = 0; i < DenominationButtons.Length; i++)
            {
                if (m_denomHandlers[i] != null) continue;
                decimal capturedValue = DenominationButtons[i].denomination;
                m_denomHandlers[i] = () => OnDenominationClicked?.Invoke(capturedValue);
            }
        }

        private void BindElements()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            if (m_uiDocument == null)
                return;
            BindVisualTree(m_uiDocument.rootVisualElement);
        }

        public void BindVisualTree(VisualElement root)
        {
            if (root == null) return;

            m_mainPanel = root.Q<VisualElement>("cashRegisterPanel");
            m_titleLabel = root.Q<Label>("registerTitleLabel");
            if (m_titleLabel != null)
                m_titleLabel.text = UiStringKeys.StationCheckoutTitle;

            m_qualityBadgeLabel = root.Q<Label>("registerQualityBadge");

            m_orderLineLabel = root.Q<Label>("orderLineLabel");
            m_impulseLineLabel = root.Q<Label>("impulseLineLabel");
            m_ultrasonicLineLabel = root.Q<Label>("ultrasonicLineLabel");
            m_tipLineLabel = root.Q<Label>("tipLineLabel");
            m_totalDueLabel = root.Q<Label>("totalDueLabel");
            m_receivedLabel = root.Q<Label>("receivedLabel");
            m_changeDueLabel = root.Q<Label>("changeDueLabel");
            m_assembledChangeLabel = root.Q<Label>("assembledChangeLabel");

            m_cashPanel = root.Q<VisualElement>("cashPanel");
            m_openDrawerButton = root.Q<Button>("openDrawerButton");
            for (int i = 0; i < DenominationButtons.Length; i++)
            {
                m_denomButtons[i] = root.Q<Button>(DenominationButtons[i].buttonName);
            }
            m_smartRegisterButton = root.Q<Button>("smartRegisterButton");
            if (m_smartRegisterButton != null)
                m_smartRegisterButton.text = UiStringKeys.StationCheckoutSmartRegister;

            m_printReceiptButton = root.Q<Button>("printReceiptButton");
            if (m_printReceiptButton != null)
                m_printReceiptButton.text = UiStringKeys.StationCheckoutPrintReceiptButton;

            m_posPanel = root.Q<VisualElement>("posPanel");
            m_posAmountLabel = root.Q<Label>("posAmountLabel");
            m_posTapButton = root.Q<Button>("posTapButton");
            if (m_posTapButton != null)
                m_posTapButton.text = UiStringKeys.StationCheckoutPosTapButton;

            m_posProgressBarFill = root.Q<VisualElement>("posProgressBarFill");
            m_posStatusLabel = root.Q<Label>("posStatusLabel");

            m_impulseRackHeaderLabel = root.Q<Label>("impulseRackHeaderLabel");
            if (m_impulseRackHeaderLabel != null)
                m_impulseRackHeaderLabel.text = UiStringKeys.StationCheckoutImpulseRackHeader;
            m_impulseSlot0Label = root.Q<Label>("impulseSlot0Label");
            m_impulseSlot1Label = root.Q<Label>("impulseSlot1Label");
            m_impulseSlot2Label = root.Q<Label>("impulseSlot2Label");
            for (int i = 0; i < m_impulseSlotIcons.Length; i++)
            {
                m_impulseSlotIcons[i] = root.Q<Image>($"impulseSlot{i}Icon");
            }
            m_impulseBarkLabel = root.Q<Label>("impulseBarkLabel");

            m_statusBannerLabel = root.Q<Label>("registerStatusBanner");
            m_exitButton = root.Q<Button>("exitRegisterButton");
            if (m_exitButton != null)
                m_exitButton.text = UiStringKeys.StationCheckoutExitButton;
            m_controlsHintLabel = root.Q<Label>("controlsHintLabel");
        }

        private void BindClickCallbacks()
        {
            UnbindClickCallbacks();

            if (m_openDrawerButton != null)
                m_openDrawerButton.clicked += HandleOpenDrawer;

            for (int i = 0; i < m_denomButtons.Length; i++)
            {
                if (m_denomButtons[i] != null && m_denomHandlers[i] != null)
                    m_denomButtons[i].clicked += m_denomHandlers[i];
            }

            if (m_smartRegisterButton != null)
                m_smartRegisterButton.clicked += HandleSmartRegister;

            if (m_printReceiptButton != null)
                m_printReceiptButton.clicked += HandlePrintReceipt;

            if (m_posTapButton != null)
                m_posTapButton.clicked += HandlePosTap;

            if (m_exitButton != null)
                m_exitButton.clicked += HandleExit;
        }

        private void UnbindClickCallbacks()
        {
            if (m_openDrawerButton != null)
                m_openDrawerButton.clicked -= HandleOpenDrawer;

            for (int i = 0; i < m_denomButtons.Length; i++)
            {
                if (m_denomButtons[i] != null && m_denomHandlers[i] != null)
                    m_denomButtons[i].clicked -= m_denomHandlers[i];
            }

            if (m_smartRegisterButton != null)
                m_smartRegisterButton.clicked -= HandleSmartRegister;

            if (m_printReceiptButton != null)
                m_printReceiptButton.clicked -= HandlePrintReceipt;

            if (m_posTapButton != null)
                m_posTapButton.clicked -= HandlePosTap;

            if (m_exitButton != null)
                m_exitButton.clicked -= HandleExit;
        }

        public void SetVisible(bool isVisible)
        {
            if (m_mainPanel == null)
                BindElements();

            if (m_mainPanel == null) return;

            if (isVisible)
                m_mainPanel.RemoveFromClassList(UIConstants.InvisibleClass);
            else
                m_mainPanel.AddToClassList(UIConstants.InvisibleClass);
        }

        public void RenderSession(CashRegisterSession session, IInventoryService inventoryService, ICatalogProvider catalogProvider)
        {
            if (session == null)
                return;

            if (m_mainPanel == null)
                BindElements();

            // Header badge
            if (m_qualityBadgeLabel != null)
            {
                m_qualityBadgeLabel.text = BuildQualityTag(session);
            }

            // Itemized Green LED Display
            if (m_orderLineLabel != null)
                m_orderLineLabel.text = string.Format(UiStringKeys.StationCheckoutOrderLineFormat, session.CoreServiceAmount);

            string impulseDisplayName = ResolveItemDisplayName(session.ImpulseItemId, catalogProvider);
            if (m_impulseLineLabel != null)
            {
                if (session.ImpulseAmount > 0m && !string.IsNullOrEmpty(session.ImpulseItemId))
                {
                    m_impulseLineLabel.RemoveFromClassList(UIConstants.HiddenClass);
                    m_impulseLineLabel.text = string.Format(UiStringKeys.StationCheckoutImpulseLineFormat, impulseDisplayName, session.ImpulseAmount);
                }
                else
                {
                    m_impulseLineLabel.AddToClassList(UIConstants.HiddenClass);
                }
            }

            if (m_ultrasonicLineLabel != null)
            {
                if (session.UltrasonicSurcharge > 0m)
                {
                    m_ultrasonicLineLabel.RemoveFromClassList(UIConstants.HiddenClass);
                    m_ultrasonicLineLabel.text = string.Format(UiStringKeys.StationCheckoutUltrasonicLineFormat, session.UltrasonicSurcharge);
                }
                else
                {
                    m_ultrasonicLineLabel.AddToClassList(UIConstants.HiddenClass);
                }
            }

            if (m_tipLineLabel != null)
            {
                if (session.TipAmount > 0m)
                {
                    m_tipLineLabel.RemoveFromClassList(UIConstants.HiddenClass);
                    m_tipLineLabel.text = string.Format(UiStringKeys.StationCheckoutTipLineFormat, session.TipAmount);
                }
                else
                {
                    m_tipLineLabel.AddToClassList(UIConstants.HiddenClass);
                }
            }

            if (m_totalDueLabel != null)
                m_totalDueLabel.text = string.Format(UiStringKeys.StationCheckoutTotalLineFormat, session.TotalDue);

            if (m_receivedLabel != null)
                m_receivedLabel.text = string.Format(UiStringKeys.StationCheckoutReceivedFormat, session.CashTenderedByCustomer);

            if (m_changeDueLabel != null)
                m_changeDueLabel.text = string.Format(UiStringKeys.StationCheckoutChangeDueFormat, session.ChangeDue);

            if (m_assembledChangeLabel != null)
                m_assembledChangeLabel.text = string.Format(UiStringKeys.StationCheckoutAssembledChangeFormat, session.AssembledChange);

            // Payment Channel panels
            bool isCash = session.Channel == PaymentChannel.Cash;
            if (m_cashPanel != null)
            {
                if (isCash) m_cashPanel.RemoveFromClassList(UIConstants.HiddenClass);
                else m_cashPanel.AddToClassList(UIConstants.HiddenClass);
            }

            if (m_posPanel != null)
            {
                if (!isCash) m_posPanel.RemoveFromClassList(UIConstants.HiddenClass);
                else m_posPanel.AddToClassList(UIConstants.HiddenClass);
            }

            if (isCash)
            {
                if (m_openDrawerButton != null)
                {
                    m_openDrawerButton.SetEnabled(!session.IsDrawerOpen);
                    m_openDrawerButton.text = session.IsDrawerOpen
                        ? UiStringKeys.StationCheckoutDrawerOpenTag
                        : UiStringKeys.StationCheckoutOpenDrawerButton;
                }

                for (int i = 0; i < m_denomButtons.Length; i++)
                {
                    m_denomButtons[i]?.SetEnabled(session.IsDrawerOpen);
                }

                if (m_smartRegisterButton != null)
                {
                    if (session.HasSmartRegister)
                        m_smartRegisterButton.RemoveFromClassList(UIConstants.HiddenClass);
                    else
                        m_smartRegisterButton.AddToClassList(UIConstants.HiddenClass);

                    m_smartRegisterButton.SetEnabled(session.HasSmartRegister && session.IsActive);
                }

                if (m_printReceiptButton != null)
                {
                    m_printReceiptButton.SetEnabled(session.CanPrintReceipt);
                    if (session.CanPrintReceipt)
                        m_printReceiptButton.AddToClassList("register-btn-ready");
                    else
                        m_printReceiptButton.RemoveFromClassList("register-btn-ready");
                }
            }
            else
            {
                if (m_posAmountLabel != null)
                    m_posAmountLabel.text = string.Format(UiStringKeys.StationCheckoutPosAmountFormat, session.TotalDue);

                if (m_posTapButton != null)
                    m_posTapButton.SetEnabled(!session.IsPosProcessing && !session.IsPosApproved);

                if (m_posProgressBarFill != null)
                    m_posProgressBarFill.style.width = Length.Percent(session.PosApprovalProgress * 100f);

                if (m_posStatusLabel != null)
                {
                    if (session.IsPosApproved)
                        m_posStatusLabel.text = UiStringKeys.StationCheckoutPosApproved;
                    else if (session.IsPosProcessing)
                        m_posStatusLabel.text = string.Format(
                            UiStringKeys.StationCheckoutPosProcessingFormat,
                            Mathf.Max(0f, CashRegisterSession.POS_APPROVAL_DURATION_SECONDS - session.PosApprovalElapsed));
                    else
                        m_posStatusLabel.text = UiStringKeys.StationCheckoutPosReady;
                }
            }

            // Countertop Impulse Rack display
            RenderImpulseRack(session, inventoryService, catalogProvider, impulseDisplayName);

            if (m_controlsHintLabel != null)
            {
                m_controlsHintLabel.text = isCash
                    ? UiStringKeys.StationCheckoutControlsCashHint
                    : UiStringKeys.StationCheckoutControlsPosHint;
            }
        }

        private void RenderImpulseRack(
            CashRegisterSession session,
            IInventoryService inventoryService,
            ICatalogProvider catalogProvider,
            string pickedDisplayName)
        {
            Label[] slotLabels = { m_impulseSlot0Label, m_impulseSlot1Label, m_impulseSlot2Label };
            var iconResolver = m_iconResolverOverride ?? GameCompositionRoot.Instance?.ItemIconResolver;
            bool anyStock = false;

            for (int i = 0; i < InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT && i < slotLabels.Length; i++)
            {
                string itemId = InventoryPoolRules.GetImpulseItemIdForSlot(i);
                int qty = inventoryService != null ? inventoryService.GetImpulseRackQuantity(itemId) : 0;
                if (qty > 0) anyStock = true;

                if (i < m_impulseSlotIcons.Length && m_impulseSlotIcons[i] != null)
                {
                    m_impulseSlotIcons[i].sprite = iconResolver?.Resolve(itemId);
                }

                if (slotLabels[i] != null)
                {
                    string name = ResolveItemDisplayName(itemId, catalogProvider);
                    decimal price = ResolveItemRetailPrice(itemId, catalogProvider);
                    slotLabels[i].text = string.Format(UiStringKeys.StationCheckoutImpulseSlotFormat, name, price, qty);
                }
            }

            if (m_impulseRackHeaderLabel != null)
            {
                m_impulseRackHeaderLabel.text = anyStock
                    ? UiStringKeys.StationCheckoutImpulseRackHeader
                    : UiStringKeys.StationCheckoutImpulseRackEmpty;
            }

            if (m_impulseBarkLabel != null)
            {
                if (session.ImpulseAmount > 0m && !string.IsNullOrEmpty(session.ImpulseItemId))
                {
                    m_impulseBarkLabel.RemoveFromClassList(UIConstants.HiddenClass);
                    m_impulseBarkLabel.text = string.Format(
                        UiStringKeys.StationCheckoutImpulseBarkFormat,
                        pickedDisplayName,
                        session.ImpulseAmount);
                }
                else
                {
                    m_impulseBarkLabel.AddToClassList(UIConstants.HiddenClass);
                }
            }
        }

        public void ShowStatusBanner(string message, bool isSuccess)
        {
            if (m_statusBannerLabel == null) return;

            m_statusBannerLabel.text = message;
            m_statusBannerLabel.RemoveFromClassList(UIConstants.HiddenClass);
            m_statusBannerLabel.RemoveFromClassList("register-status-banner--success");
            m_statusBannerLabel.RemoveFromClassList("register-status-banner--fail");
            m_statusBannerLabel.AddToClassList(isSuccess ? "register-status-banner--success" : "register-status-banner--fail");
        }

        public void HideStatusBanner()
        {
            if (m_statusBannerLabel == null) return;
            m_statusBannerLabel.AddToClassList(UIConstants.HiddenClass);
        }

        private static string BuildQualityTag(CashRegisterSession session)
        {
            if (session.IsRepairCheckout)
            {
                return session.IsFirstAttemptPerfectRepair
                    ? UiStringKeys.StationCheckoutTagPerfectRepair
                    : UiStringKeys.StationCheckoutTagRepairBase;
            }

            if (session.IsSloppyFitOptical)
                return UiStringKeys.StationCheckoutTagSloppyFit;

            if (session.IsPerfectFitOptical)
                return session.IsAcceptedMarkupOptical
                    ? $"{UiStringKeys.StationCheckoutTagPerfectFit} | {UiStringKeys.StationDeskPriceMarkup}"
                    : UiStringKeys.StationCheckoutTagPerfectFit;

            if (session.IsSuperDealOptical)
                return UiStringKeys.StationDeskPriceSuperDeal;

            if (session.IsAcceptedMarkupOptical)
                return UiStringKeys.StationDeskPriceMarkup;

            return session.Channel == PaymentChannel.Cash
                ? UiStringKeys.StationCheckoutCash
                : UiStringKeys.StationCheckoutCardPos;
        }

        private static bool TryGetCatalogItem(string itemId, ICatalogProvider catalogProvider, out ProductItem item)
        {
            var effectiveCatalog = catalogProvider ?? GameCompositionRoot.Instance?.CatalogProvider;
            return effectiveCatalog != null
                ? effectiveCatalog.TryGetItem(itemId, out item)
                : CatalogRegistry.TryGetItem(itemId, out item);
        }

        private static string ResolveItemDisplayName(string itemId, ICatalogProvider catalogProvider)
        {
            if (string.IsNullOrEmpty(itemId))
                return string.Empty;

            if (TryGetCatalogItem(itemId, catalogProvider, out var item) && item != null)
                return item.DisplayName;

            return itemId;
        }

        private static decimal ResolveItemRetailPrice(string itemId, ICatalogProvider catalogProvider)
        {
            if (string.IsNullOrEmpty(itemId))
                return 0m;

            if (TryGetCatalogItem(itemId, catalogProvider, out var item) && item != null)
                return item.SuggestedRetail;

            return 0m;
        }

        private void HandleOpenDrawer() => OnOpenDrawerClicked?.Invoke();
        private void HandleSmartRegister() => OnSmartRegisterClicked?.Invoke();
        private void HandlePrintReceipt() => OnPrintReceiptClicked?.Invoke();
        private void HandlePosTap() => OnPosTapClicked?.Invoke();
        private void HandleExit() => OnExitClicked?.Invoke();
    }
}
