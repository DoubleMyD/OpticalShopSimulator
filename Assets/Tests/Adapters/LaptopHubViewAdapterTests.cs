using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.UI;
using OpticalShop.Adapters.UI.Tabs;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class LaptopHubViewAdapterTests
    {
        private const string LaptopHubUxmlPath = "Assets/UI/UXML/Laptop/LaptopHub.uxml";

        private readonly List<Object> _createdObjects = new List<Object>();
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;

        [SetUp]
        public void SetUp()
        {
            _previousLockState = UnityEngine.Cursor.lockState;
            _previousCursorVisible = UnityEngine.Cursor.visible;
            CatalogRegistry.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            UnityEngine.Cursor.lockState = _previousLockState;
            UnityEngine.Cursor.visible = _previousCursorVisible;
            CatalogRegistry.ResetToDefaults();
        }

        private sealed class BoundHarness
        {
            public VisualElement Root;
            public LaptopHubViewAdapter HubAdapter;
            public PriceMatrixTabViewAdapter PriceAdapter;
            public StockSuppliesTabViewAdapter StockAdapter;
            public FinancialReportsTabViewAdapter FinanceAdapter;
            public RivalIntelTabViewAdapter RivalAdapter;
            public ShopUpgradesTabViewAdapter UpgradesAdapter;

            public InMemoryCatalogProvider Catalog;
            public InMemoryWalletRepository WalletRepo;
            public InMemoryReputationRepository RepRepo;
            public InMemoryPricingRepository PricingRepo;
            public InMemoryDayCycleRepository DayCycleRepo;
            public InMemoryRivalShopRepository RivalRepo;
            public InMemoryShopProgressionRepository ProgressionRepo;

            public LaptopHubPresenter Presenter;
            public int ElementCountAfterBind;
        }

        private BoundHarness CreateHarness(int repLevel = 1, decimal cash = 250m, UiItemIconResolver iconResolver = null)
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LaptopHubUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {LaptopHubUxmlPath}");

            var root = visualTree.CloneTree();

            var go = new GameObject("TestLaptopHubAdapter");
            _createdObjects.Add(go);

            var hubAdapter = go.AddComponent<LaptopHubViewAdapter>();
            var priceAdapter = go.AddComponent<PriceMatrixTabViewAdapter>();
            var stockAdapter = go.AddComponent<StockSuppliesTabViewAdapter>();
            var financeAdapter = go.AddComponent<FinancialReportsTabViewAdapter>();
            var rivalAdapter = go.AddComponent<RivalIntelTabViewAdapter>();
            var upgradesAdapter = go.AddComponent<ShopUpgradesTabViewAdapter>();

            hubAdapter.BindVisualTree(root);

            var catalog = InMemoryCatalogProvider.CreateDefault();
            int xp = repLevel >= 1 && repLevel <= ReputationEngine.MAX_LEVEL
                ? ReputationEngine.Levels[repLevel - 1].XPRequired
                : 0;

            var walletRepo = new InMemoryWalletRepository(new Wallet(cash));
            var repRepo = new InMemoryReputationRepository(new ReputationEngine(xp));
            var pricingRepo = new InMemoryPricingRepository(new PricingMatrix(catalog));
            var dayCycleRepo = new InMemoryDayCycleRepository();
            var rivalRepo = new InMemoryRivalShopRepository();
            var progressionRepo = new InMemoryShopProgressionRepository();

            var updatePrice = new UpdateProductPriceUseCase(pricingRepo);
            var authSabotage = new AuthorizeNightSabotageUseCase(rivalRepo, repRepo);
            var buyout = new PurchaseBuyoutDeedUseCase(rivalRepo, walletRepo, repRepo, progressionRepository: progressionRepo);
            var dismiss = new DismissBouncerUseCase(rivalRepo, walletRepo, eventBus: null);

            var pricePres = new PriceMatrixTabPresenter(priceAdapter, pricingRepo, repRepo, updatePrice, catalog, dayCycleRepo);
            var stockPres = new StockSuppliesTabPresenter(stockAdapter, walletRepo, repRepo, catalog, null, progressionRepo, dayCycleRepo);
            var financePres = new FinancialReportsTabPresenter(financeAdapter, walletRepo, dayCycleRepo, repRepo, progressionRepo, catalog);
            var rivalPres = new RivalIntelTabPresenter(rivalAdapter, rivalRepo, walletRepo, repRepo, authSabotage, buyout, dismiss, dayCycleRepo);
            var upgradesPres = new ShopUpgradesTabPresenter(upgradesAdapter, walletRepo, repRepo, progressionRepo, dayCycleRepo, rivalRepo, buyout);

            priceAdapter.Bind(root.Q<VisualElement>("tab-page-pricing"), pricePres, iconResolver);
            stockAdapter.Bind(root.Q<VisualElement>("tab-page-stock"), stockPres, iconResolver);
            financeAdapter.Bind(root.Q<VisualElement>("tab-page-finance"), financePres);
            rivalAdapter.Bind(root.Q<VisualElement>("tab-page-rival"), rivalPres);
            upgradesAdapter.Bind(root.Q<VisualElement>("tab-page-upgrades"), upgradesPres, iconResolver);

            var presenter = new LaptopHubPresenter(
                hubAdapter,
                walletRepo,
                repRepo,
                pricePres,
                stockPres,
                financePres,
                rivalPres,
                upgradesPres,
                dayCycleRepo);

            return new BoundHarness
            {
                Root = root,
                HubAdapter = hubAdapter,
                PriceAdapter = priceAdapter,
                StockAdapter = stockAdapter,
                FinanceAdapter = financeAdapter,
                RivalAdapter = rivalAdapter,
                UpgradesAdapter = upgradesAdapter,
                Catalog = catalog,
                WalletRepo = walletRepo,
                RepRepo = repRepo,
                PricingRepo = pricingRepo,
                DayCycleRepo = dayCycleRepo,
                RivalRepo = rivalRepo,
                ProgressionRepo = progressionRepo,
                Presenter = presenter,
                ElementCountAfterBind = CountVisualElements(root)
            };
        }

        [Test]
        public void Given_LaptopHubUxml_When_BoundAndRenderedAcrossAllFiveTabs_Then_CreatesZeroProceduralElementsAndUsesHiddenClass()
        {
            var h = CreateHarness(repLevel: 2, cash: 500m);

            var overlay = h.Root.Q<VisualElement>("laptop-hub-overlay");
            var window = h.Root.Q<VisualElement>("laptop-hub-container");
            var debtBadge = h.Root.Q<Label>("hub-debt-balance");
            var limitedBox = h.Root.Q<VisualElement>("hub-limited-banner-box");

            Assert.IsNotNull(overlay);
            Assert.IsNotNull(window);
            Assert.IsNotNull(debtBadge);
            Assert.IsNotNull(limitedBox);

            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(window.ClassListContains(UIConstants.HiddenClass));

            h.Presenter.OpenHub();
            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(window.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(debtBadge.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(limitedBox.ClassListContains(UIConstants.HiddenClass));

            string[] pageNames =
            {
                "tab-page-pricing",
                "tab-page-stock",
                "tab-page-finance",
                "tab-page-rival",
                "tab-page-upgrades"
            };

            for (int tabIndex = 0; tabIndex < pageNames.Length; tabIndex++)
            {
                h.Presenter.SwitchTab((LaptopTab)tabIndex);
                for (int i = 0; i < pageNames.Length; i++)
                {
                    var page = h.Root.Q<VisualElement>(pageNames[i]);
                    Assert.IsNotNull(page, $"Missing tab page '{pageNames[i]}'");
                    Assert.AreEqual(i != tabIndex, page.ClassListContains(UIConstants.HiddenClass),
                        $"Tab {(LaptopTab)tabIndex} visibility mismatch on '{pageNames[i]}'.");
                }
            }

            Assert.AreEqual(
                h.ElementCountAfterBind,
                CountVisualElements(h.Root),
                "LaptopHub adapters must never create procedural VisualElements while rendering tabs.");

            h.HubAdapter.SetDebtHeader(48m);
            Assert.IsFalse(debtBadge.ClassListContains(UIConstants.HiddenClass));

            h.HubAdapter.SetLimitedMode(true, UiStringKeys.LaptopLimitedModeBanner);
            Assert.IsFalse(limitedBox.ClassListContains(UIConstants.HiddenClass));

            h.Presenter.CloseHub();
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(window.ClassListContains(UIConstants.HiddenClass));
        }

        [Test]
        public void Given_LaptopHubAdapters_When_LimitedFundsAndProgressionLocked_Then_AppliesThreeDistinctSemanticLockClassesAndBuyoutFrame()
        {
            // 1. Rep Lv 1 Day 1 empty states + progression lock
            var h = CreateHarness(repLevel: 1, cash: 250m);
            h.Presenter.OpenHub();

            h.Presenter.SwitchTab(LaptopTab.FinancialReports);
            var historyEmpty = h.Root.Q<VisualElement>("finance-history-empty");
            var txEmpty = h.Root.Q<VisualElement>("finance-tx-empty");
            Assert.IsFalse(historyEmpty.ClassListContains(UIConstants.HiddenClass), "Day 1 history empty state must be visible.");
            Assert.IsFalse(txEmpty.ClassListContains(UIConstants.HiddenClass), "Day 1 transactions empty state must be visible.");

            h.Presenter.SwitchTab(LaptopTab.RivalIntel);
            var quietEmpty = h.Root.Q<VisualElement>("rival-quiet-empty-state");
            Assert.IsFalse(quietEmpty.ClassListContains(UIConstants.HiddenClass), "Quiet storefront empty state must be visible when no promoter active.");

            // Buyout Deed double-brass frame in RivalIntel (slot 3 = CommercialBuyout)
            var rivalBuyoutOuter = h.Root.Q<VisualElement>("rival-op-card-3").Q<VisualElement>("rival-op-outer");
            var rivalBuyoutInner = h.Root.Q<VisualElement>("rival-op-card-3").Q<VisualElement>("rival-op-inner");
            var rivalBuyoutBtn = h.Root.Q<VisualElement>("rival-op-card-3").Q<Button>("btn-rival-op-action");
            Assert.IsTrue(rivalBuyoutOuter.ClassListContains("laptop-buyout-deed-frame"));
            Assert.IsTrue(rivalBuyoutInner.ClassListContains("laptop-buyout-deed-inner"));
            Assert.IsTrue(rivalBuyoutBtn.ClassListContains("is-locked-progression"), "Rep Lv 1 Buyout Deed must use .is-locked-progression.");

            // 2. Emergency Credit debt active styling
            h.WalletRepo.GetWallet().ProcureEmergencyOnCredit("frame_plastic_square", 400m, "Emergency test", h.Catalog);
            h.Presenter.SwitchTab(LaptopTab.StockAndSupplies);
            var debtCard = h.Root.Q<VisualElement>("stock-debt-bar");
            Assert.IsTrue(debtCard.ClassListContains("laptop-debt-card--active"), "Active debt must highlight stock-debt-bar.");

            // 3. Funds lock (Rep Lv 6 with low cash $10 & Rival bankrupt -> Buyout Deed is unlocked, funds-locked)
            var hFunds = CreateHarness(repLevel: 6, cash: 10m);
            hFunds.RivalRepo.GetRivalShop().ApplyVitalityDamage(100f, "Test bankrupt");
            hFunds.Presenter.OpenHub();
            hFunds.Presenter.SwitchTab(LaptopTab.ShopUpgrades);

            var upgradeBuyoutSlot = hFunds.Root.Q<VisualElement>("upgrade-card-17");
            Assert.IsNotNull(upgradeBuyoutSlot);
            var upgradeBuyoutOuter = upgradeBuyoutSlot.Q<VisualElement>("upgrade-card-outer");
            var upgradeBuyoutInner = upgradeBuyoutSlot.Q<VisualElement>("upgrade-card-inner");
            var upgradeBuyoutBtn = upgradeBuyoutSlot.Q<Button>("btn-upgrade-buy");
            Assert.IsTrue(upgradeBuyoutOuter.ClassListContains("laptop-buyout-deed-frame"), "Upgrades Buyout Deed must have double-brass frame.");
            Assert.IsTrue(upgradeBuyoutInner.ClassListContains("laptop-buyout-deed-inner"));
            Assert.IsTrue(upgradeBuyoutBtn.ClassListContains("is-locked-funds"), "Affordable-blocked unlocked upgrade must use .is-locked-funds.");

            // 4. Limited Mode lock during Open Phase
            Assert.IsTrue(hFunds.DayCycleRepo.GetDayCycle().TransitionToOpen().IsSuccess);
            hFunds.Presenter.SwitchTab(LaptopTab.PriceMatrix);
            var limitedBox = hFunds.Root.Q<VisualElement>("hub-limited-banner-box");
            var presetBtn = hFunds.Root.Q<Button>("btn-preset-all-superdeal");
            Assert.IsFalse(limitedBox.ClassListContains(UIConstants.HiddenClass), "Limited Mode banner must be visible in Open Phase.");
            Assert.IsTrue(presetBtn.ClassListContains("is-locked-limited"), "Open Phase controls must use .is-locked-limited.");

            hFunds.Presenter.SwitchTab(LaptopTab.ShopUpgrades);
            Assert.IsTrue(upgradeBuyoutBtn.ClassListContains("is-locked-limited"), "Open Phase upgrade buttons must use .is-locked-limited.");
        }

        [Test]
        public void Given_Wave4LaptopUiStringKeys_When_Checked_Then_AllRegisteredInAllEntries()
        {
            string[] keys =
            {
                nameof(UiStringKeys.LaptopBrandTag),
                nameof(UiStringKeys.LaptopLimitedModeSubtext),
                nameof(UiStringKeys.LaptopLockLimitedBadge),
                nameof(UiStringKeys.LaptopLockFundsBadge),
                nameof(UiStringKeys.LaptopLockProgressionBadgeFormat),
                nameof(UiStringKeys.PricePresetToolbarLabel),
                nameof(UiStringKeys.PriceStepDecrement),
                nameof(UiStringKeys.PriceStepIncrement),
                nameof(UiStringKeys.PriceArchetypeAccepts),
                nameof(UiStringKeys.PriceArchetypeRejects),
                nameof(UiStringKeys.PriceLockedImpulseTag),
                nameof(UiStringKeys.StockEmergencyCreditCardTitle),
                nameof(UiStringKeys.StockEmergencyCreditCardHint),
                nameof(UiStringKeys.StockTier1CreditEligibleBadge),
                nameof(UiStringKeys.StockUnitCostFormat),
                nameof(UiStringKeys.FinanceSectionSummary),
                nameof(UiStringKeys.FinanceTransactionsHeader),
                nameof(UiStringKeys.FinanceHistoryEmptyTitle),
                nameof(UiStringKeys.FinanceHistoryEmptyBody),
                nameof(UiStringKeys.FinanceTransactionsEmptyBody),
                nameof(UiStringKeys.RivalNoActiveThreatsTitle),
                nameof(UiStringKeys.RivalNoActiveThreatsBody),
                nameof(UiStringKeys.RivalActiveThreatTitle),
                nameof(UiStringKeys.RivalBuyoutDeedBadge),
                nameof(UiStringKeys.UpgradesOwnedBadge),
                nameof(UiStringKeys.UpgradesTitleCountFormat),
                nameof(UiStringKeys.UpgradesStatusSummaryFormat)
            };

            foreach (var key in keys)
            {
                Assert.IsTrue(UiStringKeys.TryGetValue(key, out string value), $"Key '{key}' missing from UiStringKeys.AllEntries.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(value), $"Key '{key}' must have a non-empty value.");
            }
        }

        [Test]
        public void Given_LaptopHubWithRealIconResolver_When_RenderingStockPriceAndUpgrades_Then_BindsDistinctSpritesClearsHiddenSlotsAndStylesBuyoutThumb()
        {
            const string iconCatalogPath = "Assets/Data/UI/UiItemIconCatalog.asset";
            var iconCatalog = AssetDatabase.LoadAssetAtPath<UiItemIconCatalog>(iconCatalogPath);
            Assert.IsNotNull(iconCatalog, $"Expected UiItemIconCatalog at '{iconCatalogPath}'.");

            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);
            var h = CreateHarness(repLevel: 6, cash: 5000m, iconResolver: resolver);

            h.Presenter.OpenHub();

            // 1. Price Matrix (12 visible retail SKUs + 4 hidden recycled slots)
            h.Presenter.SwitchTab(LaptopTab.PriceMatrix);
            for (int i = 0; i < 16; i++)
            {
                var row = h.Root.Q<VisualElement>($"price-row-{i}");
                var thumbFrame = row.Q<VisualElement>("price-row-thumb-frame");
                var icon = row.Q<Image>("img-price-icon");
                Assert.IsNotNull(thumbFrame, $"Missing price-row-thumb-frame on price-row-{i}");
                Assert.IsNotNull(icon, $"Missing img-price-icon on price-row-{i}");
                Assert.AreEqual(PickingMode.Ignore, thumbFrame.pickingMode);
                Assert.AreEqual(PickingMode.Ignore, icon.pickingMode);

                bool isVisible = !row.ClassListContains(UIConstants.HiddenClass);
                if (isVisible)
                {
                    Assert.IsNotNull(icon.sprite, $"Visible price-row-{i} must have a bound Sprite.");
                    Assert.AreNotSame(iconCatalog.FallbackSprite, icon.sprite, $"Visible price-row-{i} must not resolve to fallback.");
                }
                else
                {
                    Assert.IsNull(icon.sprite, $"Hidden price-row-{i} must clear sprite to null.");
                }
            }

            // 2. Stock & Supplies (12 retail SKUs + 3 testine visible, remaining slots cleared)
            h.Presenter.SwitchTab(LaptopTab.StockAndSupplies);
            for (int i = 0; i < 18; i++)
            {
                var card = h.Root.Q<VisualElement>($"stock-card-{i}");
                var thumbFrame = card.Q<VisualElement>("stock-card-thumb-frame");
                var icon = card.Q<Image>("img-stock-icon");
                Assert.IsNotNull(thumbFrame, $"Missing stock-card-thumb-frame on stock-card-{i}");
                Assert.IsNotNull(icon, $"Missing img-stock-icon on stock-card-{i}");
                Assert.AreEqual(PickingMode.Ignore, thumbFrame.pickingMode);
                Assert.AreEqual(PickingMode.Ignore, icon.pickingMode);

                bool isVisible = !card.ClassListContains(UIConstants.HiddenClass);
                if (isVisible)
                {
                    Assert.IsNotNull(icon.sprite, $"Visible stock-card-{i} must have a bound Sprite.");
                    Assert.AreNotSame(iconCatalog.FallbackSprite, icon.sprite, $"Visible stock-card-{i} must not resolve to fallback.");
                }
                else
                {
                    Assert.IsNull(icon.sprite, $"Hidden stock-card-{i} must clear sprite to null.");
                }
            }

            // 3. Shop Upgrades (17 standard upgrades + 1 flagship buyout_deed at slot 17, slots 18..19 cleared)
            h.Presenter.SwitchTab(LaptopTab.ShopUpgrades);
            for (int i = 0; i < 20; i++)
            {
                var card = h.Root.Q<VisualElement>($"upgrade-card-{i}");
                var thumbFrame = card.Q<VisualElement>("upgrade-card-thumb-frame");
                var icon = card.Q<Image>("img-upgrade-icon");
                Assert.IsNotNull(thumbFrame, $"Missing upgrade-card-thumb-frame on upgrade-card-{i}");
                Assert.IsNotNull(icon, $"Missing img-upgrade-icon on upgrade-card-{i}");
                Assert.AreEqual(PickingMode.Ignore, thumbFrame.pickingMode);
                Assert.AreEqual(PickingMode.Ignore, icon.pickingMode);

                bool isVisible = !card.ClassListContains(UIConstants.HiddenClass);
                if (isVisible)
                {
                    Assert.IsNotNull(icon.sprite, $"Visible upgrade-card-{i} must have a bound Sprite.");
                    Assert.AreNotSame(iconCatalog.FallbackSprite, icon.sprite, $"Visible upgrade-card-{i} must not resolve to fallback.");

                    bool isBuyoutSlot = i == 17;
                    Assert.AreEqual(isBuyoutSlot, thumbFrame.ClassListContains("item-thumb-frame--lg"), $"Unexpected --lg class on upgrade-card-{i}");
                    Assert.AreEqual(isBuyoutSlot, thumbFrame.ClassListContains("item-thumb-frame--flagship"), $"Unexpected --flagship class on upgrade-card-{i}");
                    Assert.AreEqual(!isBuyoutSlot, thumbFrame.ClassListContains("item-thumb-frame--md"), $"Unexpected --md class on upgrade-card-{i}");
                }
                else
                {
                    Assert.IsNull(icon.sprite, $"Hidden upgrade-card-{i} must clear sprite to null.");
                    Assert.IsFalse(thumbFrame.ClassListContains("item-thumb-frame--flagship"), $"Hidden upgrade-card-{i} must reset --flagship.");
                }
            }

            Assert.AreEqual(
                h.ElementCountAfterBind,
                CountVisualElements(h.Root),
                "UI-007 icon binding must never instantiate procedural VisualElements.");
        }

        private static int CountVisualElements(VisualElement root)
        {
            int count = 0;
            root.Query<VisualElement>().ForEach(_ => count++);
            return count;
        }
    }
}
