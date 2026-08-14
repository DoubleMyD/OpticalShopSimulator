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

        private void OnEnable()
        {
            // Ensure root initializes document and stylesheets
            m_billboardRoot.Initialize();

            // Instantiate the View layer, passing the root element
            m_view = new PatienceBarView(m_billboardRoot.RootElement);

            // Subscribe to model changes
            if (m_patienceSource != null)
            {
                m_patienceSource.OnPatienceChanged += OnPatienceChanged;
                // Initial sync
                m_view.UpdateVisuals(m_patienceSource.CurrentPatience, m_patienceSource.MaxPatience);
            }
        }

        private void OnDisable()
        {
            if (m_patienceSource != null)
            {
                m_patienceSource.OnPatienceChanged -= OnPatienceChanged;
            }
        }

        private void OnPatienceChanged(CustomerPatience.PatienceData data)
        {
            m_view?.UpdateVisuals(data.current, data.max);
        }

        public void HidePatienceBar() => m_view.HidePatienceBar();
        public void ShowPatienceBar() => m_view.ShowPatienceBar();
    }
}