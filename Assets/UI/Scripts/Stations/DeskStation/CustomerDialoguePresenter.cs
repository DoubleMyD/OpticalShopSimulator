using Blocks.Gameplay.Stations.CustomerDesk;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Presenter managing the Customer Dialogue interaction at the customer desk counter.
    /// Handles talk interactions, dialogue rendering, keyboard shortcuts, and action dispatching.
    /// </summary>
    [RequireComponent(typeof(CustomerDialogueView))]
    public class CustomerDialoguePresenter : MonoBehaviour
    {
        private CustomerDialogueView m_view;
        private CustomerDeskStation m_deskStation;
        private DeskTransactionManager m_transactionManager;
        private CustomerDialogueController m_controller;
        private UiFocusService _activeFocusService;

        private void Awake()
        {
            m_view = GetComponent<CustomerDialogueView>();
            m_deskStation = GetComponent<CustomerDeskStation>();
            m_transactionManager = m_deskStation != null ? m_deskStation.GetComponent<DeskTransactionManager>() : null;
            m_controller = FindAnyObjectByType<CustomerDialogueController>();  // 11: singleton dead (wayfinder 11)
        }

        private void OnEnable()
        {
            if (m_view != null)
                m_view.OnChoiceSelected += HandleChoiceSelected;

            if (m_transactionManager != null)
            {
                m_transactionManager.OnCheckoutReady += HandleCheckoutReady;
                m_transactionManager.OnCheckoutSessionStarted += HandleCheckoutSessionStarted;
                m_transactionManager.OnRequestActiveChanged += HandleRequestActiveChanged;
            }
        }

        private void OnDisable()
        {
            if (m_view != null)
                m_view.OnChoiceSelected -= HandleChoiceSelected;

            if (m_transactionManager != null)
            {
                m_transactionManager.OnCheckoutReady -= HandleCheckoutReady;
                m_transactionManager.OnCheckoutSessionStarted -= HandleCheckoutSessionStarted;
                m_transactionManager.OnRequestActiveChanged -= HandleRequestActiveChanged;
            }

            ReleaseEscapeFocus();
        }

        private void Update()
        {
            if (m_view == null || !m_view.IsOpen) return;
            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused) return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
            {
                m_view.SelectChoiceByIndex(0);
            }
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
            {
                m_view.SelectChoiceByIndex(1);
            }
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)
            {
                m_view.SelectChoiceByIndex(2);
            }
            else if (kb.escapeKey.wasPressedThisFrame && GameCompositionRoot.Instance?.UiFocusService == null)
            {
                CloseDialogue();
            }
#endif
        }

        /// <summary>
        /// Opens dialogue with the current customer at the desk counter.
        /// Called when the player presses [E] to talk to the customer.
        /// </summary>
        public void OpenDialogue()
        {
            if (m_deskStation == null || !m_deskStation.IsDeskBusy) return;

            var customer = m_deskStation.CurrentCustomerStateMachine;
            if (customer == null || !customer.HasRequest) return;

            if (m_controller == null) m_controller = FindAnyObjectByType<CustomerDialogueController>();  // 11: lazy re-resolve (scene load order)
            if (m_controller == null) return;

            var data = m_controller.BuildDialogueData(customer);
            if (data != null)
            {
                m_view.RenderDialogue(data);
                if (m_view != null && m_view.IsOpen)
                {
                    _activeFocusService = GameCompositionRoot.Instance?.UiFocusService;
                    _activeFocusService?.PushFocus(this, CInputHandler.InputState.Player, CloseDialogue);
                }
            }
        }

        public void CloseDialogue()
        {
            ReleaseEscapeFocus();
            m_view?.Hide();
        }

        private void ReleaseEscapeFocus()
        {
            var service = _activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService;
            service?.PopFocus(this);
            _activeFocusService = null;
        }

        private void HandleChoiceSelected(DialogueChoice choice)
        {
            CloseDialogue();

            var customer = m_deskStation?.CurrentCustomerStateMachine;
            if (customer != null && m_controller != null)
            {
                m_controller.ExecuteChoice(customer, choice.ActionType);
            }
        }

        private void HandleCheckoutReady()
        {
            CloseDialogue();
        }

        private void HandleCheckoutSessionStarted(OpticalShop.Domain.Stations.CashRegister.CashRegisterSession _)
        {
            CloseDialogue();
        }

        private void HandleRequestActiveChanged(CustomerRequest request)
        {
            if (request.IsEmpty || m_deskStation == null || !m_deskStation.IsDeskBusy)
            {
                CloseDialogue();
            }
            else
            {
                // Auto-open dialogue when customer steps up to the counter
                OpenDialogue();
            }
        }
    }
}

