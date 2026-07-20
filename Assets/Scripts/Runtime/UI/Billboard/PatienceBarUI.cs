using Blocks.Gameplay.Customers;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Component slot for patience progress bar.
    /// Subscribes to CustomerPatience.OnPatienceChanged, drives fill width + color via USS class toggle.
    /// </summary>
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class PatienceBarUI : MonoBehaviour
    {
        private VisualElement m_fillElement;
        private Label m_label;
        private CustomerPatience m_patienceSource;

        private void Start()
        {
            m_patienceSource = GetComponentInParent<CustomerPatience>();
            if (m_patienceSource == null)
            {
                Debug.LogError("[PatienceBarUI] No CustomerPatience found on parent chain.", gameObject);
                return;
            }

            var root = GetComponent<CustomerBillboardRoot>();
            if (root == null || root.RootElement == null)
            {
                Debug.LogError("[PatienceBarUI] Billboard not initialized. Call CustomerBillboardRoot.Initialize() first.", gameObject);
                return;
            }

            // Query elements from UXML visual tree
            m_label = root.RootElement.Q<Label>("bbLabel");
            m_fillElement = root.RootElement.Q<VisualElement>("bbFill");

            if (m_fillElement == null)
                Debug.LogWarning("[PatienceBarUI] bbFill VisualElement not found.", gameObject);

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

        private void ApplyVisuals(float current, float max)
        {
            float progress = Mathf.Clamp01(current / max);

            if (m_fillElement != null)
            {
                m_fillElement.style.width = new Length(100f * progress, LengthUnit.Percent);

                string successClass = "bb-progress-bar-fill--success";
                string warningClass = "bb-progress-bar-fill--warning";
                string dangerClass = "bb-progress-bar-fill--danger";

                m_fillElement.RemoveFromClassList(successClass);
                m_fillElement.RemoveFromClassList(warningClass);
                m_fillElement.RemoveFromClassList(dangerClass);

                if (progress > 0.6f)
                    m_fillElement.AddToClassList(successClass);
                else if (progress >= 0.3f)
                    m_fillElement.AddToClassList(warningClass);
                else
                    m_fillElement.AddToClassList(dangerClass);
            }

            if (m_label != null)
                m_label.text = $"Patience: {Mathf.RoundToInt(progress * 100f)}%";
        }
    }
}
