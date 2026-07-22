using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    public class PatienceBarView
    {
        private readonly ProgressBar m_progressBar;
        private readonly VisualElement m_progressFillElement;

        private readonly List<float> _thresholds = new List<float>()
        {
            66f,
            33f,
            0f
        };

        public PatienceBarView(VisualElement root)
        {
            m_progressBar = root.Q<ProgressBar>("patiencebar");
            if (m_progressBar != null)
            {
                m_progressFillElement = m_progressBar.Q(className: ProgressBar.progressUssClassName);
            }
        }

        public void UpdateVisuals(float current, float max)
        {
            float progress = Mathf.Clamp01(current / max);
            float percentage = progress * 100f;

            if (m_progressBar != null)
            {
                m_progressBar.value = percentage;
                m_progressBar.title = $"{Mathf.RoundToInt(percentage)}%";
            }

            string successClass = UIConstants.BbSuccess;

            string warningClass = UIConstants.BbWarning;

            string dangerClass = UIConstants.BbDanger;

            m_progressFillElement.RemoveFromClassList(successClass);
            m_progressFillElement.RemoveFromClassList(warningClass);
            m_progressFillElement.RemoveFromClassList(dangerClass);


            if (m_progressFillElement != null)
            {
                // Compare against 'percentage' (0-100) instead of 'progress' (0-1)
                if (percentage > _thresholds[0])
                {
                    m_progressFillElement.AddToClassList(successClass);
                }
                else if (percentage >= _thresholds[1])
                {
                    m_progressFillElement.AddToClassList(warningClass);
                }
                else
                {
                    m_progressFillElement.AddToClassList(dangerClass);
                }
            }
        }

        public void HidePatienceBar() => m_progressBar.AddToClassList(UIConstants.HiddenClass);
        public void ShowPatienceBar() => m_progressBar.RemoveFromClassList(UIConstants.HiddenClass);


    }
}