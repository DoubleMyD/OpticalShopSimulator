using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Unity UI Toolkit adapter binding UIDocument visual elements to the pure C# IFpsHudView contract.
    /// Also hosts the [T] Early Close prompt banner and basic [Esc] Pause overlay with unsaved-day
    /// quit confirmation (Master GDD §§2, 5, 14.1, 20.10, WF-009).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class FpsHudViewAdapter : MonoBehaviour, IFpsHudView
    {
        [Header("Input & Focus")]
        [SerializeField] private CInputHandler _inputHandler;

        private UIDocument _uiDocument;
        private FpsHudPresenter _presenter;
        private bool _isUiWired;
        private UiFocusService _activeFocusService;
        private UiFocusService _fallbackFocusService;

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
        public bool IsEarlyClosePromptVisible { get; private set; }
        public bool IsPauseMenuVisible { get; private set; }
        public bool IsQuitConfirmationVisible { get; private set; }
        public int QuitConfirmedCount { get; private set; }
        public Action QuitActionOverride { get; set; }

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

            if (IsPauseMenuVisible)
            {
                ReleaseUiFocus();
                IsPauseMenuVisible = false;
                IsQuitConfirmationVisible = false;
            }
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

            if (!_isUiWired)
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
            _presenter?.RefreshView();
        }

        private void QueryVisualElements()
        {
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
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

            EnsureEarlyCloseBanner(root);
            EnsurePauseOverlay(root);

            _isUiWired = true;
        }

        private void EnsureEarlyCloseBanner(VisualElement root)
        {
            _earlyCloseBanner = root.Q<VisualElement>("early-close-banner");
            _lblEarlyClosePrompt = root.Q<Label>("lbl-early-close");

            if (_earlyCloseBanner == null)
            {
                _earlyCloseBanner = new VisualElement
                {
                    name = "early-close-banner",
                    pickingMode = PickingMode.Ignore
                };
                _earlyCloseBanner.style.display = DisplayStyle.None;
                _earlyCloseBanner.style.backgroundColor = new Color(0.06f, 0.36f, 0.24f, 0.92f);
                _earlyCloseBanner.style.paddingLeft = 18;
                _earlyCloseBanner.style.paddingRight = 18;
                _earlyCloseBanner.style.paddingTop = 8;
                _earlyCloseBanner.style.paddingBottom = 8;
                _earlyCloseBanner.style.borderTopLeftRadius = 6;
                _earlyCloseBanner.style.borderTopRightRadius = 6;
                _earlyCloseBanner.style.borderBottomLeftRadius = 6;
                _earlyCloseBanner.style.borderBottomRightRadius = 6;
                _earlyCloseBanner.style.marginBottom = 6;

                _lblEarlyClosePrompt = new Label(UiStringKeys.HudEarlyClosePrompt)
                {
                    name = "lbl-early-close",
                    pickingMode = PickingMode.Ignore
                };
                _lblEarlyClosePrompt.style.color = new Color(0.86f, 1f, 0.92f);
                _lblEarlyClosePrompt.style.fontSize = 15;
                _lblEarlyClosePrompt.style.unityFontStyleAndWeight = FontStyle.Bold;
                _earlyCloseBanner.Add(_lblEarlyClosePrompt);

                var bannerHost = _graceWarningBanner?.parent ?? root;
                if (_graceWarningBanner != null && _graceWarningBanner.parent != null)
                {
                    int idx = _graceWarningBanner.parent.IndexOf(_graceWarningBanner);
                    _graceWarningBanner.parent.Insert(idx + 1, _earlyCloseBanner);
                }
                else
                {
                    bannerHost.Add(_earlyCloseBanner);
                }
            }
            else if (_lblEarlyClosePrompt != null)
            {
                _lblEarlyClosePrompt.text = UiStringKeys.HudEarlyClosePrompt;
            }
        }

        private void EnsurePauseOverlay(VisualElement root)
        {
            _pauseOverlay = root.Q<VisualElement>("pause-menu-overlay");
            if (_pauseOverlay != null)
            {
                _pausePanel = _pauseOverlay.Q<VisualElement>("pause-panel");
                _quitConfirmPanel = _pauseOverlay.Q<VisualElement>("pause-quit-confirm-panel");
                _lblPauseTitle = _pauseOverlay.Q<Label>("lbl-pause-title");
                _btnPauseResume = _pauseOverlay.Q<Button>("btn-pause-resume");
                _btnPauseQuit = _pauseOverlay.Q<Button>("btn-pause-quit");
                _lblQuitConfirmTitle = _pauseOverlay.Q<Label>("lbl-pause-quit-title");
                _lblQuitConfirmMessage = _pauseOverlay.Q<Label>("lbl-pause-quit-message");
                _btnQuitConfirmAccept = _pauseOverlay.Q<Button>("btn-pause-quit-confirm");
                _btnQuitConfirmCancel = _pauseOverlay.Q<Button>("btn-pause-quit-cancel");
                BindPauseButtons();
                return;
            }

            _pauseOverlay = new VisualElement
            {
                name = "pause-menu-overlay",
                pickingMode = PickingMode.Position
            };
            _pauseOverlay.style.position = Position.Absolute;
            _pauseOverlay.style.left = 0;
            _pauseOverlay.style.right = 0;
            _pauseOverlay.style.top = 0;
            _pauseOverlay.style.bottom = 0;
            _pauseOverlay.style.backgroundColor = new Color(0.04f, 0.07f, 0.12f, 0.78f);
            _pauseOverlay.style.justifyContent = Justify.Center;
            _pauseOverlay.style.alignItems = Align.Center;
            _pauseOverlay.style.display = DisplayStyle.None;

            _pausePanel = new VisualElement { name = "pause-panel" };
            _pausePanel.style.width = 360;
            _pausePanel.style.paddingLeft = 24;
            _pausePanel.style.paddingRight = 24;
            _pausePanel.style.paddingTop = 24;
            _pausePanel.style.paddingBottom = 24;
            _pausePanel.style.backgroundColor = new Color(0.09f, 0.13f, 0.22f, 0.96f);
            _pausePanel.style.borderTopLeftRadius = 10;
            _pausePanel.style.borderTopRightRadius = 10;
            _pausePanel.style.borderBottomLeftRadius = 10;
            _pausePanel.style.borderBottomRightRadius = 10;
            _pausePanel.style.alignItems = Align.Stretch;

            _lblPauseTitle = new Label(UiStringKeys.PauseTitle) { name = "lbl-pause-title" };
            _lblPauseTitle.style.fontSize = 24;
            _lblPauseTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            _lblPauseTitle.style.color = new Color(0.95f, 0.97f, 1f);
            _lblPauseTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            _lblPauseTitle.style.marginBottom = 18;

            _btnPauseResume = CreatePauseButton("btn-pause-resume", UiStringKeys.PauseResume, new Color(0.16f, 0.52f, 0.36f));
            _btnPauseResume.style.marginBottom = 10;

            _toggleSkipGuidedPrompts = new Toggle(UiStringKeys.PauseSkipGuidedPrompts) { name = "toggle-pause-skip-guided-prompts" };
            _toggleSkipGuidedPrompts.style.color = new Color(0.92f, 0.94f, 0.98f);
            _toggleSkipGuidedPrompts.style.marginBottom = 12;
            _toggleSkipGuidedPrompts.RegisterValueChangedCallback(evt =>
            {
                GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression()?.SetSkipGuidedPrompts(evt.newValue);
            });

            _btnPauseQuit = CreatePauseButton("btn-pause-quit", UiStringKeys.PauseQuitToMenu, new Color(0.55f, 0.19f, 0.19f));

            _pausePanel.Add(_lblPauseTitle);
            _pausePanel.Add(_btnPauseResume);
            _pausePanel.Add(_toggleSkipGuidedPrompts);
            _pausePanel.Add(_btnPauseQuit);

            _quitConfirmPanel = new VisualElement { name = "pause-quit-confirm-panel" };
            _quitConfirmPanel.style.width = 420;
            _quitConfirmPanel.style.paddingLeft = 24;
            _quitConfirmPanel.style.paddingRight = 24;
            _quitConfirmPanel.style.paddingTop = 24;
            _quitConfirmPanel.style.paddingBottom = 24;
            _quitConfirmPanel.style.backgroundColor = new Color(0.12f, 0.10f, 0.16f, 0.98f);
            _quitConfirmPanel.style.borderTopLeftRadius = 10;
            _quitConfirmPanel.style.borderTopRightRadius = 10;
            _quitConfirmPanel.style.borderBottomLeftRadius = 10;
            _quitConfirmPanel.style.borderBottomRightRadius = 10;
            _quitConfirmPanel.style.alignItems = Align.Stretch;
            _quitConfirmPanel.style.display = DisplayStyle.None;

            _lblQuitConfirmTitle = new Label(UiStringKeys.PauseQuitConfirmTitle) { name = "lbl-pause-quit-title" };
            _lblQuitConfirmTitle.style.fontSize = 20;
            _lblQuitConfirmTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            _lblQuitConfirmTitle.style.color = new Color(1f, 0.84f, 0.45f);
            _lblQuitConfirmTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            _lblQuitConfirmTitle.style.marginBottom = 10;

            _lblQuitConfirmMessage = new Label(UiStringKeys.PauseQuitConfirmMessage) { name = "lbl-pause-quit-message" };
            _lblQuitConfirmMessage.style.fontSize = 14;
            _lblQuitConfirmMessage.style.color = new Color(0.92f, 0.94f, 0.98f);
            _lblQuitConfirmMessage.style.whiteSpace = WhiteSpace.Normal;
            _lblQuitConfirmMessage.style.unityTextAlign = TextAnchor.MiddleCenter;
            _lblQuitConfirmMessage.style.marginBottom = 18;

            _btnQuitConfirmAccept = CreatePauseButton("btn-pause-quit-confirm", UiStringKeys.PauseQuitConfirmAccept, new Color(0.68f, 0.18f, 0.18f));
            _btnQuitConfirmAccept.style.marginBottom = 10;

            _btnQuitConfirmCancel = CreatePauseButton("btn-pause-quit-cancel", UiStringKeys.PauseQuitConfirmCancel, new Color(0.24f, 0.29f, 0.38f));

            _quitConfirmPanel.Add(_lblQuitConfirmTitle);
            _quitConfirmPanel.Add(_lblQuitConfirmMessage);
            _quitConfirmPanel.Add(_btnQuitConfirmAccept);
            _quitConfirmPanel.Add(_btnQuitConfirmCancel);

            _pauseOverlay.Add(_pausePanel);
            _pauseOverlay.Add(_quitConfirmPanel);
            root.Add(_pauseOverlay);

            BindPauseButtons();
        }

        private static Button CreatePauseButton(string elementName, string label, Color backgroundColor)
        {
            var button = new Button { name = elementName, text = label };
            button.style.height = 40;
            button.style.fontSize = 15;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.backgroundColor = backgroundColor;
            button.style.color = Color.white;
            button.style.borderTopLeftRadius = 6;
            button.style.borderTopRightRadius = 6;
            button.style.borderBottomLeftRadius = 6;
            button.style.borderBottomRightRadius = 6;
            return button;
        }

        private void BindPauseButtons()
        {
            if (_btnPauseResume != null) _btnPauseResume.clicked += ResumeFromPause;
            if (_btnPauseQuit != null) _btnPauseQuit.clicked += ShowQuitConfirmation;
            if (_btnQuitConfirmAccept != null) _btnQuitConfirmAccept.clicked += ConfirmQuitWithoutSaving;
            if (_btnQuitConfirmCancel != null) _btnQuitConfirmCancel.clicked += CancelQuitConfirmation;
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
            if (_earlyCloseBanner != null)
            {
                _earlyCloseBanner.style.display = vm.IsEarlyClosePromptVisible ? DisplayStyle.Flex : DisplayStyle.None;
            }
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

        public void SetPauseMenuVisible(bool visible)
        {
            EnsureInitialized();

            bool wasVisible = IsPauseMenuVisible;
            IsPauseMenuVisible = visible;
            IsQuitConfirmationVisible = false;

            if (_pauseOverlay != null)
            {
                _pauseOverlay.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (_pausePanel != null)
            {
                _pausePanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (visible && _toggleSkipGuidedPrompts != null)
            {
                bool skipGuided = GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression()?.SkipGuidedPrompts ?? false;
                _toggleSkipGuidedPrompts.SetValueWithoutNotify(skipGuided);
            }

            if (_quitConfirmPanel != null)
            {
                _quitConfirmPanel.style.display = DisplayStyle.None;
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
            if (_pausePanel != null) _pausePanel.style.display = DisplayStyle.None;
            if (_quitConfirmPanel != null) _quitConfirmPanel.style.display = DisplayStyle.Flex;
        }

        public void CancelQuitConfirmation()
        {
            IsQuitConfirmationVisible = false;
            if (_quitConfirmPanel != null) _quitConfirmPanel.style.display = DisplayStyle.None;
            if (_pausePanel != null) _pausePanel.style.display = IsPauseMenuVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ConfirmQuitWithoutSaving()
        {
            QuitConfirmedCount++;

            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetPaused(false);
            }
            else
            {
                Time.timeScale = 1f;
                SetPauseMenuVisible(false);
            }

            if (QuitActionOverride != null)
            {
                QuitActionOverride.Invoke();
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
