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
        //private VisualElement m_toleranceRing;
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
            //m_toleranceRing = root.Q<VisualElement>("toleranceRing");
            m_confirmButton = root.Q<Button>("confirmButton");
            m_stopButton = root.Q<Button>("stopButton");

            SetVisible(false);
        }

        private void OnEnable()
        {
            if (m_uidocument == null)
                m_uidocument = GetComponent<UIDocument>();

            var root = m_uidocument.rootVisualElement;
            m_mainPanel ??= root.Q<VisualElement>("eyeTestPanel");
            m_valueLabel ??= root.Q<Label>("lensValue");
            //m_toleranceRing ??= root.Q<VisualElement>("toleranceRing");
            m_confirmButton ??= root.Q<Button>("confirmButton");
            m_stopButton ??= root.Q<Button>("stopButton");

            if (m_mainPanel == null) Debug.LogError("EyeTestView: Main panel not found");
            if (m_valueLabel == null) Debug.LogError("EyeTestView: Value label not found");
            //if (m_toleranceRing == null) Debug.LogError("EyeTestView: Tolerance ring not found");
            if (m_confirmButton == null) Debug.LogError("EyeTestView: Confirm button not found");
            if (m_stopButton == null) Debug.LogError("EyeTestView: Stop button not found");

            SetVisible(false);

            if (m_confirmButton != null) m_confirmButton.clicked += HandleConfirm;
            if (m_stopButton != null) m_stopButton.clicked += HandleStop;
        }

        private void OnDisable()
        {
            m_confirmButton.clicked -= HandleConfirm;
            m_stopButton.clicked -= HandleStop;
        }

        public void SetVisible(bool isVisible)
        {
            if (isVisible)
            {
                m_mainPanel.RemoveFromClassList(UIConstants.HiddenClass);
            }
            else
            {
                m_mainPanel.AddToClassList(UIConstants.HiddenClass);
            }
        }

        public void SetLensValueText(string text)
        {
            m_valueLabel.text = text;
        }

        public void SetRingState(string statusClass)
        {
            /*
            m_toleranceRing.RemoveFromClassList(UIConstants.RingSuccess);
            m_toleranceRing.RemoveFromClassList(UIConstants.RingWarning);
            m_toleranceRing.RemoveFromClassList(UIConstants.RingDanger);

            m_toleranceRing.AddToClassList(statusClass);
            */
        }

        private void HandleConfirm() => OnConfirmClicked?.Invoke();
        private void HandleStop() => OnStopClicked?.Invoke();
    }
}