using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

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

        private void Awake()
        {
            m_view = GetComponent<CustomerDialogueView>();
            m_deskStation = GetComponent<CustomerDeskStation>();
            m_transactionManager = m_deskStation != null ? m_deskStation.GetComponent<DeskTransactionManager>() : null;
            m_controller = CustomerDialogueController.Instance;
            if (m_controller == null)
            {
                m_controller = FindFirstObjectByType<CustomerDialogueController>();
            }
        }

        private void OnEnable()
        {
            if (m_view != null)
                m_view.OnChoiceSelected += HandleChoiceSelected;

            if (m_transactionManager != null)
            {
                m_transactionManager.OnPurchaseReady += HandlePurchaseReady;
                m_transactionManager.OnRequestActiveChanged += HandleRequestActiveChanged;
            }
        }

        private void OnDisable()
        {
            if (m_view != null)
                m_view.OnChoiceSelected -= HandleChoiceSelected;

            if (m_transactionManager != null)
            {
                m_transactionManager.OnPurchaseReady -= HandlePurchaseReady;
                m_transactionManager.OnRequestActiveChanged -= HandleRequestActiveChanged;
            }
        }

        private void Update()
        {
            if (m_view == null || !m_view.IsOpen) return;

            // Keyboard shortcut support ([1], [2], [3], [E], [Space])
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                m_view.SelectChoiceByIndex(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                m_view.SelectChoiceByIndex(1);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                m_view.SelectChoiceByIndex(2);
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseDialogue();
            }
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

            if (m_controller == null) m_controller = CustomerDialogueController.Instance;
            if (m_controller == null) return;

            var data = m_controller.BuildDialogueData(customer);
            if (data != null)
            {
                m_view.RenderDialogue(data);
            }
        }

        public void CloseDialogue()
        {
            m_view?.Hide();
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

        private void HandlePurchaseReady()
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

