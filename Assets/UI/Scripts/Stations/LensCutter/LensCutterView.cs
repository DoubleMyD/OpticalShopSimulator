using System;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.LensCutter.UI
{
    /// <summary>
    /// View component binding LensCutterOverlay.uxml UI elements.
    /// Exposes presentation API and user click events to LensCutterPresenter.
    /// </summary>
    public class LensCutterView : MonoBehaviour
    {
        [SerializeField] private UIDocument m_uiDocument;

        private VisualElement m_mainPanel;
        private Label m_materialInfoLabel;
        private Label m_progressValueLabel;
        private VisualElement m_progressBarFill;
        private Label m_stressValueLabel;
        private VisualElement m_stressBarFill;
        private Label m_patiencePausedLabel;
        private Label m_dampingLabel;
        private Label m_statusBanner;
        private Button m_stopButton;

        public event Action OnStopClicked;

        private void Awake()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            BindElements();
            SetVisible(false);
        }

        private void OnEnable()
        {
            BindElements();
            if (m_stopButton != null) m_stopButton.clicked += HandleStop;
        }

        private void OnDisable()
        {
            if (m_stopButton != null) m_stopButton.clicked -= HandleStop;
        }

        private void BindElements()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            if (m_uiDocument == null) return;

            var root = m_uiDocument.rootVisualElement;
            if (root == null) return;

            m_mainPanel = root.Q<VisualElement>("lensCutterPanel");
            m_materialInfoLabel = root.Q<Label>("materialInfoLabel");
            m_progressValueLabel = root.Q<Label>("progressValueLabel");
            m_progressBarFill = root.Q<VisualElement>("progressBarFill");
            m_stressValueLabel = root.Q<Label>("stressValueLabel");
            m_stressBarFill = root.Q<VisualElement>("stressBarFill");
            m_patiencePausedLabel = root.Q<Label>("patiencePausedLabel");
            m_dampingLabel = root.Q<Label>("dampingLabel");
            m_statusBanner = root.Q<Label>("statusBanner");
            m_stopButton = root.Q<Button>("stopCutterButton");

            if (m_patiencePausedLabel != null)
                m_patiencePausedLabel.text = UiStringKeys.StationCutterPatiencePaused;
        }

        public void SetVisible(bool isVisible)
        {
            if (m_mainPanel == null) return;

            if (isVisible)
                m_mainPanel.RemoveFromClassList(UIConstants.InvisibleClass);
            else
                m_mainPanel.AddToClassList(UIConstants.InvisibleClass);
        }

        public void SetProgress(float progress01)
        {
            float pct = Mathf.Clamp01(progress01) * 100f;
            if (m_progressValueLabel != null)
                m_progressValueLabel.text = $"{pct:F0}%";

            if (m_progressBarFill != null)
                m_progressBarFill.style.width = Length.Percent(pct);
        }

        public void SetStress(float stress01, bool hasStressBar = true)
        {
            if (!hasStressBar)
            {
                if (m_stressValueLabel != null)
                    m_stressValueLabel.text = UiStringKeys.StationCutterTier1NoStress;
                if (m_stressBarFill != null)
                {
                    m_stressBarFill.style.width = Length.Percent(0f);
                    m_stressBarFill.RemoveFromClassList("cutter-bar-fill--stress-mid");
                    m_stressBarFill.RemoveFromClassList("cutter-bar-fill--stress-high");
                    m_stressBarFill.AddToClassList("cutter-bar-fill--stress-low");
                }
                return;
            }

            float pct = Mathf.Clamp01(stress01) * 100f;
            if (m_stressValueLabel != null)
                m_stressValueLabel.text = $"{pct:F0}%";

            if (m_stressBarFill != null)
            {
                m_stressBarFill.style.width = Length.Percent(pct);

                m_stressBarFill.RemoveFromClassList("cutter-bar-fill--stress-low");
                m_stressBarFill.RemoveFromClassList("cutter-bar-fill--stress-mid");
                m_stressBarFill.RemoveFromClassList("cutter-bar-fill--stress-high");

                if (pct > 75f)
                    m_stressBarFill.AddToClassList("cutter-bar-fill--stress-high");
                else if (pct > 45f)
                    m_stressBarFill.AddToClassList("cutter-bar-fill--stress-mid");
                else
                    m_stressBarFill.AddToClassList("cutter-bar-fill--stress-low");
            }
        }

        public void SetBraking(bool isBraking)
        {
            if (m_dampingLabel == null) return;

            if (isBraking)
            {
                m_dampingLabel.text = UiStringKeys.StationCutterBrakingActive;
                m_dampingLabel.AddToClassList("damping-indicator--active");
            }
            else
            {
                m_dampingLabel.text = UiStringKeys.StationCutterHoldSpaceBrake;
                m_dampingLabel.RemoveFromClassList("damping-indicator--active");
            }
        }

        public void SetMaterialInfo(string info)
        {
            if (m_materialInfoLabel != null)
                m_materialInfoLabel.text = info;
        }

        public void ShowStatusBanner(string message, bool isSuccess)
        {
            if (m_statusBanner == null) return;

            m_statusBanner.text = message;
            m_statusBanner.RemoveFromClassList(UIConstants.HiddenClass);
            m_statusBanner.RemoveFromClassList("cutter-status-banner--success");
            m_statusBanner.RemoveFromClassList("cutter-status-banner--shatter");

            if (isSuccess)
                m_statusBanner.AddToClassList("cutter-status-banner--success");
            else
                m_statusBanner.AddToClassList("cutter-status-banner--shatter");
        }

        public void HideStatusBanner()
        {
            if (m_statusBanner == null) return;
            m_statusBanner.AddToClassList(UIConstants.HiddenClass);
        }

        private void HandleStop() => OnStopClicked?.Invoke();
    }
}

