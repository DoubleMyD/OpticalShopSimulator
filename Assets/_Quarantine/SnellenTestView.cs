using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations
{
    public class SnellenTestView : MonoBehaviour
    {
        [SerializeField] private UIDocument m_uidocument;

        private VisualElement m_mainPanel;
        private Label m_valueLabel;
        private Button m_confirmButton;
        private Button m_stopButton;

        public event Action OnConfirmClicked;
        public event Action OnStopClicked;

        public void Awake()
        {
            if (m_uidocument == null)
                m_uidocument = GetComponent<UIDocument>();

            BindElements();
            SetVisible(false);
        }

        private void OnEnable()
        {
            BindElements();
            SetVisible(false);

            if (m_confirmButton != null) m_confirmButton.clicked += HandleConfirm;
            if (m_stopButton != null) m_stopButton.clicked += HandleStop;
        }

        private void OnDisable()
        {
            if (m_confirmButton != null) m_confirmButton.clicked -= HandleConfirm;
            if (m_stopButton != null) m_stopButton.clicked -= HandleStop;
        }

        private void BindElements()
        {
            if (m_uidocument == null)
                m_uidocument = GetComponent<UIDocument>();

            if (m_uidocument == null) return;

            var root = m_uidocument.rootVisualElement;
            m_mainPanel = root?.Q<VisualElement>("eyeTestPanel");
            m_valueLabel = root?.Q<Label>("lensValue");
            m_confirmButton = root?.Q<Button>("confirmButton");
            m_stopButton = root?.Q<Button>("stopButton");
        }

        public void SetVisible(bool isVisible)
        {
            if (m_mainPanel == null) return;

            if (isVisible)
                m_mainPanel.RemoveFromClassList(UIConstants.InvisibleClass);
            else
                m_mainPanel.AddToClassList(UIConstants.InvisibleClass);
        }

        public void SetLensValueText(string text)
        {
            if (m_valueLabel != null)
                m_valueLabel.text = text;
        }

        public void SetRingState(string statusClass)
        {
            // Reserved for tolerance ring visual updates when enabled in UXML
        }

        private void HandleConfirm() => OnConfirmClicked?.Invoke();
        private void HandleStop() => OnStopClicked?.Invoke();
    }
}