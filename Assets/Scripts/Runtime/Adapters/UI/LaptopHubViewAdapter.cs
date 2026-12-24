using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI.Tabs;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.DayCycle;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Master UI Toolkit Adapter binding UIDocument for the Office Laptop Hub (GDD Section 10).
    /// Houses the 5 management tabs, enforces Open-phase Limited Mode (D12) without pausing the clock,
    /// and manages cursor/input focus cleanly.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class LaptopHubViewAdapter : MonoBehaviour, ILaptopHubView
    {
        private UIDocument _uiDocument;
        private LaptopHubPresenter _presenter;

        [Header("Input & Focus")]
        [SerializeField] private CInputHandler _inputHandler;

        [Header("Tab Adapters")]
        [SerializeField] private PriceMatrixTabViewAdapter _priceMatrixAdapter;
        [SerializeField] private StockSuppliesTabViewAdapter _stockSuppliesAdapter;
        [SerializeField] private FinancialReportsTabViewAdapter _financialReportsAdapter;
        [SerializeField] private RivalIntelTabViewAdapter _rivalIntelAdapter;
        [SerializeField] private ShopUpgradesTabViewAdapter _shopUpgradesAdapter;

        // UI Toolkit header & tab elements
        private VisualElement _overlayRoot;
        private VisualElement _hubRoot;
        private VisualElement _limitedBannerBox;
        private Label _lblBrandTag;
        private Label _lblLimitedSubtext;
        private Label _lblTitle;
        private Label _lblCashBalance;
        private Label _lblDebtBalance;
        private Label _lblReputation;
        private Label _lblLimitedBanner;
        private Button _btnClose;
        private Button[] _tabButtons;
        private VisualElement[] _tabPages;

        private bool _isUiWired;
        private bool _isVisible;
        private DayPhase? _lastRenderedPhase;
        private UiFocusService _activeFocusService;
        private UiFocusService _fallbackFocusService;

        public LaptopHubPresenter Presenter => _presenter;
        public bool IsInitialized { get; private set; }
        public bool IsVisible => _isVisible && (_hubRoot == null || !_hubRoot.ClassListContains(UIConstants.HiddenClass));

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void Start()
        {
            EnsureInitialized();
            SetVisible(false);
        }

        private void OnDisable()
        {
            if (_isVisible)
            {
                ReleaseUiFocus();
                _isVisible = false;
            }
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

            if (!IsInitialized)
            {
                InitializePresenter();
            }
        }

        private void QueryVisualElements()
        {
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            BindVisualTree(root);
        }

        /// <summary>
        /// Binds the declarative LaptopHub.uxml tree (also callable directly from EditMode adapter tests).
        /// Never creates procedural VisualElements or inline styles.
        /// </summary>
        public void BindVisualTree(VisualElement root)
        {
            if (root == null || _isUiWired) return;

            _overlayRoot = root.Q<VisualElement>("laptop-hub-overlay");
            _hubRoot = root.Q<VisualElement>("laptop-hub-container");
            var header = root.Q<VisualElement>("hub-header");
            _lblTitle = root.Q<Label>("hub-title") ?? header?.Q<Label>();
            if (_lblTitle != null)
            {
                _lblTitle.text = UiStringKeys.LaptopTitle;
            }

            _lblBrandTag = root.Q<Label>("hub-brand-tag");
            if (_lblBrandTag != null)
            {
                _lblBrandTag.text = UiStringKeys.LaptopBrandTag;
            }

            _lblCashBalance = root.Q<Label>("hub-cash-balance");
            _lblReputation = root.Q<Label>("hub-reputation-level");
            _btnClose = root.Q<Button>("hub-btn-close");
            if (_btnClose != null)
            {
                _btnClose.text = UiStringKeys.LaptopCloseButton;
                _btnClose.clicked += CloseHub;
            }

            _lblDebtBalance = root.Q<Label>("hub-debt-balance");
            _limitedBannerBox = root.Q<VisualElement>("hub-limited-banner-box");
            _lblLimitedBanner = root.Q<Label>("hub-limited-mode-banner");
            _lblLimitedSubtext = root.Q<Label>("hub-limited-mode-subtext");
            if (_lblLimitedBanner != null)
            {
                _lblLimitedBanner.text = UiStringKeys.LaptopLimitedModeBanner;
            }

            if (_lblLimitedSubtext != null)
            {
                _lblLimitedSubtext.text = UiStringKeys.LaptopLimitedModeSubtext;
            }

            _tabButtons = new Button[]
            {
                root.Q<Button>("tab-btn-pricing"),
                root.Q<Button>("tab-btn-stock"),
                root.Q<Button>("tab-btn-finance"),
                root.Q<Button>("tab-btn-rival"),
                root.Q<Button>("tab-btn-upgrades")
            };

            string[] tabLabels =
            {
                UiStringKeys.LaptopTabPriceMatrix,
                UiStringKeys.LaptopTabStockSupplies,
                UiStringKeys.LaptopTabFinancialReports,
                UiStringKeys.LaptopTabRivalIntel,
                UiStringKeys.LaptopTabShopUpgrades
            };

            _tabPages = new VisualElement[]
            {
                root.Q<VisualElement>("tab-page-pricing"),
                root.Q<VisualElement>("tab-page-stock"),
                root.Q<VisualElement>("tab-page-finance"),
                root.Q<VisualElement>("tab-page-rival"),
                root.Q<VisualElement>("tab-page-upgrades")
            };

            for (int i = 0; i < _tabButtons.Length; i++)
            {
                int tabIndex = i;
                if (_tabButtons[i] != null)
                {
                    _tabButtons[i].text = tabLabels[i];
                    _tabButtons[i].clicked += () => _presenter?.SwitchTab((LaptopTab)tabIndex);
                }
            }

            _isUiWired = true;
        }

        private void InitializePresenter()
        {
            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null || !compRoot.IsInitialized)
                return;

            if (_inputHandler == null)
            {
                _inputHandler = FindAnyObjectByType<CInputHandler>();
            }

            if (_priceMatrixAdapter == null) _priceMatrixAdapter = GetComponent<PriceMatrixTabViewAdapter>() ?? gameObject.AddComponent<PriceMatrixTabViewAdapter>();
            if (_stockSuppliesAdapter == null) _stockSuppliesAdapter = GetComponent<StockSuppliesTabViewAdapter>() ?? gameObject.AddComponent<StockSuppliesTabViewAdapter>();
            if (_financialReportsAdapter == null) _financialReportsAdapter = GetComponent<FinancialReportsTabViewAdapter>() ?? gameObject.AddComponent<FinancialReportsTabViewAdapter>();
            if (_rivalIntelAdapter == null) _rivalIntelAdapter = GetComponent<RivalIntelTabViewAdapter>() ?? gameObject.AddComponent<RivalIntelTabViewAdapter>();
            if (_shopUpgradesAdapter == null) _shopUpgradesAdapter = GetComponent<ShopUpgradesTabViewAdapter>() ?? gameObject.AddComponent<ShopUpgradesTabViewAdapter>();

            var pricePres = new PriceMatrixTabPresenter(
                _priceMatrixAdapter,
                compRoot.PricingRepository,
                compRoot.ReputationRepository,
                compRoot.UpdatePriceUseCase,
                compRoot.CatalogProvider,
                compRoot.DayCycleRepository);

            var stockPres = new StockSuppliesTabPresenter(
                _stockSuppliesAdapter,
                compRoot.WalletRepository,
                compRoot.ReputationRepository,
                compRoot.CatalogProvider,
                compRoot.InventoryPort,
                compRoot.ShopProgressionRepository,
                compRoot.DayCycleRepository,
                RefreshHeaderSafe,
                compRoot.EventBus);

            var financePres = new FinancialReportsTabPresenter(
                _financialReportsAdapter,
                compRoot.WalletRepository,
                compRoot.DayCycleRepository,
                compRoot.ReputationRepository,
                compRoot.ShopProgressionRepository,
                compRoot.CatalogProvider);

            var rivalPres = new RivalIntelTabPresenter(
                _rivalIntelAdapter,
                compRoot.RivalRepository,
                compRoot.WalletRepository,
                compRoot.ReputationRepository,
                compRoot.AuthorizeSabotageUseCase,
                compRoot.PurchaseBuyoutDeedUseCase,
                compRoot.DismissBouncerUseCase,
                compRoot.DayCycleRepository,
                RefreshHeaderSafe);

            var upgradesPres = new ShopUpgradesTabPresenter(
                _shopUpgradesAdapter,
                compRoot.WalletRepository,
                compRoot.ReputationRepository,
                compRoot.ShopProgressionRepository,
                compRoot.DayCycleRepository,
                compRoot.RivalRepository,
                compRoot.PurchaseBuyoutDeedUseCase,
                RefreshHeaderSafe);

            if (_tabPages != null)
            {
                var iconResolver = compRoot.ItemIconResolver;
                if (_tabPages[0] != null) _priceMatrixAdapter.Bind(_tabPages[0], pricePres, iconResolver);
                if (_tabPages[1] != null) _stockSuppliesAdapter.Bind(_tabPages[1], stockPres, iconResolver);
                if (_tabPages[2] != null) _financialReportsAdapter.Bind(_tabPages[2], financePres);
                if (_tabPages[3] != null) _rivalIntelAdapter.Bind(_tabPages[3], rivalPres);
                if (_tabPages[4] != null) _shopUpgradesAdapter.Bind(_tabPages[4], upgradesPres, iconResolver);
            }

            _presenter = new LaptopHubPresenter(
                this,
                compRoot.WalletRepository,
                compRoot.ReputationRepository,
                pricePres,
                stockPres,
                financePres,
                rivalPres,
                upgradesPres,
                compRoot.DayCycleRepository);

            IsInitialized = true;
        }

        private void RefreshHeaderSafe()
        {
            GameCompositionRoot.Instance?.SyncSeatingCapacityFromProgression();
            _presenter?.RefreshHeader();
        }

        private void Update()
        {
            if (IsVisible)
            {
                var currentPhase = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle()?.CurrentPhase;
                if (currentPhase.HasValue && _lastRenderedPhase != currentPhase.Value)
                {
                    _lastRenderedPhase = currentPhase.Value;
                    _presenter?.RefreshActiveView();
                }
            }

#if ENABLE_INPUT_SYSTEM
            var compRoot = GameCompositionRoot.Instance;
            if (compRoot != null && compRoot.IsPaused)
                return;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame)
            {
                ToggleHub();
            }
#endif
        }

        public void ToggleHub()
        {
            if (IsVisible) CloseHub();
            else OpenHub();
        }

        public void OpenHub()
        {
            EnsureInitialized();
            if (_presenter == null)
                return;

            _lastRenderedPhase = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle()?.CurrentPhase;
            _presenter.OpenHub();
        }

        public void CloseHub()
        {
            if (_presenter != null)
            {
                _presenter.CloseHub();
            }
            else
            {
                SetVisible(false);
            }
        }

        public void SetVisible(bool visible)
        {
            bool wasVisible = _isVisible;
            _isVisible = visible;

            LaptopLockStateHelper.SetVisible(_overlayRoot, visible);
            LaptopLockStateHelper.SetVisible(_hubRoot, visible);

            if (visible && !wasVisible)
            {
                AcquireUiFocus();
            }
            else if (!visible && wasVisible)
            {
                ReleaseUiFocus();
            }
        }

        public void SelectTab(LaptopTab tab)
        {
            if (_tabPages == null || _tabButtons == null)
                return;

            int index = (int)tab;
            for (int i = 0; i < _tabPages.Length; i++)
            {
                LaptopLockStateHelper.SetVisible(_tabPages[i], i == index);
                if (_tabButtons[i] != null)
                {
                    _tabButtons[i].EnableInClassList("active-tab", i == index);
                    _tabButtons[i].EnableInClassList(LaptopLockStateHelper.SelectedClass, i == index);
                }
            }
        }

        public void SetCashHeader(decimal balance)
        {
            if (_lblCashBalance != null)
            {
                _lblCashBalance.text = string.Format(UiStringKeys.LaptopCashFormat, balance);
            }
        }

        public void SetDebtHeader(decimal outstandingCreditDebt)
        {
            if (_lblDebtBalance != null)
            {
                _lblDebtBalance.text = string.Format(UiStringKeys.LaptopDebtFormat, outstandingCreditDebt);
                LaptopLockStateHelper.SetVisible(_lblDebtBalance, outstandingCreditDebt > 0m);
            }
        }

        public void SetReputationHeader(int level, string title, int xp)
        {
            if (_lblReputation != null)
            {
                _lblReputation.text = string.Format(UiStringKeys.LaptopRepFormat, level, title, xp);
            }
        }

        public void SetLimitedMode(bool isLimitedMode, string bannerText)
        {
            if (_lblLimitedBanner != null)
            {
                _lblLimitedBanner.text = string.IsNullOrEmpty(bannerText)
                    ? UiStringKeys.LaptopLimitedModeBanner
                    : bannerText;
                LaptopLockStateHelper.SetVisible(_lblLimitedBanner, isLimitedMode);
            }

            LaptopLockStateHelper.SetVisible(_limitedBannerBox, isLimitedMode);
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
            _activeFocusService.PushFocus(this, CInputHandler.InputState.UI, CloseHub);
        }

        private void ReleaseUiFocus()
        {
            var service = _activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService ?? _fallbackFocusService;
            service?.PopFocus(this);
            _activeFocusService = null;
        }
    }
}
