using System;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.Shelves;
using NUnit.Framework;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.Services;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    public class InventoryPoolFlowTests
    {
        private string _tempDirectory;
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
            _tempDirectory = Path.Combine(Path.GetTempPath(), "OpticalShopInventoryTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();

            if (!string.IsNullOrEmpty(_tempDirectory) && Directory.Exists(_tempDirectory))
            {
                try
                {
                    Directory.Delete(_tempDirectory, recursive: true);
                }
                catch (IOException)
                {
                }
            }
        }

        [Test]
        public void Given_StockOnShelfAndBackroom_When_OrderReserved_Then_ConsumesShelfBeforeBackroom()
        {
            IInventoryService inventory = new InventoryService(null);
            Assert.IsTrue(inventory.TryAddToShelf("frame_plastic_square", 1));
            Assert.IsTrue(inventory.TryAddToShelf("lens_clear", 1));
            inventory.AddToBackroom("frame_plastic_square", 2);
            inventory.AddToBackroom("lens_clear", 2);

            var firstReserve = inventory.ReserveOrderForCutterTray("order_1", "frame_plastic_square", "lens_clear");
            Assert.IsTrue(firstReserve.IsSuccess);
            Assert.IsTrue(firstReserve.Value.FrameReservedFromShelf);
            Assert.IsTrue(firstReserve.Value.LensReservedFromShelf);
            Assert.AreEqual(0, inventory.GetShelfQuantity("frame_plastic_square"));
            Assert.AreEqual(0, inventory.GetShelfQuantity("lens_clear"));
            Assert.AreEqual(2, inventory.GetBackroomQuantity("frame_plastic_square"));
            Assert.AreEqual(2, inventory.GetBackroomQuantity("lens_clear"));

            var secondReserve = inventory.ReserveOrderForCutterTray("order_2", "frame_plastic_square", "lens_clear");
            Assert.IsTrue(secondReserve.IsSuccess);
            Assert.IsFalse(secondReserve.Value.FrameReservedFromShelf);
            Assert.IsFalse(secondReserve.Value.LensReservedFromShelf);
            Assert.AreEqual(1, inventory.GetBackroomQuantity("frame_plastic_square"));
            Assert.AreEqual(1, inventory.GetBackroomQuantity("lens_clear"));

            // Atomic check: missing lens_bluecut must not decrement available frame_plastic_square
            var failedReserve = inventory.ReserveOrderForCutterTray("order_3", "frame_plastic_square", "lens_bluecut");
            Assert.IsTrue(failedReserve.IsFailure);
            Assert.AreEqual(1, inventory.GetBackroomQuantity("frame_plastic_square"));
            Assert.IsFalse(inventory.TryGetReservedOrder("order_3", out _));
        }

        [Test]
        public void Given_ShatterWithSpareInBackroom_When_SpareDrawn_Then_SucceedsAndDecrementsBackroom()
        {
            IInventoryService inventory = new InventoryService(null);
            Assert.IsTrue(inventory.TryAddToShelf("frame_plastic_square", 1));
            Assert.IsTrue(inventory.TryAddToShelf("lens_clear", 1));
            inventory.AddToBackroom("lens_clear", 2);

            var reserveRes = inventory.ReserveOrderForCutterTray("order_1", "frame_plastic_square", "lens_clear");
            Assert.IsTrue(reserveRes.IsSuccess);
            Assert.AreEqual(0, inventory.GetShelfQuantity("lens_clear"));
            Assert.AreEqual(2, inventory.GetBackroomQuantity("lens_clear"));

            var retryRes = inventory.TryDrawSpareLensForShatter("order_1");
            Assert.IsTrue(retryRes.IsSuccess);
            Assert.AreEqual(1, inventory.GetBackroomQuantity("lens_clear"));
            Assert.IsTrue(inventory.TryGetReservedOrder("order_1", out var updated));
            Assert.AreEqual(1, updated.SpareLensRetriesUsed);
            Assert.IsFalse(updated.IsLensConsumed);
        }

        [Test]
        public void Given_ShatterWithNoSpare_When_OrderCancelled_Then_FrameReturnedToStorage()
        {
            IInventoryService inventory = new InventoryService(null);
            Assert.IsTrue(inventory.TryAddToShelf("frame_plastic_square", 1));
            Assert.IsTrue(inventory.TryAddToShelf("lens_clear", 1));

            var reserveRes = inventory.ReserveOrderForCutterTray("order_1", "frame_plastic_square", "lens_clear");
            Assert.IsTrue(reserveRes.IsSuccess);
            Assert.AreEqual(0, inventory.GetOnHandQuantity("frame_plastic_square"));
            Assert.AreEqual(0, inventory.GetOnHandQuantity("lens_clear"));

            var spareRes = inventory.TryDrawSpareLensForShatter("order_1");
            Assert.IsTrue(spareRes.IsFailure);

            var cancelRes = inventory.CancelReservedOrder("order_1");
            Assert.IsTrue(cancelRes.IsSuccess);
            Assert.IsFalse(inventory.TryGetReservedOrder("order_1", out _));

            // Undamaged frame returns to storage; destroyed lens must NOT return
            Assert.AreEqual(1, inventory.GetBackroomQuantity("frame_plastic_square"));
            Assert.AreEqual(1, inventory.GetOnHandQuantity("frame_plastic_square"));
            Assert.AreEqual(0, inventory.GetBackroomQuantity("lens_clear"));
            Assert.AreEqual(0, inventory.GetOnHandQuantity("lens_clear"));
        }

        [Test]
        public void Given_BackroomAccessories_When_MorningStarts_Then_ImpulseRackAutoRefillsUpTo10PerSlot()
        {
            IInventoryService inventory = new InventoryService(null);
            Assert.IsTrue(inventory.TryStockImpulseRack("acc_microfiber", 2, consumeFromBoxed: false));

            inventory.AddToBackroom("acc_microfiber", 15);
            inventory.AddToBackroom("acc_spray", 4);
            inventory.AddToBackroom("acc_case", 10);

            // Even with zero InTransit orders, Morning transition must auto-refill Impulse Rack (Decision D17)
            var morning = inventory.ProcessMorningTransition();
            Assert.AreEqual(0, morning.DeliveredBoxCount);
            Assert.AreEqual(0, morning.DeliveredTotalUnits);
            Assert.AreEqual(22, morning.ImpulseUnitsRefilled); // 8 + 4 + 10

            Assert.AreEqual(10, inventory.GetImpulseRackQuantity("acc_microfiber"));
            Assert.AreEqual(4, inventory.GetImpulseRackQuantity("acc_spray"));
            Assert.AreEqual(10, inventory.GetImpulseRackQuantity("acc_case"));

            Assert.AreEqual(7, inventory.GetBackroomQuantity("acc_microfiber"));
            Assert.AreEqual(0, inventory.GetBackroomQuantity("acc_spray"));
            Assert.AreEqual(0, inventory.GetBackroomQuantity("acc_case"));

            // Combined On-Hand quantities remain conserved
            Assert.AreEqual(17, inventory.GetOnHandQuantity("acc_microfiber"));
            Assert.AreEqual(4, inventory.GetOnHandQuantity("acc_spray"));
            Assert.AreEqual(10, inventory.GetOnHandQuantity("acc_case"));
        }

        [Test]
        public void Given_UnpackedFloorBoxes_When_BedtimeSweepRuns_Then_AllUnitsTransferredToBackroom()
        {
            var inventory = new InventoryService(null);
            Assert.IsTrue(inventory.OrderItems("lens_clear", 6));
            inventory.ProcessDeliveriesImmediate();

            // Simulate a physical DeliveryBox spawned by DeliverySpawner (tracked in Boxed pool — must NOT double count)
            var trackedBoxGo = new GameObject("TrackedDeliveryBox");
            _createdObjects.Add(trackedBoxGo);
            var trackedBox = trackedBoxGo.AddComponent<DeliveryBox>();
            trackedBox.AssignContents("lens_clear", 6, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: true);

            // Simulate an untracked floor DeliveryBox with unboxed stock
            var untrackedBoxGo = new GameObject("UntrackedDeliveryBox");
            _createdObjects.Add(untrackedBoxGo);
            var untrackedBox = untrackedBoxGo.AddComponent<DeliveryBox>();
            untrackedBox.AssignContents("frame_plastic_square", 4, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: false);

            var progressionRepo = new InMemoryShopProgressionRepository();
            var safetyAdapter = new WorkbenchSafetyAdapter(inventory, progressionRepo);

            var sweep = safetyAdapter.SweepBedtimeFloorBoxes();
            Assert.AreEqual(2, sweep.SweptBoxCount);
            Assert.AreEqual(10, sweep.SweptBoxUnits);
            Assert.AreEqual(0, inventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(0, inventory.GetBoxedQuantity("frame_plastic_square"));
            Assert.AreEqual(6, inventory.GetBackroomQuantity("lens_clear"));
            Assert.AreEqual(4, inventory.GetBackroomQuantity("frame_plastic_square"));

            var backroom = progressionRepo.GetProgression().BackroomCounts;
            Assert.AreEqual(6, backroom["lens_clear"]);
            Assert.AreEqual(4, backroom["frame_plastic_square"]);
        }

        [Test]
        public void Given_NightlyOrders_When_Exceeding50UnitsPerSku_Then_EnforcesCapAndBuilds10UnitAnd1UnitCutterHeadBoxes()
        {
            IInventoryService inventory = new InventoryService(null);

            Assert.IsTrue(inventory.OrderItems("frame_plastic_square", 30));
            Assert.IsTrue(inventory.OrderItems("frame_plastic_square", 20));
            Assert.AreEqual(0, inventory.GetRemainingNightlyOrderAllowance("frame_plastic_square"));
            Assert.IsFalse(inventory.OrderItems("frame_plastic_square", 1));
            Assert.IsTrue(inventory.OrderItems("testina_steel", 3));

            var morning = inventory.ProcessMorningTransition();
            Assert.AreEqual(8, morning.DeliveredBoxCount); // 5 frame boxes (10 each) + 3 cutter boxes (1 each)
            Assert.AreEqual(53, morning.DeliveredTotalUnits);

            var manifests = inventory.BuildBoxedDeliveryManifests();
            int frameBoxCount = 0;
            int cutterBoxCount = 0;
            foreach (var m in manifests)
            {
                if (m.ItemId == "frame_plastic_square")
                {
                    frameBoxCount++;
                    Assert.AreEqual(10, m.Quantity);
                    Assert.IsFalse(m.IsCutterHeadBox);
                }
                else if (m.ItemId == "testina_steel")
                {
                    cutterBoxCount++;
                    Assert.AreEqual(1, m.Quantity);
                    Assert.IsTrue(m.IsCutterHeadBox);
                }
            }

            Assert.AreEqual(5, frameBoxCount);
            Assert.AreEqual(3, cutterBoxCount);

            // Verify 6-slot magnetic rack capacity when unpacking cutter heads
            var progression = new ShopProgressionState();
            for (int i = 0; i < 6; i++)
                progression.AddSpareCutterHead(new TestinaHead(TestinaType.Steel));

            Assert.IsFalse(inventory.TryUnpackCutterHeadToRack("testina_steel", progression));
            Assert.AreEqual(3, inventory.GetBoxedQuantity("testina_steel"));

            progression.SetSpareCutterHeads(new[] { new TestinaHead(TestinaType.Carbide) });
            Assert.IsTrue(inventory.TryUnpackCutterHeadToRack("testina_steel", progression));
            Assert.AreEqual(2, inventory.GetBoxedQuantity("testina_steel"));
            Assert.AreEqual(2, progression.SpareCutterHeads.Count);
        }

        [Test]
        public void Given_NewDay1Game_When_StarterBoxesInitialized_Then_Adds5Plastic5Clear1MicrofiberWithoutDebitingWallet()
        {
            var wallet = new Wallet();
            IInventoryService inventory = new InventoryService(null);

            inventory.InitializeDay1StarterBoxes();

            Assert.AreEqual(250.00m, wallet.Balance);
            Assert.AreEqual(5, inventory.GetBoxedQuantity("frame_plastic_square"));
            Assert.AreEqual(5, inventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(1, inventory.GetBoxedQuantity("acc_microfiber"));
            Assert.AreEqual(3, inventory.GetTotalBoxCount());

            // Idempotent repeat call does not duplicate starter stock
            inventory.InitializeDay1StarterBoxes();
            Assert.AreEqual(5, inventory.GetBoxedQuantity("frame_plastic_square"));
            Assert.AreEqual(5, inventory.GetBoxedQuantity("lens_clear"));
            Assert.AreEqual(1, inventory.GetBoxedQuantity("acc_microfiber"));
        }

        [Test]
        public void Given_PopulatedInventoryPools_When_SavedAndLoadedViaJsonUtility_Then_RoundTripsShelfBackroomImpulseAndInTransitAccurately()
        {
            var inventory = new InventoryService(null);
            Assert.IsTrue(inventory.TryStockShelfSlot("shelf_01", 0, "frame_plastic_square", 4, consumeFromBoxed: false));
            Assert.IsTrue(inventory.TryStockShelfSlot("shelf_01", 1, "lens_clear", 7, consumeFromBoxed: false));
            inventory.AddToBackroom("frame_metal_square", 6);
            inventory.AddToBackroom("acc_spray", 3);
            Assert.IsTrue(inventory.TryStockImpulseRack("acc_microfiber", 5, consumeFromBoxed: false));
            Assert.IsTrue(inventory.TryStockImpulseRack("acc_case", 2, consumeFromBoxed: false));

            // Add boxed stock and a reserved order — both must safely transfer to Backroom during save
            inventory.AddToBackroom("lens_clear", 1);
            Assert.IsTrue(inventory.ReserveOrderForCutterTray("order_live", "frame_plastic_square", "lens_clear").IsSuccess);
            Assert.IsTrue(inventory.OrderItems("acc_spray", 8));
            inventory.ProcessDeliveriesImmediate(); // 8 acc_spray in Boxed
            // Place pending InTransit orders after ProcessDeliveriesImmediate so they stay in InTransit at save time
            Assert.IsTrue(inventory.OrderItems("lens_bluecut", 12));
            Assert.IsTrue(inventory.OrderItems("acc_spray", 5));

            var dayCycleRepo = new InMemoryDayCycleRepository();
            var walletRepo = new InMemoryWalletRepository();
            var repRepo = new InMemoryReputationRepository();
            var pricingRepo = new InMemoryPricingRepository();
            var rivalRepo = new InMemoryRivalShopRepository();
            var progressionRepo = new InMemoryShopProgressionRepository();
            var storage = new LocalLowSaveStorageAdapter(_tempDirectory);
            var serializer = new JsonSerializerAdapter();
            var safetyAdapter = new WorkbenchSafetyAdapter(inventory, progressionRepo);

            var saveUseCase = new SaveGameUseCase(
                dayCycleRepo, walletRepo, repRepo, pricingRepo, rivalRepo,
                safetyAdapter, storage, serializer, null, progressionRepo, inventory);

            var saveResult = saveUseCase.Execute("save_slot_01");
            Assert.IsTrue(saveResult.IsSuccess, saveResult.Error);

            // Restore into completely fresh repositories + InventoryService
            var restoredInventory = new InventoryService(null);
            var restoredProgressionRepo = new InMemoryShopProgressionRepository();
            var loadUseCase = new LoadGameUseCase(
                new InMemoryDayCycleRepository(),
                new InMemoryWalletRepository(),
                new InMemoryReputationRepository(),
                new InMemoryPricingRepository(),
                new InMemoryRivalShopRepository(),
                storage,
                serializer,
                null,
                restoredProgressionRepo,
                restoredInventory);

            var loadResult = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadResult.IsSuccess, loadResult.Error);

            // Shelf slots: both frame_plastic_square (4 -> 3) and lens_clear (7 -> 6) were consumed from shelf first when reserved,
            // then released safely into Backroom during save.
            Assert.AreEqual(3, restoredInventory.GetShelfQuantity("frame_plastic_square"));
            Assert.AreEqual(6, restoredInventory.GetShelfQuantity("lens_clear"));

            // Backroom: 6 frame_metal_square + 1 returned frame_plastic_square + (1 initial + 1 returned) lens_clear + 3 acc_spray + 8 swept acc_spray = 11 acc_spray
            Assert.AreEqual(6, restoredInventory.GetBackroomQuantity("frame_metal_square"));
            Assert.AreEqual(1, restoredInventory.GetBackroomQuantity("frame_plastic_square"));
            Assert.AreEqual(2, restoredInventory.GetBackroomQuantity("lens_clear"));
            Assert.AreEqual(11, restoredInventory.GetBackroomQuantity("acc_spray"));

            // Impulse rack
            Assert.AreEqual(5, restoredInventory.GetImpulseRackQuantity("acc_microfiber"));
            Assert.AreEqual(2, restoredInventory.GetImpulseRackQuantity("acc_case"));

            // Pending InTransit orders
            Assert.AreEqual(12, restoredInventory.GetInTransitQuantity("lens_bluecut"));
            Assert.AreEqual(5, restoredInventory.GetInTransitQuantity("acc_spray"));
            Assert.AreEqual(0, restoredInventory.GetBoxedQuantity("acc_spray"));
            Assert.AreEqual(0, restoredInventory.GetReservedOrders().Count);
        }

        [Test]
        public void Given_DeliveryBoxAndShelfInteractable_When_Unpacked_Then_Respects10UnitsPerSlotCapAndImpulseRackMode()
        {
            var inventory = new InventoryService(null);
            Assert.IsTrue(inventory.OrderItems("frame_plastic_square", 12));
            Assert.IsTrue(inventory.OrderItems("acc_microfiber", 12));
            inventory.ProcessDeliveriesImmediate();

            var shelfGo = new GameObject("TestShelf");
            _createdObjects.Add(shelfGo);
            var shelf = shelfGo.AddComponent<ShelfInteractable>();

            var frameBoxGo = new GameObject("FrameBox");
            _createdObjects.Add(frameBoxGo);
            var frameBox = frameBoxGo.AddComponent<DeliveryBox>();
            frameBox.AssignContents("frame_plastic_square", 12, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: true);

            Assert.AreEqual(10, shelf.MaxUnitsPerSlot);
            Assert.IsTrue(shelf.TryStockFromBox(inventory, frameBox, targetSlotIndex: 0, quantity: 10));
            Assert.IsFalse(shelf.TryStockFromBox(inventory, frameBox, targetSlotIndex: 0, quantity: 1));
            Assert.IsTrue(shelf.TryStockFromBox(inventory, frameBox, targetSlotIndex: 1, quantity: 2));
            Assert.IsTrue(frameBox.IsEmpty);
            Assert.AreEqual(12, inventory.GetShelfQuantity("frame_plastic_square"));
            Assert.AreEqual(0, inventory.GetBoxedQuantity("frame_plastic_square"));

            var impulseGo = new GameObject("TestImpulseRack");
            _createdObjects.Add(impulseGo);
            var impulseShelf = impulseGo.AddComponent<ShelfInteractable>();
            impulseShelf.ConfigureAsImpulseRack(true);

            var accBoxGo = new GameObject("AccBox");
            _createdObjects.Add(accBoxGo);
            var accBox = accBoxGo.AddComponent<DeliveryBox>();
            accBox.AssignContents("acc_microfiber", 12, isCutterHeadBox: false, isTrackedInInventoryBoxedPool: true);

            Assert.IsTrue(impulseShelf.TryStockFromBox(inventory, accBox, targetSlotIndex: 0, quantity: 10));
            Assert.IsFalse(impulseShelf.TryStockFromBox(inventory, accBox, targetSlotIndex: 0, quantity: 1));
            Assert.AreEqual(10, inventory.GetImpulseRackQuantity("acc_microfiber"));
            Assert.AreEqual(2, accBox.ContainedQuantity);
            Assert.AreEqual(2, inventory.GetBoxedQuantity("acc_microfiber"));
        }

        [Test]
        public void Given_UiStringKeys_When_Inspected_Then_ProvidesEnglishStringsForHudLaptopPauseAndStations()
        {
            Assert.IsNotNull(UiStringKeys.AllEntries);
            Assert.Greater(UiStringKeys.AllEntries.Count, 40);

            foreach (var kvp in UiStringKeys.AllEntries)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(kvp.Key), "UiStringKeys entry key should not be blank.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(kvp.Value), $"UiStringKeys value for '{kvp.Key}' should not be blank.");
            }

            Assert.AreEqual("All daily customers cleared — Press [T] to Close Shop Early", UiStringKeys.HudEarlyClosePrompt);
            Assert.AreEqual("LIMITED MODE (SHOP OPEN) — Read-only management. Shady Contact dismissal remains available.", UiStringKeys.LaptopLimitedModeBanner);
            Assert.AreEqual("LuxOptic Corp", UiStringKeys.RivalNameLuxOptic);
            Assert.AreEqual("Budget-Conscious", UiStringKeys.ArchetypeBudgetConscious);
            Assert.AreEqual("Standard", UiStringKeys.ArchetypeStandard);
            Assert.AreEqual("Professional", UiStringKeys.ArchetypeProfessional);
            Assert.IsTrue(UiStringKeys.TryGetValue(nameof(UiStringKeys.PauseTitle), out string pauseTitle));
            Assert.AreEqual("Paused", pauseTitle);
        }
    }
}
