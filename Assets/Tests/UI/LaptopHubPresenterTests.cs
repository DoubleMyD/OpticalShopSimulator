using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using DomainDayCycle = OpticalShop.Domain.DayCycle.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Tests.UI
{
    public class LaptopHubPresenterTests
    {
        #region In-Memory Test Doubles

        private sealed class FakeLaptopHubView : ILaptopHubView
        {
            public bool Visible { get; private set; }
            public LaptopTab SelectedTab { get; private set; }
            public decimal CashHeader { get; private set; }
            public decimal DebtHeader { get; private set; }
            public int RepLevelHeader { get; private set; }
            public string RepTitleHeader { get; private set; }
            public int RepXpHeader { get; private set; }
            public bool IsLimitedMode { get; private set; }
            public string LimitedBannerText { get; private set; }

            public void SetVisible(bool visible) => Visible = visible;
            public void SelectTab(LaptopTab tab) => SelectedTab = tab;
            public void SetCashHeader(decimal balance) => CashHeader = balance;
            public void SetDebtHeader(decimal outstandingCreditDebt) => DebtHeader = outstandingCreditDebt;

            public void SetReputationHeader(int level, string title, int xp)
            {
                RepLevelHeader = level;
                RepTitleHeader = title;
                RepXpHeader = xp;
            }

            public void SetLimitedMode(bool isLimitedMode, string bannerText)
            {
                IsLimitedMode = isLimitedMode;
                LimitedBannerText = bannerText;
            }
        }

        private sealed class FakePriceMatrixView : IPriceMatrixTabView
        {
            public List<PriceMatrixItemViewModel> Items { get; private set; } = new List<PriceMatrixItemViewModel>();
            public string LastFeedback { get; private set; }
            public bool LastFeedbackError { get; private set; }

            public void Render(IReadOnlyList<PriceMatrixItemViewModel> items)
            {
                Items = items != null ? items.ToList() : new List<PriceMatrixItemViewModel>();
            }

            public void UpdateItemRow(PriceMatrixItemViewModel item)
            {
                if (item == null) return;
                int idx = Items.FindIndex(x => x.ProductId == item.ProductId);
                if (idx >= 0) Items[idx] = item;
                else Items.Add(item);
            }

            public void ShowFeedback(string message, bool isError = false)
            {
                LastFeedback = message;
                LastFeedbackError = isError;
            }
        }

        private sealed class FakeStockSuppliesView : IStockSuppliesTabView
        {
            public List<StockCatalogItemViewModel> Items { get; private set; } = new List<StockCatalogItemViewModel>();
            public decimal OrderTotal { get; private set; }
            public bool CanSubmit { get; private set; }
            public bool IsEmergencyCredit { get; private set; }
            public decimal OutstandingDebt { get; private set; }
            public decimal AvailableCash { get; private set; }
            public bool IsLimitedMode { get; private set; }
            public string LastFeedback { get; private set; }
            public bool LastFeedbackError { get; private set; }

            public void RenderCatalog(IReadOnlyList<StockCatalogItemViewModel> catalogItems)
            {
                Items = catalogItems != null ? catalogItems.ToList() : new List<StockCatalogItemViewModel>();
            }

            public void SetOrderSummary(decimal orderTotal, bool canAfford, bool isEmergencyCredit)
            {
                OrderTotal = orderTotal;
                CanSubmit = canAfford;
                IsEmergencyCredit = isEmergencyCredit;
            }

            public void SetCreditDebtStatus(decimal outstandingDebt, decimal availableCash, bool isLimitedMode)
            {
                OutstandingDebt = outstandingDebt;
                AvailableCash = availableCash;
                IsLimitedMode = isLimitedMode;
            }

            public void ShowFeedback(string message, bool isError = false)
            {
                LastFeedback = message;
                LastFeedbackError = isError;
            }
        }

        private sealed class FakeFinancialReportsView : IFinancialReportsTabView
        {
            public FinancialReportViewModel LastReport { get; private set; }
            public void RenderReport(FinancialReportViewModel report) => LastReport = report;
        }

        private sealed class FakeRivalIntelView : IRivalIntelTabView
        {
            public RivalIntelViewModel LastIntel { get; private set; }
            public string LastFeedback { get; private set; }
            public bool LastFeedbackError { get; private set; }

            public void RenderIntel(RivalIntelViewModel intel) => LastIntel = intel;

            public void ShowFeedback(string message, bool isError = false)
            {
                LastFeedback = message;
                LastFeedbackError = isError;
            }
        }

        private sealed class FakeShopUpgradesView : IShopUpgradesTabView
        {
            public List<ShopUpgradeCardViewModel> Upgrades { get; private set; } = new List<ShopUpgradeCardViewModel>();
            public int StoreCustomerCap { get; private set; }
            public int TotalShelfUnits { get; private set; }
            public int MaxShelfUnits { get; private set; }
            public decimal OutstandingDebt { get; private set; }
            public decimal AvailableCash { get; private set; }
            public bool IsLimitedMode { get; private set; }
            public string LastFeedback { get; private set; }
            public bool LastFeedbackError { get; private set; }

            public void RenderUpgrades(IReadOnlyList<ShopUpgradeCardViewModel> upgrades)
            {
                Upgrades = upgrades != null ? upgrades.ToList() : new List<ShopUpgradeCardViewModel>();
            }

            public void SetShopStatus(int storeCustomerCap, int totalShelfUnits, int maxShelfUnits, decimal outstandingCreditDebt, decimal availableCash, bool isLimitedMode)
            {
                StoreCustomerCap = storeCustomerCap;
                TotalShelfUnits = totalShelfUnits;
                MaxShelfUnits = maxShelfUnits;
                OutstandingDebt = outstandingCreditDebt;
                AvailableCash = availableCash;
                IsLimitedMode = isLimitedMode;
            }

            public void ShowFeedback(string message, bool isError = false)
            {
                LastFeedback = message;
                LastFeedbackError = isError;
            }
        }

        private sealed class TestWalletRepo : IWalletRepository
        {
            private Wallet _wallet;
            public TestWalletRepo(decimal balance = Wallet.DEFAULT_STARTING_BALANCE) => _wallet = new Wallet(balance);
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class TestReputationRepo : IReputationRepository
        {
            private ReputationEngine _rep;
            public TestReputationRepo(int level = 1)
            {
                int xp = level >= 1 && level <= ReputationEngine.MAX_LEVEL
                    ? ReputationEngine.Levels[level - 1].XPRequired
                    : 0;
                _rep = new ReputationEngine(xp);
            }
            public ReputationEngine GetReputationEngine() => _rep;
            public void SaveReputationEngine(ReputationEngine engine) => _rep = engine;
        }

        private sealed class TestPricingRepo : IPricingRepository
        {
            private PricingMatrix _matrix;
            public TestPricingRepo(ICatalogProvider catalog) => _matrix = new PricingMatrix(catalog);
            public PricingMatrix GetPricingMatrix() => _matrix;
            public void SavePricingMatrix(PricingMatrix matrix) => _matrix = matrix;
        }

        private sealed class TestDayCycleRepo : IDayCycleRepository
        {
            private DomainDayCycle _cycle = new DomainDayCycle();
            public DomainDayCycle GetDayCycle() => _cycle;
            public void SaveDayCycle(DomainDayCycle dayCycle) => _cycle = dayCycle;
        }

        private sealed class TestRivalRepo : IRivalShopRepository
        {
            private RivalShop _rival = new RivalShop();
            public RivalShop GetRivalShop() => _rival;
            public void SaveRivalShop(RivalShop rival) => _rival = rival;
        }

        private sealed class TestProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _state = new ShopProgressionState();
            public ShopProgressionState GetProgression() => _state;
            public void SaveProgression(ShopProgressionState state) => _state = state;
        }

        private sealed class TestInventoryService : IInventoryService
        {
            private readonly Dictionary<string, int> _inTransit = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _onShelf = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _backroom = new Dictionary<string, int>(StringComparer.Ordinal);
            public List<(string ItemId, int Qty)> OrderCalls { get; } = new List<(string, int)>();

            public void SeedOnShelf(string itemId, int qty) => _onShelf[itemId] = qty;
            public void SeedBackroom(string itemId, int qty) => _backroom[itemId] = qty;

            public bool OrderItems(string itemId, int quantity)
            {
                if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
                _inTransit.TryGetValue(itemId, out int current);
                if (current + quantity > InventoryPoolRules.MAX_NIGHTLY_ORDER_PER_SKU) return false;
                _inTransit[itemId] = current + quantity;
                OrderCalls.Add((itemId, quantity));
                return true;
            }

            public int GetInTransitQuantity(string itemId) => _inTransit.TryGetValue(itemId, out int qty) ? qty : 0;
            public int GetRemainingNightlyOrderAllowance(string itemId) => Math.Max(0, InventoryPoolRules.MAX_NIGHTLY_ORDER_PER_SKU - GetInTransitQuantity(itemId));
            public IReadOnlyDictionary<string, int> GetInTransitQuantities() => _inTransit;
            public int GetBoxedQuantity(string itemId) => 0;
            public IReadOnlyDictionary<string, int> GetBoxedQuantities() => new Dictionary<string, int>();
            public IReadOnlyList<DeliveryBoxManifest> BuildBoxedDeliveryManifests() => Array.Empty<DeliveryBoxManifest>();
            public int GetTotalBoxCount() => 0;
            public bool TryTakeFromBoxed(string itemId, int quantity = 1) => false;
            public bool TryUnpackCutterHeadToRack(string itemId, ShopProgressionState progression) => false;
            public int GetShelfQuantity(string itemId) => _onShelf.TryGetValue(itemId, out int qty) ? qty : 0;
            public IReadOnlyList<ShelfSlotRecord> GetShelfSlots() => Array.Empty<ShelfSlotRecord>();
            public bool TryStockShelf(string itemId) => false;
            public bool TryStockShelfSlot(string shelfId, int slotIndex, string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public bool TryAddToShelf(string itemId, int quantity, string shelfId = InventoryPoolRules.DEFAULT_SHELF_ID) => false;
            public bool HasStockOnShelf(string itemId) => GetShelfQuantity(itemId) > 0;
            public bool ConsumeFromShelf(string itemId) => false;
            public int GetBackroomQuantity(string itemId) => _backroom.TryGetValue(itemId, out int qty) ? qty : 0;
            public IReadOnlyDictionary<string, int> GetBackroomQuantities() => _backroom;
            public void AddToBackroom(string itemId, int quantity) => _backroom[itemId] = GetBackroomQuantity(itemId) + quantity;
            public bool TryConsumeFromBackroom(string itemId, int quantity = 1) => false;
            public int GetImpulseRackQuantity(string itemId) => 0;
            public IReadOnlyList<ImpulseRackSlotRecord> GetImpulseRackSlots() => Array.Empty<ImpulseRackSlotRecord>();
            public bool TryStockImpulseRack(string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public bool TryConsumeImpulseAccessory(string itemId) => false;
            public int AutoRefillImpulseRackFromBackroom() => 0;
            public int GetOnHandQuantity(string itemId) => GetShelfQuantity(itemId) + GetBackroomQuantity(itemId);
            public bool HasOnHandStock(string itemId, int requiredQuantity = 1) => GetOnHandQuantity(itemId) >= requiredQuantity;
            public Result<ReservedOrderStock> ReserveOrderForCutterTray(string orderId, string frameItemId, string lensItemId) => Result.Failure<ReservedOrderStock>("Unused");
            public bool TryGetReservedOrder(string orderId, out ReservedOrderStock reservation) { reservation = null; return false; }
            public IReadOnlyDictionary<string, ReservedOrderStock> GetReservedOrders() => new Dictionary<string, ReservedOrderStock>();
            public Result TryDrawSpareLensForShatter(string orderId) => Result.Failure("Unused");
            public Result CompleteReservedOrder(string orderId) => Result.Failure("Unused");
            public Result CancelReservedOrder(string orderId, bool lensAlreadyDestroyed = false) => Result.Failure("Unused");
            public int ReleaseAllReservedOrdersToStorage(out int releasedFrames, out int releasedLenses) { releasedFrames = 0; releasedLenses = 0; return 0; }
            public void InitializeDay1StarterBoxes() { }
            public MorningTransitionResult ProcessMorningTransition() => new MorningTransitionResult(0, 0, 0, Array.Empty<DeliveryBoxManifest>());
            public void ProcessMorningDeliveries() { }
            public void ProcessDeliveriesImmediate() { }
            public BedtimeSweepResult SweepBoxedToBackroom() => new BedtimeSweepResult(0, 0);
            public void CaptureToProgression(ShopProgressionState progression) { }
            public void RestoreFromProgression(ShopProgressionState progression) { }
        }

        private sealed class Harness
        {
            public ICatalogProvider Catalog { get; }
            public TestWalletRepo WalletRepo { get; }
            public TestReputationRepo RepRepo { get; }
            public TestPricingRepo PricingRepo { get; }
            public TestDayCycleRepo DayCycleRepo { get; }
            public TestRivalRepo RivalRepo { get; }
            public TestProgressionRepo ProgressionRepo { get; }
            public TestInventoryService Inventory { get; }

            public FakeLaptopHubView HubView { get; } = new FakeLaptopHubView();
            public FakePriceMatrixView PriceView { get; } = new FakePriceMatrixView();
            public FakeStockSuppliesView StockView { get; } = new FakeStockSuppliesView();
            public FakeFinancialReportsView FinanceView { get; } = new FakeFinancialReportsView();
            public FakeRivalIntelView RivalView { get; } = new FakeRivalIntelView();
            public FakeShopUpgradesView UpgradesView { get; } = new FakeShopUpgradesView();

            public LaptopHubPresenter HubPresenter { get; }

            public Harness(int repLevel = 1, decimal cash = Wallet.DEFAULT_STARTING_BALANCE)
            {
                Catalog = InMemoryCatalogProvider.CreateDefault();
                WalletRepo = new TestWalletRepo(cash);
                RepRepo = new TestReputationRepo(repLevel);
                PricingRepo = new TestPricingRepo(Catalog);
                DayCycleRepo = new TestDayCycleRepo();
                RivalRepo = new TestRivalRepo();
                ProgressionRepo = new TestProgressionRepo();
                Inventory = new TestInventoryService();

                var updatePrice = new UpdateProductPriceUseCase(PricingRepo);
                var authSabotage = new AuthorizeNightSabotageUseCase(RivalRepo, RepRepo);
                var buyout = new PurchaseBuyoutDeedUseCase(RivalRepo, WalletRepo, RepRepo, progressionRepository: ProgressionRepo);
                var dismiss = new DismissBouncerUseCase(RivalRepo, WalletRepo, eventBus: null);

                var pricePres = new PriceMatrixTabPresenter(PriceView, PricingRepo, RepRepo, updatePrice, Catalog, DayCycleRepo);
                var stockPres = new StockSuppliesTabPresenter(StockView, WalletRepo, RepRepo, Catalog, Inventory, ProgressionRepo, DayCycleRepo);
                var financePres = new FinancialReportsTabPresenter(FinanceView, WalletRepo, DayCycleRepo, RepRepo, ProgressionRepo, Catalog);
                var rivalPres = new RivalIntelTabPresenter(RivalView, RivalRepo, WalletRepo, RepRepo, authSabotage, buyout, dismiss, DayCycleRepo);
                var upgradesPres = new ShopUpgradesTabPresenter(UpgradesView, WalletRepo, RepRepo, ProgressionRepo, DayCycleRepo, RivalRepo, buyout);

                HubPresenter = new LaptopHubPresenter(
                    HubView,
                    WalletRepo,
                    RepRepo,
                    pricePres,
                    stockPres,
                    financePres,
                    rivalPres,
                    upgradesPres,
                    DayCycleRepo);
            }
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void Given_OpenPhase_When_LaptopOpened_Then_LimitedModeDisablesEditsAndAllowsShadyContact()
        {
            var h = new Harness(repLevel: 6, cash: 5000.00m);
            h.RivalRepo.GetRivalShop().Attacks.DeployPromoter();
            Assert.IsTrue(h.DayCycleRepo.GetDayCycle().TransitionToOpen().IsSuccess);

            h.HubPresenter.OpenHub();

            Assert.IsTrue(h.HubView.Visible);
            Assert.IsTrue(h.HubPresenter.IsLimitedMode);
            Assert.IsTrue(h.HubView.IsLimitedMode);
            Assert.AreEqual(UiStringKeys.LaptopLimitedModeBanner, h.HubView.LimitedBannerText);

            // Price edit blocked
            decimal priceBefore = h.PricingRepo.GetPricingMatrix().GetPrice("frame_plastic_square");
            h.HubPresenter.PriceMatrixPresenter.HandlePriceChange("frame_plastic_square", 40.00m);
            Assert.AreEqual(priceBefore, h.PricingRepo.GetPricingMatrix().GetPrice("frame_plastic_square"));
            Assert.IsTrue(h.PriceView.LastFeedbackError);
            Assert.AreEqual(UiStringKeys.LaptopLimitedModeActionBlocked, h.PriceView.LastFeedback);

            // Stock order and debt repayment blocked
            h.HubPresenter.SwitchTab(LaptopTab.StockAndSupplies);
            h.HubPresenter.StockSuppliesPresenter.SetItemQuantity("frame_plastic_square", 2);
            h.HubPresenter.StockSuppliesPresenter.SubmitOrder();
            Assert.AreEqual(0, h.Inventory.OrderCalls.Count);
            Assert.AreEqual(UiStringKeys.LaptopLimitedModeActionBlocked, h.StockView.LastFeedback);

            // Upgrade purchase blocked
            h.HubPresenter.SwitchTab(LaptopTab.ShopUpgrades);
            h.HubPresenter.ShopUpgradesPresenter.PurchaseUpgrade(ShopUpgradeCatalog.CutterT2CarbideId);
            Assert.IsFalse(h.ProgressionRepo.GetProgression().HasUpgrade(ShopUpgradeCatalog.CutterT2CarbideId));
            Assert.AreEqual(UiStringKeys.LaptopLimitedModeActionBlocked, h.UpgradesView.LastFeedback);

            // Sabotage authorization blocked during Open Phase
            h.HubPresenter.SwitchTab(LaptopTab.RivalIntel);
            h.HubPresenter.RivalIntelPresenter.HandleLaunchSabotage(SabotageType.SprayPaintFacade);
            Assert.IsFalse(h.RivalRepo.GetRivalShop().IsSabotageAuthorizedTonight(SabotageType.SprayPaintFacade));
            Assert.AreEqual(UiStringKeys.LaptopLimitedModeActionBlocked, h.RivalView.LastFeedback);

            // Shady Contact Promoter dismissal ($100) IS allowed during Open-phase Limited Mode
            decimal cashBefore = h.WalletRepo.GetWallet().Balance;
            h.HubPresenter.RivalIntelPresenter.HandleDismissBouncer();
            Assert.IsFalse(h.RivalRepo.GetRivalShop().Attacks.HasSidewalkPromoter);
            Assert.AreEqual(cashBefore - IncomingAttackStatus.SHADY_CONTACT_PROMOTER_FEE, h.WalletRepo.GetWallet().Balance);
            Assert.IsFalse(h.RivalView.LastFeedbackError);
            Assert.AreEqual(UiStringKeys.RivalPromoterDismissedFeedback, h.RivalView.LastFeedback);
        }

        [Test]
        public void Given_CartWithStock_When_Submitted_Then_DebitsWalletAndCallsInventoryOrderItems()
        {
            var h = new Harness(repLevel: 2, cash: 500.00m);
            h.Inventory.SeedOnShelf("frame_plastic_square", 3);
            h.Inventory.SeedBackroom("frame_plastic_square", 4);

            h.HubPresenter.SwitchTab(LaptopTab.StockAndSupplies);
            var plasticVm = h.StockView.Items.First(x => x.ProductId == "frame_plastic_square");
            Assert.AreEqual(7, plasticVm.CurrentShelfStock, "Stock view must combine OnShelf + Backroom.");

            // Carbide cutter head requires Cutter T2 machine upgrade even at Rep 2
            var carbideHeadVm = h.StockView.Items.First(x => x.ProductId == CatalogRegistry.TestinaCarbide.Id);
            Assert.IsFalse(carbideHeadVm.IsUnlocked, "Carbide head requires Cutter T2 machine upgrade first.");

            // Order 3 Plastic Frames ($45) + 2 Clear Lenses ($20) = $65
            h.HubPresenter.StockSuppliesPresenter.SetItemQuantity("frame_plastic_square", 3);
            h.HubPresenter.StockSuppliesPresenter.SetItemQuantity("lens_clear", 2);
            h.HubPresenter.StockSuppliesPresenter.SubmitOrder();

            Assert.AreEqual(435.00m, h.WalletRepo.GetWallet().Balance);
            Assert.AreEqual(3, h.Inventory.GetInTransitQuantity("frame_plastic_square"));
            Assert.AreEqual(2, h.Inventory.GetInTransitQuantity("lens_clear"));
            Assert.AreEqual(2, h.Inventory.OrderCalls.Count);
            Assert.IsFalse(h.StockView.LastFeedbackError);

            // Enforce 50/SKU/night cap (3 already in transit -> 47 remaining allowance; setting 60 clamps to 47)
            h.HubPresenter.StockSuppliesPresenter.SetItemQuantity("frame_plastic_square", 60);
            Assert.AreEqual(UiStringKeys.StockNightlyCapReached, h.StockView.LastFeedback);
        }

        [Test]
        public void Given_InsufficientCashAndTier1Cart_When_Submitted_Then_UsesCashFirstApplies1_2xShortfallDebtAndOrdersInTransit()
        {
            var h = new Harness(repLevel: 2, cash: 20.00m);
            h.HubPresenter.SwitchTab(LaptopTab.StockAndSupplies);

            // 4 Plastic Frames = $60 total -> $20 cash used, $40 shortfall * 1.2 = $48.00 debt
            h.HubPresenter.StockSuppliesPresenter.SetItemQuantity("frame_plastic_square", 4);
            Assert.IsTrue(h.StockView.IsEmergencyCredit);
            Assert.IsTrue(h.StockView.CanSubmit);

            h.HubPresenter.StockSuppliesPresenter.SubmitOrder();
            Assert.AreEqual(0.00m, h.WalletRepo.GetWallet().Balance);
            Assert.AreEqual(48.00m, h.WalletRepo.GetWallet().OutstandingCreditDebt);
            Assert.AreEqual(4, h.Inventory.GetInTransitQuantity("frame_plastic_square"));

            // Non-T1 stock cannot use emergency credit
            h.HubPresenter.StockSuppliesPresenter.SetItemQuantity("frame_metal_square", 1);
            h.HubPresenter.StockSuppliesPresenter.SubmitOrder();
            Assert.IsTrue(h.StockView.LastFeedbackError);
            Assert.AreEqual(0, h.Inventory.GetInTransitQuantity("frame_metal_square"));

            // Repay debt manually once cash is earned
            h.WalletRepo.GetWallet().Credit(100.00m, TransactionType.SaleFrame, "Sales");
            h.HubPresenter.StockSuppliesPresenter.RepayCreditDebt(48.00m);
            Assert.AreEqual(52.00m, h.WalletRepo.GetWallet().Balance);
            Assert.AreEqual(0.00m, h.WalletRepo.GetWallet().OutstandingCreditDebt);
        }

        [Test]
        public void Given_SeatingExpansionsPurchased_When_Queried_Then_PersistedAndStoreCapIncreases4To6To8()
        {
            var h = new Harness(repLevel: 5, cash: 5000.00m);
            var progression = h.ProgressionRepo.GetProgression();
            Assert.AreEqual(4, progression.StoreCustomerCap);
            Assert.AreEqual(2, progression.TotalShelfUnits);

            // Luxury Sofa cannot be bought before Lounge
            h.HubPresenter.ShopUpgradesPresenter.PurchaseUpgrade(ShopUpgradeCatalog.SeatingLuxurySofaId);
            Assert.IsTrue(h.UpgradesView.LastFeedbackError);
            Assert.AreEqual(4, h.ProgressionRepo.GetProgression().StoreCustomerCap);

            // Lounge ($600, Rep 3) -> StoreCap 6
            h.HubPresenter.ShopUpgradesPresenter.PurchaseUpgrade(ShopUpgradeCatalog.SeatingLoungeId);
            Assert.AreEqual(6, h.ProgressionRepo.GetProgression().StoreCustomerCap);
            Assert.IsTrue(h.ProgressionRepo.GetProgression().HasUpgrade(ShopUpgradeCatalog.SeatingLoungeId));

            // Luxury Sofa ($1,200, Rep 5) -> StoreCap 8
            h.HubPresenter.ShopUpgradesPresenter.PurchaseUpgrade(ShopUpgradeCatalog.SeatingLuxurySofaId);
            Assert.AreEqual(8, h.ProgressionRepo.GetProgression().StoreCustomerCap);

            // Cutter T2 ($450) grants 1 Carbide head and unlocks replacement Carbide heads in Stock tab
            h.HubPresenter.ShopUpgradesPresenter.PurchaseUpgrade(ShopUpgradeCatalog.CutterT2CarbideId);
            Assert.AreEqual(1, h.ProgressionRepo.GetProgression().SpareCutterHeads.Count);
            Assert.AreEqual(TestinaType.Carbide, h.ProgressionRepo.GetProgression().SpareCutterHeads[0].Type);

            h.HubPresenter.SwitchTab(LaptopTab.StockAndSupplies);
            var carbideHeadVm = h.StockView.Items.First(x => x.ProductId == CatalogRegistry.TestinaCarbide.Id);
            Assert.IsTrue(carbideHeadVm.IsUnlocked);

            // Extra display shelf ($120) caps at 6 total shelf units (4 extra purchases)
            for (int i = 0; i < 5; i++)
            {
                h.HubPresenter.ShopUpgradesPresenter.PurchaseUpgrade(ShopUpgradeCatalog.ExtraShelfId);
            }
            Assert.AreEqual(6, h.ProgressionRepo.GetProgression().TotalShelfUnits);
            Assert.IsFalse(h.ProgressionRepo.GetProgression().CanPurchaseExtraShelf);

            // Re-instantiate presenter against same repository to verify persistence
            var secondUpgradesPresenter = new ShopUpgradesTabPresenter(
                new FakeShopUpgradesView(),
                h.WalletRepo,
                h.RepRepo,
                h.ProgressionRepo,
                h.DayCycleRepo);
            secondUpgradesPresenter.RefreshView();
            Assert.AreEqual(8, h.ProgressionRepo.GetProgression().StoreCustomerCap);
            Assert.IsTrue(h.ProgressionRepo.GetProgression().HasUpgrade(ShopUpgradeCatalog.SeatingLuxurySofaId));
        }

        [Test]
        public void Given_Plus15MarginPreset_When_Applied_Then_RoundedDownSoBudgetConsciousNeverOverBudget()
        {
            var h = new Harness(repLevel: 6, cash: 500.00m);
            h.HubPresenter.PriceMatrixPresenter.ApplyPresetToAll(PricePreset.MarginPlus15);

            var pricing = h.PricingRepo.GetPricingMatrix();
            var frames = h.Catalog.AllItems.Values.Where(i => i.Category == ItemCategory.Frame).ToList();
            var lenses = h.Catalog.AllItems.Values.Where(i => i.Category == ItemCategory.Lens).ToList();

            foreach (var frame in frames)
            {
                foreach (var lens in lenses)
                {
                    decimal pFrame = pricing.GetPrice(frame.Id);
                    decimal pLens = pricing.GetPrice(lens.Id);
                    decimal combinedSuggested = frame.SuggestedRetail + lens.SuggestedRetail;
                    Assert.LessOrEqual(
                        pFrame + pLens,
                        1.15m * combinedSuggested,
                        $"Floor-rounded +15% Margin preset must never exceed 1.15x combined P_sug for {frame.Id}+{lens.Id}.");

                    var customer = new Customer(
                        Guid.NewGuid(),
                        CustomerArchetype.Risparmiatore,
                        new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, frame.Id, lens.Id));
                    var sensitivity = customer.EvaluatePriceAtDesk(pFrame, pLens, 0m, h.Catalog);
                    Assert.AreNotEqual(
                        PriceSensitivityCategory.OverBudget,
                        sensitivity,
                        $"Budget-Conscious customer must never go OverBudget under +15% Margin preset for {frame.Id}+{lens.Id}.");
                }
            }

            // Super Deal preset must classify <= 0.90 * P_sug
            h.HubPresenter.PriceMatrixPresenter.ApplyPreset("frame_plastic_square", PricePreset.SuperDealMinus10);
            decimal superPrice = pricing.GetPrice("frame_plastic_square");
            Assert.LessOrEqual(superPrice, 0.90m * 45.00m);

            // Impulse accessories remain fixed at P_sug
            h.HubPresenter.PriceMatrixPresenter.HandlePriceChange("acc_microfiber", 10.00m);
            Assert.IsTrue(h.PriceView.LastFeedbackError);
            Assert.AreEqual(8.00m, pricing.GetPrice("acc_microfiber"));
        }

        [Test]
        public void Given_RivalIntelAndFinancialReports_When_RefreshedAndActed_Then_AuthorizesD26ZeroUpfrontCashExecutesBuyoutAndDisplaysReportHistory()
        {
            var h = new Harness(repLevel: 6, cash: 10500.00m);

            // D26: Authorization sets session flag with ZERO upfront cash charge
            decimal cashBefore = h.WalletRepo.GetWallet().Balance;
            h.HubPresenter.SwitchTab(LaptopTab.RivalIntel);
            h.HubPresenter.RivalIntelPresenter.HandleLaunchSabotage(SabotageType.SprayPaintFacade);

            Assert.AreEqual(cashBefore, h.WalletRepo.GetWallet().Balance, "D26 authorization must not debit cash upfront.");
            Assert.IsTrue(h.RivalRepo.GetRivalShop().IsSabotageAuthorizedTonight(SabotageType.SprayPaintFacade));
            Assert.IsFalse(h.RivalRepo.GetRivalShop().IsSabotageCompleted(SabotageType.SprayPaintFacade));

            // Bring LuxOptic to 0% vitality -> execute $10,000 Commercial Buyout Deed
            h.RivalRepo.GetRivalShop().ApplyVitalityDamage(100f, "Test bankruptcy");
            h.HubPresenter.RivalIntelPresenter.HandleLaunchSabotage(SabotageType.CommercialBuyout);

            Assert.AreEqual(500.00m, h.WalletRepo.GetWallet().Balance);
            Assert.IsTrue(h.RivalRepo.GetRivalShop().BuyoutComplete);
            Assert.IsTrue(h.ProgressionRepo.GetProgression().BuyoutComplete);

            // Financial Reports displays Core vs Ancillary revenue, R_target, and historical reports
            h.WalletRepo.GetWallet().Credit(45.00m, TransactionType.SaleFrame, "Frame sale");
            h.WalletRepo.GetWallet().Credit(22.50m, TransactionType.TipPerfectFit, "Perfect Fit tip");
            h.ProgressionRepo.GetProgression().AddFinancialReport(new DailyFinancialReportRecord(
                1, 290.25m, 30.00m, 290.25m, 40.00m, 0m, 0m, 280.25m, 4, 1, 80, 530.25m, 0m));

            h.HubPresenter.SwitchTab(LaptopTab.FinancialReports);
            var report = h.FinanceView.LastReport;
            Assert.IsNotNull(report);
            Assert.AreEqual(45.00m, report.CoreServiceRevenue);
            Assert.AreEqual(22.50m, report.AncillaryRevenue);
            Assert.AreEqual(10000.00m, report.UpgradeAndFixtureExpenses);
            Assert.AreEqual(1, report.HistoricalReports.Count);
            Assert.AreEqual(1905.00m, report.TargetGrossRevenue);
        }

        [Test]
        public void Given_LaptopPresenters_When_RenderedAndFeedbackEmitted_Then_UsesEnglishUiStringKeysWithNoItalianLiterals()
        {
            var h = new Harness(repLevel: 3, cash: 500.00m);
            h.HubPresenter.OpenHub();
            h.HubPresenter.SwitchTab(LaptopTab.PriceMatrix);
            h.HubPresenter.SwitchTab(LaptopTab.StockAndSupplies);
            h.HubPresenter.SwitchTab(LaptopTab.FinancialReports);
            h.HubPresenter.SwitchTab(LaptopTab.RivalIntel);
            h.HubPresenter.SwitchTab(LaptopTab.ShopUpgrades);

            string[] italianFragments =
            {
                "CASSA", "LIV.", "carrello", "Prezzo Equo", "Ricarico", "Fuori Budget",
                "Buttafuori", "Potenziamento", "Rendiconto", "Fondi insufficienti",
                "Scatoloni", "Chiudi", "Listino", "Migliorie", "Acquista", "MATTINA", "NOTTE"
            };

            var collectedText = new List<string>
            {
                h.HubView.RepTitleHeader ?? string.Empty
            };
            collectedText.AddRange(h.PriceView.Items.Select(x => x.SensitivityFeedback ?? string.Empty));
            collectedText.AddRange(h.RivalView.LastIntel.AvailableOperations.Select(x => x.RiskTier ?? string.Empty));
            collectedText.Add(h.RivalView.LastIntel.StateDescription ?? string.Empty);
            collectedText.AddRange(h.UpgradesView.Upgrades.Select(x => x.Title ?? string.Empty));

            foreach (var text in collectedText)
            {
                foreach (var italian in italianFragments)
                {
                    Assert.IsFalse(
                        text.IndexOf(italian, StringComparison.OrdinalIgnoreCase) >= 0,
                        $"Unexpected Italian fragment '{italian}' found in '{text}'.");
                }
            }
        }
    }
}
