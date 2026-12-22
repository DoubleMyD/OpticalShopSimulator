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
        private VisualElement _hubRoot;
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
        public bool IsVisible => _isVisible && (_hubRoot == null || _hubRoot.style.display == DisplayStyle.Flex);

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
            if (root == null) return;

            _hubRoot = root.Q<VisualElement>("laptop-hub-container");
            var header = root.Q<VisualElement>("hub-header");
            if (header != null)
            {
                _lblTitle = header.Q<Label>();
                if (_lblTitle != null)
                {
                    _lblTitle.text = UiStringKeys.LaptopTitle;
                }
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
            if (_lblDebtBalance == null && _lblCashBalance != null && _lblCashBalance.parent != null)
            {
                _lblDebtBalance = new Label(string.Format(UiStringKeys.LaptopDebtFormat, 0m))
                {
                    name = "hub-debt-balance"
                };
                _lblDebtBalance.style.fontSize = 14;
                _lblDebtBalance.style.color = new Color(0.95f, 0.55f, 0.45f);
                _lblDebtBalance.style.marginRight = 16;
                int cashIdx = _lblCashBalance.parent.IndexOf(_lblCashBalance);
                _lblCashBalance.parent.Insert(cashIdx + 1, _lblDebtBalance);
            }

            _lblLimitedBanner = root.Q<Label>("hub-limited-mode-banner");
            if (_lblLimitedBanner == null && _hubRoot != null)
            {
                _lblLimitedBanner = new Label(UiStringKeys.LaptopLimitedModeBanner)
                {
                    name = "hub-limited-mode-banner"
                };
                _lblLimitedBanner.style.display = DisplayStyle.None;
                _lblLimitedBanner.style.backgroundColor = new Color(0.55f, 0.34f, 0.08f, 0.92f);
                _lblLimitedBanner.style.color = new Color(1f, 0.92f, 0.72f);
                _lblLimitedBanner.style.paddingLeft = 10;
                _lblLimitedBanner.style.paddingRight = 10;
                _lblLimitedBanner.style.paddingTop = 6;
                _lblLimitedBanner.style.paddingBottom = 6;
                _lblLimitedBanner.style.marginBottom = 10;
                _lblLimitedBanner.style.borderTopLeftRadius = 4;
                _lblLimitedBanner.style.borderTopRightRadius = 4;
                _lblLimitedBanner.style.borderBottomLeftRadius = 4;
                _lblLimitedBanner.style.borderBottomRightRadius = 4;
                int insertIdx = header != null ? _hubRoot.IndexOf(header) + 1 : 0;
                _hubRoot.Insert(insertIdx, _lblLimitedBanner);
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
                if (_tabPages[0] != null) _priceMatrixAdapter.Bind(_tabPages[0], pricePres);
                if (_tabPages[1] != null) _stockSuppliesAdapter.Bind(_tabPages[1], stockPres);
                if (_tabPages[2] != null) _financialReportsAdapter.Bind(_tabPages[2], financePres);
                if (_tabPages[3] != null) _rivalIntelAdapter.Bind(_tabPages[3], rivalPres);
                if (_tabPages[4] != null) _shopUpgradesAdapter.Bind(_tabPages[4], upgradesPres);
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

            if (_hubRoot != null)
            {
                _hubRoot.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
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

        public void SelectTab(LaptopTab tab)
        {
            if (_tabPages == null || _tabButtons == null)
                return;

            int index = (int)tab;
            for (int i = 0; i < _tabPages.Length; i++)
            {
                if (_tabPages[i] != null)
                {
                    _tabPages[i].style.display = (i == index) ? DisplayStyle.Flex : DisplayStyle.None;
                }
                if (_tabButtons[i] != null)
                {
                    if (i == index) _tabButtons[i].AddToClassList("active-tab");
                    else _tabButtons[i].RemoveFromClassList("active-tab");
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
                _lblDebtBalance.style.display = outstandingCreditDebt > 0m ? DisplayStyle.Flex : DisplayStyle.None;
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
                _lblLimitedBanner.style.display = isLimitedMode ? DisplayStyle.Flex : DisplayStyle.None;
            }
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
