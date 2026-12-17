using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Placement;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Tests.Placement
{
    public class GridSnapMathTests
    {
        #region Pure C# Repository & Persistence Doubles

        private sealed class InMemoryDayCycleRepo : IDayCycleRepository
        {
            private DayCycleAggregate _dayCycle;
            public InMemoryDayCycleRepo(DayCycleAggregate dayCycle = null) => _dayCycle = dayCycle ?? new DayCycleAggregate();
            public DayCycleAggregate GetDayCycle() => _dayCycle;
            public void SaveDayCycle(DayCycleAggregate dayCycle) => _dayCycle = dayCycle;
        }

        private sealed class InMemoryWalletRepo : IWalletRepository
        {
            private Wallet _wallet;
            public InMemoryWalletRepo(Wallet wallet = null) => _wallet = wallet ?? new Wallet();
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class InMemoryProgressionRepo : IShopProgressionRepository
        {
            private ShopProgressionState _state;
            public InMemoryProgressionRepo(ShopProgressionState state = null) => _state = state ?? new ShopProgressionState();
            public ShopProgressionState GetProgression() => _state;
            public void SaveProgression(ShopProgressionState state) => _state = state;
        }

        private sealed class InMemoryRepRepo : IReputationRepository
        {
            private ReputationEngine _rep = new ReputationEngine();
            public ReputationEngine GetReputationEngine() => _rep;
            public void SaveReputationEngine(ReputationEngine engine) => _rep = engine;
        }

        private sealed class InMemoryPricingRepo : IPricingRepository
        {
            private PricingMatrix _matrix = new PricingMatrix();
            public PricingMatrix GetPricingMatrix() => _matrix;
            public void SavePricingMatrix(PricingMatrix matrix) => _matrix = matrix;
        }

        private sealed class InMemoryRivalRepo : IRivalShopRepository
        {
            private RivalShop _rival = new RivalShop();
            public RivalShop GetRivalShop() => _rival;
            public void SaveRivalShop(RivalShop rivalShop) => _rival = rivalShop;
        }

        private sealed class InMemoryStorage : ISaveStoragePort
        {
            private readonly Dictionary<string, string> _slots = new Dictionary<string, string>();
            public void SaveAtomic(string slotKey, string payload) => _slots[slotKey] = payload;
            public string Load(string slotKey) => _slots[slotKey];
            public bool Exists(string slotKey) => _slots.ContainsKey(slotKey);
            public bool BackupExists(string slotKey) => false;
            public string LoadBackup(string slotKey) => null;
            public void Delete(string slotKey) => _slots.Remove(slotKey);
            public IReadOnlyList<SaveSlotMetadata> GetAvailableSlots() => Array.Empty<SaveSlotMetadata>();
        }

        private sealed class DeepCloneSerializer : IJsonSerializerPort
        {
            private int _seq;
            private readonly Dictionary<string, GameStateSaveData> _store = new Dictionary<string, GameStateSaveData>();

            public string Serialize<T>(T obj)
            {
                if (obj is GameStateSaveData save)
                {
                    string token = $"mem_save_{++_seq}";
                    _store[token] = save;
                    return token;
                }
                throw new NotSupportedException();
            }

            public T Deserialize<T>(string json)
            {
                if (typeof(T) == typeof(GameStateSaveData) && _store.TryGetValue(json, out var save))
                    return (T)(object)save;
                return default;
            }
        }

        private sealed class NoOpWorkbenchSafety : IWorkbenchSafetyService
        {
            public WorkbenchSafetyResetResult EjectActiveSlotsToShelves() => new WorkbenchSafetyResetResult(0, 0);
            public WorkbenchSafetyResetResult SweepBedtimeFloorBoxes() => new WorkbenchSafetyResetResult(0, 0);
        }

        #endregion

        [Test]
        public void Given_WorldPosition_When_Snapped_Then_AlignsTo0_5mGridAnd90DegreeSteps()
        {
            var (sx1, sz1, gx1, gz1) = GridPlacementMath.SnapFloorPosition(1.24f, -3.76f);
            Assert.AreEqual(1.0f, sx1, 0.0001f);
            Assert.AreEqual(-4.0f, sz1, 0.0001f);
            Assert.AreEqual(2, gx1);
            Assert.AreEqual(-8, gz1);

            var (sx2, sz2, gx2, gz2) = GridPlacementMath.SnapFloorPosition(1.25f, -3.74f);
            Assert.AreEqual(1.5f, sx2, 0.0001f);
            Assert.AreEqual(-3.5f, sz2, 0.0001f);
            Assert.AreEqual(3, gx2);
            Assert.AreEqual(-7, gz2);

            Assert.AreEqual(1.5f, GridPlacementMath.SnapWallHeight(1.38f), 0.0001f);

            int yaw = 0;
            yaw = GridPlacementMath.RotateYaw90(yaw);
            Assert.AreEqual(90, yaw);
            yaw = GridPlacementMath.RotateYaw90(yaw);
            Assert.AreEqual(180, yaw);
            yaw = GridPlacementMath.RotateYaw90(yaw);
            Assert.AreEqual(270, yaw);
            yaw = GridPlacementMath.RotateYaw90(yaw);
            Assert.AreEqual(0, yaw);

            Assert.AreEqual(270, GridPlacementMath.NormalizeYaw90(-90f));
            Assert.AreEqual(90, GridPlacementMath.NormalizeYaw90(450f));
            Assert.AreEqual(180, GridPlacementMath.NormalizeYaw90(160f));
        }

        [Test]
        public void Given_PlacedFootprints_When_AabbOverlapChecked_Then_DetectsOverlapAndRespects90DegreeRotation()
        {
            // Shelf footprint is 1.0m x 0.5m (2 x 1 cells) at 0 degrees
            var shelf0 = GridAabb2D.FromGridPlacement(0.0f, 0.0f, GridFootprint.ShelfUnit, yawDegrees: 0);
            Assert.AreEqual(-0.5f, shelf0.MinX, 0.0001f);
            Assert.AreEqual(0.5f, shelf0.MaxX, 0.0001f);
            Assert.AreEqual(-0.25f, shelf0.MinZ, 0.0001f);
            Assert.AreEqual(0.25f, shelf0.MaxZ, 0.0001f);

            // Adjacent non-overlapping shelf at Z = 0.5m
            var shelfAdjacent = GridAabb2D.FromGridPlacement(0.0f, 0.5f, GridFootprint.ShelfUnit, yawDegrees: 0);
            Assert.IsFalse(shelf0.Overlaps(shelfAdjacent));

            // Rotated 90 degrees at X = 0.5m, Z = 0.0m -> footprint becomes 0.5m x 1.0m (MinX=0.25, MaxX=0.75) -> overlaps shelf0
            var shelfRotatedOverlap = GridAabb2D.FromGridPlacement(0.5f, 0.0f, GridFootprint.ShelfUnit, yawDegrees: 90);
            Assert.IsTrue(shelf0.Overlaps(shelfRotatedOverlap));

            // Rotated 90 degrees at X = 1.0m, Z = 0.0m -> MinX=0.75 > 0.5 -> does NOT overlap
            var shelfRotatedClear = GridAabb2D.FromGridPlacement(1.0f, 0.0f, GridFootprint.ShelfUnit, yawDegrees: 90);
            Assert.IsFalse(shelf0.Overlaps(shelfRotatedClear));
        }

        [Test]
        public void Given_FixedShopStationsOrSeatingExpansions_When_PlacementPolicyEvaluated_Then_RejectsFixedAnchorsAndRoutesSeatingToPredefinedSlots()
        {
            string[] fixedAnchors =
            {
                "front_desk",
                "checkout_counter",
                "DeskStation",
                "ExamChairStation",
                "lens_cutter",
                "RepairWorkbenchStation",
                "Laptop",
                "(Prb)PC",
                "OfficeBed"
            };

            foreach (string anchor in fixedAnchors)
            {
                Assert.IsTrue(FurniturePlacementPolicy.IsFixedAnchor(anchor), $"Expected '{anchor}' to be protected as a fixed anchor.");
                Assert.IsFalse(FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(anchor, out var kind));
                Assert.AreEqual(FurniturePlacementKind.FixedAnchor, kind);
            }

            Assert.IsFalse(FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(ShopUpgradeCatalog.SeatingLoungeId, out var loungeKind));
            Assert.AreEqual(FurniturePlacementKind.PredefinedSeatingAnchor, loungeKind);
            Assert.IsTrue(FurniturePlacementPolicy.TryGetPredefinedSeatingAnchorSlot(ShopUpgradeCatalog.SeatingLoungeId, out var loungeSlot));
            Assert.AreEqual(2, loungeSlot.AddedSeats);

            Assert.IsFalse(FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(ShopUpgradeCatalog.SeatingLuxurySofaId, out var sofaKind));
            Assert.AreEqual(FurniturePlacementKind.PredefinedSeatingAnchor, sofaKind);
            Assert.IsTrue(FurniturePlacementPolicy.TryGetPredefinedSeatingAnchorSlot(ShopUpgradeCatalog.SeatingLuxurySofaId, out var sofaSlot));
            Assert.AreEqual(2, sofaSlot.AddedSeats);

            Assert.IsTrue(FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(ShopUpgradeCatalog.ExtraShelfId, out var shelfKind));
            Assert.AreEqual(FurniturePlacementKind.MovableShelf, shelfKind);
            Assert.AreEqual(GridFootprint.ShelfUnit, FurniturePlacementPolicy.GetFootprint(ShopUpgradeCatalog.ExtraShelfId));

            string[] fixtures =
            {
                ShopUpgradeCatalog.FixtureMagazineRackId,
                ShopUpgradeCatalog.FixturePottedPlantId,
                ShopUpgradeCatalog.FixtureFramedPosterId,
                ShopUpgradeCatalog.FixtureRugId,
                ShopUpgradeCatalog.FixtureMannequinHeadId,
                ShopUpgradeCatalog.FixtureNeonSignId
            };

            foreach (string fixtureId in fixtures)
            {
                Assert.IsTrue(FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(fixtureId, out var fixtureKind));
                Assert.AreEqual(FurniturePlacementKind.DecorativeFixture, fixtureKind);
            }
        }

        [Test]
        public void Given_PlaceFurnitureUseCase_When_NightVsOpenPhaseAndFundsAndShelfCapChecked_Then_EnforcesRulesWithoutInvalidCharges()
        {
            var dayCycle = new DayCycleAggregate(); // Morning
            var wallet = new Wallet(700.00m);
            var progression = new ShopProgressionState();
            var useCase = new PlaceFurnitureUseCase(
                new InMemoryDayCycleRepo(dayCycle),
                new InMemoryWalletRepo(wallet),
                new InMemoryProgressionRepo(progression));

            // 1. Morning / Open rejected with zero debit
            var morningAttempt = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                WorldX = 0.2f,
                WorldZ = -4.1f
            });
            Assert.IsTrue(morningAttempt.IsFailure);
            Assert.AreEqual(UiStringKeys.PlacementNightOnly, morningAttempt.Error);
            Assert.AreEqual(700.00m, wallet.Balance);

            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            var openAttempt = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                WorldX = 0.2f,
                WorldZ = -4.1f
            });
            Assert.IsTrue(openAttempt.IsFailure);
            Assert.AreEqual(UiStringKeys.PlacementNightOnly, openAttempt.Error);
            Assert.AreEqual(700.00m, wallet.Balance);

            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);

            // 2. NavMesh rejection causes zero debit and zero placement
            var navBlocked = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                WorldX = 0.2f,
                WorldZ = -4.1f,
                IsNavigationValid = false
            });
            Assert.IsTrue(navBlocked.IsFailure);
            Assert.AreEqual(UiStringKeys.PlacementBlockedNavigation, navBlocked.Error);
            Assert.AreEqual(700.00m, wallet.Balance);
            Assert.AreEqual(0, progression.PlacedFurnitureLayout.Count);

            // 3. Place up to 4 extra shelves (base 2 -> max 6) at $120 each
            for (int i = 0; i < 4; i++)
            {
                var ok = useCase.Execute(new PlaceFurnitureRequest
                {
                    FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                    WorldX = i * 2.0f + 0.1f,
                    WorldZ = -4.0f,
                    YawDegrees = i * 90f
                });
                Assert.IsTrue(ok.IsSuccess, ok.Error);
                Assert.AreEqual(120.00m, ok.Value.ChargedAmount);
            }

            Assert.AreEqual(6, progression.TotalShelfUnits);
            Assert.IsFalse(progression.CanPurchaseExtraShelf);
            Assert.AreEqual(220.00m, wallet.Balance); // 700 - 480

            // 4. 5th extra shelf exceeds 6-shelf cap -> rejected with zero charge
            var overCap = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                WorldX = 10.0f,
                WorldZ = -4.0f
            });
            Assert.IsTrue(overCap.IsFailure);
            Assert.AreEqual(UiStringKeys.PlacementShelfCapReached, overCap.Error);
            Assert.AreEqual(220.00m, wallet.Balance);

            // 5. Overlap with existing placed shelf rejected with zero charge
            var overlap = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.FixturePottedPlantId,
                WorldX = 0.0f,
                WorldZ = -4.0f
            });
            Assert.IsTrue(overlap.IsFailure);
            Assert.AreEqual(UiStringKeys.PlacementBlockedByObstacle, overlap.Error);
            Assert.AreEqual(220.00m, wallet.Balance);

            // 6. Relocate existing shelf without double-charging
            string firstShelfInstanceId = progression.PlacedFurnitureLayout[0].InstanceId;
            var relocate = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                InstanceId = firstShelfInstanceId,
                WorldX = -2.1f,
                WorldZ = -5.8f,
                YawDegrees = 90f,
                ChargeCost = false
            });
            Assert.IsTrue(relocate.IsSuccess, relocate.Error);
            Assert.AreEqual(0m, relocate.Value.ChargedAmount);
            Assert.AreEqual(220.00m, wallet.Balance);
            Assert.AreEqual(-4, relocate.Value.Record.GridX);
            Assert.AreEqual(-12, relocate.Value.Record.GridZ);
            Assert.AreEqual(90, relocate.Value.Record.RotationDegrees);

            // 7. Decorative fixture debit ($150 Neon Sign) and insufficient funds guard
            var neon = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.FixtureNeonSignId,
                WorldX = 4.0f,
                WorldZ = -8.0f
            });
            Assert.IsTrue(neon.IsSuccess, neon.Error);
            Assert.AreEqual(70.00m, wallet.Balance);

            var tooExpensive = useCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.FixtureMannequinHeadId, // $90 > $70
                WorldX = 6.0f,
                WorldZ = -8.0f
            });
            Assert.IsTrue(tooExpensive.IsFailure);
            Assert.AreEqual(70.00m, wallet.Balance);
        }

        [Test]
        public void Given_PlacedFurnitureRecords_When_SavedAndLoadedViaSchemaV1_Then_RoundTripsGridCoordinatesAndRotation()
        {
            var dayCycleRepo = new InMemoryDayCycleRepo(new DayCycleAggregate());
            Assert.IsTrue(dayCycleRepo.GetDayCycle().TransitionToOpen().IsSuccess);
            Assert.IsTrue(dayCycleRepo.GetDayCycle().TransitionToNight().IsSuccess);
            var walletRepo = new InMemoryWalletRepo(new Wallet(300.00m));
            var progressionRepo = new InMemoryProgressionRepo();
            var storage = new InMemoryStorage();
            var serializer = new DeepCloneSerializer();

            var placeUseCase = new PlaceFurnitureUseCase(dayCycleRepo, walletRepo, progressionRepo);
            var placed = placeUseCase.Execute(new PlaceFurnitureRequest
            {
                FurnitureId = ShopUpgradeCatalog.ExtraShelfId,
                WorldX = 1.12f,
                WorldY = 0.17f,
                WorldZ = -5.38f,
                YawDegrees = 270f
            });
            Assert.IsTrue(placed.IsSuccess, placed.Error);

            var saveUseCase = new SaveGameUseCase(
                dayCycleRepo,
                walletRepo,
                new InMemoryRepRepo(),
                new InMemoryPricingRepo(),
                new InMemoryRivalRepo(),
                new NoOpWorkbenchSafety(),
                storage,
                serializer,
                null,
                progressionRepo);

            var saveResult = saveUseCase.Execute("save_slot_01");
            Assert.IsTrue(saveResult.IsSuccess, saveResult.Error);

            var freshProgressionRepo = new InMemoryProgressionRepo();
            var freshWalletRepo = new InMemoryWalletRepo();
            var loadUseCase = new LoadGameUseCase(
                new InMemoryDayCycleRepo(),
                freshWalletRepo,
                new InMemoryRepRepo(),
                new InMemoryPricingRepo(),
                new InMemoryRivalRepo(),
                storage,
                serializer,
                null,
                freshProgressionRepo);

            var loadResult = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadResult.IsSuccess, loadResult.Error);

            var loadedProgression = freshProgressionRepo.GetProgression();
            Assert.AreEqual(3, loadedProgression.TotalShelfUnits);
            Assert.AreEqual(1, loadedProgression.PlacedFurnitureLayout.Count);
            var rec = loadedProgression.PlacedFurnitureLayout[0];
            Assert.AreEqual(ShopUpgradeCatalog.ExtraShelfId, rec.FurnitureId);
            Assert.AreEqual(2, rec.GridX);
            Assert.AreEqual(-11, rec.GridZ);
            Assert.AreEqual(270, rec.RotationDegrees);
            Assert.AreEqual(1.0f, rec.PosX, 0.0001f);
            Assert.AreEqual(0.17f, rec.PosY, 0.0001f);
            Assert.AreEqual(-5.5f, rec.PosZ, 0.0001f);
            Assert.AreEqual(180.00m, freshWalletRepo.GetWallet().Balance);
        }
    }
}
