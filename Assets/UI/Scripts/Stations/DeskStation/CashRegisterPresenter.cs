using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Blocks.Gameplay.Stations.CustomerDesk.UI
{
    /// <summary>
    /// Instance-scoped presenter connecting <see cref="CustomerDeskStation"/> and <see cref="DeskTransactionManager"/>
    /// to <see cref="CashRegisterView"/> (Master GDD §§5, 7.4, 14.4, 20.9).
    /// Zero static events and zero WaitForSeconds coroutines.
    /// </summary>
    public class CashRegisterPresenter : MonoBehaviour
    {
        [SerializeField] private CashRegisterView view;
        [SerializeField] private CustomerDeskStation deskStation;
        [SerializeField] private DeskTransactionManager transactionManager;
        [SerializeField] private CInputHandler inputHandler;

        private int m_openedFrame = -1;
        private float m_hideTimerRemaining;
        private bool m_hasUiFocus;
        private UiFocusService m_activeFocusService;
        private UiFocusService m_fallbackFocusService;

        private void Awake()
        {
            if (view == null)
                view = GetComponent<CashRegisterView>();
            if (deskStation == null)
                deskStation = FindAnyObjectByType<CustomerDeskStation>();
            if (transactionManager == null && deskStation != null)
                transactionManager = deskStation.GetComponent<DeskTransactionManager>();
            if (inputHandler == null)
                inputHandler = FindAnyObjectByType<CInputHandler>();
        }

        private void Start()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void OnEnable()
        {
            if (deskStation == null)
                deskStation = FindAnyObjectByType<CustomerDeskStation>();
            if (transactionManager == null && deskStation != null)
                transactionManager = deskStation.GetComponent<DeskTransactionManager>();

            if (transactionManager != null)
            {
                transactionManager.OnCheckoutSessionStarted += HandleSessionStarted;
                transactionManager.OnCheckoutSessionUpdated += HandleSessionUpdated;
                transactionManager.OnCheckoutViewVisibilityChanged += HandleVisibilityChanged;
                transactionManager.OnCheckoutCompleted += HandleCheckoutCompleted;
                transactionManager.OnCheckoutCancelled += HandleCheckoutCancelled;
            }

            if (view != null)
            {
                view.OnOpenDrawerClicked += HandleOpenDrawerClicked;
                view.OnDenominationClicked += HandleDenominationClicked;
                view.OnSmartRegisterClicked += HandleSmartRegisterClicked;
                view.OnPrintReceiptClicked += HandlePrintReceiptClicked;
                view.OnPosTapClicked += HandlePosTapClicked;
                view.OnExitClicked += HandleExitClicked;
            }
        }

        private void OnDisable()
        {
            if (transactionManager != null)
            {
                transactionManager.OnCheckoutSessionStarted -= HandleSessionStarted;
                transactionManager.OnCheckoutSessionUpdated -= HandleSessionUpdated;
                transactionManager.OnCheckoutViewVisibilityChanged -= HandleVisibilityChanged;
                transactionManager.OnCheckoutCompleted -= HandleCheckoutCompleted;
                transactionManager.OnCheckoutCancelled -= HandleCheckoutCancelled;
            }

            if (view != null)
            {
                view.OnOpenDrawerClicked -= HandleOpenDrawerClicked;
                view.OnDenominationClicked -= HandleDenominationClicked;
                view.OnSmartRegisterClicked -= HandleSmartRegisterClicked;
                view.OnPrintReceiptClicked -= HandlePrintReceiptClicked;
                view.OnPosTapClicked -= HandlePosTapClicked;
                view.OnExitClicked -= HandleExitClicked;
            }

            RestorePlayerFocus();
            m_hideTimerRemaining = 0f;
        }

        private void Update()
        {
            if (m_hideTimerRemaining > 0f)
            {
                m_hideTimerRemaining -= Time.deltaTime;
                if (m_hideTimerRemaining <= 0f)
                {
                    m_hideTimerRemaining = 0f;
                    view?.SetVisible(false);
                    RestorePlayerFocus();
                }
            }

            if (transactionManager == null || !transactionManager.IsCheckoutViewOpen)
                return;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            if (Time.frameCount == m_openedFrame)
                return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame)
                {
                    transactionManager.ExitCheckoutView(preserveTray: true);
                    return;
                }

                if (kb.eKey.wasPressedThisFrame)
                {
                    var session = transactionManager.ActiveCheckoutSession;
                    if (session != null)
                    {
                        if (session.Channel == PaymentChannel.ContactlessPOS && !session.IsPosProcessing && !session.IsPosApproved)
                            HandlePosTapClicked();
                        else if (session.CanPrintReceipt)
                            HandlePrintReceiptClicked();
                    }
                    return;
                }
            }

            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                transactionManager.HandleRightClick();
            }
#endif
        }

        private void HandleSessionStarted(CashRegisterSession session)
        {
            m_hideTimerRemaining = 0f;
            if (view == null || session == null) return;

            view.HideStatusBanner();
            view.SetVisible(true);
            AcquireUiFocus();
            Render(session);
        }

        private void HandleSessionUpdated(CashRegisterSession session)
        {
            if (view == null || session == null) return;
            Render(session);
        }

        private void HandleVisibilityChanged(bool isVisible)
        {
            if (view == null) return;

            if (isVisible)
            {
                m_hideTimerRemaining = 0f;
                view.SetVisible(true);
                AcquireUiFocus();
                if (transactionManager?.ActiveCheckoutSession != null)
                    Render(transactionManager.ActiveCheckoutSession);
            }
            else if (m_hideTimerRemaining <= 0f)
            {
                view.SetVisible(false);
                RestorePlayerFocus();
            }
        }

        private void HandleCheckoutCompleted(ProcessSaleTransactionResult result, CashRegisterSession session)
        {
            if (view == null)
            {
                RestorePlayerFocus();
                return;
            }

            if (result != null && result.Success)
            {
                view.ShowStatusBanner(
                    string.Format(
                        UiStringKeys.StationCheckoutReceiptSuccessFormat,
                        result.TotalCollected,
                        result.CoreServiceRevenue,
                        result.AncillaryRevenue),
                    isSuccess: true);
            }

            m_hideTimerRemaining = 1.5f;
        }

        private void HandleCheckoutCancelled()
        {
            m_hideTimerRemaining = 0f;
            if (view != null)
            {
                view.HideStatusBanner();
                view.SetVisible(false);
            }
            RestorePlayerFocus();
        }

        private void HandleOpenDrawerClicked() => transactionManager?.OpenCashDrawer();

        private void HandleDenominationClicked(decimal denomination) => transactionManager?.AddChangeDenomination(denomination);

        private void HandleSmartRegisterClicked()
        {
            if (transactionManager == null) return;
            var res = transactionManager.TriggerSmartRegisterExactChange();
            if (res.IsFailure && view != null)
                view.ShowStatusBanner(res.Error, isSuccess: false);
        }

        private void HandlePrintReceiptClicked()
        {
            if (transactionManager == null) return;
            var res = transactionManager.FinalizeCheckout();
            if (res.IsFailure && view != null)
                view.ShowStatusBanner(res.Error, isSuccess: false);
        }

        private void HandlePosTapClicked()
        {
            if (transactionManager == null) return;
            var res = transactionManager.StartPosTapCard();
            if (res.IsFailure && view != null)
                view.ShowStatusBanner(res.Error, isSuccess: false);
        }

        private void HandleExitClicked()
        {
            transactionManager?.ExitCheckoutView(preserveTray: true);
        }

        private void Render(CashRegisterSession session)
        {
            var gcr = GameCompositionRoot.Instance;
            IInventoryService inv = gcr?.InventoryPort;
            ICatalogProvider catalog = gcr?.CatalogProvider;
            view.RenderSession(session, inv, catalog);
        }

        private UiFocusService ResolveFocusService()
        {
            var service = GameCompositionRoot.Instance?.UiFocusService;
            if (service != null)
                return service;

            if (m_fallbackFocusService == null)
            {
                m_fallbackFocusService = new UiFocusService(
                    inputHandler,
                    () => inputHandler != null ? inputHandler : (inputHandler = FindAnyObjectByType<CInputHandler>()));
            }

            return m_fallbackFocusService;
        }

        private void AcquireUiFocus()
        {
            if (m_hasUiFocus) return;
            m_openedFrame = Time.frameCount;
            m_activeFocusService = ResolveFocusService();
            m_activeFocusService.PushFocus(this, CInputHandler.InputState.UI, onEscape: null);
            m_hasUiFocus = true;
        }

        private void RestorePlayerFocus()
        {
            if (!m_hasUiFocus) return;
            var service = m_activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService ?? m_fallbackFocusService;
            service?.PopFocus(this);
            m_activeFocusService = null;
            m_hasUiFocus = false;
        }
    }
}
