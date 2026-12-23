using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Extends CustomerBillboardRoot to bind pre-authored declarative request info elements
    /// using centralized English UiStringKeys (zero procedural UI element creation).
    /// </summary>
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class RequestInfoPanel : MonoBehaviour
    {
        private const string ServiceOpticalClass = "bb-service--optical";
        private const string ServiceRepairClass = "bb-service--repair";
        private const string ServiceCheckoutClass = "bb-service--checkout";

        private CustomerStateMachine m_fsm;
        private CustomerBillboardRoot m_billboardRoot;
        private VisualElement m_requestContainer;
        private Label m_serviceLabel;
        private Label m_detailLabel;
        private Label m_requestServiceTag;
        private VisualElement m_serviceBadge;
        private Label m_serviceGlyph;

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
            m_requestServiceTag = null;
            m_serviceBadge = null;
            m_serviceGlyph = null;
        }

        public void BindUI()
        {
            if (m_billboardRoot == null)
                m_billboardRoot = GetComponent<CustomerBillboardRoot>();

            if (m_billboardRoot != null)
            {
                m_billboardRoot.Initialize();
                BindVisualTree(m_billboardRoot.RootElement);
            }

            if (m_fsm == null)
            {
                m_fsm = GetComponentInParent<CustomerStateMachine>();
            }
        }

        public void BindVisualTree(VisualElement root)
        {
            if (root == null)
            {
                m_requestContainer = null;
                m_serviceLabel = null;
                m_detailLabel = null;
                m_requestServiceTag = null;
                m_serviceBadge = null;
                m_serviceGlyph = null;
                return;
            }

            m_requestContainer = root.Q<VisualElement>("request_container");
            m_serviceLabel = root.Q<Label>("service_label");
            m_detailLabel = root.Q<Label>("detail_label");
            m_requestServiceTag = root.Q<Label>("request_service_tag");
            m_serviceBadge = root.Q<VisualElement>("billboard_service_badge");
            m_serviceGlyph = root.Q<Label>("billboard_service_glyph");
        }

        private void LateUpdate()
        {
            UpdateDisplay();
        }

        /// <summary>Syncs declarative billboard labels using English UiStringKeys.</summary>
        public void UpdateDisplay()
        {
            if (m_fsm == null || !m_fsm.HasRequest) return;

            if (m_requestContainer == null || m_serviceLabel == null || m_detailLabel == null)
            {
                BindUI();
                if (m_requestContainer == null || m_serviceLabel == null || m_detailLabel == null) return;
            }

            ApplyDisplay(m_fsm.Request, m_fsm.LifecycleStage);
        }

        public void ApplyDisplay(CustomerRequest req, CustomerLifecycleStage stage)
        {
            bool isCheckout = stage == CustomerLifecycleStage.AtCheckout;
            bool isRepair = !isCheckout && req.Type == RequestType.RepairJob;
            bool isOptical = !isCheckout && !isRepair;

            string serviceText = req.Type switch
            {
                RequestType.FrameSale => UiStringKeys.CustomerServiceOptical,
                RequestType.RepairJob => UiStringKeys.CustomerServiceRepair,
                _ => UiStringKeys.CustomerSpeakerDefault
            };

            string serviceTag = isCheckout
                ? UiStringKeys.BillboardServiceTagCheckout
                : isRepair
                    ? UiStringKeys.BillboardServiceTagRepair
                    : UiStringKeys.BillboardServiceTagOptical;

            string detailText;
            if (stage == CustomerLifecycleStage.ExteriorWaiting)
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

            if (m_serviceLabel != null)
                m_serviceLabel.text = serviceText;

            if (m_detailLabel != null)
                m_detailLabel.text = detailText;

            if (m_requestServiceTag != null)
                m_requestServiceTag.text = serviceTag;

            if (m_serviceBadge != null)
            {
                m_serviceBadge.EnableInClassList(ServiceOpticalClass, isOptical);
                m_serviceBadge.EnableInClassList(ServiceRepairClass, isRepair);
                m_serviceBadge.EnableInClassList(ServiceCheckoutClass, isCheckout);
            }

            if (m_serviceGlyph != null)
                m_serviceGlyph.text = serviceTag;
        }
    }
}
