using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using DomainDayCycle = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.UI
{
    public class Day1ChecklistPresenterTests
    {
        private sealed class FakeDay1ChecklistView : IDay1ChecklistView
        {
            public Day1ChecklistViewModel LastRendered { get; private set; }
            public int RenderCount { get; private set; }

            public void Render(Day1ChecklistViewModel viewModel)
            {
                LastRendered = viewModel;
                RenderCount++;
            }
        }

        private sealed class StubDayCycleRepo : IDayCycleRepository
        {
            private DomainDayCycle _dayCycle;
            public StubDayCycleRepo(DomainDayCycle dayCycle) => _dayCycle = dayCycle;
            public DomainDayCycle GetDayCycle() => _dayCycle;
            public void SaveDayCycle(DomainDayCycle dayCycle) => _dayCycle = dayCycle;
        }

        private sealed class StubProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _progression;
            public StubProgressionRepo(ShopProgressionState progression) => _progression = progression;
            public ShopProgressionState GetProgression() => _progression;
            public void SaveProgression(ShopProgressionState state) => _progression = state;
        }

        private sealed class StubWalletRepo : IWalletRepository
        {
            private Wallet _wallet;
            public StubWalletRepo(Wallet wallet) => _wallet = wallet;
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class StubInventoryService : IInventoryService
        {
            private readonly Dictionary<string, int> _shelf = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _impulse = new Dictionary<string, int>(StringComparer.Ordinal);

            public void SetShelfQty(string itemId, int qty) => _shelf[itemId] = qty;
            public void SetImpulseQty(string itemId, int qty) => _impulse[itemId] = qty;

            public int GetShelfQuantity(string itemId) => _shelf.TryGetValue(itemId, out int q) ? q : 0;
            public int GetImpulseRackQuantity(string itemId) => _impulse.TryGetValue(itemId, out int q) ? q : 0;

            public bool OrderItems(string itemId, int quantity) => false;
            public int GetInTransitQuantity(string itemId) => 0;
            public int GetRemainingNightlyOrderAllowance(string itemId) => 0;
            public IReadOnlyDictionary<string, int> GetInTransitQuantities() => new Dictionary<string, int>();
            public int GetBoxedQuantity(string itemId) => 0;
            public IReadOnlyDictionary<string, int> GetBoxedQuantities() => new Dictionary<string, int>();
            public IReadOnlyList<DeliveryBoxManifest> BuildBoxedDeliveryManifests() => Array.Empty<DeliveryBoxManifest>();
            public int GetTotalBoxCount() => 0;
            public bool TryTakeFromBoxed(string itemId, int quantity = 1) => false;
            public bool TryUnpackCutterHeadToRack(string itemId, ShopProgressionState progression) => false;
            public IReadOnlyList<ShelfSlotRecord> GetShelfSlots() => Array.Empty<ShelfSlotRecord>();
            public bool TryStockShelf(string itemId) => false;
            public bool TryStockShelfSlot(string shelfId, int slotIndex, string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public bool TryAddToShelf(string itemId, int quantity, string shelfId = InventoryPoolRules.DEFAULT_SHELF_ID) => false;
            public bool HasStockOnShelf(string itemId) => GetShelfQuantity(itemId) > 0;
            public bool ConsumeFromShelf(string itemId) => false;
            public int GetBackroomQuantity(string itemId) => 0;
            public IReadOnlyDictionary<string, int> GetBackroomQuantities() => new Dictionary<string, int>();
            public void AddToBackroom(string itemId, int quantity) { }
            public bool TryConsumeFromBackroom(string itemId, int quantity = 1) => false;
            public IReadOnlyList<ImpulseRackSlotRecord> GetImpulseRackSlots() => Array.Empty<ImpulseRackSlotRecord>();
            public bool TryStockImpulseRack(string itemId, int quantity = 1, bool consumeFromBoxed = true) => false;
            public bool TryConsumeImpulseAccessory(string itemId) => false;
            public int AutoRefillImpulseRackFromBackroom() => 0;
            public int GetOnHandQuantity(string itemId) => GetShelfQuantity(itemId) + GetImpulseRackQuantity(itemId);
            public bool HasOnHandStock(string itemId, int requiredQuantity = 1) => GetOnHandQuantity(itemId) >= requiredQuantity;
            public Result<ReservedOrderStock> ReserveOrderForCutterTray(string orderId, string frameItemId, string lensItemId) => Result.Failure<ReservedOrderStock>("N/A");
            public bool TryGetReservedOrder(string orderId, out ReservedOrderStock reservation) { reservation = null; return false; }
            public IReadOnlyDictionary<string, ReservedOrderStock> GetReservedOrders() => new Dictionary<string, ReservedOrderStock>();
            public Result TryDrawSpareLensForShatter(string orderId) => Result.Failure("N/A");
            public Result CompleteReservedOrder(string orderId) => Result.Failure("N/A");
            public Result CancelReservedOrder(string orderId, bool lensAlreadyDestroyed = false) => Result.Failure("N/A");
            public int ReleaseAllReservedOrdersToStorage(out int releasedFrames, out int releasedLenses) { releasedFrames = 0; releasedLenses = 0; return 0; }
            public void InitializeDay1StarterBoxes() { }
            public MorningTransitionResult ProcessMorningTransition() => new MorningTransitionResult(0, 0, 0, Array.Empty<DeliveryBoxManifest>());
            public void ProcessMorningDeliveries() { }
            public void ProcessDeliveriesImmediate() { }
            public BedtimeSweepResult SweepBoxedToBackroom() => new BedtimeSweepResult(0, 0);
            public void CaptureToProgression(ShopProgressionState progression) { }
            public void RestoreFromProgression(ShopProgressionState progression) { }
        }

        private static (
            Day1ChecklistPresenter presenter,
            FakeDay1ChecklistView view,
            DomainDayCycle dayCycle,
            ShopProgressionState progression,
            StubInventoryService inventory,
            Wallet wallet) CreateHarness(int initialDay = 1)
        {
            var dayCycle = new DomainDayCycle(initialDay: initialDay);
            var progression = new ShopProgressionState();
            var inventory = new StubInventoryService();
            var wallet = new Wallet();
            var view = new FakeDay1ChecklistView();

            var presenter = new Day1ChecklistPresenter(
                view,
                new StubDayCycleRepo(dayCycle),
                new StubProgressionRepo(progression),
                inventory,
                new StubWalletRepo(wallet));

            return (presenter, view, dayCycle, progression, inventory, wallet);
        }

        [Test]
        public void Given_Day1Morning_When_StarterStockLaptopAndOpenShopCompleted_Then_PersistsFlagsAndAdvancesToOpenPhase()
        {
            var (presenter, view, dayCycle, progression, inventory, _) = CreateHarness();

            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseMorning, view.LastRendered.PhaseBadgeText);
            Assert.AreEqual(4, view.LastRendered.Items.Count);
            Assert.AreEqual(0, view.LastRendered.CompletedCount);
            Assert.IsTrue(view.LastRendered.Items[0].IsCurrent);

            // Placing only frames is not enough until lenses are also on shelf
            inventory.SetShelfQty(InventoryPoolRules.DAY1_STARTER_FRAME_ID, 5);
            presenter.NotifyStockChanged();
            Assert.IsFalse(progression.GetTutorialFlag(Day1TutorialFlagKeys.StockShelves));

            inventory.SetShelfQty(InventoryPoolRules.DAY1_STARTER_LENS_ID, 5);
            presenter.NotifyStockChanged();
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.StockShelves));
            Assert.AreEqual(1, view.LastRendered.CompletedCount);
            Assert.IsTrue(view.LastRendered.Items[1].IsCurrent);

            inventory.SetImpulseQty(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID, 1);
            presenter.NotifyStockChanged();
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.StockImpulse));

            presenter.NotifyLaptopOpened();
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.InspectLaptop));
            Assert.AreEqual(3, view.LastRendered.CompletedCount);

            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            presenter.NotifyPhaseChanged(DayPhase.Open, dayCycle.CurrentDay);

            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.OpenShop));
            Assert.AreEqual(4, view.LastRendered.CompletedCount);
            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseOpen, view.LastRendered.PhaseBadgeText);
            Assert.AreEqual(4, view.LastRendered.Items.Count);
            Assert.AreEqual(Day1TutorialFlagKeys.ServeRepair, view.LastRendered.Items[0].FlagKey);
            Assert.IsTrue(view.LastRendered.Items[0].IsCurrent);
        }

        [Test]
        public void Given_Day1Open_When_RepairCashAndPosSalesCompleted_Then_MarksStepsAndTransitionsToNight()
        {
            var (presenter, view, dayCycle, progression, _, wallet) = CreateHarness();

            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            presenter.NotifyPhaseChanged(DayPhase.Open, 1);

            // Customer 1: Repair transaction + SaleCompletedDomainEvent
            Assert.IsTrue(wallet.Credit(15.00m, TransactionType.RepairFee, "Loose screw repair").IsSuccess);
            presenter.NotifySaleCompleted(new SaleCompletedDomainEvent(Guid.NewGuid(), 15.00m, 0m, 15.00m, PaymentChannel.Cash));
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.ServeRepair));
            Assert.IsFalse(progression.GetTutorialFlag(Day1TutorialFlagKeys.ServeCashOptical));

            // Customer 2: Optical Cash sale
            Assert.IsTrue(wallet.Credit(75.00m, TransactionType.SaleFrame, "Sphere optical order").IsSuccess);
            presenter.NotifySaleCompleted(new SaleCompletedDomainEvent(Guid.NewGuid(), 75.00m, 0m, 75.00m, PaymentChannel.Cash));
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.ServeCashOptical));

            // Customer 3: Optical Card/POS + Impulse sale
            Assert.IsTrue(wallet.Credit(83.00m, TransactionType.SaleFrame, "Optical + impulse").IsSuccess);
            presenter.NotifySaleCompleted(new SaleCompletedDomainEvent(Guid.NewGuid(), 83.00m, 0m, 83.00m, PaymentChannel.ContactlessPOS));
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.ServePosImpulse));
            Assert.IsTrue(view.LastRendered.Items[3].IsCurrent);

            // Shift closes -> Night
            Assert.IsTrue(dayCycle.TryEarlyClose(true, 0, 0, false).IsSuccess);
            presenter.NotifyPhaseChanged(DayPhase.Night, 1);

            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.FinishShift));
            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseNight, view.LastRendered.PhaseBadgeText);
            Assert.AreEqual(2, view.LastRendered.Items.Count);
            Assert.AreEqual(Day1TutorialFlagKeys.ReviewReport, view.LastRendered.Items[0].FlagKey);
        }

        [Test]
        public void Given_Day1Night_When_FinancialReportReviewedAndDayAdvancedToDay2_Then_CompletesAndHidesChecklist()
        {
            var (presenter, view, dayCycle, progression, _, _) = CreateHarness();

            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
            presenter.NotifyPhaseChanged(DayPhase.Night, 1);

            // Selecting PriceMatrix at Night does not check Financial Report
            presenter.NotifyLaptopTabSelected(LaptopTab.PriceMatrix);
            Assert.IsFalse(progression.GetTutorialFlag(Day1TutorialFlagKeys.ReviewReport));

            presenter.NotifyLaptopTabSelected(LaptopTab.FinancialReports);
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.ReviewReport));
            Assert.IsTrue(view.LastRendered.Items[1].IsCurrent);

            Assert.IsTrue(dayCycle.AdvanceToNextDay().IsSuccess);
            presenter.NotifyDayAdvanced(dayCycle.CurrentDay);

            Assert.AreEqual(2, dayCycle.CurrentDay);
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.SleepSave));
            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(view.LastRendered.IsVisible);
            Assert.AreEqual(0, view.LastRendered.Items.Count);
        }

        [Test]
        public void Given_Day1ChecklistVisible_When_SkipGuidedPromptsToggled_Then_HidesAndRestoresWithoutLosingProgress()
        {
            var (presenter, view, _, progression, _, _) = CreateHarness();

            presenter.NotifyLaptopOpened();
            Assert.IsTrue(presenter.IsVisible);
            Assert.AreEqual(1, view.LastRendered.CompletedCount);

            progression.SetSkipGuidedPrompts(true);
            presenter.NotifySkipGuidedPromptsChanged();
            Assert.IsFalse(presenter.IsVisible);
            Assert.IsFalse(view.LastRendered.IsVisible);

            progression.SetSkipGuidedPrompts(false);
            presenter.NotifySkipGuidedPromptsChanged();
            Assert.IsTrue(presenter.IsVisible);
            Assert.IsTrue(view.LastRendered.IsVisible);
            Assert.AreEqual(1, view.LastRendered.CompletedCount);
            Assert.IsTrue(progression.GetTutorialFlag(Day1TutorialFlagKeys.InspectLaptop));
        }
    }
}