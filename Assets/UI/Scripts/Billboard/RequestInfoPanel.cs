using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>Extends CustomerBillboardRoot to display the NPC's request data on their billboard panel.</summary>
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
            // Clear cached element references so orphaned elements aren't reused across pooling lifecycles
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
                m_serviceLabel = new Label
                {
                    name = "service_label"
                };
                m_serviceLabel.style.fontSize = 14;
                m_serviceLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                m_requestContainer.Add(m_serviceLabel);
            }

            m_detailLabel = m_requestContainer.Q<Label>("detail_label");
            if (m_detailLabel == null)
            {
                m_detailLabel = new Label
                {
                    name = "detail_label"
                };
                m_detailLabel.style.fontSize = 12;
                m_requestContainer.Add(m_detailLabel);
            }
        }

        void LateUpdate()
        {
            UpdateDisplay();
        }

        /// <summary>Call every frame (or when request changes) to sync billboard data.</summary>
        public void UpdateDisplay()
        {
            if (m_fsm == null || !m_fsm.HasRequest) return;

            // Re-bind if visual elements became detached or invalid
            if (m_requestContainer == null || m_serviceLabel == null || m_detailLabel == null)
            {
                BindUI();
                if (m_requestContainer == null || m_serviceLabel == null || m_detailLabel == null) return;
            }

            var req = m_fsm.Request;

            string serviceText = req.Type switch
            {
                RequestType.EyeExam => "Eye Exam",
                RequestType.FrameSale => "Frame + Lenses",
                RequestType.RepairJob => "Repair Job",
                RequestType.AccessoryPurchase => "Accessory",
                _ => "Unknown"
            };

            string detailText = req.Type switch
            {
                RequestType.EyeExam => $"Target: {-req.TargetPrescriptionValue:F1}D",
                RequestType.FrameSale when req.HasAllStock => $"{req.ExpectedRevenue:C} — Stock OK",
                RequestType.FrameSale => "Check shelves",
                RequestType.RepairJob => $"+{req.ExpectedRevenue:C}",
                RequestType.AccessoryPurchase when req.HasAllStock => $"{req.ExpectedRevenue:C} — Stock OK",
                RequestType.AccessoryPurchase => "Check shelves",
                _ => ""
            };

            m_serviceLabel.text = serviceText;
            m_detailLabel.text = detailText;
        }
    }
}
