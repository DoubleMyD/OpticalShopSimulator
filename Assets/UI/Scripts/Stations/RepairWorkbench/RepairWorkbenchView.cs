using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.RepairWorkbench.UI
{
    /// <summary>
    /// View component binding RepairWorkbenchOverlay.uxml UI elements for the 3 GDD micro-tasks.
    /// Exposes presentation API and user click events to RepairWorkbenchPresenter.
    /// </summary>
    public class RepairWorkbenchView : MonoBehaviour
    {
        [SerializeField] private UIDocument m_uiDocument;

        private VisualElement m_mainPanel;
        private Label m_taskTitleLabel;
        private Label m_instructionLabel;

        // Task 1: Loose Screw
        private VisualElement m_looseScrewContainer;
        private VisualElement m_screwTargetZone;
        private VisualElement m_screwFillBar;
        private Label m_screwValueLabel;

        // Task 2: Bent Frame
        private VisualElement m_bentFrameContainer;
        private VisualElement m_dialCenterZone;
        private VisualElement m_dialNeedle;

        // Task 3: Broken Arm
        private VisualElement m_brokenArmContainer;
        private Button m_armOptionButton0;
        private Button m_armOptionButton1;
        private Button m_armOptionButton2;

        // General
        private Label m_repairStatusBanner;
        private Button m_stopButton;

        public event Action<int> OnArmOptionSelected;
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

            if (m_armOptionButton0 != null) m_armOptionButton0.clicked += () => HandleArmOption(0);
            if (m_armOptionButton1 != null) m_armOptionButton1.clicked += () => HandleArmOption(1);
            if (m_armOptionButton2 != null) m_armOptionButton2.clicked += () => HandleArmOption(2);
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

            m_mainPanel = root.Q<VisualElement>("repairWorkbenchPanel");
            m_taskTitleLabel = root.Q<Label>("taskTitleLabel");
            m_instructionLabel = root.Q<Label>("instructionLabel");

            m_looseScrewContainer = root.Q<VisualElement>("looseScrewContainer");
            m_screwTargetZone = root.Q<VisualElement>("screwTargetZone");
            m_screwFillBar = root.Q<VisualElement>("screwFillBar");
            m_screwValueLabel = root.Q<Label>("screwValueLabel");

            m_bentFrameContainer = root.Q<VisualElement>("bentFrameContainer");
            m_dialCenterZone = root.Q<VisualElement>("dialCenterZone");
            m_dialNeedle = root.Q<VisualElement>("dialNeedle");

            m_brokenArmContainer = root.Q<VisualElement>("brokenArmContainer");
            m_armOptionButton0 = root.Q<Button>("armOptionButton0");
            m_armOptionButton1 = root.Q<Button>("armOptionButton1");
            m_armOptionButton2 = root.Q<Button>("armOptionButton2");

            m_repairStatusBanner = root.Q<Label>("repairStatusBanner");
            m_stopButton = root.Q<Button>("stopRepairButton");
        }

        public void SetVisible(bool isVisible)
        {
            if (m_mainPanel == null) return;

            if (isVisible)
                m_mainPanel.RemoveFromClassList(UIConstants.InvisibleClass);
            else
                m_mainPanel.AddToClassList(UIConstants.InvisibleClass);
        }

        public void ShowTask(RepairTaskType taskType)
        {
            HideAllTaskContainers();

            switch (taskType)
            {
                case RepairTaskType.LooseScrew:
                    if (m_taskTitleLabel != null) m_taskTitleLabel.text = "Task: Loose Screw Temple";
                    if (m_instructionLabel != null) m_instructionLabel.text = "Hold [E] to tighten screw, release in GREEN zone";
                    m_looseScrewContainer?.RemoveFromClassList(UIConstants.HiddenClass);
                    break;

                case RepairTaskType.BentFrame:
                    if (m_taskTitleLabel != null) m_taskTitleLabel.text = "Task: Bent Frame Alignment";
                    if (m_instructionLabel != null) m_instructionLabel.text = "Press [Space] when the needle aligns with the CENTER zone";
                    m_bentFrameContainer?.RemoveFromClassList(UIConstants.HiddenClass);
                    break;

                case RepairTaskType.BrokenArm:
                    if (m_taskTitleLabel != null) m_taskTitleLabel.text = "Task: Broken Arm Replacement";
                    if (m_instructionLabel != null) m_instructionLabel.text = "Pick the matching replacement arm from the tray (Press [1]-[3] or click)";
                    m_brokenArmContainer?.RemoveFromClassList(UIConstants.HiddenClass);
                    break;
            }
        }

        private void HideAllTaskContainers()
        {
            m_looseScrewContainer?.AddToClassList(UIConstants.HiddenClass);
            m_bentFrameContainer?.AddToClassList(UIConstants.HiddenClass);
            m_brokenArmContainer?.AddToClassList(UIConstants.HiddenClass);
        }

        public void UpdateScrewProgress(float fill01, float minTarget, float maxTarget)
        {
            float fillPct = Mathf.Clamp01(fill01) * 100f;
            if (m_screwFillBar != null)
                m_screwFillBar.style.width = Length.Percent(fillPct);

            if (m_screwTargetZone != null)
            {
                m_screwTargetZone.style.left = Length.Percent(minTarget * 100f);
                m_screwTargetZone.style.width = Length.Percent((maxTarget - minTarget) * 100f);
            }

            if (m_screwValueLabel != null)
            {
                if (fill01 <= 0f)
                    m_screwValueLabel.text = "Hold [E] to Tighten";
                else if (fill01 >= minTarget && fill01 <= maxTarget)
                    m_screwValueLabel.text = "INSIDE GREEN ZONE! Release [E] now!";
                else
                    m_screwValueLabel.text = $"Tightening: {fillPct:F0}%";
            }
        }

        public void UpdateNeedlePosition(float needlePosition, float tolerance)
        {
            // needlePosition is in range [-1, 1] -> map to [0, 100]%
            float normalized = Mathf.Clamp01((needlePosition + 1f) * 0.5f);
            if (m_dialNeedle != null)
                m_dialNeedle.style.left = Length.Percent(normalized * 100f);

            // center zone is around center 0.0 with tolerance half-width
            if (m_dialCenterZone != null)
            {
                float zoneMin = Mathf.Clamp01((0.5f - (tolerance * 0.5f)));
                float zoneWidth = Mathf.Clamp01(tolerance);
                m_dialCenterZone.style.left = Length.Percent(zoneMin * 100f);
                m_dialCenterZone.style.width = Length.Percent(zoneWidth * 100f);
            }
        }

        public void SetArmOptions(string[] options)
        {
            if (options == null) return;

            if (m_armOptionButton0 != null && options.Length > 0)
                m_armOptionButton0.text = $"1: {options[0]}";

            if (m_armOptionButton1 != null && options.Length > 1)
                m_armOptionButton1.text = $"2: {options[1]}";

            if (m_armOptionButton2 != null && options.Length > 2)
                m_armOptionButton2.text = $"3: {options[2]}";
        }

        public void ShowResultBanner(string message, bool isSuccess)
        {
            if (m_repairStatusBanner == null) return;

            m_repairStatusBanner.text = message;
            m_repairStatusBanner.RemoveFromClassList(UIConstants.HiddenClass);
            m_repairStatusBanner.RemoveFromClassList("repair-status-banner--success");
            m_repairStatusBanner.RemoveFromClassList("repair-status-banner--fail");

            if (isSuccess)
                m_repairStatusBanner.AddToClassList("repair-status-banner--success");
            else
                m_repairStatusBanner.AddToClassList("repair-status-banner--fail");
        }

        public void HideResultBanner()
        {
            if (m_repairStatusBanner == null) return;
            m_repairStatusBanner.AddToClassList(UIConstants.HiddenClass);
        }

        private void HandleArmOption(int index) => OnArmOptionSelected?.Invoke(index);
        private void HandleStop() => OnStopClicked?.Invoke();
    }
}
