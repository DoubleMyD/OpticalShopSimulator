using System;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.LensCutter;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;
using DomainItemCategory = OpticalShop.Domain.Economy.ItemCategory;
using UnityEngine;

namespace OpticalShop.Adapters.Services
{
    /// <summary>
    /// Enforces the Master GDD Section 12 Workbench Safety Rule and Bedtime Box Sweep:
    /// 1) Ejects any items left in LensCutterStation / CustomerDeskStation slots back into backroom storage.
    /// 2) Unpacks any remaining floor DeliveryBox / boxed inventory units into unlimited backroom storage.
    /// Null-safe when scene stations or boxes are absent (e.g. headless unit/EditMode tests).
    /// </summary>
    public class WorkbenchSafetyAdapter : IWorkbenchSafetyService
    {
        private readonly InventoryService _inventoryService;
        private readonly IShopProgressionRepository _progressionRepository;

        public WorkbenchSafetyAdapter() : this(null, null)
        {
        }

        public WorkbenchSafetyAdapter(
            InventoryService inventoryService,
            IShopProgressionRepository progressionRepository)
        {
            _inventoryService = inventoryService;
            _progressionRepository = progressionRepository;
        }

        public WorkbenchSafetyResetResult EjectActiveSlotsToShelves()
        {
            int clearedLenses = 0;
            int clearedFrames = 0;
            var progression = _progressionRepository?.GetProgression();

            var cutterStations = UnityEngine.Object.FindObjectsByType<LensCutterStation>(FindObjectsSortMode.None);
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
                        progression?.AddToBackroom(frameId, 1);
                    }

                    foreach (var lensId in ejectedLenses)
                    {
                        if (string.IsNullOrWhiteSpace(lensId)) continue;
                        clearedLenses++;
                        progression?.AddToBackroom(lensId, 1);
                    }
                }
            }

            var deskStations = UnityEngine.Object.FindObjectsByType<CustomerDeskStation>(FindObjectsSortMode.None);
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

                        progression?.AddToBackroom(itemId, 1);
                    }
                }
            }

            if (progression != null && (clearedFrames > 0 || clearedLenses > 0))
            {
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

            var floorBoxes = UnityEngine.Object.FindObjectsByType<DeliveryBox>(FindObjectsSortMode.None);
            if (floorBoxes != null)
            {
                foreach (var box in floorBoxes)
                {
                    if (box == null) continue;
                    sweptBoxCount++;

                    if (!string.IsNullOrWhiteSpace(box.ContainedItemId) && box.ContainedQuantity > 0)
                    {
                        sweptBoxUnits += box.ContainedQuantity;
                        progression?.AddToBackroom(box.ContainedItemId, box.ContainedQuantity);
                    }

                    DestroySafely(box.gameObject);
                }
            }

            if (_inventoryService != null)
            {
                var boxedStacks = _inventoryService.DrainBoxedItems();
                bool hadPhysicalBoxes = floorBoxes != null && floorBoxes.Length > 0;

                foreach (var stack in boxedStacks)
                {
                    if (string.IsNullOrWhiteSpace(stack.ItemId) || stack.Quantity <= 0)
                        continue;

                    sweptBoxUnits += stack.Quantity;
                    progression?.AddToBackroom(stack.ItemId, stack.Quantity);

                    if (!hadPhysicalBoxes)
                        sweptBoxCount++;
                }
            }

            if (progression != null && (sweptBoxCount > 0 || sweptBoxUnits > 0))
            {
                _progressionRepository.SaveProgression(progression);
            }

            if (sweptBoxCount > 0 || sweptBoxUnits > 0)
            {
                Debug.Log($"[WorkbenchSafety] Bedtime sweep unpacked {sweptBoxCount} box(es) ({sweptBoxUnits} item unit(s)) into backroom storage.");
            }

            return new WorkbenchSafetyResetResult(0, 0, sweptBoxCount, sweptBoxUnits);
        }

        private static bool IsFrameItem(string itemId)
        {
            if (CatalogRegistry.TryGetItem(itemId, out var item))
                return item.Category == DomainItemCategory.Frame;

            return itemId.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsLensItem(string itemId)
        {
            if (CatalogRegistry.TryGetItem(itemId, out var item))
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
