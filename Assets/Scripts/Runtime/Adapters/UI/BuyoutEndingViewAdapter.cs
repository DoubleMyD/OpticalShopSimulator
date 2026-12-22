using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.UI;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Dedicated Unity UI Toolkit adapter for /BuyoutEndingUIDocument (Sort Order = 60 in Inspector).
    /// Surfaces the Commercial Buyout Victory & Free Play ending overlay once upon acquiring LuxOptic Corp,
    /// manages modal focus / [Esc] via UiFocusService without mutating UIDocument.sortingOrder or Time.timeScale,
    /// and never re-triggers when loading an existing Free Play save (GDD §20.13, UI-005).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class BuyoutEndingViewAdapter : MonoBehaviour, IBuyoutEndingView
    {
        [Header("Input")]
        [SerializeField] private CInputHandler _inputHandler;

        private UIDocument _uiDocument;
        private BuyoutEndingPresenter _presenter;
        private UnityDomainEventBus _subscribedBus;
        private UiFocusService _activeFocusService;
        private UiFocusService _fallbackFocusService;
        private bool _hasFocus;
        private bool _isStandalone;
        private bool _isUiWired;

        // Declarative UXML references
        private VisualElement _overlay;
        private Label _lblBadge;
        private Label _lblTitle;
        private Label _lblSequence;
        private Label _lblStatsTitle;
        private Label _lblDaysLabel;
        private Label _lblDaysValue;
        private Label _lblRevenueLabel;
        private Label _lblRevenueValue;
        private Label _lblPerfectFitLabel;
        private Label _lblPerfectFitValue;
        private Label _lblReputationLabel;
        private Label _lblReputationValue;
        private Label _lblCashLabel;
        private Label _lblCashValue;
        private Label _lblFreePlayNotice;
        private Button _btnContinueFreePlay;
        private Button _btnReturnToMenu;
        private Label _lblDismissHint;

        public BuyoutEndingPresenter Presenter => _presenter;
        public BuyoutEndingViewModel CurrentViewModel { get; private set; }
        public bool IsVisible => _presenter != null && _presenter.IsVisible;
        public int ContinueFreePlayCount { get; private set; }
        public int ReturnToMenuCount { get; private set; }
        public Action ReturnToMenuOverride { get; set; }

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void Start()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (_presenter != null && !_isStandalone)
            {
                SubscribeToEventBus(GameCompositionRoot.Instance?.EventBus);
            }
        }

        private void OnDisable()
        {
            UnbindControls();
            UnsubscribeFromEventBus();
            _isUiWired = false;

            if (_hasFocus || IsVisible)
            {
                ReleaseUiFocus();
                _presenter?.HandleGameLoaded(_presenter.HasShownEnding);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromEventBus();
            ReleaseUiFocus();
        }

        private void Update()
        {
            if (!_isStandalone && _presenter == null && GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsInitialized)
            {
                EnsureInitialized();
            }

            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
                if (CurrentViewModel != null)
                {
                    Render(CurrentViewModel);
                }
            }
        }

        public void InitializeStandalone(BuyoutEndingPresenter presenter)
        {
            UnsubscribeFromEventBus();
            _isStandalone = true;
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            EnsureUiBound();

            if (_presenter.CurrentViewModel != null)
            {
                Render(_presenter.CurrentViewModel);
            }
        }

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            EnsureUiBound();

            if (_isStandalone)
                return;

            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            if (_presenter == null)
            {
                var progression = gcr.ShopProgressionRepository?.GetProgression();
                var wallet = gcr.WalletRepository?.GetWallet();
                int initialWalletBaseline = progression != null && progression.FinancialReportHistory.Count > 0
                    ? (wallet?.History?.Count ?? 0)
                    : 0;

                _presenter = new BuyoutEndingPresenter(
                    this,
                    gcr.DayCycleRepository,
                    gcr.WalletRepository,
                    gcr.ReputationRepository,
                    gcr.ShopProgressionRepository,
                    onContinueFreePlay: HandleContinueFreePlayConfirmed,
                    onReturnToMenu: HandleReturnToMenuConfirmed,
                    initialDayWalletTxStartIndex: initialWalletBaseline);

                bool alreadyComplete = IsBuyoutAlreadyComplete(gcr);
                if (alreadyComplete)
                {
                    _presenter.HandleGameLoaded(buyoutAlreadyComplete: true);
                }
            }

            SubscribeToEventBus(gcr.EventBus);
        }

        public void BindVisualTree(VisualElement root)
        {
            UnbindControls();

            if (root == null)
            {
                ClearElementReferences();
                _isUiWired = false;
                return;
            }

            _overlay = root.Q<VisualElement>("buyout-ending-overlay");
            _lblBadge = root.Q<Label>("lbl-buyout-badge");
            _lblTitle = root.Q<Label>("lbl-buyout-title");
            _lblSequence = root.Q<Label>("lbl-buyout-sequence");
            _lblStatsTitle = root.Q<Label>("lbl-buyout-stats-title");
            _lblDaysLabel = root.Q<Label>("lbl-buyout-days-label");
            _lblDaysValue = root.Q<Label>("lbl-buyout-days-value");
            _lblRevenueLabel = root.Q<Label>("lbl-buyout-revenue-label");
            _lblRevenueValue = root.Q<Label>("lbl-buyout-revenue-value");
            _lblPerfectFitLabel = root.Q<Label>("lbl-buyout-perfectfit-label");
            _lblPerfectFitValue = root.Q<Label>("lbl-buyout-perfectfit-value");
            _lblReputationLabel = root.Q<Label>("lbl-buyout-reputation-label");
            _lblReputationValue = root.Q<Label>("lbl-buyout-reputation-value");
            _lblCashLabel = root.Q<Label>("lbl-buyout-cash-label");
            _lblCashValue = root.Q<Label>("lbl-buyout-cash-value");
            _lblFreePlayNotice = root.Q<Label>("lbl-buyout-freeplay-notice");
            _btnContinueFreePlay = root.Q<Button>("btn-buyout-continue-freeplay");
            _btnReturnToMenu = root.Q<Button>("btn-buyout-return-menu");
            _lblDismissHint = root.Q<Label>("lbl-buyout-dismiss-hint");

            ApplyStaticStringKeys();
            BindControls();
            _isUiWired = true;
        }

        public void Render(BuyoutEndingViewModel vm)
        {
            CurrentViewModel = vm;
            if (vm == null)
                return;

            EnsureUiBound();

            SetElementVisible(_overlay, vm.IsVisible);

            if (_lblBadge != null) _lblBadge.text = vm.BadgeText ?? string.Empty;
            if (_lblTitle != null) _lblTitle.text = vm.TitleText ?? string.Empty;
            if (_lblSequence != null) _lblSequence.text = vm.SequenceText ?? string.Empty;
            if (_lblStatsTitle != null) _lblStatsTitle.text = vm.StatsSectionTitle ?? string.Empty;
            if (_lblDaysValue != null) _lblDaysValue.text = vm.DaysPlayedText ?? string.Empty;
            if (_lblRevenueValue != null) _lblRevenueValue.text = vm.TotalRevenueText ?? string.Empty;
            if (_lblPerfectFitValue != null) _lblPerfectFitValue.text = vm.PerfectFitCountText ?? string.Empty;
            if (_lblReputationValue != null) _lblReputationValue.text = vm.ReputationText ?? string.Empty;
            if (_lblCashValue != null) _lblCashValue.text = vm.FinalCashText ?? string.Empty;
            if (_lblFreePlayNotice != null) _lblFreePlayNotice.text = vm.FreePlayNoticeText ?? string.Empty;
            if (_btnContinueFreePlay != null) _btnContinueFreePlay.text = vm.ContinueFreePlayButtonText ?? string.Empty;
            if (_btnReturnToMenu != null) _btnReturnToMenu.text = vm.ReturnToMenuButtonText ?? string.Empty;
            if (_lblDismissHint != null) _lblDismissHint.text = vm.DismissHintText ?? string.Empty;
        }

        public void ShowVictorySequence(bool force = false)
        {
            EnsureInitialized();
            if (_presenter == null)
                return;

            CloseLaptopHubIfOpen();

            _presenter.ShowVictorySequence(force);
            if (_presenter.IsVisible)
            {
                AcquireUiFocusIfNeeded();
            }
        }

        public void ContinueInFreePlay()
        {
            EnsureInitialized();
            if (_presenter == null)
            {
                ReleaseUiFocus();
                return;
            }

            _presenter.ContinueInFreePlay();
            ReleaseUiFocus();
        }

        public void ReturnToMenu()
        {
            EnsureInitialized();
            if (_presenter == null)
            {
                HandleReturnToMenuConfirmed();
                return;
            }

            _presenter.ReturnToMenu();
        }

        private void OnRivalAcquired(RivalAcquiredDomainEvent evt)
        {
            if (evt == null)
                return;

            ShowVictorySequence();
        }

        private void OnDayAdvanced(DayAdvancedDomainEvent evt)
        {
            _presenter?.HandleDayAdvanced();
        }

        private void OnGameLoaded(GameLoadedDomainEvent evt)
        {
            ReleaseUiFocus();
            bool buyoutComplete = IsBuyoutAlreadyComplete(GameCompositionRoot.Instance);
            _presenter?.HandleGameLoaded(buyoutComplete);
        }

        private void HandleContinueFreePlayConfirmed()
        {
            ContinueFreePlayCount++;
            ReleaseUiFocus();
        }

        private void HandleReturnToMenuConfirmed()
        {
            ReturnToMenuCount++;

            if (GameCompositionRoot.Instance != null)
            {
                if (GameCompositionRoot.Instance.IsPaused)
                {
                    GameCompositionRoot.Instance.SetPaused(false);
                }
                GameCompositionRoot.Instance.UiFocusService?.Clear();
            }
            else
            {
                ReleaseUiFocus();
            }

            _hasFocus = false;
            _activeFocusService = null;
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();

            if (ReturnToMenuOverride != null)
            {
                ReturnToMenuOverride.Invoke();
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

        private void HandleEscape()
        {
            _presenter?.HandleEscape();
        }

        private static bool IsBuyoutAlreadyComplete(GameCompositionRoot gcr)
        {
            if (gcr == null)
                return false;

            bool rivalComplete = gcr.RivalRepository?.GetRivalShop()?.BuyoutComplete ?? false;
            bool progressionComplete = gcr.ShopProgressionRepository?.GetProgression()?.BuyoutComplete ?? false;
            return rivalComplete || progressionComplete;
        }

        private static void CloseLaptopHubIfOpen()
        {
            var laptopHub = GameCompositionRoot.Instance?.LaptopHubView
                ?? FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            if (laptopHub != null && laptopHub.IsVisible)
            {
                laptopHub.CloseHub();
            }
        }

        private void SubscribeToEventBus(UnityDomainEventBus bus)
        {
            if (bus == null || _subscribedBus == bus)
                return;

            UnsubscribeFromEventBus();

            _subscribedBus = bus;
            _subscribedBus.Subscribe<RivalAcquiredDomainEvent>(OnRivalAcquired);
            _subscribedBus.Subscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
            _subscribedBus.Subscribe<GameLoadedDomainEvent>(OnGameLoaded);
        }

        private void UnsubscribeFromEventBus()
        {
            if (_subscribedBus == null)
                return;

            _subscribedBus.Unsubscribe<RivalAcquiredDomainEvent>(OnRivalAcquired);
            _subscribedBus.Unsubscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
            _subscribedBus.Unsubscribe<GameLoadedDomainEvent>(OnGameLoaded);
            _subscribedBus = null;
        }

        private void EnsureUiBound()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
            }
        }

        private void ApplyStaticStringKeys()
        {
            if (_lblDaysLabel != null) _lblDaysLabel.text = UiStringKeys.BuyoutEndingStatDaysLabel;
            if (_lblRevenueLabel != null) _lblRevenueLabel.text = UiStringKeys.BuyoutEndingStatRevenueLabel;
            if (_lblPerfectFitLabel != null) _lblPerfectFitLabel.text = UiStringKeys.BuyoutEndingStatPerfectFitLabel;
            if (_lblReputationLabel != null) _lblReputationLabel.text = UiStringKeys.BuyoutEndingStatReputationLabel;
            if (_lblCashLabel != null) _lblCashLabel.text = UiStringKeys.BuyoutEndingStatCashLabel;
        }

        private void BindControls()
        {
            if (_btnContinueFreePlay != null) _btnContinueFreePlay.clicked += ContinueInFreePlay;
            if (_btnReturnToMenu != null) _btnReturnToMenu.clicked += ReturnToMenu;
        }

        private void UnbindControls()
        {
            if (_btnContinueFreePlay != null) _btnContinueFreePlay.clicked -= ContinueInFreePlay;
            if (_btnReturnToMenu != null) _btnReturnToMenu.clicked -= ReturnToMenu;
        }

        private void ClearElementReferences()
        {
            _overlay = null;
            _lblBadge = null;
            _lblTitle = null;
            _lblSequence = null;
            _lblStatsTitle = null;
            _lblDaysLabel = null;
            _lblDaysValue = null;
            _lblRevenueLabel = null;
            _lblRevenueValue = null;
            _lblPerfectFitLabel = null;
            _lblPerfectFitValue = null;
            _lblReputationLabel = null;
            _lblReputationValue = null;
            _lblCashLabel = null;
            _lblCashValue = null;
            _lblFreePlayNotice = null;
            _btnContinueFreePlay = null;
            _btnReturnToMenu = null;
            _lblDismissHint = null;
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList(UIConstants.HiddenClass, !visible);
        }

        private UiFocusService ResolveFocusService()
        {
            var service = GameCompositionRoot.Instance?.UiFocusService;
            if (service != null)
                return service;

            if (_fallbackFocusService == null)
            {
                _fallbackFocusService = new UiFocusService(
                    _inputHandler,
                    () => _inputHandler != null ? _inputHandler : (_inputHandler = FindAnyObjectByType<CInputHandler>()));
            }

            return _fallbackFocusService;
        }

        private void AcquireUiFocusIfNeeded()
        {
            if (_hasFocus)
                return;

            _activeFocusService = ResolveFocusService();
            _activeFocusService.PushFocus(this, CInputHandler.InputState.UI, HandleEscape);
            _hasFocus = true;
        }

        private void ReleaseUiFocus()
        {
            if (!_hasFocus)
                return;

            var service = _activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService ?? _fallbackFocusService;
            service?.PopFocus(this);
            _activeFocusService = null;
            _hasFocus = false;
        }
    }
}
