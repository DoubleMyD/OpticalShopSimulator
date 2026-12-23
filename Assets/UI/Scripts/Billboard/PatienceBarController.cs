using Blocks.Gameplay.Customers;
using UnityEngine;

namespace Blocks.Gameplay.Customers.UI
{
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class PatienceBarController : MonoBehaviour
    {
        [SerializeField] private CustomerPatience m_patienceSource;
        [SerializeField] private PatienceBarView m_view;
        [SerializeField] private CustomerBillboardRoot m_billboardRoot;

        private CustomerStateMachine m_fsm;
        private RequestType m_lastRequestType = (RequestType)(-1);
        private bool m_lastIsAtCheckout;
        private bool m_hasServiceSynced;

        public bool IsCriticalPatience => m_view != null && m_view.IsCriticalPatience;

        private void Awake()
        {
            if (m_billboardRoot == null)
            {
                m_billboardRoot = GetComponent<CustomerBillboardRoot>();
            }
            m_fsm = GetComponentInParent<CustomerStateMachine>();
        }

        private void OnEnable()
        {
            if (m_billboardRoot == null)
            {
                m_billboardRoot = GetComponent<CustomerBillboardRoot>();
            }
            if (m_fsm == null)
            {
                m_fsm = GetComponentInParent<CustomerStateMachine>();
            }

            // Ensure root initializes document and stylesheets
            m_billboardRoot?.Initialize();

            // Instantiate the View layer, passing the root element
            m_view = new PatienceBarView(m_billboardRoot?.RootElement);

            // Subscribe to model changes
            if (m_patienceSource != null)
            {
                m_patienceSource.OnPatienceChanged += OnPatienceChanged;
                // Initial sync
                m_view.UpdateVisuals(m_patienceSource.CurrentPatience, m_patienceSource.MaxPatience);
            }

            m_hasServiceSynced = false;
            SyncServiceBadgeIfChanged();
        }

        private void OnDisable()
        {
            if (m_patienceSource != null)
            {
                m_patienceSource.OnPatienceChanged -= OnPatienceChanged;
            }
        }

        private void LateUpdate()
        {
            SyncServiceBadgeIfChanged();
        }

        private void SyncServiceBadgeIfChanged()
        {
            if (m_view == null || m_fsm == null) return;

            RequestType requestType = m_fsm.HasRequest ? m_fsm.Request.Type : RequestType.None;
            bool isAtCheckout = m_fsm.LifecycleStage == CustomerLifecycleStage.AtCheckout;

            if (!m_hasServiceSynced || requestType != m_lastRequestType || isAtCheckout != m_lastIsAtCheckout)
            {
                m_hasServiceSynced = true;
                m_lastRequestType = requestType;
                m_lastIsAtCheckout = isAtCheckout;
                m_view.UpdateServiceBadge(requestType, isAtCheckout);
            }
        }

        private void OnPatienceChanged(CustomerPatience.PatienceData data)
        {
            m_view?.UpdateVisuals(data.current, data.max);
        }

        public void HidePatienceBar() => m_view?.HidePatienceBar();
        public void ShowPatienceBar() => m_view?.ShowPatienceBar();
    }
}
