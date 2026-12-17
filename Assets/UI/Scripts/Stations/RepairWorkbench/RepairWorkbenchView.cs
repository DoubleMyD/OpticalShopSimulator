using System;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using UnityEngine.UIElements;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Stations.RepairWorkbench.UI
{
    /// <summary>
    /// View component binding RepairWorkbenchOverlay.uxml UI elements for the 3 GDD micro-tasks,
    /// Two-Strike attempts, bullseye zones, T2 Ultrasonic indicator, and 6-arm Bench Parts Caddy
    /// using centralized English <see cref="UiStringKeys"/>.
    /// </summary>
    public class RepairWorkbenchView : MonoBehaviour
    {
        private const int MaxArmButtons = 6;

        [SerializeField] private UIDocument m_uiDocument;

        private VisualElement m_mainPanel;
        private Label m_titleLabel;
        private Label m_attemptLabel;
        private Label m_taskTitleLabel;
        private Label m_instructionLabel;
        private Label m_controlsHintLabel;

        // Task 1: Loose Screw
        private VisualElement m_looseScrewContainer;
        private VisualElement m_screwTargetZone;
        private VisualElement m_screwBullseyeZone;
        private VisualElement m_screwFillBar;
        private Label m_screwValueLabel;

        // Task 2: Bent Frame
        private VisualElement m_bentFrameContainer;
        private VisualElement m_dialCenterZone;
        private VisualElement m_dialBullseyeZone;
        private VisualElement m_dialNeedle;
        private Label m_bentFrameHintLabel;

        // Task 3: Broken Arm (6-arm Bench Parts Caddy)
        private VisualElement m_brokenArmContainer;
        private VisualElement m_armOptionsContainer;
        private Label m_armCaddyHeaderLabel;
        private readonly Button[] m_armOptionButtons = new Button[MaxArmButtons];
        private readonly Action[] m_armOptionHandlers = new Action[MaxArmButtons];
        private Button m_pinArmButton;

        // General
        private Label m_repairStatusBanner;
        private Button m_stopButton;

        public event Action<int> OnArmOptionSelected;
        public event Action OnPinArmClicked;
        public event Action OnStopClicked;

        private void Awake()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            InitializeArmHandlers();
            BindElements();
            SetVisible(false);
        }

        private void OnEnable()
        {
            InitializeArmHandlers();
            BindElements();

            for (int i = 0; i < MaxArmButtons; i++)
            {
                if (m_armOptionButtons[i] != null)
                {
                    m_armOptionButtons[i].clicked -= m_armOptionHandlers[i];
                    m_armOptionButtons[i].clicked += m_armOptionHandlers[i];
                }
            }

            if (m_pinArmButton != null)
            {
                m_pinArmButton.clicked -= HandlePinArm;
                m_pinArmButton.clicked += HandlePinArm;
            }

            if (m_stopButton != null)
            {
                m_stopButton.clicked -= HandleStop;
                m_stopButton.clicked += HandleStop;
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < MaxArmButtons; i++)
            {
                if (m_armOptionButtons[i] != null && m_armOptionHandlers[i] != null)
                    m_armOptionButtons[i].clicked -= m_armOptionHandlers[i];
            }

            if (m_pinArmButton != null)
                m_pinArmButton.clicked -= HandlePinArm;

            if (m_stopButton != null)
                m_stopButton.clicked -= HandleStop;
        }

        private void InitializeArmHandlers()
        {
            for (int i = 0; i < MaxArmButtons; i++)
            {
                if (m_armOptionHandlers[i] != null) continue;
                int capturedIndex = i;
                m_armOptionHandlers[i] = () => HandleArmOption(capturedIndex);
            }
        }

        private void BindElements()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            if (m_uiDocument == null) return;

            var root = m_uiDocument.rootVisualElement;
            if (root == null) return;

            m_mainPanel = root.Q<VisualElement>("repairWorkbenchPanel");
            m_titleLabel = m_mainPanel?.Q<Label>(className: "repair-title");
            if (m_titleLabel != null)
                m_titleLabel.text = UiStringKeys.StationRepairTitle;

            m_taskTitleLabel = root.Q<Label>("taskTitleLabel");
            m_instructionLabel = root.Q<Label>("instructionLabel");

            m_attemptLabel = root.Q<Label>("repairAttemptLabel");
            if (m_attemptLabel == null && m_mainPanel != null)
            {
                m_attemptLabel = new Label { name = "repairAttemptLabel" };
                m_attemptLabel.AddToClassList("repair-instruction");
                int insertIdx = m_titleLabel != null ? m_mainPanel.IndexOf(m_titleLabel) + 1 : 0;
                m_mainPanel.Insert(insertIdx, m_attemptLabel);
            }

            m_looseScrewContainer = root.Q<VisualElement>("looseScrewContainer");
            m_screwTargetZone = root.Q<VisualElement>("screwTargetZone");
            m_screwFillBar = root.Q<VisualElement>("screwFillBar");
            m_screwValueLabel = root.Q<Label>("screwValueLabel");
            if (m_screwTargetZone != null && m_screwTargetZone.parent != null)
            {
                m_screwBullseyeZone = m_screwTargetZone.parent.Q<VisualElement>("screwBullseyeZone");
                if (m_screwBullseyeZone == null)
                {
                    m_screwBullseyeZone = new VisualElement { name = "screwBullseyeZone" };
                    m_screwBullseyeZone.style.position = Position.Absolute;
                    m_screwBullseyeZone.style.top = 0;
                    m_screwBullseyeZone.style.bottom = 0;
                    m_screwBullseyeZone.style.backgroundColor = new Color(0.2f, 0.95f, 0.45f, 0.55f);
                    m_screwTargetZone.parent.Insert(m_screwTargetZone.parent.IndexOf(m_screwTargetZone) + 1, m_screwBullseyeZone);
                }
            }

            m_bentFrameContainer = root.Q<VisualElement>("bentFrameContainer");
            m_dialCenterZone = root.Q<VisualElement>("dialCenterZone");
            m_dialNeedle = root.Q<VisualElement>("dialNeedle");
            if (m_dialCenterZone != null && m_dialCenterZone.parent != null)
            {
                m_dialBullseyeZone = m_dialCenterZone.parent.Q<VisualElement>("dialBullseyeZone");
                if (m_dialBullseyeZone == null)
                {
                    m_dialBullseyeZone = new VisualElement { name = "dialBullseyeZone" };
                    m_dialBullseyeZone.style.position = Position.Absolute;
                    m_dialBullseyeZone.style.top = 0;
                    m_dialBullseyeZone.style.bottom = 0;
                    m_dialBullseyeZone.style.backgroundColor = new Color(0.2f, 0.95f, 0.45f, 0.55f);
                    m_dialCenterZone.parent.Insert(m_dialCenterZone.parent.IndexOf(m_dialCenterZone) + 1, m_dialBullseyeZone);
                }
            }
            if (m_bentFrameContainer != null)
            {
                m_bentFrameHintLabel = m_bentFrameContainer.Q<Label>(className: "cutter-controls-hint");
            }

            m_brokenArmContainer = root.Q<VisualElement>("brokenArmContainer");
            m_armOptionsContainer = root.Q<VisualElement>("armOptionsContainer");
            if (m_brokenArmContainer != null)
            {
                m_armCaddyHeaderLabel = m_brokenArmContainer.Q<Label>(className: "cutter-controls-hint");
                if (m_armCaddyHeaderLabel != null)
                    m_armCaddyHeaderLabel.text = UiStringKeys.StationRepairBrokenArmCaddyHeader;
            }

            for (int i = 0; i < MaxArmButtons; i++)
            {
                var btn = root.Q<Button>($"armOptionButton{i}");
                if (btn == null && m_armOptionsContainer != null)
                {
                    btn = new Button { name = $"armOptionButton{i}" };
                    btn.AddToClassList("arm-option-btn");
                    m_armOptionsContainer.Add(btn);
                }
                m_armOptionButtons[i] = btn;
            }

            if (m_brokenArmContainer != null)
            {
                m_pinArmButton = root.Q<Button>("pinSelectedArmButton");
                if (m_pinArmButton == null)
                {
                    m_pinArmButton = new Button { name = "pinSelectedArmButton", text = UiStringKeys.StationRepairArmPinButton };
                    m_pinArmButton.AddToClassList("btn");
                    m_brokenArmContainer.Add(m_pinArmButton);
                }
                else
                {
                    m_pinArmButton.text = UiStringKeys.StationRepairArmPinButton;
                }
            }

            m_repairStatusBanner = root.Q<Label>("repairStatusBanner");
            m_stopButton = root.Q<Button>("stopRepairButton");
            if (m_stopButton != null)
                m_stopButton.text = UiStringKeys.StationRepairCancelButton;

            if (m_mainPanel != null && m_mainPanel.childCount > 0)
            {
                m_controlsHintLabel = m_mainPanel[m_mainPanel.childCount - 1] as Label;
                if (m_controlsHintLabel != null)
                    m_controlsHintLabel.text = UiStringKeys.StationRepairControlsHint;
            }
        }

        public void SetVisible(bool isVisible)
        {
            if (m_mainPanel == null) return;

            if (isVisible)
                m_mainPanel.RemoveFromClassList(UIConstants.InvisibleClass);
            else
                m_mainPanel.AddToClassList(UIConstants.InvisibleClass);
        }

        public void UpdateAttemptHeader(int attemptsRemaining, bool hasRepairBenchT2)
        {
            if (m_attemptLabel == null) return;

            int currentAttempt = Math.Clamp(DomainRepairSession.MAX_ATTEMPTS - attemptsRemaining + 1, 1, DomainRepairSession.MAX_ATTEMPTS);
            string attemptPart = string.Format(UiStringKeys.StationRepairAttemptFormat, currentAttempt);
            string tierPart = hasRepairBenchT2 ? UiStringKeys.StationRepairTier2Tag : UiStringKeys.StationRepairTier1Tag;
            m_attemptLabel.text = $"{attemptPart} | {tierPart}";
        }

        public void ShowTask(DomainRepairTaskType taskType, TempleArmSide requiredSide = TempleArmSide.Left, TempleArmColor requiredColor = TempleArmColor.Black)
        {
            HideAllTaskContainers();

            switch (taskType)
            {
                case DomainRepairTaskType.LooseScrew:
                    if (m_taskTitleLabel != null) m_taskTitleLabel.text = UiStringKeys.StationRepairTaskLooseScrew;
                    if (m_instructionLabel != null) m_instructionLabel.text = UiStringKeys.StationRepairInstrLooseScrew;
                    m_looseScrewContainer?.RemoveFromClassList(UIConstants.HiddenClass);
                    break;

                case DomainRepairTaskType.BentFrame:
                    if (m_taskTitleLabel != null) m_taskTitleLabel.text = UiStringKeys.StationRepairTaskBentFrame;
                    if (m_instructionLabel != null) m_instructionLabel.text = string.Format(UiStringKeys.StationRepairInstrBentFrameFormat, 1);
                    if (m_bentFrameHintLabel != null) m_bentFrameHintLabel.text = string.Format(UiStringKeys.StationRepairInstrBentFrameFormat, 1);
                    m_bentFrameContainer?.RemoveFromClassList(UIConstants.HiddenClass);
                    break;

                case DomainRepairTaskType.BrokenArm:
                    if (m_taskTitleLabel != null) m_taskTitleLabel.text = UiStringKeys.StationRepairTaskBrokenArm;
                    if (m_instructionLabel != null)
                    {
                        m_instructionLabel.text = string.Format(
                            UiStringKeys.StationRepairInstrBrokenArmFormat,
                            RepairWorkbenchSession.FormatArmSide(requiredSide),
                            RepairWorkbenchSession.FormatArmColor(requiredColor));
                    }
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

        public void UpdateScrewProgress(float torque01, float greenMin, float greenMax, float bullseyeMin, float bullseyeMax)
        {
            float fillPct = Mathf.Clamp01(torque01) * 100f;
            if (m_screwFillBar != null)
                m_screwFillBar.style.width = Length.Percent(fillPct);

            if (m_screwTargetZone != null)
            {
                m_screwTargetZone.style.left = Length.Percent(greenMin * 100f);
                m_screwTargetZone.style.width = Length.Percent(Mathf.Max(0f, greenMax - greenMin) * 100f);
            }

            if (m_screwBullseyeZone != null)
            {
                m_screwBullseyeZone.style.left = Length.Percent(bullseyeMin * 100f);
                m_screwBullseyeZone.style.width = Length.Percent(Mathf.Max(0f, bullseyeMax - bullseyeMin) * 100f);
            }

            if (m_screwValueLabel != null)
            {
                if (torque01 <= 0f)
                    m_screwValueLabel.text = UiStringKeys.StationRepairScrewHoldPrompt;
                else if (torque01 >= bullseyeMin && torque01 <= bullseyeMax)
                    m_screwValueLabel.text = UiStringKeys.StationRepairScrewInBullseye;
                else if (torque01 >= greenMin && torque01 <= greenMax)
                    m_screwValueLabel.text = UiStringKeys.StationRepairScrewInGreen;
                else if (torque01 > greenMax)
                    m_screwValueLabel.text = UiStringKeys.StationRepairScrewOverTorque;
                else
                    m_screwValueLabel.text = string.Format(UiStringKeys.StationRepairScrewProgressFormat, fillPct);
            }
        }

        public void UpdateNeedlePosition(float needleAngleDegrees, float greenHalfAngle, float bullseyeHalfAngle, int currentPass)
        {
            float maxAngle = DomainRepairSession.BENT_FRAME_MAX_ANGLE_DEGREES;
            float normalized = Mathf.Clamp01((needleAngleDegrees / maxAngle + 1f) * 0.5f);
            if (m_dialNeedle != null)
                m_dialNeedle.style.left = Length.Percent(normalized * 100f);

            if (m_dialCenterZone != null)
            {
                float halfNorm = Mathf.Clamp01(greenHalfAngle / (2f * maxAngle));
                m_dialCenterZone.style.left = Length.Percent((0.5f - halfNorm) * 100f);
                m_dialCenterZone.style.width = Length.Percent(halfNorm * 200f);
            }

            if (m_dialBullseyeZone != null)
            {
                float bullHalfNorm = Mathf.Clamp01(bullseyeHalfAngle / (2f * maxAngle));
                m_dialBullseyeZone.style.left = Length.Percent((0.5f - bullHalfNorm) * 100f);
                m_dialBullseyeZone.style.width = Length.Percent(bullHalfNorm * 200f);
            }

            string passText = string.Format(UiStringKeys.StationRepairInstrBentFrameFormat, currentPass);
            if (m_instructionLabel != null) m_instructionLabel.text = passText;
            if (m_bentFrameHintLabel != null) m_bentFrameHintLabel.text = passText;
        }

        public void SetBrokenArmOptions(BrokenArmCaddyOption[] options, int selectedIndex)
        {
            if (options == null) return;

            for (int i = 0; i < m_armOptionButtons.Length; i++)
            {
                var btn = m_armOptionButtons[i];
                if (btn == null) continue;

                if (i < options.Length)
                {
                    btn.RemoveFromClassList(UIConstants.HiddenClass);
                    btn.text = $"{i + 1}: {options[i].DisplayLabel}";
                }
                else
                {
                    btn.AddToClassList(UIConstants.HiddenClass);
                }
            }

            SetSelectedArmIndex(selectedIndex);
        }

        public void SetSelectedArmIndex(int selectedIndex)
        {
            for (int i = 0; i < m_armOptionButtons.Length; i++)
            {
                var btn = m_armOptionButtons[i];
                if (btn == null) continue;

                bool isSelected = i == selectedIndex;
                btn.style.borderTopWidth = isSelected ? 2 : 1;
                btn.style.borderBottomWidth = isSelected ? 2 : 1;
                btn.style.borderLeftWidth = isSelected ? 2 : 1;
                btn.style.borderRightWidth = isSelected ? 2 : 1;
                btn.style.borderTopColor = isSelected ? new Color(0.4f, 0.95f, 0.6f) : new Color(1f, 1f, 1f, 0.3f);
                btn.style.borderBottomColor = isSelected ? new Color(0.4f, 0.95f, 0.6f) : new Color(1f, 1f, 1f, 0.3f);
                btn.style.borderLeftColor = isSelected ? new Color(0.4f, 0.95f, 0.6f) : new Color(1f, 1f, 1f, 0.3f);
                btn.style.borderRightColor = isSelected ? new Color(0.4f, 0.95f, 0.6f) : new Color(1f, 1f, 1f, 0.3f);
            }

            if (m_pinArmButton != null)
                m_pinArmButton.SetEnabled(selectedIndex >= 0);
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
        private void HandlePinArm() => OnPinArmClicked?.Invoke();
        private void HandleStop() => OnStopClicked?.Invoke();
    }
}
