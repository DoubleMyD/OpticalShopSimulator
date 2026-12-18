using System;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.SnellenTest.UI
{
    /// <summary>
    /// Declarative UI Toolkit View for the 3-Phase Snellen Trial Frame overlay (GDD §§7.1, 14.2, 20.3).
    /// Binds solely to pre-authored UXML elements in SnellenTestUXML.uxml without procedural visual creation.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SnellenTestView : MonoBehaviour
    {
        private const string SelectedLensClass = "snellen-lens-btn--selected";
        private const string EyeActiveClass = "snellen-eye-box--active";
        private const string EyeOccludedClass = "snellen-eye-box--occluded";

        private static readonly (string name, float value, bool highLevelOnly)[] SphereDefinitions =
        {
            ("sphereBtn_p050", 0.50f, false),
            ("sphereBtn_p100", 1.00f, false),
            ("sphereBtn_p150", 1.50f, false),
            ("sphereBtn_p200", 2.00f, false),
            ("sphereBtn_p250", 2.50f, true),
            ("sphereBtn_p300", 3.00f, true),
            ("sphereBtn_m050", -0.50f, false),
            ("sphereBtn_m100", -1.00f, false),
            ("sphereBtn_m150", -1.50f, false),
            ("sphereBtn_m200", -2.00f, false),
            ("sphereBtn_m250", -2.50f, true),
            ("sphereBtn_m300", -3.00f, true)
        };

        private static readonly (string name, float value)[] CylinderDefinitions =
        {
            ("cylBtn_none", 0.00f),
            ("cylBtn_m050", -0.50f),
            ("cylBtn_m075", -0.75f),
            ("cylBtn_m100", -1.00f),
            ("cylBtn_m125", -1.25f),
            ("cylBtn_m150", -1.50f),
            ("cylBtn_m175", -1.75f),
            ("cylBtn_m200", -2.00f)
        };

        [SerializeField] private UIDocument m_uiDocument;

        private VisualElement m_root;
        private Label m_examTitleLabel;
        private Label m_examPhaseLabel;
        private VisualElement m_odEyeBox;
        private VisualElement m_osEyeBox;
        private Label m_odEyeTitleLabel;
        private Label m_osEyeTitleLabel;
        private Label m_odEyeStateLabel;
        private Label m_osEyeStateLabel;
        private Label m_lensValueLabel;
        private Label m_customerFeedbackLabel;

        private VisualElement m_sphereRackContainer;
        private VisualElement m_cylinderRackContainer;
        private VisualElement m_axisDialContainer;

        private Label m_sphereRedHeaderLabel;
        private Label m_sphereBlueHeaderLabel;
        private Label m_cylinderHeaderLabel;
        private Label m_axisHeaderLabel;
        private Label m_axisReadoutLabel;
        private Label m_controlsHintLabel;

        private readonly Button[] m_sphereButtons = new Button[SphereDefinitions.Length];
        private readonly Action[] m_sphereHandlers = new Action[SphereDefinitions.Length];
        private readonly Button[] m_cylinderButtons = new Button[CylinderDefinitions.Length];
        private readonly Action[] m_cylinderHandlers = new Action[CylinderDefinitions.Length];

        private Button m_axisDecButton;
        private Button m_axisIncButton;
        private Button m_confirmButton;
        private Button m_stopButton;

        private bool m_callbacksBound;

        public bool IsVisible => m_root != null && !m_root.ClassListContains(UIConstants.HiddenClass);

        public event Action<float> OnSphereLensSelected;
        public event Action<float> OnCylinderLensSelected;
        public event Action<int> OnAxisStepClicked;
        public event Action OnConfirmClicked;
        public event Action OnExitClicked;

        private void Awake()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            InitializeHandlers();
            BindElements();
            SetVisible(false);
        }

        private void OnEnable()
        {
            InitializeHandlers();
            BindElements();
            BindClickCallbacks();
        }

        private void OnDisable()
        {
            UnbindClickCallbacks();
        }

        private void InitializeHandlers()
        {
            for (int i = 0; i < SphereDefinitions.Length; i++)
            {
                if (m_sphereHandlers[i] != null) continue;
                float val = SphereDefinitions[i].value;
                m_sphereHandlers[i] = () => OnSphereLensSelected?.Invoke(val);
            }

            for (int i = 0; i < CylinderDefinitions.Length; i++)
            {
                if (m_cylinderHandlers[i] != null) continue;
                float val = CylinderDefinitions[i].value;
                m_cylinderHandlers[i] = () => OnCylinderLensSelected?.Invoke(val);
            }
        }

        public void BindElements()
        {
            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            var root = m_uiDocument != null ? m_uiDocument.rootVisualElement : null;
            if (root == null) return;

            m_root = root.Q<VisualElement>("snellenRoot");
            m_examTitleLabel = root.Q<Label>("examTitleLabel");
            m_examPhaseLabel = root.Q<Label>("examPhaseLabel");
            m_odEyeBox = root.Q<VisualElement>("odEyeBox");
            m_osEyeBox = root.Q<VisualElement>("osEyeBox");
            m_odEyeTitleLabel = root.Q<Label>("odEyeTitleLabel");
            m_osEyeTitleLabel = root.Q<Label>("osEyeTitleLabel");
            m_odEyeStateLabel = root.Q<Label>("odEyeStateLabel");
            m_osEyeStateLabel = root.Q<Label>("osEyeStateLabel");
            m_lensValueLabel = root.Q<Label>("lensValue");
            m_customerFeedbackLabel = root.Q<Label>("customerFeedbackLabel");

            m_sphereRackContainer = root.Q<VisualElement>("sphereRackContainer");
            m_cylinderRackContainer = root.Q<VisualElement>("cylinderRackContainer");
            m_axisDialContainer = root.Q<VisualElement>("axisDialContainer");

            m_sphereRedHeaderLabel = root.Q<Label>("sphereRedHeaderLabel");
            m_sphereBlueHeaderLabel = root.Q<Label>("sphereBlueHeaderLabel");
            m_cylinderHeaderLabel = root.Q<Label>("cylinderHeaderLabel");
            m_axisHeaderLabel = root.Q<Label>("axisHeaderLabel");
            m_axisReadoutLabel = root.Q<Label>("axisReadoutLabel");
            m_controlsHintLabel = root.Q<Label>("controlsHintLabel");

            for (int i = 0; i < SphereDefinitions.Length; i++)
                m_sphereButtons[i] = root.Q<Button>(SphereDefinitions[i].name);

            for (int i = 0; i < CylinderDefinitions.Length; i++)
                m_cylinderButtons[i] = root.Q<Button>(CylinderDefinitions[i].name);

            m_axisDecButton = root.Q<Button>("axisDecButton");
            m_axisIncButton = root.Q<Button>("axisIncButton");
            m_confirmButton = root.Q<Button>("confirmButton");
            m_stopButton = root.Q<Button>("stopButton");

            ApplyStaticStrings();
        }

        private void ApplyStaticStrings()
        {
            if (m_odEyeTitleLabel != null) m_odEyeTitleLabel.text = UiStringKeys.StationSnellenTrialOdLabel;
            if (m_osEyeTitleLabel != null) m_osEyeTitleLabel.text = UiStringKeys.StationSnellenTrialOsLabel;
            if (m_sphereRedHeaderLabel != null) m_sphereRedHeaderLabel.text = UiStringKeys.StationSnellenSphereRedHeader;
            if (m_sphereBlueHeaderLabel != null) m_sphereBlueHeaderLabel.text = UiStringKeys.StationSnellenSphereBlueHeader;
            if (m_cylinderHeaderLabel != null) m_cylinderHeaderLabel.text = UiStringKeys.StationSnellenCylinderHeader;
            if (m_axisHeaderLabel != null) m_axisHeaderLabel.text = UiStringKeys.StationSnellenAxisHeader;
            if (m_cylinderButtons[0] != null) m_cylinderButtons[0].text = UiStringKeys.StationSnellenNoneValue;
            if (m_confirmButton != null) m_confirmButton.text = UiStringKeys.StationSnellenConfirmButton;
            if (m_stopButton != null) m_stopButton.text = UiStringKeys.StationSnellenExitButton;
            if (m_controlsHintLabel != null) m_controlsHintLabel.text = UiStringKeys.StationSnellenControlsHint;
        }

        private void BindClickCallbacks()
        {
            if (m_callbacksBound) return;

            for (int i = 0; i < m_sphereButtons.Length; i++)
            {
                if (m_sphereButtons[i] != null)
                    m_sphereButtons[i].clicked += m_sphereHandlers[i];
            }

            for (int i = 0; i < m_cylinderButtons.Length; i++)
            {
                if (m_cylinderButtons[i] != null)
                    m_cylinderButtons[i].clicked += m_cylinderHandlers[i];
            }

            if (m_axisDecButton != null) m_axisDecButton.clicked += HandleAxisDecClicked;
            if (m_axisIncButton != null) m_axisIncButton.clicked += HandleAxisIncClicked;
            if (m_confirmButton != null) m_confirmButton.clicked += HandleConfirmClicked;
            if (m_stopButton != null) m_stopButton.clicked += HandleExitClicked;

            m_callbacksBound = true;
        }

        private void UnbindClickCallbacks()
        {
            if (!m_callbacksBound) return;

            for (int i = 0; i < m_sphereButtons.Length; i++)
            {
                if (m_sphereButtons[i] != null)
                    m_sphereButtons[i].clicked -= m_sphereHandlers[i];
            }

            for (int i = 0; i < m_cylinderButtons.Length; i++)
            {
                if (m_cylinderButtons[i] != null)
                    m_cylinderButtons[i].clicked -= m_cylinderHandlers[i];
            }

            if (m_axisDecButton != null) m_axisDecButton.clicked -= HandleAxisDecClicked;
            if (m_axisIncButton != null) m_axisIncButton.clicked -= HandleAxisIncClicked;
            if (m_confirmButton != null) m_confirmButton.clicked -= HandleConfirmClicked;
            if (m_stopButton != null) m_stopButton.clicked -= HandleExitClicked;

            m_callbacksBound = false;
        }

        public void SetVisible(bool visible)
        {
            if (m_root == null) BindElements();
            m_root?.EnableInClassList(UIConstants.HiddenClass, !visible);
        }

        public void RenderStep(ExamStepInfo step, int shopRepLevel)
        {
            if (m_root == null) BindElements();

            bool isRightEye = step.IsRightEye;
            if (m_examTitleLabel != null)
            {
                string eyeName = isRightEye ? UiStringKeys.StationSnellenRightEye : UiStringKeys.StationSnellenLeftEye;
                m_examTitleLabel.text = string.Format(UiStringKeys.StationSnellenTitleFormat, eyeName);
            }

            UpdateEyeBox(m_odEyeBox, m_odEyeStateLabel, isRightEye);
            UpdateEyeBox(m_osEyeBox, m_osEyeStateLabel, !isRightEye);

            bool isSphere = step.Phase == ExamPhase.OD_Sphere || step.Phase == ExamPhase.OS_Sphere;
            bool isCylinder = step.Phase == ExamPhase.OD_Cylinder || step.Phase == ExamPhase.OS_Cylinder;
            bool isAxis = step.Phase == ExamPhase.OD_Axis || step.Phase == ExamPhase.OS_Axis;

            if (m_examPhaseLabel != null)
            {
                m_examPhaseLabel.text = isSphere
                    ? UiStringKeys.StationSnellenPhaseSphere
                    : isCylinder
                        ? UiStringKeys.StationSnellenPhaseCylinder
                        : UiStringKeys.StationSnellenPhaseAxis;
            }

            m_sphereRackContainer?.EnableInClassList(UIConstants.HiddenClass, !isSphere);
            m_cylinderRackContainer?.EnableInClassList(UIConstants.HiddenClass, !isCylinder);
            m_axisDialContainer?.EnableInClassList(UIConstants.HiddenClass, !isAxis);

            if (isSphere)
            {
                bool showHighTier = shopRepLevel >= 3;
                bool hasLens = Mathf.Abs(step.CurrentValue) > 0.001f;
                if (m_lensValueLabel != null)
                {
                    m_lensValueLabel.text = hasLens
                        ? $"{step.CurrentValue:+0.00;-0.00} D"
                        : UiStringKeys.StationSnellenNoLensValue;
                }

                for (int i = 0; i < SphereDefinitions.Length; i++)
                {
                    Button btn = m_sphereButtons[i];
                    if (btn == null) continue;
                    bool visible = !SphereDefinitions[i].highLevelOnly || showHighTier;
                    btn.EnableInClassList(UIConstants.HiddenClass, !visible);
                    bool selected = hasLens && Mathf.Abs(step.CurrentValue - SphereDefinitions[i].value) < 0.01f;
                    btn.EnableInClassList(SelectedLensClass, selected);
                }

                m_confirmButton?.SetEnabled(hasLens);
            }
            else if (isCylinder)
            {
                bool isNone = Mathf.Abs(step.CurrentValue) < 0.001f;
                if (m_lensValueLabel != null)
                {
                    m_lensValueLabel.text = isNone
                        ? UiStringKeys.StationSnellenNoneValue
                        : $"{step.CurrentValue:0.00} D";
                }

                for (int i = 0; i < CylinderDefinitions.Length; i++)
                {
                    Button btn = m_cylinderButtons[i];
                    if (btn == null) continue;
                    bool selected = Mathf.Abs(step.CurrentValue - CylinderDefinitions[i].value) < 0.01f;
                    btn.EnableInClassList(SelectedLensClass, selected);
                }

                m_confirmButton?.SetEnabled(true);
            }
            else if (isAxis)
            {
                string axisText = $"{Mathf.RoundToInt(step.CurrentValue)}°";
                if (m_lensValueLabel != null) m_lensValueLabel.text = axisText;
                if (m_axisReadoutLabel != null) m_axisReadoutLabel.text = axisText;
                m_confirmButton?.SetEnabled(true);
            }
        }

        public void SetCustomerFeedback(string formattedMessage)
        {
            if (m_customerFeedbackLabel != null)
                m_customerFeedbackLabel.text = formattedMessage ?? string.Empty;
        }

        private static void UpdateEyeBox(VisualElement box, Label stateLabel, bool active)
        {
            if (box != null)
            {
                box.EnableInClassList(EyeActiveClass, active);
                box.EnableInClassList(EyeOccludedClass, !active);
            }

            if (stateLabel != null)
            {
                stateLabel.text = active
                    ? UiStringKeys.StationSnellenEyeActive
                    : UiStringKeys.StationSnellenEyeOccluded;
            }
        }

        private void HandleAxisDecClicked() => OnAxisStepClicked?.Invoke(-1);
        private void HandleAxisIncClicked() => OnAxisStepClicked?.Invoke(1);
        private void HandleConfirmClicked() => OnConfirmClicked?.Invoke();
        private void HandleExitClicked() => OnExitClicked?.Invoke();
    }
}