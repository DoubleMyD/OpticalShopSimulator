using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Unity UI Toolkit adapter binding UIDocument visual elements to the pure C# IFpsHudView contract.
    /// Driven by FpsHudPresenter without direct state coupling (GDD Section 14.1).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class FpsHudViewAdapter : MonoBehaviour, IFpsHudView
    {
        private UIDocument _uiDocument;
        private FpsHudPresenter _presenter;

        // Visual Element references
        private Label _lblRepLevel;
        private ProgressBar _pbRepXP;
        private Label _lblPhaseClock;
        private Label _lblCashBalance;
        private Label _lblObjective;
        private VisualElement _promptContainer;
        private Label _lblPrompt;
        private VisualElement _graceWarningBanner;
        private Label _lblGraceTimer;
        private VisualElement _graffitiAlert;
        private VisualElement _bouncerAlert;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            CursorPromptBridge.FocusEnter += OnCursorFocusEnter;
            CursorPromptBridge.FocusExit += OnCursorFocusExit;
        }

        private void OnDisable()
        {
            CursorPromptBridge.FocusEnter -= OnCursorFocusEnter;
            CursorPromptBridge.FocusExit -= OnCursorFocusExit;
        }

        private void OnCursorFocusEnter(string promptText)
        {
            SetInteractionPrompt(true, promptText);
        }

        private void OnCursorFocusExit()
        {
            SetInteractionPrompt(false, null);
        }

        private void Start()
        {
            QueryVisualElements();

            var compRoot = GameCompositionRoot.Instance;
            if (compRoot != null)
            {
                _presenter = new FpsHudPresenter(
                    this,
                    compRoot.DayCycleRepository,
                    compRoot.WalletRepository,
                    compRoot.ReputationRepository,
                    compRoot.RivalRepository
                );
                _presenter.RefreshView();
            }
        }

        private void Update()
        {
            _presenter?.RefreshView();
        }

        private void QueryVisualElements()
        {
            var root = _uiDocument.rootVisualElement;
            if (root == null) return;

            _lblRepLevel = root.Q<Label>("lbl-rep-level");
            _pbRepXP = root.Q<ProgressBar>("pb-rep-xp");
            _lblPhaseClock = root.Q<Label>("lbl-phase-clock");
            _lblCashBalance = root.Q<Label>("lbl-cash-balance");
            _lblObjective = root.Q<Label>("lbl-objective");
            _promptContainer = root.Q<VisualElement>("prompt-container");
            _lblPrompt = root.Q<Label>("lbl-prompt");
            _graceWarningBanner = root.Q<VisualElement>("grace-warning-banner");
            _lblGraceTimer = root.Q<Label>("lbl-grace-timer");
            _graffitiAlert = root.Q<VisualElement>("graffiti-alert");
            _bouncerAlert = root.Q<VisualElement>("bouncer-alert");
        }

        public void Render(FpsHudViewModel vm)
        {
            if (vm == null) return;

            if (_lblRepLevel != null)
                _lblRepLevel.text = string.Format(UiStringKeys.HudRepLevelFormat, vm.ReputationLevel, vm.LevelTitle.ToUpperInvariant());

            if (_pbRepXP != null)
            {
                _pbRepXP.value = vm.NormalizedXPProgress * 100f;
                _pbRepXP.title = string.Format(UiStringKeys.HudXpProgressFormat, vm.CurrentXP, vm.NextLevelXP);
            }

            if (_lblPhaseClock != null)
                _lblPhaseClock.text = vm.ClockText;

            if (_lblCashBalance != null)
                _lblCashBalance.text = string.Format(UiStringKeys.HudCashFormat, vm.CashBalance);

            if (_lblObjective != null)
                _lblObjective.text = string.Format(UiStringKeys.HudObjectiveFormat, vm.ObjectiveText);

            if (_graffitiAlert != null)
                _graffitiAlert.style.display = vm.HasGraffitiWarningActive ? DisplayStyle.Flex : DisplayStyle.None;

            if (_bouncerAlert != null)
                _bouncerAlert.style.display = vm.HasBouncerWarningActive ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetInteractionPrompt(bool visible, string promptText)
        {
            if (_promptContainer != null)
                _promptContainer.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

            if (_lblPrompt != null)
                _lblPrompt.text = promptText;
        }

        public void SetGraceWarning(bool visible, float secondsRemaining)
        {
            if (_graceWarningBanner != null)
                _graceWarningBanner.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

            if (_lblGraceTimer != null && visible)
            {
                int sec = Mathf.Max(0, Mathf.CeilToInt(secondsRemaining));
                _lblGraceTimer.text = string.Format(UiStringKeys.HudClosingGraceWarningFormat, sec);
            }
        }

        public void ShowToastNotification(string message, string level = "info")
        {
            Debug.Log($"[HUD Toast - {level}] {message}");
        }
    }
}
