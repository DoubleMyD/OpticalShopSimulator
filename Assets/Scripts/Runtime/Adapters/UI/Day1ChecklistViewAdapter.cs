using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.UI;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Dedicated non-modal Unity UI Toolkit adapter for /Day1ChecklistUIDocument (Sort Order = 11 in Inspector).
    /// Binds declarative Day1Checklist.uxml to the pure C# IDay1ChecklistView contract without mutating
    /// UiFocusService, Time.timeScale, or UIDocument.sortingOrder (GDD §2.1, UI-004).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class Day1ChecklistViewAdapter : MonoBehaviour, IDay1ChecklistView
    {
        private const string RowCurrentClass = "checklist-row--current";
        private const string RowDoneClass = "checklist-row--done";

        [Header("Optional Scene Wiring")]
        [SerializeField] private LaptopHubViewAdapter _laptopHubView;

        private UIDocument _uiDocument;
        private Day1ChecklistPresenter _presenter;
        private UnityDomainEventBus _subscribedBus;
        private LaptopHubPresenter _subscribedLaptopPresenter;
        private bool _isStandalone;
        private bool _isUiWired;

        // Declarative UXML references (fixed 4 rows — zero procedural VisualElement creation)
        private VisualElement _root;
        private VisualElement _card;
        private Label _lblTitle;
        private Label _lblPhaseBadge;
        private Label _lblProgress;
        private Label _lblFooter;
        private readonly VisualElement[] _rows = new VisualElement[Day1ChecklistPresenter.MaxVisibleItems];
        private readonly Label[] _markers = new Label[Day1ChecklistPresenter.MaxVisibleItems];
        private readonly Label[] _texts = new Label[Day1ChecklistPresenter.MaxVisibleItems];

        public Day1ChecklistPresenter Presenter => _presenter;
        public Day1ChecklistViewModel CurrentViewModel { get; private set; }
        public bool IsChecklistVisible => _presenter != null && _presenter.IsVisible;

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
                EnsureLaptopHooksBound();
            }
        }

        private void OnDisable()
        {
            UnsubscribeFromEventBus();
            UnsubscribeFromLaptop();
            _isUiWired = false;
        }

        private void OnDestroy()
        {
            UnsubscribeFromEventBus();
            UnsubscribeFromLaptop();
        }

        private void Update()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
                if (CurrentViewModel != null)
                {
                    Render(CurrentViewModel);
                }
            }

            if (_presenter != null && !_isStandalone && _subscribedLaptopPresenter == null)
            {
                EnsureLaptopHooksBound();
            }
        }

        public void InitializeStandalone(Day1ChecklistPresenter presenter)
        {
            UnsubscribeFromEventBus();
            UnsubscribeFromLaptop();
            _isStandalone = true;
            _presenter = presenter;
            EnsureUiBound();

            if (_presenter?.CurrentViewModel != null)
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

            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null || !compRoot.IsInitialized)
                return;

            if (_presenter == null)
            {
                _presenter = new Day1ChecklistPresenter(
                    this,
                    compRoot.DayCycleRepository,
                    compRoot.ShopProgressionRepository,
                    compRoot.Inventory,
                    compRoot.WalletRepository);
            }

            SubscribeToEventBus(compRoot.EventBus);
            EnsureLaptopHooksBound();
            _presenter.Refresh();
        }

        public void RefreshChecklist()
        {
            EnsureInitialized();
            _presenter?.Refresh();
        }

        public void BindVisualTree(VisualElement root)
        {
            if (root == null)
            {
                ClearElementReferences();
                _isUiWired = false;
                return;
            }

            root.pickingMode = PickingMode.Ignore;

            _root = root.Q<VisualElement>("day1-checklist-root");
            _card = root.Q<VisualElement>("day1-checklist-card");
            _lblTitle = root.Q<Label>("lbl-checklist-title");
            _lblPhaseBadge = root.Q<Label>("lbl-checklist-phase");
            _lblProgress = root.Q<Label>("lbl-checklist-progress");
            _lblFooter = root.Q<Label>("lbl-checklist-footer");

            for (int i = 0; i < Day1ChecklistPresenter.MaxVisibleItems; i++)
            {
                _rows[i] = root.Q<VisualElement>($"checklist-row-{i}");
                _markers[i] = root.Q<Label>($"lbl-checklist-marker-{i}");
                _texts[i] = root.Q<Label>($"lbl-checklist-text-{i}");
            }

            if (_root != null) _root.pickingMode = PickingMode.Ignore;
            if (_card != null) _card.pickingMode = PickingMode.Ignore;

            ApplyStaticStringKeys();
            _isUiWired = true;
        }

        public void Render(Day1ChecklistViewModel viewModel)
        {
            CurrentViewModel = viewModel;
            if (viewModel == null)
                return;

            EnsureUiBound();

            SetElementVisible(_card, viewModel.IsVisible);

            if (_lblTitle != null)
            {
                _lblTitle.text = string.IsNullOrEmpty(viewModel.HeaderTitle)
                    ? UiStringKeys.Day1ChecklistTitle
                    : viewModel.HeaderTitle;
            }

            if (_lblPhaseBadge != null)
            {
                _lblPhaseBadge.text = viewModel.PhaseBadgeText ?? string.Empty;
            }

            if (_lblProgress != null)
            {
                _lblProgress.text = viewModel.ProgressText ?? string.Empty;
            }

            if (_lblFooter != null)
            {
                _lblFooter.text = string.IsNullOrEmpty(viewModel.FooterHintText)
                    ? UiStringKeys.Day1ChecklistFooterHint
                    : viewModel.FooterHintText;
            }

            int itemCount = viewModel.Items != null ? viewModel.Items.Count : 0;
            for (int i = 0; i < Day1ChecklistPresenter.MaxVisibleItems; i++)
            {
                var row = _rows[i];
                var marker = _markers[i];
                var label = _texts[i];

                if (i < itemCount && viewModel.Items[i] != null)
                {
                    var item = viewModel.Items[i];
                    SetElementVisible(row, true);

                    if (row != null)
                    {
                        row.EnableInClassList(RowDoneClass, item.IsCompleted);
                        row.EnableInClassList(RowCurrentClass, !item.IsCompleted && item.IsCurrent);
                    }

                    if (marker != null)
                    {
                        marker.text = item.IsCompleted
                            ? UiStringKeys.Day1ChecklistMarkerDone
                            : (item.IsCurrent ? UiStringKeys.Day1ChecklistMarkerCurrent : UiStringKeys.Day1ChecklistMarkerPending);
                    }

                    if (label != null)
                    {
                        label.text = item.Text ?? string.Empty;
                    }
                }
                else
                {
                    SetElementVisible(row, false);
                    if (row != null)
                    {
                        row.EnableInClassList(RowDoneClass, false);
                        row.EnableInClassList(RowCurrentClass, false);
                    }
                    if (marker != null) marker.text = string.Empty;
                    if (label != null) label.text = string.Empty;
                }
            }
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
            if (_lblTitle != null) _lblTitle.text = UiStringKeys.Day1ChecklistTitle;
            if (_lblFooter != null) _lblFooter.text = UiStringKeys.Day1ChecklistFooterHint;
        }

        private void ClearElementReferences()
        {
            _root = null;
            _card = null;
            _lblTitle = null;
            _lblPhaseBadge = null;
            _lblProgress = null;
            _lblFooter = null;

            for (int i = 0; i < Day1ChecklistPresenter.MaxVisibleItems; i++)
            {
                _rows[i] = null;
                _markers[i] = null;
                _texts[i] = null;
            }
        }

        private void SubscribeToEventBus(UnityDomainEventBus bus)
        {
            if (bus == null || ReferenceEquals(_subscribedBus, bus))
                return;

            UnsubscribeFromEventBus();
            _subscribedBus = bus;
            _subscribedBus.Subscribe<PhaseChangedDomainEvent>(HandlePhaseChanged);
            _subscribedBus.Subscribe<DayAdvancedDomainEvent>(HandleDayAdvanced);
            _subscribedBus.Subscribe<ItemPlacedOnShelfDomainEvent>(HandleItemPlacedOnShelf);
            _subscribedBus.Subscribe<SaleCompletedDomainEvent>(HandleSaleCompleted);
            _subscribedBus.Subscribe<GuidedPromptsToggledDomainEvent>(HandleGuidedPromptsToggled);
            _subscribedBus.Subscribe<GameLoadedDomainEvent>(HandleGameLoaded);
            _subscribedBus.Subscribe<GameSavedDomainEvent>(HandleGameSaved);
        }

        private void UnsubscribeFromEventBus()
        {
            if (_subscribedBus == null)
                return;

            _subscribedBus.Unsubscribe<PhaseChangedDomainEvent>(HandlePhaseChanged);
            _subscribedBus.Unsubscribe<DayAdvancedDomainEvent>(HandleDayAdvanced);
            _subscribedBus.Unsubscribe<ItemPlacedOnShelfDomainEvent>(HandleItemPlacedOnShelf);
            _subscribedBus.Unsubscribe<SaleCompletedDomainEvent>(HandleSaleCompleted);
            _subscribedBus.Unsubscribe<GuidedPromptsToggledDomainEvent>(HandleGuidedPromptsToggled);
            _subscribedBus.Unsubscribe<GameLoadedDomainEvent>(HandleGameLoaded);
            _subscribedBus.Unsubscribe<GameSavedDomainEvent>(HandleGameSaved);
            _subscribedBus = null;
        }

        private void EnsureLaptopHooksBound()
        {
            if (_laptopHubView == null)
            {
                _laptopHubView = FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            }

            var laptopPresenter = _laptopHubView != null ? _laptopHubView.Presenter : null;
            if (laptopPresenter == null || ReferenceEquals(_subscribedLaptopPresenter, laptopPresenter))
                return;

            UnsubscribeFromLaptop();
            _subscribedLaptopPresenter = laptopPresenter;
            _subscribedLaptopPresenter.OnHubOpened += HandleLaptopOpened;
            _subscribedLaptopPresenter.OnTabSelected += HandleLaptopTabSelected;
        }

        private void UnsubscribeFromLaptop()
        {
            if (_subscribedLaptopPresenter == null)
                return;

            _subscribedLaptopPresenter.OnHubOpened -= HandleLaptopOpened;
            _subscribedLaptopPresenter.OnTabSelected -= HandleLaptopTabSelected;
            _subscribedLaptopPresenter = null;
        }

        private void HandlePhaseChanged(PhaseChangedDomainEvent evt)
        {
            if (evt == null)
                return;

            _presenter?.NotifyPhaseChanged(evt.NewPhase, evt.DayNumber);
        }

        private void HandleDayAdvanced(DayAdvancedDomainEvent evt)
        {
            if (evt == null)
                return;

            _presenter?.NotifyDayAdvanced(evt.NewDay);
        }

        private void HandleItemPlacedOnShelf(ItemPlacedOnShelfDomainEvent evt)
        {
            _presenter?.NotifyStockChanged();
        }

        private void HandleSaleCompleted(SaleCompletedDomainEvent evt)
        {
            _presenter?.NotifySaleCompleted(evt);
        }

        private void HandleGuidedPromptsToggled(GuidedPromptsToggledDomainEvent evt)
        {
            _presenter?.NotifySkipGuidedPromptsChanged();
        }

        private void HandleGameLoaded(GameLoadedDomainEvent evt)
        {
            _presenter?.HandleGameLoaded();
        }

        private void HandleGameSaved(GameSavedDomainEvent evt)
        {
            _presenter?.Refresh();
        }

        private void HandleLaptopOpened()
        {
            _presenter?.NotifyLaptopOpened();
        }

        private void HandleLaptopTabSelected(LaptopTab tab)
        {
            _presenter?.NotifyLaptopTabSelected(tab);
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList(UIConstants.HiddenClass, !visible);
        }
    }
}