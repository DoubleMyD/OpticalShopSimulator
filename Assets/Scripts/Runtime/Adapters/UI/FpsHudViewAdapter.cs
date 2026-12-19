using System;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Unity UI Toolkit adapter binding UIDocument visual elements to the pure C# IFpsHudView contract.
    /// Queries declarative UXML elements for the [T] Early Close banner and [Esc] Pause / Quit-Confirmation
    /// overlay (Master GDD §§2, 5, 14.1, 20.10, WF-009).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class FpsHudViewAdapter : MonoBehaviour, IFpsHudView
    {
        [Header("Input & Focus")]
        [SerializeField] private CInputHandler _inputHandler;

        [Header("Interaction Prompts")]
        [SerializeField] private StringEvent _onCursorFocusEnter;
        [SerializeField] private GameEvent _onCursorFocusExit;

        private UIDocument _uiDocument;
        private FpsHudPresenter _presenter;
        private bool _isUiWired;
        private UiFocusService _activeFocusService;
        private UiFocusService _fallbackFocusService;
        private StringEvent _subscribedFocusEnter;
        private GameEvent _subscribedFocusExit;
        private const float PauseOverlaySortingOrder = 100f;
        private float _defaultSortingOrder = 10f;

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
        private VisualElement _earlyCloseBanner;
        private Label _lblEarlyClosePrompt;
        private VisualElement _graffitiAlert;
        private VisualElement _bouncerAlert;

        // Pause Menu & Quit Confirmation UI Toolkit elements
        private VisualElement _pauseOverlay;
        private VisualElement _pausePanel;
        private VisualElement _quitConfirmPanel;
        private Label _lblPauseTitle;
        private Toggle _toggleSkipGuidedPrompts;
        private Button _btnPauseResume;
        private Button _btnPauseQuit;
        private Label _lblQuitConfirmTitle;
        private Label _lblQuitConfirmMessage;
        private Button _btnQuitConfirmAccept;
        private Button _btnQuitConfirmCancel;

        public FpsHudPresenter Presenter => _presenter;
        public bool IsInteractionPromptVisible { get; private set; }
        public string CurrentInteractionPromptText { get; private set; } = string.Empty;
        public bool IsEarlyClosePromptVisible { get; private set; }
        public bool IsPauseMenuVisible { get; private set; }
        public bool IsQuitConfirmationVisible { get; private set; }
        public int QuitConfirmedCount { get; private set; }
        public Action QuitActionOverride { get; set; }

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            if (_uiDocument != null)
            {
                _defaultSortingOrder = _uiDocument.sortingOrder;
            }
        }

        private void OnEnable()
        {
            SubscribeCursorPromptEvents();
        }

        private void OnDisable()
        {
            UnsubscribeCursorPromptEvents();
            UnbindPauseControls();
            _isUiWired = false;

            if (IsPauseMenuVisible)
            {
                ReleaseUiFocus();
                IsPauseMenuVisible = false;
                IsQuitConfirmationVisible = false;
                if (_uiDocument != null)
                {
                    _uiDocument.sortingOrder = _defaultSortingOrder;
                }
            }
        }

        public void BindCursorPromptEvents(StringEvent onFocusEnter, GameEvent onFocusExit)
        {
            UnsubscribeCursorPromptEvents();
            _onCursorFocusEnter = onFocusEnter;
            _onCursorFocusExit = onFocusExit;

            if (isActiveAndEnabled)
            {
                SubscribeCursorPromptEvents();
            }
        }

        private void SubscribeCursorPromptEvents()
        {
            UnsubscribeCursorPromptEvents();

            if (_onCursorFocusEnter == null && _onCursorFocusExit == null)
            {
                var interactionAddon = FindAnyObjectByType<InteractionAddon>();
                if (interactionAddon != null)
                {
                    _onCursorFocusEnter = interactionAddon.OnFocusEnter;
                    _onCursorFocusExit = interactionAddon.OnFocusExit;
                }
            }

            _subscribedFocusEnter = _onCursorFocusEnter;
            _subscribedFocusExit = _onCursorFocusExit;

            _subscribedFocusEnter?.RegisterListener(OnCursorFocusEnter);
            _subscribedFocusExit?.RegisterListener(OnCursorFocusExit);
        }

        private void UnsubscribeCursorPromptEvents()
        {
            _subscribedFocusEnter?.UnregisterListener(OnCursorFocusEnter);
            _subscribedFocusExit?.UnregisterListener(OnCursorFocusExit);
            _subscribedFocusEnter = null;
            _subscribedFocusExit = null;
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
            EnsureInitialized();
            _presenter?.RefreshView();
        }

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                QueryVisualElements();
            }

            if (_presenter == null)
            {
                var compRoot = GameCompositionRoot.Instance;
                if (compRoot != null)
                {
                    _presenter = new FpsHudPresenter(
                        this,
                        compRoot.DayCycleRepository,
                        compRoot.WalletRepository,
                        compRoot.ReputationRepository,
                        compRoot.RivalRepository,
                        isEarlyCloseEligibleProvider: () => GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsEarlyCloseEligible()
                    );
                }
            }
        }

        private void Update()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                QueryVisualElements();
            }

            _presenter?.RefreshView();
        }

        private void QueryVisualElements()
        {
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            BindVisualTree(root);
        }

        public void BindVisualTree(VisualElement root)
        {
            UnbindPauseControls();

            if (root == null)
            {
                ClearVisualElementReferences();
                _isUiWired = false;
                return;
            }

            _lblRepLevel = root.Q<Label>("lbl-rep-level");
            _pbRepXP = root.Q<ProgressBar>("pb-rep-xp");
            _lblPhaseClock = root.Q<Label>("lbl-phase-clock");
            _lblCashBalance = root.Q<Label>("lbl-cash-balance");
            _lblObjective = root.Q<Label>("lbl-objective");
            _promptContainer = root.Q<VisualElement>("prompt-container");
            _lblPrompt = root.Q<Label>("lbl-prompt");
            _graceWarningBanner = root.Q<VisualElement>("grace-warning-banner");
            _lblGraceTimer = root.Q<Label>("lbl-grace-timer");
            _earlyCloseBanner = root.Q<VisualElement>("early-close-banner");
            _lblEarlyClosePrompt = root.Q<Label>("lbl-early-close");
            _graffitiAlert = root.Q<VisualElement>("graffiti-alert");
            _bouncerAlert = root.Q<VisualElement>("bouncer-alert");

            _pauseOverlay = root.Q<VisualElement>("pause-menu-overlay");
            _pausePanel = _pauseOverlay?.Q<VisualElement>("pause-panel");
            _quitConfirmPanel = _pauseOverlay?.Q<VisualElement>("pause-quit-confirm-panel");
            _lblPauseTitle = _pauseOverlay?.Q<Label>("lbl-pause-title");
            _toggleSkipGuidedPrompts = _pauseOverlay?.Q<Toggle>("toggle-pause-skip-guided-prompts");
            _btnPauseResume = _pauseOverlay?.Q<Button>("btn-pause-resume");
            _btnPauseQuit = _pauseOverlay?.Q<Button>("btn-pause-quit");
            _lblQuitConfirmTitle = _pauseOverlay?.Q<Label>("lbl-pause-quit-title");
            _lblQuitConfirmMessage = _pauseOverlay?.Q<Label>("lbl-pause-quit-message");
            _btnQuitConfirmAccept = _pauseOverlay?.Q<Button>("btn-pause-quit-confirm");
            _btnQuitConfirmCancel = _pauseOverlay?.Q<Button>("btn-pause-quit-cancel");

            ApplyStaticStringKeys();
            BindPauseControls();

            SetElementVisible(_earlyCloseBanner, IsEarlyClosePromptVisible);
            SetElementVisible(_pauseOverlay, IsPauseMenuVisible);
            SetElementVisible(_pausePanel, IsPauseMenuVisible && !IsQuitConfirmationVisible);
            SetElementVisible(_quitConfirmPanel, IsPauseMenuVisible && IsQuitConfirmationVisible);

            _isUiWired = true;
        }

        private void ClearVisualElementReferences()
        {
            _lblRepLevel = null;
            _pbRepXP = null;
            _lblPhaseClock = null;
            _lblCashBalance = null;
            _lblObjective = null;
            _promptContainer = null;
            _lblPrompt = null;
            _graceWarningBanner = null;
            _lblGraceTimer = null;
            _earlyCloseBanner = null;
            _lblEarlyClosePrompt = null;
            _graffitiAlert = null;
            _bouncerAlert = null;

            _pauseOverlay = null;
            _pausePanel = null;
            _quitConfirmPanel = null;
            _lblPauseTitle = null;
            _toggleSkipGuidedPrompts = null;
            _btnPauseResume = null;
            _btnPauseQuit = null;
            _lblQuitConfirmTitle = null;
            _lblQuitConfirmMessage = null;
            _btnQuitConfirmAccept = null;
            _btnQuitConfirmCancel = null;
        }

        private void ApplyStaticStringKeys()
        {
            var graffitiLabel = _graffitiAlert?.Q<Label>();
            if (graffitiLabel != null)
            {
                graffitiLabel.text = UiStringKeys.HudGraffitiAlert;
            }

            var bouncerLabel = _bouncerAlert?.Q<Label>();
            if (bouncerLabel != null)
            {
                bouncerLabel.text = UiStringKeys.HudPromoterAlert;
            }

            if (_lblEarlyClosePrompt != null)
            {
                _lblEarlyClosePrompt.text = UiStringKeys.HudEarlyClosePrompt;
            }

            if (_lblPauseTitle != null)
            {
                _lblPauseTitle.text = UiStringKeys.PauseTitle;
            }

            if (_btnPauseResume != null)
            {
                _btnPauseResume.text = UiStringKeys.PauseResume;
            }

            if (_toggleSkipGuidedPrompts != null)
            {
                _toggleSkipGuidedPrompts.label = UiStringKeys.PauseSkipGuidedPrompts;
            }

            if (_btnPauseQuit != null)
            {
                _btnPauseQuit.text = UiStringKeys.PauseQuitToMenu;
            }

            if (_lblQuitConfirmTitle != null)
            {
                _lblQuitConfirmTitle.text = UiStringKeys.PauseQuitConfirmTitle;
            }

            if (_lblQuitConfirmMessage != null)
            {
                _lblQuitConfirmMessage.text = UiStringKeys.PauseQuitConfirmMessage;
            }

            if (_btnQuitConfirmAccept != null)
            {
                _btnQuitConfirmAccept.text = UiStringKeys.PauseQuitConfirmAccept;
            }

            if (_btnQuitConfirmCancel != null)
            {
                _btnQuitConfirmCancel.text = UiStringKeys.PauseQuitConfirmCancel;
            }
        }

        private void BindPauseControls()
        {
            if (_btnPauseResume != null) _btnPauseResume.clicked += ResumeFromPause;
            if (_btnPauseQuit != null) _btnPauseQuit.clicked += ShowQuitConfirmation;
            if (_btnQuitConfirmAccept != null) _btnQuitConfirmAccept.clicked += ConfirmQuitWithoutSaving;
            if (_btnQuitConfirmCancel != null) _btnQuitConfirmCancel.clicked += CancelQuitConfirmation;
            _toggleSkipGuidedPrompts?.RegisterValueChangedCallback(OnSkipGuidedPromptsChanged);
        }

        private void UnbindPauseControls()
        {
            if (_btnPauseResume != null) _btnPauseResume.clicked -= ResumeFromPause;
            if (_btnPauseQuit != null) _btnPauseQuit.clicked -= ShowQuitConfirmation;
            if (_btnQuitConfirmAccept != null) _btnQuitConfirmAccept.clicked -= ConfirmQuitWithoutSaving;
            if (_btnQuitConfirmCancel != null) _btnQuitConfirmCancel.clicked -= CancelQuitConfirmation;
            _toggleSkipGuidedPrompts?.UnregisterValueChangedCallback(OnSkipGuidedPromptsChanged);
        }

        private static void OnSkipGuidedPromptsChanged(ChangeEvent<bool> evt)
        {
            GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression()?.SetSkipGuidedPrompts(evt.newValue);
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList(UIConstants.HiddenClass, !visible);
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
            {
                _lblPhaseClock.text = vm.IsPaused
                    ? $"{vm.ClockText} [{UiStringKeys.HudPausedIndicator}]"
                    : vm.ClockText;
            }

            if (_lblCashBalance != null)
                _lblCashBalance.text = string.Format(UiStringKeys.HudCashFormat, vm.CashBalance);

            if (_lblObjective != null)
                _lblObjective.text = string.Format(UiStringKeys.HudObjectiveFormat, vm.ObjectiveText);

            if (_graffitiAlert != null)
                _graffitiAlert.style.display = vm.HasGraffitiWarningActive ? DisplayStyle.Flex : DisplayStyle.None;

            if (_bouncerAlert != null)
                _bouncerAlert.style.display = vm.HasBouncerWarningActive ? DisplayStyle.Flex : DisplayStyle.None;

            IsEarlyClosePromptVisible = vm.IsEarlyClosePromptVisible;
            SetElementVisible(_earlyCloseBanner, vm.IsEarlyClosePromptVisible);
        }

        public void SetInteractionPrompt(bool visible, string promptText)
        {
            IsInteractionPromptVisible = visible;
            CurrentInteractionPromptText = visible ? (promptText ?? string.Empty) : string.Empty;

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

        public void SetPauseMenuVisible(bool visible)
        {
            EnsureInitialized();

            if (_uiDocument != null)
            {
                _uiDocument.sortingOrder = visible ? PauseOverlaySortingOrder : _defaultSortingOrder;
            }

            bool wasVisible = IsPauseMenuVisible;
            IsPauseMenuVisible = visible;
            IsQuitConfirmationVisible = false;

            SetElementVisible(_pauseOverlay, visible);
            SetElementVisible(_pausePanel, visible);
            SetElementVisible(_quitConfirmPanel, false);

            if (visible && _toggleSkipGuidedPrompts != null)
            {
                bool skipGuided = GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression()?.SkipGuidedPrompts ?? false;
                _toggleSkipGuidedPrompts.SetValueWithoutNotify(skipGuided);
            }

            if (visible && !wasVisible)
            {
                AcquireUiFocus();
            }
            else if (!visible && wasVisible)
            {
                ReleaseUiFocus();
            }
        }

        public void ResumeFromPause()
        {
            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetPaused(false);
            }
            else
            {
                SetPauseMenuVisible(false);
            }
        }

        public void ShowQuitConfirmation()
        {
            EnsureInitialized();
            if (!IsPauseMenuVisible)
                return;

            IsQuitConfirmationVisible = true;
            SetElementVisible(_pausePanel, false);
            SetElementVisible(_quitConfirmPanel, true);
        }

        public void CancelQuitConfirmation()
        {
            IsQuitConfirmationVisible = false;
            SetElementVisible(_quitConfirmPanel, false);
            SetElementVisible(_pausePanel, IsPauseMenuVisible);
        }

        public void ConfirmQuitWithoutSaving()
        {
            QuitConfirmedCount++;

            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetPaused(false);
                GameCompositionRoot.Instance.UiFocusService?.Clear();
            }
            else
            {
                SetPauseMenuVisible(false);
            }

            Time.timeScale = 1f;
            SessionLaunchContext.Reset();

            if (QuitActionOverride != null)
            {
                QuitActionOverride.Invoke();
                return;
            }

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            if (UnityEngine.Application.CanStreamedLevelBeLoaded(SessionLaunchContext.TitleScreenSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SessionLaunchContext.TitleScreenSceneName);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }

        private void HandlePauseEscape()
        {
            if (IsQuitConfirmationVisible)
            {
                CancelQuitConfirmation();
                return;
            }

            ResumeFromPause();
        }

        private UiFocusService ResolveFocusService()
        {
            var service = GameCompositionRoot.Instance?.UiFocusService;
            if (service != null)
            {
                return service;
            }

            if (_fallbackFocusService == null)
            {
                _fallbackFocusService = new UiFocusService(
                    _inputHandler,
                    () => _inputHandler != null ? _inputHandler : (_inputHandler = FindAnyObjectByType<CInputHandler>()));
            }

            return _fallbackFocusService;
        }

        private void AcquireUiFocus()
        {
            _activeFocusService = ResolveFocusService();
            _activeFocusService.PushFocus(this, CInputHandler.InputState.UI, HandlePauseEscape);
        }

        private void ReleaseUiFocus()
        {
            var service = _activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService ?? _fallbackFocusService;
            service?.PopFocus(this);
            _activeFocusService = null;
        }
    }
}
