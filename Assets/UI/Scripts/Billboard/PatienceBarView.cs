using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    public class PatienceBarView
    {
        private const float HighThreshold = 66f;
        private const float MediumThreshold = 33f;

        private readonly ProgressBar m_progressBar;
        private readonly VisualElement m_progressFillElement;

        public PatienceBarView(VisualElement root)
        {
            m_progressBar = root?.Q<ProgressBar>("patiencebar");
            if (m_progressBar != null)
            {
                m_progressFillElement = m_progressBar.Q(className: ProgressBar.progressUssClassName);
            }
        }

        public void UpdateVisuals(float current, float max)
        {
            if (m_progressBar == null || max <= 0f) return;

            float progress = Mathf.Clamp01(current / max);
            float percentage = progress * 100f;

            m_progressBar.value = percentage;
            m_progressBar.title = $"{Mathf.RoundToInt(percentage)}%";

            if (m_progressFillElement == null) return;

            m_progressFillElement.RemoveFromClassList(UIConstants.BbSuccess);
            m_progressFillElement.RemoveFromClassList(UIConstants.BbWarning);
            m_progressFillElement.RemoveFromClassList(UIConstants.BbDanger);

            if (percentage > HighThreshold)
            {
                m_progressFillElement.AddToClassList(UIConstants.BbSuccess);
            }
            else if (percentage >= MediumThreshold)
            {
                m_progressFillElement.AddToClassList(UIConstants.BbWarning);
            }
            else
            {
                m_progressFillElement.AddToClassList(UIConstants.BbDanger);
            }
        }

        public void HidePatienceBar() => m_progressBar?.AddToClassList(UIConstants.InvisibleClass);
        public void ShowPatienceBar() => m_progressBar?.RemoveFromClassList(UIConstants.InvisibleClass);
    }
}