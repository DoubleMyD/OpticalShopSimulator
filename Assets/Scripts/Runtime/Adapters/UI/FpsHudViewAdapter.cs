using System;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Unity UI Toolkit adapter binding GameHUD.uxml (Sort Order = 10) to the pure C# IFpsHudView contract.
    /// Pause UI has been split into dedicated PauseMenuViewAdapter (/PauseMenuUIDocument, Sort Order = 100);
    /// thin forwarding members remain here for backward parity with existing PlayMode tests (UI-002).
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
        private StringEvent _subscribedFocusEnter;
        private GameEvent _subscribedFocusExit;

        private const int MaxToastSlots = 2;
        private const float DefaultToastDurationSeconds = 3.0f;
        private const string CashNegativeClass = "hud-cash-balance--negative";
        private const string CursorInteractiveClass = "cursor-pointer--interactive";
        private const string ToastInfoClass = "hud-toast--info";
        private const string ToastSuccessClass = "hud-toast--success";
        private const string ToastWarningClass = "hud-toast--warning";
        private const string ToastDangerClass = "hud-toast--danger";

        private struct ToastEntry
        {
            public bool IsActive;
            public string Message;
            public string Level;
            public float RemainingSeconds;
        }

        // Visual Element references (pure HUD only)
        private Label _lblRepLevel;
        private ProgressBar _pbRepXP;
        private Label _lblPhaseClock;
        private Label _lblCashBalance;
        private Label _lblDebtBadge;
        private Label _lblObjective;
        private VisualElement _cursorPointer;
        private VisualElement _promptContainer;
        private Label _lblPrompt;
        private VisualElement _graceWarningBanner;
        private Label _lblGraceTimer;
        private VisualElement _earlyCloseBanner;
        private Label _lblEarlyClosePrompt;
        private VisualElement _graffitiAlert;
        private VisualElement _bouncerAlert;
        private readonly VisualElement[] _toastSlots = new VisualElement[MaxToastSlots];
        private readonly Label[] _toastLabels = new Label[MaxToastSlots];
        private readonly ToastEntry[] _activeToasts = new ToastEntry[MaxToastSlots];

        // Standalone fallback fields when no PauseMenuViewAdapter is present in isolated test fixtures
        private bool _fallbackPauseVisible;
        private bool _fallbackQuitConfirmVisible;
        private int _fallbackQuitConfirmedCount;
        private Action _fallbackQuitActionOverride;

        public FpsHudPresenter Presenter => _presenter;
        public bool IsInteractionPromptVisible { get; private set; }
        public string CurrentInteractionPromptText { get; private set; } = string.Empty;
        public bool IsEarlyClosePromptVisible { get; private set; }
        public int ActiveToastCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < MaxToastSlots; i++)
                {
                    if (_activeToasts[i].IsActive) count++;
                }
                return count;
            }
        }

        public bool IsPauseMenuVisible
        {
            get
            {
                var pause = ResolvePauseMenu();
                return pause != null ? pause.IsPauseMenuVisible : _fallbackPauseVisible;
            }
        }

        public bool IsQuitConfirmationVisible
        {
            get
            {
                var pause = ResolvePauseMenu();
                return pause != null ? pause.IsQuitConfirmationVisible : _fallbackQuitConfirmVisible;
            }
        }

        public int QuitConfirmedCount
        {
            get
            {
                var pause = ResolvePauseMenu();
                return pause != null ? pause.QuitConfirmedCount : _fallbackQuitConfirmedCount;
            }
        }

        public Action QuitActionOverride
        {
            get
            {
                var pause = ResolvePauseMenu();
                return pause != null ? pause.QuitActionOverride : _fallbackQuitActionOverride;
            }
            set
            {
                _fallbackQuitActionOverride = value;
                var pause = ResolvePauseMenu();
                if (pause != null)
                {
                    pause.QuitActionOverride = value;
                }
            }
        }

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            SubscribeCursorPromptEvents();
        }

        private void OnDisable()
        {
            UnsubscribeCursorPromptEvents();
            _isUiWired = false;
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

            bool isPaused = GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused;
            if (!isPaused)
            {
                TickToasts(Time.deltaTime);
            }
        }

        private void QueryVisualElements()
        {
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            BindVisualTree(root);
        }

        public void BindVisualTree(VisualElement root)
        {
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
            _lblDebtBadge = root.Q<Label>("lbl-debt-badge");
            _lblObjective = root.Q<Label>("lbl-objective");
            _cursorPointer = root.Q<VisualElement>("cursorPointer");
            _promptContainer = root.Q<VisualElement>("prompt-container");
            _lblPrompt = root.Q<Label>("lbl-prompt");
            _graceWarningBanner = root.Q<VisualElement>("grace-warning-banner");
            _lblGraceTimer = root.Q<Label>("lbl-grace-timer");
            _earlyCloseBanner = root.Q<VisualElement>("early-close-banner");
            _lblEarlyClosePrompt = root.Q<Label>("lbl-early-close");
            _graffitiAlert = root.Q<VisualElement>("graffiti-alert");
            _bouncerAlert = root.Q<VisualElement>("bouncer-alert");

            for (int i = 0; i < MaxToastSlots; i++)
            {
                _toastSlots[i] = root.Q<VisualElement>($"toast-slot-{i}");
                _toastLabels[i] = root.Q<Label>($"lbl-toast-{i}");
            }

            ApplyStaticStringKeys();
            SetElementVisible(_earlyCloseBanner, IsEarlyClosePromptVisible);
            SetElementVisible(_promptContainer, IsInteractionPromptVisible);
            _cursorPointer?.EnableInClassList(CursorInteractiveClass, IsInteractionPromptVisible);
            RefreshToastVisuals();

            _isUiWired = true;
        }

        private void ClearVisualElementReferences()
        {
            _lblRepLevel = null;
            _pbRepXP = null;
            _lblPhaseClock = null;
            _lblCashBalance = null;
            _lblDebtBadge = null;
            _lblObjective = null;
            _cursorPointer = null;
            _promptContainer = null;
            _lblPrompt = null;
            _graceWarningBanner = null;
            _lblGraceTimer = null;
            _earlyCloseBanner = null;
            _lblEarlyClosePrompt = null;
            _graffitiAlert = null;
            _bouncerAlert = null;

            for (int i = 0; i < MaxToastSlots; i++)
            {
                _toastSlots[i] = null;
                _toastLabels[i] = null;
            }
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
            {
                _lblCashBalance.text = string.Format(UiStringKeys.HudCashFormat, vm.CashBalance);
                _lblCashBalance.EnableInClassList(CashNegativeClass, vm.CashBalance < 0m);
            }

            bool hasDebt = vm.OutstandingCreditDebt > 0m;
            SetElementVisible(_lblDebtBadge, hasDebt);
            if (_lblDebtBadge != null && hasDebt)
            {
                _lblDebtBadge.text = string.Format(UiStringKeys.HudDebtBadgeFormat, vm.OutstandingCreditDebt);
            }

            if (_lblObjective != null)
                _lblObjective.text = string.Format(UiStringKeys.HudObjectiveFormat, vm.ObjectiveText);

            SetElementVisible(_graffitiAlert, vm.HasGraffitiWarningActive);
            SetElementVisible(_bouncerAlert, vm.HasBouncerWarningActive);

            IsEarlyClosePromptVisible = vm.IsEarlyClosePromptVisible;
            SetElementVisible(_earlyCloseBanner, vm.IsEarlyClosePromptVisible);
        }

        public void SetInteractionPrompt(bool visible, string promptText)
        {
            IsInteractionPromptVisible = visible;
            CurrentInteractionPromptText = visible ? (promptText ?? string.Empty) : string.Empty;

            SetElementVisible(_promptContainer, visible);
            _cursorPointer?.EnableInClassList(CursorInteractiveClass, visible);

            if (_lblPrompt != null)
                _lblPrompt.text = promptText ?? string.Empty;
        }

        public void SetGraceWarning(bool visible, float secondsRemaining)
        {
            SetElementVisible(_graceWarningBanner, visible);

            if (_lblGraceTimer != null && visible)
            {
                int sec = Mathf.Max(0, Mathf.CeilToInt(secondsRemaining));
                _lblGraceTimer.text = string.Format(UiStringKeys.HudClosingGraceWarningFormat, sec);
            }
        }

        public void ShowToastNotification(string message, string level = "info")
        {
            Debug.Log($"[HUD Toast - {level}] {message}");

            if (string.IsNullOrWhiteSpace(message))
                return;

            string normalizedLevel = NormalizeToastLevel(level);

            if (!_activeToasts[0].IsActive)
            {
                _activeToasts[0] = new ToastEntry
                {
                    IsActive = true,
                    Message = message,
                    Level = normalizedLevel,
                    RemainingSeconds = DefaultToastDurationSeconds
                };
            }
            else if (!_activeToasts[1].IsActive)
            {
                _activeToasts[1] = new ToastEntry
                {
                    IsActive = true,
                    Message = message,
                    Level = normalizedLevel,
                    RemainingSeconds = DefaultToastDurationSeconds
                };
            }
            else
            {
                // Shift oldest toast out so max 2 Tier-1 toasts stay visible simultaneously
                _activeToasts[0] = _activeToasts[1];
                _activeToasts[1] = new ToastEntry
                {
                    IsActive = true,
                    Message = message,
                    Level = normalizedLevel,
                    RemainingSeconds = DefaultToastDurationSeconds
                };
            }

            RefreshToastVisuals();
        }

        public void TickToasts(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            bool changed = false;
            for (int i = 0; i < MaxToastSlots; i++)
            {
                if (!_activeToasts[i].IsActive)
                    continue;

                _activeToasts[i].RemainingSeconds -= deltaTime;
                if (_activeToasts[i].RemainingSeconds <= 0f)
                {
                    _activeToasts[i] = default;
                    changed = true;
                }
            }

            if (changed)
            {
                if (!_activeToasts[0].IsActive && _activeToasts[1].IsActive)
                {
                    _activeToasts[0] = _activeToasts[1];
                    _activeToasts[1] = default;
                }

                RefreshToastVisuals();
            }
        }

        private void RefreshToastVisuals()
        {
            for (int i = 0; i < MaxToastSlots; i++)
            {
                var slot = _toastSlots[i];
                var label = _toastLabels[i];
                var entry = _activeToasts[i];

                SetElementVisible(slot, entry.IsActive);

                if (slot != null)
                {
                    slot.EnableInClassList(ToastInfoClass, entry.IsActive && entry.Level == "info");
                    slot.EnableInClassList(ToastSuccessClass, entry.IsActive && entry.Level == "success");
                    slot.EnableInClassList(ToastWarningClass, entry.IsActive && entry.Level == "warning");
                    slot.EnableInClassList(ToastDangerClass, entry.IsActive && entry.Level == "danger");
                }

                if (label != null)
                {
                    label.text = entry.IsActive ? (entry.Message ?? string.Empty) : string.Empty;
                }
            }
        }

        private static string NormalizeToastLevel(string level)
        {
            if (string.IsNullOrWhiteSpace(level))
                return "info";

            string lower = level.Trim().ToLowerInvariant();
            if (lower == "success" || lower == "warning" || lower == "danger")
                return lower;

            if (lower == "error")
                return "danger";

            return "info";
        }

        // === Pause Menu Forwarding Facade (delegates to PauseMenuViewAdapter) ===

        public void SetPauseMenuVisible(bool visible)
        {
            var pause = ResolvePauseMenu();
            if (pause != null)
            {
                pause.SetPauseMenuVisible(visible);
                return;
            }

            _fallbackPauseVisible = visible;
            _fallbackQuitConfirmVisible = false;
        }

        public void ResumeFromPause()
        {
            var pause = ResolvePauseMenu();
            if (pause != null)
            {
                pause.ResumeFromPause();
                return;
            }

            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetPaused(false);
            }
            else
            {
                _fallbackPauseVisible = false;
                _fallbackQuitConfirmVisible = false;
            }
        }

        public void ShowQuitConfirmation()
        {
            var pause = ResolvePauseMenu();
            if (pause != null)
            {
                pause.ShowQuitConfirmation();
                return;
            }

            if (_fallbackPauseVisible)
            {
                _fallbackQuitConfirmVisible = true;
            }
        }

        public void CancelQuitConfirmation()
        {
            var pause = ResolvePauseMenu();
            if (pause != null)
            {
                pause.CancelQuitConfirmation();
                return;
            }

            _fallbackQuitConfirmVisible = false;
        }

        public void ConfirmQuitWithoutSaving()
        {
            var pause = ResolvePauseMenu();
            if (pause != null)
            {
                pause.ConfirmQuitWithoutSaving();
                return;
            }

            _fallbackQuitConfirmedCount++;
            _fallbackPauseVisible = false;
            _fallbackQuitConfirmVisible = false;
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();
            _fallbackQuitActionOverride?.Invoke();
        }

        private static PauseMenuViewAdapter ResolvePauseMenu()
        {
            return GameCompositionRoot.Instance?.PauseMenuView
                ?? FindAnyObjectByType<PauseMenuViewAdapter>(FindObjectsInactive.Include);
        }
    }
}