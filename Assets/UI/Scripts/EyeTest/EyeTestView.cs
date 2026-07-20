using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations
{
    public class EyeTestView : MonoBehaviour
    {
        [SerializeField] private UIDocument m_uidocument;

        private VisualElement m_mainPanel;
        private Label m_valueLabel;
        private VisualElement m_toleranceRing;
        private Button m_confirmButton;
        private Button m_stopButton;

        public event Action OnConfirmClicked;
        public event Action OnStopClicked;

        public void Awake()
        {
            if (m_uidocument == null)
                m_uidocument = GetComponent<UIDocument>();

            var root = m_uidocument.rootVisualElement;
            m_mainPanel = root.Q<VisualElement>("eyeTestPanel");
            m_valueLabel = root.Q<Label>("lensValue");
            m_toleranceRing = root.Q<VisualElement>("toleranceRing");
            m_confirmButton = root.Q<Button>("confirmButton");
            m_stopButton = root.Q<Button>("stopButton");

            SetVisible(false);
        }

        private void OnEnable()
        {
            if (m_confirmButton != null) m_confirmButton.clicked += HandleConfirm;
            if (m_stopButton != null) m_stopButton.clicked += HandleStop;
        }

        private void OnDisable()
        {
            if (m_confirmButton != null) m_confirmButton.clicked -= HandleConfirm;
            if (m_stopButton != null) m_stopButton.clicked -= HandleStop;
        }

        public void SetVisible(bool isVisible)
        {
            if (m_mainPanel != null)
                m_mainPanel.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetLensValueText(string text)
        {
            if (m_valueLabel != null) m_valueLabel.text = text;
        }

        public void SetRingState(string statusClass)
        {
            if (m_toleranceRing == null) return;
            m_toleranceRing.RemoveFromClassList("ring-status--success");
            m_toleranceRing.RemoveFromClassList("ring-status--warning");
            m_toleranceRing.RemoveFromClassList("ring-status--danger");

            m_toleranceRing.AddToClassList(statusClass);
        }

        private void HandleConfirm() => OnConfirmClicked?.Invoke();
        private void HandleStop() => OnStopClicked?.Invoke();
    }
}