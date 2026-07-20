using UnityEngine;
using UnityEngine.UIElements;
using Blocks.Gameplay.Customers;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Component slot for patience progress bar.
    /// Subscribes to CustomerPatience.OnPatienceChanged, drives fill width + color state.
    /// </summary>
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class PatienceBarUI : MonoBehaviour
    {
        private VisualElement m_fill;
        private Label m_label;
        private CustomerPatience m_patienceSource;

        private void Awake()
        {
            m_patienceSource = GetComponentInParent<CustomerPatience>();
            if (m_patienceSource == null)
            {
                Debug.LogError("[PatienceBarUI] No CustomerPatience found on parent chain.", gameObject);
                return;
            }

            var root = GetComponent<CustomerBillboardRoot>();
            if (root == null || root.RootVisualElement == null)
            {
                Debug.LogError("[PatienceBarUI] Billboard not initialized. Call CustomerBillboardRoot.Initialize() first.", gameObject);
                return;
            }

            m_fill = root.GetSlot("bbFill");
            m_label = root.GetSlot("bbLabel") as Label;

            if (m_fill == null)
                Debug.LogWarning("[PatienceBarUI] bbFill element not found in UXML.", gameObject);

            m_patienceSource.OnPatienceChanged += OnPatienceChanged;

            // Initialize with current value
            ApplyVisuals(m_patienceSource.CurrentPatience, m_patienceSource.MaxPatience);
        }

        private void OnDestroy()
        {
            if (m_patienceSource != null)
                m_patienceSource.OnPatienceChanged -= OnPatienceChanged;
        }

        private void OnPatienceChanged(CustomerPatience.PatienceData data)
        {
            ApplyVisuals(data.current, data.max);
        }

        /// <summary>
        /// Reactive setter: update bar from external callers.
        /// </summary>
        public void SetPatience(float current, float max)
        {
            ApplyVisuals(current, max);
        }

        private void ApplyVisuals(float current, float max)
        {
            float progress = Mathf.Clamp01(current / max);

            if (m_fill != null)
                m_fill.style.width = new Length(progress * 100f, LengthUnit.Percent);

            // Color state classes
            if (m_fill != null)
            {
                m_fill.RemoveFromClassList("bb-progress-bar-fill--success");
                m_fill.RemoveFromClassList("bb-progress-bar-fill--warning");
                m_fill.RemoveFromClassList("bb-progress-bar-fill--danger");

                if (progress > 0.6f)
                    m_fill.AddToClassList("bb-progress-bar-fill--success");
                else if (progress >= 0.3f)
                    m_fill.AddToClassList("bb-progress-bar-fill--warning");
                else
                    m_fill.AddToClassList("bb-progress-bar-fill--danger");
            }

            if (m_label != null)
                m_label.text = $"Patience: {Mathf.RoundToInt(progress * 100f)}%";
        }
    }
}
