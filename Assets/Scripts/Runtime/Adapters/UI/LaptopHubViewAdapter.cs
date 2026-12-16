using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI.Tabs;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Master UI Toolkit Adapter binding UIDocument for the Office Laptop Hub (GDD Section 10).
    /// Houses the 5 management tabs and interfaces with LaptopHubPresenter.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class LaptopHubViewAdapter : MonoBehaviour, ILaptopHubView
    {
        private UIDocument _uiDocument;
        private LaptopHubPresenter _presenter;

        [Header("Tab Adapters")]
        [SerializeField] private PriceMatrixTabViewAdapter _priceMatrixAdapter;
        [SerializeField] private StockSuppliesTabViewAdapter _stockSuppliesAdapter;
        [SerializeField] private FinancialReportsTabViewAdapter _financialReportsAdapter;
        [SerializeField] private RivalIntelTabViewAdapter _rivalIntelAdapter;
        [SerializeField] private ShopUpgradesTabViewAdapter _shopUpgradesAdapter;

        // UI Toolkit header & tab elements
        private VisualElement _hubRoot;
        private Label _lblCashBalance;
        private Label _lblReputation;
        private Button[] _tabButtons;
        private VisualElement[] _tabPages;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void Start()
        {
            QueryVisualElements();
            InitializePresenter();
            SetVisible(false);
        }

        private void QueryVisualElements()
        {
            var root = _uiDocument.rootVisualElement;
            if (root == null) return;

            _hubRoot = root.Q<VisualElement>("laptop-hub-container");
            _lblCashBalance = root.Q<Label>("hub-cash-balance");
            _lblReputation = root.Q<Label>("hub-reputation-level");

            _tabButtons = new Button[]
            {
                root.Q<Button>("tab-btn-pricing"),
                root.Q<Button>("tab-btn-stock"),
                root.Q<Button>("tab-btn-finance"),
                root.Q<Button>("tab-btn-rival"),
                root.Q<Button>("tab-btn-upgrades")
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
                    _tabButtons[i].clicked += () => _presenter?.SwitchTab((LaptopTab)tabIndex);
                }
            }

            var btnClose = root.Q<Button>("hub-btn-close");
            if (btnClose != null)
            {
                btnClose.clicked += () => CloseHub();
            }
        }

        private void InitializePresenter()
        {
            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null) return;

            // Ensure sub-adapters exist
            if (_priceMatrixAdapter == null) _priceMatrixAdapter = gameObject.AddComponent<PriceMatrixTabViewAdapter>();
            if (_stockSuppliesAdapter == null) _stockSuppliesAdapter = gameObject.AddComponent<StockSuppliesTabViewAdapter>();
            if (_financialReportsAdapter == null) _financialReportsAdapter = gameObject.AddComponent<FinancialReportsTabViewAdapter>();
            if (_rivalIntelAdapter == null) _rivalIntelAdapter = gameObject.AddComponent<RivalIntelTabViewAdapter>();
            if (_shopUpgradesAdapter == null) _shopUpgradesAdapter = gameObject.AddComponent<ShopUpgradesTabViewAdapter>();

            var pricePres = new PriceMatrixTabPresenter(_priceMatrixAdapter, compRoot.PricingRepository, compRoot.ReputationRepository, compRoot.UpdatePriceUseCase, compRoot.CatalogProvider);
            var stockPres = new StockSuppliesTabPresenter(_stockSuppliesAdapter, compRoot.WalletRepository, compRoot.ReputationRepository, compRoot.CatalogProvider);
            var financePres = new FinancialReportsTabPresenter(_financialReportsAdapter, compRoot.WalletRepository, compRoot.DayCycleRepository, compRoot.ReputationRepository);
            var rivalPres = new RivalIntelTabPresenter(_rivalIntelAdapter, compRoot.RivalRepository, compRoot.WalletRepository, compRoot.ReputationRepository, compRoot.SabotageUseCase, compRoot.DismissBouncerUseCase);
            var upgradesPres = new ShopUpgradesTabPresenter(_shopUpgradesAdapter, compRoot.WalletRepository, compRoot.ReputationRepository);

            if (_tabPages[0] != null) _priceMatrixAdapter.Bind(_tabPages[0], pricePres);
            if (_tabPages[1] != null) _stockSuppliesAdapter.Bind(_tabPages[1], stockPres);
            if (_tabPages[2] != null) _financialReportsAdapter.Bind(_tabPages[2], financePres);
            if (_tabPages[3] != null) _rivalIntelAdapter.Bind(_tabPages[3], rivalPres);
            if (_tabPages[4] != null) _shopUpgradesAdapter.Bind(_tabPages[4], upgradesPres);

            _presenter = new LaptopHubPresenter(
                this,
                compRoot.WalletRepository,
                compRoot.ReputationRepository,
                pricePres,
                stockPres,
                financePres,
                rivalPres,
                upgradesPres
            );
        }

        public bool IsVisible => _hubRoot != null && _hubRoot.style.display == DisplayStyle.Flex;

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame)
            {
                if (IsVisible) CloseHub();
                else OpenHub();
            }
            else if (kb.escapeKey.wasPressedThisFrame && IsVisible)
            {
                CloseHub();
            }
#endif
        }

        public void OpenHub()
        {
            _presenter?.OpenHub();
        }

        public void CloseHub()
        {
            _presenter?.CloseHub();
        }

        public void SetVisible(bool visible)
        {
            if (_hubRoot != null)
            {
                _hubRoot.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public void SelectTab(LaptopTab tab)
        {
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
                _lblCashBalance.text = $"CASSA: ${balance:F2}";
            }
        }

        public void SetReputationHeader(int level, string title, int xp)
        {
            if (_lblReputation != null)
            {
                _lblReputation.text = $"LIV. {level} ({title}) - {xp} XP";
            }
        }
    }
}
