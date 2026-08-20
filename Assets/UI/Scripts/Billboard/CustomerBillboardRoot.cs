using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Pure UI Toolkit world-space billboard component.
    /// Manages UIDocument creation, panel settings, and billboarding rotation.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class CustomerBillboardRoot : MonoBehaviour
    {
        [Header("Billboard Settings")]
        [SerializeField] private Vector3 panelOffset = new Vector3(0f, 2.0f, 0f);

        private UIDocument m_uiDocument;
        private VisualElement m_root;

        public VisualElement RootElement => m_root;

        public void Initialize()
        {
            // Simply grab the UIDocument already set up on this prefab
            m_uiDocument = GetComponent<UIDocument>();

            if (m_uiDocument == null)
            {
                Debug.LogError("[CustomerBillboardRoot] Missing UIDocument component on " + gameObject.name, gameObject);
                return;
            }

            m_root = m_uiDocument.rootVisualElement;
        }

        private void LateUpdate()
        {
            if (Camera.main != null)
            {
                // Face camera forward
                transform.rotation = Quaternion.LookRotation(Camera.main.transform.forward);
            }
        }
    }
}
