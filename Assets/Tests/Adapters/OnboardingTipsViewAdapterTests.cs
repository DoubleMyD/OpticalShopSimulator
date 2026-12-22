using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OpticalShop.Adapters.Events;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Cutter;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class OnboardingTipsViewAdapterTests
    {
        private const string OnboardingTipsUxmlPath = "Assets/UI/UXML/HUD/OnboardingTips.uxml";
        private const string PauseMenuUxmlPath = "Assets/UI/UXML/Pause/PauseMenu.uxml";

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private string _tempDirectory;

        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
            _tempDirectory = Path.Combine(Path.GetTempPath(), "OpticalShop_UI006_Adapter_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            if (!string.IsNullOrEmpty(_tempDirectory) && Directory.Exists(_tempDirectory))
            {
                try
                {
                    Directory.Delete(_tempDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort cleanup
                }
            }
        }

        [Test]
        public void Given_OnboardingTipsUxml_When_BoundToAdapter_Then_PreservesIgnorePickingModeAndRendersDeclaratively()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(OnboardingTipsUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {OnboardingTipsUxmlPath}");

            var root = visualTree.CloneTree();
            int initialElementCount = CountVisualElements(root);

            var tipsRoot = root.Q<VisualElement>("onboarding-tips-root");
            var card = root.Q<VisualElement>("onboarding-tip-card");
            var lblBadge = root.Q<Label>("lbl-onboarding-badge");
            var lblQueue = root.Q<Label>("lbl-onboarding-queue");
            var lblTitle = root.Q<Label>("lbl-onboarding-title");
            var lblBody = root.Q<Label>("lbl-onboarding-body");
            var lblFooter = root.Q<Label>("lbl-onboarding-footer");

            Assert.IsNotNull(tipsRoot);
            Assert.IsNotNull(card);
            Assert.IsNotNull(lblBadge);
            Assert.IsNotNull(lblQueue);
            Assert.IsNotNull(lblTitle);
            Assert.IsNotNull(lblBody);
            Assert.IsNotNull(lblFooter);

            Assert.AreEqual(PickingMode.Ignore, tipsRoot.pickingMode);
            Assert.AreEqual(PickingMode.Ignore, card.pickingMode);
            Assert.AreEqual(PickingMode.Ignore, lblTitle.pickingMode);
            Assert.AreEqual(PickingMode.Ignore, lblBody.pickingMode);
            Assert.IsTrue(card.ClassListContains(UIConstants.HiddenClass));

            var go = new GameObject("TestOnboardingTipsAdapter");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<OnboardingTipsViewAdapter>();
            adapter.BindVisualTree(root);

            var progressionRepo = new InMemoryShopProgressionRepository();
            var presenter = new OnboardingTipsPresenter(adapter, progressionRepo);
            adapter.InitializeStandalone(presenter);

            Assert.IsFalse(adapter.IsTipVisible);
            Assert.IsTrue(card.ClassListContains(UIConstants.HiddenClass));

            presenter.TryTriggerTip(OnboardingTipIds.FirstTier2Cut);
            presenter.TryTriggerTip(OnboardingTipIds.FirstWalkout);

            Assert.IsTrue(adapter.IsTipVisible);
            Assert.IsFalse(card.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.OnboardingTipBadge, lblBadge.text);
            Assert.AreEqual("1/2", lblQueue.text);
            Assert.IsFalse(lblQueue.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.OnboardingTipTier2CutTitle, lblTitle.text);
            Assert.AreEqual(UiStringKeys.OnboardingTipTier2CutBody, lblBody.text);
            Assert.AreEqual(UiStringKeys.OnboardingTipFooterHint, lblFooter.text);
            Assert.AreEqual(initialElementCount, CountVisualElements(root), "Adapter must never create procedural VisualElements.");
        }

        [Test]
        public void Given_PauseMenuUxml_When_HelpOpenedInPauseMenuAdapter_Then_BindsAll11DeclarativeSlotsAndAppliesSeenStyling()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PauseMenuUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {PauseMenuUxmlPath}");

            var root = visualTree.CloneTree();
            int initialElementCount = CountVisualElements(root);
            var helpPanelBeforeBind = root.Q<VisualElement>("pause-help-panel");
            Assert.IsNotNull(helpPanelBeforeBind);
            int initialHelpPanelCount = CountVisualElements(helpPanelBeforeBind);

            var go = new GameObject("TestPauseMenuAdapterHelp");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<PauseMenuViewAdapter>();
            adapter.BindVisualTree(root);
            int countAfterBind = CountVisualElements(root);

            var btnHelp = root.Q<Button>("btn-pause-help");
            var pausePanel = root.Q<VisualElement>("pause-panel");
            var helpPanel = root.Q<VisualElement>("pause-help-panel");
            var lblHelpTitle = root.Q<Label>("lbl-pause-help-title");
            var btnHelpBack = root.Q<Button>("btn-pause-help-back");

            Assert.IsNotNull(btnHelp);
            Assert.IsNotNull(pausePanel);
            Assert.IsNotNull(helpPanel);
            Assert.AreEqual(UiStringKeys.PauseHelp, btnHelp.text);
            Assert.AreEqual(UiStringKeys.PauseHelpTitle, lblHelpTitle.text);
            Assert.AreEqual(UiStringKeys.PauseHelpBackButton, btnHelpBack.text);

            var progression = new ShopProgressionState();
            progression.MarkOnboardingTipSeen(OnboardingTipIds.ReachRep2);
            var helpTips = OnboardingTipCatalog.BuildHelpEntries(progression);

            adapter.Render(new PauseMenuViewModel
            {
                IsOverlayVisible = true,
                IsMainPanelVisible = false,
                IsHelpPanelVisible = true,
                IsQuitConfirmationVisible = false,
                IsSettingsButtonEnabled = true,
                IsHelpButtonEnabled = true,
                HelpTips = helpTips
            });

            Assert.IsTrue(pausePanel.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(helpPanel.ClassListContains(UIConstants.HiddenClass));

            for (int i = 0; i < OnboardingTipCatalog.TipCount; i++)
            {
                var row = root.Q<VisualElement>($"help-tip-row-{i}");
                var title = root.Q<Label>($"lbl-help-tip-title-{i}");
                var body = root.Q<Label>($"lbl-help-tip-body-{i}");
                var status = root.Q<Label>($"lbl-help-tip-status-{i}");

                Assert.IsNotNull(row, $"Missing declarative help-tip-row-{i}");
                Assert.IsFalse(row.ClassListContains(UIConstants.HiddenClass));
                Assert.AreEqual(OnboardingTipCatalog.AllTips[i].TitleText, title.text);
                Assert.AreEqual(OnboardingTipCatalog.AllTips[i].BodyText, body.text);
                Assert.AreEqual(i == 0 ? UiStringKeys.PauseHelpStatusSeen : UiStringKeys.PauseHelpStatusGuide, status.text);
                Assert.AreEqual(i == 0, row.ClassListContains("pause-help__card--seen"));
            }

            Assert.LessOrEqual(countAfterBind - initialElementCount, 1,
                "Only Unity's internal Toggle label element may be instantiated lazily when Toggle.label transitions from empty to UiStringKeys text.");
            Assert.AreEqual(initialHelpPanelCount, CountVisualElements(helpPanel),
                "Pause > Help panel must stay strictly declarative with its 11 UXML slots.");
            Assert.AreEqual(countAfterBind, CountVisualElements(root),
                "PauseMenuViewAdapter.Render must never create procedural VisualElements.");
        }

        [Test]
        public void Given_CutterAndCreditHooksAndSchemaV1Save_When_TriggeredSavedAndReloaded_Then_EmitsDomainEventsAndRoundTripsSeenOnboardingTips()
        {
            var bus = new UnityDomainEventBus();
            var progressionRepo = new InMemoryShopProgressionRepository();
            var fakeView = new SpyOnboardingTipsView();
            var tipsPresenter = new OnboardingTipsPresenter(fakeView, progressionRepo);

            bus.Subscribe<LensCutStartedDomainEvent>(tipsPresenter.HandleLensCutStarted);
            bus.Subscribe<ItemOrderedDomainEvent>(tipsPresenter.HandleItemOrdered);

            // 1. Trigger First Tier 2 cut via ProcessLensCutProgressUseCase
            var cutterSession = new LensCutterSession(new TestinaHead(TestinaType.Carbide));
            Assert.IsTrue(cutterSession.LoadMaterials("frame_metal_aviator", "lens_bluecut", materialTier: 2).IsSuccess);
            var cutUseCase = new ProcessLensCutProgressUseCase(audioPort: null, eventBus: bus);
            Assert.IsTrue(cutUseCase.StartCut(cutterSession).IsSuccess);
            Assert.IsTrue(progressionRepo.GetProgression().HasSeenOnboardingTip(OnboardingTipIds.FirstTier2Cut));

            // 2. Trigger First Credit Purchase via StockSuppliesTabPresenter
            var walletRepo = new InMemoryWalletRepository(new Wallet(initialBalance: 0m));
            var repRepo = new InMemoryReputationRepository(new ReputationEngine(0));
            var dayCycleRepo = new InMemoryDayCycleRepository();
            var stockView = new SpyStockSuppliesView();
            var stockPresenter = new StockSuppliesTabPresenter(
                stockView,
                walletRepo,
                repRepo,
                catalogProvider: null,
                inventoryService: null,
                progressionRepository: progressionRepo,
                dayCycleRepository: dayCycleRepo,
                onWalletChanged: null,
                eventBus: bus);

            stockPresenter.SetItemQuantity("lens_clear", 1);
            stockPresenter.SubmitOrder();
            Assert.IsTrue(progressionRepo.GetProgression().HasSeenOnboardingTip(OnboardingTipIds.FirstCreditPurchase));

            // 3. Round-trip SeenOnboardingTips through real JsonUtility + LocalLowSaveStorageAdapter
            var pricingRepo = new InMemoryPricingRepository();
            var rivalRepo = new InMemoryRivalShopRepository();
            var storage = new LocalLowSaveStorageAdapter(_tempDirectory);
            var serializer = new JsonSerializerAdapter();

            var saveUseCase = new SaveGameUseCase(
                dayCycleRepo, walletRepo, repRepo, pricingRepo, rivalRepo,
                workbenchSafetyService: null, storage, serializer, bus, progressionRepo);
            var saveRes = saveUseCase.Execute("save_slot_01");
            Assert.IsTrue(saveRes.IsSuccess, saveRes.Error);

            var freshProgressionRepo = new InMemoryShopProgressionRepository();
            var loadUseCase = new LoadGameUseCase(
                new InMemoryDayCycleRepository(), new InMemoryWalletRepository(), new InMemoryReputationRepository(),
                new InMemoryPricingRepository(), new InMemoryRivalShopRepository(),
                storage, serializer, bus, freshProgressionRepo);
            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);

            var restored = freshProgressionRepo.GetProgression();
            Assert.IsTrue(restored.HasSeenOnboardingTip(OnboardingTipIds.FirstTier2Cut));
            Assert.IsTrue(restored.HasSeenOnboardingTip(OnboardingTipIds.FirstCreditPurchase));
            Assert.AreEqual(2, restored.SeenOnboardingTips.Count);
        }

        private static int CountVisualElements(VisualElement root)
        {
            int count = 0;
            root.Query<VisualElement>().ForEach(_ => count++);
            return count;
        }

        private sealed class SpyOnboardingTipsView : IOnboardingTipsView
        {
            public OnboardingTipToastViewModel LastViewModel { get; private set; }
            public void Render(OnboardingTipToastViewModel viewModel) => LastViewModel = viewModel;
        }

        private sealed class SpyStockSuppliesView : IStockSuppliesTabView
        {
            public void RenderCatalog(IReadOnlyList<StockCatalogItemViewModel> catalogItems) { }
            public void SetOrderSummary(decimal orderTotal, bool canAfford, bool isEmergencyCredit) { }
            public void SetCreditDebtStatus(decimal outstandingDebt, decimal availableCash, bool isLimitedMode) { }
            public void ShowFeedback(string message, bool isError = false) { }
        }
    }
}
