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
        CustomerStateMachine m_fsm;
        VisualElement m_requestContainer;
        Label m_serviceLabel;
        Label m_detailLabel;

        void Start()
        {
            var billboard = GetComponent<CustomerBillboardRoot>();
            billboard.Initialize();
            m_requestContainer = billboard.RootElement?.Q<VisualElement>("request_container");
            m_fsm = GetComponentInParent<CustomerStateMachine>();
        }

        /// <summary>Call every frame (or when request changes) to sync billboard data.</summary>
        public void UpdateDisplay()
        {
            if (m_fsm == null || m_fsm.Request == null || m_requestContainer == null) return;

            var req = m_fsm.Request;

            string serviceText = req.Type switch
            {
                RequestType.EyeExam => "\u{1F441} Eye Exam",
                RequestType.FrameSale => "\u{1F576}\u{FE0F} Frame + Lenses",
                RequestType.RepairJob => "\u{1F527} Repair Job",
                RequestType.AccessoryPurchase => "\u{1F392}\u{FE0F} Accessory",
                _ => "Unknown"
            };

            string detailText = req.Type switch
            {
                RequestType.EyeExam => $"Target: {-req.TargetPrescriptionValue:F1}D",
                RequestType.FrameSale when req.HasAllStock => $"{request.ExpectedRevenue:C} — Stock OK",
                RequestType.FrameSale => "Check shelves",
                RequestType.RepairJob => $"+{req.ExpectedRevenue:C}",
                RequestType.AccessoryPurchase when req.HasAllStock => $"{req.ExpectedRevenue:C} — Stock OK",
                RequestType.AccessoryPurchase => "Check shelves",
                _ => ""
            };

            // Ensure label elements exist (created once)
            if (m_serviceLabel == null || m_detailLabel == null)
            {
                CreateLabelElements();
            }

            m_serviceLabel.text = serviceText;
            m_detailLabel.text = detailText;
        }

        private void CreateLabelElements()
        {
            m_requestContainer?.Clear();

            m_serviceLabel = new Label();
            m_serviceLabel.name = "service_label";
            m_serviceLabel.style.fontSize = 14;
            m_serviceLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            m_requestContainer.Add(m_serviceLabel);

            m_detailLabel = new Label();
            m_detailLabel.name = "detail_label";
            m_detailLabel.style.fontSize = 12;
            m_requestContainer.Add(m_detailLabel);
        }
    }
}
