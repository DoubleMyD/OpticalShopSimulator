using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Centralized Master GDD §§2.1, 4, 7.2, 17 (D17, D19), and 20.1 inventory pool rules and SKU constants.
    /// Pure C# (no UnityEngine references).
    /// </summary>
    public static class InventoryPoolRules
    {
        public const int MAX_NIGHTLY_ORDER_PER_SKU = 50;
        public const int MAX_UNITS_PER_DELIVERY_BOX = 10;
        public const int CUTTER_HEAD_UNITS_PER_BOX = 1;
        public const int MAX_CUTTER_HEAD_RACK_SLOTS = 6;
        public const int SLOTS_PER_SHELF_UNIT = 6;
        public const int DEFAULT_SHELF_UNIT_COUNT = 2;
        public const int MAX_SHELF_UNITS = 6;
        public const int MAX_UNITS_PER_SHELF_SLOT = 10;
        public const int IMPULSE_RACK_SLOT_COUNT = 3;
        public const int MAX_UNITS_PER_IMPULSE_SLOT = 10;

        public const string DEFAULT_SHELF_ID = "shelf_01";
        public const string IMPULSE_SLOT_0_ITEM_ID = "acc_microfiber";
        public const string IMPULSE_SLOT_1_ITEM_ID = "acc_spray";
        public const string IMPULSE_SLOT_2_ITEM_ID = "acc_case";

        public const string DAY1_STARTER_FRAME_ID = "frame_plastic_square";
        public const int DAY1_STARTER_FRAME_QTY = 5;
        public const string DAY1_STARTER_LENS_ID = "lens_clear";
        public const int DAY1_STARTER_LENS_QTY = 5;
        public const string DAY1_STARTER_ACCESSORY_ID = "acc_microfiber";
        public const int DAY1_STARTER_ACCESSORY_QTY = 1;

        public static bool TryGetImpulseSlotIndex(string itemId, out int slotIndex)
        {
            if (string.Equals(itemId, IMPULSE_SLOT_0_ITEM_ID, StringComparison.Ordinal))
            {
                slotIndex = 0;
                return true;
            }

            if (string.Equals(itemId, IMPULSE_SLOT_1_ITEM_ID, StringComparison.Ordinal))
            {
                slotIndex = 1;
                return true;
            }

            if (string.Equals(itemId, IMPULSE_SLOT_2_ITEM_ID, StringComparison.Ordinal))
            {
                slotIndex = 2;
                return true;
            }

            slotIndex = -1;
            return false;
        }

        public static string GetImpulseItemIdForSlot(int slotIndex)
        {
            switch (slotIndex)
            {
                case 0: return IMPULSE_SLOT_0_ITEM_ID;
                case 1: return IMPULSE_SLOT_1_ITEM_ID;
                case 2: return IMPULSE_SLOT_2_ITEM_ID;
                default: return null;
            }
        }

        public static bool IsCutterHeadItem(string itemId, ICatalogProvider catalogProvider = null)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return false;

            bool found = catalogProvider != null
                ? catalogProvider.TryGetItem(itemId, out var item)
                : CatalogRegistry.TryGetItem(itemId, out item);
            if (found && item != null)
                return item.Category == ItemCategory.CutterTestina;

            return itemId.StartsWith("testina_", StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class DeliveryBoxManifest
    {
        public string ItemId { get; }
        public int Quantity { get; }
        public bool IsCutterHeadBox { get; }

        public DeliveryBoxManifest(string itemId, int quantity, bool isCutterHeadBox)
        {
            ItemId = itemId ?? string.Empty;
            Quantity = Math.Max(0, quantity);
            IsCutterHeadBox = isCutterHeadBox;
        }
    }

    public sealed class ReservedOrderStock
    {
        public string OrderId { get; }
        public string FrameItemId { get; }
        public string LensItemId { get; }
        public bool FrameReservedFromShelf { get; }
        public bool LensReservedFromShelf { get; }
        public bool IsFrameConsumed { get; }
        public bool IsLensConsumed { get; }
        public int SpareLensRetriesUsed { get; }

        public ReservedOrderStock(
            string orderId,
            string frameItemId,
            string lensItemId,
            bool frameReservedFromShelf,
            bool lensReservedFromShelf,
            bool isFrameConsumed = false,
            bool isLensConsumed = false,
            int spareLensRetriesUsed = 0)
        {
            OrderId = orderId ?? string.Empty;
            FrameItemId = frameItemId ?? string.Empty;
            LensItemId = lensItemId ?? string.Empty;
            FrameReservedFromShelf = frameReservedFromShelf;
            LensReservedFromShelf = lensReservedFromShelf;
            IsFrameConsumed = isFrameConsumed;
            IsLensConsumed = isLensConsumed;
            SpareLensRetriesUsed = Math.Max(0, spareLensRetriesUsed);
        }
    }

    public sealed class MorningTransitionResult
    {
        public int DeliveredBoxCount { get; }
        public int DeliveredTotalUnits { get; }
        public int ImpulseUnitsRefilled { get; }
        public IReadOnlyList<DeliveryBoxManifest> DeliveredBoxes { get; }

        public MorningTransitionResult(
            int deliveredBoxCount,
            int deliveredTotalUnits,
            int impulseUnitsRefilled,
            IReadOnlyList<DeliveryBoxManifest> deliveredBoxes)
        {
            DeliveredBoxCount = Math.Max(0, deliveredBoxCount);
            DeliveredTotalUnits = Math.Max(0, deliveredTotalUnits);
            ImpulseUnitsRefilled = Math.Max(0, impulseUnitsRefilled);
            DeliveredBoxes = deliveredBoxes ?? Array.Empty<DeliveryBoxManifest>();
        }
    }

    public sealed class BedtimeSweepResult
    {
        public int SweptBoxCount { get; }
        public int SweptUnitCount { get; }

        public BedtimeSweepResult(int sweptBoxCount, int sweptUnitCount)
        {
            SweptBoxCount = Math.Max(0, sweptBoxCount);
            SweptUnitCount = Math.Max(0, sweptUnitCount);
        }
    }

    /// <summary>
    /// Pure C# Application port covering unified GDD §§4 &amp; 20.1 inventory pools:
    /// InTransit, Boxed, OnShelf, Backroom, ImpulseRack, and ReservedOrders (Lens Cutter tray).
    /// </summary>
    public interface IInventoryService
    {
        // InTransit
        bool OrderItems(string itemId, int quantity);
        int GetInTransitQuantity(string itemId);
        int GetRemainingNightlyOrderAllowance(string itemId);
        IReadOnlyDictionary<string, int> GetInTransitQuantities();

        // Boxed
        int GetBoxedQuantity(string itemId);
        IReadOnlyDictionary<string, int> GetBoxedQuantities();
        IReadOnlyList<DeliveryBoxManifest> BuildBoxedDeliveryManifests();
        int GetTotalBoxCount();
        bool TryTakeFromBoxed(string itemId, int quantity = 1);
        bool TryUnpackCutterHeadToRack(string itemId, ShopProgressionState progression);

        // OnShelf
        int GetShelfQuantity(string itemId);
        IReadOnlyList<ShelfSlotRecord> GetShelfSlots();
        bool TryStockShelf(string itemId);
        bool TryStockShelfSlot(string shelfId, int slotIndex, string itemId, int quantity = 1, bool consumeFromBoxed = true);
        bool TryAddToShelf(string itemId, int quantity, string shelfId = InventoryPoolRules.DEFAULT_SHELF_ID);
        bool HasStockOnShelf(string itemId);
        bool ConsumeFromShelf(string itemId);

        // Backroom
        int GetBackroomQuantity(string itemId);
        IReadOnlyDictionary<string, int> GetBackroomQuantities();
        void AddToBackroom(string itemId, int quantity);
        bool TryConsumeFromBackroom(string itemId, int quantity = 1);

        // ImpulseRack
        int GetImpulseRackQuantity(string itemId);
        IReadOnlyList<ImpulseRackSlotRecord> GetImpulseRackSlots();
        bool TryStockImpulseRack(string itemId, int quantity = 1, bool consumeFromBoxed = true);
        bool TryConsumeImpulseAccessory(string itemId);
        int AutoRefillImpulseRackFromBackroom();

        // Combined On-Hand
        int GetOnHandQuantity(string itemId);
        bool HasOnHandStock(string itemId, int requiredQuantity = 1);

        // Order Reservation, Shatter Retry & Cancel Release
        Result<ReservedOrderStock> ReserveOrderForCutterTray(string orderId, string frameItemId, string lensItemId);
        bool TryGetReservedOrder(string orderId, out ReservedOrderStock reservation);
        IReadOnlyDictionary<string, ReservedOrderStock> GetReservedOrders();
        Result TryDrawSpareLensForShatter(string orderId);
        Result CompleteReservedOrder(string orderId);
        Result CancelReservedOrder(string orderId, bool lensAlreadyDestroyed = false);
        int ReleaseAllReservedOrdersToStorage(out int releasedFrames, out int releasedLenses);

        // Day Lifecycle
        void InitializeDay1StarterBoxes();
        MorningTransitionResult ProcessMorningTransition();
        void ProcessMorningDeliveries();
        void ProcessDeliveriesImmediate();
        BedtimeSweepResult SweepBoxedToBackroom();

        // Persistence Sync
        void CaptureToProgression(ShopProgressionState progression);
        void RestoreFromProgression(ShopProgressionState progression);
    }
}
