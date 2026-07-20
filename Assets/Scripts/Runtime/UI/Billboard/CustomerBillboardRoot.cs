using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Pure UI Toolkit world-space billboard component.
    /// Manages UIDocument creation, panel settings, and billboarding rotation.
    /// </summary>
    public class CustomerBillboardRoot : MonoBehaviour
    {
        [Header("Billboard Settings")]
        [SerializeField] private float billboardScale = 0.005f; // Small scale for UI Toolkit pixel unit mapping
        [SerializeField] private Vector3 panelOffset = new Vector3(0f, 2.0f, 0f);
        [SerializeField] private PanelSettings panelSettings;

        private GameObject m_billboardGO;
        private UIDocument m_uiDocument;
        private VisualElement m_root;
        private VisualTreeAsset m_customUxml;

        public VisualElement RootElement => m_root;

        /// <summary>
        /// Optional runtime override for UXML layout asset.
        /// </summary>
        public void SetUXMLSource(VisualTreeAsset uxml)
        {
            m_customUxml = uxml;
        }


        public void Initialize()
        {
            // 1. Create Billboard GameObject
            m_billboardGO = new GameObject("Billboard");
            m_billboardGO.transform.SetParent(transform, false);
            m_billboardGO.transform.localPosition = panelOffset;
            m_billboardGO.transform.localScale = Vector3.one * billboardScale;

            // 2. Add UI Toolkit UIDocument (NO Canvas component needed)
            m_uiDocument = m_billboardGO.AddComponent<UIDocument>();

            // 3. Assign PanelSettings (Required by UI Toolkit)
            if (panelSettings != null)
            {
                m_uiDocument.panelSettings = panelSettings;
            }
            else
            {
                m_uiDocument.panelSettings = Resources.Load<PanelSettings>("DefaultPanelSettings");
            }

            // 4. Load VisualTreeAsset (UXML)
            VisualTreeAsset uxml = m_customUxml != null
                ? m_customUxml

                : Resources.Load<VisualTreeAsset>("patience_bar_panel");

            if (uxml == null)
            {
                Debug.LogError("[CustomerBillboardRoot] UXML asset not found or assigned.", gameObject);
                return;
            }

            m_uiDocument.visualTreeAsset = uxml;
            m_root = m_uiDocument.rootVisualElement;

            if (m_root == null)
            {
                Debug.LogError("[CustomerBillboardRoot] rootVisualElement is null after visualTreeAsset assignment.", gameObject);
                return;
            }

            // 5. Apply USS Stylesheets
            var variables = Resources.Load<StyleSheet>("Stylesheets/_bb_variables");
            var progressStyles = Resources.Load<StyleSheet>("Stylesheets/b_bb_progress");
            if (variables != null) m_root.styleSheets.Add(variables);
            if (progressStyles != null) m_root.styleSheets.Add(progressStyles);
        }

        private void LateUpdate()
        {
            if (Camera.main != null && m_billboardGO != null)
            {
                // Align panel rotation to face camera forward
                m_billboardGO.transform.rotation = Quaternion.LookRotation(-Camera.main.transform.forward);
            }
        }

        public GameObject GetSlot(string name)
        {
            return m_billboardGO?.transform.Find(name)?.gameObject;
        }
    }
}
