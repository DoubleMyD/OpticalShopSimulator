using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Persistence;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Unity UI Toolkit adapter for /EndOfDaySummaryUIDocument (Sort Order = 50 in Inspector).
    /// Renders Dual-Mode End-of-Day summaries (ShiftSummary on Open -> Night, OvernightReport after Office Bed)
    /// without mutating UIDocument.sortingOrder or Time.timeScale at runtime (UI-003).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class EndOfDaySummaryViewAdapter : MonoBehaviour, IEndOfDaySummaryView
    {
        [Header("Input")]
        [SerializeField] private CInputHandler _inputHandler;

        private UIDocument _uiDocument;
        private EndOfDaySummaryPresenter _presenter;
        private UnityDomainEventBus _subscribedBus;
        private UiFocusService _activeFocusService;
        private UiFocusService _fallbackFocusService;
        private bool _hasFocus;
        private bool _isUiWired;

        // Declarative UXML references
        private VisualElement _overlay;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblStatusBadge;
        private Label _lblSavedBadge;
        private VisualElement _levelUpBanner;
        private Label _lblLevelUp;

        private Label _lblSectionFinances;
        private Label _lblCoreLabel;
        private Label _lblCoreValue;
        private Label _lblTargetLabel;
        private Label _lblTargetValue;
        private Label _lblAncillaryLabel;
        private Label _lblAncillaryValue;
        private Label _lblExpensesLabel;
        private Label _lblExpensesValue;
        private Label _lblNetLabel;
        private Label _lblNetValue;
        private Label _lblBalanceLabel;
        private Label _lblBalanceValue;
        private VisualElement _rowDebt;
        private Label _lblDebtLabel;
        private Label _lblDebtValue;

        private Label _lblSectionOperations;
        private Label _lblSalesRepairsLabel;
        private Label _lblSalesRepairsValue;
        private Label _lblWalkoutsLabel;
        private Label _lblWalkoutsValue;
        private Label _lblReputationLabel;
        private Label _lblReputationValue;
        private Label _lblXpLabel;
        private Label _lblXpValue;

        private Label _lblSectionRival;
        private Label _lblRivalSummary;
        private Label _lblRivalSecondary;

        private VisualElement _sectionLogistics;
        private Label _lblSectionLogistics;
        private Label _lblLogisticsSummary;
        private VisualElement _rivalAlertBox;
        private Label _lblRivalAlert;

        private Button _btnContinue;

        public EndOfDaySummaryPresenter Presenter => _presenter;
        public EndOfDaySummaryViewModel CurrentViewModel { get; private set; }
        public bool IsVisible => _presenter != null && _presenter.IsVisible;
        public EndOfDaySummaryMode? CurrentMode => _presenter?.CurrentMode;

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
            if (_presenter != null)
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
                _presenter?.HideSilently();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromEventBus();
            ReleaseUiFocus();
        }

        private void Update()
        {
            if (_presenter == null && GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsInitialized)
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

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            var gcr = GameCompositionRoot.Instance;
            if (_presenter == null && gcr != null && gcr.IsInitialized)
            {
                _presenter = new EndOfDaySummaryPresenter(
                    this,
                    gcr.DayCycleRepository,
                    gcr.WalletRepository,
                    gcr.ReputationRepository,
                    gcr.RivalRepository,
                    gcr.ShopProgressionRepository,
                    gcr.CatalogProvider,
                    activeRosterCountsProvider: ResolveActiveRosterCounts,
                    onDismissed: ReleaseUiFocus);
            }

            if (gcr != null && gcr.EventBus != null)
            {
                SubscribeToEventBus(gcr.EventBus);
            }

            EnsureUiBound();
        }

        /// <summary>
        /// Allows EditMode adapter tests to inject a standalone presenter and VisualTree directly.
        /// </summary>
        public void InitializeForTests(EndOfDaySummaryPresenter presenter)
        {
            UnsubscribeFromEventBus();
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            EnsureUiBound();
            if (_presenter.CurrentViewModel != null)
            {
                Render(_presenter.CurrentViewModel);
            }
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

            _overlay = root.Q<VisualElement>("eod-summary-overlay");
            _lblTitle = root.Q<Label>("lbl-eod-title");
            _lblSubtitle = root.Q<Label>("lbl-eod-subtitle");
            _lblStatusBadge = root.Q<Label>("lbl-eod-status-badge");
            _lblSavedBadge = root.Q<Label>("lbl-eod-saved-badge");
            _levelUpBanner = root.Q<VisualElement>("eod-levelup-banner");
            _lblLevelUp = root.Q<Label>("lbl-eod-levelup");

            _lblSectionFinances = root.Q<Label>("lbl-eod-section-finances");
            _lblCoreLabel = root.Q<Label>("lbl-eod-core-label");
            _lblCoreValue = root.Q<Label>("lbl-eod-core-value");
            _lblTargetLabel = root.Q<Label>("lbl-eod-target-label");
            _lblTargetValue = root.Q<Label>("lbl-eod-target-value");
            _lblAncillaryLabel = root.Q<Label>("lbl-eod-ancillary-label");
            _lblAncillaryValue = root.Q<Label>("lbl-eod-ancillary-value");
            _lblExpensesLabel = root.Q<Label>("lbl-eod-expenses-label");
            _lblExpensesValue = root.Q<Label>("lbl-eod-expenses-value");
            _lblNetLabel = root.Q<Label>("lbl-eod-net-label");
            _lblNetValue = root.Q<Label>("lbl-eod-net-value");
            _lblBalanceLabel = root.Q<Label>("lbl-eod-balance-label");
            _lblBalanceValue = root.Q<Label>("lbl-eod-balance-value");
            _rowDebt = root.Q<VisualElement>("eod-row-debt");
            _lblDebtLabel = root.Q<Label>("lbl-eod-debt-label");
            _lblDebtValue = root.Q<Label>("lbl-eod-debt-value");

            _lblSectionOperations = root.Q<Label>("lbl-eod-section-operations");
            _lblSalesRepairsLabel = root.Q<Label>("lbl-eod-sales-repairs-label");
            _lblSalesRepairsValue = root.Q<Label>("lbl-eod-sales-repairs-value");
            _lblWalkoutsLabel = root.Q<Label>("lbl-eod-walkouts-label");
            _lblWalkoutsValue = root.Q<Label>("lbl-eod-walkouts-value");
            _lblReputationLabel = root.Q<Label>("lbl-eod-reputation-label");
            _lblReputationValue = root.Q<Label>("lbl-eod-reputation-value");
            _lblXpLabel = root.Q<Label>("lbl-eod-xp-label");
            _lblXpValue = root.Q<Label>("lbl-eod-xp-value");

            _lblSectionRival = root.Q<Label>("lbl-eod-section-rival");
            _lblRivalSummary = root.Q<Label>("lbl-eod-rival-summary");
            _lblRivalSecondary = root.Q<Label>("lbl-eod-rival-secondary");

            _sectionLogistics = root.Q<VisualElement>("eod-section-logistics");
            _lblSectionLogistics = root.Q<Label>("lbl-eod-section-logistics");
            _lblLogisticsSummary = root.Q<Label>("lbl-eod-logistics-summary");
            _rivalAlertBox = root.Q<VisualElement>("eod-rival-alert-box");
            _lblRivalAlert = root.Q<Label>("lbl-eod-rival-alert");

            _btnContinue = root.Q<Button>("btn-eod-continue");

            ApplyStaticStringKeys();
            BindControls();
            _isUiWired = true;
        }

        public void Render(EndOfDaySummaryViewModel vm)
        {
            CurrentViewModel = vm;
            if (vm == null)
                return;

            EnsureUiBound();

            SetElementVisible(_overlay, vm.IsVisible);

            if (_lblTitle != null) _lblTitle.text = vm.TitleText ?? string.Empty;
            if (_lblSubtitle != null) _lblSubtitle.text = vm.SubtitleText ?? string.Empty;

            if (_lblStatusBadge != null)
            {
                bool hasStatus = !string.IsNullOrEmpty(vm.StatusBadgeText);
                _lblStatusBadge.text = vm.StatusBadgeText ?? string.Empty;
                SetElementVisible(_lblStatusBadge, hasStatus);
                _lblStatusBadge.EnableInClassList("eod-badge--success", vm.IsSuccessBadge);
                _lblStatusBadge.EnableInClassList("eod-badge--warning", vm.IsWarningBadge);
            }

            if (_lblSavedBadge != null)
            {
                _lblSavedBadge.text = vm.SavedBadgeText ?? string.Empty;
                SetElementVisible(_lblSavedBadge, vm.ShowSavedBadge);
            }

            SetElementVisible(_levelUpBanner, vm.DidLevelUp);
            if (_lblLevelUp != null) _lblLevelUp.text = vm.LevelUpBannerText ?? string.Empty;

            if (_lblCoreValue != null)
            {
                _lblCoreValue.text = vm.CoreRevenueText ?? string.Empty;
                _lblCoreValue.EnableInClassList("eod-value--positive", vm.IsTargetMet);
                _lblCoreValue.EnableInClassList("eod-value--warning", !vm.IsTargetMet);
            }

            if (_lblTargetValue != null) _lblTargetValue.text = vm.TargetRevenueText ?? string.Empty;
            if (_lblAncillaryValue != null) _lblAncillaryValue.text = vm.AncillaryRevenueText ?? string.Empty;
            if (_lblExpensesValue != null) _lblExpensesValue.text = vm.TotalExpensesText ?? string.Empty;

            if (_lblNetValue != null)
            {
                _lblNetValue.text = vm.NetProfitText ?? string.Empty;
                _lblNetValue.EnableInClassList("eod-value--positive", vm.IsNetProfitPositive);
                _lblNetValue.EnableInClassList("eod-value--negative", !vm.IsNetProfitPositive);
            }

            if (_lblBalanceValue != null) _lblBalanceValue.text = vm.EndingBalanceText ?? string.Empty;
            SetElementVisible(_rowDebt, vm.ShowCreditDebtRow);
            if (_lblDebtValue != null) _lblDebtValue.text = vm.CreditDebtText ?? string.Empty;

            if (_lblSalesRepairsValue != null) _lblSalesRepairsValue.text = vm.SalesRepairsText ?? string.Empty;
            if (_lblWalkoutsValue != null)
            {
                _lblWalkoutsValue.text = vm.WalkoutsText ?? string.Empty;
                _lblWalkoutsValue.EnableInClassList("eod-value--negative", vm.WalkoutCount > 0);
            }

            if (_lblReputationValue != null) _lblReputationValue.text = vm.ReputationText ?? string.Empty;
            if (_lblXpValue != null)
            {
                _lblXpValue.text = vm.XpEarnedText ?? string.Empty;
                _lblXpValue.EnableInClassList("eod-value--positive", vm.XpEarned > 0);
                _lblXpValue.EnableInClassList("eod-value--negative", vm.XpEarned < 0);
            }

            if (_lblRivalSummary != null) _lblRivalSummary.text = vm.RivalSummaryText ?? string.Empty;
            if (_lblRivalSecondary != null)
            {
                _lblRivalSecondary.text = vm.RivalSecondaryText ?? string.Empty;
                SetElementVisible(_lblRivalSecondary, vm.ShowRivalSecondaryText);
            }

            SetElementVisible(_sectionLogistics, vm.ShowLogisticsSection);
            if (_lblLogisticsSummary != null) _lblLogisticsSummary.text = vm.LogisticsSummaryText ?? string.Empty;
            SetElementVisible(_rivalAlertBox, vm.HasRivalAlert);
            if (_lblRivalAlert != null) _lblRivalAlert.text = vm.RivalAlertText ?? string.Empty;

            if (_btnContinue != null) _btnContinue.text = vm.ContinueButtonText ?? string.Empty;
        }

        public void ShowShiftSummary()
        {
            EnsureInitialized();
            if (_presenter == null)
                return;

            _presenter.ShowShiftSummary();
            if (_presenter.IsVisible)
            {
                AcquireUiFocusIfNeeded();
            }
        }

        public void ShowOvernightReport(SleepAndAdvanceDayResult sleepResult)
        {
            if (sleepResult == null)
                return;

            EnsureInitialized();
            if (_presenter == null)
                return;

            _presenter.ShowOvernightReport(sleepResult);
            if (_presenter.IsVisible)
            {
                AcquireUiFocusIfNeeded();
            }
        }

        public void Dismiss()
        {
            if (_presenter == null)
            {
                ReleaseUiFocus();
                return;
            }

            _presenter.Dismiss();
            ReleaseUiFocus();
        }

        private void OnPhaseChanged(PhaseChangedDomainEvent evt)
        {
            if (evt == null)
                return;

            if (evt.PreviousPhase == DayPhase.Open && evt.NewPhase == DayPhase.Night)
            {
                ShowShiftSummary();
            }
            else if (evt.NewPhase == DayPhase.Open && IsVisible)
            {
                // Auto-dismiss cleanly if an automated flow or debug hotkey opens the shop while a report is up.
                Dismiss();
            }
        }

        private void OnForcedCloseTriggered(ForcedCloseTriggeredDomainEvent evt)
        {
            if (evt == null)
                return;

            _presenter?.RecordForcedCloseRemainingCustomers(evt.RemainingCustomerCount);
        }

        private void OnCustomerExited(CustomerExitedDomainEvent evt)
        {
            if (evt == null || evt.ExitState != CustomerStateId.ExitWalkout)
                return;

            _presenter?.RecordCustomerWalkout();
        }

        private void OnGameLoaded(GameLoadedDomainEvent evt)
        {
            ReleaseUiFocus();
            _presenter?.HideSilently();

            var gcr = GameCompositionRoot.Instance;
            var wallet = gcr?.WalletRepository?.GetWallet();
            var rep = gcr?.ReputationRepository?.GetReputationEngine();
            _presenter?.ResetDayTracking(
                wallet?.History.Count ?? 0,
                rep?.CurrentXP ?? 0,
                rep?.CurrentLevel ?? 1);
        }

        private void HandleEscape()
        {
            _presenter?.HandleEscape();
        }

        private void SubscribeToEventBus(UnityDomainEventBus bus)
        {
            if (bus == null || _subscribedBus == bus)
                return;

            UnsubscribeFromEventBus();

            _subscribedBus = bus;
            _subscribedBus.Subscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            _subscribedBus.Subscribe<ForcedCloseTriggeredDomainEvent>(OnForcedCloseTriggered);
            _subscribedBus.Subscribe<CustomerExitedDomainEvent>(OnCustomerExited);
            _subscribedBus.Subscribe<GameLoadedDomainEvent>(OnGameLoaded);
        }

        private void UnsubscribeFromEventBus()
        {
            if (_subscribedBus == null)
                return;

            _subscribedBus.Unsubscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            _subscribedBus.Unsubscribe<ForcedCloseTriggeredDomainEvent>(OnForcedCloseTriggered);
            _subscribedBus.Unsubscribe<CustomerExitedDomainEvent>(OnCustomerExited);
            _subscribedBus.Unsubscribe<GameLoadedDomainEvent>(OnGameLoaded);
            _subscribedBus = null;
        }

        private static (int optical, int repair)? ResolveActiveRosterCounts()
        {
            var roster = GameCompositionRoot.Instance?.ActiveDailyRoster;
            if (roster == null)
                return null;

            if (roster.IsRosterFullySpawned || roster.IsServiceWindowClosed)
            {
                return (roster.ActualSpawnedOpticalCount, roster.ActualSpawnedRepairCount);
            }

            return (
                Math.Max(0, roster.BaselineOpticalCount - roster.SuppressedOpticalCount),
                Math.Max(0, roster.BaselineRepairCount - roster.DroppedRepairCount));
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
            if (_lblSectionFinances != null) _lblSectionFinances.text = UiStringKeys.EndOfDaySectionFinances;
            if (_lblSectionOperations != null) _lblSectionOperations.text = UiStringKeys.EndOfDaySectionOperations;
            if (_lblSectionRival != null) _lblSectionRival.text = UiStringKeys.EndOfDaySectionRival;
            if (_lblSectionLogistics != null) _lblSectionLogistics.text = UiStringKeys.EndOfDaySectionLogistics;

            if (_lblCoreLabel != null) _lblCoreLabel.text = UiStringKeys.EndOfDayLabelCoreRevenue;
            if (_lblTargetLabel != null) _lblTargetLabel.text = UiStringKeys.EndOfDayLabelTargetRevenue;
            if (_lblAncillaryLabel != null) _lblAncillaryLabel.text = UiStringKeys.EndOfDayLabelAncillaryRevenue;
            if (_lblExpensesLabel != null) _lblExpensesLabel.text = UiStringKeys.EndOfDayLabelTotalExpenses;
            if (_lblNetLabel != null) _lblNetLabel.text = UiStringKeys.EndOfDayLabelNetProfit;
            if (_lblBalanceLabel != null) _lblBalanceLabel.text = UiStringKeys.EndOfDayLabelEndingBalance;
            if (_lblDebtLabel != null) _lblDebtLabel.text = UiStringKeys.EndOfDayLabelCreditDebt;

            if (_lblSalesRepairsLabel != null) _lblSalesRepairsLabel.text = UiStringKeys.EndOfDayLabelSalesRepairs;
            if (_lblWalkoutsLabel != null) _lblWalkoutsLabel.text = UiStringKeys.EndOfDayLabelWalkouts;
            if (_lblReputationLabel != null) _lblReputationLabel.text = UiStringKeys.EndOfDayLabelReputation;
            if (_lblXpLabel != null) _lblXpLabel.text = UiStringKeys.EndOfDayLabelXpEarned;
        }

        private void BindControls()
        {
            if (_btnContinue != null) _btnContinue.clicked += Dismiss;
        }

        private void UnbindControls()
        {
            if (_btnContinue != null) _btnContinue.clicked -= Dismiss;
        }

        private void ClearElementReferences()
        {
            _overlay = null;
            _lblTitle = null;
            _lblSubtitle = null;
            _lblStatusBadge = null;
            _lblSavedBadge = null;
            _levelUpBanner = null;
            _lblLevelUp = null;
            _lblSectionFinances = null;
            _lblCoreLabel = null;
            _lblCoreValue = null;
            _lblTargetLabel = null;
            _lblTargetValue = null;
            _lblAncillaryLabel = null;
            _lblAncillaryValue = null;
            _lblExpensesLabel = null;
            _lblExpensesValue = null;
            _lblNetLabel = null;
            _lblNetValue = null;
            _lblBalanceLabel = null;
            _lblBalanceValue = null;
            _rowDebt = null;
            _lblDebtLabel = null;
            _lblDebtValue = null;
            _lblSectionOperations = null;
            _lblSalesRepairsLabel = null;
            _lblSalesRepairsValue = null;
            _lblWalkoutsLabel = null;
            _lblWalkoutsValue = null;
            _lblReputationLabel = null;
            _lblReputationValue = null;
            _lblXpLabel = null;
            _lblXpValue = null;
            _lblSectionRival = null;
            _lblRivalSummary = null;
            _lblRivalSecondary = null;
            _sectionLogistics = null;
            _lblSectionLogistics = null;
            _lblLogisticsSummary = null;
            _rivalAlertBox = null;
            _lblRivalAlert = null;
            _btnContinue = null;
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