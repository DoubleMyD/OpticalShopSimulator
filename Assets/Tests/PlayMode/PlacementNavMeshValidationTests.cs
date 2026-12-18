using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Economy.Data;
using Blocks.Gameplay.Placement.GridPlacement;
using Blocks.Gameplay.Stations.Placement;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Placement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OpticalShop.PlayMode.Tests
{
    public class PlacementNavMeshValidationTests
    {
        private const string OpticalShopScenePath = "Assets/Scenes/OpticalShop.unity";

        private string _tempSaveDirectory;
        private readonly List<UnityEngine.Object> _createdAssets = new List<UnityEngine.Object>();
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _tempSaveDirectory = Path.Combine(
                Path.GetTempPath(),
                "OpticalShopPlacementPlayMode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDirectory);

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            for (int i = 0; i < _createdAssets.Count; i++)
            {
                if (_createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdAssets[i]);
                }
            }
            _createdAssets.Clear();

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }

            if (!string.IsNullOrEmpty(_tempSaveDirectory) && Directory.Exists(_tempSaveDirectory))
            {
                try
                {
                    Directory.Delete(_tempSaveDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort temp cleanup
                }
            }
        }

        private static IEnumerator LoadOpticalShopSceneAsync()
        {
#if UNITY_EDITOR
            var parameters = new LoadSceneParameters(LoadSceneMode.Single);
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(OpticalShopScenePath, parameters);
            Assert.IsNotNull(op, "EditorSceneManager.LoadSceneAsyncInPlayMode returned null.");
            while (!op.isDone)
            {
                yield return null;
            }
            yield return null;
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(OpticalShopScenePath), LoadSceneMode.Single);
            yield return null;
#endif
        }

        private SFurnitureItemDefinition CreateTestFurnitureDefinition(
            string itemId,
            string displayName,
            float cost,
            Vector3 footprintSize)
        {
            var ghostTemplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ghostTemplate.name = $"TestGhostTemplate_{itemId}";
            ghostTemplate.transform.position = new Vector3(0f, -500f, 0f);
            ghostTemplate.transform.localScale = footprintSize;
            var ghostCol = ghostTemplate.GetComponent<BoxCollider>();
            ghostCol.isTrigger = true;
            var ghost = ghostTemplate.AddComponent<FurnitureGhost>();
            ghost.obstacleMask = 1 << 0; // Default layer obstacles
            ghost.targetRenderers = ghostTemplate.GetComponentsInChildren<MeshRenderer>();
            _createdObjects.Add(ghostTemplate);

            var placedTemplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            placedTemplate.name = $"TestPlacedTemplate_{itemId}";
            placedTemplate.transform.position = new Vector3(0f, -600f, 0f);
            placedTemplate.transform.localScale = footprintSize;
            _createdObjects.Add(placedTemplate);

            var def = ScriptableObject.CreateInstance<SFurnitureItemDefinition>();
            def.itemId = itemId;
            def.displayName = displayName;
            def.baseCost = cost;
            def.placementConstraint = PlacementConstraint.FloorOnly;
            def.ghostPrefab = ghostTemplate;
            def.placedPrefab = placedTemplate;
            _createdAssets.Add(def);
            return def;
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_InteractionAndPlacementRangesInspected_Then_AllEnforceCanonical2_5mRangeAnd0_5mGrid()
        {
            yield return LoadOpticalShopSceneAsync();

            var player = GameObject.Find("/CPlayerCapsule");
            Assert.IsNotNull(player, "/CPlayerCapsule must exist in OpticalShop.unity.");

            var interaction = player.GetComponent<InteractionAddon>();
            Assert.IsNotNull(interaction);
            Assert.AreEqual(2.5f, interaction.RaycastDistance, 0.001f);

            var uiInteractor = player.GetComponent<UIWorldSpaceCrosshairInteractor>();
            Assert.IsNotNull(uiInteractor);
            Assert.AreEqual(2.5f, uiInteractor.interactionDistance, 0.001f);

            var placement = player.GetComponent<FurniturePlacementAddon>();
            Assert.IsNotNull(placement);
            Assert.AreEqual(2.5f, placement.MaxPlacementDistance, 0.001f);
            Assert.AreEqual(0.5f, placement.GridSize, 0.001f);

            var slotTargeters = UnityEngine.Object.FindObjectsByType<RaycastSlotTargeter>(FindObjectsInactive.Include);
            Assert.GreaterOrEqual(slotTargeters.Length, 2);
            for (int i = 0; i < slotTargeters.Length; i++)
            {
                Assert.AreEqual(2.5f, slotTargeters[i].MaxRaycastDistance, 0.001f, $"RaycastSlotTargeter '{slotTargeters[i].name}' must use 2.5m range.");
            }

            var shelf = GameObject.Find("/Environment/Shelves/(Prb)Desk1 Shelf");
            Assert.IsNotNull(shelf);
            var shelfObstacle = shelf.GetComponentInChildren<NavMeshObstacle>(true);
            Assert.IsNotNull(shelfObstacle, "Starter shelf prefab must include a NavMeshObstacle.");
            Assert.IsTrue(shelfObstacle.carving, "Shelf NavMeshObstacle must have carving enabled.");

            Assert.IsNotNull(placement.NavMeshValidator);
            Assert.IsTrue(
                placement.NavMeshValidator.ValidateCurrentNavMeshReachability(out string blocked),
                $"Baseline OpticalShop.unity NavMesh must connect entrance to all customer destinations (blocked: {blocked}).");
        }

        [UnityTest]
        public IEnumerator Given_ObstacleBlockingExamChairCorridor_When_PlacementValidated_Then_RejectedWithoutCharge()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);

            var player = GameObject.Find("/CPlayerCapsule");
            var placement = player.GetComponent<FurniturePlacementAddon>();
            Assert.IsNotNull(placement);

            var wallet = gcr.WalletRepository.GetWallet();
            var progression = gcr.ShopProgressionRepository.GetProgression();
            decimal initialBalance = wallet.Balance;

            // Case A: Candidate directly overlapping the Exam Chair approach destination
            var shelfDef = CreateTestFurnitureDefinition(
                ShopUpgradeCatalog.ExtraShelfId,
                "Extra Display Shelf",
                120f,
                new Vector3(1.0f, 1.0f, 0.5f));

            Assert.IsTrue(placement.StartPlacement(shelfDef));
            Vector3 examApproachPos = placement.NavMeshValidator.ExamChair.position;
            bool validDirect = placement.SetGhostPreviewPose(new Vector3(examApproachPos.x, 0.17f, examApproachPos.z), 0f);
            Assert.IsFalse(validDirect, "Placement covering Exam Chair approach must be marked invalid.");
            Assert.IsFalse(placement.IsCurrentPlacementValid);

            bool confirmDirect = placement.TryConfirmPlacement(out GameObject placedDirect);
            Assert.IsFalse(confirmDirect);
            Assert.IsNull(placedDirect);
            Assert.AreEqual(UiStringKeys.PlacementBlockedNavigation, placement.LastFeedbackMessage);
            Assert.AreEqual(initialBalance, wallet.Balance, "Rejected placement must not charge the wallet.");
            Assert.AreEqual(0, progression.PlacedFurnitureLayout.Count);
            placement.CancelPlacement();

            // Case B: Wide barrier spanning across the showroom cutting off the Exam Chair corridor (without touching the destination marker)
            var wideBarrierDef = CreateTestFurnitureDefinition(
                ShopUpgradeCatalog.FixtureNeonSignId,
                "Corridor Barrier Test Fixture",
                150f,
                new Vector3(18.0f, 1.0f, 0.5f));

            Assert.IsTrue(placement.StartPlacement(wideBarrierDef));
            bool validCorridor = placement.SetGhostPreviewPose(new Vector3(0.0f, 0.17f, -6.5f), 0f);
            Assert.IsFalse(validCorridor, "Placement severing the corridor from entrance to Exam Chair/Counter must be marked invalid.");
            Assert.IsFalse(placement.IsCurrentPlacementValid);

            bool confirmCorridor = placement.TryConfirmPlacement(out GameObject placedBarrier);
            Assert.IsFalse(confirmCorridor);
            Assert.IsNull(placedBarrier);
            Assert.AreEqual(UiStringKeys.PlacementBlockedNavigation, placement.LastFeedbackMessage);
            Assert.AreEqual(initialBalance, wallet.Balance);
            Assert.AreEqual(0, progression.PlacedFurnitureLayout.Count);
        }

        [UnityTest]
        public IEnumerator Given_ValidOpenCell_When_PlacementConfirmed_Then_DebitsWalletAndPersistsLayout()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            var isolatedStorage = new LocalLowSaveStorageAdapter(_tempSaveDirectory);
            gcr.ConfigureSaveStorage(isolatedStorage);

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsTrue(gcr.DayCycleRepository.GetDayCycle().TransitionToNight().IsSuccess);

            var player = GameObject.Find("/CPlayerCapsule");
            var placement = player.GetComponent<FurniturePlacementAddon>();
            Assert.IsNotNull(placement);

            var shelfDef = CreateTestFurnitureDefinition(
                ShopUpgradeCatalog.ExtraShelfId,
                "Extra Display Shelf",
                120f,
                new Vector3(1.0f, 1.0f, 0.5f));

            Assert.IsTrue(placement.StartPlacement(shelfDef));

            // Rotate once (0 -> 90 degrees) and place on open showroom cell (0.18, 0.17, -4.82) -> snaps to (0.0, 0.17, -5.0)
            placement.RotateFurniture();
            Assert.AreEqual(90, placement.CurrentYRotationDegrees);

            bool previewValid = placement.SetGhostPreviewPose(new Vector3(0.18f, 0.17f, -4.82f), placement.CurrentYRotationDegrees);
            Assert.IsTrue(previewValid, $"Open showroom placement should be valid (reason: {placement.LastFeedbackMessage}).");
            Assert.IsTrue(placement.IsCurrentPlacementValid);

            bool confirmed = placement.TryConfirmPlacement(out GameObject placedObj);
            Assert.IsTrue(confirmed, placement.LastFeedbackMessage);
            Assert.IsNotNull(placedObj);
            _createdObjects.Add(placedObj);

            Assert.AreEqual(0.0f, placedObj.transform.position.x, 0.001f);
            Assert.AreEqual(0.17f, placedObj.transform.position.y, 0.001f);
            Assert.AreEqual(-5.0f, placedObj.transform.position.z, 0.001f);
            Assert.AreEqual(90f, Mathf.DeltaAngle(0f, placedObj.transform.eulerAngles.y), 0.1f);

            var obstacle = placedObj.GetComponentInChildren<NavMeshObstacle>(true);
            Assert.IsNotNull(obstacle, "Placed furniture must carry a NavMeshObstacle.");
            Assert.IsTrue(obstacle.carving, "Placed furniture NavMeshObstacle must carve.");

            // Allow NavMesh carving to update and verify all customer destinations remain reachable
            yield return null;
            yield return null;
            Assert.IsTrue(
                placement.NavMeshValidator.ValidateCurrentNavMeshReachability(out string blockedAfterPlace),
                $"All customer destinations must remain reachable after valid placement (blocked: {blockedAfterPlace}).");

            var wallet = gcr.WalletRepository.GetWallet();
            var progression = gcr.ShopProgressionRepository.GetProgression();
            Assert.AreEqual(130.00m, wallet.Balance, "Confirming $120 shelf must debit $250 -> $130.");
            Assert.AreEqual(3, progression.TotalShelfUnits);
            Assert.AreEqual(1, progression.PlacedFurnitureLayout.Count);

            var savedRecord = progression.PlacedFurnitureLayout[0];
            Assert.AreEqual(ShopUpgradeCatalog.ExtraShelfId, savedRecord.FurnitureId);
            Assert.AreEqual(0, savedRecord.GridX);
            Assert.AreEqual(-10, savedRecord.GridZ);
            Assert.AreEqual(90, savedRecord.RotationDegrees);

            // Save atomically and verify reload restores PlacedFurnitureLayout + Wallet + ShelfUnits
            var saveRes = gcr.SaveGameUseCase.Execute("save_slot_01");
            Assert.IsTrue(saveRes.IsSuccess, saveRes.Error);

            var freshWalletRepo = new InMemoryWalletRepository();
            var freshProgressionRepo = new InMemoryShopProgressionRepository();
            var loadUseCase = new LoadGameUseCase(
                new InMemoryDayCycleRepository(),
                freshWalletRepo,
                new InMemoryReputationRepository(),
                new InMemoryPricingRepository(),
                new InMemoryRivalShopRepository(),
                isolatedStorage,
                new JsonSerializerAdapter(),
                null,
                freshProgressionRepo);

            var loadRes = loadUseCase.Execute("save_slot_01");
            Assert.IsTrue(loadRes.IsSuccess, loadRes.Error);

            Assert.AreEqual(130.00m, freshWalletRepo.GetWallet().Balance);
            var loadedProgression = freshProgressionRepo.GetProgression();
            Assert.AreEqual(3, loadedProgression.TotalShelfUnits);
            Assert.AreEqual(1, loadedProgression.PlacedFurnitureLayout.Count);
            Assert.AreEqual(0, loadedProgression.PlacedFurnitureLayout[0].GridX);
            Assert.AreEqual(-10, loadedProgression.PlacedFurnitureLayout[0].GridZ);
            Assert.AreEqual(90, loadedProgression.PlacedFurnitureLayout[0].RotationDegrees);
        }

        [UnityTest]
        public IEnumerator Given_FixedAnchorOrOpenPhase_When_PlacementAttemptedInOpticalShopScene_Then_RejectedWithEnglishUiStringKeyAndNoCharge()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);
            var player = GameObject.Find("/CPlayerCapsule");
            var placement = player.GetComponent<FurniturePlacementAddon>();
            var wallet = gcr.WalletRepository.GetWallet();
            decimal initialBalance = wallet.Balance;

            var shelfDef = CreateTestFurnitureDefinition(
                ShopUpgradeCatalog.ExtraShelfId,
                "Extra Display Shelf",
                120f,
                new Vector3(1.0f, 1.0f, 0.5f));

            // Morning rejected
            Assert.IsFalse(placement.StartPlacement(shelfDef));
            Assert.AreEqual(UiStringKeys.PlacementNightOnly, placement.LastFeedbackMessage);

            // Open rejected
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            Assert.IsFalse(placement.StartPlacement(shelfDef));
            Assert.AreEqual(UiStringKeys.PlacementNightOnly, placement.LastFeedbackMessage);

            // Fixed anchors in OpticalShop.unity cannot be moved
            string[] fixedSceneObjects =
            {
                "/DeskStation",
                "/SnellenTestStation",
                "/LensCutterStation",
                "/RepairWorkbenchStation",
                "/PcDesk/(Prb)PC",
                "/OfficeBed"
            };

            foreach (string path in fixedSceneObjects)
            {
                var go = GameObject.Find(path);
                Assert.IsNotNull(go, $"Expected fixed anchor '{path}' in OpticalShop.unity.");
                Assert.IsFalse(FurniturePlacementAddon.CanMoveTargetObject(go, out string reason));
                Assert.AreEqual(UiStringKeys.PlacementFixedAnchorError, reason);
            }

            Assert.AreEqual(initialBalance, wallet.Balance);
        }
    }
}
