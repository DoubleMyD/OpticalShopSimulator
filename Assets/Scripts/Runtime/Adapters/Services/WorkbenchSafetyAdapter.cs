using System;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.RepairWorkbench;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;
using DomainItemCategory = OpticalShop.Domain.Economy.ItemCategory;
using UnityEngine;

namespace OpticalShop.Adapters.Services
{
    /// <summary>
    /// Enforces the Master GDD Section 12 Workbench Safety Rule and Bedtime Box Sweep:
    /// 1) Ejects any items left in LensCutterStation / CustomerDeskStation slots or ReservedOrders back into backroom storage.
    /// 2) Unpacks any remaining floor DeliveryBox / boxed inventory units into unlimited backroom storage.
    /// Null-safe when scene stations or boxes are absent (e.g. headless unit/EditMode tests).
    /// </summary>
    public class WorkbenchSafetyAdapter : IWorkbenchSafetyService
    {
        private readonly IInventoryService _inventoryService;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly ICatalogProvider _catalogProvider;

        public WorkbenchSafetyAdapter() : this(null, null, null)
        {
        }

        public WorkbenchSafetyAdapter(
            IInventoryService inventoryService,
            IShopProgressionRepository progressionRepository,
            ICatalogProvider catalogProvider = null)
        {
            _inventoryService = inventoryService;
            _progressionRepository = progressionRepository;
            _catalogProvider = catalogProvider;
        }

        public WorkbenchSafetyResetResult EjectActiveSlotsToShelves()
        {
            int clearedLenses = 0;
            int clearedFrames = 0;
            var progression = _progressionRepository?.GetProgression();

            var cutterStations = UnityEngine.Object.FindObjectsByType<LensCutterStation>();
            if (cutterStations != null)
            {
                foreach (var cutter in cutterStations)
                {
                    if (cutter == null) continue;
                    var (ejectedFrames, ejectedLenses) = cutter.EjectAllLoadedItemsForSafety();

                    foreach (var frameId in ejectedFrames)
                    {
                        if (string.IsNullOrWhiteSpace(frameId)) continue;
                        clearedFrames++;
                        DepositToBackroom(frameId, 1, progression);
                    }

                    foreach (var lensId in ejectedLenses)
                    {
                        if (string.IsNullOrWhiteSpace(lensId)) continue;
                        clearedLenses++;
                        DepositToBackroom(lensId, 1, progression);
                    }
                }
            }

            var deskStations = UnityEngine.Object.FindObjectsByType<CustomerDeskStation>();
            if (deskStations != null)
            {
                foreach (var desk in deskStations)
                {
                    if (desk == null) continue;
                    var ejectedIds = desk.EjectBowlItemsForSafety();

                    foreach (var itemId in ejectedIds)
                    {
                        if (string.IsNullOrWhiteSpace(itemId)) continue;

                        if (IsLensItem(itemId))
                            clearedLenses++;
                        else if (IsFrameItem(itemId))
                            clearedFrames++;

                        DepositToBackroom(itemId, 1, progression);
                    }
                }
            }

            var repairStations = UnityEngine.Object.FindObjectsByType<RepairWorkbenchStation>();
            if (repairStations != null)
            {
                foreach (var bench in repairStations)
                {
                    if (bench != null)
                    {
                        bench.CancelActiveSessionForSafety();
                    }
                }
            }

            if (_inventoryService != null)
            {
                int released = _inventoryService.ReleaseAllReservedOrdersToStorage(out int reservedFrames, out int reservedLenses);
                if (released > 0)
                {
                    clearedFrames += reservedFrames;
                    clearedLenses += reservedLenses;
                }
            }

            if (progression != null && (clearedFrames > 0 || clearedLenses > 0))
            {
                _inventoryService?.CaptureToProgression(progression);
                _progressionRepository.SaveProgression(progression);
            }

            if (clearedFrames > 0 || clearedLenses > 0)
            {
                Debug.Log($"[WorkbenchSafety] Ejected {clearedFrames} frame(s) and {clearedLenses} lens(es) to backroom storage.");
            }

            return new WorkbenchSafetyResetResult(clearedLenses, clearedFrames);
        }

        public WorkbenchSafetyResetResult SweepBedtimeFloorBoxes()
        {
            int sweptBoxCount = 0;
            int sweptBoxUnits = 0;
            var progression = _progressionRepository?.GetProgression();

            var floorBoxes = UnityEngine.Object.FindObjectsByType<DeliveryBox>();
            bool hadPhysicalBoxes = floorBoxes != null && floorBoxes.Length > 0;
            if (floorBoxes != null)
            {
                foreach (var box in floorBoxes)
                {
                    if (box == null) continue;
                    sweptBoxCount++;

                    if (!box.IsTrackedInInventoryBoxedPool
                        && !string.IsNullOrWhiteSpace(box.ContainedItemId)
                        && box.ContainedQuantity > 0)
                    {
                        sweptBoxUnits += box.ContainedQuantity;
                        DepositToBackroom(box.ContainedItemId, box.ContainedQuantity, progression);
                    }

                    DestroySafely(box.gameObject);
                }
            }

            if (_inventoryService != null)
            {
                var boxedSweep = _inventoryService.SweepBoxedToBackroom();
                sweptBoxUnits += boxedSweep.SweptUnitCount;
                if (!hadPhysicalBoxes)
                    sweptBoxCount += boxedSweep.SweptBoxCount;
            }

            if (progression != null && (sweptBoxCount > 0 || sweptBoxUnits > 0))
            {
                _inventoryService?.CaptureToProgression(progression);
                _progressionRepository.SaveProgression(progression);
            }

            if (sweptBoxCount > 0 || sweptBoxUnits > 0)
            {
                Debug.Log($"[WorkbenchSafety] Bedtime sweep unpacked {sweptBoxCount} box(es) ({sweptBoxUnits} item unit(s)) into backroom storage.");
            }

            return new WorkbenchSafetyResetResult(0, 0, sweptBoxCount, sweptBoxUnits);
        }

        private void DepositToBackroom(string itemId, int quantity, ShopProgressionState progression)
        {
            if (_inventoryService != null)
                _inventoryService.AddToBackroom(itemId, quantity);
            else
                progression?.AddToBackroom(itemId, quantity);
        }

        private bool IsFrameItem(string itemId)
        {
            bool found = _catalogProvider != null
                ? _catalogProvider.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);
            if (found && item != null)
                return item.Category == DomainItemCategory.Frame;

            return itemId.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsLensItem(string itemId)
        {
            bool found = _catalogProvider != null
                ? _catalogProvider.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);
            if (found && item != null)
                return item.Category == DomainItemCategory.Lens;

            return itemId.IndexOf("lens", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void DestroySafely(GameObject obj)
        {
            if (obj == null) return;
            if (UnityEngine.Application.isPlaying)
                UnityEngine.Object.Destroy(obj);
            else
                UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
