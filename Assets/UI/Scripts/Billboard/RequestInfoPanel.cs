using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>Extends CustomerBillboardRoot to display the NPC's request data on their billboard panel using centralized English UiStringKeys.</summary>
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class RequestInfoPanel : MonoBehaviour
    {
        private CustomerStateMachine m_fsm;
        private CustomerBillboardRoot m_billboardRoot;
        private VisualElement m_requestContainer;
        private Label m_serviceLabel;
        private Label m_detailLabel;

        private void Awake()
        {
            m_billboardRoot = GetComponent<CustomerBillboardRoot>();
            m_fsm = GetComponentInParent<CustomerStateMachine>();
        }

        private void OnEnable()
        {
            BindUI();
        }

        private void OnDisable()
        {
            m_requestContainer = null;
            m_serviceLabel = null;
            m_detailLabel = null;
        }

        public void BindUI()
        {
            if (m_billboardRoot == null)
                m_billboardRoot = GetComponent<CustomerBillboardRoot>();

            if (m_billboardRoot != null)
            {
                m_billboardRoot.Initialize();
                VisualElement root = m_billboardRoot.RootElement;
                if (root != null)
                {
                    m_requestContainer = root.Q<VisualElement>("request_container");
                    BindOrCreateLabels();
                }
            }

            if (m_fsm == null)
            {
                m_fsm = GetComponentInParent<CustomerStateMachine>();
            }
        }

        private void BindOrCreateLabels()
        {
            if (m_requestContainer == null) return;

            m_serviceLabel = m_requestContainer.Q<Label>("service_label");
            if (m_serviceLabel == null)
            {
                m_serviceLabel = new Label { name = "service_label" };
                m_serviceLabel.AddToClassList("label-heading");
                m_requestContainer.Add(m_serviceLabel);
            }

            m_detailLabel = m_requestContainer.Q<Label>("detail_label");
            if (m_detailLabel == null)
            {
                m_detailLabel = new Label { name = "detail_label" };
                m_detailLabel.AddToClassList("label-caption");
                m_requestContainer.Add(m_detailLabel);
            }
        }

        private void LateUpdate()
        {
            UpdateDisplay();
        }

        /// <summary>Syncs billboard labels using English UiStringKeys.</summary>
        public void UpdateDisplay()
        {
            if (m_fsm == null || !m_fsm.HasRequest) return;

            if (m_requestContainer == null || m_serviceLabel == null || m_detailLabel == null)
            {
                BindUI();
                if (m_requestContainer == null || m_serviceLabel == null || m_detailLabel == null) return;
            }

            var req = m_fsm.Request;

            string serviceText = req.Type switch
            {
                RequestType.FrameSale => UiStringKeys.CustomerServiceOptical,
                RequestType.RepairJob => UiStringKeys.CustomerServiceRepair,
                _ => UiStringKeys.CustomerSpeakerDefault
            };

            string detailText;
            if (m_fsm.LifecycleStage == CustomerLifecycleStage.ExteriorWaiting)
            {
                detailText = UiStringKeys.CustomerStatusWaitingExterior;
            }
            else if (req.Type == RequestType.RepairJob)
            {
                detailText = string.Format(UiStringKeys.CustomerStatusRepairFeeFormat, req.ExpectedRevenue);
            }
            else if (req.IsPendingFrontDeskOrder)
            {
                detailText = UiStringKeys.CustomerStatusWaitingInterior;
            }
            else if (req.HasAllStock)
            {
                detailText = string.Format(UiStringKeys.CustomerStatusStockAvailableFormat, req.ExpectedRevenue);
            }
            else
            {
                detailText = UiStringKeys.CustomerStatusOutOfStock;
            }

            m_serviceLabel.text = serviceText;
            m_detailLabel.text = detailText;
        }
    }
}
